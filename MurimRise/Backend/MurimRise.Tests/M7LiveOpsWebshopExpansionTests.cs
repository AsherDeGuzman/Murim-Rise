using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Domain.Entities;
using MurimRise.Domain.Services;
using MurimRise.Infrastructure.Iap;
using MurimRise.Infrastructure.Persistence;
using MurimRise.Infrastructure.Services;
using Xunit;

namespace MurimRise.Tests;

/// <summary>
/// Full M7 Backend xUnit Test Suite (Passes 1-3):
/// - Pass 1: DTC Webshop HMAC-SHA256 verification, +10-15% bonus Jade, $1 = 60 VIP XP, unified currency_ledger,
///   provider_event_id idempotent deduplication, and TimeProvider LiveOps Event Pass scheduler & claims.
/// - Pass 2: Expanded Organization Mastery Trees (Tier-2/Tier-3 Secret Arts) with realm gate, cost deduction,
///   and non-destructive suspension across M4 Sect Transfers / Betrayals.
/// - Pass 3: Multi-Phase World Bosses (100% -> 60% -> 25% -> 0%), anti-cheat DPS rejection (422),
///   mechanic check bonus multiplier, and Heaven Usurping Grandmaster dual-faction Investigation Board clue check.
/// </summary>
public sealed class M7LiveOpsWebshopExpansionTests
{
    private const string TestWebhookSecret = "MurimRise_Test_HMAC_Secret_2026!";

    private static (
        MurimRiseDbContext db,
        FakeTimeProvider clock,
        AuthoritativeGameplayService coreSvc,
        LiveOpsWebshopExpansionService m7Svc) CreateHarness()
    {
        var opts = new DbContextOptionsBuilder<MurimRiseDbContext>()
            .UseInMemoryDatabase($"murim_m7_test_{Guid.NewGuid():N}")
            .Options;
        var db = new MurimRiseDbContext(opts);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        var coreSvc = new AuthoritativeGameplayService(db, clock, new MockIapValidator(), new GachaEngine(), new CombatVerifier());
        var m7Svc = new LiveOpsWebshopExpansionService(db, clock, new WebshopSecurityOptions { WebhookSecret = TestWebhookSecret });
        return (db, clock, coreSvc, m7Svc);
    }

    [Fact]
    public async Task WebshopWebhook_EnforcesHmac_GrantsBonusJadeAndVipXp_UnifiedLedger_AndDeduplicates()
    {
        var (db, _, coreSvc, m7Svc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m7-webshop");

        var req = new WebshopWebhookRequest
        {
            Provider = "Stripe",
            ProviderEventId = "evt_stripe_999001",
            PlayerId = player.Id,
            SkuId = "jade_chest_4999",
            UsdCents = 4999 // $49.99 -> >= $20 gets +15% web bonus Jade!
        };
        string rawJson = JsonSerializer.Serialize(req);

        // 1. Tampered/invalid HMAC signature must fail with 401
        var badEx = await Assert.ThrowsAsync<DomainException>(
            () => m7Svc.FulfillWebshopWebhookAsync(rawJson, "sha256=deadbeef", req));
        Assert.Equal(401, badEx.StatusCode);
        Assert.Equal(M7ErrorCodes.InvalidWebhookSignature, badEx.ErrorCode);

        // 2. Valid HMAC-SHA256 signature credits Base Jade + 15% Web Bonus Jade + $1 = 60 VIP XP
        string validSig = "sha256=" + LiveOpsWebshopExpansionService.ComputeHmacSha256Hex(rawJson, TestWebhookSecret);
        var first = await m7Svc.FulfillWebshopWebhookAsync(rawJson, validSig, req);

        Assert.True(first.Fulfilled);
        Assert.False(first.WasDuplicate);
        Assert.Equal(2999, first.BaseJadeGranted);
        Assert.Equal(450, first.BonusJadeGranted); // 15% of 2999 rounded away from zero
        Assert.Equal(2999, first.VipXpGranted);    // $49.99 * 60 VIP XP
        Assert.True(first.NewVipLevel >= 5);

        // Verify unified currency_ledger recorded both Jade and VipXp entries
        var ledger = await db.CurrencyLedger.Where(l => l.PlayerId == player.Id).ToListAsync();
        Assert.Contains(ledger, l => l.CurrencyType == CurrencyType.Jade && l.Delta == 3449 && l.Reason.StartsWith("webshop:Stripe:"));
        Assert.Contains(ledger, l => l.CurrencyType == CurrencyType.VipXp && l.Delta == 2999 && l.Reason.StartsWith("webshop_vip:Stripe:"));

        // 3. Replaying exact same provider_event_id is idempotent (WasDuplicate = true, no double credit!)
        var replay = await m7Svc.FulfillWebshopWebhookAsync(rawJson, validSig, req);
        Assert.True(replay.Fulfilled);
        Assert.True(replay.WasDuplicate);

        var updatedPlayer = await db.Players.FirstAsync(p => p.Id == player.Id);
        Assert.Equal(3449, updatedPlayer.Jade);
        Assert.Equal(2999, updatedPlayer.VipXp);
    }

    [Fact]
    public async Task LiveOpsEventScheduler_ActivatesByTimeProvider_AndClaimsFreePlusPremiumTrack()
    {
        var (db, clock, coreSvc, m7Svc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m7-liveops");

        // Auto-seeds default active Black Wind Expedition Mini Pass
        var active = await m7Svc.GetActiveLiveOpsEventsAsync(player.Id);
        Assert.Single(active);
        var ev = active[0];
        Assert.Equal("mini_pass_black_wind_01", ev.EventKey);

        // Award player 250 event points + unlock Premium Pass track
        db.PlayerEventProgress.Add(new PlayerEventProgress
        {
            EventId = ev.EventId,
            PlayerId = player.Id,
            Points = 250,
            HasPremiumPass = true,
            ClaimedTiersJson = "[]",
            UpdatedUtc = clock.GetUtcNow().UtcDateTime
        });
        await db.SaveChangesAsync();

        // Claim Tier 2 (requires 200 pts -> Free 60 Jade + Premium 180 Jade = 240 Jade, 3000 Silver)
        var claimed = await m7Svc.ClaimLiveOpsTierAsync(player.Id, ev.EventKey, new ClaimLiveOpsTierRequest { Tier = 2 }, "idem-lo-1");
        Assert.Equal(240, claimed.JadeGranted);
        Assert.Equal(3000, claimed.SilverGranted);
        Assert.True(claimed.IncludedPremiumTrack);

        // Duplicate claim of Tier 2 fails with 409
        var dup = await Assert.ThrowsAsync<DomainException>(
            () => m7Svc.ClaimLiveOpsTierAsync(player.Id, ev.EventKey, new ClaimLiveOpsTierRequest { Tier = 2 }, "idem-lo-2"));
        Assert.Equal(409, dup.StatusCode);
        Assert.Equal(M7ErrorCodes.EventTierAlreadyClaimed, dup.ErrorCode);

        // Tier 3 (needs 300 pts, player has 250) fails with 400
        var lowPts = await Assert.ThrowsAsync<DomainException>(
            () => m7Svc.ClaimLiveOpsTierAsync(player.Id, ev.EventKey, new ClaimLiveOpsTierRequest { Tier = 3 }, "idem-lo-3"));
        Assert.Equal(M7ErrorCodes.InsufficientEventPoints, lowPts.ErrorCode);
    }

    [Fact]
    public async Task MasteryTree_EnforcesRealmGate_UnlocksSecretArts_AndPreservesSuspendedRanksOnOrgTransfer()
    {
        var (db, _, coreSvc, m7Svc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m7-mastery");

        // Join Namgung Clan at Realm 3 (below Tier-2 Realm 4 requirement)
        var trackedPlayer = await db.Players.FirstAsync(p => p.Id == player.Id);
        trackedPlayer.RealmIndex = 3;
        trackedPlayer.Silver = 100_000;
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = player.Id, Faction = FactionType.Orthodox, OrgId = "namgung", JoinedUtc = DateTime.UtcNow });
        db.PlayerInventoryItems.Add(new PlayerInventoryItem { PlayerId = player.Id, ItemId = "refining_dust", ItemType = InventoryItemType.Material, Quantity = 200, StarLevel = 1 });
        await db.SaveChangesAsync();

        // 1. Realm 3 rejected for Tier-2 Secret Art (requires Realm 4)
        var gateEx = await Assert.ThrowsAsync<DomainException>(
            () => m7Svc.UnlockOrUpgradeMasteryNodeAsync(player.Id, new UnlockMasteryNodeRequest { NodeId = "namgung_t2_sky_cleaver" }, "idem-m-1"));
        Assert.Equal(M7ErrorCodes.MasteryRealmRequirementNotMet, gateEx.ErrorCode);

        // 2. Advance to Realm 5 -> Unlock Rank 1 & Upgrade to Rank 2
        trackedPlayer.RealmIndex = 5;
        await db.SaveChangesAsync();

        var r1 = await m7Svc.UnlockOrUpgradeMasteryNodeAsync(player.Id, new UnlockMasteryNodeRequest { NodeId = "namgung_t2_sky_cleaver" }, "idem-m-2");
        Assert.Equal(1, r1.NewRank);

        var r2 = await m7Svc.UnlockOrUpgradeMasteryNodeAsync(player.Id, new UnlockMasteryNodeRequest { NodeId = "namgung_t2_sky_cleaver" }, "idem-m-3");
        Assert.Equal(2, r2.NewRank);

        // 3. Simulate M4 Sect Transfer to Mount Hua -> Namgung Mastery Node must be SUSPENDED, NEVER deleted!
        var mem = await db.PlayerOrgMemberships.FirstAsync(m => m.PlayerId == player.Id);
        mem.OrgId = "mount_hua";
        await db.SaveChangesAsync();

        var treeAfterTransfer = await m7Svc.GetMasteryTreeAsync(player.Id);
        var suspendedNamgung = Assert.Single(treeAfterTransfer, n => n.NodeId == "namgung_t2_sky_cleaver");
        Assert.True(suspendedNamgung.IsSuspended);
        Assert.Equal(2, suspendedNamgung.CurrentRank);
        Assert.Contains(treeAfterTransfer, n => n.OrganizationId == "mount_hua" && !n.IsSuspended);

        // 4. Rejoining Namgung immediately restores active Rank 2 without repurchasing!
        mem.OrgId = "namgung";
        await db.SaveChangesAsync();

        var treeAfterRejoin = await m7Svc.GetMasteryTreeAsync(player.Id);
        var restored = Assert.Single(treeAfterRejoin, n => n.NodeId == "namgung_t2_sky_cleaver");
        Assert.False(restored.IsSuspended);
        Assert.Equal(2, restored.CurrentRank);
    }

    [Fact]
    public async Task MultiPhaseWorldBoss_TransitionsPhases_RejectsCheatDps_AndAwardsDualClueClimaxBonus()
    {
        var (db, _, coreSvc, m7Svc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m7-boss");

        // Promote to Realm 9 (Heavenly Sovereign) for endgame Secret Summit World Boss
        var tracked = await db.Players.FirstAsync(p => p.Id == player.Id);
        tracked.RealmIndex = 9;
        tracked.VipLevel = 8;
        // Unlock dual-faction Investigation Board clue (both Orthodox & Cult halves!)
        db.PlayerInvestigationClues.Add(new PlayerInvestigationClue
        {
            PlayerId = player.Id,
            ClueKey = "sealed_alliance_edict",
            OrthodoxHalfUnlocked = true,
            CultHalfUnlocked = true,
            SynthesizedUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        // Spawn Heaven Usurping Grandmaster (MaxHp = 10,000,000)
        var boss = await m7Svc.GetOrSpawnActiveWorldBossAsync(WorldBossKey.UsurperGrandmaster);
        Assert.Equal(1, boss.Phase);
        Assert.Equal(10_000_000, boss.MaxHp);

        // 1. Absurd cheated DPS must fail with HTTP 422
        var cheatEx = await Assert.ThrowsAsync<DomainException>(
            () => m7Svc.AttackWorldBossAsync(player.Id, new WorldBossAttackRequest
            {
                EncounterId = boss.EncounterId,
                DurationSeconds = 5.0,
                TotalDamageDealt = 999_999_999,
                MechanicChecksPassed = 3
            }, "idem-wb-cheat"));
        Assert.Equal(422, cheatEx.StatusCode);
        Assert.Equal(ErrorCodes.CombatVerificationRejected, cheatEx.ErrorCode);

        // 2. Valid Attack #1 with 2 mechanic checks (+20%) + Dual-Faction Clue (+25% -> 1.45x multiplier!)
        // Deals 4,000,000 raw * 1.45 = 5,800,000 -> Remaining 4,200,000 / 10,000,000 (42% -> Phase 2!)
        var atk1 = await m7Svc.AttackWorldBossAsync(player.Id, new WorldBossAttackRequest
        {
            EncounterId = boss.EncounterId,
            DurationSeconds = 100.0,
            TotalDamageDealt = 4_000_000,
            MechanicChecksPassed = 2
        }, "idem-wb-1");

        Assert.Equal(1.45, atk1.MechanicBonusMultiplier, 2);
        Assert.Equal(5_800_000, atk1.VerifiedDamageApplied);
        Assert.Equal(2, atk1.NewPhase);
        Assert.False(atk1.BossDefeated);
        Assert.Equal(300, atk1.JadeClimaxBonus); // Dual-faction Investigation resonance bonus!

        // 3. Valid Attack #2 pushes below 25% -> Phase 3, then finishes boss (0 HP -> Defeated!)
        var atk2 = await m7Svc.AttackWorldBossAsync(player.Id, new WorldBossAttackRequest
        {
            EncounterId = boss.EncounterId,
            DurationSeconds = 60.0,
            TotalDamageDealt = 2_000_000,
            MechanicChecksPassed = 1 // +10% + 25% = 1.35x -> 2,700,000 -> Remaining 1,500,000 / 10,000,000 (15% -> Phase 3!)
        }, "idem-wb-2");
        Assert.Equal(3, atk2.NewPhase);
        Assert.False(atk2.BossDefeated);

        var atk3 = await m7Svc.AttackWorldBossAsync(player.Id, new WorldBossAttackRequest
        {
            EncounterId = boss.EncounterId,
            DurationSeconds = 40.0,
            TotalDamageDealt = 1_200_000,
            MechanicChecksPassed = 2 // 1.45x -> 1,740,000 -> Defeated!
        }, "idem-wb-3");
        Assert.True(atk3.BossDefeated);
        Assert.Equal(0, atk3.RemainingHp);
        Assert.Equal(12_000, atk3.SilverReward);
    }
}
