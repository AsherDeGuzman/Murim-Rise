using System;

namespace MurimRise.Core
{
    /// <summary>
    /// Pure C# math contract (ZERO UnityEngine references) shared directly between
    /// the Unity 6 client and ASP.NET Core MurimRiseServer, strictly matching
    /// murim_rise_m0_economy_systems_sheet.md & murim_rise_m1_unity_6_2_5d_core_prototype_architecture.md.
    /// </summary>
    public static class CultivationMath
    {
        public static readonly double[] BaseQiPerSecByRealm =
            { 2.0, 8.0, 30.0, 110.0, 380.0, 1300.0, 4200.0, 13000.0, 40000.0 };

        public static readonly double[] BaseOfflineCapHoursByRealm =
            { 4.0, 6.0, 8.0, 8.0, 10.0, 10.0, 12.0, 12.0, 12.0 };

        public static readonly string[] BreakthroughPillNames =
        {
            "Qi Gathering Pill",
            "Meridian Opening Pill",
            "Spirit Essence Pill",
            "Bone Tempering Pill",
            "Pure Yang / Yin Pill",
            "Heart-Intent Elixir",
            "Dragon-Blood Pill",
            "Heaven-Forged Pill",
            "Saint Ascension Elixir"
        };

        public static readonly int[] BreakthroughPillQuantities =
            { 1, 2, 3, 5, 8, 12, 20, 35, 50 };

        // Additive Qi/sec multipliers (prevents runaway exponential inflation)
        public static double GetEffectiveQiPerSec(int realmZeroIndex, double dantianMult = 0.0, double meridianMult = 0.0, double vipCardMult = 0.0, double decreeMult = 0.0)
        {
            int idx = Math.Max(0, Math.Min(BaseQiPerSecByRealm.Length - 1, realmZeroIndex));
            return BaseQiPerSecByRealm[idx] * (1.0 + dantianMult + meridianMult + vipCardMult + decreeMult);
        }

        // Exact M0 md formula: Cost(R, s) = 100 * 4.2^(R - 1) * 1.45^(s - 1), where R in 1..9, s in 1..4
        public static double GetSubStageCost(int realmOneBased, int subStageOneBased)
        {
            int r = Math.Max(1, Math.Min(9, realmOneBased));
            int s = Math.Max(1, Math.Min(4, subStageOneBased));
            return Math.Round(100.0 * Math.Pow(4.2, r - 1) * Math.Pow(1.45, s - 1));
        }

        // Offline efficiency: 85% base, 95% at VIP 7+, 100% at VIP 10+ or Supreme Card
        public static double GetOfflineEfficiency(int vipTier, bool hasSupremeCard)
        {
            if (vipTier >= 10 || hasSupremeCard) return 1.00;
            if (vipTier >= 7) return 0.95;
            return 0.85;
        }

        public static double CalculateOfflineQi(double qiPerSec, double secondsAway, double capHours, double efficiency = 0.85)
        {
            double clamped = Math.Min(Math.Max(0.0, secondsAway), capHours * 3600.0);
            return qiPerSec * clamped * efficiency;
        }

        // Exact M0 md Damage Formula: ATK * SkillMult * (1000 / (1000 + DEF_eff)) * (1 + CritDmg_if_crit) * (1 + Bonus)
        public static double CalculateCombatDamage(double atk, double skillMult, double targetDef, bool isCrit, double critDmgPercent, double elemOrExposedBonus = 0.0)
        {
            double mitigation = 1000.0 / (1000.0 + Math.Max(0.0, targetDef));
            double critMult = isCrit ? (1.0 + Math.Max(0.5, critDmgPercent / 100.0)) : 1.0;
            return Math.Max(1.0, atk * skillMult * mitigation * critMult * (1.0 + elemOrExposedBonus));
        }

        // Exact M0 md CP Formula: (ATK * 4.0) + (HP * 0.4) + (DEF * 3.5) + (CritRate% * 120) + (MasteryScore * 15)
        public static long CalculateCombatPower(double atk, double maxHp, double def, double critRatePercent, double masteryScore)
        {
            double cp = (atk * 4.0) + (maxHp * 0.4) + (def * 3.5) + (critRatePercent * 120.0) + (masteryScore * 15.0);
            return (long)Math.Round(cp);
        }

        // VIP Tiers: $1 USD = 60 VIP XP; exact USD cumulative thresholds from M0 md
        public static readonly long[] VipXpThresholds =
        {
            0,      // VIP 0
            60,     // VIP 1 ($1)
            300,    // VIP 2 ($5)
            900,    // VIP 3 ($15)
            2100,   // VIP 4 ($35)
            4500,   // VIP 5 ($75)
            9000,   // VIP 6 ($150)
            18000,  // VIP 7 ($300)
            30000,  // VIP 8 ($500)
            48000,  // VIP 9 ($800)
            72000,  // VIP 10 ($1,200)
            120000, // VIP 11 ($2,000)
            210000, // VIP 12 ($3,500)
            300000, // VIP 13 ($5,000)
            480000, // VIP 14 ($8,000)
            720000  // VIP 15 ($12,000)
        };

        public static int ResolveVipTierFromXp(long vipXp)
        {
            int tier = 0;
            for (int i = 0; i < VipXpThresholds.Length; i++)
                if (vipXp >= VipXpThresholds[i]) tier = i;
            return tier;
        }

        public static double GetMarketplaceTaxPercent(int vipTier)
        {
            if (vipTier >= 8) return 6.0;
            if (vipTier >= 5) return 8.0;
            return 10.0;
        }

        public static double GetVipOfflineCapBonusHours(int vipTier)
        {
            if (vipTier >= 5) return 3.0;
            if (vipTier >= 2) return 2.0;
            if (vipTier >= 1) return 1.0;
            return 0.0;
        }

        public static double GetVipIdleQiBonus(int vipTier)
        {
            if (vipTier >= 12) return 0.25;
            if (vipTier >= 11) return 0.20;
            if (vipTier >= 8) return 0.15;
            if (vipTier >= 6) return 0.10;
            if (vipTier >= 4) return 0.05;
            return 0.0;
        }
    }
}
