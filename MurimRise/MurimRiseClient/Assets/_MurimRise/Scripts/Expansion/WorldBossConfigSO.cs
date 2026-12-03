using UnityEngine;

namespace MurimRise.M7.Expansion
{
    /// <summary>
    /// Art-swap ready ScriptableObject for M7 Multi-Phase World Bosses (100% -> 60% -> 25% HP phases)
    /// and the Heaven Usurping Grandmaster narrative climax encounter.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldBossConfig", menuName = "MurimRise/M7/World Boss Config")]
    public class WorldBossConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string bossKey;
        public string displayName;
        public string regionId;
        public bool isClimaxBoss;

        [Header("Combat Stats (Mirrors M7ExpansionCatalog)")]
        public long maxHp = 120_000;
        public float defense = 60f;
        public int recommendedRealmIndex = 5;

        [Header("Multi-Phase Mechanics (100% -> 60% -> 25%)")]
        public string requiredMechanicPrompt;
        public string phase2Mechanic;
        public string phase3Mechanic;

        [Header("2.5D Art-Swap Visuals")]
        public Sprite bossSprite;
        public Sprite portraitSprite;
        public Color auraTint = new Color(0.86f, 0.14f, 0.18f, 1f);
    }
}
