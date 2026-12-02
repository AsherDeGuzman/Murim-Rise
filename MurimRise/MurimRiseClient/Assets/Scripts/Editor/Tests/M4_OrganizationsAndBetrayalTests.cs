using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.M2.UI;
using MurimRise.M4.Editor;
using MurimRise.M4.Organizations;
using MurimRise.M4.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MurimRise.Editor.Tests
{
    /// <summary>
    /// Unity Test Framework suite covering M4 Passes 3, 4 & 5:
    /// - Pass 3: All 11 OrganizationConfigSOs load cleanly with distinct VFX palettes & shared-rig MaterialPropertyBlock swaps
    /// - Pass 4: Recruitment Hall filters strictly by faction (7 Orthodox vs 4 Cult) & Transfer/Betrayal lockouts
    /// - Pass 5: Escape Gauntlet victory flips UI theme, grants "Apostate" badge, preserves paid progress, and populates Oathbreaker Bounties
    /// </summary>
    public class M4_OrganizationsAndBetrayalTests
    {
        [Test]
        public void Pass3_All11Organizations_LoadCleanly_ApplyDistinctPalettes_AndExecuteStarterKits()
        {
            M4_OrganizationGenerator.GenerateAll11Organizations();

            var go = new GameObject("Test_SharedRig");
            try
            {
                var robeSr = go.AddComponent<SpriteRenderer>();
                var vfxChild = new GameObject("InkSlashVfx");
                vfxChild.transform.SetParent(go.transform);
                var vfxSr = vfxChild.AddComponent<SpriteRenderer>();
                var sharedMat = new Material(Shader.Find("Sprites/Default"));
                vfxSr.sharedMaterial = sharedMat;

                var appearance = go.AddComponent<ModularCharacterAppearance>();
                appearance.robeRenderer = robeSr;
                appearance.inkSlashVfxRenderers = new[] { vfxSr };

                var executor = go.AddComponent<OrganizationSkillExecutor>();
                executor.appearance = appearance;

                var seenHexes = new HashSet<string>();
                int orthodoxCount = 0;
                int cultCount = 0;

                foreach (string id in M4_OrganizationGenerator.All11OrgIds)
                {
                    var org = AssetDatabase.LoadAssetAtPath<OrganizationConfigSO>($"{M4_OrganizationGenerator.OrgsDir}/Org_{id}.asset");
                    Assert.NotNull(org, $"Missing OrganizationConfigSO for {id}");
                    Assert.IsTrue(seenHexes.Add(org.primaryVfxHex), $"Duplicate VFX hex {org.primaryVfxHex} on {id}");

                    if (org.faction == FactionThemeKind.Orthodox) orthodoxCount++;
                    else if (org.faction == FactionThemeKind.Cult) cultCount++;

                    executor.SetOrganization(org);
                    // Shared material must NOT be duplicated!
                    Assert.AreSame(sharedMat, vfxSr.sharedMaterial, "MaterialPropertyBlock swap must never duplicate Material instances.");

                    var s1 = executor.ExecuteSkill(1, heroAtk: 200, heroMaxHp: 2000, targetDef: 100, targetCasting: true);
                    var s2 = executor.ExecuteSkill(2, heroAtk: 200, heroMaxHp: 2000, targetDef: 100, targetStaggered: true);
                    Assert.NotNull(s1); Assert.Greater(s1.ComputedDamage, 0.0);
                    Assert.NotNull(s2); Assert.Greater(s2.ComputedDamage, 0.0);
                }

                Assert.AreEqual(7, orthodoxCount);
                Assert.AreEqual(4, cultCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pass4_And_Pass5_RecruitmentFiltering_WarLockout_AndEscapeGauntletThemeFlip()
        {
            M4_OrganizationGenerator.GenerateAll11Organizations();
            var all11 = new List<OrganizationConfigSO>();
            foreach (string id in M4_OrganizationGenerator.All11OrgIds)
                all11.Add(AssetDatabase.LoadAssetAtPath<OrganizationConfigSO>($"{M4_OrganizationGenerator.OrgsDir}/Org_{id}.asset"));

            var go = new GameObject("Test_M4_HubAndGauntlet");
            try
            {
                var cult = go.AddComponent<CultivationManager>();
                cult.enableLocalPersistence = false;
                cult.realmIndex = 4; // Peak Expert
                cult.vipTier = 7;
                cult.currentDantianQi = 50_000.0;
                cult.silver = 1000;

                var tm = go.AddComponent<ThemeManager>();
                tm.ApplyTheme(FactionThemeKind.Orthodox);

                var hub = go.AddComponent<OrganizationHubPresenter>();
                hub.all11Organizations = all11.ToArray();
                hub.themeManager = tm;
                hub.cultivation = cult;
                hub.currentFaction = FactionThemeKind.Orthodox;
                hub.contributionTokens = 2000;

                var gauntlet = go.AddComponent<EscapeGauntletManager>();
                gauntlet.themeManager = tm;
                gauntlet.orgHub = hub;
                gauntlet.cultivation = cult;
                hub.escapeGauntlet = gauntlet;

                // Pass 4: Faction filtering returns 7 Orthodox vs 4 Cult
                Assert.AreEqual(7, hub.GetFactionEligibleOrganizations(FactionThemeKind.Orthodox).Count);
                Assert.AreEqual(4, hub.GetFactionEligibleOrganizations(FactionThemeKind.Cult).Count);

                // War Week 3 & Sitting Leader lockouts block betrayal
                hub.currentSeasonWeek = 3;
                Assert.IsFalse(hub.TryLaunchBetrayalGauntlet());
                hub.currentSeasonWeek = 1;
                hub.isSittingLeader = true;
                Assert.IsFalse(hub.TryLaunchBetrayalGauntlet());

                // Pass 5: Launch Escape Gauntlet -> defeat 3 Enforcers -> flips theme to Cult + Apostate badge + Bounty + Paid Progress Protection!
                hub.isSittingLeader = false;
                Assert.IsTrue(hub.TryLaunchBetrayalGauntlet());
                Assert.IsTrue(gauntlet.IsGauntletActive);

                gauntlet.RecordEnforcerDefeated();
                gauntlet.RecordEnforcerDefeated();
                gauntlet.RecordEnforcerDefeated();

                Assert.IsFalse(gauntlet.IsGauntletActive);
                Assert.AreEqual(FactionThemeKind.Cult, tm.ActiveTheme);
                Assert.AreEqual(FactionThemeKind.Cult, hub.currentFaction);
                Assert.AreEqual("Apostate", gauntlet.ActiveTitleBadge);
                Assert.IsTrue(hub.isApostate);
                Assert.AreEqual(1, gauntlet.ActiveOathbreakerBounties.Count);
                Assert.AreEqual(FactionThemeKind.Orthodox, gauntlet.ActiveOathbreakerBounties[0].formerFaction);

                // Paid Progress Protection + 50% token->Silver conversion verified!
                Assert.AreEqual(4, cult.realmIndex);
                Assert.AreEqual(7, cult.vipTier);
                Assert.AreEqual(50_000.0, cult.currentDantianQi, 0.01);
                Assert.AreEqual(2000L, cult.silver); // 1000 + (2000 * 50%)
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
