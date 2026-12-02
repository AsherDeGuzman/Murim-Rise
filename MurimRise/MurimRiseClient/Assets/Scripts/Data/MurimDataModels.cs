using System;
using UnityEngine;

namespace MurimRise.Data
{
    [Serializable]
    public class CombatStats
    {
        public float maxHp = 600f;
        public float attack = 48f;
        public float defense = 26f;
        public float internalEnergy = 100f;
        public float critRate = 5f;
        public float critDamage = 150f;
        public float evasion = 4f;
        public float moveSpeed = 3.8f;

        public CombatStats Scaled(float factor)
        {
            return new CombatStats
            {
                maxHp = Mathf.Round(maxHp * factor),
                attack = Mathf.Round(attack * factor),
                defense = Mathf.Round(defense * factor),
                internalEnergy = Mathf.Round(internalEnergy * factor),
                critRate = critRate,
                critDamage = critDamage,
                evasion = evasion,
                moveSpeed = moveSpeed
            };
        }

        public long ComputeCombatPower(double masteryScore = 10.0)
        {
            // Exact M0 md CP formula: (ATK*4.0) + (HP*0.4) + (DEF*3.5) + (CritRate%*120) + (MasteryScore*15)
            return MurimRise.Core.CultivationMath.CalculateCombatPower(attack, maxHp, defense, critRate, masteryScore);
        }
    }

    [Serializable]
    public class SubStageMultiplierData
    {
        public int subStageIndex;
        public string id;
        public string label;
        public float qiCapFactor;
        public float qiRateFactor;
        public float statFactor;
        public float silverRefineFactor;
    }

    [Serializable]
    public class MajorBreakthroughData
    {
        public string targetRealmId;
        public string trialType;
        public string trialName;
        public int trialRecommendedAutoCp;
        public int trialClearableManualCp;
        public int trialTimeLimitSec;
        public string requiredPillId;
        public int requiredPillQty;
        public string requiredHerbId;
        public int requiredHerbQty;
        public long silverCost;
        public int meridianRecoveryCooldownSec;
        public int calmingPillSkipQty;
    }

    [Serializable]
    public class RealmData
    {
        public int realmIndex;
        public string id;
        public string name;
        public string politicalStanding;
        public string visualCombatMilestone;
        public int vfxTier;
        public double baseQiPerSec;
        public double baseSubStageQiCap;
        public long baseSubStageSilverCost;
        public CombatStats baseStats;
        public MajorBreakthroughData nextMajorBreakthrough;
    }

    [Serializable]
    public class CultivationConfigRoot
    {
        public string schemaVersion;
        public string milestone;
        public SubStageMultiplierData[] subStageMultipliers;
        public RealmData[] realms;
    }

    [CreateAssetMenu(fileName = "CultivationDatabase", menuName = "MurimRise/Cultivation Database")]
    public class CultivationDatabaseSO : ScriptableObject
    {
        public SubStageMultiplierData[] subStages;
        public RealmData[] realms;

        public void LoadFromJson(string json)
        {
            var root = JsonUtility.FromJson<CultivationConfigRoot>(json);
            if (root == null || root.realms == null || root.realms.Length == 0)
            {
                Debug.LogError("[MurimRise] Failed to parse cultivation_realms.json");
                return;
            }
            subStages = root.subStageMultipliers;
            realms = root.realms;
        }

        public RealmData GetRealm(int index)
        {
            if (realms == null || realms.Length == 0) return null;
            return realms[Mathf.Clamp(index, 0, realms.Length - 1)];
        }

        public SubStageMultiplierData GetSubStage(int index)
        {
            if (subStages == null || subStages.Length == 0) return null;
            return subStages[Mathf.Clamp(index, 0, subStages.Length - 1)];
        }
    }

    public static class NumberFormatter
    {
        public static string Format(double value)
        {
            if (value >= 1_000_000_000.0) return (value / 1_000_000_000.0).ToString("0.##") + "B";
            if (value >= 1_000_000.0) return (value / 1_000_000.0).ToString("0.##") + "M";
            if (value >= 10_000.0) return (value / 1_000.0).ToString("0.#") + "K";
            if (value >= 1_000.0) return (value / 1_000.0).ToString("0.##") + "K";
            return Math.Floor(value).ToString("0");
        }
    }
}
