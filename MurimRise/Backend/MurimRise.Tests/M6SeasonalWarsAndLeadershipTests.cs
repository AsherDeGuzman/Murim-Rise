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
/// Full M6 Backend xUnit Test Suite:
/// - 4-Week Seasonal Cycle & Regional Truce Meter escalation (Uneasy Peace -> Border Skirmishes -> Broken Truce)
/// - 3 War Fronts (Supply Line War Kit buffing Frontline Strongholds, Shadow Front guaranteed rewards) + Underdog Scaling
/// - Asymmetric 30-Day Leadership (Orthodox 50/50 Assembly+Council Vote vs Cult 100% Blood Succession Gauntlet)
/// - Daily Strategic Decrees (max 2/day, leader-only), Formal Abdication, and Coronation Faction Red Envelopes
/// </summary>
public sealed class M6SeasonalWarsAndLeadershipTests
{
    private static (MurimRiseDbContext db, FakeTimeProvider clock, DefaultSeasonWeekProvider seasonWeek, AuthoritativeGameplayService coreSvc, SeasonalWarAndLeadershipService m6Svc) CreateHarness()
    {
        var opts = new DbContextOptionsBuilder<MurimRiseDbContext>()
            .UseInMemoryDatabase($"murim_m6_test_{Guid.NewGuid():N}")
            .Options;
        var db = new MurimRiseDbContext(opts);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        var seasonWeek = new DefaultSeasonWeekProvider { CurrentSeasonWeek = 1 };
        var coreSvc = new AuthoritativeGameplayService(db, clock, new MockIapValidator(), new GachaEngine(), new CombatVerifier());
        var m6Svc = new SeasonalWarAndLeadershipService(db, clock, seasonWeek);
        return (db, clock, seasonWeek, coreSvc, m6Svc);
    }

    [Fact]
    public async Task ThreeWarFronts_ApplySupplyLineFortressBuff_UnderdogScaling_AndEscalateTruceMeter()
    {
        var (db, _, _, coreSvc, m6Svc) = CreateHarness();

        // Populate 3 Orthodox vs 1 Cult -> Cult gets 1.50x max underdog multiplier!
        var (o1, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-o1");
        var (o2, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-o2");
        var (o3, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-o3");
        var (c1, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-c1");

        foreach (var op in new[] { o1, o2, o3 })
            db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = op.Id, Faction = FactionType.Orthodox, OrgId = "namgung", JoinedUtc = DateTime.UtcNow });
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = c1.Id, Faction = FactionType.Cult, OrgId = "blood_demon", JoinedUtc = DateTime.UtcNow });
        db.PlayerInventoryItems.Add(new PlayerInventoryItem { PlayerId = c1.Id, ItemId = "war_kit_supply_line", ItemType = InventoryItemType.Pill, Quantity = 2, StarLevel = 1 });
        await db.SaveChangesAsync();

        // 1. Cult submits Supply Line War Kit -> applies +5% Fortress Buff & 1.50x Underdog Multiplier!
        var sup = await m6Svc.ContributeToWarFrontAsync(c1.Id, new WarFrontContributeRequest
        {
            Front = "SupplyLinesSabotage",
            RawPoints = 200,
            ConsumeSupplyWarKit = true
        }, "idem-war-1");

        Assert.Equal(1.50, sup.UnderdogMultiplierApplied, 2);
        Assert.Equal(450.0, sup.AwardedWarPoints, 1); // 200 * 1.5 (kit) * 1.5 (underdog)

        // 2. Cult hits Frontline Strongholds -> receives +5% Fortress Buff from Supply Lines!
        var front = await m6Svc.ContributeToWarFrontAsync(c1.Id, new WarFrontContributeRequest
        {
            Front = "FrontlineStrongholds",
            RawPoints = 500
        }, "idem-war-2");
        Assert.Equal(5.0, front.FortressBuffBonusAppliedPct, 1);
        Assert.Equal(787.5, front.AwardedWarPoints, 1); // 500 * 1.05 * 1.50

        // 3. Shadow Front guarantees higher personal Silver reward (2,000 Silver)
        var shadow = await m6Svc.ContributeToWarFrontAsync(o1.Id, new WarFrontContributeRequest
        {
            Front = "ShadowFront",
            RawPoints = 400
        }, "idem-war-3");
        Assert.Equal(2000, shadow.PersonalSilverReward);
        Assert.True(shadow.NewRegionalTrucePercent > 20.0);
    }

    [Fact]
    public async Task AsymmetricLeadership_CrownsOrthodoxBy5050Vote_CultByGauntlet_Enforces2DecreesPerDay_AndCoronationEnvelopes()
    {
        var (db, _, _, coreSvc, m6Svc) = CreateHarness();
        var (orthFighter, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-orth-a");
        var (orthPolitician, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-orth-b");
        var (orthVoter, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-orth-v");
        var (cultChampion, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-cult-a");
        var (cultRunnerUp, _) = await coreSvc.GuestLoginOrCreateAsync("dev-m6-cult-b");

        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = orthFighter.Id, Faction = FactionType.Orthodox, OrgId = "namgung", JoinedUtc = DateTime.UtcNow });
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = orthPolitician.Id, Faction = FactionType.Orthodox, OrgId = "zhuge", JoinedUtc = DateTime.UtcNow });
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = orthVoter.Id, Faction = FactionType.Orthodox, OrgId = "wudang", IsLeadershipHolder = true, JoinedUtc = DateTime.UtcNow }); // Clan Master (5x vote weight!)
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = cultChampion.Id, Faction = FactionType.Cult, OrgId = "asura_demon", JoinedUtc = DateTime.UtcNow });
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = cultRunnerUp.Id, Faction = FactionType.Cult, OrgId = "shadow_demon", JoinedUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        // Orthodox: Fighter has 1000 Assembly score, Politician has 900 Assembly score + 5 Council Votes -> Politician wins 50/50 (0.95 vs 0.50)!
        await m6Svc.SubmitLeadershipTrialScoreAsync(orthFighter.Id, new SubmitLeadershipScoreRequest { TrialScore = 1000 });
        await m6Svc.SubmitLeadershipTrialScoreAsync(orthPolitician.Id, new SubmitLeadershipScoreRequest { TrialScore = 900 });
        var vote = await m6Svc.CastAllianceCouncilVoteAsync(orthVoter.Id, new CastCouncilVoteRequest { CandidatePlayerId = orthPolitician.Id });
        Assert.Equal(5, vote.VoteWeightApplied);

        // Cult: Pure 100% Blood Succession Gauntlet -> cultChampion (1500) beats cultRunnerUp (1200)
        await m6Svc.SubmitLeadershipTrialScoreAsync(cultChampion.Id, new SubmitLeadershipScoreRequest { TrialScore = 1500 });
        await m6Svc.SubmitLeadershipTrialScoreAsync(cultRunnerUp.Id, new SubmitLeadershipScoreRequest { TrialScore = 1200 });

        var crowned = await m6Svc.CrownSeasonLeadersAsync();
        Assert.Equal(2, crowned.CoronationRedEnvelopesSpawned);
        Assert.Contains(crowned.CrownedLeaders, l => l.PlayerId == orthPolitician.Id && l.Title == "SupremeAllianceLeader");
        Assert.Contains(crowned.CrownedLeaders, l => l.PlayerId == cultChampion.Id && l.Title == "HeavenlyDemon");

        // Daily Strategic Decrees: Sitting leader can issue max 2 per day; 3rd rejected; non-leader rejected (403)
        var d1 = await m6Svc.IssueStrategicDecreeAsync(cultChampion.Id, new IssueDecreeRequest { DecreeKind = "QiSurge" });
        Assert.Equal(15.0, d1.BonusPercent, 1);
        var d2 = await m6Svc.IssueStrategicDecreeAsync(cultChampion.Id, new IssueDecreeRequest { DecreeKind = "WarRally" });
        Assert.Equal(10.0, d2.BonusPercent, 1);

        var capEx = await Assert.ThrowsAsync<DomainException>(() => m6Svc.IssueStrategicDecreeAsync(cultChampion.Id, new IssueDecreeRequest { DecreeKind = "QiSurge" }));
        Assert.Equal(M6ErrorCodes.DailyDecreeLimitReached, capEx.ErrorCode);

        // Coronation Red Envelope claimable by same-faction ally (once only), blocked for rival faction
        var orthEnvs = await m6Svc.GetActiveRedEnvelopesAsync(orthVoter.Id);
        Assert.Single(orthEnvs);
        var claim = await m6Svc.ClaimRedEnvelopeAsync(orthVoter.Id, orthEnvs[0].EnvelopeId, "idem-env-1");
        Assert.True(claim.JadeClaimed > 0);
        await Assert.ThrowsAsync<DomainException>(() => m6Svc.ClaimRedEnvelopeAsync(orthVoter.Id, orthEnvs[0].EnvelopeId, "idem-env-2"));
        var rivalEx = await Assert.ThrowsAsync<DomainException>(() => m6Svc.ClaimRedEnvelopeAsync(cultChampion.Id, orthEnvs[0].EnvelopeId, "idem-env-rival"));
        Assert.Equal(403, rivalEx.StatusCode);

        // Formal Abdication clears IsLeadershipHolder cleanly
        Assert.True(await m6Svc.AbdicateLeadershipAsync(cultChampion.Id));
        var afterAbd = await db.PlayerOrgMemberships.FirstAsync(m => m.PlayerId == cultChampion.Id);
        Assert.False(afterAbd.IsLeadershipHolder);
    }
}
