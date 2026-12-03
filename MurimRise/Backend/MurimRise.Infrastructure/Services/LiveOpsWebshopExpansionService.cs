using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Core.Formulas;
using MurimRise.Domain.Entities;
using MurimRise.Infrastructure.Persistence;

namespace MurimRise.Infrastructure.Services;

public sealed class WebshopSecurityOptions
{
    public string WebhookSecret { get; set; } = "MurimRise_DTC_Webshop_HMAC_Secret_2026!";
}

/// <summary>
/// Authoritative M7 Post-Launch LiveOps, DTC Webshop, Expanded Organization Mastery Trees,
/// and Multi-Phase World Boss / Heaven Usurping Climax Service (Passes 1-3).
/// </summary>
public sealed class LiveOpsWebshopExpansionService
{
    private readonly MurimRiseDbContext _db;
    private readonly TimeProvider _clock;
    private readonly WebshopSecurityOptions _webshopOpts;

    public LiveOpsWebshopExpansionService(
        MurimRiseDbContext db,
        TimeProvider clock,
        WebshopSecurityOptions webshopOpts)
    {
        _db = db;
        _clock = clock;
        _webshopOpts = webshopOpts;
    }

    private DateTime UtcNow => _clock.GetUtcNow().UtcDateTime;

    // =========================================================================
    // PASS 1: DTC WEBSHOP WEBHOOK (HMAC-SHA256 + UNIFIED IMMUTABLE LEDGER)
    // =========================================================================

    public static string ComputeHmacSha256Hex(string payload, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public bool VerifyWebhookSignature(string rawPayload, string? providedSignature)
    {
        if (string.IsNullOrWhiteSpace(providedSignature)) return false;
        string expected = ComputeHmacSha256Hex(rawPayload, _webshopOpts.WebhookSecret);
        string cleaned = providedSignature.Trim().ToLowerInvariant();
        if (cleaned.StartsWith("sha256=", StringComparison.Ordinal))
            cleaned = cleaned["sha256=".Length..];

        byte[] a = Encoding.UTF8.GetBytes(expected);
        byte[] b = Encoding.UTF8.GetBytes(cleaned);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }

    public async Task<WebshopWebhookResponse> FulfillWebshopWebhookAsync(
        string rawPayload,
        string? signatureHeader,
        WebshopWebhookRequest req,
        CancellationToken ct = default)
    {
        if (!VerifyWebhookSignature(rawPayload, signatureHeader))
            throw new DomainException(401, M7ErrorCodes.InvalidWebhookSignature, "Invalid DTC Webshop HMAC-SHA256 webhook signature.");

        if (string.IsNullOrWhiteSpace(req.ProviderEventId) || req.UsdCents <= 0)
            throw new DomainException(400, "INVALID_WEBSHOP_PAYLOAD", "providerEventId and positive usdCents are required.");

        // Idempotent deduplication via unique provider_event_id
        var existing = await _db.WebshopOrders.AsNoTracking().FirstOrDefaultAsync(o => o.ProviderEventId == req.ProviderEventId, ct);
        if (existing != null)
        {
            var curPlayer = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == existing.PlayerId, ct);
            return new WebshopWebhookResponse
            {
                Fulfilled = true,
                WasDuplicate = true,
                BaseJadeGranted = existing.BaseJade,
                BonusJadeGranted = existing.BonusJade,
                VipXpGranted = existing.VipXpGranted,
                NewVipLevel = curPlayer?.VipLevel ?? 0,
                MailboxReceiptId = $"mail_{existing.Id:N}"
            };
        }

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(req.PlayerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Target player not found.");

        DateTime now = UtcNow;
        long baseJade = (long)Math.Round((req.UsdCents / 100.0) * VipTable.StandardJadePerUsd, MidpointRounding.AwayFromZero);
        long bonusJade = M7ExpansionCatalog.CalculateWebshopBonusJade(baseJade, req.UsdCents);
        long totalJade = baseJade + bonusJade;
        long vipXp = (long)Math.Round((req.UsdCents / 100.0) * VipTable.VipXpPerUsd, MidpointRounding.AwayFromZero);

        player.Jade += totalJade;
        player.VipXp += vipXp;
        player.VipLevel = VipTable.ResolveTierFromXp(player.VipXp);

        var order = new WebshopOrder
        {
            PlayerId = player.Id,
            Provider = req.Provider,
            ProviderEventId = req.ProviderEventId,
            SkuId = req.SkuId,
            UsdCents = req.UsdCents,
            BaseJade = baseJade,
            BonusJade = bonusJade,
            VipXpGranted = vipXp,
            FulfilledUtc = now
        };
        _db.WebshopOrders.Add(order);

        // Unified immutable currency_ledger (same audit log as mobile IAPs!)
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Jade,
            Delta = totalJade,
            BalanceAfter = player.Jade,
            Reason = $"webshop:{req.Provider}:{req.SkuId}:bonus_{bonusJade}",
            IdempotencyKey = req.ProviderEventId + "_jd",
            CreatedUtc = now
        });
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.VipXp,
            Delta = vipXp,
            BalanceAfter = player.VipXp,
            Reason = $"webshop_vip:{req.Provider}:{req.SkuId}",
            IdempotencyKey = req.ProviderEventId + "_vip",
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new WebshopWebhookResponse
        {
            Fulfilled = true,
            WasDuplicate = false,
            BaseJadeGranted = baseJade,
            BonusJadeGranted = bonusJade,
            VipXpGranted = vipXp,
            NewVipLevel = player.VipLevel,
            MailboxReceiptId = $"mail_{order.Id:N}"
        };
    }

    // =========================================================================
    // PASS 1: LIVEOPS EVENT SCHEDULER (ZERO-CLIENT-PATCH MINI EVENT PASSES)
    // =========================================================================

    public async Task<List<LiveOpsEventViewDto>> GetActiveLiveOpsEventsAsync(Guid playerId, CancellationToken ct = default)
    {
        DateTime now = UtcNow;
        var activeEvents = await _db.LiveOpsEvents.AsNoTracking()
            .Where(e => e.IsActive && e.StartsUtc <= now && e.EndsUtc > now)
            .OrderBy(e => e.EndsUtc)
            .ToListAsync(ct);

        if (activeEvents.Count == 0)
        {
            var defaultPass = new LiveOpsEvent
            {
                EventKey = "mini_pass_black_wind_01",
                EventType = LiveOpsEventType.MiniPass,
                StartsUtc = now.AddDays(-1),
                EndsUtc = now.AddDays(13),
                ConfigJson = "{\"title\":\"Black Wind Expedition Pass\",\"tiers\":10,\"pointsPerTier\":100,\"premiumPriceUsd\":4.99}",
                IsActive = true
            };
            _db.LiveOpsEvents.Add(defaultPass);
            await _db.SaveChangesAsync(ct);
            activeEvents.Add(defaultPass);
        }

        var eventIds = activeEvents.Select(e => e.Id).ToList();
        var progresses = await _db.PlayerEventProgress.AsNoTracking()
            .Where(p => p.PlayerId == playerId && eventIds.Contains(p.EventId))
            .ToDictionaryAsync(p => p.EventId, ct);

        return activeEvents.Select(ev =>
        {
            progresses.TryGetValue(ev.Id, out var prog);
            var claimed = prog != null
                ? (JsonSerializer.Deserialize<List<int>>(prog.ClaimedTiersJson) ?? new List<int>())
                : new List<int>();

            return new LiveOpsEventViewDto
            {
                EventId = ev.Id,
                EventKey = ev.EventKey,
                EventType = ev.EventType.ToString(),
                StartsUtc = ev.StartsUtc,
                EndsUtc = ev.EndsUtc,
                ConfigJson = ev.ConfigJson,
                PlayerPoints = prog?.Points ?? 0,
                HasPremiumPass = prog?.HasPremiumPass ?? false,
                ClaimedTiers = claimed
            };
        }).ToList();
    }

    public async Task<ClaimLiveOpsTierResponse> ClaimLiveOpsTierAsync(Guid playerId, string eventKey, ClaimLiveOpsTierRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        if (req.Tier < 1 || req.Tier > 50)
            throw new DomainException(400, "INVALID_TIER", "Tier must be between 1 and 50.");

        DateTime now = UtcNow;
        var ev = await _db.LiveOpsEvents.FirstOrDefaultAsync(
            e => e.EventKey == eventKey && e.IsActive && e.StartsUtc <= now && e.EndsUtc > now, ct)
            ?? throw new DomainException(404, M7ErrorCodes.LiveOpsEventNotActive, $"LiveOps event '{eventKey}' is not active.");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        var prog = await _db.PlayerEventProgress.FirstOrDefaultAsync(p => p.EventId == ev.Id && p.PlayerId == player.Id, ct);
        long requiredPoints = req.Tier * 100L;
        if (prog == null || prog.Points < requiredPoints)
            throw new DomainException(400, M7ErrorCodes.InsufficientEventPoints, $"Need {requiredPoints} event points for tier {req.Tier}.");

        var claimed = JsonSerializer.Deserialize<List<int>>(prog.ClaimedTiersJson) ?? new List<int>();
        if (claimed.Contains(req.Tier))
            throw new DomainException(409, M7ErrorCodes.EventTierAlreadyClaimed, $"Tier {req.Tier} already claimed.");

        long freeSilver = 1500L * req.Tier;
        long freeJade = 30L * req.Tier;
        long premJade = prog.HasPremiumPass ? (90L * req.Tier) : 0L;
        long totalJade = freeJade + premJade;

        player.Silver += freeSilver;
        player.Jade += totalJade;
        claimed.Add(req.Tier);
        prog.ClaimedTiersJson = JsonSerializer.Serialize(claimed);
        prog.UpdatedUtc = now;

        _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = player.Id, CurrencyType = CurrencyType.Silver, Delta = freeSilver, BalanceAfter = player.Silver, Reason = $"liveops:{eventKey}:t{req.Tier}", IdempotencyKey = idempotencyKey + "_ag", CreatedUtc = now });
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = player.Id, CurrencyType = CurrencyType.Jade, Delta = totalJade, BalanceAfter = player.Jade, Reason = $"liveops:{eventKey}:t{req.Tier}", IdempotencyKey = idempotencyKey + "_jd", CreatedUtc = now });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new ClaimLiveOpsTierResponse
        {
            EventKey = ev.EventKey,
            Tier = req.Tier,
            JadeGranted = totalJade,
            SilverGranted = freeSilver,
            IncludedPremiumTrack = prog.HasPremiumPass
        };
    }

    // =========================================================================
    // PASS 2: EXPANDED ORGANIZATION MASTERY TREES (PRESERVED ON TRANSFER/BETRAYAL)
    // =========================================================================

    public async Task<List<MasteryNodeViewDto>> GetMasteryTreeAsync(Guid playerId, CancellationToken ct = default)
    {
        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId, ct);
        string activeOrg = membership?.OrgId ?? string.Empty;

        var unlocked = await _db.PlayerMasteryNodes.AsNoTracking()
            .Where(n => n.PlayerId == playerId)
            .ToListAsync(ct);

        var result = new List<MasteryNodeViewDto>();

        // 1. Active organization's Tier-2 & Tier-3 Secret Arts
        if (!string.IsNullOrEmpty(activeOrg))
        {
            var orgNodes = M7ExpansionCatalog.GetMasteryNodesForOrg(activeOrg);
            foreach (var spec in orgNodes)
            {
                var owned = unlocked.FirstOrDefault(u => u.OrganizationId == spec.OrganizationId && u.NodeId == spec.NodeId);
                result.Add(new MasteryNodeViewDto
                {
                    NodeId = spec.NodeId,
                    OrganizationId = spec.OrganizationId,
                    Tier = spec.Tier.ToString(),
                    DisplayName = spec.DisplayName,
                    Description = spec.Description,
                    RequiredRealmIndex = spec.RequiredRealmIndex,
                    CurrentRank = owned?.Rank ?? 0,
                    MaxRank = spec.MaxRank,
                    IsSuspended = false
                });
            }
        }

        // 2. Previously unlocked mastery nodes from former organizations (suspended, NEVER deleted!)
        foreach (var prev in unlocked.Where(u => !string.Equals(u.OrganizationId, activeOrg, StringComparison.OrdinalIgnoreCase)))
        {
            var spec = M7ExpansionCatalog.FindMasteryNode(prev.NodeId);
            result.Add(new MasteryNodeViewDto
            {
                NodeId = prev.NodeId,
                OrganizationId = prev.OrganizationId,
                Tier = spec?.Tier.ToString() ?? MasteryTier.Tier2SecretArt.ToString(),
                DisplayName = spec?.DisplayName ?? prev.NodeId,
                Description = spec?.Description ?? string.Empty,
                RequiredRealmIndex = spec?.RequiredRealmIndex ?? 4,
                CurrentRank = prev.Rank,
                MaxRank = spec?.MaxRank ?? 5,
                IsSuspended = true
            });
        }

        return result;
    }

    public async Task<UnlockMasteryNodeResponse> UnlockOrUpgradeMasteryNodeAsync(Guid playerId, UnlockMasteryNodeRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        var spec = M7ExpansionCatalog.FindMasteryNode(req.NodeId)
            ?? throw new DomainException(404, M7ErrorCodes.UnknownMasteryNode, $"Unknown mastery node: {req.NodeId}");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");
        var mem = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == player.Id, ct);

        if (mem == null || !string.Equals(mem.OrgId, spec.OrganizationId, StringComparison.OrdinalIgnoreCase))
            throw new DomainException(403, M7ErrorCodes.MasteryWrongOrganization, $"Must belong to '{spec.OrganizationId}' to unlock '{spec.DisplayName}'.");

        if (player.RealmIndex < spec.RequiredRealmIndex)
            throw new DomainException(400, M7ErrorCodes.MasteryRealmRequirementNotMet, $"Requires Realm {spec.RequiredRealmIndex}+ to unlock {spec.DisplayName}.");

        var node = await _db.PlayerMasteryNodes.FirstOrDefaultAsync(
            n => n.PlayerId == player.Id && n.OrganizationId == spec.OrganizationId && n.NodeId == spec.NodeId, ct);

        int nextRank = (node?.Rank ?? 0) + 1;
        if (nextRank > spec.MaxRank)
            throw new DomainException(400, M7ErrorCodes.MasteryMaxRankReached, $"{spec.DisplayName} is already at max rank ({spec.MaxRank}).");

        long silverCost = spec.BaseSilverCost * nextRank;
        long dustCost = spec.BaseRefiningDustCost * nextRank;

        if (player.Silver < silverCost)
            throw new DomainException(400, M5ErrorCodes.InsufficientSilver, $"Need {silverCost} Silver to upgrade {spec.DisplayName}.");

        var dustItem = await _db.PlayerInventoryItems.FirstOrDefaultAsync(i => i.PlayerId == player.Id && i.ItemId == "refining_dust", ct);
        if (dustItem == null || dustItem.Quantity < dustCost)
            throw new DomainException(400, M7ErrorCodes.InsufficientRefiningDust, $"Need {dustCost} Refining Dust to upgrade {spec.DisplayName}.");

        DateTime now = UtcNow;
        player.Silver -= silverCost;
        dustItem.Quantity -= dustCost;

        if (node == null)
        {
            node = new PlayerMasteryNode
            {
                PlayerId = player.Id,
                OrganizationId = spec.OrganizationId,
                NodeId = spec.NodeId,
                Rank = 1,
                UnlockedUtc = now
            };
            _db.PlayerMasteryNodes.Add(node);
        }
        else
        {
            node.Rank = nextRank;
        }

        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Silver,
            Delta = -silverCost,
            BalanceAfter = player.Silver,
            Reason = $"mastery_unlock:{spec.NodeId}:r{nextRank}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new UnlockMasteryNodeResponse
        {
            NodeId = spec.NodeId,
            NewRank = node.Rank,
            RemainingSilver = player.Silver,
            RemainingRefiningDust = dustItem.Quantity
        };
    }

    // =========================================================================
    // PASS 3: MULTI-PHASE WORLD BOSSES & HEAVEN USURPING CLIMAX
    // =========================================================================

    public async Task<WorldBossActiveDto> GetOrSpawnActiveWorldBossAsync(WorldBossKey defaultBoss = WorldBossKey.BlackPython, CancellationToken ct = default)
    {
        DateTime now = UtcNow;
        var enc = await _db.WorldBossEncounters
            .Where(w => w.Status == WorldBossStatus.Active && w.EndsUtc > now)
            .OrderByDescending(w => w.StartsUtc)
            .FirstOrDefaultAsync(ct);

        if (enc == null)
        {
            var spec = M7ExpansionCatalog.GetWorldBoss(defaultBoss);
            enc = new WorldBossEncounter
            {
                BossKey = spec.Key,
                Phase = 1,
                MaxHp = spec.MaxHp,
                CurrentHp = spec.MaxHp,
                StartsUtc = now,
                EndsUtc = now.AddHours(12),
                Status = WorldBossStatus.Active
            };
            _db.WorldBossEncounters.Add(enc);
            await _db.SaveChangesAsync(ct);
        }

        var bossSpec = M7ExpansionCatalog.GetWorldBoss(enc.BossKey);
        var topRows = await _db.WorldBossRankings.AsNoTracking()
            .Where(r => r.EncounterId == enc.Id)
            .OrderByDescending(r => r.TotalDamage)
            .Take(10)
            .ToListAsync(ct);

        var ids = topRows.Select(r => r.PlayerId).ToList();
        var names = await _db.Players.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName, ct);

        string activeMechanic = enc.Phase == 3 ? bossSpec.Phase3Mechanic
            : (enc.Phase == 2 ? bossSpec.Phase2Mechanic : bossSpec.RequiredMechanicCheck);

        return new WorldBossActiveDto
        {
            EncounterId = enc.Id,
            BossKey = enc.BossKey.ToString(),
            DisplayName = bossSpec.DisplayName,
            RegionId = bossSpec.RegionId,
            Phase = enc.Phase,
            MaxHp = enc.MaxHp,
            CurrentHp = enc.CurrentHp,
            ActivePhaseMechanic = activeMechanic,
            Status = enc.Status.ToString(),
            TopRankings = topRows.Select(r => new WorldBossRankingDto
            {
                PlayerId = r.PlayerId,
                DisplayName = names.TryGetValue(r.PlayerId, out var dn) ? dn : "Cultivator",
                TotalDamage = r.TotalDamage
            }).ToList()
        };
    }

    public async Task<WorldBossAttackResponse> AttackWorldBossAsync(Guid playerId, WorldBossAttackRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        if (req.DurationSeconds < 2.0 || req.TotalDamageDealt <= 0)
            throw new DomainException(422, ErrorCodes.CombatVerificationRejected, "Invalid world boss combat duration or damage.");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var enc = await _db.WorldBossEncounters.FirstOrDefaultAsync(w => w.Id == req.EncounterId, ct)
            ?? throw new DomainException(404, M7ErrorCodes.WorldBossNotActive, "World Boss encounter not found.");

        DateTime now = UtcNow;
        if (enc.Status != WorldBossStatus.Active || now > enc.EndsUtc)
            throw new DomainException(400, M7ErrorCodes.WorldBossNotActive, "World Boss encounter is no longer active.");

        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        var spec = M7ExpansionCatalog.GetWorldBoss(enc.BossKey);

        // Anti-cheat DPS ceiling verification grounded in M0 CombatMath
        double scale = Math.Pow(2.4, player.RealmIndex - 1);
        double estAtk = 48.0 * scale * (1.0 + VipTable.GetTier(player.VipLevel).FlatCombatMultiplier);
        double maxHitPerSec = CombatMath.CalculateDamage(estAtk, 2.6, spec.Defense, isCrit: true, critDamageBonus: 0.75, elemFactionOrExposedBonus: 0.30) * 1.35;
        double observedDps = req.TotalDamageDealt / req.DurationSeconds;
        if (observedDps > maxHitPerSec * 1.20)
            throw new DomainException(422, ErrorCodes.CombatVerificationRejected, $"World Boss DPS {observedDps:0} exceeds verified ceiling {maxHitPerSec * 1.20:0}.");

        // Mechanic check bonus (+10% per verified check up to +30%)
        double mechMult = 1.0 + Math.Min(0.30, Math.Max(0, req.MechanicChecksPassed) * 0.10);

        // Heaven Usurping Grandmaster Climax: dual-faction Investigation Board clue check (+25% resonance bonus!)
        bool hasDualClue = false;
        if (enc.BossKey == WorldBossKey.UsurperGrandmaster)
        {
            hasDualClue = await _db.PlayerInvestigationClues.AnyAsync(
                c => c.PlayerId == player.Id && c.OrthodoxHalfUnlocked && c.CultHalfUnlocked, ct);
            if (hasDualClue) mechMult += 0.25;
        }

        long appliedDmg = Math.Max(1L, (long)Math.Round(req.TotalDamageDealt * mechMult));
        enc.CurrentHp = Math.Max(0L, enc.CurrentHp - appliedDmg);
        enc.Phase = M7ExpansionCatalog.ResolveBossPhase(enc.CurrentHp, enc.MaxHp);
        bool defeated = enc.CurrentHp == 0L;
        if (defeated) enc.Status = WorldBossStatus.Defeated;

        var ranking = await _db.WorldBossRankings.FirstOrDefaultAsync(r => r.EncounterId == enc.Id && r.PlayerId == player.Id, ct);
        if (ranking == null)
        {
            _db.WorldBossRankings.Add(new WorldBossRanking { EncounterId = enc.Id, PlayerId = player.Id, TotalDamage = appliedDmg, UpdatedUtc = now });
        }
        else
        {
            ranking.TotalDamage += appliedDmg;
            ranking.UpdatedUtc = now;
        }

        long silverReward = defeated ? 12_000L : 3_000L;
        long jadeClimax = (enc.BossKey == WorldBossKey.UsurperGrandmaster && (defeated || hasDualClue)) ? 300L : 0L;

        player.Silver += silverReward;
        player.Jade += jadeClimax;
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = player.Id, CurrencyType = CurrencyType.Silver, Delta = silverReward, BalanceAfter = player.Silver, Reason = $"world_boss:{enc.BossKey}", IdempotencyKey = idempotencyKey + "_ag", CreatedUtc = now });
        if (jadeClimax > 0)
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = player.Id, CurrencyType = CurrencyType.Jade, Delta = jadeClimax, BalanceAfter = player.Jade, Reason = $"world_boss_climax:{enc.BossKey}", IdempotencyKey = idempotencyKey + "_jd", CreatedUtc = now });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new WorldBossAttackResponse
        {
            EncounterId = enc.Id,
            VerifiedDamageApplied = appliedDmg,
            NewPhase = enc.Phase,
            RemainingHp = enc.CurrentHp,
            BossDefeated = defeated,
            MechanicBonusMultiplier = mechMult,
            SilverReward = silverReward,
            JadeClimaxBonus = jadeClimax
        };
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginOptionalTransactionAsync(CancellationToken ct)
    {
        if (_db.Database.IsRelational())
            return await _db.Database.BeginTransactionAsync(ct);
        return null;
    }
}
