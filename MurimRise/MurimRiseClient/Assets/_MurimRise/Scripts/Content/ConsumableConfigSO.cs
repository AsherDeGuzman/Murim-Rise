using UnityEngine;

namespace MurimRise.M2.Content
{
    public enum ConsumableType
    {
        BreakthroughPill,
        CalmingPill,
        HealingPill,
        Antidote,
        PoisonVial
    }

    /// <summary>
    /// Art-swap ready Consumable item definition (M2 Spec Section 3).
    /// </summary>
    [CreateAssetMenu(fileName = "ConsumableConfig", menuName = "MurimRise/M2/Consumable Config")]
    public class ConsumableConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string itemId;
        public string displayName;
        public ConsumableType consumableType = ConsumableType.BreakthroughPill;
        [TextArea(2, 4)] public string description;

        [Header("Visuals (Art-Swap Ready)")]
        public Sprite iconSprite;
    }
}
