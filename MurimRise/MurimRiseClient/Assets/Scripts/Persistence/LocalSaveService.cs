using System;
using System.IO;
using MurimRise.Core;
using UnityEngine;

namespace MurimRise.Persistence
{
    /// <summary>
    /// M1 Local JSON Persistence implementing IGameBackend (swapped for HttpBackendService in M3).
    /// Serializes PlayerState with LastSavedUtcTicks to Application.persistentDataPath and computes
    /// exact M0 offline Qi earnings using CultivationMath.
    /// </summary>
    public class LocalSaveService : MonoBehaviour, IGameBackend
    {
        [Header("Persistence Settings")]
        public string saveFileName = "murim_rise_m1_save.json";
        public double minimumOfflineClaimSeconds = 60.0;
        public float autoSaveIntervalSeconds = 15f;

        [Header("Debug")]
        public bool logPersistenceEvents = false;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);
        public OfflineClaimResult PendingOfflineClaim { get; private set; }

        public event Action<OfflineClaimResult> OnOfflineClaimAvailable;
        public event Action<OfflineClaimResult> OnOfflineClaimed;

        private float _autoSaveTimer;
        private Func<PlayerState> _stateSnapshotProvider;

        public void RegisterSnapshotProvider(Func<PlayerState> provider)
        {
            _stateSnapshotProvider = provider;
        }

        private void Update()
        {
            if (_stateSnapshotProvider == null) return;
            _autoSaveTimer += Time.unscaledDeltaTime;
            if (_autoSaveTimer >= autoSaveIntervalSeconds)
            {
                _autoSaveTimer = 0f;
                SaveState(_stateSnapshotProvider());
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _stateSnapshotProvider != null)
                SaveState(_stateSnapshotProvider());
        }

        private void OnApplicationQuit()
        {
            if (_stateSnapshotProvider != null)
                SaveState(_stateSnapshotProvider());
        }

        public PlayerState LoadOrCreateState()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    var loaded = JsonUtility.FromJson<PlayerState>(json);
                    if (loaded != null)
                    {
                        if (logPersistenceEvents)
                            Debug.Log($"[LocalSaveService] Loaded save from {SaveFilePath}");
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalSaveService] Failed to read save file, creating fresh PlayerState: {ex.Message}");
            }

            return new PlayerState
            {
                lastSavedUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        public void SaveState(PlayerState state)
        {
            if (state == null) return;
            try
            {
                state.lastSavedUtcTicks = DateTime.UtcNow.Ticks;
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(state, true);
                File.WriteAllText(SaveFilePath, json);
                if (logPersistenceEvents)
                    Debug.Log($"[LocalSaveService] Saved state to {SaveFilePath}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalSaveService] Failed to write save file: {ex.Message}");
            }
        }

        public void DeleteSaveFile()
        {
            if (File.Exists(SaveFilePath))
                File.Delete(SaveFilePath);
            PendingOfflineClaim = null;
        }

        public OfflineClaimResult EvaluatePendingOffline(PlayerState state, double overrideSecondsAway = -1.0)
        {
            if (state == null) return new OfflineClaimResult();

            double secondsAway;
            if (overrideSecondsAway >= 0.0)
            {
                secondsAway = overrideSecondsAway;
            }
            else if (state.lastSavedUtcTicks > 0)
            {
                var lastUtc = new DateTime(state.lastSavedUtcTicks, DateTimeKind.Utc);
                secondsAway = Math.Max(0.0, (DateTime.UtcNow - lastUtc).TotalSeconds);
            }
            else
            {
                secondsAway = 0.0;
            }

            var result = ComputeOfflineResult(state, secondsAway, minimumOfflineClaimSeconds);
            if (result.hasClaimableReward)
            {
                PendingOfflineClaim = result;
                OnOfflineClaimAvailable?.Invoke(result);
            }
            return result;
        }

        public OfflineClaimResult ClaimOffline(PlayerState state, double overrideSecondsAway = -1.0)
        {
            if (state == null) return new OfflineClaimResult();

            var result = PendingOfflineClaim;
            if (result == null || !result.hasClaimableReward || overrideSecondsAway >= 0.0)
                result = EvaluatePendingOffline(state, overrideSecondsAway);

            if (!result.hasClaimableReward)
                return result;

            double cap = CultivationMath.GetSubStageCost(state.realmIndex + 1, state.subStageIndex + 1);
            state.currentDantianQi = Math.Min(cap, state.currentDantianQi + result.qiEarned);
            state.silver += result.silverEarned;
            state.meridianRecoveryRemainingSec = Mathf.Max(0f, state.meridianRecoveryRemainingSec - (float)result.secondsAway);

            PendingOfflineClaim = null;
            SaveState(state);
            OnOfflineClaimed?.Invoke(result);
            return result;
        }

        public bool TryRefineSubStage(PlayerState state, long silverCost, out string message)
        {
            if (state == null) { message = "Missing player state."; return false; }
            if (state.subStageIndex >= 3) { message = "At Peak sub-stage — clear Breakthrough Trial to advance realm."; return false; }

            double requiredQi = CultivationMath.GetSubStageCost(state.realmIndex + 1, state.subStageIndex + 1);
            if (state.currentDantianQi < requiredQi - 0.01)
            {
                message = "Dantian not yet full — continue cultivating Qi.";
                return false;
            }
            if (state.silver < silverCost)
            {
                message = $"Need {silverCost} Silver to Refine.";
                return false;
            }

            state.silver -= silverCost;
            state.currentDantianQi = 0.0;
            state.subStageIndex++;
            SaveState(state);
            message = $"Refined to sub-stage {state.subStageIndex + 1}!";
            return true;
        }

        public bool CompleteBreakthroughTrial(PlayerState state, bool victory, int requiredPillQty, long silverCost, out string message)
        {
            if (state == null) { message = "Missing player state."; return false; }

            if (victory)
            {
                state.breakthroughPills = Math.Max(0, state.breakthroughPills - requiredPillQty);
                state.silver = Math.Max(0, state.silver - silverCost);
                state.realmIndex = Math.Min(8, state.realmIndex + 1);
                state.subStageIndex = 0;
                state.currentDantianQi = 0.0;
                state.meridianRecoveryRemainingSec = 0f;
                SaveState(state);
                message = $"Breakthrough succeeded! Advanced to Realm {state.realmIndex + 1}.";
                return true;
            }

            // Zero-RNG failure rule: 0 Qi lost, 30-min (1800s) Meridian Recovery cooldown
            state.meridianRecoveryRemainingSec = 1800f;
            SaveState(state);
            message = "Trial failed! Stored Qi 100% preserved. 30m Meridian Recovery applied.";
            return false;
        }

        public bool TryRecoverMeridians(PlayerState state, bool preferCalmingPill, out string message)
        {
            if (state == null || state.meridianRecoveryRemainingSec <= 0.01f)
            {
                message = "Meridians are already stable.";
                return false;
            }

            if (preferCalmingPill && state.calmingPills > 0)
            {
                state.calmingPills--;
                state.meridianRecoveryRemainingSec = 0f;
                SaveState(state);
                message = "Calming Pill consumed — meridians stabilized!";
                return true;
            }

            if (state.boundJade >= 50)
            {
                state.boundJade -= 50;
                state.meridianRecoveryRemainingSec = 0f;
                SaveState(state);
                message = "Spent 50 Jade to clear Meridian Recovery immediately!";
                return true;
            }

            if (!preferCalmingPill && state.calmingPills > 0)
            {
                state.calmingPills--;
                state.meridianRecoveryRemainingSec = 0f;
                SaveState(state);
                message = "Calming Pill consumed — meridians stabilized!";
                return true;
            }

            message = "Need 1x Calming Pill or 50 Jade to skip Meridian Recovery.";
            return false;
        }

        /// <summary>
        /// Pure static calculator usable directly in EditMode unit tests without a MonoBehaviour host.
        /// </summary>
        public static OfflineClaimResult ComputeOfflineResult(PlayerState state, double secondsAway, double minSeconds = 60.0)
        {
            int rIdx = Mathf.Clamp(state.realmIndex, 0, CultivationMath.BaseQiPerSecByRealm.Length - 1);
            double vipQiBonus = CultivationMath.GetVipIdleQiBonus(state.vipTier);
            double qiPerSec = CultivationMath.GetEffectiveQiPerSec(
                rIdx,
                state.dantianMultiplier,
                state.meridianMultiplier,
                vipQiBonus + state.cardMultiplier,
                state.decreeMultiplier);

            double baseCapH = CultivationMath.BaseOfflineCapHoursByRealm[rIdx];
            double vipCapBonus = CultivationMath.GetVipOfflineCapBonusHours(state.vipTier);
            double capHours = baseCapH + vipCapBonus + (state.hasSupremeCard ? 4.0 : 0.0);
            double efficiency = CultivationMath.GetOfflineEfficiency(state.vipTier, state.hasSupremeCard);

            double clampedSec = Math.Min(Math.Max(0.0, secondsAway), capHours * 3600.0);
            bool claimable = clampedSec >= minSeconds;
            double qiEarned = claimable ? CultivationMath.CalculateOfflineQi(qiPerSec, clampedSec, capHours, efficiency) : 0.0;
            long silverEarned = claimable ? (long)Math.Max(25, Math.Round((clampedSec / 60.0) * 18.0)) : 0L;

            return new OfflineClaimResult
            {
                hasClaimableReward = claimable,
                secondsAway = Math.Max(0.0, secondsAway),
                cappedSeconds = clampedSec,
                capHours = capHours,
                efficiency = efficiency,
                qiPerSecUsed = qiPerSec,
                qiEarned = qiEarned,
                silverEarned = silverEarned
            };
        }
    }
}
