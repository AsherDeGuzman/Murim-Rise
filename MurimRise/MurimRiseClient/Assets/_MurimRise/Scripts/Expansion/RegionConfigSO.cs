using UnityEngine;

namespace MurimRise.M7.Expansion
{
    /// <summary>
    /// Art-swap ready ScriptableObject for M7 Post-Launch Endgame Regions
    /// (Black Wind Valley, Demon Mountain, Ancient Battlefield, Secret Summit).
    /// </summary>
    [CreateAssetMenu(fileName = "RegionConfig", menuName = "MurimRise/M7/Endgame Region Config")]
    public class RegionConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string regionId;
        public string displayName;
        public int recommendedRealmIndex = 5;

        [Header("Lore & Encounter")]
        [TextArea(2, 5)]
        public string loreSummary;
        public string signatureBossKey;

        [Header("2.5D Art-Swap Visuals")]
        public Sprite backdropSprite;
        public Color ambientFogColor = new Color(0.12f, 0.14f, 0.18f, 1f);
        public Color accentLightingColor = Color.white;
    }
}
