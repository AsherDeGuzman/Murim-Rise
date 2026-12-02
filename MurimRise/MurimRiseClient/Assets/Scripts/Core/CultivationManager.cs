using System;
using System.IO;
using MurimRise.Data;
using MurimRise.Persistence;
using UnityEngine;

namespace MurimRise.Core
{
    /// <summary>
    /// Core idle Qi/sec engine, sub-stage Refine progression, Zero-RNG Breakthrough state,
    /// and M1 LocalSaveService persistence (swapped 1-for-1 for HttpBackendService in M3).
    /// Strictly mirrors M0 cultivation_realms.json (9 grounded realms capped at Martial Saint).
    /// </summary>
    public class CultivationManager : MonoBehaviour
    {
        [Header("Database & Persistence")]
        public CultivationDatabaseSO database;
        public LocalSaveService saveService;
        public bool enableLocalPersistence = true;

        [Header("Live Player Progression (M1 Prototype)")]
        public int realmIndex = 0;       // 0 = Body Tempering, 1 = Third-Rate ... 8 = Martial Saint
        public int subStageIndex = 0;    // 0 = Early, 1 = Middle, 2 = Late, 3 = Peak
        public double currentDantianQi = 0.0;
        public long silver = 1800;
        public long boundJade = 320;
        public int vipTier = 0;
        public bool hasSupremeCard = false;

        [Header("Additive M0 Qi/sec Multipliers")]
        public double dantianMultiplier = 0.0;
        public double meridianMultiplier = 0.0;
        public double cardMultiplier = 0.0;
        public double decreeMultiplier = 0.0;

        [Header("Breakthrough & Recovery Inventory")]
        public int breakthroughPills = 2;
        public int calmingPills = 3;
        public float meridianRecoveryRemainingSec = 0f;

        [Header("Prototype Pacing Multiplier (1.0 = exact M0 production pacing)")]
        [Tooltip("1.0 matches exact M0 Qi/sec curves. Raise only when fast-forwarding prototype tests.")]
        public float prototypeQiGainMultiplier = 1.0f;

        public event Action OnStateChanged;
        public event Action<string> OnLogMessage;
        public event Action<RealmData> OnMajorBreakthroughSucceeded;
        public event Action<OfflineClaimResult> OnOfflineScrollAvailable;

        public IGameBackend Backend => saveService;
        public OfflineClaimResult PendingOfflineClaim => saveService != null ? saveService.PendingOfflineClaim : null;

        public RealmData CurrentRealm => database != null ? database.GetRealm(realmIndex) : null;
        public SubStageMultiplierData CurrentSubStage => database != null ? database.GetSubStage(subStageIndex) : null;

        public double CurrentQiPerSec
        {
            get
            {
                double vipBonus = CultivationMath.GetVipIdleQiBonus(vipTier);
                return CultivationMath.GetEffectiveQiPerSec(
                    realmIndex,
                    dantianMultiplier,
                    meridianMultiplier,
                    vipBonus + cardMultiplier,
                    decreeMultiplier) * prototypeQiGainMultiplier;
            }
        }

        public double CurrentDantianCap
        {
            get
            {
                // Exact M0 formula: Cost(R, s) = 100 * 4.2^(R-1) * 1.45^(s-1)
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
            if (saveService == null)
                saveService = GetComponent<LocalSaveService>();
        }

        private void Start()
        {
            if (enableLocalPersistence && saveService != null)
            {
                var loaded = saveService.LoadOrCreateState();
                ApplyPlayerState(loaded);
                saveService.RegisterSnapshotProvider(BuildPlayerStateSnapshot);

                var pending = saveService.EvaluatePendingOffline(loaded);
                if (pending.hasClaimableReward)
                {
                    OnOfflineScrollAvailable?.Invoke(pending);
                }
                else
                {
                    saveService.SaveState(BuildPlayerStateSnapshot());
                }
                OnStateChanged?.Invoke();
            }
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

        public PlayerState BuildPlayerStateSnapshot()
        {
            return new PlayerState
            {
                realmIndex = realmIndex,
                subStageIndex = subStageIndex,
                currentDantianQi = currentDantianQi,
                silver = silver,
                boundJade = boundJade,
                vipTier = vipTier,
                hasSupremeCard = hasSupremeCard,
                dantianMultiplier = dantianMultiplier,
                meridianMultiplier = meridianMultiplier,
                cardMultiplier = cardMultiplier,
                decreeMultiplier = decreeMultiplier,
                breakthroughPills = breakthroughPills,
                calmingPills = calmingPills,
                meridianRecoveryRemainingSec = meridianRecoveryRemainingSec,
                lastSavedUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        public void ApplyPlayerState(PlayerState state)
        {
            if (state == null) return;
            realmIndex = Mathf.Clamp(state.realmIndex, 0, 8);
            subStageIndex = Mathf.Clamp(state.subStageIndex, 0, 3);
            currentDantianQi = Math.Max(0.0, state.currentDantianQi);
            silver = Math.Max(0L, state.silver);
            boundJade = Math.Max(0L, state.boundJade);
            vipTier = Mathf.Clamp(state.vipTier, 0, 15);
            hasSupremeCard = state.hasSupremeCard;
            dantianMultiplier = state.dantianMultiplier;
            meridianMultiplier = state.meridianMultiplier;
            cardMultiplier = state.cardMultiplier;
            decreeMultiplier = state.decreeMultiplier;
            breakthroughPills = Math.Max(0, state.breakthroughPills);
            calmingPills = Math.Max(0, state.calmingPills);
            meridianRecoveryRemainingSec = Mathf.Max(0f, state.meridianRecoveryRemainingSec);
        }

        private void PersistIfEnabled()
        {
            if (enableLocalPersistence && saveService != null)
                saveService.SaveState(BuildPlayerStateSnapshot());
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (meridianRecoveryRemainingSec > 0f)
            {
                meridianRecoveryRemainingSec = Mathf.Max(0f, meridianRecoveryRemainingSec - Time.unscaledDeltaTime);
            }

            // Core idle cultivation loop: fill Dantian up to current sub-stage Cost(R, s)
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
        /// M1 Debug & QA Helper: Simulates returning after N hours offline and opens the Offline Claim Scroll.
        /// </summary>
        [ContextMenu("Simulate +4 Hours Offline")]
        public void DebugSimulateFourHoursOffline()
        {
            SimulateOfflineHours(4.0);
        }

        public OfflineClaimResult SimulateOfflineHours(double hours)
        {
            var snap = BuildPlayerStateSnapshot();
            OfflineClaimResult result;
            if (saveService != null)
            {
                result = saveService.EvaluatePendingOffline(snap, hours * 3600.0);
            }
            else
            {
                result = LocalSaveService.ComputeOfflineResult(snap, hours * 3600.0);
            }

            if (result.hasClaimableReward)
            {
                OnOfflineScrollAvailable?.Invoke(result);
                OnLogMessage?.Invoke($"Offline Scroll ready: +{NumberFormatter.Format(result.qiEarned)} Qi ({result.cappedSeconds / 3600.0:0.#}h / {result.capHours:0.#}h cap @ {result.efficiency * 100.0:0}% eff).");
            }
            return result;
        }

        public bool ClaimPendingOfflineScroll()
        {
            if (saveService == null || saveService.PendingOfflineClaim == null || !saveService.PendingOfflineClaim.hasClaimableReward)
                return false;

            var snap = BuildPlayerStateSnapshot();
            var claimed = saveService.ClaimOffline(snap);
            if (!claimed.hasClaimableReward) return false;

            ApplyPlayerState(snap);
            OnLogMessage?.Invoke($"Claimed Offline Scroll: +{NumberFormatter.Format(claimed.qiEarned)} Qi & +{NumberFormatter.Format(claimed.silverEarned)} Silver!");
            OnStateChanged?.Invoke();
            return true;
        }

        [ContextMenu("Grant Peak Qi For Trial Test")]
        public void DebugFillToPeakForTrial()
        {
            subStageIndex = 3;
            currentDantianQi = CurrentDantianCap;
            breakthroughPills = Math.Max(breakthroughPills, CurrentBreakthroughPillQty);
            var bt = CurrentRealm?.nextMajorBreakthrough;
            if (bt != null) silver = Math.Max(silver, bt.silverCost);
            PersistIfEnabled();
            OnLogMessage?.Invoke($"Debug: Set to {GetFullRealmTitle()} ready for Breakthrough Trial.");
            OnStateChanged?.Invoke();
        }

        /// <summary>
        /// Instant sub-stage Refine tap (Early -> Middle -> Late -> Peak). Zero RNG failure.
        /// </summary>
        public bool TryRefineSubStage()
        {
            if (!CanRefineSubStage)
            {
                if (IsAtPeakSubStage) OnLogMessage?.Invoke("At Peak sub-stage — enter the Breakthrough Trial to ascend!");
                else if (!IsDantianFull) OnLogMessage?.Invoke("Dantian not yet full — continue cultivating Qi.");
                else if (silver < CurrentRefineSilverCost) OnLogMessage?.Invoke($"Need {NumberFormatter.Format(CurrentRefineSilverCost)} Silver to Refine.");
                return false;
            }

            if (enableLocalPersistence && saveService != null)
            {
                var snap = BuildPlayerStateSnapshot();
                if (!saveService.TryRefineSubStage(snap, CurrentRefineSilverCost, out string msg))
                {
                    OnLogMessage?.Invoke(msg);
                    return false;
                }
                ApplyPlayerState(snap);
            }
            else
            {
                silver -= CurrentRefineSilverCost;
                currentDantianQi = 0.0;
                subStageIndex++;
            }

            OnLogMessage?.Invoke($"Refined to {GetFullRealmTitle()}! Next Qi cost: {NumberFormatter.Format(CurrentDantianCap)}.");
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
            int pillQty = bt != null ? bt.requiredPillQty : 0;
            long silverCost = bt != null ? bt.silverCost : 0;

            if (enableLocalPersistence && saveService != null)
            {
                var snap = BuildPlayerStateSnapshot();
                saveService.CompleteBreakthroughTrial(snap, true, pillQty, silverCost, out _);
                ApplyPlayerState(snap);
            }
            else
            {
                breakthroughPills = Mathf.Max(0, breakthroughPills - pillQty);
                silver = Math.Max(0, silver - silverCost);
                realmIndex = Mathf.Min(database != null ? database.realms.Length - 1 : 8, realmIndex + 1);
                subStageIndex = 0;
                currentDantianQi = 0.0;
                meridianRecoveryRemainingSec = 0f;
            }

            var newRealm = CurrentRealm;
            string realmName = newRealm != null ? newRealm.name : $"Realm {realmIndex + 1}";
            string standing = newRealm != null ? newRealm.politicalStanding : "Cultivator";
            string milestone = newRealm != null ? newRealm.visualCombatMilestone : "New Qi Tier Unlocked";
            OnLogMessage?.Invoke($"BREAKTHROUGH! Ascended to {realmName} ({standing}) — {milestone}!");
            OnMajorBreakthroughSucceeded?.Invoke(newRealm);
            OnStateChanged?.Invoke();
        }

        /// <summary>
        /// Zero-RNG Failure rule: defeat in the 2.5D trial NEVER loses stored Internal Energy!
        /// Applies 30-minute (1800s) Meridian Recovery cooldown, instant reset via 1x Calming Pill or 50 Jade.
        /// </summary>
        public void HandleBreakthroughTrialDefeat()
        {
            if (enableLocalPersistence && saveService != null)
            {
                var snap = BuildPlayerStateSnapshot();
                saveService.CompleteBreakthroughTrial(snap, false, 0, 0, out _);
                ApplyPlayerState(snap);
            }
            else
            {
                meridianRecoveryRemainingSec = 1800f;
            }
            OnLogMessage?.Invoke("Trial failed! Stored Internal Energy 100% preserved. 30m Meridian Recovery — skip with 1x Calming Pill or 50 Jade.");
            OnStateChanged?.Invoke();
        }

        public bool TryUseCalmingPill()
        {
            if (!IsInMeridianRecovery) return false;

            if (enableLocalPersistence && saveService != null)
            {
                var snap = BuildPlayerStateSnapshot();
                bool ok = saveService.TryRecoverMeridians(snap, true, out string msg);
                ApplyPlayerState(snap);
                OnLogMessage?.Invoke(msg);
                if (ok) OnStateChanged?.Invoke();
                return ok;
            }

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
