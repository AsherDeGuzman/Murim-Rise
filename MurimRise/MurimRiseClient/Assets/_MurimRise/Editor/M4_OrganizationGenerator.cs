using System.IO;
using MurimRise.M2.UI;
using MurimRise.M4.Organizations;
using UnityEditor;
using UnityEngine;

namespace MurimRise.M4.Editor
{
    /// <summary>
    /// M4 Pass 3 deterministic Editor generator creating all 11 OrganizationConfigSO assets
    /// strictly mirroring murim_rise_m0_economy_systems_sheet.md & murim_rise_m4_all_11_organizations_betrayal_spec.md.
    /// </summary>
    public static class M4_OrganizationGenerator
    {
        public const string OrgsDir = "Assets/_MurimRise/ScriptableObjects/Organizations";

        public static readonly string[] All11OrgIds =
        {
            "namgung", "mount_hua", "wudang", "shaolin", "tang", "zhuge", "beggars",
            "blood_demon", "shadow_demon", "asura_demon", "nether_demon"
        };

        [MenuItem("MurimRise/M4/Generate 11 Organizations")]
        public static void GenerateAll11Organizations()
        {
            if (!Directory.Exists(OrgsDir))
                Directory.CreateDirectory(OrgsDir);

            Sprite defaultRobe = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Hero/hero_torso.png");
            Sprite defaultWeapon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Hero/hero_sword.png");

            // === ORTHODOX ALLIANCE (7) ===
            CreateOrg("namgung", "Namgung Clan", FactionThemeKind.Orthodox, "#38BDF8", "#FFFFFF",
                "Sword Proficiency Lv. 3 + land 3 timed parries in a 1v1 Sword Intent duel",
                "Sword Intent", "Every 4th basic attack deals +40% bonus damage",
                new OrgStarterSkillConfig { skillId = "skill_namgung_01", displayName = "Azure Thrust", cooldownSec = 6f, damageMultiplier = 1.90f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.LinearBurst, summary = "190% ATK linear pierce" },
                new OrgStarterSkillConfig { skillId = "skill_namgung_02", displayName = "Heavenly Thunder Slash", cooldownSec = 16f, damageMultiplier = 3.40f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.LinearBurst, summary = "340% ATK burst; +30% vs. staggered foes" },
                defaultRobe, defaultWeapon);

            CreateOrg("mount_hua", "Mount Hua Sect", FactionThemeKind.Orthodox, "#F472B6", "#141418",
                "Sword Proficiency Lv. 3 + clear a timed speed-trial before the incense burns out",
                "Plum Velocity", "+12% Attack Speed; crits reduce Skill 1 CD by 0.5s",
                new OrgStarterSkillConfig { skillId = "skill_mount_hua_01", displayName = "Falling Petals", cooldownSec = 6f, damageMultiplier = 1.95f, hitCount = 3, mechanicKind = OrgSkillMechanicKind.MultiHitCombo, summary = "3-hit combo (65% ATK each)" },
                new OrgStarterSkillConfig { skillId = "skill_mount_hua_02", displayName = "Plum Blossom Flurry", cooldownSec = 15f, damageMultiplier = 3.30f, hitCount = 6, mechanicKind = OrgSkillMechanicKind.RapidDashBuff, summary = "6-hit rapid dash (55% ATK/hit) + 2s speed buff" },
                defaultRobe, defaultWeapon);

            CreateOrg("wudang", "Wudang Sect", FactionThemeKind.Orthodox, "#2DD4BF", "#D4AF37",
                "Minimum Internal Energy (Qi) threshold + survive a counter-stance duel",
                "Taiji Flow", "+10% Qi regen; 15% of damage taken reflects as Qi damage",
                new OrgStarterSkillConfig { skillId = "skill_wudang_01", displayName = "Circular Deflect", cooldownSec = 7f, damageMultiplier = 1.50f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.ParryShield, summary = "150% ATK + 2s parry shield" },
                new OrgStarterSkillConfig { skillId = "skill_wudang_02", displayName = "Yin-Yang Reversal", cooldownSec = 16f, damageMultiplier = 2.60f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.ConeDebuff, summary = "260% ATK cone + 20% enemy ATK debuff (5s)" },
                defaultRobe, defaultWeapon);

            CreateOrg("shaolin", "Shaolin Sect", FactionThemeKind.Orthodox, "#F59E0B", "#B08D57",
                "Body Tempering / HP threshold + endure 30s against an iron-staff monk",
                "Vajra Body", "+15% Max HP & +10% DEF",
                new OrgStarterSkillConfig { skillId = "skill_shaolin_01", displayName = "Arhat Palm", cooldownSec = 7f, damageMultiplier = 1.60f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.KnockbackStrike, summary = "160% ATK + brief knockback" },
                new OrgStarterSkillConfig { skillId = "skill_shaolin_02", displayName = "Golden Bell Ward", cooldownSec = 18f, damageMultiplier = 2.00f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.HpShieldShockwave, summary = "25% Max HP shield (5s) + 200% ATK shockwave" },
                defaultRobe, defaultWeapon);

            CreateOrg("tang", "Tang Clan", FactionThemeKind.Orthodox, "#A855F7", "#2E8B6E",
                "Hidden Weapon Lv. 3 + brew a Basic Antidote / Poison Vial via Alchemy",
                "Venom Craft", "Attacks apply 1 stack of Poison (3% ATK/s, max 5 stacks)",
                new OrgStarterSkillConfig { skillId = "skill_tang_01", displayName = "Hidden Needle Fan", cooldownSec = 6f, damageMultiplier = 1.80f, hitCount = 3, mechanicKind = OrgSkillMechanicKind.PoisonFan, summary = "3 needles (60% ATK each) + 2 Poison stacks" },
                new OrgStarterSkillConfig { skillId = "skill_tang_02", displayName = "Venom Mist Trap", cooldownSec = 15f, damageMultiplier = 1.80f, hitCount = 4, mechanicKind = OrgSkillMechanicKind.GroundZoneDotSlow, summary = "2.5D ground zone (4s), 45% ATK/s + 20% Slow" },
                defaultRobe, defaultWeapon);

            CreateOrg("zhuge", "Zhuge Clan", FactionThemeKind.Orthodox, "#6366F1", "#D4AF37",
                "Solve a 2.5D Formation Array positioning puzzle + minimum Insight",
                "Tactician's Eye", "+10% Skill Haste for self and co-op party",
                new OrgStarterSkillConfig { skillId = "skill_zhuge_01", displayName = "Feather Fan Gust", cooldownSec = 7f, damageMultiplier = 1.70f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.AoePull, summary = "170% ATK AoE + pulls enemies inward" },
                new OrgStarterSkillConfig { skillId = "skill_zhuge_02", displayName = "Eight Trigrams Array", cooldownSec = 18f, damageMultiplier = 1.50f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.TrigramsBuffZone, summary = "2.5D ground zone (6s); +20% ATK inside, -15% enemy DEF" },
                defaultRobe, defaultWeapon);

            CreateOrg("beggars", "Beggars' Sect", FactionThemeKind.Orthodox, "#D97706", "#64748B",
                "Fist/Palm Lv. 3 + complete 3 Quiet Village rumor/scouting missions",
                "Vagabond Step", "+15% Move Speed & +8% Evasion",
                new OrgStarterSkillConfig { skillId = "skill_beggars_01", displayName = "Dog-Beating Sweep", cooldownSec = 6f, damageMultiplier = 1.75f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.InterruptSweep, summary = "175% ATK arc + Interrupts casts" },
                new OrgStarterSkillConfig { skillId = "skill_beggars_02", displayName = "Dragon Subduing Palm", cooldownSec = 16f, damageMultiplier = 3.10f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.ArmorBreakShockwave, summary = "310% ATK heavy shockwave + Armor Break (4s)" },
                defaultRobe, defaultWeapon);

            // === HEAVENLY DEMON CULT (4) ===
            CreateOrg("blood_demon", "Blood Demon Hall", FactionThemeKind.Cult, "#DC2626", "#111111",
                "Clear a duel after dropping below 30% HP",
                "Bloodlust", "+8% Lifesteal; gain up to +20% ATK as HP drops",
                new OrgStarterSkillConfig { skillId = "skill_blood_demon_01", displayName = "Crimson Rend", cooldownSec = 6f, damageMultiplier = 1.85f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.LifestealStrike, summary = "185% ATK + heals for 25% of damage dealt" },
                new OrgStarterSkillConfig { skillId = "skill_blood_demon_02", displayName = "Blood Sea Wave", cooldownSec = 16f, damageMultiplier = 3.00f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.WideBleedSlash, summary = "300% ATK wide slash + 4s Bleed (120% ATK total)" },
                defaultRobe, defaultWeapon);

            CreateOrg("shadow_demon", "Shadow Demon Hall", FactionThemeKind.Cult, "#7E22CE", "#CBD5E1",
                "Manually evade 5 telegraphed strikes without taking damage",
                "Phantom Step", "+10% Crit Rate; manual dodges guarantee next hit Crits",
                new OrgStarterSkillConfig { skillId = "skill_shadow_demon_01", displayName = "Shadow Blink", cooldownSec = 7f, damageMultiplier = 1.95f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.TeleportBackstab, summary = "Teleport behind target for 195% ATK" },
                new OrgStarterSkillConfig { skillId = "skill_shadow_demon_02", displayName = "Thousand Shadows Cut", cooldownSec = 15f, damageMultiplier = 3.30f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.StealthExecute, summary = "330% ATK single-target + 2s untargetable stealth" },
                defaultRobe, defaultWeapon);

            CreateOrg("asura_demon", "Asura Demon Hall", FactionThemeKind.Cult, "#EA580C", "#27272A",
                "Saber/Spear Lv. 3 + break an enemy's guard gauge in a brute-force duel",
                "Relentless Might", "+12% Heavy Weapon DMG; attacks shred 20% extra guard",
                new OrgStarterSkillConfig { skillId = "skill_asura_demon_01", displayName = "Asura Cleave", cooldownSec = 7f, damageMultiplier = 2.10f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.HeavyArc, summary = "210% ATK heavy arc" },
                new OrgStarterSkillConfig { skillId = "skill_asura_demon_02", displayName = "Annihilation Slam", cooldownSec = 16f, damageMultiplier = 3.60f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.GroundSmashStun, summary = "360% ATK ground smash; stuns non-bosses for 2s" },
                defaultRobe, defaultWeapon);

            CreateOrg("nether_demon", "Nether Demon Hall", FactionThemeKind.Cult, "#10B981", "#18181B",
                "Collect 3 Forbidden Lore Fragments + pass a Qi Deviation trial",
                "Soul Rot", "Skills apply Curse (-10% healing & +10% DoT taken for 6s)",
                new OrgStarterSkillConfig { skillId = "skill_nether_demon_01", displayName = "Wraith Bolt", cooldownSec = 6f, damageMultiplier = 1.65f, hitCount = 1, mechanicKind = OrgSkillMechanicKind.RangedCurseBolt, summary = "165% ATK ranged bolt + spreads Curse" },
                new OrgStarterSkillConfig { skillId = "skill_nether_demon_02", displayName = "Nether Corruption", cooldownSec = 16f, damageMultiplier = 3.00f, hitCount = 5, mechanicKind = OrgSkillMechanicKind.CursedZoneQiDrain, summary = "2.5D cursed zone (5s), 60% ATK/s + drains enemy Qi" },
                defaultRobe, defaultWeapon);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MurimRise][M4] Generated all 11 OrganizationConfigSO assets cleanly.");
        }

        private static void CreateOrg(
            string id, string displayName, FactionThemeKind faction, string primaryHex, string accentHex,
            string req, string passiveName, string passiveDesc,
            OrgStarterSkillConfig s1, OrgStarterSkillConfig s2,
            Sprite robe, Sprite weapon)
        {
            string path = $"{OrgsDir}/Org_{id}.asset";
            var so = AssetDatabase.LoadAssetAtPath<OrganizationConfigSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<OrganizationConfigSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.orgId = id;
            so.displayName = displayName;
            so.faction = faction;
            so.primaryVfxHex = primaryHex;
            so.accentVfxHex = accentHex;
            so.entryRequirementSummary = req;
            so.passiveName = passiveName;
            so.passiveDescription = passiveDesc;
            so.skill1 = s1;
            so.skill2 = s2;
            so.modularRobeSprite = robe;
            so.modularWeaponSprite = weapon;
            EditorUtility.SetDirty(so);
        }
    }
}
