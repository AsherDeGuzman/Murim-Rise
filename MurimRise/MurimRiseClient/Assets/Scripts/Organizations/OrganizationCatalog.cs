using System;
using MurimRise.Data;
using UnityEngine;

namespace MurimRise.Organizations
{
    public enum OrganizationId
    {
        None = 0,
        // Orthodox Alliance — 7 Sects & Clans
        Namgung = 1,
        MountHua = 2,
        Wudang = 3,
        Shaolin = 4,
        Tang = 5,
        Zhuge = 6,
        Beggars = 7,
        // Heavenly Demon Cult — 4 Demon Halls
        Blood = 8,
        Shadow = 9,
        Asura = 10,
        Nether = 11
    }

    [Serializable]
    public class OrgKitDefinition
    {
        public OrganizationId id;
        public string key;
        public string displayName;
        public FactionId faction;
        public string combatIdentity;
        public string entryRequirementText;

        // Exact M0 md Passive & 2 Starter Skills
        public string passiveName;
        public string passiveDesc;

        public string skill1Name;
        public float skill1Cd;
        public float skill1Mult;
        public string skill1Desc;

        public string skill2Name;
        public float skill2Cd;
        public float skill2Mult;
        public string skill2Desc;

        public Color vfxPrimary;
        public Color vfxSecondary;
    }

    /// <summary>
    /// Exact 11-Organization Starter Skill Kit Matrix strictly matching
    /// murim_rise_m0_economy_systems_sheet.md Section 4 and murim_rise_master_plan_v2.md Section 4.
    /// </summary>
    public static class OrganizationCatalog
    {
        public static readonly OrgKitDefinition[] All11 =
        {
            // === ORTHODOX ALLIANCE (7 SECTS & CLANS) ===
            new OrgKitDefinition {
                id = OrganizationId.Namgung, key = "namgung", displayName = "Namgung Clan", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Direct swordsmanship; burst",
                entryRequirementText = "Sword Prof Lv.3 + Land 3 Timed Parries in a 1v1 Sword Intent duel",
                passiveName = "Sword Intent", passiveDesc = "Every 4th basic attack deals +40% bonus damage",
                skill1Name = "Azure Thrust", skill1Cd = 6f, skill1Mult = 1.90f, skill1Desc = "190% ATK linear pierce",
                skill2Name = "Heavenly Thunder Slash", skill2Cd = 16f, skill2Mult = 3.40f, skill2Desc = "340% ATK burst (+30% vs Exposed/staggered)",
                vfxPrimary = new Color(0.23f, 0.53f, 1.00f), vfxSecondary = new Color(1.00f, 0.82f, 0.40f)
            },
            new OrgKitDefinition {
                id = OrganizationId.MountHua, key = "mounthua", displayName = "Mount Hua Sect", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Speed; sword combos",
                entryRequirementText = "Sword Prof Lv.3 + Clear 45s timed speed trial before incense burns out",
                passiveName = "Plum Velocity", passiveDesc = "+12% Attack Speed; crits reduce Skill 1 CD by 0.5s",
                skill1Name = "Falling Petals", skill1Cd = 6f, skill1Mult = 1.95f, skill1Desc = "3-hit combo (65% ATK each)",
                skill2Name = "Plum Blossom Flurry", skill2Cd = 15f, skill2Mult = 3.30f, skill2Desc = "6-hit rapid dash (55% ATK/hit) + 2s speed buff",
                vfxPrimary = new Color(0.91f, 0.36f, 0.46f), vfxSecondary = new Color(1.00f, 0.89f, 0.91f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Wudang, key = "wudang", displayName = "Wudang Sect", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Balanced internal arts; counters",
                entryRequirementText = "Min Internal Energy threshold + Survive 30s counter-stance duel",
                passiveName = "Taiji Flow", passiveDesc = "+10% Qi regen; 15% of damage taken reflects as Qi damage",
                skill1Name = "Circular Deflect", skill1Cd = 7f, skill1Mult = 1.50f, skill1Desc = "150% ATK + 2s parry shield",
                skill2Name = "Yin-Yang Reversal", skill2Cd = 16f, skill2Mult = 2.60f, skill2Desc = "260% ATK cone + -20% enemy ATK (5s)",
                vfxPrimary = new Color(0.49f, 0.78f, 0.89f), vfxSecondary = new Color(0.96f, 0.97f, 0.98f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Shaolin, key = "shaolin", displayName = "Shaolin Sect", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Defense; body refinement",
                entryRequirementText = "Body Tempering HP threshold + Endure 30s against an iron-staff monk",
                passiveName = "Vajra Body", passiveDesc = "+15% Max HP & +10% DEF",
                skill1Name = "Arhat Palm", skill1Cd = 7f, skill1Mult = 1.60f, skill1Desc = "160% ATK + knockback",
                skill2Name = "Golden Bell Ward", skill2Cd = 18f, skill2Mult = 2.00f, skill2Desc = "25% Max HP shield (5s) + 200% ATK shockwave",
                vfxPrimary = new Color(0.88f, 0.62f, 0.24f), vfxSecondary = new Color(1.00f, 0.95f, 0.69f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Tang, key = "tang", displayName = "Tang Clan", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Poison; hidden weapons; traps",
                entryRequirementText = "Hidden Weapon Lv.3 + Brew Basic Antidote/Poison Vial via Alchemy",
                passiveName = "Venom Craft", passiveDesc = "Attacks apply 1 stack of Poison (3% ATK/s, max 5 stacks)",
                skill1Name = "Hidden Needle Fan", skill1Cd = 6f, skill1Mult = 1.80f, skill1Desc = "3 needles (60% ATK each) + 2 Poison stacks",
                skill2Name = "Venom Mist Trap", skill2Cd = 15f, skill2Mult = 1.80f, skill2Desc = "2.5D ground zone (4s), 45% ATK/s + 20% Slow",
                vfxPrimary = new Color(0.18f, 0.77f, 0.71f), vfxSecondary = new Color(0.61f, 0.36f, 0.90f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Zhuge, key = "zhuge", displayName = "Zhuge Clan", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Strategy; formations; support",
                entryRequirementText = "Solve 2.5D Formation Array positioning puzzle (4 Bagua nodes) + Insight",
                passiveName = "Tactician's Eye", passiveDesc = "+10% Skill Haste for self and co-op party",
                skill1Name = "Feather Fan Gust", skill1Cd = 7f, skill1Mult = 1.70f, skill1Desc = "170% ATK AoE + pulls enemies inward",
                skill2Name = "Eight Trigrams Array", skill2Cd = 18f, skill2Mult = 1.50f, skill2Desc = "2.5D zone (6s): +20% ATK inside, -15% enemy DEF",
                vfxPrimary = new Color(0.39f, 0.87f, 0.87f), vfxSecondary = new Color(0.96f, 0.83f, 0.37f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Beggars, key = "beggars", displayName = "Beggars' Sect", faction = FactionId.OrthodoxAlliance,
                combatIdentity = "Mobility; intel; disruption",
                entryRequirementText = "Fist/Palm Lv.3 + Complete 3 Quiet Village rumor/scouting missions",
                passiveName = "Vagabond Step", passiveDesc = "+15% Move Speed & +8% Evasion",
                skill1Name = "Dog-Beating Sweep", skill1Cd = 6f, skill1Mult = 1.75f, skill1Desc = "175% ATK arc + Interrupts casts (Exposed!)",
                skill2Name = "Dragon Subduing Palm", skill2Cd = 16f, skill2Mult = 3.10f, skill2Desc = "310% ATK shockwave + Armor Break (4s)",
                vfxPrimary = new Color(0.32f, 0.72f, 0.53f), vfxSecondary = new Color(0.83f, 0.64f, 0.45f)
            },

            // === HEAVENLY DEMON CULT (4 DEMON HALLS) ===
            new OrgKitDefinition {
                id = OrganizationId.Blood, key = "blood", displayName = "Blood Demon Hall", faction = FactionId.HeavenlyDemonCult,
                combatIdentity = "Lifesteal; berserker sustain",
                entryRequirementText = "Clear a duel after dropping below 30% HP",
                passiveName = "Bloodlust", passiveDesc = "+8% Lifesteal; gain up to +20% ATK as HP drops",
                skill1Name = "Crimson Rend", skill1Cd = 6f, skill1Mult = 1.85f, skill1Desc = "185% ATK + heals for 25% of damage dealt",
                skill2Name = "Blood Sea Wave", skill2Cd = 16f, skill2Mult = 3.00f, skill2Desc = "300% ATK wide slash + 4s Bleed (120% ATK total)",
                vfxPrimary = new Color(0.76f, 0.07f, 0.12f), vfxSecondary = new Color(1.00f, 0.30f, 0.43f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Shadow, key = "shadow", displayName = "Shadow Demon Hall", faction = FactionId.HeavenlyDemonCult,
                combatIdentity = "Crit burst; evasion; stealth",
                entryRequirementText = "Manually evade 5 telegraphed strikes without taking damage",
                passiveName = "Phantom Step", passiveDesc = "+10% Crit Rate; manual dodges guarantee next hit Crits",
                skill1Name = "Shadow Blink", skill1Cd = 7f, skill1Mult = 1.95f, skill1Desc = "Teleport behind target for 195% ATK",
                skill2Name = "Thousand Shadows Cut", skill2Cd = 15f, skill2Mult = 3.30f, skill2Desc = "330% ATK single-target + 2s untargetable stealth",
                vfxPrimary = new Color(0.61f, 0.20f, 0.92f), vfxSecondary = new Color(0.85f, 0.34f, 0.80f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Asura, key = "asura", displayName = "Asura Demon Hall", faction = FactionId.HeavenlyDemonCult,
                combatIdentity = "Heavy weapons; raw damage",
                entryRequirementText = "Saber/Spear Lv.3 + Break an enemy's guard gauge in a brute-force duel",
                passiveName = "Relentless Might", passiveDesc = "+12% Heavy Weapon DMG; attacks shred 20% extra guard",
                skill1Name = "Asura Cleave", skill1Cd = 7f, skill1Mult = 2.10f, skill1Desc = "210% ATK heavy arc",
                skill2Name = "Annihilation Slam", skill2Cd = 16f, skill2Mult = 3.60f, skill2Desc = "360% ATK ground smash; stuns non-bosses 2s",
                vfxPrimary = new Color(1.00f, 0.33f, 0.00f), vfxSecondary = new Color(1.00f, 0.74f, 0.00f)
            },
            new OrgKitDefinition {
                id = OrganizationId.Nether, key = "nether", displayName = "Nether Demon Hall", faction = FactionId.HeavenlyDemonCult,
                combatIdentity = "Curses; DoT; forbidden arts",
                entryRequirementText = "Collect 3 Forbidden Lore Fragments + pass Qi Deviation trial",
                passiveName = "Soul Rot", passiveDesc = "Skills apply Curse (-10% healing & +10% DoT taken for 6s)",
                skill1Name = "Wraith Bolt", skill1Cd = 6f, skill1Mult = 1.65f, skill1Desc = "165% ATK ranged bolt + spreads Curse",
                skill2Name = "Nether Corruption", skill2Cd = 16f, skill2Mult = 1.80f, skill2Desc = "2.5D cursed zone (5s), 60% ATK/s + drains enemy Qi",
                vfxPrimary = new Color(0.22f, 0.85f, 0.16f), vfxSecondary = new Color(0.50f, 0.17f, 0.79f)
            }
        };

        public static OrgKitDefinition Get(OrganizationId id)
        {
            foreach (var o in All11) if (o.id == id) return o;
            return null;
        }
    }
}
