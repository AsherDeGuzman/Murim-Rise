using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.Organizations;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.UI
{
    /// <summary>
    /// Milestone M4 Organization Hub, 11-Organization Entry Trial Browser,
    /// Sect Transfer / Cross-Faction Escape Gauntlet Betrayal Hall,
    /// and Live Combat Strip Skill Icon/Name Swapper!
    /// </summary>
    public class M4OrganizationAndBetrayalUi : MonoBehaviour
    {
        [Header("Core References")]
        public OrganizationManager orgManager;
        public MurimVerticalSliceState verticalState;
        public HeroController hero;
        public M2VerticalSliceUiController m2Ui;

        [Header("Live Combat Strip Dynamic Skill 1 & Skill 2 Widgets")]
        public Image imgHudSkill1Icon;
        public Text txtHudSkill1Caption;
        public Button btnHudSkill2;
        public Image imgHudSkill2Icon;
        public Image imgHudSkill2Cooldown;
        public Text txtHudSkill2Caption;
        public Sprite defaultSlashIcon;
        public Sprite defaultSkill2Icon;
        public Text txtOrgTrialBannerOverlay;
        public GameObject orgTrialBannerObj;

        [Header("ORG Tab 3 Sub-Tabs")]
        public Button btnSubFactionTrials;
        public Button btnSubElevenOrgs;
        public Button btnSubBetrayalHall;
        public GameObject subPanelFactionTrials;
        public GameObject subPanelElevenOrgs;
        public GameObject subPanelBetrayalHall;

        [Header("All 11 Organizations Roster & Detail Card")]
        public Button[] orgSelectButtons = new Button[11];
        public Image imgSelectedOrgCrest;
        public Image imgSelectedSkill1Icon;
        public Image imgSelectedSkill2Icon;
        public Text txtSelectedOrgHeader;
        public Text txtSelectedOrgDetails;
        public Button btnStartOrgEntryTrial;
        public Text txtStartOrgTrialLabel;

        [Header("Betrayal & Sect Transfer Hall")]
        public Text txtBetrayalStatus;
        public Button btnSectTransfer;
        public Button btnFactionBetrayal;
        public Button btnCycleSeasonWeek;
        public Text txtSeasonWeekLabel;
        public Button btnToggleLeaderGuard;
        public Text txtLeaderGuardLabel;
        public Button btnResetCooldownDebug;

        private OrganizationId _inspectedOrg = OrganizationId.Namgung;

        private void Start()
        {
            WireButtons();
            if (orgManager != null) orgManager.OnOrgStateChanged += RefreshM4Ui;
            if (verticalState != null) verticalState.OnVerticalSliceChanged += RefreshM4Ui;
            SelectOrgSubTab(1); // Show the 11 Organizations showcase right away when opening ORG!
            RefreshM4Ui();
        }

        private void WireButtons()
        {
            if (btnHudSkill2 != null) btnHudSkill2.onClick.AddListener(() => hero?.CastSignatureSkill2(true));

            if (btnSubFactionTrials != null) btnSubFactionTrials.onClick.AddListener(() => SelectOrgSubTab(0));
            if (btnSubElevenOrgs != null) btnSubElevenOrgs.onClick.AddListener(() => SelectOrgSubTab(1));
            if (btnSubBetrayalHall != null) btnSubBetrayalHall.onClick.AddListener(() => SelectOrgSubTab(2));

            for (int i = 0; i < orgSelectButtons.Length; i++)
            {
                OrganizationId oid = (OrganizationId)(i + 1);
                if (orgSelectButtons[i] != null)
                    orgSelectButtons[i].onClick.AddListener(() => { _inspectedOrg = oid; RefreshM4Ui(); });
            }

            if (btnStartOrgEntryTrial != null) btnStartOrgEntryTrial.onClick.AddListener(() =>
            {
                if (orgManager != null && orgManager.TryStartOrganizationEntryTrial(_inspectedOrg))
                    m2Ui?.SelectTab(2); // Switch straight to live 2.5D Arena!
            });

            if (btnSectTransfer != null) btnSectTransfer.onClick.AddListener(() => orgManager?.TrySectTransferRelease());
            if (btnFactionBetrayal != null) btnFactionBetrayal.onClick.AddListener(() =>
            {
                if (orgManager != null && orgManager.TryInitiateFactionBetrayal())
                    m2Ui?.SelectTab(2); // Switch straight into 2.5D Escape Gauntlet!
            });

            if (btnCycleSeasonWeek != null) btnCycleSeasonWeek.onClick.AddListener(() =>
            {
                if (orgManager != null)
                {
                    orgManager.currentSeasonWeek = (orgManager.currentSeasonWeek % 4) + 1;
                    RefreshM4Ui();
                }
            });

            if (btnToggleLeaderGuard != null) btnToggleLeaderGuard.onClick.AddListener(() =>
            {
                if (orgManager != null)
                {
                    orgManager.isSittingFactionLeader = !orgManager.isSittingFactionLeader;
                    RefreshM4Ui();
                }
            });

            if (btnResetCooldownDebug != null) btnResetCooldownDebug.onClick.AddListener(() =>
            {
                if (orgManager != null)
                {
                    orgManager.transferCooldownDays = 0;
                    orgManager.clanMerit += 5000;
                    RefreshM4Ui();
                }
            });
        }

        public void SelectOrgSubTab(int idx)
        {
            if (subPanelFactionTrials != null) subPanelFactionTrials.SetActive(idx == 0);
            if (subPanelElevenOrgs != null) subPanelElevenOrgs.SetActive(idx == 1);
            if (subPanelBetrayalHall != null) subPanelBetrayalHall.SetActive(idx == 2);
            RefreshM4Ui();
        }

        private void Update()
        {
            if (hero != null && imgHudSkill2Cooldown != null)
            {
                imgHudSkill2Cooldown.fillAmount = Mathf.Clamp01(hero.skill2CooldownRemaining / Mathf.Max(1f, hero.ActiveSkill2MaxCd));
            }
            if (orgTrialBannerObj != null && orgManager != null)
            {
                bool show = orgManager.IsOrgTrialOrGauntletRunning && !string.IsNullOrEmpty(orgManager.activeTrialObjectiveText);
                orgTrialBannerObj.SetActive(show);
                if (show && txtOrgTrialBannerOverlay != null)
                    txtOrgTrialBannerOverlay.text = orgManager.activeTrialObjectiveText;
            }
        }

        public void RefreshM4Ui()
        {
            if (orgManager == null) return;

            // 1. Update Live Combat Strip Skill 1 & Skill 2 Icons/Labels to match active Organization!
            var activeKit = orgManager.CurrentKit;
            if (activeKit != null)
            {
                if (imgHudSkill1Icon != null) imgHudSkill1Icon.sprite = orgManager.GetOrgSkillIcon(activeKit.id, 1);
                if (txtHudSkill1Caption != null) txtHudSkill1Caption.text = ShortCap(activeKit.skill1Name) + " [1]";
                if (imgHudSkill2Icon != null) imgHudSkill2Icon.sprite = orgManager.GetOrgSkillIcon(activeKit.id, 2);
                if (txtHudSkill2Caption != null) txtHudSkill2Caption.text = ShortCap(activeKit.skill2Name) + " [2]";
                if (btnHudSkill2 != null) btnHudSkill2.interactable = true;
            }
            else
            {
                if (imgHudSkill1Icon != null && defaultSlashIcon != null) imgHudSkill1Icon.sprite = defaultSlashIcon;
                if (txtHudSkill1Caption != null) txtHudSkill1Caption.text = "SLASH [1]";
                if (imgHudSkill2Icon != null && defaultSkill2Icon != null) imgHudSkill2Icon.sprite = defaultSkill2Icon;
                if (txtHudSkill2Caption != null) txtHudSkill2Caption.text = "ORG S2 [2]";
                if (btnHudSkill2 != null) btnHudSkill2.interactable = false;
            }

            // 2. Refresh Inspected Organization Detail Card (All 11 Organizations!)
            var sel = OrganizationCatalog.Get(_inspectedOrg);
            if (sel != null)
            {
                if (imgSelectedOrgCrest != null) imgSelectedOrgCrest.sprite = orgManager.GetOrgCrest(sel.id);
                if (imgSelectedSkill1Icon != null) imgSelectedSkill1Icon.sprite = orgManager.GetOrgSkillIcon(sel.id, 1);
                if (imgSelectedSkill2Icon != null) imgSelectedSkill2Icon.sprite = orgManager.GetOrgSkillIcon(sel.id, 2);

                string facTag = sel.faction == FactionId.OrthodoxAlliance ? "ORTHODOX ALLIANCE (JEONGPA)" : "HEAVENLY DEMON CULT (MA-GYO)";
                string memberTag = orgManager.currentOrg == sel.id ? $"  [YOUR ORG • {orgManager.orgRankTitle}]" : "";
                if (txtSelectedOrgHeader != null) txtSelectedOrgHeader.text = $"{sel.displayName.ToUpper()} — {facTag}{memberTag}";

                if (txtSelectedOrgDetails != null)
                {
                    txtSelectedOrgDetails.text =
                        $"IDENTITY: {sel.combatIdentity}   |   CLAN MERIT: {orgManager.clanMerit}\n" +
                        $"PASSIVE — {sel.passiveName}: {sel.passiveDesc}\n" +
                        $"SKILL 1 — {sel.skill1Name} ({sel.skill1Cd:0}s): {sel.skill1Desc}\n" +
                        $"SKILL 2 — {sel.skill2Name} ({sel.skill2Cd:0}s): {sel.skill2Desc}\n" +
                        $"ENTRY TRIAL: {sel.entryRequirementText}";
                }

                if (txtStartOrgTrialLabel != null)
                {
                    txtStartOrgTrialLabel.text = orgManager.currentOrg == sel.id
                        ? $"ACTIVE ORGANIZATION ({orgManager.orgRankTitle})"
                        : $"START {sel.displayName.ToUpper()} ENTRY TRIAL";
                }
            }

            // 3. Refresh Betrayal & Sect Transfer Hall
            if (txtBetrayalStatus != null && verticalState != null)
            {
                string facStr = verticalState.currentFaction.ToString();
                string orgStr = activeKit != null ? $"{activeKit.displayName} ({orgManager.orgRankTitle})" : "None";
                string weekLock = orgManager.currentSeasonWeek >= 3 ? "LOCKED (War/Resolution Week)" : "OPEN (Preparation/Escalation)";
                long betrayCost = orgManager.isUnderdogRivalFaction ? 1200 : 2400;
                txtBetrayalStatus.text =
                    $"CURRENT FACTION: {facStr}  |  ORG: {orgStr}\n" +
                    $"OATHBREAKER STATUS: {(orgManager.isApostate ? $"[APOSTATE] ({orgManager.apostateDaysRemaining}d — Opt-in Rivalry Bounty)" : "Loyal")}\n" +
                    $"SEASON WEEK {orgManager.currentSeasonWeek}/4 BETRAYAL WINDOW: {weekLock}\n" +
                    $"TRANSFER COOLDOWN: {orgManager.transferCooldownDays}d  |  CLAN MERIT: {orgManager.clanMerit}\n" +
                    $"• SECT TRANSFER (Same Faction): Severance Edict (5,000 Merit or 800 Jade) + 10d CD\n" +
                    $"• FACTION BETRAYAL (Alliance <-> Cult): {betrayCost} Jade (Underdog 50% off) + 2.5D Escape Gauntlet + 30d CD\n" +
                    "• PAID PROGRESS PROTECTION: Realm, Qi, Meridians, Gear, VIP, Gacha Manuals & Mythic Weapons 100% PRESERVED!";
            }

            if (txtSeasonWeekLabel != null)
                txtSeasonWeekLabel.text = $"TEST SEASON WEEK: W{orgManager.currentSeasonWeek} ({(orgManager.currentSeasonWeek >= 3 ? "LOCKED" : "OPEN")})";
            if (txtLeaderGuardLabel != null)
                txtLeaderGuardLabel.text = orgManager.isSittingFactionLeader ? "LEADER GUARD: SITTING (BLOCKED)" : "LEADER GUARD: NOT LEADER";
        }

        private static string ShortCap(string fullName)
        {
            var sp = fullName.Split(' ');
            string w = sp[sp.Length - 1].ToUpperInvariant();
            return w.Length > 7 ? w.Substring(0, 7) : w;
        }
    }
}
