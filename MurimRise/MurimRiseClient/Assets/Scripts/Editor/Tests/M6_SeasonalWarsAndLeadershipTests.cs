using MurimRise.Core;
using MurimRise.M2.UI;
using MurimRise.M6.World;
using NUnit.Framework;
using UnityEngine;

namespace MurimRise.Editor.Tests
{
    /// <summary>
    /// Unity EditMode tests covering M6 Seasonal Faction Wars, Regional Truce Meter arena escalation,
    /// Three War Fronts + Underdog Scaling, 2/day Strategic Decrees, Abdication, and Faction Red Envelopes.
    /// </summary>
    public class M6_SeasonalWarsAndLeadershipTests
    {
        [Test]
        public void RegionalTruceEscalation_And_ThreeWarFronts_UpdateArenaVisualsAndScores()
        {
            var go = new GameObject("Test_M6_SeasonalWar");
            var banner = new GameObject("TestBanner");
            var fire = new GameObject("TestWatchtowerFire");
            try
            {
                banner.SetActive(false);
                fire.SetActive(false);

                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.silver = 1000;

                var war = go.AddComponent<SeasonalWarAndLeadershipPresenter>();
                war.cultivation = cult;
                war.playerFaction = FactionThemeKind.Cult;
                war.ownFactionActiveCount = 20;
                war.rivalFactionActiveCount = 50; // Underdog ratio = 2.5 -> capped at 1.50x!
                war.regionalTrucePercent = 30.0;
                war.borderSkirmishBannerObjects = new[] { banner };
                war.brokenTruceFireObjects = new[] { fire };

                Assert.AreEqual(1.50, war.UnderdogMultiplier, 0.001);
                Assert.AreEqual(LocalTruceStage.UneasyPeace, war.CurrentTruceStage);

                // Supply Line War Kit adds +5% Fortress Buff and escalates Truce past 34% (Border Skirmishes -> banner active!)
                war.ContributeToWarFront(LocalWarFront.SupplyLinesSabotage, 200.0, consumeWarKit: true);
                Assert.AreEqual(5.0, war.supplyLineFortressBuffPct, 0.01);
                Assert.AreEqual(LocalTruceStage.BorderSkirmishes, war.CurrentTruceStage);
                Assert.IsTrue(banner.activeSelf);
                Assert.IsFalse(fire.activeSelf);

                // Push Truce past 67% -> Broken Truce (burning watchtowers active!)
                war.regionalTrucePercent = 65.0;
                war.ContributeToWarFront(LocalWarFront.FrontlineStrongholds, 400.0);
                Assert.AreEqual(LocalTruceStage.BrokenTruce, war.CurrentTruceStage);
                Assert.IsTrue(fire.activeSelf);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(banner);
                UnityEngine.Object.DestroyImmediate(fire);
            }
        }

        [Test]
        public void StrategicDecrees_CapAtTwoPerDay_WireQiSurge_AndRedEnvelopesGrantJadeOnce()
        {
            var go = new GameObject("Test_M6_Leadership");
            try
            {
                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.boundJade = 100;

                var war = go.AddComponent<SeasonalWarAndLeadershipPresenter>();
                war.cultivation = cult;
                war.playerFaction = FactionThemeKind.Orthodox;
                war.isSittingLeader = false;

                // Non-leader cannot issue decree
                Assert.IsFalse(war.TryIssueStrategicDecree("QiSurge"));

                // Sitting leader issues QiSurge (+15% CultivationManager.decreeMultiplier) + WarRally, then blocked on 3rd!
                war.isSittingLeader = true;
                Assert.IsTrue(war.TryIssueStrategicDecree("QiSurge"));
                Assert.AreEqual(0.15, cult.decreeMultiplier, 0.001);
                Assert.IsTrue(war.TryIssueStrategicDecree("WarRally"));
                Assert.IsTrue(war.warRallyActive);
                Assert.IsFalse(war.TryIssueStrategicDecree("QiSurge"), "Max 2 Strategic Decrees per day enforced!");

                // Coronation Red Envelope claimable once
                war.SpawnCoronationRedEnvelope("Supreme Leader", pool: 6000, slots: 60);
                long claimed = war.TryClaimNextFactionRedEnvelope();
                Assert.AreEqual(100L, claimed);
                Assert.AreEqual(200L, cult.boundJade);
                Assert.AreEqual(0L, war.TryClaimNextFactionRedEnvelope(), "Cannot claim same Red Envelope twice!");

                // Formal Abdication
                Assert.IsTrue(war.TryAbdicateLeadership());
                Assert.IsFalse(war.isSittingLeader);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
