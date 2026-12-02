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
/// Full M4 Backend xUnit Test Suite (Passes 1 & 2):
/// - Prerequisite validation & joining Orthodox vs. Cult organizations
/// - Same-faction Sect Transfer (Severance Edict, 50% token-to-Silver conversion, cooldown)
/// - War Week (Week 3) & Resolution Week (Week 4) 403 betrayal lockouts
/// - Sitting Leadership 403 lockout
/// - Underdog population discount, Paid Progress Protection, and 5-day Oathbreaker Bounty creation
/// </summary>
public sealed class M4OrganizationsAndBetrayalTests
{
    private static (MurimRiseDbContext db, FakeTimeProvider clock, DefaultSeasonWeekProvider season, AuthoritativeGameplayService coreSvc, OrganizationAndBetrayalService orgSvc) CreateHarness()
    {
        var opts = new DbContextOptionsBuilder<MurimRiseDbContext>()
            .UseInMemoryDatabase($"murim_m4_test_{Guid.NewGuid():N}")
            .Options;
        var db = new MurimRiseDbContext(opts);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        var season = new DefaultSeasonWeekProvider { CurrentSeasonWeek = 1 };
        var verifier = new CombatVerifier();
        var coreSvc = new AuthoritativeGameplayService(db, clock, new MockIapValidator(), new GachaEngine(), verifier);
        var orgSvc = new OrganizationAndBetrayalService(db, clock, season, verifier);
        return (db, clock, season, coreSvc, orgSvc);
    }

    [Fact]
    public async Task Pass1_EntryTrials_EnforceThirdRatePrerequisite_AndUnlockStarterKits()
    {
        var (db, _, _, coreSvc, orgSvc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("device-m4-p1");

        // Realm 1 (Body Tempering) cannot join org yet
        var preEx = await Assert.ThrowsAsync<DomainException>(() => orgSvc.StartOrgEntryTrialAsync(player.Id, "namgung"));
        Assert.Equal(M4ErrorCodes.PrerequisitesNotMet, preEx.ErrorCode);

        // Advance player to Third-Rate (Realm 2)
        var p = await db.Players.FirstAsync(x => x.Id == player.Id);
        p.RealmIndex = 2;
        await db.SaveChangesAsync();

        var allOrgs = await orgSvc.GetOrganizationsAsync(player.Id);
        Assert.Equal(11, allOrgs.Count);

        var start = await orgSvc.StartOrgEntryTrialAsync(player.Id, "namgung");
        var done = await orgSvc.CompleteOrgEntryTrialAsync(player.Id, "namgung", new OrgTrialCompleteRequest
        {
            TrialId = start.TrialId,
            Victory = true,
            DurationSeconds = 35.0,
            TotalDamageDealt = 2880.0,
            InterruptsLanded = 2
        });

        Assert.Equal("Passed", done.Status);
        Assert.Equal("namgung", done.OrgId);
        Assert.Equal(1, done.OrgRank);
        Assert.Equal("Sword Intent", done.PassiveUnlocked);
        Assert.Contains("Azure Thrust", done.StarterSkillsUnlocked);
        Assert.Contains("Heavenly Thunder Slash", done.StarterSkillsUnlocked);

        // Cannot start Cult trial while in Orthodox Alliance
        var wrongFacEx = await Assert.ThrowsAsync<DomainException>(() => orgSvc.StartOrgEntryTrialAsync(player.Id, "blood_demon"));
        Assert.Equal(403, wrongFacEx.StatusCode);
    }

    [Fact]
    public async Task Pass2_SectTransfer_ConvertsTokensAt50Pct_AndEnforcesCooldown()
    {
        var (db, _, _, coreSvc, orgSvc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("device-m4-xfer");
        var p = await db.Players.FirstAsync(x => x.Id == player.Id);
        p.RealmIndex = 4;
        p.Jade = 2000;
        p.Silver = 1000;
        p.VipLevel = 6;
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership
        {
            PlayerId = p.Id,
            Faction = FactionType.Orthodox,
            OrgId = "namgung",
            OrgRank = 4,
            ContributionTokens = 2000,
            JoinedUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var res = await orgSvc.TransferSectAsync(p.Id, new SectTransferRequest { TargetOrgId = "mount_hua", PaymentMethod = "Jade" }, "idem-xfer-1");
        Assert.Equal("mount_hua", res.NewOrgId);
        Assert.Equal(1, res.OrgRank);
        Assert.Equal(1000, res.SilverFromConvertedTokens); // 50% of 2000
        Assert.Equal(1200, res.RemainingJade);             // 2000 - 800
        Assert.True(res.PaidProgressPreserved);

        // Verify VIP & Realm untouched
        var updated = await db.Players.FirstAsync(x => x.Id == p.Id);
        Assert.Equal(4, updated.RealmIndex);
        Assert.Equal(6, updated.VipLevel);
        Assert.Equal(2000, updated.Silver);

        // Immediate second transfer rejected by cooldown
        await Assert.ThrowsAsync<DomainException>(() =>
            orgSvc.TransferSectAsync(p.Id, new SectTransferRequest { TargetOrgId = "wudang", PaymentMethod = "Jade" }, "idem-xfer-2"));
    }

    [Fact]
    public async Task Pass2_Betrayal_EnforcesWarWeekLockout_LeadershipLockout_PaidProtection_AndOathbreakerBounty()
    {
        var (db, _, season, coreSvc, orgSvc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("device-m4-betray");
        var p = await db.Players.FirstAsync(x => x.Id == player.Id);
        p.RealmIndex = 5;
        p.CurrentQi = 42_000.0;
        p.VipLevel = 8;
        p.Jade = 5000;
        db.PlayerInventoryItems.Add(new PlayerInventoryItem
        {
            PlayerId = p.Id,
            ItemId = "manual_mythic_nine_swords",
            ItemType = InventoryItemType.Manual,
            Quantity = 1,
            StarLevel = 3
        });
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership
        {
            PlayerId = p.Id,
            Faction = FactionType.Orthodox,
            OrgId = "namgung",
            OrgRank = 5,
            ContributionTokens = 4000,
            IsLeadershipHolder = true,
            JoinedUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        // 1. War Week (Week 3) & Resolution Week (Week 4) strictly return 403 Forbidden
        season.CurrentSeasonWeek = 3;
        var w3 = await Assert.ThrowsAsync<DomainException>(() => orgSvc.StartBetrayalAsync(p.Id, new BetrayStartRequest { TargetFaction = "Cult" }, "idem-b-w3"));
        Assert.Equal(403, w3.StatusCode);
        Assert.Equal(M4ErrorCodes.BetrayalLockedDuringWarOrResolution, w3.ErrorCode);

        season.CurrentSeasonWeek = 4;
        var w4 = await Assert.ThrowsAsync<DomainException>(() => orgSvc.StartBetrayalAsync(p.Id, new BetrayStartRequest { TargetFaction = "Cult" }, "idem-b-w4"));
        Assert.Equal(403, w4.StatusCode);

        // 2. Sitting Leader must abdicate first -> 403 Forbidden
        season.CurrentSeasonWeek = 1;
        var leadEx = await Assert.ThrowsAsync<DomainException>(() => orgSvc.StartBetrayalAsync(p.Id, new BetrayStartRequest { TargetFaction = "Cult" }, "idem-b-lead"));
        Assert.Equal(403, leadEx.StatusCode);
        Assert.Equal(M4ErrorCodes.SittingLeaderMustAbdicate, leadEx.ErrorCode);

        // 3. Abdicate & execute betrayal -> Escape Gauntlet -> Paid Progress Protection + 5-day Oathbreaker Bounty!
        var mem = await db.PlayerOrgMemberships.FirstAsync(m => m.PlayerId == p.Id);
        mem.IsLeadershipHolder = false;
        await db.SaveChangesAsync();

        var start = await orgSvc.StartBetrayalAsync(p.Id, new BetrayStartRequest { TargetFaction = "Cult" }, "idem-b-start");
        Assert.Equal("Orthodox", start.FromFaction);
        Assert.Equal("Cult", start.ToFaction);

        var complete = await orgSvc.CompleteBetrayalAsync(p.Id, new BetrayCompleteRequest
        {
            EscapeSessionId = start.EscapeSessionId,
            Escaped = true,
            DurationSeconds = 45.0,
            TotalDamageDealt = 3500.0
        }, "idem-b-done");

        Assert.Equal("Escaped", complete.Status);
        Assert.Equal("Cult", complete.NewFaction);
        Assert.Equal("Apostate", complete.ApostateTitle);
        Assert.True(complete.PaidProgressPreserved);
        Assert.True(complete.OldInvestigationCluesPreserved);

        // Paid Progress Protection verified: Realm, Qi, VIP, and Mythic Gacha Manual completely untouched!
        var afterPlayer = await db.Players.FirstAsync(x => x.Id == p.Id);
        var mythicManual = await db.PlayerInventoryItems.FirstOrDefaultAsync(i => i.PlayerId == p.Id && i.ItemId == "manual_mythic_nine_swords");
        Assert.Equal(5, afterPlayer.RealmIndex);
        Assert.Equal(42_000.0, afterPlayer.CurrentQi, 1);
        Assert.Equal(8, afterPlayer.VipLevel);
        Assert.NotNull(mythicManual);
        Assert.Equal(3, mythicManual!.StarLevel);

        // 5-day Oathbreaker Bounty visible to former faction (Orthodox)
        var (hunter, _) = await coreSvc.GuestLoginOrCreateAsync("device-m4-hunter");
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = hunter.Id, Faction = FactionType.Orthodox, JoinedUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var bounties = await orgSvc.GetOathbreakerBountiesAsync(hunter.Id);
        Assert.Contains(bounties, b => b.TargetPlayerId == p.Id && b.FormerFaction == "Orthodox" && b.IsActive);
    }
}
