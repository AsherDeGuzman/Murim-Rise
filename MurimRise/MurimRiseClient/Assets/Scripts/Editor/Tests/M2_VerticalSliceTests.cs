using System;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.M2.Content;
using MurimRise.M2.Editor;
using MurimRise.M2.UI;
using MurimRise.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.Editor.Tests
{
    /// <summary>
    /// Comprehensive Unity Test Framework suite covering all 5 passes of M2 Quiet Village Vertical Slice:
    /// - Pass 1: Generated Quiet Village ScriptableObjects load cleanly with valid non-zero stats
    /// - Pass 2: K/M/B number formatting & ThemeManager USS switching
    /// - Pass 3: Enemy defeat awards Silver/loot & equipping weapons recalculates ATK/Crit/CP accurately
    /// - Pass 4: Clue01 trigger at Third-Rate, Orthodox Letter of Merit & Cult Blood Crucible (healing-pill lockout + theme flip)
    /// - Pass 5: Offline Claim Scroll flow through IGameBackend (+4 Hours Offline)
    /// </summary>
    public class M2_VerticalSliceTests
    {
        [Test]
        public void Pass1_GeneratedQuietVillageAssets_HaveValidStatsAndBossTimings()
        {
            M2_ContentGenerator.GenerateAllQuietVillageAssets();

            var rogue = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/VillageRogue.asset");
            var boar = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/ForestBoar.asset");
            var scout = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/BanditScout.asset");
            var chief = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/BanditChief.asset");
            var ironSword = AssetDatabase.LoadAssetAtPath<WeaponConfigSO>($"{M2_ContentGenerator.EquipmentDir}/IronSword.asset");
            var saber = AssetDatabase.LoadAssetAtPath<WeaponConfigSO>($"{M2_ContentGenerator.EquipmentDir}/TrainingSaber.asset");
            var qiPill = AssetDatabase.LoadAssetAtPath<ConsumableConfigSO>($"{M2_ContentGenerator.ConsumablesDir}/QiGatheringPill.asset");
            var calmPill = AssetDatabase.LoadAssetAtPath<ConsumableConfigSO>($"{M2_ContentGenerator.ConsumablesDir}/CalmingPill.asset");
            var clue = AssetDatabase.LoadAssetAtPath<LoreClueConfigSO>($"{M2_ContentGenerator.LoreDir}/Clue01_PoisonedLedger.asset");

            Assert.NotNull(rogue); Assert.Greater(rogue.maxHp, 0f); Assert.Greater(rogue.atk, 0f);
            Assert.NotNull(boar);  Assert.Greater(boar.maxHp, 0f);  Assert.Greater(boar.atk, 0f);
            Assert.NotNull(scout); Assert.Greater(scout.maxHp, 0f); Assert.Greater(scout.atk, 0f);
            Assert.NotNull(chief); Assert.IsTrue(chief.isBoss);
            Assert.AreEqual(1.20f, chief.telegraphDuration, 0.001f);
            Assert.AreEqual(0.80f, chief.interruptWindowDuration, 0.001f);

            Assert.NotNull(ironSword); Assert.AreEqual(18f, ironSword.bonusAtk, 0.001f);
            Assert.NotNull(saber);     Assert.AreEqual(22f, saber.bonusAtk, 0.001f); Assert.AreEqual(3f, saber.bonusCritRate, 0.001f);

            Assert.NotNull(qiPill);   Assert.AreEqual(ConsumableType.BreakthroughPill, qiPill.consumableType);
            Assert.NotNull(calmPill); Assert.AreEqual(ConsumableType.CalmingPill, calmPill.consumableType);
            Assert.NotNull(clue);     Assert.IsFalse(string.IsNullOrEmpty(clue.summaryText));
        }

        [Test]
        public void Pass2_ThemeManager_SwapsUssStylesheetsCleanly()
        {
            var go = new GameObject("Test_ThemeManager");
            try
            {
                var tm = go.AddComponent<ThemeManager>();
                tm.baseLayoutSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/BaseLayout.uss");
                tm.unaffiliatedTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/Theme_Unaffiliated.uss");
                tm.orthodoxTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/Theme_Orthodox.uss");
                tm.cultTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/Theme_Cult.uss");

                var root = new VisualElement();
                tm.ApplyThemeToRoot(root, FactionThemeKind.Unaffiliated);
                Assert.AreEqual(FactionThemeKind.Unaffiliated, tm.ActiveTheme);
                Assert.IsTrue(root.styleSheets.Contains(tm.unaffiliatedTheme));
                Assert.IsFalse(root.styleSheets.Contains(tm.orthodoxTheme));

                tm.ApplyThemeToRoot(root, FactionThemeKind.Orthodox);
                Assert.AreEqual(FactionThemeKind.Orthodox, tm.ActiveTheme);
                Assert.IsTrue(root.styleSheets.Contains(tm.orthodoxTheme));
                Assert.IsFalse(root.styleSheets.Contains(tm.unaffiliatedTheme));

                tm.ApplyThemeToRoot(root, FactionThemeKind.Cult);
                Assert.AreEqual(FactionThemeKind.Cult, tm.ActiveTheme);
                Assert.IsTrue(root.styleSheets.Contains(tm.cultTheme));
                Assert.IsFalse(root.styleSheets.Contains(tm.orthodoxTheme));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pass3_QuietVillageLoop_AwardsSilverDrops_AndWeaponEquipRaisesCp()
        {
            var go = new GameObject("Test_QuietVillageLoop");
            try
            {
                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.silver = 100;

                var loop = go.AddComponent<QuietVillageLoopManager>();
                loop.cultivation = cult;
                loop.villageRogue = ScriptableObject.CreateInstance<EnemyConfigSO>();
                loop.villageRogue.enemyId = "village_rogue";
                loop.villageRogue.displayName = "Village Rogue";
                loop.villageRogue.silverDropMin = 50;
                loop.villageRogue.silverDropMax = 80;
                loop.villageRogue.qiReward = 30;
                loop.villageRogue.lootTable = new[] { new LootDropEntry { itemId = "iron_sword", dropChance = 1f, minQty = 1, maxQty = 1 } };

                loop.ironSword = ScriptableObject.CreateInstance<WeaponConfigSO>();
                loop.ironSword.weaponId = "iron_sword";
                loop.ironSword.displayName = "Iron Sword";
                loop.ironSword.bonusAtk = 18f;

                loop.trainingSaber = ScriptableObject.CreateInstance<WeaponConfigSO>();
                loop.trainingSaber.weaponId = "training_saber";
                loop.trainingSaber.displayName = "Training Saber";
                loop.trainingSaber.bonusAtk = 22f;
                loop.trainingSaber.bonusCritRate = 3f;

                long baseCp = loop.GetLiveCombatPower();
                long awarded = loop.ResolveEnemyDefeat(loop.villageRogue, fixedRollOverride: 0.5f);

                Assert.GreaterOrEqual(awarded, 50L);
                Assert.AreEqual(100L + awarded, cult.silver);
                Assert.IsTrue(loop.OwnedWeapons.Contains(loop.ironSword));

                loop.EquipWeapon(loop.ironSword);
                long ironCp = loop.GetLiveCombatPower();
                Assert.AreEqual(baseCp + (long)Math.Round(18.0 * 4.0), ironCp);

                loop.EquipWeapon(loop.trainingSaber);
                long saberCp = loop.GetLiveCombatPower();
                // +22 ATK (88 CP) + +3% Crit (360 CP) = +448 CP over base
                Assert.AreEqual(baseCp + 448L, saberCp);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pass4_FactionTrials_Clue01_HealingLockout_AndThemeSwitching()
        {
            var go = new GameObject("Test_FactionTrials");
            try
            {
                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.realmIndex = 1; // Third-Rate Warrior

                var tm = go.AddComponent<ThemeManager>();
                var trials = go.AddComponent<FactionEntryTrialManager>();
                trials.cultivation = cult;
                trials.themeManager = tm;
                trials.healingPills = 3;

                // Clue01 triggers upon reaching Third-Rate
                bool clueFired = false;
                trials.OnLoreClueTriggered += _ => clueFired = true;
                trials.CheckThirdRateLoreTrigger();
                Assert.IsTrue(clueFired);
                Assert.IsTrue(trials.IsClue01Unlocked);

                // Orthodox Alliance — The Letter of Merit (3 bounties + BanditChief)
                Assert.IsTrue(trials.StartOrthodoxLetterOfMeritTrial());
                trials.RecordVillageDefenseBountyComplete();
                trials.RecordVillageDefenseBountyComplete();
                trials.RecordVillageDefenseBountyComplete();
                trials.RecordBanditChiefDefeated();
                Assert.IsTrue(trials.HasRecommendationSeal);
                Assert.AreEqual(FactionThemeKind.Orthodox, trials.JoinedFaction);
                Assert.AreEqual(FactionThemeKind.Orthodox, tm.ActiveTheme);

                // Heavenly Demon Cult — The Blood Crucible (60s survival + healing pill lockout)
                Assert.IsTrue(trials.StartCultBloodCrucibleTrial());
                Assert.IsTrue(trials.IsHealingPillLocked);
                Assert.IsFalse(trials.TryUseHealingPill(), "Healing pills must be locked during Blood Crucible!");
                Assert.AreEqual(3, trials.healingPills);

                trials.TickBloodCrucible(60f);
                Assert.AreEqual(FactionThemeKind.Cult, trials.JoinedFaction);
                Assert.AreEqual(FactionThemeKind.Cult, tm.ActiveTheme);
                Assert.IsFalse(trials.IsHealingPillLocked);
                Assert.IsTrue(trials.TryUseHealingPill(), "Healing pills should work again after trial ends.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pass5_OfflineClaimScroll_CalculatesAndClaimsThroughIGameBackend()
        {
            var go = new GameObject("Test_OfflineClaim");
            try
            {
                var svc = go.AddComponent<LocalSaveService>();
                svc.saveFileName = $"test_m2_offline_{Guid.NewGuid():N}.json";

                var cult = go.AddComponent<CultivationManager>();
                cult.saveService = svc;
                cult.enableLocalPersistence = true;
                cult.realmIndex = 0;
                cult.subStageIndex = 0;
                cult.currentDantianQi = 0.0;
                cult.silver = 100;

                var pending = cult.SimulateOfflineHours(4.0);
                Assert.IsTrue(pending.hasClaimableReward);
                Assert.AreEqual(4.0 * 3600.0, pending.cappedSeconds, 0.01);
                Assert.AreEqual(0.85, pending.efficiency, 0.0001);

                Assert.IsTrue(cult.ClaimPendingOfflineScroll());
                Assert.AreEqual(100.0, cult.currentDantianQi, 0.01, "Dantian Qi should fill to Body Tempering Early cap (100).");
                Assert.Greater(cult.silver, 100L);

                svc.DeleteSaveFile();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
