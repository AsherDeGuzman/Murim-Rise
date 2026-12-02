using System;
using MurimRise.Core;
using UnityEngine;

namespace MurimRise.M4.Organizations
{
    public sealed class OrgSkillExecutionReport
    {
        public string OrgId;
        public string SkillName;
        public double ComputedDamage;
        public double HealingGranted;
        public double ShieldGranted;
        public bool TriggeredInterrupt;
        public bool SpawnedGroundZone;
        public bool AppliedStealth;
        public bool AppliedStun;
        public float CooldownAppliedSec;
    }

    /// <summary>
    /// M4 Pass 3 Organization Skill Executor supporting all 11 launch starter kits
    /// (passives, dashes, ground zones, shields, lifesteal, stealth, stuns, interrupts, DoTs).
    /// </summary>
    public class OrganizationSkillExecutor : MonoBehaviour
    {
        public OrganizationConfigSO activeOrg;
        public ModularCharacterAppearance appearance;

        public float Skill1CooldownRemaining { get; private set; }
        public float Skill2CooldownRemaining { get; private set; }
        public float ActiveShieldAmount { get; private set; }
        public float StealthRemainingSec { get; private set; }
        public float ParryShieldRemainingSec { get; private set; }
        public bool NextHitGuaranteedCrit { get; private set; }

        public event Action<OrgSkillExecutionReport> OnSkillExecuted;

        public void SetOrganization(OrganizationConfigSO org)
        {
            activeOrg = org;
            Skill1CooldownRemaining = 0f;
            Skill2CooldownRemaining = 0f;
            appearance?.ApplyOrganization(org);
        }

        public void NotifyManualDodge()
        {
            if (activeOrg != null && activeOrg.orgId == "shadow_demon")
                NextHitGuaranteedCrit = true; // Phantom Step: manual dodges guarantee next hit Crits
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float haste = (activeOrg != null && activeOrg.orgId == "zhuge") ? 1.10f : 1.0f; // Tactician's Eye: +10% Skill Haste
            Skill1CooldownRemaining = Mathf.Max(0f, Skill1CooldownRemaining - dt * haste);
            Skill2CooldownRemaining = Mathf.Max(0f, Skill2CooldownRemaining - dt * haste);
            StealthRemainingSec = Mathf.Max(0f, StealthRemainingSec - dt);
            ParryShieldRemainingSec = Mathf.Max(0f, ParryShieldRemainingSec - dt);
        }

        public OrgSkillExecutionReport ExecuteSkill(
            int slot,
            double heroAtk,
            double heroMaxHp,
            double targetDef,
            bool targetStaggered = false,
            bool targetCasting = false,
            bool isTargetBoss = false)
        {
            if (activeOrg == null) return null;
            var skill = slot == 2 ? activeOrg.skill2 : activeOrg.skill1;

            if (slot == 1 && Skill1CooldownRemaining > 0.01f) return null;
            if (slot == 2 && Skill2CooldownRemaining > 0.01f) return null;

            double mult = skill.damageMultiplier;
            if (activeOrg.orgId == "asura_demon") mult *= 1.12; // Relentless Might: +12% Heavy Weapon DMG
            if (activeOrg.orgId == "namgung" && slot == 2 && targetStaggered) mult *= 1.30; // +30% vs staggered foes

            bool crit = NextHitGuaranteedCrit;
            NextHitGuaranteedCrit = false;

            double dmg = CultivationMath.CalculateCombatDamage(heroAtk, mult, targetDef, crit, crit ? 150.0 : 0.0, targetStaggered ? 0.30 : 0.0);
            double heal = 0.0;
            double shield = 0.0;
            bool interrupted = false;
            bool zone = false;
            bool stealth = false;
            bool stun = false;

            // Passive Bloodlust lifesteal (8%)
            if (activeOrg.orgId == "blood_demon")
                heal += dmg * 0.08;

            switch (skill.mechanicKind)
            {
                case OrgSkillMechanicKind.ParryShield:
                    ParryShieldRemainingSec = 2.0f;
                    break;
                case OrgSkillMechanicKind.HpShieldShockwave:
                    shield = heroMaxHp * 0.25;
                    ActiveShieldAmount = (float)shield;
                    break;
                case OrgSkillMechanicKind.GroundZoneDotSlow:
                case OrgSkillMechanicKind.TrigramsBuffZone:
                case OrgSkillMechanicKind.CursedZoneQiDrain:
                    zone = true;
                    break;
                case OrgSkillMechanicKind.InterruptSweep:
                    interrupted = targetCasting;
                    break;
                case OrgSkillMechanicKind.LifestealStrike:
                    heal += dmg * 0.25;
                    break;
                case OrgSkillMechanicKind.StealthExecute:
                    stealth = true;
                    StealthRemainingSec = 2.0f;
                    break;
                case OrgSkillMechanicKind.GroundSmashStun:
                    stun = !isTargetBoss;
                    break;
            }

            if (slot == 1) Skill1CooldownRemaining = skill.cooldownSec;
            else Skill2CooldownRemaining = skill.cooldownSec;

            var report = new OrgSkillExecutionReport
            {
                OrgId = activeOrg.orgId,
                SkillName = skill.displayName,
                ComputedDamage = dmg,
                HealingGranted = heal,
                ShieldGranted = shield,
                TriggeredInterrupt = interrupted,
                SpawnedGroundZone = zone,
                AppliedStealth = stealth,
                AppliedStun = stun,
                CooldownAppliedSec = skill.cooldownSec
            };

            OnSkillExecuted?.Invoke(report);
            return report;
        }
    }
}
