using UnityEngine;

namespace MurimRise.M2.Content
{
    public enum WeaponFamily
    {
        Sword,
        Saber,
        Staff,
        HiddenWeapon,
        FeatherFan,
        FistPalm,
        CurseTalisman
    }

    public enum ItemRarity
    {
        Common,
        Rare,
        Epic,
        Legendary,
        Mythic
    }

    /// <summary>
    /// Art-swap ready Weapon definition (M2 Spec Section 3).
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponConfig", menuName = "MurimRise/M2/Weapon Config")]
    public class WeaponConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string weaponId;
        public string displayName;
        public WeaponFamily weaponFamily = WeaponFamily.Sword;
        public ItemRarity rarity = ItemRarity.Common;

        [Header("Combat Bonuses")]
        public float bonusAtk = 18f;
        public float bonusCritRate = 0f;

        [Header("Visuals (Art-Swap Ready)")]
        public Sprite iconSprite;
        public Sprite weaponSprite;
        public GameObject inkVfxPrefab;
    }
}
