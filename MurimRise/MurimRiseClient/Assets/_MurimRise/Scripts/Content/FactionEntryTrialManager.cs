using System;
using MurimRise.Core;
using MurimRise.M2.UI;
using UnityEngine;

namespace MurimRise.M2.Content
{
    public enum FactionTrialState
    {
        None,
        OrthodoxLetterOfMeritActive,
        CultBloodCrucibleActive
    }

    /// <summary>
    /// M2 Pass 4 Faction Entry Trials & First Heaven Usurping Lore Lead:
    /// - Triggers Clue01_PoisonedLedger when player reaches Third-Rate Warrior (realmIndex >= 1)
    /// - Orthodox Alliance (The Letter of Merit): 3 village defense bounties + BanditChief defeat -> Recommendation Seal + Theme_Orthodox.uss
    /// - Heavenly Demon Cult (The Blood Crucible): 60s solo 2.5D survival (or Cult Enforcer defeat) with healing pills LOCKED -> Theme_Cult.uss
    /// </summary>
    public class FactionEntryTrialManager : MonoBehaviour
    {
        public const int RequiredOrthodoxBounties = 3;
        public const float BloodCrucibleDurationSec = 60f;

        [Header("References")]
        public CultivationManager cultivation;
        public QuietVillageLoopManager villageLoop;
        public ThemeManager themeManager;
        public LoreClueConfigSO clue01PoisonedLedger;

        [Header("Player Healing Inventory")]
        public int healingPills = 3;

        public FactionThemeKind JoinedFaction { get; private set; } = FactionThemeKind.Unaffiliated;
        public FactionTrialState ActiveTrial { get; private set; } = FactionTrialState.None;

        public bool IsClue01Unlocked { get; private set; }
        public int OrthodoxBountiesCompleted { get; private set; }
        public bool BanditChiefDefeated { get; private set; }
        public bool HasRecommendationSeal { get; private set; }

        public float BloodCrucibleRemainingSec { get; private set; }
        public bool IsHealingPillLocked => ActiveTrial == FactionTrialState.CultBloodCrucibleActive;

        public bool IsThirdRateUnlocked => cultivation == null || cultivation.realmIndex >= 1;

        public event Action<LoreClueConfigSO> OnLoreClueTriggered;
        public event Action<FactionThemeKind> OnFactionJoined;
        public event Action<string> OnStatusMessage;

        private void OnEnable()
        {
            if (cultivation != null)
                cultivation.OnStateChanged += CheckThirdRateLoreTrigger;
            if (villageLoop != null)
            {
                villageLoop.OnEnemyDefeated += HandleEnemyDefeated;
                villageLoop.OnBanditChiefDefeated += HandleBanditChiefDefeated;
            }
        }

        private void OnDisable()
        {
            if (cultivation != null)
                cultivation.OnStateChanged -= CheckThirdRateLoreTrigger;
            if (villageLoop != null)
            {
                villageLoop.OnEnemyDefeated -= HandleEnemyDefeated;
                villageLoop.OnBanditChiefDefeated -= HandleBanditChiefDefeated;
            }
        }

        private void Start()
        {
            CheckThirdRateLoreTrigger();
        }

        private void Update()
        {
            if (ActiveTrial == FactionTrialState.CultBloodCrucibleActive)
            {
                TickBloodCrucible(Time.deltaTime);
            }
        }

        public void CheckThirdRateLoreTrigger()
        {
            if (IsClue01Unlocked) return;
            if (cultivation != null && cultivation.realmIndex >= 1)
            {
                UnlockClue01();
            }
        }

        public void UnlockClue01()
        {
            if (IsClue01Unlocked) return;
            IsClue01Unlocked = true;
            OnLoreClueTriggered?.Invoke(clue01PoisonedLedger);
            string title = clue01PoisonedLedger != null ? clue01PoisonedLedger.title : "Clue I: The Poisoned Ledger";
            OnStatusMessage?.Invoke($"Heaven Usurping Lead Unlocked: {title}!");
        }

        // --- ORTHODOX ALLIANCE: THE LETTER OF MERIT ---

        public bool StartOrthodoxLetterOfMeritTrial()
        {
            if (!IsThirdRateUnlocked)
            {
                OnStatusMessage?.Invoke("Reach Third-Rate Warrior to begin The Letter of Merit!");
                return false;
            }

            ActiveTrial = FactionTrialState.OrthodoxLetterOfMeritActive;
            OnStatusMessage?.Invoke($"Letter of Merit active: Complete {RequiredOrthodoxBounties} village defense bounties & defeat the Bandit Chief.");
            TryFinalizeOrthodoxLetterOfMerit();
            return true;
        }

        public void RecordVillageDefenseBountyComplete()
        {
            OrthodoxBountiesCompleted = Mathf.Min(RequiredOrthodoxBounties, OrthodoxBountiesCompleted + 1);
            OnStatusMessage?.Invoke($"Village Defense Bounty completed ({OrthodoxBountiesCompleted}/{RequiredOrthodoxBounties}).");
            TryFinalizeOrthodoxLetterOfMerit();
        }

        public void RecordBanditChiefDefeated()
        {
            BanditChiefDefeated = true;
            OnStatusMessage?.Invoke("Quiet Village Bandit Chief defeated!");
            TryFinalizeOrthodoxLetterOfMerit();
        }

        private void TryFinalizeOrthodoxLetterOfMerit()
        {
            if (ActiveTrial != FactionTrialState.OrthodoxLetterOfMeritActive) return;
            if (OrthodoxBountiesCompleted < RequiredOrthodoxBounties || !BanditChiefDefeated) return;

            HasRecommendationSeal = true;
            ActiveTrial = FactionTrialState.None;
            CompleteFactionJoin(FactionThemeKind.Orthodox, "Recommendation Seal earned! Sworn to the Orthodox Alliance (Jeongpa).");
        }

        // --- HEAVENLY DEMON CULT: THE BLOOD CRUCIBLE ---

        public bool StartCultBloodCrucibleTrial()
        {
            if (!IsThirdRateUnlocked)
            {
                OnStatusMessage?.Invoke("Reach Third-Rate Warrior to enter The Blood Crucible!");
                return false;
            }

            ActiveTrial = FactionTrialState.CultBloodCrucibleActive;
            BloodCrucibleRemainingSec = BloodCrucibleDurationSec;
            OnStatusMessage?.Invoke("The Blood Crucible begun: Survive 60s or defeat the Cult Enforcer! Healing pills DISABLED.");
            return true;
        }

        /// <summary>
        /// Explicit healing pill lockout enforced during Blood Crucible (M2 Spec Section 5 & Pass 4).
        /// </summary>
        public bool TryUseHealingPill()
        {
            if (IsHealingPillLocked)
            {
                OnStatusMessage?.Invoke("Healing pills are strictly DISABLED during The Blood Crucible!");
                return false;
            }
            if (healingPills <= 0)
            {
                OnStatusMessage?.Invoke("No healing pills remaining.");
                return false;
            }

            healingPills--;
            OnStatusMessage?.Invoke($"Consumed 1x Healing Pill ({healingPills} left).");
            return true;
        }

        public void TickBloodCrucible(float deltaTime)
        {
            if (ActiveTrial != FactionTrialState.CultBloodCrucibleActive) return;

            BloodCrucibleRemainingSec = Mathf.Max(0f, BloodCrucibleRemainingSec - Math.Max(0f, deltaTime));
            if (BloodCrucibleRemainingSec <= 0f)
            {
                ActiveTrial = FactionTrialState.None;
                CompleteFactionJoin(FactionThemeKind.Cult, "Survived 60s in The Blood Crucible! Inducted into the Heavenly Demon Cult (Ma-Gyo).");
            }
        }

        public void RecordCultEnforcerDefeated()
        {
            if (ActiveTrial != FactionTrialState.CultBloodCrucibleActive) return;
            BloodCrucibleRemainingSec = 0f;
            ActiveTrial = FactionTrialState.None;
            CompleteFactionJoin(FactionThemeKind.Cult, "Defeated the Cult Enforcer! Inducted into the Heavenly Demon Cult (Ma-Gyo).");
        }

        private void CompleteFactionJoin(FactionThemeKind faction, string logMsg)
        {
            JoinedFaction = faction;
            if (themeManager != null)
                themeManager.ApplyTheme(faction);

            OnStatusMessage?.Invoke(logMsg);
            OnFactionJoined?.Invoke(faction);
        }

        private void HandleEnemyDefeated(EnemyConfigSO enemy, long silver)
        {
            if (enemy != null && !enemy.isBoss && ActiveTrial == FactionTrialState.OrthodoxLetterOfMeritActive)
            {
                RecordVillageDefenseBountyComplete();
            }
        }

        private void HandleBanditChiefDefeated(EnemyConfigSO boss)
        {
            RecordBanditChiefDefeated();
        }
    }
}
