using System.Collections.Generic;

namespace MurimRise.Core.Config
{
    public enum FactionType
    {
        Unaffiliated = 0,
        Orthodox = 1,
        Cult = 2
    }

    public enum OrganizationId
    {
        None = 0,
        // Orthodox Alliance (7 Sects & Clans)
        Namgung = 1,
        MountHua = 2,
        Wudang = 3,
        Shaolin = 4,
        Tang = 5,
        Zhuge = 6,
        Beggars = 7,
        // Heavenly Demon Cult (4 Demon Halls)
        BloodDemon = 8,
        ShadowDemon = 9,
        AsuraDemon = 10,
        NetherDemon = 11
    }

    public sealed class StarterSkillSpec
    {
        public string Id { get; }
        public string Name { get; }
        public int Slot { get; }
        public double CooldownSec { get; }
        public double TotalDamageMultiplier { get; }
        public int HitCount { get; }
        public string Summary { get; }

        public StarterSkillSpec(string id, string name, int slot, double cooldownSec, double totalDamageMultiplier, int hitCount, string summary)
        {
            Id = id;
            Name = name;
            Slot = slot;
            CooldownSec = cooldownSec;
            TotalDamageMultiplier = totalDamageMultiplier;
            HitCount = hitCount;
            Summary = summary;
        }
    }

    public sealed class OrganizationSpec
    {
        public OrganizationId Id { get; }
        public string Key { get; }
        public string DisplayName { get; }
        public FactionType Faction { get; }
        public string PrimaryVfxHex { get; }
        public string AccentVfxHex { get; }
        public string EntryRequirementSummary { get; }
        public string PassiveName { get; }
        public string PassiveDescription { get; }
        public StarterSkillSpec Skill1 { get; }
        public StarterSkillSpec Skill2 { get; }

        public OrganizationSpec(
            OrganizationId id,
            string key,
            string displayName,
            FactionType faction,
            string primaryVfxHex,
            string accentVfxHex,
            string entryRequirementSummary,
            string passiveName,
            string passiveDescription,
            StarterSkillSpec skill1,
            StarterSkillSpec skill2)
        {
            Id = id;
            Key = key;
            DisplayName = displayName;
            Faction = faction;
            PrimaryVfxHex = primaryVfxHex;
            AccentVfxHex = accentVfxHex;
            EntryRequirementSummary = entryRequirementSummary;
            PassiveName = passiveName;
            PassiveDescription = passiveDescription;
            Skill1 = skill1;
            Skill2 = skill2;
        }
    }

    /// <summary>
    /// Canonical M0 & M4 11-Organization Launch Config Catalog (7 Orthodox Alliance + 4 Heavenly Demon Cult).
    /// Exact passives, 2 starter skills, cooldowns, multipliers, entry requirements, and VFX hex palettes.
    /// </summary>
    public static class OrganizationCatalog
    {
        public const int SectTransferMinCooldownDays = 7;
        public const int SectTransferMaxCooldownDays = 14;
        public const int FactionBetrayalCooldownDays = 30;
        public const double UnspentTokenSilverConversionRate = 0.50;

        public static readonly IReadOnlyList<OrganizationSpec> All = new[]
        {
            // Orthodox Alliance (7)
            new OrganizationSpec(
                OrganizationId.Namgung, "namgung", "Namgung Clan", FactionType.Orthodox, "#38BDF8", "#FFFFFF",
                "Sword Proficiency Lv. 3 + land 3 timed parries in a 1v1 Sword Intent duel",
                "Sword Intent", "Every 4th basic attack deals +40% bonus damage",
                new StarterSkillSpec("skill_namgung_01", "Azure Thrust", 1, 6.0, 1.90, 1, "190% ATK linear pierce"),
                new StarterSkillSpec("skill_namgung_02", "Heavenly Thunder Slash", 2, 16.0, 3.40, 1, "340% ATK burst; +30% vs. staggered foes")),

            new OrganizationSpec(
                OrganizationId.MountHua, "mount_hua", "Mount Hua Sect", FactionType.Orthodox, "#F472B6", "#141418",
                "Sword Proficiency Lv. 3 + clear a timed speed-trial before the incense burns out",
                "Plum Velocity", "+12% Attack Speed; crits reduce Skill 1 CD by 0.5s",
                new StarterSkillSpec("skill_mount_hua_01", "Falling Petals", 1, 6.0, 1.95, 3, "3-hit combo (65% ATK each)"),
                new StarterSkillSpec("skill_mount_hua_02", "Plum Blossom Flurry", 2, 15.0, 3.30, 6, "6-hit rapid dash (55% ATK/hit) + 2s speed buff")),

            new OrganizationSpec(
                OrganizationId.Wudang, "wudang", "Wudang Sect", FactionType.Orthodox, "#2DD4BF", "#D4AF37",
                "Minimum Internal Energy (Qi) threshold + survive a counter-stance duel",
                "Taiji Flow", "+10% Qi regen; 15% of damage taken reflects as Qi damage",
                new StarterSkillSpec("skill_wudang_01", "Circular Deflect", 1, 7.0, 1.50, 1, "150% ATK + 2s parry shield"),
                new StarterSkillSpec("skill_wudang_02", "Yin-Yang Reversal", 2, 16.0, 2.60, 1, "260% ATK cone + 20% enemy ATK debuff (5s)")),

            new OrganizationSpec(
                OrganizationId.Shaolin, "shaolin", "Shaolin Sect", FactionType.Orthodox, "#F59E0B", "#B08D57",
                "Body Tempering / HP threshold + endure 30s against an iron-staff monk",
                "Vajra Body", "+15% Max HP & +10% DEF",
                new StarterSkillSpec("skill_shaolin_01", "Arhat Palm", 1, 7.0, 1.60, 1, "160% ATK + brief knockback"),
                new StarterSkillSpec("skill_shaolin_02", "Golden Bell Ward", 2, 18.0, 2.00, 1, "25% Max HP shield (5s) + 200% ATK shockwave")),

            new OrganizationSpec(
                OrganizationId.Tang, "tang", "Tang Clan", FactionType.Orthodox, "#A855F7", "#2E8B6E",
                "Hidden Weapon Lv. 3 + brew a Basic Antidote / Poison Vial via Alchemy",
                "Venom Craft", "Attacks apply 1 stack of Poison (3% ATK/s, max 5 stacks)",
                new StarterSkillSpec("skill_tang_01", "Hidden Needle Fan", 1, 6.0, 1.80, 3, "3 needles (60% ATK each) + 2 Poison stacks"),
                new StarterSkillSpec("skill_tang_02", "Venom Mist Trap", 2, 15.0, 1.80, 4, "2.5D ground zone (4s), 45% ATK/s + 20% Slow")),

            new OrganizationSpec(
                OrganizationId.Zhuge, "zhuge", "Zhuge Clan", FactionType.Orthodox, "#6366F1", "#D4AF37",
                "Solve a 2.5D Formation Array positioning puzzle + minimum Insight",
                "Tactician's Eye", "+10% Skill Haste for self and co-op party",
                new StarterSkillSpec("skill_zhuge_01", "Feather Fan Gust", 1, 7.0, 1.70, 1, "170% ATK AoE + pulls enemies inward"),
                new StarterSkillSpec("skill_zhuge_02", "Eight Trigrams Array", 2, 18.0, 1.50, 1, "2.5D ground zone (6s); +20% ATK inside, -15% enemy DEF")),

            new OrganizationSpec(
                OrganizationId.Beggars, "beggars", "Beggars' Sect", FactionType.Orthodox, "#D97706", "#64748B",
                "Fist/Palm Lv. 3 + complete 3 Quiet Village rumor/scouting missions",
                "Vagabond Step", "+15% Move Speed & +8% Evasion",
                new StarterSkillSpec("skill_beggars_01", "Dog-Beating Sweep", 1, 6.0, 1.75, 1, "175% ATK arc + Interrupts casts"),
                new StarterSkillSpec("skill_beggars_02", "Dragon Subduing Palm", 2, 16.0, 3.10, 1, "310% ATK heavy shockwave + Armor Break (4s)")),

            // Heavenly Demon Cult (4)
            new OrganizationSpec(
                OrganizationId.BloodDemon, "blood_demon", "Blood Demon Hall", FactionType.Cult, "#DC2626", "#111111",
                "Clear a duel after dropping below 30% HP",
                "Bloodlust", "+8% Lifesteal; gain up to +20% ATK as HP drops",
                new StarterSkillSpec("skill_blood_demon_01", "Crimson Rend", 1, 6.0, 1.85, 1, "185% ATK + heals for 25% of damage dealt"),
                new StarterSkillSpec("skill_blood_demon_02", "Blood Sea Wave", 2, 16.0, 3.00, 1, "300% ATK wide slash + 4s Bleed (120% ATK total)")),

            new OrganizationSpec(
                OrganizationId.ShadowDemon, "shadow_demon", "Shadow Demon Hall", FactionType.Cult, "#7E22CE", "#CBD5E1",
                "Manually evade 5 telegraphed strikes without taking damage",
                "Phantom Step", "+10% Crit Rate; manual dodges guarantee next hit Crits",
                new StarterSkillSpec("skill_shadow_demon_01", "Shadow Blink", 1, 7.0, 1.95, 1, "Teleport behind target for 195% ATK"),
                new StarterSkillSpec("skill_shadow_demon_02", "Thousand Shadows Cut", 2, 15.0, 3.30, 1, "330% ATK single-target + 2s untargetable stealth")),

            new OrganizationSpec(
                OrganizationId.AsuraDemon, "asura_demon", "Asura Demon Hall", FactionType.Cult, "#EA580C", "#27272A",
                "Saber/Spear Lv. 3 + break an enemy's guard gauge in a brute-force duel",
                "Relentless Might", "+12% Heavy Weapon DMG; attacks shred 20% extra guard",
                new StarterSkillSpec("skill_asura_demon_01", "Asura Cleave", 1, 7.0, 2.10, 1, "210% ATK heavy arc"),
                new StarterSkillSpec("skill_asura_demon_02", "Annihilation Slam", 2, 16.0, 3.60, 1, "360% ATK ground smash; stuns non-bosses for 2s")),

            new OrganizationSpec(
                OrganizationId.NetherDemon, "nether_demon", "Nether Demon Hall", FactionType.Cult, "#10B981", "#18181B",
                "Collect 3 Forbidden Lore Fragments + pass a Qi Deviation trial",
                "Soul Rot", "Skills apply Curse (-10% healing & +10% DoT taken for 6s)",
                new StarterSkillSpec("skill_nether_demon_01", "Wraith Bolt", 1, 6.0, 1.65, 1, "165% ATK ranged bolt + spreads Curse"),
                new StarterSkillSpec("skill_nether_demon_02", "Nether Corruption", 2, 16.0, 3.00, 5, "2.5D cursed zone (5s), 60% ATK/s + drains enemy Qi"))
        };

        public static OrganizationSpec? FindByKey(string key)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Key, key, System.StringComparison.OrdinalIgnoreCase))
                    return All[i];
            }
            return null;
        }
    }
}
