using System.Linq;
using MurimRise.M7.Editor;
using MurimRise.M7.Expansion;
using MurimRise.M7.LiveOps;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MurimRise.Tests.EditMode
{
    /// <summary>
    /// Unity EditMode Tests for M7 Post-Launch LiveOps, Expanded Mastery Trees,
    /// 4 Endgame Regions, 5 Multi-Phase World Bosses & Heaven Usurping Climax (Passes 4-5).
    /// </summary>
    public class M7_LiveOpsAndExpansionTests
    {
        [Test]
        public void LiveOpsMiniPass_ClaimsFreeAndPremiumRewards_AndBlocksDuplicates()
        {
            var go = new GameObject("LiveOpsTester");
            try
            {
                var presenter = go.AddComponent<LiveOpsAndMasteryPresenter>();
                presenter.AddEventPoints(250);
                presenter.UnlockPremiumPassTrack();

                // Claim Tier 1 (Free 30 + Prem 90 = 120 Jade, 1500 Silver)
                bool ok1 = presenter.TryClaimPassTier(1, out long jade1, out long silver1);
                Assert.IsTrue(ok1);
                Assert.AreEqual(120, jade1);
                Assert.AreEqual(1500, silver1);

                // Duplicate Tier 1 claim blocked
                bool dup = presenter.TryClaimPassTier(1, out _, out _);
                Assert.IsFalse(dup);

                // Next claimable tier should be Tier 2
                Assert.AreEqual(2, presenter.GetNextClaimableTier());
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MasteryTree_UnlocksEquipsSecretArt_AndSuspendsWithoutDeletingOnOrgTransfer()
        {
            var go = new GameObject("MasteryTester");
            try
            {
                var presenter = go.AddComponent<LiveOpsAndMasteryPresenter>();
                presenter.playerRealmIndex = 5;
                presenter.playerSilver = 50_000;
                presenter.playerRefiningDust = 100;
                presenter.InitializeDefaultMasteryCatalog("namgung");

                // Unlock & Equip Tier-2 Namgung Secret Art
                Assert.IsTrue(presenter.TryUnlockOrUpgradeMastery("namgung_t2_sky_cleaver", out _));
                Assert.IsTrue(presenter.TryEquipSecretArt("namgung_t2_sky_cleaver"));
                Assert.AreEqual("namgung_t2_sky_cleaver", presenter.equippedSecretArtNodeId);

                // Transfer to Mount Hua -> Namgung node is SUSPENDED (never deleted!), unequipped from active slot
                presenter.OnOrganizationChanged("mount_hua");
                var namgungNode = presenter.masteryNodes.First(n => n.nodeId == "namgung_t2_sky_cleaver");
                Assert.IsTrue(namgungNode.isSuspended);
                Assert.AreEqual(1, namgungNode.currentRank);
                Assert.AreEqual(string.Empty, presenter.equippedSecretArtNodeId);

                // Rejoin Namgung -> immediately restored & re-equippable
                presenter.OnOrganizationChanged("namgung");
                Assert.IsFalse(namgungNode.isSuspended);
                Assert.IsTrue(presenter.TryEquipSecretArt("namgung_t2_sky_cleaver"));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void M7ExpansionGenerator_CreatesAll4RegionsAnd5MultiPhaseWorldBosses()
        {
            M7_ExpansionGenerator.GenerateExpansionAssets();

            foreach (string regionId in M7_ExpansionGenerator.All4RegionIds)
            {
                string path = $"{M7_ExpansionGenerator.RegionsDir}/Region_{regionId}.asset";
                var region = AssetDatabase.LoadAssetAtPath<RegionConfigSO>(path);
                Assert.IsNotNull(region, $"Missing RegionConfigSO at {path}");
                Assert.AreEqual(regionId, region.regionId);
                Assert.IsNotEmpty(region.signatureBossKey);
            }

            foreach (string bossKey in M7_ExpansionGenerator.All5BossKeys)
            {
                string path = $"{M7_ExpansionGenerator.BossesDir}/Boss_{bossKey}.asset";
                var boss = AssetDatabase.LoadAssetAtPath<WorldBossConfigSO>(path);
                Assert.IsNotNull(boss, $"Missing WorldBossConfigSO at {path}");
                Assert.AreEqual(bossKey, boss.bossKey);
                Assert.Greater(boss.maxHp, 0);
                Assert.IsNotEmpty(boss.phase2Mechanic);
                Assert.IsNotEmpty(boss.phase3Mechanic);
            }
        }

        [Test]
        public void WorldBossRaidPresenter_TransitionsPhases_AppliesDualClueBonus_AndTriggersClimaxCutIn()
        {
            var go = new GameObject("WorldBossTester");
            try
            {
                var presenter = go.AddComponent<WorldBossRaidPresenter>();
                presenter.bossKey = "UsurperGrandmaster";
                presenter.isClimaxBoss = true;
                presenter.maxHp = 500_000;
                presenter.currentHp = 500_000;
                presenter.currentPhase = 1;
                presenter.hasDualFactionInvestigationClue = true;

                // Pass 2 counter-mechanics (+20%) + Dual-Faction Investigation Clue (+25%) = 1.45x multiplier!
                presenter.RecordMechanicCheckPassed();
                presenter.RecordMechanicCheckPassed();
                Assert.AreEqual(1.45, presenter.CurrentMechanicMultiplier, 0.001);

                // Attack 1: 200,000 * 1.45 = 290,000 -> Remaining 210,000 (42% -> Phase 2)
                presenter.ApplyRaidAttack(200_000, out bool def1);
                Assert.IsFalse(def1);
                Assert.AreEqual(2, presenter.currentPhase);

                // Attack 2: 100,000 * 1.45 = 145,000 -> Remaining 65,000 (13% -> Phase 3)
                presenter.ApplyRaidAttack(100_000, out bool def2);
                Assert.IsFalse(def2);
                Assert.AreEqual(3, presenter.currentPhase);

                // Attack 3: finishes boss -> triggers Heaven Usurping Climax narrative cut-in!
                presenter.ApplyRaidAttack(60_000, out bool def3);
                Assert.IsTrue(def3);
                Assert.AreEqual(0, presenter.currentHp);
                Assert.IsTrue(presenter.climaxCutInTriggered);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
