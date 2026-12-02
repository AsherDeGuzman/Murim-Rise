using MurimRise.Core.Contracts;
using MurimRise.Core.Formulas;
using MurimRise.Domain.Entities;

namespace MurimRise.Domain.Services;

public sealed record CombatVerificationResult(
    bool IsValid,
    string Reason,
    double ObservedDps,
    double TheoreticalMaxDps);

/// <summary>
/// Server-side Anti-Cheat Combat Summary Verifier (M3 Spec Pass 5).
/// Uses M0 Damage/CP formulas, allowing the 15-25% manual skill bonus and +30% Exposed interrupt window
/// while rejecting forged high-DPS payloads (>10% above ceiling), speed-hacked clear times, and invalid cooldowns.
/// </summary>
public sealed class CombatVerifier
{
    public const double CeilingToleranceFactor = 1.10; // Reject if >10% above theoretical ceiling
    public const double ManualSkillBonusHeadroom = 1.25; // Up to +25% manual play efficiency
    public const double ExposedBonus = CombatMath.ExposedDamageTakenBonus; // +30% damage taken
    public const double ExposedWindowSec = CombatMath.ExposedDurationSeconds; // 2.5s per interrupt
    public const double MinValidBossClearSeconds = 4.0;

    public CombatVerificationResult VerifyBreakthroughTrial(
        TrialSession session,
        TrialCompleteRequest request,
        double bossMaxHp,
        double bossDef,
        DateTime utcNow)
    {
        if (session.Status != TrialSessionStatus.Active)
            return new CombatVerificationResult(false, $"Trial session is not Active (current: {session.Status}).", 0, 0);

        if (utcNow > session.ExpiresUtc)
            return new CombatVerificationResult(false, "Trial session has expired.", 0, 0);

        if (request.DurationSeconds <= 0.1)
            return new CombatVerificationResult(false, "Invalid combat duration.", 0, 0);

        // Defeat submissions still verify session validity & non-negative duration
        bool isVictory = string.Equals(request.Outcome, "Victory", StringComparison.OrdinalIgnoreCase);

        // 1. Validate skill cast timestamps & cooldown floors
        if (request.SkillsCast != null && request.SkillsCast.Count > 0)
        {
            var lastCastBySkill = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var cast in request.SkillsCast.OrderBy(c => c.CastAtSeconds))
            {
                if (cast.CastAtSeconds < 0 || cast.CastAtSeconds > request.DurationSeconds + 1.0)
                    return new CombatVerificationResult(false, $"Skill cast timestamp out of bounds: {cast.SkillId} @ {cast.CastAtSeconds:0.0}s.", 0, 0);

                double minCd = Math.Max(3.5, cast.CooldownSeconds); // Allow 10% Zhuge haste + slight network jitter
                double effectiveFloor = minCd * 0.85;
                if (lastCastBySkill.TryGetValue(cast.SkillId, out double prevAt))
                {
                    double delta = cast.CastAtSeconds - prevAt;
                    if (delta < effectiveFloor)
                        return new CombatVerificationResult(false, $"Skill cooldown violation on {cast.SkillId}: {delta:0.2}s < {effectiveFloor:0.2}s.", 0, 0);
                }
                lastCastBySkill[cast.SkillId] = cast.CastAtSeconds;
            }
        }

        // 2. Compute theoretical max DPS from server-side stat snapshot
        // Base hit per second with average skill rotation (~1.55x ATK/s), crit headroom (~1.45x),
        // manual skill bonus (+25%), and +30% Exposed uptime (2.5s per valid interrupt, max 1 interrupt per 6s).
        int maxPossibleInterrupts = Math.Max(1, (int)Math.Floor(request.DurationSeconds / 6.0) + 1);
        int validInterrupts = Math.Clamp(request.InterruptsLanded, 0, maxPossibleInterrupts);
        double exposedUptime = Math.Min(1.0, (validInterrupts * ExposedWindowSec) / request.DurationSeconds);
        double exposedFactor = 1.0 + (ExposedBonus * exposedUptime);

        double baseHit = CombatMath.CalculateDamage(
            atk: session.SnapshotAtk,
            skillMultiplier: 1.55,
            effectiveDef: bossDef,
            isCrit: true,
            critDamageBonus: 0.65,
            elemFactionOrExposedBonus: 0.0);

        double theoreticalMaxDps = baseHit * ManualSkillBonusHeadroom * exposedFactor;
        double observedDps = request.TotalDamageDealt / request.DurationSeconds;

        // 3. Minimum clear time floor (anti-speed-hack)
        double minPossibleClearTime = Math.Max(MinValidBossClearSeconds, bossMaxHp / Math.Max(1.0, theoreticalMaxDps * CeilingToleranceFactor));
        if (isVictory && request.DurationSeconds < minPossibleClearTime)
        {
            return new CombatVerificationResult(
                false,
                $"Speed-hack detected: cleared in {request.DurationSeconds:0.2}s < min possible {minPossibleClearTime:0.2}s.",
                observedDps,
                theoreticalMaxDps);
        }

        // 4. DPS ceiling check (>10% above theoretical ceiling is rejected)
        if (observedDps > theoreticalMaxDps * CeilingToleranceFactor)
        {
            return new CombatVerificationResult(
                false,
                $"Forged DPS detected: observed {observedDps:0.0} DPS exceeds allowed ceiling {theoreticalMaxDps * CeilingToleranceFactor:0.0} DPS.",
                observedDps,
                theoreticalMaxDps);
        }

        return new CombatVerificationResult(true, "Combat summary verified.", observedDps, theoreticalMaxDps);
    }
}
