using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Core.Formulas;
using MurimRise.Domain.Entities;
using MurimRise.Domain.Services;
using MurimRise.Infrastructure.Iap;
using MurimRise.Infrastructure.Persistence;
using MurimRise.Infrastructure.Services;
using Xunit;

namespace MurimRise.Tests;

/// <summary>
/// Full M3 Authoritative Backend & Monetization Core xUnit Test Suite (Passes 1-5).
/// </summary>
public sealed class M3AuthoritativeBackendTests
{
    private static (MurimRiseDbContext db, FakeTimeProvider clock, AuthoritativeGameplayService svc) CreateHarness()
    {
        var opts = new DbContextOptionsBuilder<MurimRiseDbContext>()
            .UseInMemoryDatabase($"murim_test_{Guid.NewGuid():N}")
            .Options;
        var db = new MurimRiseDbContext(opts);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        var svc = new AuthoritativeGameplayService(db, clock, new MockIapValidator(), new GachaEngine(), new CombatVerifier());
        return (db, clock, svc);
    }

    // --- PASS 1: Auth & Profile Persistence ---
    [Fact]
    public async Task Pass1_GuestLogin_CreatesAndReusesAccountProfile()
    {
        var (_, _, svc) = CreateHarness();
        var (p1, isNew1) = await svc.GuestLoginOrCreateAsync("device-alpha-01");
        Assert.True(isNew1);

        var (p2, isNew2) = await svc.GuestLoginOrCreateAsync("device-alpha-01");
        Assert.False(isNew2);
        Assert.Equal(p1.Id, p2.Id);

        var profile = await svc.GetProfileAsync(p1.Id);
        Assert.Equal(1, profile.RealmIndex);
        Assert.Equal(1, profile.SubStage);
        Assert.Equal(2.0, profile.QiPerSec, 3);
    }

    // --- PASS 2: Cultivation & Deterministic Offline Claims (1h, 4h, 24h) ---
    [Fact]
    public async Task Pass2_OfflineClaim_Simulates1h4h24h_ClampsToCap_AndBlocksPeakRefine()
    {
        var (_, clock, svc) = CreateHarness();
        var (player, _) = await svc.GuestLoginOrCreateAsync("device-cult-02");

        // 1 hour away -> 2 Qi/s * 3600s * 0.85 = 6,120 Qi
        clock.Advance(TimeSpan.FromHours(1));
        var claim1h = await svc.ClaimOfflineAsync(player.Id);
        Assert.Equal(3600, claim1h.CappedSeconds, 1);
        Assert.Equal(0.85, claim1h.Efficiency, 4);
        Assert.Equal(6120.0, claim1h.QiEarned, 1);

        // 24 hours away at Realm 1 (4h cap) -> clamped strictly to 14,400s
        clock.Advance(TimeSpan.FromHours(24));
        var claim24h = await svc.ClaimOfflineAsync(player.Id);
        Assert.Equal(4 * 3600, claim24h.CappedSeconds, 1);
        Assert.Equal(2.0 * 14400 * 0.85, claim24h.QiEarned, 1);

        // Refine Early(1) -> Middle(2) -> Late(3) -> Peak(4)
        var r2 = await svc.RefineSubStageAsync(player.Id);
        Assert.Equal(2, r2.SubStage);
        var r3 = await svc.RefineSubStageAsync(player.Id);
        Assert.Equal(3, r3.SubStage);
        var r4 = await svc.RefineSubStageAsync(player.Id);
        Assert.Equal(4, r4.SubStage);

        // Refining at Peak must be rejected (requires Breakthrough Trial)
        var ex = await Assert.ThrowsAsync<DomainException>(() => svc.RefineSubStageAsync(player.Id));
        Assert.Equal(ErrorCodes.PeakRequiresBreakthrough, ex.ErrorCode);
    }

    // --- PASS 3: Immutable Ledger, VIP Drip & Mockable IAP ---
    [Fact]
    public async Task Pass3_IapVerify_AppliesFirstBuyDouble_GrantsVipXp_AndRejectsDuplicateReceipt()
    {
        var (_, _, svc) = CreateHarness();
        var (player, _) = await svc.GuestLoginOrCreateAsync("device-iap-03");

        // Daily VIP drip: 15 XP/day
        var drip = await svc.ClaimDailyVipAsync(player.Id, "idem-drip-1");
        Assert.Equal(15, drip.VipXpGranted);
        await Assert.ThrowsAsync<DomainException>(() => svc.ClaimDailyVipAsync(player.Id, "idem-drip-2"));

        // First buy of jade_pack_60 ($1.00): 2x Jade (120) + 60 VIP XP -> VIP 1 reached (75 XP >= 60)
        var iap1 = await svc.VerifyIapAsync(player.Id, new IapVerifyRequest
        {
            Platform = "Mock",
            ProductId = "jade_pack_60",
            ReceiptToken = "mock-rcpt-001"
        }, "idem-iap-1");

        Assert.True(iap1.WasFirstPurchaseBonus);
        Assert.Equal(120, iap1.JadeGranted);
        Assert.Equal(60, iap1.VipXpGranted);
        Assert.Equal(1, iap1.VipLevel);

        // Duplicate receipt must be rejected (409 Conflict)
        var dupEx = await Assert.ThrowsAsync<DomainException>(() => svc.VerifyIapAsync(player.Id, new IapVerifyRequest
        {
            Platform = "Mock",
            ProductId = "jade_pack_60",
            ReceiptToken = "mock-rcpt-001"
        }, "idem-iap-dup"));
        Assert.Equal(ErrorCodes.DuplicateReceipt, dupEx.ErrorCode);

        // Second buy with new receipt gets standard 60 Jade (no 2x bonus)
        var iap2 = await svc.VerifyIapAsync(player.Id, new IapVerifyRequest
        {
            Platform = "Mock",
            ProductId = "jade_pack_60",
            ReceiptToken = "mock-rcpt-002"
        }, "idem-iap-2");
        Assert.False(iap2.WasFirstPurchaseBonus);
        Assert.Equal(60, iap2.JadeGranted);

        var ledger = await svc.GetLedgerAsync(player.Id, 50);
        Assert.True(ledger.Count >= 5);
    }

    // --- PASS 4: Gacha 10,000-Pull Distribution, Exact Hard Pity & Balance Safety ---
    [Fact]
    public void Pass4_GachaEngine_10000PullDistribution_AndHardPityGuarantees()
    {
        var engine = new GachaEngine();
        var pity = new GachaPityState { BannerId = GachaTables.FeaturedLimitedBanner.BannerId };

        int totalMythic = 0;
        int totalFeatured = 0;
        int totalLeg = 0;
        int maxLegStreak = 0;
        int maxMythStreak = 0;

        for (int batch = 0; batch < 1000; batch++) // 10,000 pulls (1,000 x 10-pulls)
        {
            var results = engine.RollBatch("featured_limited", 10, pity);
            Assert.Equal(10, results.Count);
            Assert.Contains(results, r => r.Item.Rarity != GachaRarity.Rare); // 10-pull Epic+ guarantee

            foreach (var r in results)
            {
                if (r.Item.Rarity == GachaRarity.MythicFeatured) { totalMythic++; totalFeatured++; }
                else if (r.Item.Rarity == GachaRarity.MythicStandard) totalMythic++;
                else if (r.Item.Rarity == GachaRarity.Legendary) totalLeg++;
            }

            maxLegStreak = Math.Max(maxLegStreak, pity.PullsSinceLegendary);
            maxMythStreak = Math.Max(maxMythStreak, pity.PullsSinceMythic);
        }

        Assert.InRange(totalMythic, 100, 260);       // Effective rate ~1.6-1.7% with 100 hard pity
        Assert.True(totalFeatured >= totalMythic / 2); // 50/50 + guaranteed next featured
        Assert.InRange(totalLeg, 350, 650);
        Assert.True(maxLegStreak < 50);
        Assert.True(maxMythStreak < 100);
    }

    [Fact]
    public async Task Pass4_GachaPull_DeductsExactJade_AndNeverAllowsNegativeBalance()
    {
        var (db, _, svc) = CreateHarness();
        var (player, _) = await svc.GuestLoginOrCreateAsync("device-gacha-04");
        var entity = await db.Players.FirstAsync(p => p.Id == player.Id);
        entity.Jade = 1500;
        await db.SaveChangesAsync();

        var pull1 = await svc.PullGachaAsync(player.Id, new GachaPullRequest { BannerId = "featured_limited", Count = 10 }, "idem-gacha-1");
        Assert.Equal(0, pull1.RemainingJade);
        Assert.Equal(10, pull1.Results.Count);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            svc.PullGachaAsync(player.Id, new GachaPullRequest { BannerId = "featured_limited", Count = 10 }, "idem-gacha-2"));
        Assert.Equal(ErrorCodes.InsufficientJade, ex.ErrorCode);
    }

    // --- PASS 5: Combat Verification, Breakthrough, Defeat Recovery & Anti-Cheat ---
    [Fact]
    public async Task Pass5_BreakthroughTrial_VerifiesManualClear_DefeatRecovery_AndRejectsCheats()
    {
        var (db, clock, svc) = CreateHarness();
        var (player, _) = await svc.GuestLoginOrCreateAsync("device-trial-05");

        // Advance to Peak (SubStage 4) with enough Qi
        var entity = await db.Players.FirstAsync(p => p.Id == player.Id);
        entity.SubStage = 4;
        entity.CurrentQi = 500.0;
        await db.SaveChangesAsync();

        // 1. Start trial & test Anti-Cheat rejection of speed-hack / forged DPS
        var startCheat = await svc.StartBreakthroughTrialAsync(player.Id);
        var cheatEx = await Assert.ThrowsAsync<DomainException>(() => svc.CompleteBreakthroughTrialAsync(player.Id, new TrialCompleteRequest
        {
            TrialSessionId = startCheat.TrialSessionId,
            Outcome = "Victory",
            DurationSeconds = 0.8,
            TotalDamageDealt = 999_999,
            InterruptsLanded = 0
        }));
        Assert.Equal(422, cheatEx.StatusCode);
        Assert.Equal(ErrorCodes.CombatVerificationRejected, cheatEx.ErrorCode);

        // 2. Start trial & submit valid Defeat -> 0 Qi lost, 30-min Meridian Recovery, recover with Calming Pill
        var startDefeat = await svc.StartBreakthroughTrialAsync(player.Id);
        var defeatRes = await svc.CompleteBreakthroughTrialAsync(player.Id, new TrialCompleteRequest
        {
            TrialSessionId = startDefeat.TrialSessionId,
            Outcome = "Defeat",
            DurationSeconds = 35.0,
            TotalDamageDealt = 900.0,
            InterruptsLanded = 1
        });
        Assert.Equal("Failed", defeatRes.Status);
        Assert.Equal(500.0, defeatRes.CurrentQi, 1);
        Assert.NotNull(defeatRes.MeridianRecoveryUntilUtc);

        var recov = await svc.RecoverMeridiansAsync(player.Id, new TrialRecoverRequest { Method = "CalmingPill" }, "idem-rec-1");
        Assert.True(recov.Recovered);
        Assert.Equal(1, recov.RemainingCalmingPills);

        // 3. Start trial & submit legitimate manual victory (with 2 interrupts) -> advances to Third-Rate (Realm 2, SubStage 1)
        var startWin = await svc.StartBreakthroughTrialAsync(player.Id);
        var winRes = await svc.CompleteBreakthroughTrialAsync(player.Id, new TrialCompleteRequest
        {
            TrialSessionId = startWin.TrialSessionId,
            Outcome = "Victory",
            DurationSeconds = 42.0,
            TotalDamageDealt = startWin.BossConfig.BossMaxHp,
            InterruptsLanded = 2,
            SkillsCast = new List<SkillCastRecordDto>
            {
                new() { SkillId = "skill_1", CastAtSeconds = 5.0, CooldownSeconds = 6.0 },
                new() { SkillId = "skill_1", CastAtSeconds = 12.0, CooldownSeconds = 6.0 },
                new() { SkillId = "skill_1", CastAtSeconds = 19.0, CooldownSeconds = 6.0 }
            }
        });
        Assert.Equal("Passed", winRes.Status);
        Assert.Equal(2, winRes.RealmIndex);
        Assert.Equal(1, winRes.SubStage);
        Assert.Equal(0.0, winRes.CurrentQi, 1);
    }
}
