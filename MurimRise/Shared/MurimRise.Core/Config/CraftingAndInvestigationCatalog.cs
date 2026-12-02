using System;
using System.Collections.Generic;
using System.Linq;

namespace MurimRise.Core.Config
{
    public enum CraftingStationType
    {
        AlchemyFurnace = 1,
        BlacksmithForge = 2,
        FormationWorkshop = 3
    }

    public enum MarketCurrencyKind
    {
        Silver = 1,
        MarketJade = 2
    }

    public enum PriceBandCategory
    {
        ConsumableOrMaterial = 1, // +/- 30% of rolling 7-day average
        RareDropOrHighRollArmor = 2 // +/- 50% of rolling 7-day average
    }

    public sealed class CraftingIngredientSpec
    {
        public string ItemId { get; }
        public int Quantity { get; }
        public CraftingIngredientSpec(string itemId, int quantity) { ItemId = itemId; Quantity = quantity; }
    }

    public sealed class CraftingRecipeSpec
    {
        public string RecipeId { get; }
        public CraftingStationType Station { get; }
        public string OutputItemId { get; }
        public string DisplayName { get; }
        public int CraftTimeSec { get; }
        public long SilverCost { get; }
        public MarketCurrencyKind TradeCurrency { get; }
        public PriceBandCategory BandCategory { get; }
        public long ReferenceMarketPrice { get; }
        public IReadOnlyList<CraftingIngredientSpec> Ingredients { get; }

        public CraftingRecipeSpec(
            string recipeId, CraftingStationType station, string outputItemId, string displayName,
            int craftTimeSec, long silverCost, MarketCurrencyKind tradeCurrency,
            PriceBandCategory bandCategory, long referenceMarketPrice,
            params CraftingIngredientSpec[] ingredients)
        {
            RecipeId = recipeId;
            Station = station;
            OutputItemId = outputItemId;
            DisplayName = displayName;
            CraftTimeSec = craftTimeSec;
            SilverCost = silverCost;
            TradeCurrency = tradeCurrency;
            BandCategory = bandCategory;
            ReferenceMarketPrice = referenceMarketPrice;
            Ingredients = ingredients;
        }
    }

    public sealed class InvestigationCluePillarSpec
    {
        public string ClueId { get; }
        public string Title { get; }
        public string Revelation { get; }
        public string OrthodoxEvidence { get; }
        public string CultEvidence { get; }

        public InvestigationCluePillarSpec(string clueId, string title, string revelation, string orthodoxEvidence, string cultEvidence)
        {
            ClueId = clueId;
            Title = title;
            Revelation = revelation;
            OrthodoxEvidence = orthodoxEvidence;
            CultEvidence = cultEvidence;
        }
    }

    /// <summary>
    /// Canonical M5 Crafting Stations (3), Martial Exchange Anti-RMT rules, and Heaven Usurping Investigation Board catalog.
    /// Mirrors murim_rise_master_plan_v2.md Sections 3 & 7 and DesignData/economy_crafting_seasons.json.
    /// </summary>
    public static class CraftingAndInvestigationCatalog
    {
        public const double ConsumablePriceBandPercent = 0.30; // +/- 30%
        public const double RareArmorPriceBandPercent = 0.50;  // +/- 50%

        public static readonly IReadOnlyList<CraftingRecipeSpec> Recipes = new[]
        {
            // === ALCHEMY FURNACE (12 recipes: Calming, Antidote, Poison, + all 9 M0 Breakthrough Pills) ===
            new CraftingRecipeSpec("rcp_calming_pill",       CraftingStationType.AlchemyFurnace, "calming_pill",          "Calming Pill",           45,   250,     MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 450,    new CraftingIngredientSpec("herb_dew_lotus", 3)),
            new CraftingRecipeSpec("rcp_basic_antidote",     CraftingStationType.AlchemyFurnace, "basic_antidote",        "Basic Antidote Vial",    30,   180,     MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 320,    new CraftingIngredientSpec("herb_dew_lotus", 2)),
            new CraftingRecipeSpec("rcp_basic_poison_vial",  CraftingStationType.AlchemyFurnace, "basic_poison_vial",     "Basic Poison Vial",      30,   180,     MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 350,    new CraftingIngredientSpec("herb_dew_lotus", 2), new CraftingIngredientSpec("mat_venom_gland", 1)),
            new CraftingRecipeSpec("rcp_qi_gathering",       CraftingStationType.AlchemyFurnace, "pill_qi_gathering",     "Qi Gathering Pill",      60,   300,     MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 500,    new CraftingIngredientSpec("herb_dew_lotus", 3)),
            new CraftingRecipeSpec("rcp_meridian_opening",   CraftingStationType.AlchemyFurnace, "pill_meridian_opening", "Meridian Opening Pill",  120,  1200,    MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 2000,   new CraftingIngredientSpec("herb_iron_ginseng", 5)),
            new CraftingRecipeSpec("rcp_spirit_essence",     CraftingStationType.AlchemyFurnace, "pill_spirit_essence",   "Spirit Essence Pill",    240,  4500,    MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 40,     new CraftingIngredientSpec("herb_crimson_lingzhi", 7)),
            new CraftingRecipeSpec("rcp_bone_tempering",     CraftingStationType.AlchemyFurnace, "pill_bone_tempering",   "Bone Tempering Pill",    480,  15000,   MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 80,     new CraftingIngredientSpec("herb_jade_marrow", 9)),
            new CraftingRecipeSpec("rcp_pure_yang_yin",      CraftingStationType.AlchemyFurnace, "pill_pure_yang_yin",    "Pure Yang / Yin Pill",   900,  50000,   MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 150,    new CraftingIngredientSpec("herb_blood_orchid", 12)),
            new CraftingRecipeSpec("rcp_heart_intent",       CraftingStationType.AlchemyFurnace, "pill_heart_intent",     "Heart-Intent Elixir",    1800, 180000,  MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 280,    new CraftingIngredientSpec("herb_frost_snow_lotus", 15)),
            new CraftingRecipeSpec("rcp_dragon_blood",       CraftingStationType.AlchemyFurnace, "pill_dragon_blood",     "Dragon-Blood Pill",      2700, 550000,  MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 500,    new CraftingIngredientSpec("herb_nine_heavens_root", 18)),
            new CraftingRecipeSpec("rcp_heaven_forged",      CraftingStationType.AlchemyFurnace, "pill_heaven_forged",    "Heaven-Forged Pill",     3600, 1600000, MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 900,    new CraftingIngredientSpec("herb_sovereign_spirit_dew", 24)),
            new CraftingRecipeSpec("rcp_saint_ascension",    CraftingStationType.AlchemyFurnace, "pill_saint_ascension",  "Saint Ascension Elixir", 7200, 4500000, MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 1600,   new CraftingIngredientSpec("herb_sovereign_spirit_dew", 35)),

            // === BLACKSMITH FORGE (4 recipes) ===
            new CraftingRecipeSpec("rcp_refinement_stone",    CraftingStationType.BlacksmithForge, "mat_refinement_stone", "Refinement Stone",           90,  1200,  MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial,    1800, new CraftingIngredientSpec("mat_cold_iron_ore", 5)),
            new CraftingRecipeSpec("rcp_frontier_robe_t1",    CraftingStationType.BlacksmithForge, "armor_frontier_t1",    "Tempered Frontier Robe",     180, 3500,  MarketCurrencyKind.Silver,     PriceBandCategory.RareDropOrHighRollArmor, 5500, new CraftingIngredientSpec("mat_cold_iron_ore", 10), new CraftingIngredientSpec("mat_woven_silk", 6)),
            new CraftingRecipeSpec("rcp_elite_jade_armor_t2", CraftingStationType.BlacksmithForge, "armor_elite_t2",       "Spirit-Weave Martial Armor", 600, 25000, MarketCurrencyKind.MarketJade, PriceBandCategory.RareDropOrHighRollArmor, 320,  new CraftingIngredientSpec("mat_black_steel", 15), new CraftingIngredientSpec("mat_boss_core_t2", 2)),
            new CraftingRecipeSpec("rcp_affix_reroll_seal",   CraftingStationType.BlacksmithForge, "item_affix_reroll",    "Forge Tempering Seal",       300, 8000,  MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial,    11000,new CraftingIngredientSpec("mat_refinement_stone", 3)),

            // === FORMATION WORKSHOP (3 recipes) ===
            new CraftingRecipeSpec("rcp_personal_qi_array", CraftingStationType.FormationWorkshop, "array_personal_qi",   "Lesser Qi Gathering Array", 180, 4000, MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 6000, new CraftingIngredientSpec("mat_jade_shard", 8), new CraftingIngredientSpec("mat_ink_talisman", 4)),
            new CraftingRecipeSpec("rcp_trap_snare_25d",    CraftingStationType.FormationWorkshop, "trap_25d_snare",      "2.5D Bagua Snare Trap",     120, 2200, MarketCurrencyKind.Silver,     PriceBandCategory.ConsumableOrMaterial, 3400, new CraftingIngredientSpec("mat_ink_talisman", 5)),
            new CraftingRecipeSpec("rcp_supply_war_kit",    CraftingStationType.FormationWorkshop, "war_kit_supply_line", "Supply Line War Kit",       300, 9500, MarketCurrencyKind.MarketJade, PriceBandCategory.ConsumableOrMaterial, 120,  new CraftingIngredientSpec("mat_jade_shard", 10), new CraftingIngredientSpec("mat_cold_iron_ore", 10), new CraftingIngredientSpec("calming_pill", 1))
        };

        public static readonly IReadOnlyList<InvestigationCluePillarSpec> InvestigationPillars = new[]
        {
            new InvestigationCluePillarSpec(
                "clue_01_silent_catalyst",
                "I. The Silent Catalyst (Inside Betrayal)",
                "Traitors planted in both camps introduced a dormant, dual-half toxin designed to detonate only when two Transcendent-level qi signatures violently collided.",
                "Doctored council records & missing Sichuan poison ledgers",
                "Corrupted Nether Hall reagent manifests & silenced Blood Hall alchemist confessions"),
            new InvestigationCluePillarSpec(
                "clue_02_buried_inversion_array",
                "II. The Buried Inversion Array",
                "A subterranean suppression array secretly carved beneath the duel site inverted both masters' final techniques at the climax of the clash.",
                "Zhuge Clan geomagnetic survey notes & tampered foundation blueprints from the Duel Valley",
                "Corrupted Shadow Hall scout maps showing unauthorized excavation shafts under the cliffside"),
            new InvestigationCluePillarSpec(
                "clue_03_the_aftermath",
                "III. The Aftermath",
                "The Heavenly Demon fought free through sheer willpower and sealed himself away to suppress internal devastation, while the Alliance Leader disappeared—leaving only a broken sword and a trail of cover-ups.",
                "A chipped shard of the Supreme Alliance Leader's sword bearing masked Heaven Usurping insignia",
                "Sealed blood-script decrees from Demon Mountain warning of traitors wearing both banners")
        };

        public static CraftingRecipeSpec? FindRecipe(string recipeId)
            => Recipes.FirstOrDefault(r => string.Equals(r.RecipeId, recipeId, StringComparison.OrdinalIgnoreCase));

        public static CraftingRecipeSpec? FindRecipeByOutput(string itemId)
            => Recipes.FirstOrDefault(r => string.Equals(r.OutputItemId, itemId, StringComparison.OrdinalIgnoreCase));

        public static double GetOrgCraftingSpeedBonus(string? orgId, CraftingStationType station)
        {
            if (string.IsNullOrEmpty(orgId)) return 0.0;
            return (station, orgId.ToLowerInvariant()) switch
            {
                (CraftingStationType.AlchemyFurnace, "tang") => 0.10,
                (CraftingStationType.AlchemyFurnace, "blood_demon") => 0.08,
                (CraftingStationType.AlchemyFurnace, "nether_demon") => 0.08,
                (CraftingStationType.BlacksmithForge, "asura_demon") => 0.10,
                (CraftingStationType.BlacksmithForge, "shaolin") => 0.08,
                (CraftingStationType.BlacksmithForge, "namgung") => 0.08,
                (CraftingStationType.FormationWorkshop, "zhuge") => 0.12,
                _ => 0.0
            };
        }

        public static bool IsPermanentlyAccountBound(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return true;
            string id = itemId.ToLowerInvariant();
            return id.StartsWith("manual_") ||
                   id.StartsWith("wpn_mythic_") ||
                   id.StartsWith("relic_") ||
                   id.StartsWith("vip_") ||
                   id.StartsWith("trophy_") ||
                   id.StartsWith("shard_");
        }

        public static double GetPriceBandPercent(string itemId)
        {
            var rcp = FindRecipeByOutput(itemId);
            if (rcp != null && rcp.BandCategory == PriceBandCategory.RareDropOrHighRollArmor)
                return RareArmorPriceBandPercent;
            if (itemId.StartsWith("armor_", StringComparison.OrdinalIgnoreCase) ||
                itemId.StartsWith("boss_drop_", StringComparison.OrdinalIgnoreCase))
                return RareArmorPriceBandPercent;
            return ConsumablePriceBandPercent;
        }
    }
}
