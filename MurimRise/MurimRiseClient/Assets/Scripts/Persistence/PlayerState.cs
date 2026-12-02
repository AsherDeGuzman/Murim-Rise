using System;

namespace MurimRise.Persistence
{
    /// <summary>
    /// Serializable M1 local player state persisted to Application.persistentDataPath as JSON.
    /// Designed to map 1-for-1 onto M3 PlayerStateDto when LocalSaveService swaps to HttpBackendService.
    /// </summary>
    [Serializable]
    public class PlayerState
    {
        public int schemaVersion = 2;
        public int realmIndex = 0;         // 0..8 (Body Tempering .. Martial Saint)
        public int subStageIndex = 0;      // 0..3 (Early, Middle, Late, Peak)
        public double currentDantianQi = 0.0;
        public long silver = 1800;
        public long boundJade = 320;
        public int vipTier = 0;
        public bool hasSupremeCard = false;

        // Additive Qi/sec multipliers (M0 formula: BaseQi * (1 + dantian + meridian + vipCard + decree))
        public double dantianMultiplier = 0.0;
        public double meridianMultiplier = 0.0;
        public double cardMultiplier = 0.0;
        public double decreeMultiplier = 0.0;

        // Breakthrough & Meridian Recovery inventory
        public int breakthroughPills = 2;
        public int calmingPills = 3;
        public float meridianRecoveryRemainingSec = 0f;

        // UTC timestamp ticks used for authoritative offline calculation
        public long lastSavedUtcTicks = 0;

        public PlayerState Clone()
        {
            return (PlayerState)MemberwiseClone();
        }
    }

    /// <summary>
    /// Result payload returned when calculating or claiming offline cultivation earnings.
    /// </summary>
    [Serializable]
    public class OfflineClaimResult
    {
        public bool hasClaimableReward;
        public double secondsAway;
        public double cappedSeconds;
        public double capHours;
        public double efficiency;
        public double qiPerSecUsed;
        public double qiEarned;
        public long silverEarned;
    }
}
