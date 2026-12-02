using System;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.M2.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M5.World
{
    [Serializable]
    public sealed class InvestigationPillarProgress
    {
        public string clueId;
        public string title;
        public bool orthodoxUnlocked;
        public string orthodoxEvidence;
        public bool cultUnlocked;
        public string cultEvidence;
        public bool IsFullySolved => orthodoxUnlocked && cultUnlocked;
    }

    /// <summary>
    /// M5 Unity UI Toolkit Presenter for the Heaven Usurping Investigation Board
    /// (preserving clues across cross-faction Betrayal) and Co-op Boss Raid strikes.
    /// </summary>
    public class InvestigationAndCoopPresenter : MonoBehaviour
    {
        public CultivationManager cultivation;
        public FactionThemeKind activeFaction = FactionThemeKind.Orthodox;

        public double coopBossMaxHp = 250_000.0;
        public double coopBossRemainingHp = 250_000.0;

        public readonly InvestigationPillarProgress[] Pillars =
        {
            new InvestigationPillarProgress
            {
                clueId = "clue_01_silent_catalyst",
                title = "I. The Silent Catalyst (Inside Betrayal)",
                orthodoxEvidence = "Doctored council records & missing Sichuan poison ledgers",
                cultEvidence = "Corrupted Nether Hall reagent manifests & silenced Blood Hall confessions"
            },
            new InvestigationPillarProgress
            {
                clueId = "clue_02_buried_inversion_array",
                title = "II. The Buried Inversion Array",
                orthodoxEvidence = "Zhuge geomagnetic survey notes & tampered valley blueprints",
                cultEvidence = "Shadow Hall scout maps showing unauthorized excavation shafts"
            },
            new InvestigationPillarProgress
            {
                clueId = "clue_03_the_aftermath",
                title = "III. The Aftermath",
                orthodoxEvidence = "Chipped shard of the Supreme Alliance Leader's sword",
                cultEvidence = "Sealed blood-script decrees from Demon Mountain"
            }
        };

        public event Action<InvestigationPillarProgress> OnClueHalfUnlocked;
        public event Action<double, long> OnCoopStrikeResolved;

        public bool UnlockCurrentFactionHalf(int pillarIndex)
        {
            if (pillarIndex < 0 || pillarIndex >= Pillars.Length) return false;
            var p = Pillars[pillarIndex];
            if (activeFaction == FactionThemeKind.Cult) p.cultUnlocked = true;
            else p.orthodoxUnlocked = true;
            OnClueHalfUnlocked?.Invoke(p);
            return true;
        }

        public long ExecuteCoopBossStrike(double damageDealt)
        {
            double accepted = Math.Max(1.0, Math.Min(damageDealt, 50_000.0));
            coopBossRemainingHp = Math.Max(0.0, coopBossRemainingHp - accepted);
            bool defeated = coopBossRemainingHp <= 0.0;
            long silverReward = defeated ? 4500L : 1200L;

            if (cultivation != null) cultivation.silver += silverReward;
            UnlockCurrentFactionHalf(0);
            OnCoopStrikeResolved?.Invoke(coopBossRemainingHp, silverReward);
            return silverReward;
        }

        public void Bind(VisualElement root, Action onClose)
        {
            if (root == null) return;

            var lblC1 = root.Q<Label>("Clue1EvidenceLabel");
            var lblC2 = root.Q<Label>("Clue2EvidenceLabel");
            var lblC3 = root.Q<Label>("Clue3EvidenceLabel");
            var lblHp = root.Q<Label>("CoopBossHpLabel");
            var hpFill = root.Q<VisualElement>("CoopBossHpFill");
            var btnStrike = root.Q<Button>("BtnStrikeCoopBoss");
            var btnClose = root.Q<Button>("BtnCloseInvestigationBoard");

            void Refresh()
            {
                if (lblC1 != null) lblC1.text = FormatPillar(Pillars[0]);
                if (lblC2 != null) lblC2.text = FormatPillar(Pillars[1]);
                if (lblC3 != null) lblC3.text = FormatPillar(Pillars[2]);
                if (lblHp != null) lblHp.text = $"Boss HP: {NumberFormatter.Format(coopBossRemainingHp)} / {NumberFormatter.Format(coopBossMaxHp)}";
                if (hpFill != null) hpFill.style.width = Length.Percent((float)Math.Clamp(coopBossRemainingHp / Math.Max(1.0, coopBossMaxHp) * 100.0, 0.0, 100.0));
            }

            if (btnStrike != null) btnStrike.clicked += () => { ExecuteCoopBossStrike(18_500.0); Refresh(); };
            if (btnClose != null) btnClose.clicked += () => onClose?.Invoke();
            Refresh();
        }

        private static string FormatPillar(InvestigationPillarProgress p)
        {
            string o = p.orthodoxUnlocked ? p.orthodoxEvidence : "Locked";
            string c = p.cultUnlocked ? p.cultEvidence : "Locked";
            return $"Orthodox: {o}\nCult: {c}";
        }
    }
}
