using System;
using System.Collections;
using System.Collections.Generic;
using MurimRise.Backend;
using MurimRise.Core;
using MurimRise.Data;
using UnityEngine;

namespace MurimRise.Combat
{
    /// <summary>
    /// Milestone M2 Quiet Village Encounter Manager:
    /// - Cycles all 3 distinct Quiet Village enemies (Bandit Scout, Knife-Thrower, Highway Bruiser)
    /// - Launches & resolves 3 distinct playable 2.5D Trials:
    ///   1. Breakthrough Trial (Village Gatekeeper Elder)
    ///   2. Orthodox Alliance — The Letter of Merit (Quiet Village Bandit Chief Boss)
    ///   3. Heavenly Demon Cult — The Blood Crucible (60s Solo Survival / Cult Enforcer — NO healing pills allowed!)
    /// </summary>
    public class ArenaEncounterManager : MonoBehaviour
    {
        [Header("Core References")]
        public CultivationManager cultivation;
        public MurimVerticalSliceState verticalState;
        public HeroController hero;

        [Header("3 Quiet Village Enemy Prefabs")]
        public GameObject banditPrefab;
        public GameObject knifeThrowerPrefab;
        public GameObject highwayBruiserPrefab;

        [Header("3 Trial Boss Prefabs & Portraits")]
        public GameObject gatekeeperBossPrefab;
        public GameObject banditChiefBossPrefab;
        public GameObject cultEnforcerBossPrefab;
        public Sprite portraitGatekeeper;
        public Sprite portraitBanditChief;
        public Sprite portraitCultEnforcer;

        [Header("Spawn Positions")]
        public Vector3 heroTrialSpawn = new Vector3(-2.6f, 0f, 0f);
        public Vector3 bossTrialSpawn = new Vector3(2.8f, 0f, 0f);

        public readonly List<EnemyController> ActiveEnemies = new List<EnemyController>();
        public EnemyController ActiveBoss { get; private set; }
        public TrialMode CurrentTrialMode { get; private set; } = TrialMode.None;
        public bool IsTrialActive => CurrentTrialMode != TrialMode.None;
        public bool IsHealingLocked => CurrentTrialMode == TrialMode.CultBloodCrucible;
        public float TrialTimeRemainingSec { get; private set; }

        public Sprite ActiveBossPortrait
        {
            get
            {
                if (CurrentTrialMode == TrialMode.OrthodoxBanditChief) return portraitBanditChief;
                if (CurrentTrialMode == TrialMode.CultBloodCrucible) return portraitCultEnforcer;
                return portraitGatekeeper;
            }
        }

        public event Action<string> OnBannerEvent;
        public event Action<bool> OnTrialEnded;

        private float _respawnTimer;
        private int _spawnWaveCursor;
        private float _crucibleAddSpawnTimer;
        private float _trialTotalDurationLimit;
        private float _trialBossMaxHp;
        private Action<bool> _customTrialCallback;

        public void StartCustomOrgOrGauntletDuel(string examinerName, float timeLimitSec, float hpFactor, float atkFactor, Action<bool> onComplete)
        {
            _customTrialCallback = onComplete;
            var prefab = cultEnforcerBossPrefab != null ? cultEnforcerBossPrefab : gatekeeperBossPrefab;
            LaunchBossTrial(TrialMode.BreakthroughGatekeeper, prefab, timeLimitSec, hpFactor, atkFactor, examinerName.ToUpper());
            if (ActiveBoss != null) ActiveBoss.enemyName = examinerName;
        }

        public void AbortCustomTrialCleanly()
        {
            _customTrialCallback = null;
            CurrentTrialMode = TrialMode.None;
            ClearAllEnemies();
            StartCoroutine(ResumeFarmingSoon());
        }

        private void Start()
        {
            if (hero != null) hero.OnHeroDefeated += HandleHeroDefeated;
            SpawnRoutineWaveEnemies(2);
        }

        private void Update()
        {
            if (IsTrialActive)
            {
                TrialTimeRemainingSec -= Time.deltaTime;

                if (CurrentTrialMode == TrialMode.CultBloodCrucible)
                {
                    // Blood Crucible victory condition A: Survive 60 full seconds with no healing pills!
                    if (TrialTimeRemainingSec <= 0f)
                    {
                        EndTrial(true);
                        return;
                    }
                    // Periodic pressure mob during Blood Crucible
                    _crucibleAddSpawnTimer -= Time.deltaTime;
                    if (_crucibleAddSpawnTimer <= 0f && ActiveEnemies.Count < 2)
                    {
                        SpawnRoutineWaveEnemies(1);
                        _crucibleAddSpawnTimer = 14f;
                    }
                }
                else if (TrialTimeRemainingSec <= 0f)
                {
                    EndTrial(false);
                }
                return;
            }

            ActiveEnemies.RemoveAll(e => e == null || e.IsDead);
            if (ActiveEnemies.Count < 2)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    SpawnRoutineWaveEnemies(1);
                    _respawnTimer = 1.6f;
                }
            }
        }

        public EnemyController GetClosestActiveEnemy(Vector3 fromPos)
        {
            EnemyController best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                var e = ActiveEnemies[i];
                if (e == null || e.IsDead) continue;
                float d = (e.transform.position - fromPos).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }

        private void SpawnRoutineWaveEnemies(int count)
        {
            GameObject[] pool = { banditPrefab, knifeThrowerPrefab, highwayBruiserPrefab };
            for (int i = 0; i < count; i++)
            {
                GameObject prefab = pool[_spawnWaveCursor % pool.Length];
                _spawnWaveCursor++;
                if (prefab == null) prefab = banditPrefab;
                if (prefab == null) return;

                float x = UnityEngine.Random.value > 0.5f ? UnityEngine.Random.Range(2.4f, 4.7f) : UnityEngine.Random.Range(-4.7f, -2.4f);
                float z = UnityEngine.Random.Range(-2.0f, 2.0f);
                var go = Instantiate(prefab, new Vector3(x, 0f, z), Quaternion.identity);
                go.SetActive(true);
                var ec = go.GetComponent<EnemyController>();

                int rIdx = cultivation != null ? cultivation.realmIndex : 0;
                float scale = Mathf.Pow(2.15f, rIdx);
                float hpBase = ec.archetype == EnemyArchetype.HighwayBruiser ? 340f : (ec.archetype == EnemyArchetype.BanditKnifeThrower ? 200f : 240f);
                float atkBase = ec.archetype == EnemyArchetype.HighwayBruiser ? 28f : (ec.archetype == EnemyArchetype.BanditKnifeThrower ? 26f : 22f);

                ec.Initialize(hero, hpBase * scale, atkBase * scale);
                ec.rewardQi = 52.0 * scale;
                ec.rewardSilver = (long)(95 * scale);
                ec.OnDied += OnRoutineEnemyDied;
                ActiveEnemies.Add(ec);
            }
        }

        private void OnRoutineEnemyDied(EnemyController enemy)
        {
            if (cultivation != null)
                cultivation.AddCombatRewards(enemy.rewardQi, enemy.rewardSilver);
            if (!IsTrialActive)
                verticalState?.RecordEnemyDefeated(enemy.archetype);

            MurimVfxAndAudioManager.Instance?.SpawnFloatingText(enemy.transform.position + Vector3.up * 0.5f, $"+{enemy.rewardSilver} Ag  +{enemy.rewardQi:0} Qi", new Color(0.86f, 0.94f, 0.65f), 24);
            StartCoroutine(DespawnAfterDelay(enemy, 0.45f));
        }

        public bool TryStartBreakthroughTrial()
        {
            if (IsTrialActive || cultivation == null) return false;
            if (!cultivation.CanAttemptBreakthroughTrial)
            {
                OnBannerEvent?.Invoke("Fill Dantian to Peak & ensure Breakthrough Pill + Silver before entering Trial.");
                return false;
            }
            var bt = cultivation.CurrentRealm?.nextMajorBreakthrough;
            LaunchBossTrial(TrialMode.BreakthroughGatekeeper, gatekeeperBossPrefab, bt != null ? bt.trialTimeLimitSec : 90f, 2.15f, 1.15f,
                bt != null ? bt.trialName : "Trial of Opened Dantian — Village Gatekeeper");
            return true;
        }

        public bool TryStartOrthodoxBanditChiefTrial()
        {
            if (IsTrialActive || verticalState == null) return false;
            if (!verticalState.IsThirdRateOrHigher)
            {
                OnBannerEvent?.Invoke("Reach Third-Rate Warrior before challenging the Quiet Village Bandit Chief!");
                return false;
            }
            LaunchBossTrial(TrialMode.OrthodoxBanditChief, banditChiefBossPrefab, 120f, 2.35f, 1.20f,
                "ORTHODOX TRIAL — DEFEAT THE QUIET VILLAGE BANDIT CHIEF");
            return true;
        }

        public bool TryStartCultBloodCrucibleTrial()
        {
            if (IsTrialActive || verticalState == null) return false;
            if (!verticalState.IsThirdRateOrHigher)
            {
                OnBannerEvent?.Invoke("Reach Third-Rate Warrior before entering the Blood Crucible!");
                return false;
            }
            _crucibleAddSpawnTimer = 12f;
            LaunchBossTrial(TrialMode.CultBloodCrucible, cultEnforcerBossPrefab, 60f, 2.40f, 1.18f,
                "BLOOD CRUCIBLE — SURVIVE 60s OR DEFEAT CULT ENFORCER (NO HEALING PILLS!)");
            return true;
        }

        private void LaunchBossTrial(TrialMode mode, GameObject bossPrefab, float timeLimitSec, float hpFactor, float atkFactor, string bannerMsg)
        {
            ClearAllEnemies();
            CurrentTrialMode = mode;
            TrialTimeRemainingSec = timeLimitSec;
            _trialTotalDurationLimit = timeLimitSec;
            hero.ResetForTrial(heroTrialSpawn);

            var go = Instantiate(bossPrefab, bossTrialSpawn, Quaternion.identity);
            go.SetActive(true);
            ActiveBoss = go.GetComponent<EnemyController>();

            var heroStats = hero.GetEffectiveStats();
            _trialBossMaxHp = heroStats.maxHp * hpFactor;
            ActiveBoss.Initialize(hero, _trialBossMaxHp, heroStats.attack * atkFactor);
            ActiveBoss.OnDied += OnBossDefeated;
            ActiveEnemies.Add(ActiveBoss);

            MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxBreakthroughGong, 0.85f);
            OnBannerEvent?.Invoke(bannerMsg);
        }

        private void OnBossDefeated(EnemyController boss)
        {
            if (!IsTrialActive) return;
            verticalState?.RecordEnemyDefeated(boss.archetype);
            EndTrial(true);
        }

        private void HandleHeroDefeated()
        {
            if (IsTrialActive) EndTrial(false);
            else hero.ResetForTrial(Vector3.zero);
        }

        private void EndTrial(bool victory)
        {
            TrialMode finished = CurrentTrialMode;
            float elapsed = Mathf.Max(0.5f, _trialTotalDurationLimit - TrialTimeRemainingSec);
            CurrentTrialMode = TrialMode.None;
            ClearAllEnemies();

            // Custom M4 Organization Entry Trial / Escape Gauntlet callback path
            if (_customTrialCallback != null)
            {
                var cb = _customTrialCallback;
                _customTrialCallback = null;
                if (!victory) hero.ResetForTrial(Vector3.zero);
                cb.Invoke(victory);
                StartCoroutine(ResumeFarmingSoon());
                return;
            }

            // M3 Server-Authoritative Anti-Cheat Combat Summary Verification!
            bool verifiedByBackend = true;
            if (MurimBackendClient.Instance != null && hero != null)
            {
                var summary = new CombatSummaryDto
                {
                    trialMode = finished.ToString(),
                    victory = victory,
                    elapsedSec = elapsed,
                    totalDamageDealt = hero.TelemetryDamageDealt,
                    bossMaxHp = _trialBossMaxHp,
                    skillCasts = hero.TelemetrySkillCasts,
                    perfectParries = hero.TelemetryPerfectParries,
                    perfectDodges = hero.TelemetryPerfectDodges,
                    healingPillsUsed = hero.TelemetryHealingPillsUsed,
                    clientReportedCp = hero.GetEffectiveStats().ComputeCombatPower(),
                    sessionNonce = Guid.NewGuid().ToString("N").Substring(0, 8)
                };
                var check = MurimBackendClient.Instance.ValidateCombatSummary(summary, hero.GetEffectiveStats());
                verifiedByBackend = check.verified;
            }

            if (victory && verifiedByBackend)
            {
                if (finished == TrialMode.BreakthroughGatekeeper)
                {
                    cultivation?.CompleteMajorBreakthroughVictory();
                    OnBannerEvent?.Invoke("VERIFIED BREAKTHROUGH! Third-Rate Warrior Awakened!");
                }
                else if (finished == TrialMode.OrthodoxBanditChief)
                {
                    MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxBountyComplete, 0.95f);
                    OnBannerEvent?.Invoke("VERIFIED! BANDIT CHIEF DEFEATED — Open ORG tab to swear Orthodox Oath!");
                }
                else if (finished == TrialMode.CultBloodCrucible)
                {
                    if (verticalState != null && !verticalState.bloodCrucibleCleared)
                        verticalState.RecordBloodCrucibleSurvived();
                    MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxBountyComplete, 0.95f);
                    OnBannerEvent?.Invoke("VERIFIED! BLOOD CRUCIBLE CLEARED — Open ORG tab to swear Cult Oath!");
                }
            }
            else if (victory && !verifiedByBackend)
            {
                OnBannerEvent?.Invoke("ANTI-CHEAT REJECTED TRIAL SUMMARY — Progression withheld (see MENU -> Ledger/Audit).");
                hero.ResetForTrial(Vector3.zero);
            }
            else
            {
                if (finished == TrialMode.BreakthroughGatekeeper)
                {
                    cultivation?.HandleBreakthroughTrialDefeat();
                    OnBannerEvent?.Invoke("Breakthrough Trial Failed — Stored Qi 100% Preserved!");
                }
                else
                {
                    OnBannerEvent?.Invoke("Faction Trial Failed — Regroup, strengthen your gear/meridians, and retry!");
                }
                hero.ResetForTrial(Vector3.zero);
            }

            OnTrialEnded?.Invoke(victory && verifiedByBackend);
            StartCoroutine(ResumeFarmingSoon());
        }

        private IEnumerator ResumeFarmingSoon()
        {
            yield return new WaitForSeconds(2.0f);
            if (!IsTrialActive) SpawnRoutineWaveEnemies(2);
        }

        private void ClearAllEnemies()
        {
            foreach (var e in ActiveEnemies)
                if (e != null) Destroy(e.gameObject);
            ActiveEnemies.Clear();
            ActiveBoss = null;
        }

        private IEnumerator DespawnAfterDelay(EnemyController enemy, float delay)
        {
            yield return new WaitForSeconds(delay);
            ActiveEnemies.Remove(enemy);
            if (enemy != null) Destroy(enemy.gameObject);
        }
    }
}
