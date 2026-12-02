using System;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.Organizations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MurimRise.Combat
{
    /// <summary>
    /// Seamless Hybrid 2.5D Hero Controller:
    /// - Auto-Everything ON by default
    /// - Touch-and-drag Floating Joystick immediately overrides Auto-Move, resuming Auto-Move 1.5s after release
    /// - Independent Auto-Move, Auto-Skills, and 1x/2x/3x Speed toggles; Auto-Basic Attack active in weapon range
    /// - Manual Skill Bonus (15-25%): Perfect Dodge i-frames (+18% counter buff) & Timed Parry (+1.45x counter + guard shatter)
    /// </summary>
    public class HeroController : MonoBehaviour
    {
        [Header("References")]
        public CultivationManager cultivation;
        public MurimVerticalSliceState verticalState;
        public CharacterVisualRig visualRig;
        public ArenaEncounterManager encounterManager;

        [Header("Arena Bounds")]
        public Vector2 arenaMinXZ = new Vector2(-5.4f, -3.2f);
        public Vector2 arenaMaxXZ = new Vector2(5.4f, 3.2f);

        [Header("Hybrid Control Toggles (Master Plan Section 06)")]
        public bool autoMoveEnabled = true;
        public bool autoSkillsEnabled = true;
        public float floatingJoystickResumeDelaySec = 1.5f;
        public int speedIndex = 0; // 0 = 1x, 1 = 2x, 2 = 3x
        private readonly float[] _speedMultipliers = { 1f, 2f, 3f };

        [Header("Live Combat State")]
        public float currentHp;
        public float maxHp;
        public float currentCombatQi = 100f;
        public float maxCombatQi = 100f;

        // Cooldowns for Active Actions (Skill 1 [6-7s], Signature Skill 2 [15-18s], Dash, Timed Parry)
        public float slashCooldownRemaining { get; private set; }
        public float skill2CooldownRemaining { get; private set; }
        public float dashCooldownRemaining { get; private set; }
        public float parryCooldownRemaining { get; private set; }

        public const float SlashCooldownMax = 6.0f;
        public const float Skill2CooldownMax = 16.0f;
        public const float DashCooldownMax = 6.0f;
        public const float ParryCooldownMax = 4.5f;

        // M4 Active Organization Passive & Buff States
        private int _basicHitCounter;
        private bool _inZhugeFormationBuff;
        private float _mountHuaSpeedBuffTimer;
        private float _shaolinShieldAmount;
        private float _shaolinShieldTimer;
        private float _shadowStealthTimer;
        private bool _shadowGuaranteedCrit;
        private float _wudangParryShieldTimer;

        public void SetInZhugeFormationBuff(bool inside) => _inZhugeFormationBuff = inside;
        public float ActiveSkill1MaxCd => OrganizationManager.Instance?.CurrentKit != null ? OrganizationManager.Instance.CurrentKit.skill1Cd : SlashCooldownMax;
        public float ActiveSkill2MaxCd => OrganizationManager.Instance?.CurrentKit != null ? OrganizationManager.Instance.CurrentKit.skill2Cd : Skill2CooldownMax;

        private Vector2 _joystickInput;
        private bool _joystickActive;
        private float _manualOverrideTimer;
        private float _basicAttackCooldown;
        private float _actionLockTimer;
        private float _dodgeIFrameTimer;
        private float _parryActiveTimer;
        private float _perfectDodgeBuffTimer;

        public bool IsManualMoveOverrideActive => _joystickActive || _manualOverrideTimer > 0f;
        public bool IsInvulnerable => _dodgeIFrameTimer > 0f;
        public bool IsParrying => _parryActiveTimer > 0f;
        public float CurrentSpeedMultiplier => _speedMultipliers[Mathf.Clamp(speedIndex, 0, _speedMultipliers.Length - 1)];

        // Real-time Trial Telemetry for M3 Anti-Cheat Combat Summary Verification
        public float TelemetryDamageDealt { get; private set; }
        public int TelemetrySkillCasts { get; private set; }
        public int TelemetryPerfectParries { get; private set; }
        public int TelemetryPerfectDodges { get; private set; }
        public int TelemetryHealingPillsUsed { get; private set; }

        public event Action OnHeroDefeated;

        private void Start()
        {
            RefreshStatsFromCultivation(true);
            if (cultivation != null)
            {
                cultivation.OnStateChanged += () => RefreshStatsFromCultivation(false);
                cultivation.OnMajorBreakthroughSucceeded += OnBreakthroughVfxUpgrade;
            }
            if (verticalState != null)
            {
                verticalState.OnVerticalSliceChanged += () => RefreshStatsFromCultivation(false);
                verticalState.OnFactionJoined += _ => RefreshStatsFromCultivation(true);
            }
        }

        public CombatStats GetEffectiveStats()
        {
            var stats = cultivation != null ? cultivation.GetCurrentStats() : new CombatStats();
            if (verticalState != null)
            {
                stats.maxHp += verticalState.GetTotalBonusHp();
                stats.attack += verticalState.GetTotalBonusAttack();
            }
            // Apply Active Organization Passive Stat Modifiers (Exact M0 md Section 4!)
            var org = OrganizationManager.Instance != null ? OrganizationManager.Instance.currentOrg : OrganizationId.None;
            if (org == OrganizationId.Shaolin) { stats.maxHp *= 1.15f; stats.defense *= 1.10f; } // Vajra Body: +15% HP, +10% DEF
            else if (org == OrganizationId.Beggars) { stats.moveSpeed *= 1.15f; stats.evasion += 8f; } // Vagabond Step
            else if (org == OrganizationId.Shadow) { stats.critRate += 10f; } // Phantom Step: +10% Crit Rate
            else if (org == OrganizationId.Asura) { stats.attack *= 1.12f; } // Relentless Might: +12% Heavy Weapon DMG
            else if (org == OrganizationId.Blood && maxHp > 1f)
            {
                float missingRatio = Mathf.Clamp01(1f - (currentHp / maxHp));
                stats.attack *= 1f + (missingRatio * 0.20f); // Bloodlust: up to +20% ATK as HP drops
            }
            if (_inZhugeFormationBuff) stats.attack *= 1.20f; // Eight Trigrams Array: +20% ATK inside
            if (_mountHuaSpeedBuffTimer > 0f) stats.moveSpeed *= 1.20f;
            return stats;
        }

        public bool TryUseHealingPill()
        {
            if (encounterManager != null && encounterManager.IsHealingLocked)
            {
                MurimVfxAndAudioManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.4f, "NO PILLS IN BLOOD CRUCIBLE!", new Color(0.98f, 0.24f, 0.30f), 28);
                return false;
            }
            if (verticalState == null || verticalState.healingPills <= 0 || currentHp >= maxHp - 1f) return false;

            verticalState.healingPills--;
            TelemetryHealingPillsUsed++;
            float heal = maxHp * 0.40f;
            currentHp = Mathf.Min(maxHp, currentHp + heal);
            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(vfx.sfxHealPill, 0.85f);
            vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.3f, $"+{Mathf.RoundToInt(heal)} HP", new Color(0.40f, 0.94f, 0.62f), 28);
            return true;
        }

        public void RefreshStatsFromCultivation(bool refillHp)
        {
            var stats = GetEffectiveStats();
            maxHp = stats.maxHp;
            maxCombatQi = stats.internalEnergy;
            if (refillHp || currentHp <= 0f) currentHp = maxHp;
            else currentHp = Mathf.Min(currentHp, maxHp);

            // Realm + Faction Visual Aura!
            int vfxTier = cultivation != null && cultivation.CurrentRealm != null ? cultivation.CurrentRealm.vfxTier : 0;
            FactionId fac = verticalState != null ? verticalState.currentFaction : FactionId.Unaffiliated;
            if (visualRig != null)
            {
                if (fac == FactionId.HeavenlyDemonCult)
                    visualRig.SetRealmAura(new Color(0.92f, 0.18f, 0.26f, 0.44f), true);
                else if (fac == FactionId.OrthodoxAlliance)
                    visualRig.SetRealmAura(new Color(0.32f, 0.88f, 0.72f, 0.42f), true);
                else if (vfxTier >= 1)
                    visualRig.SetRealmAura(new Color(0.45f, 0.88f, 0.78f, 0.35f), true);
                else
                    visualRig.SetRealmAura(new Color(0.80f, 0.64f, 0.36f, 0.0f), false);
            }
        }

        private void OnBreakthroughVfxUpgrade(RealmData newRealm)
        {
            RefreshStatsFromCultivation(true);
            MurimVfxAndAudioManager.Instance?.SpawnBreakthroughBurst(transform.position, new Color(0.48f, 0.94f, 0.82f, 1f));
        }

        public void SetFloatingJoystickInput(Vector2 input, bool isHeld)
        {
            _joystickInput = input;
            _joystickActive = isHeld;
            if (isHeld)
            {
                _manualOverrideTimer = floatingJoystickResumeDelaySec;
            }
        }

        public void ToggleAutoMove() => autoMoveEnabled = !autoMoveEnabled;
        public void ToggleAutoSkills() => autoSkillsEnabled = !autoSkillsEnabled;

        public void CycleBattleSpeed()
        {
            speedIndex = (speedIndex + 1) % _speedMultipliers.Length;
            Time.timeScale = CurrentSpeedMultiplier;
        }

        public void ResetForTrial(Vector3 spawnPos)
        {
            transform.position = spawnPos;
            RefreshStatsFromCultivation(true);
            currentCombatQi = maxCombatQi;
            slashCooldownRemaining = 0f;
            skill2CooldownRemaining = 0f;
            dashCooldownRemaining = 0f;
            parryCooldownRemaining = 0f;
            _dodgeIFrameTimer = 0f;
            _parryActiveTimer = 0f;
            _actionLockTimer = 0f;
            TelemetryDamageDealt = 0f;
            TelemetrySkillCasts = 0;
            TelemetryPerfectParries = 0;
            TelemetryPerfectDodges = 0;
            TelemetryHealingPillsUsed = 0;
            visualRig?.PlayState("Idle");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            var org = OrganizationManager.Instance != null ? OrganizationManager.Instance.currentOrg : OrganizationId.None;
            float hasteMult = org == OrganizationId.Zhuge ? 1.10f : 1.0f; // Tactician's Eye: +10% Skill Haste!

            slashCooldownRemaining = Mathf.Max(0f, slashCooldownRemaining - dt * hasteMult);
            skill2CooldownRemaining = Mathf.Max(0f, skill2CooldownRemaining - dt * hasteMult);
            dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - dt * hasteMult);
            parryCooldownRemaining = Mathf.Max(0f, parryCooldownRemaining - dt * hasteMult);
            _basicAttackCooldown = Mathf.Max(0f, _basicAttackCooldown - dt * (org == OrganizationId.MountHua ? 1.12f : 1f));
            _actionLockTimer = Mathf.Max(0f, _actionLockTimer - dt);
            _dodgeIFrameTimer = Mathf.Max(0f, _dodgeIFrameTimer - dt);
            _parryActiveTimer = Mathf.Max(0f, _parryActiveTimer - dt);
            _perfectDodgeBuffTimer = Mathf.Max(0f, _perfectDodgeBuffTimer - dt);
            _mountHuaSpeedBuffTimer = Mathf.Max(0f, _mountHuaSpeedBuffTimer - dt);
            _shaolinShieldTimer = Mathf.Max(0f, _shaolinShieldTimer - dt);
            if (_shaolinShieldTimer <= 0f) _shaolinShieldAmount = 0f;
            _shadowStealthTimer = Mathf.Max(0f, _shadowStealthTimer - dt);
            _wudangParryShieldTimer = Mathf.Max(0f, _wudangParryShieldTimer - dt);

            float qiRegen = org == OrganizationId.Wudang ? 13.2f : 12.0f; // Taiji Flow: +10% Qi regen!
            currentCombatQi = Mathf.Min(maxCombatQi, currentCombatQi + qiRegen * dt);

            // PC Editor convenience controls alongside touch floating joystick
            PollKeyboardShortcuts();

            if (!_joystickActive && _manualOverrideTimer > 0f)
                _manualOverrideTimer = Mathf.Max(0f, _manualOverrideTimer - dt);

            // Passive out-of-trial regen so Quiet Village idle farming stays smooth
            if (encounterManager != null && !encounterManager.IsTrialActive && currentHp < maxHp)
                currentHp = Mathf.Min(maxHp, currentHp + maxHp * 0.04f * dt);

            EnemyController target = encounterManager != null ? encounterManager.GetClosestActiveEnemy(transform.position) : null;

            // Movement: Manual Floating Joystick ALWAYS overrides Auto-Move immediately
            Vector3 moveDir = Vector3.zero;
            if (_joystickActive && _joystickInput.sqrMagnitude > 0.02f)
            {
                moveDir = new Vector3(_joystickInput.x, 0f, _joystickInput.y).normalized;
            }
            else if (autoMoveEnabled && !IsManualMoveOverrideActive && target != null && _actionLockTimer <= 0f)
            {
                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude > 1.85f)
                {
                    moveDir = toTarget.normalized;
                }
            }

            if (moveDir.sqrMagnitude > 0.01f && _actionLockTimer <= 0f)
            {
                float speed = (cultivation != null ? cultivation.GetCurrentStats().moveSpeed : 3.8f);
                Vector3 nextPos = transform.position + moveDir * (speed * dt);
                nextPos.x = Mathf.Clamp(nextPos.x, arenaMinXZ.x, arenaMaxXZ.x);
                nextPos.z = Mathf.Clamp(nextPos.z, arenaMinXZ.y, arenaMaxXZ.y);
                transform.position = nextPos;
                if (Mathf.Abs(moveDir.x) > 0.05f) visualRig?.SetFacing(moveDir.x > 0f);
                visualRig?.PlayState("Run");
            }
            else if (_actionLockTimer <= 0f)
            {
                if (target != null)
                {
                    float dx = target.transform.position.x - transform.position.x;
                    if (Mathf.Abs(dx) > 0.1f) visualRig?.SetFacing(dx > 0f);
                }
                visualRig?.PlayState("Idle");
            }

            // Combat: Auto-Basic Attack active whenever in weapon range; Auto-Skills casts off cooldown
            if (target != null && _actionLockTimer <= 0f)
            {
                float dist = Vector3.Distance(transform.position, target.transform.position);
                if (autoSkillsEnabled && skill2CooldownRemaining <= 0f && dist <= 4.0f && currentCombatQi >= 28f && OrganizationManager.Instance != null && OrganizationManager.Instance.currentOrg != OrganizationId.None)
                {
                    CastSignatureSkill2(false);
                }
                else if (autoSkillsEnabled && slashCooldownRemaining <= 0f && dist <= 3.6f && currentCombatQi >= 15f)
                {
                    CastSkillSlash(false);
                }
                else if (dist <= 2.35f && _basicAttackCooldown <= 0f)
                {
                    PerformBasicAttack(target);
                }
            }
        }

        private void PollKeyboardShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 kbMove = Vector2.zero;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbMove.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbMove.x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbMove.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbMove.y -= 1f;

            if (kbMove.sqrMagnitude > 0.01f)
            {
                _joystickInput = kbMove.normalized;
                _joystickActive = true;
                _manualOverrideTimer = floatingJoystickResumeDelaySec;
            }
            else if (_joystickActive && (Mouse.current == null || !Mouse.current.leftButton.isPressed))
            {
                _joystickActive = false;
                _joystickInput = Vector2.zero;
            }

            if (kb.digit1Key.wasPressedThisFrame) CastSkillSlash(true);
            if (kb.digit2Key.wasPressedThisFrame) CastSignatureSkill2(true);
            if (kb.digit3Key.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) CastSkillDash();
            if (kb.digit4Key.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) CastTimedParry();
        }

        private void PerformBasicAttack(EnemyController target)
        {
            _basicAttackCooldown = 0.85f;
            _actionLockTimer = 0.24f;
            _basicHitCounter++;
            visualRig?.PlayState("Attack");

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(vfx.sfxSwordSlash, 0.65f);

            var kit = OrganizationManager.Instance?.CurrentKit;
            bool hasQiFlash = (cultivation != null && cultivation.CurrentRealm != null && cultivation.CurrentRealm.vfxTier >= 1) || kit != null;
            Color slashCol = kit != null ? kit.vfxPrimary : (hasQiFlash ? new Color(0.55f, 0.94f, 0.86f, 1f) : new Color(0.88f, 0.75f, 0.48f, 1f));
            vfx?.SpawnSlashVfx(transform.position, visualRig == null || visualRig.FacingRight, slashCol, 1.35f, hasQiFlash);

            // Namgung Passive (Sword Intent): Every 4th basic attack deals +40% bonus damage!
            float basicMult = (kit != null && kit.id == OrganizationId.Namgung && _basicHitCounter % 4 == 0) ? 1.40f : 1.0f;
            DealDamageToTarget(target, basicMult, false, false);
        }

        /// <summary>
        /// Skill Slot 1: Executes Unaffiliated Rough-Hewn Slash OR active Organization's exact M0 Skill 1!
        /// </summary>
        public void CastSkillSlash(bool manualCast = true)
        {
            if (slashCooldownRemaining > 0f || currentCombatQi < 15f) return;
            var orgMgr = OrganizationManager.Instance;
            var kit = orgMgr?.CurrentKit;
            slashCooldownRemaining = ActiveSkill1MaxCd;
            TelemetrySkillCasts++;
            currentCombatQi -= 15f;
            _actionLockTimer = 0.34f;
            visualRig?.PlayState("Attack");

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(vfx.sfxSwordSlash, 0.95f);

            Color slashCol = kit != null ? kit.vfxPrimary : new Color(0.96f, 0.78f, 0.40f, 1f);
            vfx?.SpawnSlashVfx(transform.position, visualRig == null || visualRig.FacingRight, slashCol, 2.05f, true);
            if (kit != null) vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.55f, kit.skill1Name.ToUpper(), kit.vfxPrimary, 26);

            float mult = kit != null ? kit.skill1Mult : 1.65f;
            float range = (kit != null && (kit.id == OrganizationId.Tang || kit.id == OrganizationId.Nether)) ? 5.2f : 3.6f;

            // Org-specific Skill 1 signature utilities (Exact M0 md Section 4!)
            if (kit != null)
            {
                if (kit.id == OrganizationId.Wudang) _wudangParryShieldTimer = 2.0f; // Circular Deflect 2s parry shield
                else if (kit.id == OrganizationId.Shadow)
                {
                    var tgt = encounterManager?.GetClosestActiveEnemy(transform.position);
                    if (tgt != null)
                    {
                        Vector3 behind = tgt.transform.position + new Vector3(tgt.visualRig != null && tgt.visualRig.FacingRight ? -1.4f : 1.4f, 0f, 0f);
                        behind.x = Mathf.Clamp(behind.x, arenaMinXZ.x, arenaMaxXZ.x);
                        transform.position = behind; // Shadow Blink: teleport behind target!
                    }
                }
            }

            if (encounterManager != null)
            {
                foreach (var enemy in encounterManager.ActiveEnemies)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    if (Vector3.Distance(transform.position, enemy.transform.position) <= range)
                    {
                        // M1 Section 4C: Manually timing Skill 1 during a boss's 0.8s crimson cast window interrupts & applies Exposed (+30% 2.5s)!
                        if (manualCast && enemy.IsInInterruptWindow && enemy.InterruptCast())
                        {
                            TelemetryPerfectParries++;
                            vfx?.PlaySfx(vfx.sfxPerfectParry, 0.95f, 0.03f);
                            vfx?.SpawnParryOrImpactSpark(enemy.transform.position, new Color(1f, 0.86f, 0.30f, 1f), 1.6f);
                        }
                        int dmg = DealDamageToTarget(enemy, mult, manualCast, false);
                        if (kit != null)
                        {
                            if (kit.id == OrganizationId.Shaolin) enemy.transform.position += (enemy.transform.position - transform.position).normalized * 1.1f; // Arhat Palm knockback
                            else if (kit.id == OrganizationId.Tang) enemy.ApplyPoison(2, GetEffectiveStats().attack, 4f); // Hidden Needle Fan +2 Poison
                            else if (kit.id == OrganizationId.Zhuge) enemy.transform.position = Vector3.MoveTowards(enemy.transform.position, transform.position, 1.4f); // Feather Fan Gust pull!
                            else if (kit.id == OrganizationId.Beggars) enemy.InterruptCast(); // Dog-Beating Sweep interrupts casts -> Exposed!
                            else if (kit.id == OrganizationId.Blood) currentHp = Mathf.Min(maxHp, currentHp + dmg * 0.25f); // Crimson Rend heals 25% of damage!
                            else if (kit.id == OrganizationId.Nether) enemy.ApplySoulRotCurse(6f); // Wraith Bolt spreads Curse!
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Skill Slot 2: Executes active Organization's exact M0 Signature Skill 2 (15-18s CD)!
        /// </summary>
        public void CastSignatureSkill2(bool manualCast = true)
        {
            var orgMgr = OrganizationManager.Instance;
            var kit = orgMgr?.CurrentKit;
            if (kit == null || skill2CooldownRemaining > 0f || currentCombatQi < 25f) return;

            skill2CooldownRemaining = kit.skill2Cd;
            TelemetrySkillCasts++;
            currentCombatQi -= 25f;
            _actionLockTimer = 0.42f;
            visualRig?.PlayState("SkillSlash");

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(orgMgr.sfxThunderSlash != null ? orgMgr.sfxThunderSlash : vfx.sfxSwordSlash, 1.0f);
            vfx?.SpawnSlashVfx(transform.position, visualRig == null || visualRig.FacingRight, kit.vfxSecondary, 2.6f, true);
            vfx?.SpawnParryOrImpactSpark(transform.position, kit.vfxPrimary, 1.8f);
            vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.65f, kit.skill2Name.ToUpper() + "!", kit.vfxSecondary, 30);

            var stats = GetEffectiveStats();

            // Persistent 2.5D Zones & Self Buffs (Exact M0 md Section 4!)
            if (kit.id == OrganizationId.MountHua) _mountHuaSpeedBuffTimer = 2.0f;
            else if (kit.id == OrganizationId.Shaolin) { _shaolinShieldAmount = maxHp * 0.25f; _shaolinShieldTimer = 5.0f; }
            else if (kit.id == OrganizationId.Shadow) _shadowStealthTimer = 2.0f; // 2s untargetable stealth!
            else if (kit.id == OrganizationId.Tang)
            {
                var tgt = encounterManager?.GetClosestActiveEnemy(transform.position);
                orgMgr.SpawnZoneVfx(GroundZoneKind.TangVenomMist, tgt != null ? tgt.transform.position : transform.position, 2.7f, 4f, stats.attack * 0.45f);
            }
            else if (kit.id == OrganizationId.Zhuge)
            {
                orgMgr.SpawnZoneVfx(GroundZoneKind.ZhugeEightTrigrams, transform.position, 3.0f, 6f, 0f);
            }
            else if (kit.id == OrganizationId.Nether)
            {
                var tgt = encounterManager?.GetClosestActiveEnemy(transform.position);
                orgMgr.SpawnZoneVfx(GroundZoneKind.NetherCorruption, tgt != null ? tgt.transform.position : transform.position, 2.8f, 5f, stats.attack * 0.60f);
            }

            if (encounterManager != null)
            {
                foreach (var enemy in encounterManager.ActiveEnemies)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    if (Vector3.Distance(transform.position, enemy.transform.position) <= 4.6f)
                    {
                        if (manualCast && enemy.IsInInterruptWindow && enemy.InterruptCast())
                        {
                            TelemetryPerfectParries++;
                            vfx?.PlaySfx(vfx.sfxPerfectParry, 0.95f, 0.03f);
                            vfx?.SpawnParryOrImpactSpark(enemy.transform.position, new Color(1f, 0.86f, 0.30f, 1f), 1.8f);
                        }
                        float mult = kit.skill2Mult;
                        if (kit.id == OrganizationId.Namgung && (enemy.IsExposed || enemy.IsGuardBroken)) mult *= 1.30f; // +30% vs staggered/Exposed!
                        DealDamageToTarget(enemy, mult, manualCast, false);

                        if (kit.id == OrganizationId.Wudang) enemy.ApplyAttackDown(5f); // -20% enemy ATK
                        else if (kit.id == OrganizationId.Beggars) enemy.ApplyDefenseShred(0.25f, 4f); // Armor Break 4s
                        else if (kit.id == OrganizationId.Blood) enemy.ApplyBleed(stats.attack * 0.30f, 4f); // 120% ATK total over 4s
                        else if (kit.id == OrganizationId.Asura) enemy.ApplyStun(2f); // Stuns non-bosses 2s
                        else if (kit.id == OrganizationId.Nether) enemy.ApplySoulRotCurse(6f);
                    }
                }
            }
        }

        public void CastSkillDash()
        {
            if (dashCooldownRemaining > 0f) return;
            dashCooldownRemaining = DashCooldownMax;
            _dodgeIFrameTimer = 0.35f; // M0 manual skill bonus: 0.35s i-frames
            _actionLockTimer = 0.22f;
            visualRig?.PlayState("Dash");

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(vfx.sfxDashWhoosh, 0.9f);

            Vector3 dir = _joystickInput.sqrMagnitude > 0.05f
                ? new Vector3(_joystickInput.x, 0f, _joystickInput.y).normalized
                : new Vector3(visualRig != null && visualRig.FacingRight ? 1f : -1f, 0f, 0f);

            Vector3 dest = transform.position + dir * 2.4f;
            dest.x = Mathf.Clamp(dest.x, arenaMinXZ.x, arenaMaxXZ.x);
            dest.z = Mathf.Clamp(dest.z, arenaMinXZ.y, arenaMaxXZ.y);
            transform.position = dest;

            vfx?.SpawnParryOrImpactSpark(transform.position, new Color(0.56f, 0.92f, 0.82f, 0.85f), 1.0f);
        }

        public void CastTimedParry()
        {
            if (parryCooldownRemaining > 0f) return;
            parryCooldownRemaining = ParryCooldownMax;
            _parryActiveTimer = 0.30f; // Crisp timed deflect window
            _actionLockTimer = 0.28f;
            visualRig?.PlayState("Parry");

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.SpawnParryOrImpactSpark(transform.position, new Color(0.95f, 0.84f, 0.52f, 0.7f), 0.95f);

            // M1 Section 4C: Tapping Parry/Interrupt during a boss's 0.8s bright crimson cast window cancels the cast & applies Exposed (+30% for 2.5s)!
            if (encounterManager != null)
            {
                foreach (var enemy in encounterManager.ActiveEnemies)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    if (enemy.IsInInterruptWindow && Vector3.Distance(transform.position, enemy.transform.position) <= 4.5f)
                    {
                        if (enemy.InterruptCast())
                        {
                            TelemetryPerfectParries++;
                            OrganizationManager.Instance?.NotifyTrialParry();
                            currentCombatQi = Mathf.Min(maxCombatQi, currentCombatQi + 20f);
                            vfx?.PlaySfx(vfx.sfxPerfectParry, 1.0f, 0.03f);
                            vfx?.SpawnParryOrImpactSpark(enemy.transform.position, new Color(1f, 0.92f, 0.55f, 1f), 1.85f);
                            vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, "INTERRUPT! EXPOSED +30%", new Color(1f, 0.86f, 0.32f), 32);
                        }
                    }
                }
            }
        }

        private int DealDamageToTarget(EnemyController target, float skillMultiplier, bool manualTimingBonus, bool isParryCounter)
        {
            if (target == null || target.IsDead) return 0;
            var stats = GetEffectiveStats();
            var org = OrganizationManager.Instance != null ? OrganizationManager.Instance.currentOrg : OrganizationId.None;

            float mult = skillMultiplier * (verticalState != null ? verticalState.GetTechniqueDamageFactor() : 1f);
            if (_perfectDodgeBuffTimer > 0f) { mult *= 1.18f; _perfectDodgeBuffTimer = 0f; }
            if (isParryCounter) mult *= 1.45f;

            float critChance = stats.critRate + (manualTimingBonus ? 12f : 0f);
            bool isCrit = UnityEngine.Random.Range(0f, 100f) < critChance || isParryCounter || _shadowGuaranteedCrit;
            _shadowGuaranteedCrit = false;

            // Exact M0 md Damage Formula: ATK * SkillMult * (1000 / (1000 + DEF_eff)) * (1 + CritDmg_if_crit)
            double raw = CultivationMath.CalculateCombatDamage(stats.attack, mult, target.EffectiveDefense, isCrit, stats.critDamage, 0.0);
            int finalDmg = Mathf.Max(1, Mathf.RoundToInt((float)raw));
            TelemetryDamageDealt += finalDmg;

            float guardDmg = isParryCounter ? 35f : (skillMultiplier > 1.2f ? 18f : 8f);
            if (org == OrganizationId.Asura) guardDmg *= 1.20f; // Relentless Might: +20% extra guard shred!

            target.TakeDamage(finalDmg, guardDmg, isCrit);

            // Active Organization On-Hit Passives!
            if (org == OrganizationId.MountHua && isCrit) slashCooldownRemaining = Mathf.Max(0f, slashCooldownRemaining - 0.5f);
            else if (org == OrganizationId.Tang) target.ApplyPoison(1, stats.attack, 4f);
            else if (org == OrganizationId.Blood) currentHp = Mathf.Min(maxHp, currentHp + finalDmg * 0.08f); // Bloodlust: +8% Lifesteal!
            return finalDmg;
        }

        /// <summary>
        /// M0/M1 Boss Heavy Telegraph Slam (1.2s red ground circle):
        /// Deals 40% of Max HP if facetanked on Auto-Move; avoided by dragging out with Floating Joystick,
        /// dashing with i-frames, or landing a Timed Parry.
        /// </summary>
        public void ReceiveBossTelegraphSlam(EnemyController attacker, float maxHpFraction = 0.40f)
        {
            var vfx = MurimVfxAndAudioManager.Instance;
            var org = OrganizationManager.Instance != null ? OrganizationManager.Instance.currentOrg : OrganizationId.None;

            if (_shadowStealthTimer > 0f) return;

            if (IsParrying || _wudangParryShieldTimer > 0f)
            {
                _parryActiveTimer = 0f;
                TelemetryPerfectParries++;
                OrganizationManager.Instance?.NotifyTrialParry();
                currentCombatQi = Mathf.Min(maxCombatQi, currentCombatQi + 20f);
                vfx?.PlaySfx(vfx.sfxPerfectParry, 1.0f, 0.03f);
                vfx?.SpawnParryOrImpactSpark(transform.position, new Color(1f, 0.92f, 0.55f, 1f), 1.85f);
                vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.4f, "PERFECT PARRY!", new Color(1f, 0.86f, 0.32f), 34);
                if (attacker != null)
                {
                    attacker.ApplyExposed(2.5f);
                    DealDamageToTarget(attacker, 1.45f, true, true);
                }
                return;
            }

            if (IsInvulnerable)
            {
                _perfectDodgeBuffTimer = 4.0f;
                TelemetryPerfectDodges++;
                if (org == OrganizationId.Shadow) _shadowGuaranteedCrit = true;
                OrganizationManager.Instance?.NotifyTrialManualEvade();
                currentCombatQi = Mathf.Min(maxCombatQi, currentCombatQi + 15f);
                vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, "PERFECT DODGE! +18%", new Color(0.42f, 0.95f, 0.82f), 30);
                return;
            }

            float dmg = Mathf.Max(1f, maxHp * Mathf.Clamp(maxHpFraction, 0.15f, 0.85f));
            if (_shaolinShieldAmount > 0f)
            {
                float absorbed = Mathf.Min(_shaolinShieldAmount, dmg);
                _shaolinShieldAmount -= absorbed;
                dmg -= absorbed;
            }

            currentHp = Mathf.Max(0f, currentHp - dmg);
            OrganizationManager.Instance?.NotifyTrialHeroDamaged(currentHp / Mathf.Max(1f, maxHp));
            visualRig?.TriggerHitFlash(0.18f);
            vfx?.PlaySfx(vfx.sfxHitImpact, 1.0f);
            vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.25f, $"-{Mathf.RoundToInt(dmg)} SLAM!", new Color(1f, 0.18f, 0.22f), 32);

            if (currentHp <= 0f)
            {
                visualRig?.PlayState("Hit");
                OnHeroDefeated?.Invoke();
            }
        }

        /// <summary>
        /// Evaluates incoming enemy or boss attacks against Timed Parry (applies Exposed +30% 2.5s!),
        /// Shadow Stealth, Shaolin Ward Shield, Wudang Reflect, and Perfect Dodge windows.
        /// </summary>
        public void ReceiveIncomingAttack(EnemyController attacker, float rawDamage, bool isTelegraphedHeavy)
        {
            var vfx = MurimVfxAndAudioManager.Instance;
            var org = OrganizationManager.Instance != null ? OrganizationManager.Instance.currentOrg : OrganizationId.None;

            if (_shadowStealthTimer > 0f) return; // Shadow Demon Hall 2s untargetable stealth!

            // 1. Timed Parry / Wudang Circular Deflect check -> interrupts & applies Exposed (+30% for 2.5s)!
            if (IsParrying || _wudangParryShieldTimer > 0f)
            {
                _parryActiveTimer = 0f;
                TelemetryPerfectParries++;
                OrganizationManager.Instance?.NotifyTrialParry();
                currentCombatQi = Mathf.Min(maxCombatQi, currentCombatQi + 20f);
                vfx?.PlaySfx(vfx.sfxPerfectParry, 1.0f, 0.03f);
                vfx?.SpawnParryOrImpactSpark(transform.position, new Color(1f, 0.92f, 0.55f, 1f), 1.8f);
                vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, "PERFECT PARRY!", new Color(1f, 0.86f, 0.32f), 34);
                if (attacker != null)
                {
                    attacker.InterruptCast();
                    attacker.ApplyExposed(2.5f);
                    DealDamageToTarget(attacker, 1.35f, true, true);
                }
                return;
            }

            // 2. Perfect Dodge i-frame check
            if (IsInvulnerable)
            {
                _perfectDodgeBuffTimer = 4.0f;
                TelemetryPerfectDodges++;
                if (org == OrganizationId.Shadow) _shadowGuaranteedCrit = true; // Phantom Step: manual dodge guarantees next Crit!
                if (isTelegraphedHeavy) OrganizationManager.Instance?.NotifyTrialManualEvade();
                currentCombatQi = Mathf.Min(maxCombatQi, currentCombatQi + 15f);
                vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, "PERFECT DODGE! +18%", new Color(0.42f, 0.95f, 0.82f), 30);
                return;
            }

            var stats = GetEffectiveStats();
            // Evasion passive check (Beggars' Sect +8% Evasion)
            if (UnityEngine.Random.Range(0f, 100f) < stats.evasion)
            {
                vfx?.SpawnFloatingText(transform.position + Vector3.up * 0.3f, "EVADE!", new Color(0.60f, 0.94f, 0.86f), 26);
                return;
            }

            // Exact M0 md Damage Formula mitigation
            float dmg = (float)CultivationMath.CalculateCombatDamage(rawDamage, 1.0, stats.defense, false, 0.0, 0.0);

            // Wudang Passive (Taiji Flow): Reflects 15% of damage taken as Qi damage!
            if (org == OrganizationId.Wudang && attacker != null && !attacker.IsDead)
                attacker.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dmg * 0.15f)), 4f, false);

            // Shaolin Golden Bell Ward Shield absorption
            if (_shaolinShieldAmount > 0f)
            {
                float absorbed = Mathf.Min(_shaolinShieldAmount, dmg);
                _shaolinShieldAmount -= absorbed;
                dmg -= absorbed;
            }

            currentHp = Mathf.Max(0f, currentHp - dmg);
            OrganizationManager.Instance?.NotifyTrialHeroDamaged(currentHp / Mathf.Max(1f, maxHp));
            visualRig?.TriggerHitFlash(0.14f);
            vfx?.PlaySfx(vfx.sfxHitImpact, 0.85f);
            vfx?.SpawnFloatingText(transform.position, "-" + Mathf.RoundToInt(dmg), new Color(0.98f, 0.32f, 0.34f), 28);

            if (currentHp <= 0f)
            {
                visualRig?.PlayState("Hit");
                OnHeroDefeated?.Invoke();
            }
        }
    }
}
