using System.Collections.Generic;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.UI
{
    /// <summary>
    /// Portrait-First HUD Controller (Master Plan Section 10):
    /// - Top Status Bar (10%): High-res 2D Bust Portrait + VIP badge, Realm, CP, Silver & Jade
    /// - Truce / Boss Ribbon Overlay: Quiet Village Truce status + Gatekeeper Boss HP & Guard Gauge
    /// - Combat & Control Strip (12%): 3 Active Skills + glowing Refine/Breakthrough Seal + Auto-Move/Auto-Skill/Speed toggles
    /// - Quick-Action & Chat Bar (18%): Live Qi/sec, Dantian bar, Calming Pill skip, compact 2-line combat log
    /// - Bottom Navigation (12%): Five thumb-zone tabs (Character, Pavilion, Arena, Organization, World)
    /// </summary>
    public class PortraitHudController : MonoBehaviour
    {
        [Header("Core Systems")]
        public CultivationManager cultivation;
        public MurimVerticalSliceState verticalState;
        public HeroController hero;
        public ArenaEncounterManager encounter;
        public M2VerticalSliceUiController verticalUi;

        [Header("Top Status Bar")]
        public Text realmTitleText;
        public Text standingText;
        public Text cpText;
        public Text silverText;
        public Text jadeText;
        public Text vipBadgeText;
        public Image heroHpFill;

        [Header("Overlay Ribbon & Trial Boss HUD")]
        public Text truceRibbonText;
        public GameObject bossHudPanel;
        public Image bossPortraitImg;
        public Text bossNameText;
        public Text trialTimerText;
        public Image bossHpFill;
        public Image bossGuardFill;

        [Header("Combat & Control Strip")]
        public Button btnSkillSlash;
        public Image imgSlashCooldown;
        public Button btnSkillDash;
        public Image imgDashCooldown;
        public Button btnSkillParry;
        public Image imgParryCooldown;

        public Button btnRefineOrBreakthrough;
        public Image imgRefineGlow;
        public Text txtRefineLabel;

        public Button btnAutoMove;
        public Text txtAutoMove;
        public Image imgAutoMoveBg;
        public Button btnAutoSkill;
        public Text txtAutoSkill;
        public Image imgAutoSkillBg;
        public Button btnSpeed;
        public Text txtSpeed;

        [Header("Quick-Action & Chat Bar")]
        public Text txtQiPerSec;
        public Text txtDantianProgress;
        public Image imgDantianFill;
        public Button btnCalmingPill;
        public Text txtCalmingPill;
        public Button btnSimOffline4h;
        public Text txtCombatLog;

        [Header("M1 Offline Claim Scroll Modal")]
        public GameObject offlineScrollPanel;
        public Text txtOfflineSummary;
        public Button btnClaimOfflineScroll;

        [Header("Bottom 5-Tab Bar")]
        public Button[] navTabButtons;

        private readonly Queue<string> _logLines = new Queue<string>();

        private static readonly Color ActiveBronze = new Color(0.78f, 0.62f, 0.35f, 0.95f);
        private static readonly Color InactiveInk = new Color(0.16f, 0.15f, 0.14f, 0.92f);
        private static readonly Color ReadyGold = new Color(0.95f, 0.78f, 0.34f, 1f);
        private static readonly Color ReadyJade = new Color(0.32f, 0.85f, 0.68f, 1f);

        private void Start()
        {
            if (btnSkillSlash != null) btnSkillSlash.onClick.AddListener(() => hero?.CastSkillSlash(true));
            if (btnSkillDash != null) btnSkillDash.onClick.AddListener(() => hero?.CastSkillDash());
            if (btnSkillParry != null) btnSkillParry.onClick.AddListener(() => hero?.CastTimedParry());
            if (btnRefineOrBreakthrough != null) btnRefineOrBreakthrough.onClick.AddListener(OnRefineOrBreakthroughClicked);

            if (btnAutoMove != null) btnAutoMove.onClick.AddListener(() => { hero?.ToggleAutoMove(); RefreshToggles(); });
            if (btnAutoSkill != null) btnAutoSkill.onClick.AddListener(() => { hero?.ToggleAutoSkills(); RefreshToggles(); });
            if (btnSpeed != null) btnSpeed.onClick.AddListener(() => { hero?.CycleBattleSpeed(); RefreshToggles(); });
            if (btnCalmingPill != null) btnCalmingPill.onClick.AddListener(OnCalmingPillClicked);
            if (btnSimOffline4h != null) btnSimOffline4h.onClick.AddListener(() => cultivation?.SimulateOfflineHours(4.0));
            if (btnClaimOfflineScroll != null) btnClaimOfflineScroll.onClick.AddListener(OnClaimOfflineScrollClicked);
            if (offlineScrollPanel != null) offlineScrollPanel.SetActive(false);

            if (navTabButtons != null)
            {
                for (int i = 0; i < navTabButtons.Length; i++)
                {
                    int idx = i;
                    if (navTabButtons[i] == null) continue;
                    navTabButtons[i].onClick.AddListener(() =>
                    {
                        if (verticalUi != null) verticalUi.SelectTab(idx);
                    });
                }
            }

            if (cultivation != null)
            {
                cultivation.OnLogMessage += PushLog;
                cultivation.OnOfflineScrollAvailable += ShowOfflineClaimScroll;
                if (cultivation.PendingOfflineClaim != null && cultivation.PendingOfflineClaim.hasClaimableReward)
                    ShowOfflineClaimScroll(cultivation.PendingOfflineClaim);
            }
            if (verticalState != null) verticalState.OnToastMessage += PushLog;
            if (encounter != null) encounter.OnBannerEvent += PushLog;

            PushLog("Entered Quiet Village (Body Tempering). Auto-Everything active; drag arena for Floating Joystick override.");
            RefreshToggles();
        }

        private void OnRefineOrBreakthroughClicked()
        {
            if (cultivation == null) return;

            if (cultivation.IsInMeridianRecovery)
            {
                PushLog($"Meridians recovering ({Mathf.CeilToInt(cultivation.meridianRecoveryRemainingSec)}s) — tap Calming Pill to skip!");
                return;
            }

            if (cultivation.IsAtPeakSubStage)
            {
                encounter?.TryStartBreakthroughTrial();
            }
            else if (cultivation.TryRefineSubStage())
            {
                MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxQiRefine, 0.9f);
                if (hero != null)
                    MurimVfxAndAudioManager.Instance?.SpawnParryOrImpactSpark(hero.transform.position, ReadyGold, 1.6f);
            }
        }

        private void OnCalmingPillClicked()
        {
            if (cultivation != null && cultivation.TryUseCalmingPill())
            {
                MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxQiRefine, 0.85f);
            }
        }

        private void ShowOfflineClaimScroll(OfflineClaimResult claim)
        {
            if (claim == null || !claim.hasClaimableReward || offlineScrollPanel == null) return;
            offlineScrollPanel.SetActive(true);
            if (txtOfflineSummary != null)
            {
                double awayH = claim.secondsAway / 3600.0;
                double cappedH = claim.cappedSeconds / 3600.0;
                txtOfflineSummary.text =
                    $"OFFLINE CULTIVATION SCROLL\n\n" +
                    $"Time Away: {awayH:0.##} hrs  (Capped: {cappedH:0.##} / {claim.capHours:0.#} hrs)\n" +
                    $"Efficiency: {claim.efficiency * 100.0:0}%  |  Rate: {NumberFormatter.Format(claim.qiPerSecUsed)} Qi/s\n\n" +
                    $"Qi Gained: +{NumberFormatter.Format(claim.qiEarned)} Qi\n" +
                    $"Silver Gathered: +{NumberFormatter.Format(claim.silverEarned)} Ag";
            }
        }

        private void OnClaimOfflineScrollClicked()
        {
            if (cultivation != null && cultivation.ClaimPendingOfflineScroll())
            {
                MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxQiRefine, 0.95f);
            }
            if (offlineScrollPanel != null) offlineScrollPanel.SetActive(false);
        }

        private void PushLog(string msg)
        {
            _logLines.Enqueue("• " + msg);
            while (_logLines.Count > 2) _logLines.Dequeue();
            if (txtCombatLog != null) txtCombatLog.text = string.Join("\n", _logLines);
        }

        private void RefreshToggles()
        {
            if (hero == null) return;
            if (txtAutoMove != null) txtAutoMove.text = hero.autoMoveEnabled ? "AUTO MOVE: ON" : "AUTO MOVE: OFF";
            if (imgAutoMoveBg != null) imgAutoMoveBg.color = hero.autoMoveEnabled ? ActiveBronze : InactiveInk;

            if (txtAutoSkill != null) txtAutoSkill.text = hero.autoSkillsEnabled ? "AUTO SKILL: ON" : "AUTO SKILL: OFF";
            if (imgAutoSkillBg != null) imgAutoSkillBg.color = hero.autoSkillsEnabled ? ActiveBronze : InactiveInk;

            if (txtSpeed != null) txtSpeed.text = $"{hero.CurrentSpeedMultiplier:0}x SPD";
        }

        private void Update()
        {
            if (cultivation == null || hero == null) return;

            // Top Status Bar
            if (realmTitleText != null) realmTitleText.text = cultivation.GetFullRealmTitle();
            if (standingText != null && cultivation.CurrentRealm != null) standingText.text = cultivation.CurrentRealm.politicalStanding;
            if (cpText != null) cpText.text = "CP " + NumberFormatter.Format(hero.GetEffectiveStats().ComputeCombatPower());
            if (silverText != null) silverText.text = NumberFormatter.Format(cultivation.silver);
            if (jadeText != null) jadeText.text = NumberFormatter.Format(cultivation.boundJade);
            if (vipBadgeText != null) vipBadgeText.text = $"VIP {cultivation.vipTier}";
            if (heroHpFill != null) heroHpFill.fillAmount = Mathf.Clamp01(hero.currentHp / Mathf.Max(1f, hero.maxHp));

            // Truce Ribbon & Breakthrough / Faction Trial Boss HUD
            bool inTrial = encounter != null && encounter.IsTrialActive && encounter.ActiveBoss != null;
            if (truceRibbonText != null)
            {
                string truceTxt = verticalState != null
                    ? $"QUIET VILLAGE • TRUCE: {verticalState.TrucePhaseLabel.ToUpper()} ({verticalState.regionalTruceMeterPercent:0}%)"
                    : "QUIET VILLAGE • TRUCE: UNEASY PEACE (14%)";
                truceRibbonText.text = inTrial
                    ? (encounter.CurrentTrialMode == TrialMode.CultBloodCrucible
                        ? "BLOOD CRUCIBLE • NO HEALING PILLS ALLOWED!"
                        : (encounter.CurrentTrialMode == TrialMode.OrthodoxBanditChief
                            ? "ORTHODOX TRIAL • QUIET VILLAGE BANDIT CHIEF"
                            : "BREAKTHROUGH TRIAL • TRIAL OF OPENED DANTIAN"))
                    : (hero.IsManualMoveOverrideActive ? "QUIET VILLAGE • FLOATING JOYSTICK OVERRIDE (1.5s AUTO)" : truceTxt);
            }

            if (bossHudPanel != null)
            {
                bossHudPanel.SetActive(inTrial);
                if (inTrial)
                {
                    var b = encounter.ActiveBoss;
                    if (bossPortraitImg != null && encounter.ActiveBossPortrait != null) bossPortraitImg.sprite = encounter.ActiveBossPortrait;
                    if (bossNameText != null) bossNameText.text = b.enemyName;
                    if (trialTimerText != null) trialTimerText.text = $"{Mathf.CeilToInt(encounter.TrialTimeRemainingSec)}s";
                    if (bossHpFill != null) bossHpFill.fillAmount = Mathf.Clamp01(b.CurrentHp / Mathf.Max(1f, b.maxHp));
                    if (bossGuardFill != null) bossGuardFill.fillAmount = Mathf.Clamp01(b.CurrentGuard / Mathf.Max(1f, b.maxGuardGauge));
                }
            }

            // Skill Cooldown Sweeps
            if (imgSlashCooldown != null) imgSlashCooldown.fillAmount = Mathf.Clamp01(hero.slashCooldownRemaining / HeroController.SlashCooldownMax);
            if (imgDashCooldown != null) imgDashCooldown.fillAmount = Mathf.Clamp01(hero.dashCooldownRemaining / HeroController.DashCooldownMax);
            if (imgParryCooldown != null) imgParryCooldown.fillAmount = Mathf.Clamp01(hero.parryCooldownRemaining / HeroController.ParryCooldownMax);

            // Refine / Breakthrough Button State + Pulse Glow
            if (txtRefineLabel != null && imgRefineGlow != null)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 5f);
                if (cultivation.IsAtRealmCap)
                {
                    txtRefineLabel.text = "SAINT\nCAP";
                    imgRefineGlow.color = ReadyJade;
                }
                else if (cultivation.IsInMeridianRecovery)
                {
                    txtRefineLabel.text = $"RECOVER\n{Mathf.CeilToInt(cultivation.meridianRecoveryRemainingSec)}s";
                    imgRefineGlow.color = new Color(0.65f, 0.28f, 0.26f, 0.9f);
                }
                else if (cultivation.IsAtPeakSubStage)
                {
                    bool ready = cultivation.CanAttemptBreakthroughTrial && !inTrial;
                    txtRefineLabel.text = inTrial ? "IN TRIAL" : (ready ? "BREAK\nTRIAL!" : "FILL QI");
                    imgRefineGlow.color = ready ? Color.Lerp(ReadyGold, ReadyJade, pulse) : InactiveInk;
                }
                else
                {
                    bool ready = cultivation.CanRefineSubStage;
                    txtRefineLabel.text = ready ? "REFINE\nREADY!" : $"REFINE\n{NumberFormatter.Format(cultivation.CurrentRefineSilverCost)} Ag";
                    imgRefineGlow.color = ready ? new Color(ReadyGold.r, ReadyGold.g, ReadyGold.b, pulse) : InactiveInk;
                }
            }

            // Quick-Action Bar: Live Qi/sec & Dantian Fill + Calming Pill Skip Button
            if (txtQiPerSec != null)
                txtQiPerSec.text = $"Qi/sec: +{NumberFormatter.Format(cultivation.CurrentQiPerSec)}/s  |  Pills: {cultivation.breakthroughPills}";
            if (txtDantianProgress != null)
                txtDantianProgress.text = $"Dantian: {NumberFormatter.Format(cultivation.currentDantianQi)} / {NumberFormatter.Format(cultivation.CurrentDantianCap)}";
            if (imgDantianFill != null)
                imgDantianFill.fillAmount = (float)System.Math.Min(1.0, cultivation.currentDantianQi / System.Math.Max(1.0, cultivation.CurrentDantianCap));

            if (btnCalmingPill != null)
            {
                bool showCalm = cultivation.IsInMeridianRecovery;
                btnCalmingPill.gameObject.SetActive(showCalm);
                if (showCalm && txtCalmingPill != null)
                {
                    txtCalmingPill.text = cultivation.calmingPills > 0
                        ? $"USE CALMING PILL ({cultivation.calmingPills})"
                        : "SKIP RECOVERY (50 JADE)";
                }
            }
        }
    }
}
