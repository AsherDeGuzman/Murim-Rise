using System.Text;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.UI
{
    /// <summary>
    /// Milestone M2 Complete Five-Tab Portrait UI Shell, Offline Claim Scroll,
    /// Quiet Village NPC Dialogue Card, and Top-Right Slide-Out Drawer.
    /// </summary>
    public class M2VerticalSliceUiController : MonoBehaviour
    {
        [Header("Core Systems")]
        public CultivationManager cultivation;
        public MurimVerticalSliceState state;
        public HeroController hero;
        public ArenaEncounterManager encounter;
        public FactionThemeManager themeManager;

        [Header("5 Bottom Tab Panels (Index 2 = Arena has no full overlay)")]
        public GameObject panelCharacter;
        public GameObject panelPavilion;
        public GameObject panelOrganization;
        public GameObject panelWorld;
        public Image[] navTabBackgrounds;

        [Header("Quick-Action Bar Additions (M2)")]
        public Text txtQuestTracker;
        public Button btnHealPill;
        public Text txtHealPillLabel;
        public Button btnOfflineChest;
        public GameObject offlineChestRedDot;
        public Button btnNpcVillageElder;
        public Button btnNpcOrthodoxEnvoy;
        public Button btnNpcCultEmissary;

        [Header("Character Tab Widgets")]
        public Text txtCharPillarsSummary;
        public Text txtCharEquipSummary;
        public Button btnUpMeridianDu;
        public Button btnUpMeridianRen;
        public Button btnUpTechnique;
        public Button btnUpSword;
        public Button btnUpRobe;

        [Header("Pavilion Tab Widgets")]
        public Text txtPavilionBannerInfo;
        public Text txtPavilionInventory;
        public Button btnPull1x;
        public Button btnPull10x;
        public Button btnCraftBtPill;
        public Button btnCraftCalmPill;
        public Button btnCraftHealPill;

        [Header("Organization Tab Widgets")]
        public Text txtOrgStatus;
        public Text txtOrthodoxChecklist;
        public Text txtCultChecklist;
        public Text txtAll11OrgsPreview;
        public Button btnLaunchBanditChiefTrial;
        public Button btnSwearOrthodox;
        public Button btnLaunchBloodCrucible;
        public Button btnSwearCult;

        [Header("World Tab Widgets")]
        public Text txtWorldTruceStatus;
        public Image imgWorldTruceFill;
        public Text txtInvestigationBoard;

        [Header("Ink-Wash Offline Claim Scroll Modal")]
        public GameObject offlineScrollModal;
        public Text txtOfflineScrollBody;
        public Button btnClaimOfflineScroll;
        public Button btnCloseOfflineScroll;

        [Header("NPC Manhwa Bust Dialogue Modal")]
        public GameObject npcDialogueModal;
        public Image imgNpcPortrait;
        public Text txtNpcName;
        public Text txtNpcRole;
        public Text txtNpcBody;
        public Button btnCloseNpcModal;
        public QuietVillageNpc[] villageNpcs;

        [Header("Top-Right Slide-Out Drawer (Friends, Mail, Rankings, Collection, Settings)")]
        public Button btnOpenDrawer;
        public GameObject slideOutDrawerPanel;
        public Button btnCloseDrawer;
        public Text txtDrawerBody;
        public Button btnDrawerClaimMail;
        public Button btnDrawerSimOffline;
        public Button btnDrawerToggleFastPace;
        public Text txtDrawerPaceLabel;

        private int _activeTabIndex = 2; // 2 = Arena (Center Home)

        private void Start()
        {
            WireButtons();

            if (state != null)
            {
                state.OnVerticalSliceChanged += RefreshAllPanels;
                state.OnFactionJoined += _ =>
                {
                    MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxFactionSworn, 0.95f);
                    RefreshAllPanels();
                };
            }
            if (cultivation != null) cultivation.OnStateChanged += RefreshAllPanels;

            SelectTab(2);
            RefreshAllPanels();

            // Show Ink-Wash Offline Claim Scroll cleanly on startup if offline gains are waiting!
            if (state != null && state.pendingOfflineSummary != null && offlineScrollModal != null)
            {
                OpenOfflineScrollModal();
            }
        }

        private void WireButtons()
        {
            if (btnHealPill != null) btnHealPill.onClick.AddListener(() => { hero?.TryUseHealingPill(); RefreshAllPanels(); });
            if (btnOfflineChest != null) btnOfflineChest.onClick.AddListener(OpenOfflineScrollModal);

            if (btnUpMeridianDu != null) btnUpMeridianDu.onClick.AddListener(() => state?.TryUpgradeMeridian(true));
            if (btnUpMeridianRen != null) btnUpMeridianRen.onClick.AddListener(() => state?.TryUpgradeMeridian(false));
            if (btnUpTechnique != null) btnUpTechnique.onClick.AddListener(() => state?.TryUpgradeTechnique());
            if (btnUpSword != null) btnUpSword.onClick.AddListener(() => state?.TryUpgradeEquipment(true));
            if (btnUpRobe != null) btnUpRobe.onClick.AddListener(() => state?.TryUpgradeEquipment(false));

            if (btnPull1x != null) btnPull1x.onClick.AddListener(() => state?.TryPrototypeGachaPull(1));
            if (btnPull10x != null) btnPull10x.onClick.AddListener(() => state?.TryPrototypeGachaPull(10));
            if (btnCraftBtPill != null) btnCraftBtPill.onClick.AddListener(() => state?.TryCraftPill("breakthrough"));
            if (btnCraftCalmPill != null) btnCraftCalmPill.onClick.AddListener(() => state?.TryCraftPill("calming"));
            if (btnCraftHealPill != null) btnCraftHealPill.onClick.AddListener(() => state?.TryCraftPill("healing"));

            if (btnLaunchBanditChiefTrial != null) btnLaunchBanditChiefTrial.onClick.AddListener(() =>
            {
                SelectTab(2);
                encounter?.TryStartOrthodoxBanditChiefTrial();
            });
            if (btnSwearOrthodox != null) btnSwearOrthodox.onClick.AddListener(() => state?.TrySwearAllegiance(FactionId.OrthodoxAlliance));

            if (btnLaunchBloodCrucible != null) btnLaunchBloodCrucible.onClick.AddListener(() =>
            {
                SelectTab(2);
                encounter?.TryStartCultBloodCrucibleTrial();
            });
            if (btnSwearCult != null) btnSwearCult.onClick.AddListener(() => state?.TrySwearAllegiance(FactionId.HeavenlyDemonCult));

            if (btnClaimOfflineScroll != null) btnClaimOfflineScroll.onClick.AddListener(() =>
            {
                if (state != null && state.ClaimOfflineScroll())
                {
                    MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxQiRefine, 0.9f);
                    if (offlineScrollModal != null) offlineScrollModal.SetActive(false);
                }
            });
            if (btnCloseOfflineScroll != null) btnCloseOfflineScroll.onClick.AddListener(() => { if (offlineScrollModal != null) offlineScrollModal.SetActive(false); });

            if (btnNpcVillageElder != null) btnNpcVillageElder.onClick.AddListener(() => OpenNpcDialogue(0));
            if (btnNpcOrthodoxEnvoy != null) btnNpcOrthodoxEnvoy.onClick.AddListener(() => OpenNpcDialogue(1));
            if (btnNpcCultEmissary != null) btnNpcCultEmissary.onClick.AddListener(() => OpenNpcDialogue(2));
            if (btnCloseNpcModal != null) btnCloseNpcModal.onClick.AddListener(() => { if (npcDialogueModal != null) npcDialogueModal.SetActive(false); });

            if (btnOpenDrawer != null) btnOpenDrawer.onClick.AddListener(() =>
            {
                if (slideOutDrawerPanel != null) slideOutDrawerPanel.SetActive(!slideOutDrawerPanel.activeSelf);
                RefreshDrawerText();
            });
            if (btnCloseDrawer != null) btnCloseDrawer.onClick.AddListener(() => { if (slideOutDrawerPanel != null) slideOutDrawerPanel.SetActive(false); });
            if (btnDrawerClaimMail != null) btnDrawerClaimMail.onClick.AddListener(() => { state?.TryClaimWelcomeMail(); RefreshDrawerText(); });
            if (btnDrawerSimOffline != null) btnDrawerSimOffline.onClick.AddListener(() =>
            {
                state?.SimulateOfflineTimeHours(2.0);
                if (slideOutDrawerPanel != null) slideOutDrawerPanel.SetActive(false);
                OpenOfflineScrollModal();
            });
            if (btnDrawerToggleFastPace != null) btnDrawerToggleFastPace.onClick.AddListener(() =>
            {
                if (cultivation != null)
                {
                    cultivation.prototypeQiGainMultiplier = cultivation.prototypeQiGainMultiplier > 1.5f ? 1.0f : 8.0f;
                    RefreshDrawerText();
                }
            });
        }

        public void SelectTab(int tabIndex)
        {
            _activeTabIndex = Mathf.Clamp(tabIndex, 0, 4);
            if (panelCharacter != null) panelCharacter.SetActive(_activeTabIndex == 0);
            if (panelPavilion != null) panelPavilion.SetActive(_activeTabIndex == 1);
            if (panelOrganization != null) panelOrganization.SetActive(_activeTabIndex == 3);
            if (panelWorld != null) panelWorld.SetActive(_activeTabIndex == 4);

            if (navTabBackgrounds != null)
            {
                Color activeCol = themeManager != null ? themeManager.CurrentSecondary : new Color(0.55f, 0.42f, 0.22f, 0.96f);
                Color idleCol = new Color(0.12f, 0.12f, 0.12f, 0.94f);
                for (int i = 0; i < navTabBackgrounds.Length; i++)
                {
                    if (navTabBackgrounds[i] != null)
                        navTabBackgrounds[i].color = (i == _activeTabIndex) ? activeCol : idleCol;
                }
            }
            RefreshAllPanels();
        }

        private void OpenOfflineScrollModal()
        {
            if (offlineScrollModal == null || state == null) return;
            if (state.pendingOfflineSummary == null)
                state.SimulateOfflineTimeHours(0.5); // Let tester inspect scroll anytime!

            var s = state.pendingOfflineSummary;
            int mins = Mathf.Max(1, Mathf.FloorToInt((float)(s.cappedSeconds / 60.0)));
            string timeLabel = mins >= 60 ? $"{mins / 60}h {mins % 60}m" : $"{mins}m";

            if (txtOfflineScrollBody != null)
            {
                txtOfflineScrollBody.text =
                    $"TIME MEDITATED:  {timeLabel}  (Cap: {s.capHours:0}h)\n\n" +
                    $"• Internal Energy (Qi):   +{NumberFormatter.Format(s.qiEarned)} Qi\n" +
                    $"• Quiet Village Silver:   +{NumberFormatter.Format(s.silverEarned)} Ag\n" +
                    $"• Idle Gathered Herbs:    +{s.herbsFound} Dew Lotus\n" +
                    $"• VIP / Jade Card Bonus:  +{s.vipBonusPercent:0}%\n\n" +
                    "Server-authoritative timestamp simulation ready for M3 backend sync.";
            }

            offlineScrollModal.SetActive(true);
            MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxScrollOpen, 0.9f);
        }

        private void OpenNpcDialogue(int npcIndex)
        {
            if (npcDialogueModal == null || villageNpcs == null || npcIndex < 0 || npcIndex >= villageNpcs.Length) return;
            var npc = villageNpcs[npcIndex];
            if (npc == null) return;

            if (imgNpcPortrait != null) imgNpcPortrait.sprite = npc.portraitSprite;
            if (txtNpcName != null) txtNpcName.text = npc.npcName;
            if (txtNpcRole != null) txtNpcRole.text = npc.npcRoleTitle;
            if (txtNpcBody != null) txtNpcBody.text = npc.dialogueLine;
            npcDialogueModal.SetActive(true);
            MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxScrollOpen, 0.75f);
        }

        private void Update()
        {
            if (state == null || hero == null) return;

            if (txtQuestTracker != null) txtQuestTracker.text = state.GetActiveQuestSummary();
            if (offlineChestRedDot != null) offlineChestRedDot.SetActive(state.pendingOfflineSummary != null);

            if (txtHealPillLabel != null)
            {
                bool locked = encounter != null && encounter.IsHealingLocked;
                txtHealPillLabel.text = locked ? "PILLS LOCKED!" : $"HEAL ({state.healingPills})";
                if (btnHealPill != null) btnHealPill.interactable = !locked && state.healingPills > 0;
            }
        }

        public void RefreshAllPanels()
        {
            if (state == null || cultivation == null) return;
            var stats = hero != null ? hero.GetEffectiveStats() : cultivation.GetCurrentStats();

            // 1. CHARACTER TAB
            if (txtCharPillarsSummary != null)
            {
                string facLabel = state.currentFaction == FactionId.OrthodoxAlliance ? "Orthodox Alliance (Jeongpa)"
                    : (state.currentFaction == FactionId.HeavenlyDemonCult ? "Heavenly Demon Cult (Ma-Gyo)" : "Unaffiliated — Quiet Village");
                txtCharPillarsSummary.text =
                    $"AFFILIATION: {facLabel}\n" +
                    $"1. CULTIVATION: {cultivation.GetFullRealmTitle()}  (+{NumberFormatter.Format(cultivation.CurrentQiPerSec)} Qi/s)\n" +
                    $"2. MERIDIANS ({(state.IsThirdRateOrHigher ? "UNLOCKED" : "LOCKED — Third-Rate")}): Du Lv.{state.meridianDuLevel} | Ren Lv.{state.meridianRenLevel}\n" +
                    $"3. MARTIAL MASTERY: Sword Prof Lv.{state.weaponProficiencyLevel} | Techniques Lv.{state.techniqueLevel} ({state.GetTechniqueDamageFactor():0.##}x)\n" +
                    $"4. MURIM STANDING: Reputation {state.murimReputation} | Manuals Owned: {state.totalManualsOwned}\n" +
                    $"EFFECTIVE STATS: HP {stats.maxHp:0} | ATK {stats.attack:0} | DEF {stats.defense:0} | CP {NumberFormatter.Format(stats.ComputeCombatPower())}";
            }
            if (txtCharEquipSummary != null)
            {
                txtCharEquipSummary.text =
                    $"WEAPON: Tempered Iron Jian +{state.swordUpgradeLevel} (+{state.swordUpgradeLevel * 18} ATK)\n" +
                    $"ARMOR: Quiet Village Frontier Robe +{state.robeUpgradeLevel} (+{state.robeUpgradeLevel * 120} HP)";
            }

            // 2. PAVILION TAB
            if (txtPavilionBannerInfo != null)
            {
                txtPavilionBannerInfo.text =
                    "PAVILION OF LOST ARTS — FEATURED ROTATION (Account-Bound)\n" +
                    "Published Rates: Mythic 1.20% | Legendary 4.80% | Epic 19.00% | Rare 75.00%\n" +
                    $"Hard Pity: Legendary {state.coreLegendaryPity}/50  |  Featured Mythic {state.featuredMythicPity}/100\n" +
                    $"{state.lastGachaPullSummary}\n" +
                    $"VIP PATRONAGE: VIP {cultivation.vipTier}/15 (Daily free drip reaches VIP 3 | Exchange Tax: 10% -> 5%)";
            }
            if (txtPavilionInventory != null)
            {
                string exGate = (state.IsThirdRateOrHigher && state.currentFaction != FactionId.Unaffiliated)
                    ? "UNLOCKED (M5 Exchange)"
                    : "LOCKED (Requires Third-Rate + Faction Trial)";
                txtPavilionInventory.text =
                    $"ALCHEMY FURNACE — Herbs (Idle Gathered): {state.herbDewLotus} Dew Lotus\n" +
                    $"Pills: {cultivation.breakthroughPills} Breakthrough | {cultivation.calmingPills} Calming | {state.healingPills} Healing\n" +
                    $"MARTIAL EXCHANGE SELLING: {exGate}";
            }

            // 3. ORGANIZATION TAB
            if (txtOrgStatus != null)
            {
                string status = state.currentFaction == FactionId.Unaffiliated
                    ? $"CURRENT: Quiet Village (Unaffiliated) — {(state.IsThirdRateOrHigher ? "Third-Rate Reached! Choose Your Path Below:" : "Reach Third-Rate Warrior to unlock Faction Trials!")}"
                    : $"SWORN FACTION: {(state.currentFaction == FactionId.OrthodoxAlliance ? "ORTHODOX ALLIANCE (JEONGPA) — Jade & Gold" : "HEAVENLY DEMON CULT (MA-GYO) — Obsidian & Crimson")}";
                txtOrgStatus.text = status;
            }
            if (txtOrthodoxChecklist != null)
            {
                txtOrthodoxChecklist.text =
                    "ORTHODOX ALLIANCE — THE LETTER OF MERIT\n" +
                    $"[{(state.IsThirdRateOrHigher ? "X" : " ")}] Reach Third-Rate Warrior\n" +
                    $"[{(state.hasRecommendationSeal ? "X" : " ")}] 3 Village Bounties: Scouts {state.bountyBanditScoutsDefeated}/3, Knives {state.bountyKnifeThrowersDefeated}/2, Bruiser {state.bountyHighwayBruisersDefeated}/1\n" +
                    $"[{(state.banditChiefDefeated ? "X" : " ")}] Defeat Quiet Village Bandit Chief (2.5D Boss Duel)";
            }
            if (txtCultChecklist != null)
            {
                txtCultChecklist.text =
                    "HEAVENLY DEMON CULT — THE BLOOD CRUCIBLE\n" +
                    $"[{(state.IsThirdRateOrHigher ? "X" : " ")}] Reach Third-Rate Warrior\n" +
                    $"[{(state.bloodCrucibleCleared ? "X" : " ")}] Survive 60s Solo Trial OR Defeat Cult Enforcer (NO Healing Pills Allowed!)";
            }
            if (txtAll11OrgsPreview != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("ALL 11 LAUNCH ORGANIZATIONS (M4 Entry Trials Preview):");
                sb.Append("Orthodox (7): Namgung • Mount Hua • Wudang • Shaolin • Tang • Zhuge • Beggars'\n");
                sb.Append("Demon Cult (4): Blood Hall • Shadow Hall • Asura Hall • Nether Hall");
                txtAll11OrgsPreview.text = sb.ToString();
            }

            // 4. WORLD TAB
            if (txtWorldTruceStatus != null)
                txtWorldTruceStatus.text = $"REGIONAL TRUCE METER: {state.TrucePhaseLabel.ToUpper()} ({state.regionalTruceMeterPercent:0}%)";
            if (imgWorldTruceFill != null)
                imgWorldTruceFill.fillAmount = Mathf.Clamp01(state.regionalTruceMeterPercent / 100f);

            if (txtInvestigationBoard != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("HEAVEN USURPING — INVESTIGATION BOARD (THE VACANT THRONES)");
                foreach (var c in state.investigationClues)
                {
                    if (c.unlocked)
                    {
                        string lead = state.currentFaction == FactionId.HeavenlyDemonCult ? c.cultLead : c.orthodoxLead;
                        sb.AppendLine($"• {c.title}: {lead}");
                    }
                    else
                    {
                        sb.AppendLine($"• [LOCKED] {c.title} — Join a Faction & escalate Truce to uncover.");
                    }
                }
                txtInvestigationBoard.text = sb.ToString();
            }

            RefreshDrawerText();
        }

        private void RefreshDrawerText()
        {
            if (txtDrawerBody == null || state == null || cultivation == null) return;
            txtDrawerBody.text =
                $"MAIL: {(state.welcomeMailClaimed ? "All mail claimed." : "1 Unread — Quiet Village Arrival Parcel (+1,500 Ag, +480 Jade, +10 Herbs)")}\n\n" +
                $"COLLECTION BOOK: {state.discoveredCollectionIds.Count} / 9 Entries Discovered\n" +
                "(Bandit Scout, Knife-Thrower, Bruiser, Gatekeeper, Bandit Chief, Cult Enforcer, 3 NPCs)\n\n" +
                $"RANKINGS PREVIEW: #1 Nameless Sword (CP 740K) | You: CP {NumberFormatter.Format(hero != null ? hero.GetEffectiveStats().ComputeCombatPower() : 600)}\n\n" +
                "FRIENDS: Online Guild & Co-op Shadow Front sync activates in M3/M5.";

            if (txtDrawerPaceLabel != null)
                txtDrawerPaceLabel.text = cultivation.prototypeQiGainMultiplier > 1.5f ? "QI PACE: 8x FAST TEST" : "QI PACE: 1x M0 PRODUCTION";
            if (btnDrawerClaimMail != null) btnDrawerClaimMail.interactable = !state.welcomeMailClaimed;
        }
    }
}
