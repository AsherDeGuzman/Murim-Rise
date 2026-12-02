using MurimRise.Core;
using MurimRise.M2.UI;
using MurimRise.M5.Economy;
using MurimRise.M5.World;
using NUnit.Framework;
using UnityEngine;

namespace MurimRise.Editor.Tests
{
    /// <summary>
    /// Unity EditMode tests covering M5 Economy, Crafting Synergy, Anti-RMT Exchange,
    /// Cross-Faction Investigation Board, and Co-op Boss Raid strikes.
    /// </summary>
    public class M5_EconomyAndInvestigationTests
    {
        [Test]
        public void CraftingSynergy_And_AntiRmtExchangeGuardrails_WorkAccurately()
        {
            var go = new GameObject("Test_M5_Economy");
            try
            {
                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.realmIndex = 1; // Third-Rate
                cult.silver = 5000;
                cult.vipTier = 8; // 6% market tax

                var exch = go.AddComponent<CraftingAndExchangePresenter>();
                exch.cultivation = cult;
                exch.playerFaction = FactionThemeKind.Orthodox;
                exch.activeOrgId = "tang";

                // Tang Clan gets +10% Alchemy synergy; Zhuge gets +12% Formation synergy
                Assert.AreEqual(0.10, exch.GetActiveOrgSynergyBonus(LocalCraftingStation.AlchemyFurnace), 0.001);
                exch.activeOrgId = "zhuge";
                Assert.AreEqual(0.12, exch.GetActiveOrgSynergyBonus(LocalCraftingStation.FormationWorkshop), 0.001);

                // Anti-RMT Guardrails: Account-bound Gacha manual blocked; out-of-band price blocked
                Assert.IsFalse(exch.CanSellOnExchange("manual_mythic_nine_swords", 500, 500, 0.30, out _));
                Assert.IsFalse(exch.CanSellOnExchange("calming_pill", 900, 450, 0.30, out _));
                Assert.IsTrue(exch.CanSellOnExchange("calming_pill", 450, 450, 0.30, out _));

                // Anonymous lowest-price-first matching + Bind-on-Purchase 1-trade rule
                exch.ActiveListings.Add(new LocalMarketEntry { itemId = "calming_pill", unitPrice = 500, rolling7DayAvg = 450, priceBandPercent = 0.30 });
                exch.ActiveListings.Add(new LocalMarketEntry { itemId = "calming_pill", unitPrice = 390, rolling7DayAvg = 450, priceBandPercent = 0.30 });

                Assert.IsTrue(exch.TryBuyLowestListing("calming_pill", out var matched, out double taxPct));
                Assert.AreEqual(390L, matched.unitPrice);
                Assert.AreEqual(6.0, taxPct, 0.001);
                Assert.IsTrue(matched.isBoundOnPurchase);
                Assert.IsFalse(exch.CanSellOnExchange("calming_pill", 420, 450, 0.30, out _), "Bind-on-Purchase item cannot be resold!");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void InvestigationBoard_PreservesCluesAcrossFactionBetrayal_AndCoopBossRewards()
        {
            var go = new GameObject("Test_M5_Investigation");
            try
            {
                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.silver = 1000;

                var board = go.AddComponent<InvestigationAndCoopPresenter>();
                board.cultivation = cult;
                board.activeFaction = FactionThemeKind.Orthodox;

                // Strike Co-op Boss -> guaranteed Silver + Orthodox Clue I unlocked
                long reward = board.ExecuteCoopBossStrike(25_000.0);
                Assert.AreEqual(1200L, reward);
                Assert.AreEqual(2200L, cult.silver);
                Assert.IsTrue(board.Pillars[0].orthodoxUnlocked);
                Assert.IsFalse(board.Pillars[0].cultUnlocked);

                // Player betrays to Cult -> old Orthodox clue persists and Cult half unlocks to solve Pillar I!
                board.activeFaction = FactionThemeKind.Cult;
                board.UnlockCurrentFactionHalf(0);
                Assert.IsTrue(board.Pillars[0].orthodoxUnlocked);
                Assert.IsTrue(board.Pillars[0].cultUnlocked);
                Assert.IsTrue(board.Pillars[0].IsFullySolved);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
