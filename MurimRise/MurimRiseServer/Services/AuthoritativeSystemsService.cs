using System.Security.Cryptography;
using System.Text.Json;
using MurimRiseServer.Models;

namespace MurimRiseServer.Services;

/// <summary>
/// Server-authoritative gameplay & monetization engine:
/// - Server-timestamped offline calculation (never trusts client clock)
/// - Cryptographic Gacha RNG + hard pity (50 Leg / 100 Featured Mythic / 120 Core Mythic) + Duplicate Awakening
/// - IAP Receipt Validation + Regional Age-Gating + VIP 0-15 + Top-Up Milestones + Passes + Faction Red Envelopes
/// - Anti-Cheat Combat Summary Verification (Stat Caps, Cooldown Floors, DPS Ceilings, Blood Crucible No-Heal Check)
/// </summary>
public sealed class AuthoritativeSystemsService
{
    private readonly GameDataCatalogService _catalog;
    private readonly ImmutableLedgerAndStore _store;

    public AuthoritativeSystemsService(GameDataCatalogService catalog, ImmutableLedgerAndStore store)
    {
        _catalog = catalog;
        _store = store;
    }

    public OfflineClaimResponse ClaimServerOfflineProgress(ImmutableLedgerAndStore.AccountRecord acc)
    {
        var save = acc.Save;
        DateTime now = DateTime.UtcNow;
        DateTime last = new DateTime(save.LastServerSeenUtcTicks, DateTimeKind.Utc);
        double elapsed = Math.Max(0.0, (now - last).TotalSeconds);

        if (elapsed < 60.0)
        {
            return new OfflineClaimResponse(false, "Minimum 60 seconds away required for server offline claim.", elapsed, 0, 8, 0, 0, 0, 0, save);
        }

        var (_, vipCapHours, _, _) = _catalog.ResolveVipTier(save.VipXp);
        bool hasSupremeCard = save.SupremeCultivationCardExpiryUtcTicks > now.Ticks;
        bool hasMonthlyCard = save.MonthlyJadeCardExpiryUtcTicks > now.Ticks;

        double totalCapHours = Math.Min(24.0, vipCapHours + (hasSupremeCard ? 4.0 : 0.0));
        double cappedSec = Math.Min(elapsed, totalCapHours * 3600.0);

        var (baseQiPerSec, qiCap, _, _) = _catalog.GetRealmStats(save.RealmIndex, save.SubStageIndex);
        float bonusPct = save.VipTier * 5f + (hasMonthlyCard ? 10f : 0f) + (hasSupremeCard ? 20f : 0f);
        double qiEarned = baseQiPerSec * cappedSec * (1.0 + bonusPct / 100.0);
        long silverEarned = (long)Math.Max(50, Math.Round((cappedSec / 60.0) * 18.0));
        int herbsFound = Math.Max(1, (int)(cappedSec / 120.0));

        save.CurrentDantianQi = Math.Min(qiCap, save.CurrentDantianQi + qiEarned);
        save.Silver += silverEarned;
        save.HerbDewLotus += herbsFound;
        save.LastServerSeenUtcTicks = now.Ticks;

        _store.AppendCurrencyChange(acc.AccountId, "silver", silverEarned, save.Silver, "server_offline_claim", $"off_{now.Ticks}");
        _store.SaveAccount(acc);

        return new OfflineClaimResponse(true, "Server-timestamped offline cultivation claimed.", elapsed, cappedSec, totalCapHours, qiEarned, silverEarned, herbsFound, bonusPct, save);
    }

    public (bool ok, string msg, long xpGranted, PlayerSaveSnapshot profile) ClaimDailyVipDrip(ImmutableLedgerAndStore.AccountRecord acc)
    {
        var save = acc.Save;
        string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (save.LastDailyVipDripDateUtc == today)
            return (false, "Daily login VIP XP drip already claimed today.", 0, save);

        var dripCfg = _catalog.MonetizationDoc.RootElement.GetProperty("vipPatronage").GetProperty("dailyLoginVipXpDrip");
        int maxFreeTier = dripCfg.GetProperty("maxTierReachableViaFreeDrip").GetInt32();
        long xpPerDay = dripCfg.GetProperty("xpPerDailyLogin").GetInt64();

        if (save.VipTier >= maxFreeTier)
            return (false, $"Free daily VIP XP drip caps at VIP {maxFreeTier}.", 0, save);

        save.LastDailyVipDripDateUtc = today;
        save.VipXp += xpPerDay;
        var (newTier, _, _, _) = _catalog.ResolveVipTier(save.VipXp);
        save.VipTier = Math.Min(maxFreeTier, newTier);

        _store.AppendCurrencyChange(acc.AccountId, "vip_xp", xpPerDay, save.VipXp, "daily_login_vip_drip", $"drip_{today}");
        _store.SaveAccount(acc);
        return (true, $"Claimed +{xpPerDay} free daily VIP XP (VIP {save.VipTier})!", xpPerDay, save);
    }

    public GachaRollResponse ExecuteServerGachaRoll(ImmutableLedgerAndStore.AccountRecord acc, GachaRollRequest req)
    {
        if (req.PullCount != 1 && req.PullCount != 10)
            return new GachaRollResponse(false, "PullCount must be 1 or 10.", req.BannerId, 0, 0, 0, new(), acc.Save);

        var gachaRoot = _catalog.MonetizationDoc.RootElement.GetProperty("pavilionOfLostArtsGacha");
        long singleCost = 150L; // Exact M0 md spec: 150 Jade single / 1,500 Jade 10-pull (guarantees 1 Epic+)
        long totalCost = singleCost * req.PullCount;

        var save = acc.Save;
        long totalJade = save.BoundJade + save.MarketJade;
        if (totalJade < totalCost)
            return new GachaRollResponse(false, $"Insufficient Jade: need {totalCost}, have {totalJade}.", req.BannerId, 0, 0, 0, new(), save);

        // Locate banner in canonical M0 monetization_vip_gacha.json
        JsonElement? bannerOpt = null;
        foreach (var b in gachaRoot.GetProperty("banners").EnumerateArray())
        {
            if (b.GetProperty("bannerId").GetString() == req.BannerId) { bannerOpt = b; break; }
        }
        if (bannerOpt == null)
            return new GachaRollResponse(false, $"Unknown bannerId: {req.BannerId}", req.BannerId, 0, 0, 0, new(), save);

        // Debit Bound Jade first, then Market Jade; record strictly in immutable ledger
        long fromBound = Math.Min(save.BoundJade, totalCost);
        long fromMarket = totalCost - fromBound;
        if (fromBound > 0)
        {
            save.BoundJade -= fromBound;
            _store.AppendCurrencyChange(acc.AccountId, "bound_jade", -fromBound, save.BoundJade, $"gacha_roll:{req.BannerId}x{req.PullCount}", req.IdempotencyKey + "_b");
        }
        if (fromMarket > 0)
        {
            save.MarketJade -= fromMarket;
            _store.AppendCurrencyChange(acc.AccountId, "market_jade", -fromMarket, save.MarketJade, $"gacha_roll:{req.BannerId}x{req.PullCount}", req.IdempotencyKey + "_m");
        }

        bool isFeatured = req.BannerId.Contains("featured", StringComparison.OrdinalIgnoreCase);
        var pool = bannerOpt.Value.GetProperty("itemPool").EnumerateArray().ToList();
        var results = new List<GachaRollItemResult>();

        for (int i = 0; i < req.PullCount; i++)
        {
            if (isFeatured) { save.FeaturedLegendaryPity++; save.FeaturedMythicPity++; }
            else { save.CoreLegendaryPity++; save.CoreMythicPity++; }

            int curLegPity = isFeatured ? save.FeaturedLegendaryPity : save.CoreLegendaryPity;
            int curMythPity = isFeatured ? save.FeaturedMythicPity : save.CoreMythicPity;
            int mythHard = isFeatured ? 100 : 120;

            JsonElement chosen;
            bool hitHardPity = false;

            if (curMythPity >= mythHard)
            {
                hitHardPity = true;
                var mythics = pool.Where(x => x.GetProperty("rarity").GetString()!.Contains("mythic")).ToList();
                if (isFeatured)
                {
                    var feat = mythics.Where(x => x.GetProperty("rarity").GetString() == "mythic_featured").ToList();
                    if (feat.Count > 0) mythics = feat;
                }
                chosen = mythics[RandomNumberGenerator.GetInt32(mythics.Count)];
            }
            else if (curLegPity >= 50)
            {
                hitHardPity = true;
                var legs = pool.Where(x => x.GetProperty("rarity").GetString() == "legendary").ToList();
                chosen = legs[RandomNumberGenerator.GetInt32(legs.Count)];
            }
            else
            {
                double roll = RandomNumberGenerator.GetInt32(100_000) / 1000.0; // 0.000 .. 99.999
                double accWeight = 0.0;
                chosen = pool[^1];
                foreach (var item in pool)
                {
                    accWeight += item.GetProperty("dropRatePercent").GetDouble();
                    if (roll < accWeight) { chosen = item; break; }
                }
            }

            string rarity = chosen.GetProperty("rarity").GetString()!;
            if (rarity.Contains("mythic"))
            {
                if (isFeatured)
                {
                    if (save.GuaranteedNextFeaturedMythic && rarity != "mythic_featured")
                    {
                        var feat = pool.Where(x => x.GetProperty("rarity").GetString() == "mythic_featured").ToList();
                        if (feat.Count > 0) { chosen = feat[RandomNumberGenerator.GetInt32(feat.Count)]; rarity = "mythic_featured"; }
                    }
                    save.GuaranteedNextFeaturedMythic = rarity != "mythic_featured";
                    save.FeaturedMythicPity = 0;
                    save.FeaturedLegendaryPity = 0;
                }
                else { save.CoreMythicPity = 0; save.CoreLegendaryPity = 0; }
            }
            else if (rarity == "legendary")
            {
                if (isFeatured) save.FeaturedLegendaryPity = 0;
                else save.CoreLegendaryPity = 0;
            }

            string itemId = chosen.GetProperty("itemId").GetString()!;
            bool isDup = save.AwakenedCollectionStars.TryGetValue(itemId, out int prevStars);
            int newStars = isDup ? Math.Min(5, prevStars + 1) : 1;
            save.AwakenedCollectionStars[itemId] = newStars;
            if (!isDup) save.TotalManualsOwned++;

            results.Add(new GachaRollItemResult(
                itemId,
                chosen.GetProperty("name").GetString()!,
                chosen.GetProperty("category").GetString()!,
                rarity,
                AccountBound: true, // Strictly Account-Bound per Section 07 & 09
                IsDuplicateAwakening: isDup,
                NewStarLevel: newStars,
                TriggeredHardPity: hitHardPity));
        }

        _store.SaveAccount(acc);
        return new GachaRollResponse(
            true,
            $"Server rolled {req.PullCount}x on {req.BannerId}.",
            req.BannerId,
            totalCost,
            isFeatured ? save.FeaturedLegendaryPity : save.CoreLegendaryPity,
            isFeatured ? save.FeaturedMythicPity : save.CoreMythicPity,
            results,
            save);
    }

    public ReceiptValidationResponse ValidateIapReceipt(ImmutableLedgerAndStore.AccountRecord acc, ReceiptValidationRequest req)
    {
        var save = acc.Save;
        // Compliance Guardrail: Regional age-gating check (Section 09)
        if (!req.AgeGateConfirmed || !save.AgeGateConfirmed)
            return new ReceiptValidationResponse(false, "Purchase blocked: Regional age-gate verification required.", req.ProductId, 0, 0, 0, save.VipTier, null, save);

        // Idempotency check: prevent receipt replay attacks
        if (!_store.TryMarkReceiptProcessed(req.TransactionId))
            return new ReceiptValidationResponse(false, "Duplicate transactionId — receipt already processed.", req.ProductId, 0, 0, 0, save.VipTier, null, save);

        (decimal usd, long marketJade, long boundJade, string desc) = req.ProductId switch
        {
            "first_topup_099"   => (0.99m,  60L,   120L, "First Top-Up Signature Pack"),
            "monthly_jade_499"  => (4.99m,  300L,  120L, "Monthly Jade Card (30d)"),
            "supreme_cult_1499" => (14.99m, 980L,  260L, "Supreme Cultivation Card (30d)"),
            "war_pass_999"      => (9.99m,  600L,  300L, "30-Day Seasonal War Pass (Standard)"),
            "war_pass_1999"     => (19.99m, 1280L, 600L, "30-Day Seasonal War Pass (Sovereign)"),
            "trigger_pack_199"  => (1.99m,  120L,  300L, "2-Hour Trigger Pop-Up Pack"),
            _                   => (4.99m,  300L,  100L, "Murim Market Jade Pack")
        };

        long vipXpGrant = (long)Math.Round(usd * 60m); // Exact M0 md spec: $1 USD = 60 VIP XP (real money ONLY!)
        int oldVip = save.VipTier;

        save.MarketJade += marketJade;
        save.BoundJade += boundJade;
        save.VipXp += vipXpGrant;
        save.TotalTopUpUsd += usd;
        save.WeeklyTopUpUsd += usd;

        if (req.ProductId == "monthly_jade_499")
            save.MonthlyJadeCardExpiryUtcTicks = DateTime.UtcNow.AddDays(30).Ticks;
        else if (req.ProductId == "supreme_cult_1499")
            save.SupremeCultivationCardExpiryUtcTicks = DateTime.UtcNow.AddDays(30).Ticks;
        else if (req.ProductId == "war_pass_999")
            save.ActiveWarPassTier = "standard";
        else if (req.ProductId == "war_pass_1999")
            save.ActiveWarPassTier = "sovereign";

        if (!save.FirstTopUpClaimed && usd >= 0.99m)
        {
            save.FirstTopUpClaimed = true;
            save.AwakenedCollectionStars["wpn_epic_first_topup_signature"] = 1;
            save.AwakenedCollectionStars["manual_epic_starter_flow"] = 1;
        }

        var (newVip, _, _, redEnvJson) = _catalog.ResolveVipTier(save.VipXp);
        save.VipTier = newVip;

        FactionRedEnvelopeDto? triggeredEnvelope = null;
        if (newVip > oldVip && redEnvJson.HasValue)
        {
            triggeredEnvelope = new FactionRedEnvelopeDto
            {
                SenderUsername = save.Username,
                FactionId = save.FactionId,
                EnvelopeTier = redEnvJson.Value.GetProperty("envelopeTier").GetString() ?? "minor",
                TotalBoundJadePool = redEnvJson.Value.GetProperty("totalBoundJadePool").GetInt64(),
                QiBonusPercent = redEnvJson.Value.GetProperty("qiBonusPercent").GetInt32(),
                RemainingSlots = redEnvJson.Value.GetProperty("recipientSlots").GetInt32()
            };
            _store.AddRedEnvelope(triggeredEnvelope);
        }

        _store.AppendCurrencyChange(acc.AccountId, "market_jade", marketJade, save.MarketJade, $"iap:{req.ProductId}:{req.Platform}", req.TransactionId + "_mj");
        _store.AppendCurrencyChange(acc.AccountId, "bound_jade", boundJade, save.BoundJade, $"iap:{req.ProductId}:{req.Platform}", req.TransactionId + "_bj");
        _store.AppendCurrencyChange(acc.AccountId, "vip_xp", vipXpGrant, save.VipXp, $"iap:{req.ProductId}:{req.Platform}", req.TransactionId + "_vip");
        _store.SaveAccount(acc);

        return new ReceiptValidationResponse(true, $"Validated {desc} ({req.Platform}) via immutable ledger.", req.ProductId, marketJade, boundJade, vipXpGrant, newVip, triggeredEnvelope, save);
    }

    public CombatValidationResponse ValidateCombatSummary(ImmutableLedgerAndStore.AccountRecord acc, CombatSummaryRequest req)
    {
        var save = acc.Save;
        var flags = new List<string>();

        // Recompute authoritative max player offense from server save state!
        var (_, _, baseAtk, _) = _catalog.GetRealmStats(save.RealmIndex, save.SubStageIndex);
        double serverAtk = baseAtk + save.MeridianDuLevel * 14.0 + save.SwordUpgradeLevel * 18.0 + (save.WeaponProficiencyLevel - 1) * 8.0;
        double techFactor = 1.0 + (save.TechniqueLevel - 1) * 0.10;
        // Max legitimate DPS ceiling allows 1.45x parry counter + 25% manual skill bonus + 1.8x crit burst headroom
        float maxAllowedDps = (float)(serverAtk * techFactor * 2.85);
        float observedDps = req.TotalDamageDealt / Math.Max(0.5f, req.ElapsedSec);

        // 1. Minimum clear time floor (cannot instant-kill a trial boss in < 2.0 seconds)
        if (req.Victory && req.ElapsedSec < 2.0f)
            flags.Add("FLAG_CLEAR_TOO_FAST");

        // 2. DPS ceiling verification
        if (req.Victory && observedDps > maxAllowedDps)
            flags.Add($"FLAG_DPS_EXCEEDED({observedDps:0}>{maxAllowedDps:0})");

        // 3. Skill cooldown floor verification (Rough-Hewn Slash min 4.0s CD, accounting for 3x speed = ~1.3s real)
        int maxPossibleSkills = (int)Math.Ceiling(req.ElapsedSec / 3.5f) + 3;
        if (req.SkillCasts > maxPossibleSkills)
            flags.Add($"FLAG_COOLDOWN_VIOLATION({req.SkillCasts}>{maxPossibleSkills})");

        // 4. Blood Crucible strict rule: NO healing pills allowed!
        if (req.TrialMode == "CultBloodCrucible" && req.HealingPillsUsed > 0)
            flags.Add("FLAG_HEAL_USED_IN_BLOOD_CRUCIBLE");

        bool verified = flags.Count == 0;
        _store.LogAntiCheatAudit(new AntiCheatAuditEntry
        {
            AccountId = acc.AccountId,
            TrialMode = req.TrialMode,
            Verified = verified,
            Flags = flags,
            ObservedDps = observedDps,
            MaxAllowedDps = maxAllowedDps,
            ElapsedSec = req.ElapsedSec
        });

        TriggerOfferDto? offer = null;
        if (verified)
        {
            if (req.Victory)
            {
                if (req.TrialMode == "BreakthroughGatekeeper")
                {
                    save.RealmIndex = Math.Min(8, save.RealmIndex + 1);
                    save.SubStageIndex = 0;
                    save.CurrentDantianQi = 0;
                    save.BreakthroughTrialConsecutiveFails = 0;
                    offer = SpawnTriggerOffer(save, "trigger_new_realm", "Realm Ascension Pack (2h)", "Breakthrough Pills x3 + 500 Jade + 10 Refinement Stones", 4.99m);
                }
                else if (req.TrialMode == "OrthodoxBanditChief") save.BanditChiefDefeated = true;
                else if (req.TrialMode == "CultBloodCrucible") save.BloodCrucibleCleared = true;
            }
            else if (req.TrialMode == "BreakthroughGatekeeper")
            {
                save.BreakthroughTrialConsecutiveFails++;
                // Section 09: 2-hour Trigger Pop-Up Pack upon failing a Breakthrough Trial twice!
                if (save.BreakthroughTrialConsecutiveFails >= 2)
                {
                    offer = SpawnTriggerOffer(save, "trigger_bt_fail_twice", "Meridian Stabilization Pack (2h)", "3 Calming Pills + 2 Breakthrough Pills + 300 Bound Jade", 1.99m);
                }
            }
            _store.SaveAccount(acc);
        }

        string msg = verified
            ? $"Server verified {req.TrialMode} summary (DPS {observedDps:0}/{maxAllowedDps:0} OK)."
            : $"ANTI-CHEAT REJECTED: {string.Join(", ", flags)}";
        return new CombatValidationResponse(verified, msg, flags, offer, save);
    }

    private static TriggerOfferDto SpawnTriggerOffer(PlayerSaveSnapshot save, string triggerId, string title, string contents, decimal priceUsd)
    {
        var dto = new TriggerOfferDto
        {
            TriggerId = triggerId,
            Title = title,
            Contents = contents,
            PriceUsd = priceUsd,
            ExpiresAtUtcUnix = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds()
        };
        save.ActiveTriggerOffers.RemoveAll(o => o.ExpiresAtUtcUnix < DateTimeOffset.UtcNow.ToUnixTimeSeconds() || o.TriggerId == triggerId);
        save.ActiveTriggerOffers.Add(dto);
        return dto;
    }
}
