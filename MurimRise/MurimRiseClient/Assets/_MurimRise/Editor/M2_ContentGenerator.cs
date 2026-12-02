using System.IO;
using MurimRise.M2.Content;
using UnityEditor;
using UnityEngine;

namespace MurimRise.M2.Editor
{
    /// <summary>
    /// M2 Pass 1 deterministic ScriptableObject asset generator (zero hand-edited YAML).
    /// Creates all Quiet Village Enemies, Starter Weapons, Consumables, and Clue01_PoisonedLedger.
    /// </summary>
    public static class M2_ContentGenerator
    {
        public const string BaseSoDir = "Assets/_MurimRise/ScriptableObjects/QuietVillage";
        public const string EnemiesDir = BaseSoDir + "/Enemies";
        public const string EquipmentDir = BaseSoDir + "/Equipment";
        public const string ConsumablesDir = BaseSoDir + "/Consumables";
        public const string LoreDir = BaseSoDir + "/Lore";

        [MenuItem("MurimRise/M2/Generate Quiet Village Assets")]
        public static void GenerateAllQuietVillageAssets()
        {
            EnsureDir(EnemiesDir);
            EnsureDir(EquipmentDir);
            EnsureDir(ConsumablesDir);
            EnsureDir(LoreDir);

            // 1. Enemies: VillageRogue, ForestBoar, BanditScout, BanditChief (Boss)
            CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesDir}/VillageRogue.asset", so =>
            {
                so.enemyId = "village_rogue";
                so.displayName = "Village Rogue";
                so.isBoss = false;
                so.maxHp = 220f;
                so.atk = 22f;
                so.def = 10f;
                so.silverDropMin = 45;
                so.silverDropMax = 80;
                so.qiReward = 30.0;
                so.telegraphRadius = 1.6f;
                so.telegraphDuration = 0.85f;
                so.interruptWindowDuration = 0.0f;
                so.spriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Bandit/bandit_idle_0.png");
                so.lootTable = new[]
                {
                    new LootDropEntry { itemId = "iron_sword", dropChance = 0.20f, minQty = 1, maxQty = 1 },
                    new LootDropEntry { itemId = "pill_qi_gathering", dropChance = 0.15f, minQty = 1, maxQty = 1 }
                };
            });

            CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesDir}/ForestBoar.asset", so =>
            {
                so.enemyId = "forest_boar";
                so.displayName = "Forest Boar";
                so.isBoss = false;
                so.maxHp = 310f;
                so.atk = 27f;
                so.def = 16f;
                so.silverDropMin = 60;
                so.silverDropMax = 105;
                so.qiReward = 40.0;
                so.telegraphRadius = 1.85f;
                so.telegraphDuration = 0.90f;
                so.interruptWindowDuration = 0.0f;
                so.spriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/BanditBruiser/bruiser_idle_0.png");
                so.lootTable = new[]
                {
                    new LootDropEntry { itemId = "training_saber", dropChance = 0.18f, minQty = 1, maxQty = 1 },
                    new LootDropEntry { itemId = "calming_pill", dropChance = 0.12f, minQty = 1, maxQty = 1 }
                };
            });

            CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesDir}/BanditScout.asset", so =>
            {
                so.enemyId = "bandit_scout";
                so.displayName = "Bandit Scout";
                so.isBoss = false;
                so.maxHp = 260f;
                so.atk = 26f;
                so.def = 13f;
                so.silverDropMin = 55;
                so.silverDropMax = 95;
                so.qiReward = 38.0;
                so.telegraphRadius = 1.75f;
                so.telegraphDuration = 0.85f;
                so.interruptWindowDuration = 0.0f;
                so.spriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/BanditKnife/knife_idle_0.png");
                so.lootTable = new[]
                {
                    new LootDropEntry { itemId = "iron_sword", dropChance = 0.15f, minQty = 1, maxQty = 1 },
                    new LootDropEntry { itemId = "training_saber", dropChance = 0.15f, minQty = 1, maxQty = 1 }
                };
            });

            CreateOrUpdateAsset<EnemyConfigSO>($"{EnemiesDir}/BanditChief.asset", so =>
            {
                so.enemyId = "boss_quiet_village_bandit_chief";
                so.displayName = "Quiet Village Bandit Chief";
                so.isBoss = true;
                so.maxHp = 1450f;
                so.atk = 58f;
                so.def = 34f;
                so.silverDropMin = 350;
                so.silverDropMax = 550;
                so.qiReward = 180.0;
                so.telegraphRadius = 2.65f;
                so.telegraphDuration = 1.20f;       // Exact M1/M2 1.2s red ground slam telegraph
                so.interruptWindowDuration = 0.80f; // Exact M1/M2 0.8s red-flash interrupt window
                so.spriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/BossBanditChief/chief_idle_0.png");
                so.portraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_boss_bandit_chief.png");
                so.lootTable = new[]
                {
                    new LootDropEntry { itemId = "training_saber", dropChance = 0.65f, minQty = 1, maxQty = 1 },
                    new LootDropEntry { itemId = "pill_qi_gathering", dropChance = 1.00f, minQty = 1, maxQty = 2 }
                };
            });

            // 2. Starter Weapons: IronSword (+18 ATK), TrainingSaber (+22 ATK, +3% Crit)
            CreateOrUpdateAsset<WeaponConfigSO>($"{EquipmentDir}/IronSword.asset", so =>
            {
                so.weaponId = "iron_sword";
                so.displayName = "Iron Sword";
                so.weaponFamily = WeaponFamily.Sword;
                so.rarity = ItemRarity.Common;
                so.bonusAtk = 18f;
                so.bonusCritRate = 0f;
                so.iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_skill_slash.png");
                so.weaponSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Hero/hero_sword.png");
            });

            CreateOrUpdateAsset<WeaponConfigSO>($"{EquipmentDir}/TrainingSaber.asset", so =>
            {
                so.weaponId = "training_saber";
                so.displayName = "Training Saber";
                so.weaponFamily = WeaponFamily.Saber;
                so.rarity = ItemRarity.Rare;
                so.bonusAtk = 22f;
                so.bonusCritRate = 3f;
                so.iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_skill_slash.png");
                so.weaponSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Hero/hero_sword.png");
            });

            // 3. Consumables: QiGatheringPill, CalmingPill
            CreateOrUpdateAsset<ConsumableConfigSO>($"{ConsumablesDir}/QiGatheringPill.asset", so =>
            {
                so.itemId = "pill_qi_gathering";
                so.displayName = "Qi Gathering Pill";
                so.consumableType = ConsumableType.BreakthroughPill;
                so.description = "Required Alchemy sink (1x) for Body Tempering -> Third-Rate Breakthrough Trial.";
                so.iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_refine_seal.png");
            });

            CreateOrUpdateAsset<ConsumableConfigSO>($"{ConsumablesDir}/CalmingPill.asset", so =>
            {
                so.itemId = "calming_pill";
                so.displayName = "Calming Pill";
                so.consumableType = ConsumableType.CalmingPill;
                so.description = "Instantly clears the 30-minute Meridian Recovery cooldown after a failed Breakthrough Trial.";
                so.iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_refine_seal.png");
            });

            // 4. Lore Clue: Clue01_PoisonedLedger (First Heaven Usurping lead)
            CreateOrUpdateAsset<LoreClueConfigSO>($"{LoreDir}/Clue01_PoisonedLedger.asset", so =>
            {
                so.clueId = "clue_01_poisoned_ledger";
                so.title = "Clue I: The Poisoned Ledger";
                so.summaryText = "Recovered from the Quiet Village Bandit Chief: a torn apothecary manifest bearing dual wax seals — one from an Orthodox council storehouse, one from Demon Mountain — detailing a dormant dual-half catalyst linked to the ten-year-old Vacant Thrones duel.";
                so.factionTag = "HeavenUsurping";
                so.portraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_hero_quiet_village.png");
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MurimRise][M2] Generated all 9 Quiet Village ScriptableObject assets cleanly.");
        }

        private static void EnsureDir(string assetDir)
        {
            if (!Directory.Exists(assetDir))
                Directory.CreateDirectory(assetDir);
        }

        private static T CreateOrUpdateAsset<T>(string assetPath, System.Action<T> populate) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            populate(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
