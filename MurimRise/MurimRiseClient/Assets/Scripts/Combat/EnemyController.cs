using System;
using System.Collections;
using MurimRise.Data;
using MurimRise.Organizations;
using UnityEngine;

namespace MurimRise.Combat
{
    /// <summary>
    /// Supports all M2 enemy archetypes:
    /// - 3 Quiet Village Enemies: Bandit Scout (melee), Shadow-Poison Knife-Thrower (ranged projectile!), Iron-Fist Highway Bruiser (telegraphed slam!)
    /// - 3 Trial Bosses: Village Gatekeeper Elder (Breakthrough), Quiet Village Bandit Chief (Orthodox Letter of Merit), Cult Enforcer (Blood Crucible!)
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        [Header("Identity & Archetype")]
        public string enemyName = "Quiet Village Bandit";
        public EnemyArchetype archetype = EnemyArchetype.BanditScout;
        public bool isBreakthroughBoss = false;
        public bool isRangedThrower = false;
        public bool usesMiniTelegraphSlam = false;
        public float maxHp = 260f;
        public float attack = 24f;
        public float defense = 14f;
        public float moveSpeed = 2.4f;
        public float attackRange = 2.0f;
        public float maxGuardGauge = 100f;

        [Header("Rewards (Routine Farming)")]
        public double rewardQi = 45.0;
        public long rewardSilver = 65;

        [Header("Visual Rig")]
        public CharacterVisualRig visualRig;

        public float CurrentHp { get; private set; }
        public float CurrentGuard { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsGuardBroken => _guardBreakStunTimer > 0f;
        public bool IsExposed => _exposedTimer > 0f;
        public bool IsInCastWindow => _isExecutingTelegraph;
        public bool IsInInterruptWindow => _isInInterruptWindow;

        public event Action<EnemyController> OnDied;

        private HeroController _hero;
        private float _attackCooldown = 1.4f;
        private float _guardBreakStunTimer;
        private bool _isExecutingTelegraph;
        private bool _isInInterruptWindow;
        private GameObject _activeTelegraphRing;
        private int _bossAttackPattern;

        // M0 md + M4 Organization Status Effects (Exposed +30%, Poison stacks, Bleed, Soul Rot Curse, Slow, Def/Atk shred, Stun)
        private float _exposedTimer;
        private int _poisonStacks;
        private float _poisonTimer;
        private float _poisonAtkSource;
        private float _bleedTimer;
        private float _bleedDps;
        private float _soulRotTimer;
        private float _slowTimer;
        private float _slowPercent;
        private float _defShredTimer;
        private float _defShredPercent;
        private float _atkDownTimer;
        private float _stunTimer;
        private float _dotTickAccum;

        public float EffectiveDefense => defense * (1f - (_defShredTimer > 0f ? _defShredPercent : 0f));
        public float EffectiveAttack => attack * (1f - (_atkDownTimer > 0f ? 0.20f : 0f));

        public void ApplyExposed(float duration = 2.5f)
        {
            _exposedTimer = Mathf.Max(_exposedTimer, duration);
            MurimVfxAndAudioManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, "EXPOSED +30%!", new Color(1f, 0.78f, 0.26f), 30);
        }

        public bool InterruptCast()
        {
            if (_isExecutingTelegraph || _isInInterruptWindow)
            {
                StopAllCoroutines();
                _isExecutingTelegraph = false;
                _isInInterruptWindow = false;
                if (_activeTelegraphRing != null)
                {
                    Destroy(_activeTelegraphRing);
                    _activeTelegraphRing = null;
                }
                visualRig?.StopCastFlash();
                ApplyExposed(2.5f);
                visualRig?.PlayState("Hit");
                _attackCooldown = 1.8f;
                return true;
            }
            return false;
        }

        public void ApplyPoison(int stacks, float sourceAtk, float dur = 4f)
        {
            _poisonStacks = Mathf.Min(5, _poisonStacks + stacks);
            _poisonAtkSource = sourceAtk;
            _poisonTimer = dur;
        }

        public void ApplyBleed(float dps, float dur = 4f) { _bleedDps = dps; _bleedTimer = dur; }
        public void ApplySoulRotCurse(float dur = 6f) { _soulRotTimer = Mathf.Max(_soulRotTimer, dur); }
        public void ApplySlow(float pct, float dur) { _slowPercent = pct; _slowTimer = Mathf.Max(_slowTimer, dur); }
        public void ApplyDefenseShred(float pct, float dur) { _defShredPercent = pct; _defShredTimer = Mathf.Max(_defShredTimer, dur); }
        public void ApplyAttackDown(float dur) { _atkDownTimer = Mathf.Max(_atkDownTimer, dur); }
        public void ApplyStun(float dur) { if (!isBreakthroughBoss) _stunTimer = Mathf.Max(_stunTimer, dur); }

        public void Initialize(HeroController hero, float hpOverride = -1f, float atkOverride = -1f)
        {
            _hero = hero;
            if (hpOverride > 0f) maxHp = hpOverride;
            if (atkOverride > 0f) attack = atkOverride;
            CurrentHp = maxHp;
            CurrentGuard = maxGuardGauge;
            IsDead = false;
            _isExecutingTelegraph = false;
            _guardBreakStunTimer = 0f;
            _attackCooldown = isBreakthroughBoss ? 1.5f : UnityEngine.Random.Range(0.9f, 1.7f);
            visualRig?.PlayState("Idle");
        }

        private void Update()
        {
            if (IsDead || _hero == null) return;

            float dt = Time.deltaTime;
            _exposedTimer = Mathf.Max(0f, _exposedTimer - dt);
            _soulRotTimer = Mathf.Max(0f, _soulRotTimer - dt);
            _slowTimer = Mathf.Max(0f, _slowTimer - dt);
            _defShredTimer = Mathf.Max(0f, _defShredTimer - dt);
            _atkDownTimer = Mathf.Max(0f, _atkDownTimer - dt);
            _stunTimer = Mathf.Max(0f, _stunTimer - dt);

            // Process Tang Poison & Blood Bleed DoTs (boosted +10% by Nether Soul Rot!)
            _dotTickAccum += dt;
            if (_dotTickAccum >= 1.0f)
            {
                _dotTickAccum -= 1.0f;
                float dotMult = _soulRotTimer > 0f ? 1.10f : 1.0f;
                if (_poisonTimer > 0f && _poisonStacks > 0)
                {
                    _poisonTimer -= 1.0f;
                    int pd = Mathf.Max(1, Mathf.RoundToInt(_poisonAtkSource * 0.03f * _poisonStacks * dotMult));
                    TakeDamage(pd, 0f, false);
                }
                if (_bleedTimer > 0f)
                {
                    _bleedTimer -= 1.0f;
                    int bd = Mathf.Max(1, Mathf.RoundToInt(_bleedDps * dotMult));
                    TakeDamage(bd, 0f, false);
                }
            }

            if (_guardBreakStunTimer > 0f || _stunTimer > 0f)
            {
                _guardBreakStunTimer = Mathf.Max(0f, _guardBreakStunTimer - dt);
                if (_guardBreakStunTimer <= 0f) CurrentGuard = maxGuardGauge;
                return;
            }

            if (_isExecutingTelegraph) return;

            _attackCooldown = Mathf.Max(0f, _attackCooldown - dt);

            Vector3 toHero = _hero.transform.position - transform.position;
            toHero.y = 0f;
            float dist = toHero.magnitude;
            if (Mathf.Abs(toHero.x) > 0.08f) visualRig?.SetFacing(toHero.x > 0f);

            if (dist > attackRange)
            {
                Vector3 dir = toHero.normalized;
                float curSpeed = moveSpeed * (1f - (_slowTimer > 0f ? _slowPercent : 0f));
                transform.position += dir * (curSpeed * dt);
                visualRig?.PlayState("Run");
            }
            else if (isRangedThrower && dist < 2.2f)
            {
                // Nimble Knife-Thrower kites slightly back if hero closes in
                Vector3 away = -toHero.normalized;
                Vector3 p = transform.position + away * (moveSpeed * 0.65f * dt);
                p.x = Mathf.Clamp(p.x, -5.2f, 5.2f);
                p.z = Mathf.Clamp(p.z, -3.0f, 3.0f);
                transform.position = p;
                visualRig?.PlayState("Run");
                if (_attackCooldown <= 0f) StartCoroutine(ExecuteRangedKnifeThrow());
            }
            else
            {
                visualRig?.PlayState("Idle");
                if (_attackCooldown <= 0f)
                {
                    if (isBreakthroughBoss)
                        StartCoroutine(ExecuteBossTelegraphedAttack());
                    else if (isRangedThrower)
                        StartCoroutine(ExecuteRangedKnifeThrow());
                    else if (usesMiniTelegraphSlam)
                        StartCoroutine(ExecuteBruiserSlam());
                    else
                        StartCoroutine(ExecuteBanditChop());
                }
            }
        }

        private IEnumerator ExecuteBanditChop()
        {
            _isExecutingTelegraph = true;
            _attackCooldown = 1.95f;
            visualRig?.PlayState("Attack");
            yield return new WaitForSeconds(0.32f);

            if (!IsDead && _hero != null && Vector3.Distance(transform.position, _hero.transform.position) <= attackRange + 0.65f)
            {
                _hero.ReceiveIncomingAttack(this, attack, false);
            }
            yield return new WaitForSeconds(0.28f);
            _isExecutingTelegraph = false;
        }

        private IEnumerator ExecuteRangedKnifeThrow()
        {
            _isExecutingTelegraph = true;
            _attackCooldown = 2.25f;
            visualRig?.PlayState("Attack");
            yield return new WaitForSeconds(0.26f);

            if (!IsDead && _hero != null)
            {
                Vector3 dir = (_hero.transform.position - transform.position);
                dir.y = 0f;
                MurimVfxAndAudioManager.Instance?.SpawnThrowingKnife(this, _hero, transform.position, dir.normalized, 7.2f, attack * 0.92f);
            }
            yield return new WaitForSeconds(0.30f);
            _isExecutingTelegraph = false;
        }

        private IEnumerator ExecuteBruiserSlam()
        {
            _isExecutingTelegraph = true;
            _attackCooldown = 2.65f;
            Vector3 targetPos = _hero.transform.position;
            visualRig?.PlayState("Attack");
            var ring = MurimVfxAndAudioManager.Instance?.SpawnTelegraphCircle(targetPos, 1.75f, 0.85f);

            float elapsed = 0f;
            while (elapsed < 0.85f)
            {
                if (IsDead) { if (ring != null) Destroy(ring); _isExecutingTelegraph = false; yield break; }
                elapsed += Time.deltaTime;
                yield return null;
            }

            MurimVfxAndAudioManager.Instance?.SpawnSlashVfx(targetPos, visualRig == null || visualRig.FacingRight, new Color(0.95f, 0.62f, 0.28f, 1f), 1.65f, false);
            if (_hero != null && Vector3.Distance(new Vector3(_hero.transform.position.x, 0f, _hero.transform.position.z), new Vector3(targetPos.x, 0f, targetPos.z)) <= 1.75f)
            {
                _hero.ReceiveIncomingAttack(this, attack * 1.35f, true);
            }
            yield return new WaitForSeconds(0.32f);
            _isExecutingTelegraph = false;
        }

        private IEnumerator ExecuteBossTelegraphedAttack()
        {
            _isExecutingTelegraph = true;
            _bossAttackPattern++;
            bool heavySlam = (_bossAttackPattern % 2 == 0);
            bool isInterruptibleCast = !heavySlam;

            bool isCultEnforcer = archetype == EnemyArchetype.BossCultEnforcer;
            // Exact M1 Section 4C timings: 1.2s red ground slam telegraph, 0.8s bright crimson interrupt window
            float telegraphSec = heavySlam ? (isCultEnforcer ? 1.05f : 1.20f) : 0.80f;
            float aoeRadius = heavySlam ? 2.65f : 2.35f;
            Vector3 strikeCenter = heavySlam ? _hero.transform.position : transform.position + (_hero.transform.position - transform.position).normalized * 1.15f;

            string callout = isInterruptibleCast
                ? "CRIMSON CAST! INTERRUPT!"
                : (archetype == EnemyArchetype.BossBanditChief
                    ? "EXECUTION SLAM! DODGE!"
                    : (isCultEnforcer ? "BLOOD CRUCIBLE NOVA!" : "HEAVY SLAM! DODGE!"));

            visualRig?.PlayState("Attack");
            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, callout, new Color(1f, 0.24f, 0.24f), 28);
            _activeTelegraphRing = vfx?.SpawnTelegraphCircle(strikeCenter, aoeRadius, telegraphSec);

            if (isInterruptibleCast)
            {
                _isInInterruptWindow = true;
                visualRig?.TriggerCrimsonCastFlash(telegraphSec);
            }

            float elapsed = 0f;
            while (elapsed < telegraphSec)
            {
                if (IsDead || IsGuardBroken)
                {
                    if (_activeTelegraphRing != null) { Destroy(_activeTelegraphRing); _activeTelegraphRing = null; }
                    visualRig?.StopCastFlash();
                    _isInInterruptWindow = false;
                    _isExecutingTelegraph = false;
                    yield break;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            _isInInterruptWindow = false;
            _activeTelegraphRing = null;
            visualRig?.StopCastFlash();

            Color bossVfxCol = isCultEnforcer ? new Color(0.92f, 0.12f, 0.22f, 1f) : new Color(0.96f, 0.32f, 0.26f, 1f);
            vfx?.PlaySfx(vfx.sfxSwordSlash, 0.95f, 0.04f);
            vfx?.SpawnSlashVfx(strikeCenter, visualRig == null || visualRig.FacingRight, bossVfxCol, heavySlam ? 2.45f : 1.95f, true);

            if (_hero != null)
            {
                float distToImpact = Vector3.Distance(new Vector3(_hero.transform.position.x, 0f, _hero.transform.position.z), new Vector3(strikeCenter.x, 0f, strikeCenter.z));
                if (distToImpact <= aoeRadius)
                {
                    if (heavySlam)
                    {
                        // Exact M0/M1 rule: Facetanking the 1.2s Heavy Slam on Auto-Move deals 40% Max HP!
                        _hero.ReceiveBossTelegraphSlam(this, 0.40f);
                    }
                    else
                    {
                        _hero.ReceiveIncomingAttack(this, attack * 1.45f, true);
                    }
                }
            }

            _attackCooldown = heavySlam ? 2.2f : 1.75f;
            yield return new WaitForSeconds(0.32f);
            _isExecutingTelegraph = false;
        }

        public void TakeDamage(int damage, float guardDamage, bool isCrit)
        {
            if (IsDead) return;
            float dmgMult = 1f;
            if (IsGuardBroken) dmgMult *= 1.25f;
            if (IsExposed) dmgMult *= 1.30f; // Exact M0 md: Exposed applies +30% damage taken for 2.5s!
            float finalDmg = damage * dmgMult;
            CurrentHp = Mathf.Max(0f, CurrentHp - finalDmg);
            visualRig?.TriggerHitFlash(0.11f);

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(vfx.sfxHitImpact, isCrit ? 0.9f : 0.65f);
            Color numColor = isCrit ? new Color(1f, 0.84f, 0.30f) : Color.white;
            vfx?.SpawnFloatingText(transform.position, (isCrit ? "CRIT " : "") + Mathf.RoundToInt(finalDmg), numColor, isCrit ? 34 : 26);

            if (isBreakthroughBoss && !IsGuardBroken && guardDamage > 0f)
            {
                CurrentGuard = Mathf.Max(0f, CurrentGuard - guardDamage);
                if (CurrentGuard <= 0f)
                {
                    _guardBreakStunTimer = 2.6f;
                    ApplyExposed(2.5f);
                    visualRig?.PlayState("Hit");
                    vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, "GUARD BROKEN!", new Color(1f, 0.64f, 0.22f), 34);
                    OrganizationManager.Instance?.NotifyTrialBossGuardBroken();
                }
            }

            if (CurrentHp <= 0f)
            {
                IsDead = true;
                visualRig?.PlayState("Hit");
                OnDied?.Invoke(this);
            }
        }
    }
}
