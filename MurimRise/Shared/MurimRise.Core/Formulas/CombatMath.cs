using System;

namespace MurimRise.Core.Formulas
{
    /// <summary>
    /// Canonical M0 combat damage, Combat Power (CP), and manual skill bonus formulas.
    /// Zero UnityEngine references; shared by Unity client and ASP.NET Core CombatVerifier.
    /// </summary>
    public static class CombatMath
    {
        public const double DefenseMitigationConstant = 1000.0;
        public const double ExposedDamageTakenBonus = 0.30; // +30% damage taken for 2.5s after timed parry/interrupt
        public const double ExposedDurationSeconds = 2.5;
        public const double ManualSkillBonusMin = 0.15;
        public const double ManualSkillBonusMax = 0.25;

        /// <summary>
        /// Damage = ATK * SkillMult * (1000 / (1000 + DEF_eff)) * (1 + CritDmg_if_crit) * (1 + ElemOrFactionBonus).
        /// </summary>
        public static double CalculateDamage(
            double atk,
            double skillMultiplier,
            double effectiveDef,
            bool isCrit,
            double critDamageBonus = 0.50,
            double elemFactionOrExposedBonus = 0.0)
        {
            double mitigation = DefenseMitigationConstant / (DefenseMitigationConstant + Math.Max(0.0, effectiveDef));
            double critFactor = isCrit ? (1.0 + Math.Max(0.0, critDamageBonus)) : 1.0;
            double bonusFactor = Math.Max(0.0, 1.0 + elemFactionOrExposedBonus);
            return Math.Max(1.0, Math.Max(0.0, atk) * Math.Max(0.0, skillMultiplier) * mitigation * critFactor * bonusFactor);
        }

        /// <summary>
        /// CP = (ATK * 4.0) + (HP * 0.4) + (DEF * 3.5) + (CritRate% * 120) + (MasteryScore * 15).
        /// </summary>
        public static long CalculateCombatPower(
            double atk,
            double maxHp,
            double def,
            double critRatePercent,
            double masteryScore)
        {
            double cp = (atk * 4.0)
                      + (maxHp * 0.4)
                      + (def * 3.5)
                      + (critRatePercent * 120.0)
                      + (masteryScore * 15.0);
            return (long)Math.Round(Math.Max(0.0, cp), MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Calculates the percentage CP advantage granted by manual play vs. pure Auto-Battle.
        /// Target M0 range: 15% to 25%.
        /// </summary>
        public static double CalculateManualSkillBonusPercent(double recommendedAutoCp, double clearableManualCp)
        {
            if (recommendedAutoCp <= 0.0) return 0.0;
            return ((recommendedAutoCp - clearableManualCp) / recommendedAutoCp) * 100.0;
        }
    }
}
