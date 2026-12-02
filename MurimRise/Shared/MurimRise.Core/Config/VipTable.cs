using System;
using System.Collections.Generic;

namespace MurimRise.Core.Config
{
    public sealed class VipTierDefinition
    {
        public int Tier { get; }
        public int CumulativeUsd { get; }
        public long CumulativeVipXp { get; }
        public int BattleSpeedUnlock { get; }
        public double OfflineCapBonusHours { get; }
        public double OfflineEfficiency { get; }
        public double IdleQiBonus { get; }
        public double FlatCombatMultiplier { get; }
        public double MarketplaceTaxPercent { get; }
        public int AlchemyQueues { get; }
        public int BlacksmithQueues { get; }
        public int FormationQueues { get; }
        public int BonusBossEntries { get; }
        public int BonusDungeonEntries { get; }
        public bool UnlocksFactionRedEnvelopes { get; }

        public VipTierDefinition(
            int tier,
            int cumulativeUsd,
            long cumulativeVipXp,
            int battleSpeedUnlock,
            double offlineCapBonusHours,
            double offlineEfficiency,
            double idleQiBonus,
            double flatCombatMultiplier,
            double marketplaceTaxPercent,
            int alchemyQueues,
            int blacksmithQueues,
            int formationQueues,
            int bonusBossEntries,
            int bonusDungeonEntries,
            bool unlocksFactionRedEnvelopes)
        {
            Tier = tier;
            CumulativeUsd = cumulativeUsd;
            CumulativeVipXp = cumulativeVipXp;
            BattleSpeedUnlock = battleSpeedUnlock;
            OfflineCapBonusHours = offlineCapBonusHours;
            OfflineEfficiency = offlineEfficiency;
            IdleQiBonus = idleQiBonus;
            FlatCombatMultiplier = flatCombatMultiplier;
            MarketplaceTaxPercent = marketplaceTaxPercent;
            AlchemyQueues = alchemyQueues;
            BlacksmithQueues = blacksmithQueues;
            FormationQueues = formationQueues;
            BonusBossEntries = bonusBossEntries;
            BonusDungeonEntries = bonusDungeonEntries;
            UnlocksFactionRedEnvelopes = unlocksFactionRedEnvelopes;
        }
    }

    /// <summary>
    /// Canonical M0 VIP Patronage table (VIP 0..15; $1 USD = 60 VIP XP; 15 VIP XP/day F2P login drip).
    /// Matches murim_rise_m0_economy_systems_sheet.md Section 3 & M3 Spec Pass 3.
    /// </summary>
    public static class VipTable
    {
        public const int MaxVipTier = 15;
        public const int VipXpPerUsd = 60;
        public const int StandardJadePerUsd = 60;
        public const int DailyLoginVipXpDrip = 15;
        public const int MaxFreeDripVipTier = 3;

        public static readonly IReadOnlyList<VipTierDefinition> Tiers = new[]
        {
            new VipTierDefinition(0,  0,     0,      1, 0, 0.85, 0.00, 0.00, 10.0, 1, 1, 1, 0, 0, false),
            new VipTierDefinition(1,  1,     60,     2, 1, 0.85, 0.00, 0.00, 10.0, 1, 1, 1, 0, 0, false),
            new VipTierDefinition(2,  5,     300,    2, 2, 0.85, 0.00, 0.00, 10.0, 2, 1, 1, 0, 0, false),
            new VipTierDefinition(3,  15,    900,    3, 2, 0.85, 0.00, 0.00, 10.0, 2, 2, 1, 0, 0, false),
            new VipTierDefinition(4,  35,    2100,   3, 2, 0.85, 0.05, 0.00, 10.0, 2, 2, 1, 1, 0, false),
            new VipTierDefinition(5,  75,    4500,   3, 3, 0.85, 0.05, 0.00, 8.0,  2, 2, 1, 1, 0, false),
            new VipTierDefinition(6,  150,   9000,   3, 3, 0.85, 0.10, 0.00, 8.0,  2, 2, 1, 1, 1, false),
            new VipTierDefinition(7,  300,   18000,  3, 3, 0.95, 0.10, 0.00, 8.0,  2, 2, 2, 1, 1, false),
            new VipTierDefinition(8,  500,   30000,  3, 3, 0.95, 0.15, 0.00, 6.0,  2, 2, 2, 1, 1, false),
            new VipTierDefinition(9,  800,   48000,  3, 3, 0.95, 0.15, 0.00, 6.0,  2, 2, 2, 2, 1, false),
            new VipTierDefinition(10, 1200,  72000,  3, 3, 1.00, 0.15, 0.00, 6.0,  3, 2, 2, 2, 1, true),
            new VipTierDefinition(11, 2000,  120000, 3, 3, 1.00, 0.20, 0.05, 6.0,  3, 3, 2, 2, 2, true),
            new VipTierDefinition(12, 3500,  210000, 3, 3, 1.00, 0.25, 0.08, 6.0,  3, 3, 2, 3, 2, true),
            new VipTierDefinition(13, 5000,  300000, 3, 3, 1.00, 0.25, 0.10, 6.0,  4, 3, 3, 3, 2, true),
            new VipTierDefinition(14, 8000,  480000, 3, 3, 1.00, 0.25, 0.12, 6.0,  4, 4, 3, 4, 3, true),
            new VipTierDefinition(15, 12000, 720000, 3, 3, 1.00, 0.25, 0.15, 6.0,  4, 4, 3, 4, 3, true)
        };

        public static VipTierDefinition GetTier(int vipTier)
            => Tiers[Math.Clamp(vipTier, 0, MaxVipTier)];

        public static int ResolveTierFromXp(long cumulativeVipXp)
        {
            int resolved = 0;
            for (int i = 0; i < Tiers.Count; i++)
            {
                if (cumulativeVipXp >= Tiers[i].CumulativeVipXp)
                    resolved = Tiers[i].Tier;
            }
            return resolved;
        }
    }
}
