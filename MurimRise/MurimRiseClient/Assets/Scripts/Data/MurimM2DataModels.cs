using System;
using UnityEngine;

namespace MurimRise.Data
{
    public enum FactionId
    {
        Unaffiliated = 0,
        OrthodoxAlliance = 1,
        HeavenlyDemonCult = 2
    }

    public enum EnemyArchetype
    {
        BanditScout = 0,
        BanditKnifeThrower = 1,
        HighwayBruiser = 2,
        BossGatekeeper = 3,
        BossBanditChief = 4,
        BossCultEnforcer = 5
    }

    public enum TrialMode
    {
        None = 0,
        BreakthroughGatekeeper = 1,
        OrthodoxBanditChief = 2,
        CultBloodCrucible = 3
    }

    [Serializable]
    public class FactionUiThemeData
    {
        public string name;
        public string primaryHex;
        public string secondaryHex;
        public string accentHex;
        public string inkWashHex;
        public string parchmentHex;
    }

    [Serializable]
    public class OrganizationSummaryData
    {
        public int orgIndex;
        public string id;
        public string name;
        public string factionId;
        public string archetype;
        public string primaryWeapon;
        public string craftingSynergyStation;
    }

    [Serializable]
    public class OrganizationsRootData
    {
        public OrganizationSummaryData[] organizations;
    }

    [Serializable]
    public class GachaPoolEntryData
    {
        public string itemId;
        public string name;
        public string category;
        public string rarity;
        public bool accountBound;
        public float dropRatePercent;
    }

    [Serializable]
    public class OfflineClaimSummary
    {
        public double elapsedSeconds;
        public double cappedSeconds;
        public double capHours;
        public double qiEarned;
        public long silverEarned;
        public int herbsFound;
        public float vipBonusPercent;
    }

    [Serializable]
    public class InvestigationClueEntry
    {
        public string id;
        public string title;
        public string summary;
        public string orthodoxLead;
        public string cultLead;
        public bool unlocked;
    }
}
