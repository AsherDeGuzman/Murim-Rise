using System;
using System.Collections.Generic;
using System.Linq;

namespace MurimRise.Core.Config
{
    public enum MasteryTier
    {
        Tier1Launch = 1,
        Tier2SecretArt = 2, // Unlocks at First-Rate (Realm 4)
        Tier3ApexArt = 3    // Unlocks at Profound Master (Realm 6)
    }

    public enum WorldBossKey
    {
        BlackPython,
        IronApe,
        BloodMoon,
        SwordSpirit,
        UsurperGrandmaster
    }

    public sealed class MasteryNodeSpec
    {
        public string NodeId { get; }
        public string OrganizationId { get; }
        public MasteryTier Tier { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public int RequiredRealmIndex { get; }
        public int MaxRank { get; }
        public long BaseSilverCost { get; }
        public long BaseRefiningDustCost { get; }
        public double BaseSkillMultiplier { get; }

        public MasteryNodeSpec(
            string nodeId, string organizationId, MasteryTier tier, string displayName, string description,
            int requiredRealmIndex, int maxRank, long baseSilverCost, long baseRefiningDustCost, double baseSkillMultiplier)
        {
            NodeId = nodeId;
            OrganizationId = organizationId;
            Tier = tier;
            DisplayName = displayName;
            Description = description;
            RequiredRealmIndex = requiredRealmIndex;
            MaxRank = maxRank;
            BaseSilverCost = baseSilverCost;
            BaseRefiningDustCost = baseRefiningDustCost;
            BaseSkillMultiplier = baseSkillMultiplier;
        }
    }

    public sealed class EndgameRegionSpec
    {
        public string RegionId { get; }
        public string DisplayName { get; }
        public int RecommendedRealmIndex { get; }
        public string LoreSummary { get; }
        public WorldBossKey SignatureBoss { get; }

        public EndgameRegionSpec(string regionId, string displayName, int recommendedRealmIndex, string loreSummary, WorldBossKey signatureBoss)
        {
            RegionId = regionId;
            DisplayName = displayName;
            RecommendedRealmIndex = recommendedRealmIndex;
            LoreSummary = loreSummary;
            SignatureBoss = signatureBoss;
        }
    }

    public sealed class WorldBossSpec
    {
        public WorldBossKey Key { get; }
        public string DisplayName { get; }
        public string RegionId { get; }
        public long MaxHp { get; }
        public double Defense { get; }
        public string RequiredMechanicCheck { get; }
        public string Phase2Mechanic { get; }
        public string Phase3Mechanic { get; }

        public WorldBossSpec(WorldBossKey key, string displayName, string regionId, long maxHp, double defense, string requiredMechanicCheck, string phase2Mechanic, string phase3Mechanic)
        {
            Key = key;
            DisplayName = displayName;
            RegionId = regionId;
            MaxHp = maxHp;
            Defense = defense;
            RequiredMechanicCheck = requiredMechanicCheck;
            Phase2Mechanic = phase2Mechanic;
            Phase3Mechanic = phase3Mechanic;
        }
    }

    /// <summary>
    /// Canonical M7 Expansion Catalog:
    /// - DTC Webshop Bonus Jade (+10-15%) & exact $1 = 60 VIP XP
    /// - Tier-2 & Tier-3 Secret Arts for ALL 11 launch organizations (preserving M0 scaling)
    /// - 4 Endgame Regions (Black Wind Valley, Demon Mountain, Ancient Battlefield, Secret Summit)
    /// - 5 Multi-Phase World Bosses (100% -> 60% -> 25% HP transitions)
    /// </summary>
    public static class M7ExpansionCatalog
    {
        public const double WebshopBonusJadeMinPercent = 0.10;
        public const double WebshopBonusJadeHighTierPercent = 0.15;
        public const double Phase2HpThreshold = 0.60;
        public const double Phase3HpThreshold = 0.25;

        public static readonly IReadOnlyList<EndgameRegionSpec> EndgameRegions = new[]
        {
            new EndgameRegionSpec("black_wind_valley",  "Black Wind Valley",  4, "Venomous canyon patrolled by rogue alchemists and toxic beasts.", WorldBossKey.BlackPython),
            new EndgameRegionSpec("demon_mountain",     "Demon Mountain",     5, "Obsidian fortress where the Heavenly Demon retreated in seclusion.", WorldBossKey.BloodMoon),
            new EndgameRegionSpec("ancient_battlefield","Ancient Battlefield",6, "Scarred valley littered with ancient sword remnants and iron monoliths.", WorldBossKey.SwordSpirit),
            new EndgameRegionSpec("secret_summit",      "The Secret Summit",  7, "Site of the sabotaged Ten-Year Duel and the buried Inversion Array.", WorldBossKey.UsurperGrandmaster)
        };

        public static readonly IReadOnlyList<WorldBossSpec> WorldBosses = new[]
        {
            new WorldBossSpec(WorldBossKey.BlackPython,        "Black Python King",            "black_wind_valley",   2_500_000,  320, "AntidoteActive",      "Venom Deluge (2.5D poison pools)",      "Coiled Miasma (requires Antidote)"),
            new WorldBossSpec(WorldBossKey.IronApe,            "Iron Mountain Ape",            "black_wind_valley",   3_200_000,  460, "GuardBreak",          "Seismic Ground Shatter (1.2s slam)",    "Iron Hide Rampage (shred guard gauge)"),
            new WorldBossSpec(WorldBossKey.BloodMoon,          "Blood Moon Elder",             "demon_mountain",      4_500_000,  520, "InterruptCast",       "Crimson Drain Array (interrupt 0.8s)",  "Eclipse Siphon (dodge blood waves)"),
            new WorldBossSpec(WorldBossKey.SwordSpirit,        "Ancient Sword Spirit",         "ancient_battlefield", 6_000_000,  640, "TimedParry",          "Ten-Thousand Sword Rain (parry 3x)",    "Detached Air Qi Slash (manhwa cut-in)"),
            new WorldBossSpec(WorldBossKey.UsurperGrandmaster, "Heaven Usurping Grandmaster",  "secret_summit",       10_000_000, 780, "DualFactionClues",    "Buried Inversion Array (reverses Qi)",  "Vacant Throne Convergence (Climax Finale)")
        };

        public static readonly IReadOnlyList<MasteryNodeSpec> OrganizationMasteryNodes = BuildAll11MasteryTrees();

        private static IReadOnlyList<MasteryNodeSpec> BuildAll11MasteryTrees()
        {
            var specs = new (string org, string t2Id, string t2Name, string t2Desc, double t2Mult, string t3Id, string t3Name, string t3Desc, double t3Mult)[]
            {
                ("namgung",      "namgung_t2_sky_cleaver",       "Sky-Cleaving Sword Intent",  "Piercing lightning wave (+25% vs Exposed)", 3.80, "namgung_t3_emperor_domain",    "Emperor's Thunder Domain",    "Full-arena sword storm + guaranteed crit", 4.90),
                ("mount_hua",    "mount_hua_t2_seven_blossoms",  "Seven Plum Blossom Illusion","7-hit phantom rush; resets Skill 1 CD",     3.75, "mount_hua_t3_spring_eclipse",  "Twenty-Four Petals Eclipse",  "12-hit crimson-plum cyclone + 4s haste",   4.85),
                ("wudang",       "wudang_t2_taiji_sphere",       "Primordial Taiji Sphere",    "Reflects 40% damage & restores Qi",         3.20, "wudang_t3_heaven_earth_seal",  "Heaven-Earth Taiji Reversal", "Absorbs boss burst & counters in cone",    4.40),
                ("shaolin",      "shaolin_t2_vajra_stomp",       "Eighteen Arhat Quake",       "35% Max HP ward + AoE guard shatter",       3.10, "shaolin_t3_buddha_palm",       "Golden Buddha Palm",          "Massive shockwave + party DEF aura",       4.35),
                ("tang",         "tang_t2_thousand_venoms",      "Sichuan Thousand Venoms",    "Detonates all Poison stacks for 2x DoT",    3.55, "tang_t3_abyssal_lotus_trap",   "Violet Lotus Plague Array",   "6s lethal poison zone + 35% Slow",         4.65),
                ("zhuge",        "zhuge_t2_bagua_shift",         "Shifting Bagua Matrix",      "Party +25% ATK & +15% Skill Haste zone",    3.00, "zhuge_t3_celestial_formation", "Celestial Star Formation",    "Suppresses boss DEF by 30% for 8s",        4.20),
                ("beggars",      "beggars_t2_eighteen_palms",    "Soaring Dragon Palm",        "Double-cast interrupt + 30% Armor Break",   3.70, "beggars_t3_supreme_dragon",    "Eighteen Dragon Subduing Art","Triple shockwave + guaranteed Exposed",    4.80),
                ("blood_demon",  "blood_demon_t2_crimson_surge", "Blood River Cataclysm",      "35% lifesteal + heavy Bleed explosion",     3.75, "blood_demon_t3_asura_heart",   "Crimson Demon Sovereign",     "Death-defying 4s frenzy + 40% ATK",        4.85),
                ("shadow_demon", "shadow_demon_t2_night_veil",   "Abyssal Phantom Mirror",     "3s stealth + twin shadow clones",           3.85, "shadow_demon_t3_void_sever",   "Eclipse Void Severance",      "Guaranteed Crit execute (+40% <35% HP)",   5.00),
                ("asura_demon",  "asura_demon_t2_war_cleaver",   "Six-Armed Mountain Breaker", "Shatters full guard gauge + super armor",   4.00, "asura_demon_t3_calamity_fall", "Asura Calamity Descent",      "Colossal slam + 50% bonus vs broken",      5.15),
                ("nether_demon", "nether_demon_t2_soul_shackle", "Nether Soul Shackle",        "Spreads 3 Curse stacks + drains Qi",        3.50, "nether_demon_t3_abyss_harvest","Abyssal Reaping Domain",      "7s cursed zone + detonates all DoTs",      4.70)
            };

            var list = new List<MasteryNodeSpec>(specs.Length * 2);
            foreach (var s in specs)
            {
                list.Add(new MasteryNodeSpec(s.t2Id, s.org, MasteryTier.Tier2SecretArt, s.t2Name, s.t2Desc, requiredRealmIndex: 4, maxRank: 5, baseSilverCost: 15_000, baseRefiningDustCost: 40, baseSkillMultiplier: s.t2Mult));
                list.Add(new MasteryNodeSpec(s.t3Id, s.org, MasteryTier.Tier3ApexArt,   s.t3Name, s.t3Desc, requiredRealmIndex: 6, maxRank: 5, baseSilverCost: 85_000, baseRefiningDustCost: 120, baseSkillMultiplier: s.t3Mult));
            }
            return list;
        }

        public static MasteryNodeSpec? FindMasteryNode(string nodeId)
            => OrganizationMasteryNodes.FirstOrDefault(n => string.Equals(n.NodeId, nodeId, StringComparison.OrdinalIgnoreCase));

        public static IReadOnlyList<MasteryNodeSpec> GetMasteryNodesForOrg(string orgId)
            => OrganizationMasteryNodes.Where(n => string.Equals(n.OrganizationId, orgId, StringComparison.OrdinalIgnoreCase)).ToList();

        public static WorldBossSpec GetWorldBoss(WorldBossKey key)
            => WorldBosses.First(b => b.Key == key);

        public static int ResolveBossPhase(long currentHp, long maxHp)
        {
            if (maxHp <= 0) return 3;
            double ratio = currentHp / (double)maxHp;
            if (ratio <= Phase3HpThreshold) return 3;
            if (ratio <= Phase2HpThreshold) return 2;
            return 1;
        }

        public static long CalculateWebshopBonusJade(long baseJade, int usdCents)
        {
            double pct = usdCents >= 1500 ? WebshopBonusJadeHighTierPercent : WebshopBonusJadeMinPercent;
            return (long)Math.Round(baseJade * pct, MidpointRounding.AwayFromZero);
        }
    }
}
