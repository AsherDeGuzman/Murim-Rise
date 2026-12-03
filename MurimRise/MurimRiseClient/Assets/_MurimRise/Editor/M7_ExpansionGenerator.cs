using System.IO;
using MurimRise.M7.Expansion;
using UnityEditor;
using UnityEngine;

namespace MurimRise.M7.Editor
{
    /// <summary>
    /// M7 Pass 5 deterministic Editor generator creating all 4 Endgame Regions and all 5 Multi-Phase World Bosses
    /// strictly mirroring murim_rise_m7_post_launch_liveops_dtc_webshop_expansion_spec.md & M7ExpansionCatalog.cs.
    /// Zero hand-edited YAML scenes/prefabs.
    /// </summary>
    public static class M7_ExpansionGenerator
    {
        public const string ExpansionRootDir = "Assets/_MurimRise/ScriptableObjects/Expansion";
        public const string RegionsDir = ExpansionRootDir + "/Regions";
        public const string BossesDir = ExpansionRootDir + "/WorldBosses";

        public static readonly string[] All4RegionIds =
        {
            "black_wind_valley",
            "demon_mountain",
            "ancient_battlefield",
            "secret_summit"
        };

        public static readonly string[] All5BossKeys =
        {
            "BlackPython",
            "IronApe",
            "BloodMoon",
            "SwordSpirit",
            "UsurperGrandmaster"
        };

        [MenuItem("MurimRise/M7/Generate Expansion Assets")]
        public static void GenerateExpansionAssets()
        {
            if (!Directory.Exists(RegionsDir)) Directory.CreateDirectory(RegionsDir);
            if (!Directory.Exists(BossesDir)) Directory.CreateDirectory(BossesDir);

            Sprite defaultBackdrop = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/courtyard_floor.png");
            Sprite defaultBossSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Enemy/bandit_torso.png");

            // === 4 ENDGAME REGIONS (Matches M7ExpansionCatalog.EndgameRegions) ===
            CreateRegion("black_wind_valley", "Black Wind Valley", 4,
                "Venomous canyon patrolled by rogue alchemists and toxic beasts.",
                "BlackPython", defaultBackdrop, new Color(0.10f, 0.22f, 0.16f, 1f), new Color(0.20f, 0.85f, 0.45f, 1f));

            CreateRegion("demon_mountain", "Demon Mountain", 5,
                "Obsidian fortress where the Heavenly Demon retreated in seclusion.",
                "BloodMoon", defaultBackdrop, new Color(0.24f, 0.10f, 0.10f, 1f), new Color(0.92f, 0.32f, 0.18f, 1f));

            CreateRegion("ancient_battlefield", "Ancient Battlefield", 6,
                "Scarred valley littered with ancient sword remnants and iron monoliths.",
                "SwordSpirit", defaultBackdrop, new Color(0.16f, 0.16f, 0.24f, 1f), new Color(0.45f, 0.72f, 1.00f, 1f));

            CreateRegion("secret_summit", "The Secret Summit", 7,
                "Site of the sabotaged Ten-Year Duel and the buried Inversion Array.",
                "UsurperGrandmaster", defaultBackdrop, new Color(0.12f, 0.10f, 0.20f, 1f), new Color(0.95f, 0.80f, 0.35f, 1f));

            // === 5 MULTI-PHASE WORLD BOSSES (Matches M7ExpansionCatalog.WorldBosses) ===
            CreateWorldBoss("BlackPython", "Black Python King", "black_wind_valley", false,
                2_500_000, 320f, 4,
                "AntidoteActive",
                "Venom Deluge (2.5D poison pools)",
                "Coiled Miasma (requires Antidote)",
                defaultBossSprite, new Color(0.18f, 0.78f, 0.42f, 1f));

            CreateWorldBoss("IronApe", "Iron Mountain Ape", "black_wind_valley", false,
                3_200_000, 460f, 5,
                "GuardBreak",
                "Seismic Ground Shatter (1.2s slam)",
                "Iron Hide Rampage (shred guard gauge)",
                defaultBossSprite, new Color(0.85f, 0.48f, 0.18f, 1f));

            CreateWorldBoss("BloodMoon", "Blood Moon Elder", "demon_mountain", false,
                4_500_000, 520f, 6,
                "InterruptCast",
                "Crimson Drain Array (interrupt 0.8s)",
                "Eclipse Siphon (dodge blood waves)",
                defaultBossSprite, new Color(0.86f, 0.14f, 0.18f, 1f));

            CreateWorldBoss("SwordSpirit", "Ancient Sword Spirit", "ancient_battlefield", false,
                6_000_000, 640f, 7,
                "TimedParry",
                "Ten-Thousand Sword Rain (parry 3x)",
                "Detached Air Qi Slash (manhwa cut-in)",
                defaultBossSprite, new Color(0.32f, 0.74f, 0.98f, 1f));

            CreateWorldBoss("UsurperGrandmaster", "Heaven Usurping Grandmaster", "secret_summit", true,
                10_000_000, 780f, 8,
                "DualFactionClues",
                "Buried Inversion Array (reverses Qi)",
                "Vacant Throne Convergence (Climax Finale)",
                defaultBossSprite, new Color(0.95f, 0.78f, 0.28f, 1f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MurimRise M7] Generated 4 Endgame Regions & 5 Multi-Phase World Boss ScriptableObjects.");
        }

        private static void CreateRegion(
            string regionId, string displayName, int realmIndex, string lore,
            string bossKey, Sprite backdrop, Color fog, Color accent)
        {
            string path = $"{RegionsDir}/Region_{regionId}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<RegionConfigSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RegionConfigSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.regionId = regionId;
            asset.displayName = displayName;
            asset.recommendedRealmIndex = realmIndex;
            asset.loreSummary = lore;
            asset.signatureBossKey = bossKey;
            asset.backdropSprite = backdrop;
            asset.ambientFogColor = fog;
            asset.accentLightingColor = accent;

            EditorUtility.SetDirty(asset);
        }

        private static void CreateWorldBoss(
            string bossKey, string displayName, string regionId, bool isClimax,
            long maxHp, float defense, int realmIndex,
            string mech1, string mech2, string mech3, Sprite sprite, Color tint)
        {
            string path = $"{BossesDir}/Boss_{bossKey}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<WorldBossConfigSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WorldBossConfigSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.bossKey = bossKey;
            asset.displayName = displayName;
            asset.regionId = regionId;
            asset.isClimaxBoss = isClimax;
            asset.maxHp = maxHp;
            asset.defense = defense;
            asset.recommendedRealmIndex = realmIndex;
            asset.requiredMechanicPrompt = mech1;
            asset.phase2Mechanic = mech2;
            asset.phase3Mechanic = mech3;
            asset.bossSprite = sprite;
            asset.portraitSprite = sprite;
            asset.auraTint = tint;

            EditorUtility.SetDirty(asset);
        }
    }
}
