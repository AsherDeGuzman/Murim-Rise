using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M7.Expansion
{
    /// <summary>
    /// M7 Pass 5 Unity UI Toolkit Presenter & Multi-Phase World Boss Encounter Controller:
    /// - Manages 3-phase World Boss HP transitions (100% -> 60% -> 25% -> 0% Defeated).
    /// - Tracks counter-mechanic checks (+10% each, up to +30%) and Dual-Faction Investigation Board
    ///   clue resonance (+25% bonus vs. Heaven Usurping Grandmaster).
    /// - Triggers the Heaven Usurping Climax finale cut-in modal upon defeating UsurperGrandmaster.
    /// </summary>
    public class WorldBossRaidPresenter : MonoBehaviour
    {
        [Header("Encounter Configuration")]
        public WorldBossConfigSO activeBossConfig;
        public string bossKey = "UsurperGrandmaster";
        public string displayName = "Heaven Usurping Grandmaster";
        public string regionId = "secret_summit";
        public bool isClimaxBoss = true;
        public long maxHp = 500_000;
        public long currentHp = 500_000;

        [Header("Active Raid State")]
        public int currentPhase = 1;
        public int verifiedMechanicChecks = 0;
        public bool hasDualFactionInvestigationClue = false;
        public bool climaxCutInTriggered = false;
        public long totalDamageContributed = 0;

        public event Action<int> OnPhaseChanged;
        public event Action<string> OnClimaxFinaleTriggered;

        private VisualElement _root;

        public void LoadBossConfig(WorldBossConfigSO config)
        {
            if (config == null) return;
            activeBossConfig = config;
            bossKey = config.bossKey;
            displayName = config.displayName;
            regionId = config.regionId;
            isClimaxBoss = config.isClimaxBoss;
            maxHp = config.maxHp;
            currentHp = config.maxHp;
            currentPhase = 1;
            verifiedMechanicChecks = 0;
            climaxCutInTriggered = false;
            totalDamageContributed = 0;
            RefreshUi();
        }

        public static int ResolvePhaseFromHp(long hp, long totalMaxHp)
        {
            if (totalMaxHp <= 0) return 1;
            double pct = (double)hp / totalMaxHp;
            if (pct <= 0.25) return 3;
            if (pct <= 0.60) return 2;
            return 1;
        }

        public double CurrentMechanicMultiplier
        {
            get
            {
                double mult = 1.0 + Math.Min(0.30, Math.Max(0, verifiedMechanicChecks) * 0.10);
                if (isClimaxBoss && hasDualFactionInvestigationClue)
                    mult += 0.25;
                return mult;
            }
        }

        public string ActiveMechanicText
        {
            get
            {
                if (activeBossConfig != null)
                {
                    if (currentPhase == 3) return activeBossConfig.phase3Mechanic;
                    if (currentPhase == 2) return activeBossConfig.phase2Mechanic;
                    return activeBossConfig.requiredMechanicPrompt;
                }

                return currentPhase == 3
                    ? "Phase 3 (25% HP): Usurpation of Heaven — Synthesized Clue weakens shield (+25% DMG)"
                    : (currentPhase == 2
                        ? "Phase 2 (60% HP): Stolen Orthodox & Cult Arts — Counter alternating waves"
                        : "Phase 1: Dual-Faction Investigation Clues + Perfect Dodge");
            }
        }

        public void RecordMechanicCheckPassed()
        {
            verifiedMechanicChecks = Math.Min(3, verifiedMechanicChecks + 1);
            RefreshUi();
        }

        public long ApplyRaidAttack(double rawDamage, out bool bossDefeated)
        {
            bossDefeated = false;
            if (currentHp <= 0 || rawDamage <= 0) return 0;

            long applied = Math.Max(1L, (long)Math.Round(rawDamage * CurrentMechanicMultiplier));
            currentHp = Math.Max(0L, currentHp - applied);
            totalDamageContributed += applied;

            int newPhase = ResolvePhaseFromHp(currentHp, maxHp);
            if (newPhase != currentPhase)
            {
                currentPhase = newPhase;
                OnPhaseChanged?.Invoke(currentPhase);
            }

            if (currentHp == 0L)
            {
                bossDefeated = true;
                if (isClimaxBoss && !climaxCutInTriggered)
                {
                    climaxCutInTriggered = true;
                    OnClimaxFinaleTriggered?.Invoke("The vanished Supreme Alliance Leader's final testament has been uncovered at the Secret Summit!");
                }
            }

            RefreshUi();
            return applied;
        }

        public void BindHud(VisualElement root)
        {
            _root = root;
            if (_root == null) return;

            var btnMech = _root.Q<Button>("BtnTriggerMechanicCheck");
            if (btnMech != null) btnMech.clicked += RecordMechanicCheckPassed;

            var btnAtk = _root.Q<Button>("BtnUnleashRaidBurst");
            if (btnAtk != null) btnAtk.clicked += () => ApplyRaidAttack(50_000, out _);

            var btnAck = _root.Q<Button>("BtnAcknowledgeClimax");
            if (btnAck != null) btnAck.clicked += () => _root.Q<VisualElement>("ClimaxFinaleCutIn")?.AddToClassList("hidden");

            var btnClose = _root.Q<Button>("BtnCloseWorldBossHud");
            if (btnClose != null) btnClose.clicked += () => _root.AddToClassList("hidden");

            RefreshUi();
        }

        public void RefreshUi()
        {
            if (_root == null) return;

            var nameLbl = _root.Q<Label>("WorldBossNameLabel");
            if (nameLbl != null) nameLbl.text = $"{displayName.ToUpperInvariant()} • {regionId.Replace('_', ' ').ToUpperInvariant()}";

            var phaseLbl = _root.Q<Label>("WorldBossPhaseBadge");
            if (phaseLbl != null) phaseLbl.text = $"PHASE {currentPhase} / 3 • BONUS MULT: {CurrentMechanicMultiplier:0.00}x";

            double pct = maxHp > 0 ? (double)currentHp / maxHp * 100.0 : 0.0;
            var hpLbl = _root.Q<Label>("WorldBossHpLabel");
            if (hpLbl != null) hpLbl.text = $"HP: {currentHp:N0} / {maxHp:N0} ({pct:0.0}%)";

            var fill = _root.Q<VisualElement>("WorldBossHpFill");
            if (fill != null) fill.style.width = Length.Percent(Mathf.Clamp((float)pct, 0f, 100f));

            var mechLbl = _root.Q<Label>("ActiveMechanicPromptLabel");
            if (mechLbl != null) mechLbl.text = $"ACTIVE MECHANIC: {ActiveMechanicText}";

            var clueLbl = _root.Q<Label>("ClueResonanceLabel");
            if (clueLbl != null)
                clueLbl.text = hasDualFactionInvestigationClue
                    ? "Investigation Board Dual-Faction Clue Resonance: ACTIVE (+25% Climax DMG!)"
                    : "Investigation Board Dual-Faction Clue Resonance: INACTIVE";

            var climaxCutIn = _root.Q<VisualElement>("ClimaxFinaleCutIn");
            if (climaxCutIn != null)
            {
                if (climaxCutInTriggered) climaxCutIn.RemoveFromClassList("hidden");
                else climaxCutIn.AddToClassList("hidden");
            }
        }
    }
}
