using System;
using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.M2.UI;
using UnityEngine;

namespace MurimRise.M2.Content
{
    /// <summary>
    /// M2 Pass 3 Quiet Village Combat Loop, Loot Drops & Starter Equipment Manager:
    /// - Cycles VillageRogue, ForestBoar, BanditScout waves
    /// - Drops Silver & starter weapons (IronSword / TrainingSaber)
    /// - Spawns BanditChief boss on demand or after wave completion
    /// - Equips/unequips weapons and recalculates ATK, CritRate, and CP via MurimRise.Core.CultivationMath
    /// </summary>
    public class QuietVillageLoopManager : MonoBehaviour
    {
        [Header("Core References")]
        public CultivationManager cultivation;
        public Canvas worldCombatTextCanvas;

        [Header("Quiet Village Enemy Configs (Art-Swap Ready SOs)")]
        public EnemyConfigSO villageRogue;
        public EnemyConfigSO forestBoar;
        public EnemyConfigSO banditScout;
        public EnemyConfigSO banditChiefBoss;

        [Header("Starter Weapons")]
        public WeaponConfigSO ironSword;
        public WeaponConfigSO trainingSaber;

        [Header("Wave Settings")]
        public int killsPerBossWave = 3;

        public EnemyConfigSO ActiveEnemy { get; private set; }
        public float ActiveEnemyHp { get; private set; }
        public bool IsBossActive => ActiveEnemy != null && ActiveEnemy.isBoss;
        public int RoutineKillsCompleted { get; private set; }
        public int BanditChiefDefeats { get; private set; }

        public WeaponConfigSO EquippedWeapon { get; private set; }
        public readonly List<WeaponConfigSO> OwnedWeapons = new List<WeaponConfigSO>();

        private int _waveCursor;

        public event Action<EnemyConfigSO, long> OnEnemyDefeated;
        public event Action<EnemyConfigSO> OnBanditChiefDefeated;
        public event Action<WeaponConfigSO> OnWeaponDropped;
        public event Action<WeaponConfigSO> OnEquipmentChanged;
        public event Action<string> OnLogMessage;

        private void Start()
        {
            if (ActiveEnemy == null)
                SpawnNextWaveEnemy();
        }

        public EnemyConfigSO[] GetRoutineEnemyCycle()
        {
            var list = new List<EnemyConfigSO>();
            if (villageRogue != null) list.Add(villageRogue);
            if (forestBoar != null) list.Add(forestBoar);
            if (banditScout != null) list.Add(banditScout);
            return list.ToArray();
        }

        public EnemyConfigSO SpawnNextWaveEnemy()
        {
            var cycle = GetRoutineEnemyCycle();
            if (cycle.Length == 0) return null;

            ActiveEnemy = cycle[_waveCursor % cycle.Length];
            _waveCursor++;
            ActiveEnemyHp = ActiveEnemy.maxHp;
            OnLogMessage?.Invoke($"Encountered {ActiveEnemy.displayName} (HP {Mathf.RoundToInt(ActiveEnemy.maxHp)}).");
            return ActiveEnemy;
        }

        public EnemyConfigSO SpawnBanditChief()
        {
            if (banditChiefBoss == null) return null;
            ActiveEnemy = banditChiefBoss;
            ActiveEnemyHp = banditChiefBoss.maxHp;
            OnLogMessage?.Invoke($"BOSS ALERT: {banditChiefBoss.displayName} challenges you! Watch for 1.2s slam & 0.8s crimson cast!");
            return ActiveEnemy;
        }

        /// <summary>
        /// Resolves defeating the active enemy (or a supplied config in unit/PlayMode tests),
        /// awarding Silver, Qi, weapon/consumable drops, and firing BanditChief completion hooks.
        /// </summary>
        public long ResolveEnemyDefeat(EnemyConfigSO defeated = null, float fixedRollOverride = -1f)
        {
            var target = defeated ?? ActiveEnemy;
            if (target == null) return 0;

            long minAg = Math.Max(1, target.silverDropMin);
            long maxAg = Math.Max(minAg, target.silverDropMax);
            long silverAwarded = fixedRollOverride >= 0f
                ? minAg + (long)Math.Round((maxAg - minAg) * Mathf.Clamp01(fixedRollOverride))
                : UnityEngine.Random.Range((int)minAg, (int)maxAg + 1);

            if (cultivation != null)
                cultivation.AddCombatRewards(target.qiReward, silverAwarded);

            if (worldCombatTextCanvas != null)
            {
                FloatingCombatText.Spawn(worldCombatTextCanvas, Vector3.zero, $"+{silverAwarded} Silver", CombatTextKind.Critical, 26);
            }

            // Roll loot table
            if (target.lootTable != null)
            {
                foreach (var entry in target.lootTable)
                {
                    float roll = fixedRollOverride >= 0f ? fixedRollOverride : UnityEngine.Random.value;
                    if (roll <= entry.dropChance)
                        GrantLootItem(entry.itemId, Math.Max(1, entry.minQty));
                }
            }

            if (target.isBoss)
            {
                BanditChiefDefeats++;
                OnBanditChiefDefeated?.Invoke(target);
                OnLogMessage?.Invoke($"Defeated {target.displayName}! +{silverAwarded} Silver.");
            }
            else
            {
                RoutineKillsCompleted++;
                OnLogMessage?.Invoke($"Defeated {target.displayName} (+{silverAwarded} Silver, +{target.qiReward:0} Qi).");
            }

            OnEnemyDefeated?.Invoke(target, silverAwarded);

            // Auto-advance wave (or spawn Bandit Chief after wave completion)
            if (target == ActiveEnemy)
            {
                if (!target.isBoss && killsPerBossWave > 0 && RoutineKillsCompleted % killsPerBossWave == 0 && banditChiefBoss != null)
                    SpawnBanditChief();
                else
                    SpawnNextWaveEnemy();
            }

            return silverAwarded;
        }

        public void GrantLootItem(string itemId, int qty = 1)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            if (ironSword != null && itemId == ironSword.weaponId)
            {
                AddOwnedWeapon(ironSword);
                return;
            }
            if (trainingSaber != null && itemId == trainingSaber.weaponId)
            {
                AddOwnedWeapon(trainingSaber);
                return;
            }
            if (cultivation != null)
            {
                if (itemId == "pill_qi_gathering")
                {
                    cultivation.breakthroughPills += qty;
                    OnLogMessage?.Invoke($"Loot dropped: {qty}x Qi Gathering Pill!");
                }
                else if (itemId == "calming_pill")
                {
                    cultivation.calmingPills += qty;
                    OnLogMessage?.Invoke($"Loot dropped: {qty}x Calming Pill!");
                }
            }
        }

        public void AddOwnedWeapon(WeaponConfigSO weapon)
        {
            if (weapon == null) return;
            if (!OwnedWeapons.Contains(weapon))
            {
                OwnedWeapons.Add(weapon);
                OnWeaponDropped?.Invoke(weapon);
                OnLogMessage?.Invoke($"Loot dropped: {weapon.displayName} (+{weapon.bonusAtk:0} ATK{(weapon.bonusCritRate > 0 ? $", +{weapon.bonusCritRate:0}% Crit" : "")})!");
            }
        }

        public bool EquipWeapon(WeaponConfigSO weapon)
        {
            if (weapon == null) return false;
            if (!OwnedWeapons.Contains(weapon))
                OwnedWeapons.Add(weapon);

            EquippedWeapon = weapon;
            OnEquipmentChanged?.Invoke(EquippedWeapon);
            OnLogMessage?.Invoke($"Equipped {weapon.displayName} — Live CP: {NumberFormatter.Format(GetLiveCombatPower())}.");
            return true;
        }

        public void UnequipWeapon()
        {
            if (EquippedWeapon == null) return;
            string prev = EquippedWeapon.displayName;
            EquippedWeapon = null;
            OnEquipmentChanged?.Invoke(null);
            OnLogMessage?.Invoke($"Unequipped {prev} — Live CP: {NumberFormatter.Format(GetLiveCombatPower())}.");
        }

        public CombatStats GetEffectiveStats()
        {
            var stats = cultivation != null ? cultivation.GetCurrentStats() : new CombatStats();
            if (EquippedWeapon != null)
            {
                stats.attack += EquippedWeapon.bonusAtk;
                stats.critRate += EquippedWeapon.bonusCritRate;
            }
            return stats;
        }

        /// <summary>
        /// Zero duplicated math: delegates strictly to MurimRise.Core.CultivationMath.CalculateCombatPower.
        /// </summary>
        public long GetLiveCombatPower(double masteryScore = 10.0)
        {
            var s = GetEffectiveStats();
            return CultivationMath.CalculateCombatPower(s.attack, s.maxHp, s.defense, s.critRate, masteryScore);
        }
    }
}
