using System;
using UnityEngine;

namespace MurimRise.M2.Content
{
    [Serializable]
    public struct LootDropEntry
    {
        public string itemId;
        [Range(0f, 1f)] public float dropChance;
        public int minQty;
        public int maxQty;
    }

    /// <summary>
    /// Art-swap ready Enemy / Boss definition (M2 Spec Section 3).
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "MurimRise/M2/Enemy Config")]
    public class EnemyConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string enemyId;
        public string displayName;
        public bool isBoss;

        [Header("Combat Stats")]
        public float maxHp = 250f;
        public float atk = 24f;
        public float def = 12f;

        [Header("Rewards & Loot")]
        public long silverDropMin = 40;
        public long silverDropMax = 75;
        public double qiReward = 35.0;
        public LootDropEntry[] lootTable;

        [Header("Visuals (Art-Swap Ready)")]
        public Sprite spriteAsset;
        public Sprite portraitSprite;
        public GameObject hitVfxPrefab;

        [Header("Boss Telegraph & Interrupt Mechanics")]
        public float telegraphRadius = 2.6f;
        public float telegraphDuration = 1.2f;
        public float interruptWindowDuration = 0.8f;
    }
}
