using System;
using MurimRise.M2.UI;
using UnityEngine;

namespace MurimRise.M4.Organizations
{
    public enum OrgSkillMechanicKind
    {
        LinearBurst,
        MultiHitCombo,
        RapidDashBuff,
        ParryShield,
        ConeDebuff,
        KnockbackStrike,
        HpShieldShockwave,
        PoisonFan,
        GroundZoneDotSlow,
        AoePull,
        TrigramsBuffZone,
        InterruptSweep,
        ArmorBreakShockwave,
        LifestealStrike,
        WideBleedSlash,
        TeleportBackstab,
        StealthExecute,
        HeavyArc,
        GroundSmashStun,
        RangedCurseBolt,
        CursedZoneQiDrain
    }

    [Serializable]
    public struct OrgStarterSkillConfig
    {
        public string skillId;
        public string displayName;
        public float cooldownSec;
        public float damageMultiplier;
        public int hitCount;
        public OrgSkillMechanicKind mechanicKind;
        public string summary;
    }

    /// <summary>
    /// Art-swap ready Organization ScriptableObject mirroring Shared/MurimRise.Core (M4 Pass 3).
    /// All 11 organizations share one base 2D skeletal rig differentiated strictly by modular sprites & VFX colors.
    /// </summary>
    [CreateAssetMenu(fileName = "OrganizationConfig", menuName = "MurimRise/M4/Organization Config")]
    public class OrganizationConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string orgId;
        public string displayName;
        public FactionThemeKind faction = FactionThemeKind.Orthodox;
        public string entryRequirementSummary;

        [Header("Modular Shared-Rig Attachments (Art-Swap Ready)")]
        public Sprite modularRobeSprite;
        public Sprite modularWeaponSprite;
        public Sprite crestIconSprite;

        [Header("SG_InkSlash_Modular Palette (MaterialPropertyBlock)")]
        public string primaryVfxHex = "#38BDF8";
        public string accentVfxHex = "#FFFFFF";

        [Header("Day-1 Starter Kit (1 Passive + 2 Skills)")]
        public string passiveName;
        public string passiveDescription;
        public OrgStarterSkillConfig skill1;
        public OrgStarterSkillConfig skill2;

        public Color GetPrimaryVfxColor()
            => ColorUtility.TryParseHtmlString(primaryVfxHex, out var c) ? c : Color.cyan;

        public Color GetAccentVfxColor()
            => ColorUtility.TryParseHtmlString(accentVfxHex, out var c) ? c : Color.white;
    }
}
