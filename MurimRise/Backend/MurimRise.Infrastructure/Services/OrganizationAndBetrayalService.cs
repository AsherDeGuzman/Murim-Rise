using Microsoft.EntityFrameworkCore;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Core.Formulas;
using MurimRise.Domain.Entities;
using MurimRise.Domain.Services;
using MurimRise.Infrastructure.Persistence;

namespace MurimRise.Infrastructure.Services;

public interface ISeasonWeekProvider
{
    int CurrentSeasonWeek { get; } // 1 = Prep, 2 = Escalation, 3 = War Week (Locked), 4 = Resolution (Locked)
}

public sealed class DefaultSeasonWeekProvider : ISeasonWeekProvider
{
    public int CurrentSeasonWeek { get; set; } = 1;
}

/// <summary>
/// Authoritative M4 Backend Service for all 11 Organizations, Entry Trials,
/// Same-Faction Sect Transfers, Cross-Faction Betrayal Escape Gauntlet,
/// Paid Progress Protection, War/Leadership 403 Lockouts, and Oathbreaker Bounties.
/// </summary>
public sealed class OrganizationAndBetrayalService
{
    public const long SeveranceEdictMeritCost = 5000;
    public const long SeveranceEdictJadeCost = 800;
    public const int SectTransferCooldownDays = 10; // Within M0/M4 7-14 day range
    public const long ApostatesBloodOathBaseJadeCost = 2400;
    public const int BetrayalCooldownDays = 30;
    public const int ApostateBountyDurationDays = 5;

    private readonly MurimRiseDbContext _db;
    private readonly TimeProvider _clock;
    private readonly ISeasonWeekProvider _seasonWeek;
    private readonly CombatVerifier _combatVerifier;

    public OrganizationAndBetrayalService(
        MurimRiseDbContext db,
        TimeProvider clock,
        ISeasonWeekProvider seasonWeek,
        CombatVerifier combatVerifier)
    {
        _db = db;
        _clock = clock;
        _seasonWeek = seasonWeek;
        _combatVerifier = combatVerifier;
    }

    private DateTime UtcNow => _clock.GetUtcNow().UtcDateTime;

    public async Task<List<OrganizationOverviewDto>> GetOrganizationsAsync(Guid playerId, CancellationToken ct = default)
    {
        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");
        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId, ct);

        bool reachedThirdRate = player.RealmIndex >= 2;
        var faction = membership?.Faction ?? FactionType.Unaffiliated;

        return OrganizationCatalog.All.Select(o => new OrganizationOverviewDto
        {
            OrgId = o.Key,
            DisplayName = o.DisplayName,
            Faction = o.Faction.ToString(),
            PrimaryVfxHex = o.PrimaryVfxHex,
            AccentVfxHex = o.AccentVfxHex,
            EntryRequirementSummary = o.EntryRequirementSummary,
            PassiveName = o.PassiveName,
            PassiveDescription = o.PassiveDescription,
            Skill1Name = o.Skill1.Name,
            Skill1CooldownSec = o.Skill1.CooldownSec,
            Skill1Multiplier = o.Skill1.TotalDamageMultiplier,
            Skill2Name = o.Skill2.Name,
            Skill2CooldownSec = o.Skill2.CooldownSec,
            Skill2Multiplier = o.Skill2.TotalDamageMultiplier,
            MeetsPrerequisites = reachedThirdRate && (faction == FactionType.Unaffiliated || faction == o.Faction)
        }).ToList();
    }

    public async Task<OrgTrialStartResponse> StartOrgEntryTrialAsync(Guid playerId, string orgId, CancellationToken ct = default)
    {
        var spec = OrganizationCatalog.FindByKey(orgId)
            ?? throw new DomainException(404, M4ErrorCodes.UnknownOrganization, $"Unknown organization: {orgId}");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        if (player.RealmIndex < 2)
            throw new DomainException(400, M4ErrorCodes.PrerequisitesNotMet, "Must reach Third-Rate Warrior (Realm 2+) before entering an organization trial.");

        var membership = await GetOrCreateMembershipAsync(player.Id, ct);
        if (membership.Faction != FactionType.Unaffiliated && membership.Faction != spec.Faction)
            throw new DomainException(403, M4ErrorCodes.WrongFactionForOrg, $"Organization '{spec.DisplayName}' belongs to {spec.Faction}, not {membership.Faction}.");

        DateTime now = UtcNow;
        var trial = new OrgEntryTrial
        {
            PlayerId = player.Id,
            TargetOrgId = spec.Key,
            Status = OrgEntryTrialStatus.Active,
            StartedUtc = now
        };
        _db.OrgEntryTrials.Add(trial);

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new OrgTrialStartResponse
        {
            TrialId = trial.Id,
            TargetOrgId = trial.TargetOrgId,
            StartedUtc = trial.StartedUtc
        };
    }

    public async Task<OrgTrialCompleteResponse> CompleteOrgEntryTrialAsync(Guid playerId, string orgId, OrgTrialCompleteRequest req, CancellationToken ct = default)
    {
        var spec = OrganizationCatalog.FindByKey(orgId)
            ?? throw new DomainException(404, M4ErrorCodes.UnknownOrganization, $"Unknown organization: {orgId}");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        var trial = await _db.OrgEntryTrials.FirstOrDefaultAsync(
            t => t.Id == req.TrialId && t.PlayerId == playerId && t.TargetOrgId == spec.Key, ct)
            ?? throw new DomainException(404, ErrorCodes.TrialNotFound, "Organization entry trial session not found.");

        DateTime now = UtcNow;
        if (req.Victory)
        {
            // Reuse M3 CombatVerifier to guard against impossible DPS / speed-hack trial completions
            double scale = Math.Pow(2.4, player.RealmIndex - 1);
            var syntheticSession = new TrialSession
            {
                Id = trial.Id,
                PlayerId = playerId,
                TargetRealm = player.RealmIndex,
                SnapshotAtk = Math.Round(48.0 * scale),
                SnapshotHp = Math.Round(600.0 * scale),
                SnapshotDef = Math.Round(26.0 * scale),
                SnapshotCp = CombatMath.CalculateCombatPower(48.0 * scale, 600.0 * scale, 26.0 * scale, 8.0, 20.0),
                StartedUtc = trial.StartedUtc,
                ExpiresUtc = trial.StartedUtc.AddMinutes(10),
                Status = TrialSessionStatus.Active
            };
            var check = _combatVerifier.VerifyBreakthroughTrial(
                syntheticSession,
                new TrialCompleteRequest
                {
                    TrialSessionId = trial.Id,
                    Outcome = "Victory",
                    DurationSeconds = req.DurationSeconds,
                    TotalDamageDealt = req.TotalDamageDealt,
                    InterruptsLanded = req.InterruptsLanded,
                    SkillsCast = req.SkillsCast
                },
                bossMaxHp: Math.Round(600.0 * scale * 2.0),
                bossDef: Math.Round(26.0 * scale),
                utcNow: now);

            if (!check.IsValid)
                throw new DomainException(422, ErrorCodes.CombatVerificationRejected, check.Reason);
        }

        trial.CompletedUtc = now;
        trial.Status = req.Victory ? OrgEntryTrialStatus.Passed : OrgEntryTrialStatus.Failed;

        var membership = await GetOrCreateMembershipAsync(player.Id, ct);
        if (req.Victory)
        {
            membership.Faction = spec.Faction;
            membership.OrgId = spec.Key;
            membership.OrgRank = 1; // Outer Disciple / Initiate
            membership.JoinedUtc = now;
        }

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new OrgTrialCompleteResponse
        {
            Status = trial.Status.ToString(),
            OrgId = membership.OrgId ?? string.Empty,
            OrgRank = membership.OrgRank,
            PassiveUnlocked = req.Victory ? spec.PassiveName : string.Empty,
            StarterSkillsUnlocked = req.Victory
                ? new List<string> { spec.Skill1.Name, spec.Skill2.Name }
                : new List<string>()
        };
    }

    // --- PASS 2: SECT TRANSFER (SAME FACTION) ---

    public async Task<SectTransferResponse> TransferSectAsync(Guid playerId, SectTransferRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        var targetSpec = OrganizationCatalog.FindByKey(req.TargetOrgId)
            ?? throw new DomainException(404, M4ErrorCodes.UnknownOrganization, $"Unknown organization: {req.TargetOrgId}");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");
        var membership = await GetOrCreateMembershipAsync(player.Id, ct);

        if (membership.Faction == FactionType.Unaffiliated || membership.Faction != targetSpec.Faction)
            throw new DomainException(400, M4ErrorCodes.CrossFactionTransferInvalid, "Sect Transfer is restricted to organizations within your current faction. Use Betrayal to change factions.");

        DateTime now = UtcNow;
        if (membership.TransferCooldownUntilUtc.HasValue && membership.TransferCooldownUntilUtc.Value > now)
            throw new DomainException(400, M4ErrorCodes.TransferCooldownActive, "Sect Transfer cooldown is still active.");

        bool payJade = string.Equals(req.PaymentMethod, "Jade", StringComparison.OrdinalIgnoreCase);
        if (payJade)
        {
            if (player.Jade < SeveranceEdictJadeCost)
                throw new DomainException(400, ErrorCodes.InsufficientJade, $"Severance Edict requires {SeveranceEdictJadeCost} Jade.");

            player.Jade -= SeveranceEdictJadeCost;
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry
            {
                PlayerId = player.Id,
                CurrencyType = CurrencyType.Jade,
                Delta = -SeveranceEdictJadeCost,
                BalanceAfter = player.Jade,
                Reason = $"sect_transfer_severance:{targetSpec.Key}",
                IdempotencyKey = idempotencyKey,
                CreatedUtc = now
            });
        }
        else
        {
            if (membership.ContributionTokens < SeveranceEdictMeritCost)
                throw new DomainException(400, M4ErrorCodes.InsufficientContributionTokens, $"Severance Edict requires {SeveranceEdictMeritCost} Clan Merit tokens.");
            membership.ContributionTokens -= SeveranceEdictMeritCost;
        }

        // Convert remaining unspent clan contribution tokens to Silver at a 50% penalty (M4 Section 2 Guardrail #2)
        long silverConverted = (long)Math.Floor(membership.ContributionTokens * OrganizationCatalog.UnspentTokenSilverConversionRate);
        membership.ContributionTokens = 0;
        if (silverConverted > 0)
        {
            player.Silver += silverConverted;
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry
            {
                PlayerId = player.Id,
                CurrencyType = CurrencyType.Silver,
                Delta = silverConverted,
                BalanceAfter = player.Silver,
                Reason = "sect_transfer_token_conversion_50pct",
                IdempotencyKey = idempotencyKey + "_tok",
                CreatedUtc = now
            });
        }

        // Paid Progress Protection: Realm, Qi, Meridians, Equipment, VIP, and all Gacha items remain untouched!
        membership.OrgId = targetSpec.Key;
        membership.OrgRank = 1;
        membership.JoinedUtc = now;
        membership.TransferCooldownUntilUtc = now.AddDays(SectTransferCooldownDays);

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new SectTransferResponse
        {
            NewOrgId = targetSpec.Key,
            OrgRank = membership.OrgRank,
            SilverFromConvertedTokens = silverConverted,
            RemainingJade = player.Jade,
            TransferCooldownUntilUtc = membership.TransferCooldownUntilUtc.Value,
            PaidProgressPreserved = true
        };
    }

    // --- PASS 2: CROSS-FACTION BETRAYAL & OATHBREAKER BOUNTIES ---

    public async Task<BetrayStartResponse> StartBetrayalAsync(Guid playerId, BetrayStartRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        // Guardrail #3: Strictly 403 Forbidden during War Week (Week 3) & Resolution Week (Week 4)
        if (_seasonWeek.CurrentSeasonWeek is 3 or 4)
            throw new DomainException(403, M4ErrorCodes.BetrayalLockedDuringWarOrResolution, "Cross-faction betrayal is locked during War Week (Week 3) and Resolution Week (Week 4).");

        if (!Enum.TryParse<FactionType>(req.TargetFaction, true, out var targetFaction) || targetFaction == FactionType.Unaffiliated)
            throw new DomainException(400, "INVALID_TARGET_FACTION", "TargetFaction must be Orthodox or Cult.");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");
        var membership = await GetOrCreateMembershipAsync(player.Id, ct);

        if (membership.IsLeadershipHolder)
            throw new DomainException(403, M4ErrorCodes.SittingLeaderMustAbdicate, "Sitting Leaders, Clan Masters, and Demon Lords must abdicate before defecting.");

        if (membership.Faction == FactionType.Unaffiliated || membership.Faction == targetFaction)
            throw new DomainException(400, M4ErrorCodes.SameFactionBetrayalInvalid, "Must defect from your current faction to the rival faction.");

        DateTime now = UtcNow;
        if (membership.BetrayalCooldownUntilUtc.HasValue && membership.BetrayalCooldownUntilUtc.Value > now)
            throw new DomainException(400, M4ErrorCodes.BetrayalCooldownActive, "30-day cross-faction betrayal cooldown is active.");

        // Underdog population discount: 50% off if defecting to smaller faction; waived if <40% share
        int targetCount = await _db.PlayerOrgMemberships.CountAsync(m => m.Faction == targetFaction, ct);
        int currentCount = await _db.PlayerOrgMemberships.CountAsync(m => m.Faction == membership.Faction, ct);
        int totalPop = targetCount + currentCount;
        double targetShare = totalPop > 0 ? (double)targetCount / totalPop : 0.5;

        bool underdogDiscount = targetCount < currentCount;
        long jadeCost = ApostatesBloodOathBaseJadeCost;
        if (totalPop >= 2 && targetShare < 0.40)
            jadeCost = 0; // Severe imbalance: waived!
        else if (underdogDiscount)
            jadeCost = ApostatesBloodOathBaseJadeCost / 2; // 50% discount!

        if (jadeCost > 0)
        {
            if (player.Jade < jadeCost)
                throw new DomainException(400, ErrorCodes.InsufficientJade, $"Apostate's Blood Oath requires {jadeCost} Jade.");

            player.Jade -= jadeCost;
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry
            {
                PlayerId = player.Id,
                CurrencyType = CurrencyType.Jade,
                Delta = -jadeCost,
                BalanceAfter = player.Jade,
                Reason = $"betrayal_blood_oath:{membership.Faction}_to_{targetFaction}",
                IdempotencyKey = idempotencyKey,
                CreatedUtc = now
            });
        }

        var escapeSession = new BetrayalEscapeSession
        {
            PlayerId = player.Id,
            FromFaction = membership.Faction,
            ToFaction = targetFaction,
            StartedUtc = now,
            ExpiresUtc = now.AddMinutes(10),
            Status = BetrayalEscapeStatus.Active
        };
        _db.BetrayalEscapeSessions.Add(escapeSession);

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new BetrayStartResponse
        {
            EscapeSessionId = escapeSession.Id,
            FromFaction = escapeSession.FromFaction.ToString(),
            ToFaction = escapeSession.ToFaction.ToString(),
            JadeCostCharged = jadeCost,
            UnderdogDiscountApplied = underdogDiscount,
            ExpiresUtc = escapeSession.ExpiresUtc
        };
    }

    public async Task<BetrayCompleteResponse> CompleteBetrayalAsync(Guid playerId, BetrayCompleteRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        var session = await _db.BetrayalEscapeSessions.FirstOrDefaultAsync(
            s => s.Id == req.EscapeSessionId && s.PlayerId == playerId, ct)
            ?? throw new DomainException(404, M4ErrorCodes.EscapeSessionNotFound, "Betrayal escape session not found.");

        DateTime now = UtcNow;
        if (session.Status != BetrayalEscapeStatus.Active || now > session.ExpiresUtc)
            throw new DomainException(400, ErrorCodes.TrialExpired, "Escape Gauntlet session is no longer active.");

        var membership = await GetOrCreateMembershipAsync(player.Id, ct);
        if (!req.Escaped)
        {
            session.Status = BetrayalEscapeStatus.Failed;
            await _db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);
            return new BetrayCompleteResponse
            {
                Status = "Failed",
                NewFaction = membership.Faction.ToString(),
                OrgRank = membership.OrgRank,
                PaidProgressPreserved = true,
                OldInvestigationCluesPreserved = true
            };
        }

        // Convert unspent contribution tokens to Silver at 50% penalty
        long silverConverted = (long)Math.Floor(membership.ContributionTokens * OrganizationCatalog.UnspentTokenSilverConversionRate);
        membership.ContributionTokens = 0;
        if (silverConverted > 0)
        {
            player.Silver += silverConverted;
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry
            {
                PlayerId = player.Id,
                CurrencyType = CurrencyType.Silver,
                Delta = silverConverted,
                BalanceAfter = player.Silver,
                Reason = "betrayal_token_conversion_50pct",
                IdempotencyKey = idempotencyKey + "_tok",
                CreatedUtc = now
            });
        }

        // Flip faction; strictly preserve Realm, CurrentQi, Equipment, VIP, Gacha Manuals/Weapons, and Investigation Clues!
        var formerFaction = session.FromFaction;
        membership.Faction = session.ToFaction;
        membership.OrgId = null; // Must pass rival faction org entry test
        membership.OrgRank = 1;
        membership.JoinedUtc = now;
        membership.BetrayalCooldownUntilUtc = now.AddDays(BetrayalCooldownDays);
        membership.ApostateUntilUtc = now.AddDays(ApostateBountyDurationDays);
        session.Status = BetrayalEscapeStatus.Escaped;

        var bounty = new OathbreakerBounty
        {
            TargetPlayerId = player.Id,
            FormerFaction = formerFaction,
            ExpiresUtc = now.AddDays(ApostateBountyDurationDays),
            TimesHunted = 0,
            IsActive = true
        };
        _db.OathbreakerBounties.Add(bounty);

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new BetrayCompleteResponse
        {
            Status = "Escaped",
            NewFaction = membership.Faction.ToString(),
            OrgRank = membership.OrgRank,
            ApostateTitle = "Apostate",
            ApostateUntilUtc = membership.ApostateUntilUtc.Value,
            BetrayalCooldownUntilUtc = membership.BetrayalCooldownUntilUtc.Value,
            OathbreakerBountyId = bounty.Id,
            PaidProgressPreserved = true,
            OldInvestigationCluesPreserved = true
        };
    }

    public async Task<List<OathbreakerBountyDto>> GetOathbreakerBountiesAsync(Guid playerId, CancellationToken ct = default)
    {
        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId, ct);
        DateTime now = UtcNow;

        var query = _db.OathbreakerBounties.AsNoTracking()
            .Where(b => b.IsActive && b.ExpiresUtc > now);

        if (membership != null && membership.Faction != FactionType.Unaffiliated)
            query = query.Where(b => b.FormerFaction == membership.Faction);

        var bounties = await query.OrderByDescending(b => b.ExpiresUtc).Take(50).ToListAsync(ct);
        var targetIds = bounties.Select(b => b.TargetPlayerId).Distinct().ToList();
        var names = await _db.Players.AsNoTracking()
            .Where(p => targetIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName, ct);

        return bounties.Select(b => new OathbreakerBountyDto
        {
            BountyId = b.Id,
            TargetPlayerId = b.TargetPlayerId,
            TargetDisplayName = names.TryGetValue(b.TargetPlayerId, out var n) ? n : "Apostate",
            FormerFaction = b.FormerFaction.ToString(),
            ExpiresUtc = b.ExpiresUtc,
            TimesHunted = b.TimesHunted,
            IsActive = b.IsActive
        }).ToList();
    }

    private async Task<PlayerOrgMembership> GetOrCreateMembershipAsync(Guid playerId, CancellationToken ct)
    {
        var existing = await _db.PlayerOrgMemberships.FirstOrDefaultAsync(m => m.PlayerId == playerId, ct);
        if (existing != null) return existing;

        var created = new PlayerOrgMembership
        {
            PlayerId = playerId,
            Faction = FactionType.Unaffiliated,
            OrgRank = 1,
            JoinedUtc = UtcNow
        };
        _db.PlayerOrgMemberships.Add(created);
        return created;
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginOptionalTransactionAsync(CancellationToken ct)
    {
        if (_db.Database.IsRelational())
            return await _db.Database.BeginTransactionAsync(ct);
        return null;
    }
}
