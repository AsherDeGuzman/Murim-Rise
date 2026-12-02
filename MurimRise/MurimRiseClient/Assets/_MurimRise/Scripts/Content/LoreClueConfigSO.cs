using UnityEngine;

namespace MurimRise.M2.Content
{
    /// <summary>
    /// Art-swap ready Heaven Usurping Investigation Clue definition (M2 Spec Section 3).
    /// </summary>
    [CreateAssetMenu(fileName = "LoreClueConfig", menuName = "MurimRise/M2/Lore Clue Config")]
    public class LoreClueConfigSO : ScriptableObject
    {
        [Header("Investigation Clue")]
        public string clueId;
        public string title;
        [TextArea(3, 6)] public string summaryText;
        public string factionTag = "Both";

        [Header("Visuals (Art-Swap Ready)")]
        public Sprite portraitSprite;
    }
}
