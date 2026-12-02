using System;
using System.IO;
using MurimRise.Data;
using UnityEngine;

namespace MurimRise.Core
{
    /// <summary>
    /// Core idle Qi/sec engine, sub-stage Refine progression, and Zero-RNG Breakthrough state.
    /// Strictly mirrors M0 cultivation_realms.json (9 grounded realms capped at Martial Saint).
    /// </summary>
    public class CultivationManager : MonoBehaviour
    {
        [Header("Database")]
        public CultivationDatabaseSO database;

        [Header("Live Player Progression (M1 Prototype)")]
        public int realmIndex = 0;       // 0 = Body Tempering, 1 = Third-Rate ... 8 = Martial Saint
        public int subStageIndex = 0;    // 0 = Early, 1 = Middle, 2 = Late, 3 = Peak
        public double currentDantianQi = 0.0;
        public long silver = 1800;
        public long boundJade = 320;
        public int vipTier = 0;

        [Header("Breakthrough & Recovery Inventory")]
        public int breakthroughPills = 2;
        public int calmingPills = 3;
        public float meridianRecoveryRemainingSec = 0f;

        [Header("Prototype Pacing Multiplier (1.0 = M0 production; 8.0 = fast M1 playable test)")]
        [Tooltip("Keep at 1.0 for exact M0 timing, or bump slightly in M1 prototype so testers can reach Breakthrough Trial within ~90 seconds.")]
        public float prototypeQiGainMultiplier = 8.0f;

        public event Action OnStateChanged;
        public event Action<string> OnLogMessage;
        public event Action<RealmData> OnMajorBreakthroughSucceeded;

        public RealmData CurrentRealm => database != null ? database.GetRealm(realmIndex) : null;
        public SubStageMultiplierData CurrentSubStage => database != null ? database.GetSubStage(subStageIndex) : null;

        public double CurrentQiPerSec
        {
            get
            {
                double vipBonus = CultivationMath.GetVipIdleQiBonus(vipTier);
                return CultivationMath.GetEffectiveQiPerSec(realmIndex, 0.0, 0.0, vipBonus, 0.0) * prototypeQiGainMultiplier;
            }
        }

        public double CurrentDantianCap
        {
            get
            {
                // Exact M0 md formula: Cost(R, s) = 100 * 4.2^(R-1) * 1.45^(s-1)
                return CultivationMath.GetSubStageCost(realmIndex + 1, subStageIndex + 1);
            }
        }

        public string CurrentBreakthroughPillName => CultivationMath.BreakthroughPillNames[Mathf.Clamp(realmIndex, 0, CultivationMath.BreakthroughPillNames.Length - 1)];
        public int CurrentBreakthroughPillQty => CultivationMath.BreakthroughPillQuantities[Mathf.Clamp(realmIndex, 0, CultivationMath.BreakthroughPillQuantities.Length - 1)];

        public long CurrentRefineSilverCost
        {
            get
            {
                if (CurrentRealm == null || CurrentSubStage == null) return 150;
                return (long)Math.Round(CurrentRealm.baseSubStageSilverCost * CurrentSubStage.silverRefineFactor);
            }
        }

        public bool IsAtPeakSubStage => subStageIndex >= 3;
        public bool IsAtRealmCap => database != null && realmIndex >= database.realms.Length - 1 && IsAtPeakSubStage;
        public bool IsDantianFull => currentDantianQi >= CurrentDantianCap - 0.01;
        public bool IsInMeridianRecovery => meridianRecoveryRemainingSec > 0.01f;
        public bool CanRefineSubStage => !IsAtPeakSubStage && IsDantianFull && silver >= CurrentRefineSilverCost;

        public bool CanAttemptBreakthroughTrial
        {
            get
            {
                if (!IsAtPeakSubStage || IsAtRealmCap || IsInMeridianRecovery) return false;
                if (!IsDantianFull) return false;
                var bt = CurrentRealm?.nextMajorBreakthrough;
                if (bt == null) return false;
                return breakthroughPills >= bt.requiredPillQty && silver >= bt.silverCost;
            }
        }

        public CombatStats GetCurrentStats()
        {
            if (CurrentRealm == null || CurrentSubStage == null) return new CombatStats();
            return CurrentRealm.baseStats.Scaled(CurrentSubStage.statFactor);
        }

        public string GetFullRealmTitle()
        {
            if (CurrentRealm == null || CurrentSubStage == null) return "Body Tempering • Early";
            return $"{CurrentRealm.name} • {CurrentSubStage.label}";
        }

        private void Awake()
        {
            EnsureDatabaseLoaded();
        }

        public void EnsureDatabaseLoaded()
        {
            if (database != null && database.realms != null && database.realms.Length > 0) return;

            string jsonPath = Path.Combine(Application.streamingAssetsPath, "DesignData", "cultivation_realms.json");
            if (File.Exists(jsonPath))
            {
                if (database == null) database = ScriptableObject.CreateInstance<CultivationDatabaseSO>();
                database.LoadFromJson(File.ReadAllText(jsonPath));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (meridianRecoveryRemainingSec > 0f)
            {
                meridianRecoveryRemainingSec = Mathf.Max(0f, meridianRecoveryRemainingSec - Time.unscaledDeltaTime);
            }

            // Core idle cultivation loop: fill Dantian up to current sub-stage cap
            double cap = CurrentDantianCap;
            if (currentDantianQi < cap)
            {
                currentDantianQi = Math.Min(cap, currentDantianQi + CurrentQiPerSec * dt);
            }
        }

        public void AddCombatRewards(double bonusQi, long bonusSilver)
        {
            double cap = CurrentDantianCap;
            currentDantianQi = Math.Min(cap, currentDantianQi + bonusQi);
            silver += bonusSilver;
            OnStateChanged?.Invoke();
        }

        /// <summary>
        /// Instant sub-stage Refine tap (Early -> Middle -> Late -> Peak). Zero RNG failure.
        /// </summary>
        public bool TryRefineSubStage()
        {
            if (!CanRefineSubStage)
            {
                if (!IsDantianFull) OnLogMessage?.Invoke("Dantian not yet full — continue cultivating Qi.");
                else if (silver < CurrentRefineSilverCost) OnLogMessage?.Invoke($"Need {NumberFormatter.Format(CurrentRefineSilverCost)} Silver to Refine.");
                return false;
            }

            silver -= CurrentRefineSilverCost;
            currentDantianQi = 0.0;
            subStageIndex++;

            OnLogMessage?.Invoke($"Refined to {GetFullRealmTitle()}! Qi/sec increased to {CurrentQiPerSec:0.#}/s.");
            OnStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Called when the player clears the playable 2.5D Breakthrough Trial.
        /// Consumes the Breakthrough Pill & Silver sink and advances to the next Major Realm.
        /// </summary>
        public void CompleteMajorBreakthroughVictory()
        {
            var bt = CurrentRealm?.nextMajorBreakthrough;
            if (bt != null)
            {
                breakthroughPills = Mathf.Max(0, breakthroughPills - bt.requiredPillQty);
                silver = Math.Max(0, silver - bt.silverCost);
            }

            realmIndex = Mathf.Min(database.realms.Length - 1, realmIndex + 1);
            subStageIndex = 0;
            currentDantianQi = 0.0;
            meridianRecoveryRemainingSec = 0f;
            breakthroughPills += 2; // Grant pills for next tier testing in prototype

            var newRealm = CurrentRealm;
            OnLogMessage?.Invoke($"BREAKTHROUGH! Ascended to {newRealm.name} ({newRealm.politicalStanding}) — {newRealm.visualCombatMilestone}!");
            OnMajorBreakthroughSucceeded?.Invoke(newRealm);
            OnStateChanged?.Invoke();
        }

        /// <summary>
        /// Zero-RNG Failure rule: defeat in the 2.5D trial NEVER loses stored Internal Energy!
        /// Applies Meridian Recovery cooldown, skippable with a Calming Pill.
        /// </summary>
        public void HandleBreakthroughTrialDefeat()
        {
            // Exact M0 md rule: 30-minute (1800s) Meridian Recovery cooldown (instant reset via 1x Calming Pill or 50 Jade), zero Qi lost!
            meridianRecoveryRemainingSec = 1800f;
            OnLogMessage?.Invoke("Trial failed! Stored Internal Energy 100% preserved. 30m Meridian Recovery — skip with 1x Calming Pill or 50 Jade.");
            OnStateChanged?.Invoke();
        }

        public bool TryUseCalmingPill()
        {
            if (!IsInMeridianRecovery) return false;
            if (calmingPills > 0)
            {
                calmingPills--;
                meridianRecoveryRemainingSec = 0f;
                OnLogMessage?.Invoke("Calming Pill consumed — meridians stabilized! Ready to retry Breakthrough Trial.");
                OnStateChanged?.Invoke();
                return true;
            }
            if (boundJade >= 50)
            {
                boundJade -= 50;
                meridianRecoveryRemainingSec = 0f;
                OnLogMessage?.Invoke("Spent 50 Jade to clear Meridian Recovery immediately!");
                OnStateChanged?.Invoke();
                return true;
            }
            OnLogMessage?.Invoke("Need 1x Calming Pill or 50 Jade to skip Meridian Recovery!");
            return false;
        }
    }
}
