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
/// Full M5 Backend xUnit Test Suite:
/// - 3 Crafting Stations (VIP queue slots, Organization Synergy speed bonus, timed claim)
/// - Martial Exchange Anti-RMT (Selling gate, account-bound block, +/-30% price bands, anonymous lowest-price-first matching, VIP tax sink, Bind-on-Purchase re-list block, 0 VIP XP from trades)
/// - Heaven Usurping Investigation Board (cross-faction clue persistence on betrayal) & Co-op Boss raid payouts
/// </summary>
public sealed class M5EconomySocialInvestigationTests
{
    private static (MurimRiseDbContext db, FakeTimeProvider clock, AuthoritativeGameplayService coreSvc, EconomySocialInvestigationService m5Svc) CreateHarness()
    {
        var opts = new DbContextOptionsBuilder<MurimRiseDbContext>()
            .UseInMemoryDatabase($"murim_m5_test_{Guid.NewGuid():N}")
            .Options;
        var db = new MurimRiseDbContext(opts);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        var coreSvc = new AuthoritativeGameplayService(db, clock, new MockIapValidator(), new GachaEngine(), new CombatVerifier());
        var m5Svc = new EconomySocialInvestigationService(db, clock);
        return (db, clock, coreSvc, m5Svc);
    }

    [Fact]
    public async Task Crafting_EnforcesVipQueueSlots_AppliesTangAlchemySynergy_AndClaimsAfterTimer()
    {
        var (db, clock, coreSvc, m5Svc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("device-m5-craft");
        db.PlayerInventoryItems.Add(new PlayerInventoryItem { PlayerId = player.Id, ItemId = "herb_dew_lotus", ItemType = InventoryItemType.Pill, Quantity = 20, StarLevel = 1 });
        db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = player.Id, Faction = FactionType.Orthodox, OrgId = "tang", JoinedUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        // Tang Clan gets +10% Alchemy speed bonus; VIP 0 has 1 Alchemy queue slot
        var job = await m5Svc.StartCraftAsync(player.Id, new StartCraftRequest { RecipeId = "rcp_calming_pill" }, "idem-craft-1");
        Assert.Equal(10.0, job.OrgSynergyBonusPercent, 1);

        // Second concurrent Alchemy craft at VIP 0 rejected by queue cap
        var qEx = await Assert.ThrowsAsync<DomainException>(() => m5Svc.StartCraftAsync(player.Id, new StartCraftRequest { RecipeId = "rcp_calming_pill" }, "idem-craft-2"));
        Assert.Equal(M5ErrorCodes.CraftingQueueFull, qEx.ErrorCode);

        // Claiming early rejected
        await Assert.ThrowsAsync<DomainException>(() => m5Svc.ClaimCraftAsync(player.Id, job.JobId));

        // Advance time & claim cleanly
        clock.Advance(TimeSpan.FromSeconds(50));
        var claimed = await m5Svc.ClaimCraftAsync(player.Id, job.JobId);
        Assert.Equal("calming_pill", claimed.OutputItemId);
        Assert.Equal(1, claimed.QuantityGranted);
    }

    [Fact]
    public async Task MartialExchange_EnforcesAntiRmtBands_LowestPriceMatching_BindOnPurchase_AndZeroVipXp()
    {
        var (db, _, coreSvc, m5Svc) = CreateHarness();
        var (seller1, _) = await coreSvc.GuestLoginOrCreateAsync("device-m5-seller1");
        var (seller2, _) = await coreSvc.GuestLoginOrCreateAsync("device-m5-seller2");
        var (buyer, _) = await coreSvc.GuestLoginOrCreateAsync("device-m5-buyer");

        // Unaffiliated Realm 1 seller blocked by selling gate
        var gateEx = await Assert.ThrowsAsync<DomainException>(() => m5Svc.CreateMarketListingAsync(seller1.Id, new CreateMarketListingRequest { ItemId = "calming_pill", Quantity = 1, UnitPrice = 450 }));
        Assert.Equal(M5ErrorCodes.MarketSellingGateNotMet, gateEx.ErrorCode);

        // Account-bound Gacha Manual blocked strictly
        var boundEx = await Assert.ThrowsAsync<DomainException>(() => m5Svc.CreateMarketListingAsync(seller1.Id, new CreateMarketListingRequest { ItemId = "manual_mythic_nine_swords", Quantity = 1, UnitPrice = 1000 }));
        Assert.Equal(M5ErrorCodes.ItemIsAccountBound, boundEx.ErrorCode);

        // Prepare Third-Rate + Faction sellers & buyer
        foreach (var pid in new[] { seller1.Id, seller2.Id, buyer.Id })
        {
            var p = await db.Players.FirstAsync(x => x.Id == pid);
            p.RealmIndex = 2;
            p.Silver = 50_000;
            p.VipLevel = pid == seller2.Id ? 8 : 0; // Seller2 has VIP 8 -> 6% tax!
            db.PlayerOrgMemberships.Add(new PlayerOrgMembership { PlayerId = pid, Faction = FactionType.Orthodox, OrgId = "namgung", JoinedUtc = DateTime.UtcNow });
        }
        var s1Pill = await db.PlayerInventoryItems.FirstAsync(i => i.PlayerId == seller1.Id && i.ItemId == "calming_pill");
        s1Pill.Quantity = 5;
        var s2Pill = await db.PlayerInventoryItems.FirstAsync(i => i.PlayerId == seller2.Id && i.ItemId == "calming_pill");
        s2Pill.Quantity = 5;
        await db.SaveChangesAsync();

        // Reference avg for calming_pill = 450 (+/-30% => [315..585]). Price 1000 must be rejected!
        var bandEx = await Assert.ThrowsAsync<DomainException>(() => m5Svc.CreateMarketListingAsync(seller1.Id, new CreateMarketListingRequest { ItemId = "calming_pill", Quantity = 1, UnitPrice = 1000 }));
        Assert.Equal(M5ErrorCodes.PriceOutsideAntiRmtBand, bandEx.ErrorCode);

        // Seller1 lists at 500, Seller2 lists cheaper at 400 -> Buyer MUST match Seller2 (lowest price first, anonymous!)
        var l1 = await m5Svc.CreateMarketListingAsync(seller1.Id, new CreateMarketListingRequest { ItemId = "calming_pill", Quantity = 1, UnitPrice = 500 });
        var l2 = await m5Svc.CreateMarketListingAsync(seller2.Id, new CreateMarketListingRequest { ItemId = "calming_pill", Quantity = 1, UnitPrice = 400 });

        long buyerVipXpBefore = (await db.Players.FirstAsync(x => x.Id == buyer.Id)).VipXp;
        var buyRes = await m5Svc.BuyLowestListingAsync(buyer.Id, new BuyLowestMarketRequest { ItemId = "calming_pill", MaxUnitPrice = 550 }, "idem-mkt-1");

        Assert.Equal(l2.ListingId, buyRes.MatchedListingId);
        Assert.Equal(400, buyRes.TotalPaid);
        Assert.Equal(6.0, buyRes.SellerTaxPercent, 1); // VIP 8 tax discount!
        Assert.True(buyRes.BoundOnPurchase);
        Assert.Equal(0, buyRes.VipXpGranted);
        Assert.Equal(buyerVipXpBefore, (await db.Players.FirstAsync(x => x.Id == buyer.Id)).VipXp);

        // Bind-on-Purchase 1-trade rule: buyer CANNOT re-list the purchased calming_pill!
        var bopEx = await Assert.ThrowsAsync<DomainException>(() => m5Svc.CreateMarketListingAsync(buyer.Id, new CreateMarketListingRequest { ItemId = "calming_pill", Quantity = 1, UnitPrice = 420 }));
        Assert.Equal(M5ErrorCodes.ItemIsBindOnPurchase, bopEx.ErrorCode);
    }

    [Fact]
    public async Task InvestigationBoard_PreservesCluesAcrossDefection_AndCoopBossGrantsGuaranteedRewards()
    {
        var (db, _, coreSvc, m5Svc) = CreateHarness();
        var (player, _) = await coreSvc.GuestLoginOrCreateAsync("device-m5-inv");
        var mem = new PlayerOrgMembership { PlayerId = player.Id, Faction = FactionType.Orthodox, JoinedUtc = DateTime.UtcNow };
        db.PlayerOrgMemberships.Add(mem);
        await db.SaveChangesAsync();

        // Unlock Orthodox half of Clue I via Co-op Boss Raid contribution
        var raid = await m5Svc.GetOrSpawnActiveCoopBossAsync();
        var contrib = await m5Svc.ContributeToCoopBossAsync(player.Id, new CoopBossContributeRequest { RaidId = raid.RaidId, DamageDealt = 20_000 }, "idem-coop-1");
        Assert.Equal(1200, contrib.SilverReward);
        Assert.Equal("clue_01_silent_catalyst", contrib.UnlockedClueId);

        // Player defects to Cult -> old Orthodox clue persists AND Cult half can now be unlocked!
        mem.Faction = FactionType.Cult;
        await db.SaveChangesAsync();

        var solved = await m5Svc.UnlockClueEvidenceAsync(player.Id, new UnlockClueRequest { ClueId = "clue_01_silent_catalyst", Source = "CultScout" });
        Assert.True(solved.OrthodoxHalfUnlocked);
        Assert.True(solved.CultHalfUnlocked);
        Assert.True(solved.IsFullySolved);
    }
}
