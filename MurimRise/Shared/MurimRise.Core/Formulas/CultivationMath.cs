using System;
using MurimRise.Core.Config;

namespace MurimRise.Core.Formulas
{
    /// <summary>
    /// Canonical M0 cultivation & offline progression math (pure C#, zero UnityEngine references).
    /// Shared directly between Unity 6 client (M1/M2/M4) and ASP.NET Core backend (M3).
    /// </summary>
    public static class CultivationMath
    {
        public const double CostBase = 100.0;
        public const double RealmGrowthFactor = 4.2;
        public const double SubStageGrowthFactor = 1.45;
        public const int MeridianRecoveryCooldownSeconds = 1800; // 30 minutes
        public const int MeridianRecoveryJadeSkipCost = 50;

        /// <summary>
        /// Effective Qi/sec = BaseQi(R) * (1 + M_dantian + M_meridian + M_VIP/Card + M_decree).
        /// Multipliers are strictly additive to prevent runaway exponential inflation.
        /// </summary>
        public static double GetEffectiveQiPerSec(
            double baseQi,
            double dantianMult = 0.0,
            double meridianMult = 0.0,
            double vipCardMult = 0.0,
            double decreeMult = 0.0)
        {
            double additiveMult = Math.Max(0.0, 1.0 + dantianMult + meridianMult + vipCardMult + decreeMult);
            return Math.Max(0.0, baseQi) * additiveMult;
        }

        /// <summary>
        /// Convenience overload taking a 1-based realm index (1..9).
        /// </summary>
        public static double GetEffectiveQiPerSecForRealm(
            int realmNumber,
            double dantianMult = 0.0,
            double meridianMult = 0.0,
            double vipCardMult = 0.0,
            double decreeMult = 0.0)
        {
            var realm = RealmTable.GetByNumber(realmNumber);
            return GetEffectiveQiPerSec(realm.BaseQiPerSec, dantianMult, meridianMult, vipCardMult, decreeMult);
        }

        /// <summary>
        /// Exact M0 sub-stage energy cost: Cost(R, s) = 100 * 4.2^(R - 1) * 1.45^(s - 1),
        /// where R is 1..9 (Body Tempering..Martial Saint) and s is 1..4 (Early..Peak).
        /// </summary>
        public static double GetSubStageCost(int realmNumber, int subStageNumber)
        {
            int r = Math.Clamp(realmNumber, 1, RealmTable.MaxRealmNumber);
            int s = Math.Clamp(subStageNumber, 1, RealmTable.SubStagesPerRealm);
            return CostBase * Math.Pow(RealmGrowthFactor, r - 1) * Math.Pow(SubStageGrowthFactor, s - 1);
        }

        /// <summary>
        /// Rounded integer Qi cost for UI display and authoritative refinement checks.
        /// </summary>
        public static long GetSubStageCostRounded(int realmNumber, int subStageNumber)
            => (long)Math.Round(GetSubStageCost(realmNumber, subStageNumber), MidpointRounding.AwayFromZero);

        /// <summary>
        /// Offline efficiency: 85% base, 95% VIP 7+, 100% VIP 10+ or Supreme Cultivation Card.
        /// </summary>
        public static double GetOfflineEfficiency(int vipLevel, bool hasSupremeCard)
        {
            if (vipLevel >= 10 || hasSupremeCard) return 1.00;
            if (vipLevel >= 7) return 0.95;
            return 0.85;
        }

        /// <summary>
        /// Total offline cap in hours: Realm base cap + VIP bonus + Supreme Card bonus (+4h).
        /// </summary>
        public static double GetTotalOfflineCapHours(int realmNumber, int vipLevel, bool hasSupremeCard)
        {
            var realm = RealmTable.GetByNumber(realmNumber);
            var vip = VipTable.GetTier(vipLevel);
            return realm.BaseOfflineCapHours + vip.OfflineCapBonusHours + (hasSupremeCard ? 4.0 : 0.0);
        }

        /// <summary>
        /// Server-authoritative offline earnings:
        /// OfflineQi = QiPerSec * min(secondsAway, capHours * 3600) * efficiency.
        /// </summary>
        public static double CalculateOfflineQi(
            double qiPerSec,
            double secondsAway,
            double capHours,
            double efficiency = 0.85)
        {
            double clampedSeconds = Math.Min(Math.Max(0.0, secondsAway), Math.Max(0.0, capHours) * 3600.0);
            return Math.Max(0.0, qiPerSec) * clampedSeconds * Math.Clamp(efficiency, 0.0, 1.0);
        }
    }
}
