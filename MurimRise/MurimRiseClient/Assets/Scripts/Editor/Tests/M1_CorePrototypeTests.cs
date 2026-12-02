using System;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace MurimRise.Editor.Tests
{
    /// <summary>
    /// Unity Test Framework EditMode test suite covering M1 Core Prototype Acceptance Criteria:
    /// 1. Idle Qi/sec additive multipliers & exact M0 36 sub-stage cost formula
    /// 2. Server-authoritative / LocalSaveService offline cap clamping & VIP/Card efficiency
    /// 3. Zero-RNG Breakthrough Trial failure (zero Qi lost, 30-min Meridian Recovery, Calming Pill / 50 Jade reset)
    /// 4. Combat Damage (+30% Exposed interrupt bonus) & CP formula accuracy
    /// </summary>
    public class M1_CorePrototypeTests
    {
        [Test]
        public void SubStageCosts_MatchExactM0Formula_AcrossAll36Milestones()
        {
            double[] expectedPeaks = { 305, 1280, 5378, 22587, 94864, 398429, 1673400, 7028280, 29518775 };
            for (int r = 1; r <= 9; r++)
            {
                for (int s = 1; s <= 4; s++)
                {
                    double expected = Math.Round(100.0 * Math.Pow(4.2, r - 1) * Math.Pow(1.45, s - 1));
                    Assert.AreEqual(expected, CultivationMath.GetSubStageCost(r, s), 0.001, $"Mismatch at R{r} s{s}");
                }
                Assert.AreEqual(expectedPeaks[r - 1], CultivationMath.GetSubStageCost(r, 4), 0.001, $"Peak mismatch at R{r}");
            }
        }

        [Test]
        public void EffectiveQiPerSec_UsesStrictlyAdditiveMultipliers()
        {
            // Realm 0 (Body Tempering) BaseQi = 2.0
            double qi = CultivationMath.GetEffectiveQiPerSec(0, dantianMult: 0.25, meridianMult: 0.15, vipCardMult: 0.10, decreeMult: 0.10);
            Assert.AreEqual(2.0 * 1.60, qi, 0.0001);
        }

        [Test]
        public void OfflineClaim_ClampsToRealmCap_AndAppliesVipEfficiency()
        {
            var f2pState = new PlayerState { realmIndex = 0, subStageIndex = 0, vipTier = 0, hasSupremeCard = false };
            // 10 hours away at Body Tempering (4h cap, 2 Qi/s, 85% eff) -> clamped to 4h = 14400s
            var resF2p = LocalSaveService.ComputeOfflineResult(f2pState, 10.0 * 3600.0);
            Assert.IsTrue(resF2p.hasClaimableReward);
            Assert.AreEqual(4.0 * 3600.0, resF2p.cappedSeconds, 0.01);
            Assert.AreEqual(0.85, resF2p.efficiency, 0.0001);
            Assert.AreEqual(2.0 * 14400.0 * 0.85, resF2p.qiEarned, 0.01);

            // VIP 7 -> 95% efficiency, +3h cap = 7h cap, +10% idle Qi
            var vip7State = new PlayerState { realmIndex = 0, subStageIndex = 0, vipTier = 7, hasSupremeCard = false };
            var resVip7 = LocalSaveService.ComputeOfflineResult(vip7State, 10.0 * 3600.0);
            Assert.AreEqual(7.0 * 3600.0, resVip7.cappedSeconds, 0.01);
            Assert.AreEqual(0.95, resVip7.efficiency, 0.0001);

            // Supreme Card -> 100% efficiency + 4h cap
            var supState = new PlayerState { realmIndex = 0, subStageIndex = 0, vipTier = 0, hasSupremeCard = true };
            var resSup = LocalSaveService.ComputeOfflineResult(supState, 12.0 * 3600.0);
            Assert.AreEqual(8.0 * 3600.0, resSup.cappedSeconds, 0.01);
            Assert.AreEqual(1.00, resSup.efficiency, 0.0001);
        }

        [Test]
        public void BreakthroughDefeat_PreservesQi_AndApplies30MinRecovery_SkippableByPillOr50Jade()
        {
            var go = new GameObject("Test_LocalSaveService");
            try
            {
                var svc = go.AddComponent<LocalSaveService>();
                svc.saveFileName = $"test_m1_{Guid.NewGuid():N}.json";

                var state = new PlayerState
                {
                    realmIndex = 0,
                    subStageIndex = 3,
                    currentDantianQi = 305.0,
                    calmingPills = 1,
                    boundJade = 100
                };

                bool won = svc.CompleteBreakthroughTrial(state, victory: false, requiredPillQty: 1, silverCost: 600, out _);
                Assert.IsFalse(won);
                Assert.AreEqual(305.0, state.currentDantianQi, 0.001, "Defeat must NEVER lose stored Qi.");
                Assert.AreEqual(1800f, state.meridianRecoveryRemainingSec, 0.01f, "Defeat must apply 30-min Meridian Recovery.");

                // Recover via Calming Pill first
                Assert.IsTrue(svc.TryRecoverMeridians(state, preferCalmingPill: true, out _));
                Assert.AreEqual(0, state.calmingPills);
                Assert.AreEqual(0f, state.meridianRecoveryRemainingSec, 0.01f);

                // Fail again -> recover via 50 Jade
                svc.CompleteBreakthroughTrial(state, victory: false, requiredPillQty: 1, silverCost: 600, out _);
                Assert.IsTrue(svc.TryRecoverMeridians(state, preferCalmingPill: true, out _));
                Assert.AreEqual(50, state.boundJade);
                Assert.AreEqual(0f, state.meridianRecoveryRemainingSec, 0.01f);

                svc.DeleteSaveFile();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CombatDamage_AppliesExposed30PercentBonus_AndExactCpFormula()
        {
            double baseDmg = CultivationMath.CalculateCombatDamage(atk: 100.0, skillMult: 1.9, targetDef: 250.0, isCrit: false, critDmgPercent: 150.0, elemOrExposedBonus: 0.0);
            double exposedDmg = CultivationMath.CalculateCombatDamage(atk: 100.0, skillMult: 1.9, targetDef: 250.0, isCrit: false, critDmgPercent: 150.0, elemOrExposedBonus: 0.30);
            Assert.AreEqual(baseDmg * 1.30, exposedDmg, 0.001);

            long cp = CultivationMath.CalculateCombatPower(atk: 100, maxHp: 1000, def: 50, critRatePercent: 10, masteryScore: 20);
            // (100*4) + (1000*0.4) + (50*3.5) + (10*120) + (20*15) = 400 + 400 + 175 + 1200 + 300 = 2475
            Assert.AreEqual(2475L, cp);
        }

        [Test]
        public void NumberFormatter_FormatsKMB_Cleanly()
        {
            Assert.AreEqual("950", NumberFormatter.Format(950));
            Assert.AreEqual("1.28K", NumberFormatter.Format(1280));
            Assert.AreEqual("22.6K", NumberFormatter.Format(22600));
            Assert.AreEqual("1.67M", NumberFormatter.Format(1673400));
            Assert.AreEqual("2.5B", NumberFormatter.Format(2500000000));
        }
    }
}
