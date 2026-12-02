using System.Collections.Generic;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.M2.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M2.UI
{
    /// <summary>
    /// M2 Pass 2/3/4 UI Toolkit Portrait HUD Presenter:
    /// Binds PortraitHud.uxml, CharacterPanel.uxml, FactionTrialModal.uxml, and StubTabPanels.uxml
    /// directly to CultivationManager (MurimRise.Core + IGameBackend), QuietVillageLoopManager,
    /// FactionEntryTrialManager, HeroController, and ThemeManager.
    /// </summary>
    public class PortraitHudPresenter : MonoBehaviour
    {
        [Header("UI Toolkit Assets")]
        public UIDocument uiDocument;
        public VisualTreeAsset characterPanelTemplate;
        public VisualTreeAsset factionTrialModalTemplate;
        public VisualTreeAsset stubTabPanelTemplate;

        [Header("Core Systems")]
        public CultivationManager cultivation;
        public QuietVillageLoopManager villageLoop;
        public FactionEntryTrialManager factionTrials;
        public ThemeManager themeManager;
        public OfflineClaimPresenter offlinePresenter;
        public HeroController hero;

        private VisualElement _root;
        private VisualElement _safeArea;
        private VisualElement _tabOverlayHost;
        private VisualElement _modalOverlayHost;
        private VisualElement _drawer;

        private Label _lblVip;
        private Label _lblRealm;
        private Label _lblCp;
        private Label _lblSilver;
        private Label _lblJade;
        private Label _lblTruce;
        private Label _lblQiPerSec;
        private Label _lblDantian;
        private VisualElement _dantianFill;
        private Label _lblQuest;
        private Label _lblChat;

        private Button _btnRefine;
        private Button _btnAutoMove;
        private Button _btnAutoSkills;
        private Button _btnSpeed;
        private Button[] _navTabs;

        private int _activeTabIndex = 2; // Center Arena tab default
        private readonly Queue<string> _chatLines = new Queue<string>();

        private void OnEnable()
        {
            BindUi();
        }

        private void Start()
        {
            if (_root == null) BindUi();
            ApplySafeArea();
            RefreshHud();
        }

        public void BindUi()
        {
            if (uiDocument == null || uiDocument.rootVisualElement == null) return;
            _root = uiDocument.rootVisualElement;

            _safeArea = _root.Q<VisualElement>("SafeAreaContainer");
            _tabOverlayHost = _root.Q<VisualElement>("TabOverlayHost");
            _modalOverlayHost = _root.Q<VisualElement>("ModalOverlayHost");
            _drawer = _root.Q<VisualElement>("TopRightDrawer");

            _lblVip = _root.Q<Label>("VipBadgeLabel");
            _lblRealm = _root.Q<Label>("RealmTitleLabel");
            _lblCp = _root.Q<Label>("CpLabel");
            _lblSilver = _root.Q<Label>("SilverLabel");
            _lblJade = _root.Q<Label>("JadeLabel");
            _lblTruce = _root.Q<Label>("TruceMeterLabel");
            _lblQiPerSec = _root.Q<Label>("QiPerSecLabel");
            _lblDantian = _root.Q<Label>("DantianLabel");
            _dantianFill = _root.Q<VisualElement>("DantianBarFill");
            _lblQuest = _root.Q<Label>("QuestTrackerLabel");
            _lblChat = _root.Q<Label>("ChatLogLabel");

            _btnRefine = _root.Q<Button>("BtnRefineBreakthrough");
            _btnAutoMove = _root.Q<Button>("BtnAutoMove");
            _btnAutoSkills = _root.Q<Button>("BtnAutoSkills");
            _btnSpeed = _root.Q<Button>("BtnSpeed");

            var btnS1 = _root.Q<Button>("BtnSkill1");
            var btnS2 = _root.Q<Button>("BtnSkill2");
            var btnS3 = _root.Q<Button>("BtnSkill3");
            if (btnS1 != null) btnS1.clicked += () => hero?.CastSkillSlash(true);
            if (btnS2 != null) btnS2.clicked += () => hero?.CastSkillDash();
            if (btnS3 != null) btnS3.clicked += () => hero?.CastTimedParry();

            if (_btnRefine != null) _btnRefine.clicked += OnRefineOrBreakthroughClicked;
            if (_btnAutoMove != null) _btnAutoMove.clicked += () => { hero?.ToggleAutoMove(); RefreshToggles(); };
            if (_btnAutoSkills != null) _btnAutoSkills.clicked += () => { hero?.ToggleAutoSkills(); RefreshToggles(); };
            if (_btnSpeed != null) _btnSpeed.clicked += () => { hero?.CycleBattleSpeed(); RefreshToggles(); };

            var btnOffline = _root.Q<Button>("BtnOfflineChest");
            if (btnOffline != null) btnOffline.clicked += () => offlinePresenter?.TriggerDebugFourHoursOffline();

            var btnBoss = _root.Q<Button>("BtnSpawnBanditChief");
            if (btnBoss != null) btnBoss.clicked += () => villageLoop?.SpawnBanditChief();

            var btnDrawerOpen = _root.Q<Button>("DrawerToggleBtn");
            var btnDrawerClose = _root.Q<Button>("BtnDrawerClose");
            var btnDrawerSim = _root.Q<Button>("BtnDrawerSimOffline");
            var btnDrawerTrials = _root.Q<Button>("BtnDrawerOpenTrials");
            if (btnDrawerOpen != null) btnDrawerOpen.clicked += () => _drawer?.RemoveFromClassList("hidden");
            if (btnDrawerClose != null) btnDrawerClose.clicked += () => _drawer?.AddToClassList("hidden");
            if (btnDrawerSim != null) btnDrawerSim.clicked += () => { _drawer?.AddToClassList("hidden"); offlinePresenter?.TriggerDebugFourHoursOffline(); };
            if (btnDrawerTrials != null) btnDrawerTrials.clicked += () => { _drawer?.AddToClassList("hidden"); OpenFactionTrialModal(); };

            _navTabs = new[]
            {
                _root.Q<Button>("TabCharacter"),
                _root.Q<Button>("TabPavilion"),
                _root.Q<Button>("TabArena"),
                _root.Q<Button>("TabOrganization"),
                _root.Q<Button>("TabWorld")
            };
            for (int i = 0; i < _navTabs.Length; i++)
            {
                int idx = i;
                if (_navTabs[i] != null)
                    _navTabs[i].clicked += () => SelectTab(idx);
            }

            if (offlinePresenter != null)
                offlinePresenter.Bind(_modalOverlayHost);

            if (cultivation != null) cultivation.OnLogMessage += PushChatLine;
            if (villageLoop != null) villageLoop.OnLogMessage += PushChatLine;
            if (factionTrials != null)
            {
                factionTrials.OnStatusMessage += PushChatLine;
                factionTrials.OnLoreClueTriggered += _ => OpenFactionTrialModal();
                factionTrials.OnFactionJoined += _ => RefreshHud();
            }

            RefreshToggles();
        }

        private void Update()
        {
            if (_root == null) return;
            RefreshHud();
        }

        private void ApplySafeArea()
        {
            if (_safeArea == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            float left = safe.xMin;
            float right = Screen.width - safe.xMax;
            float top = Screen.height - safe.yMax;
            float bottom = safe.yMin;
            _safeArea.style.paddingLeft = left;
            _safeArea.style.paddingRight = right;
            _safeArea.style.paddingTop = top;
            _safeArea.style.paddingBottom = bottom;
        }

        public void SelectTab(int tabIndex)
        {
            _activeTabIndex = Mathf.Clamp(tabIndex, 0, 4);
            if (_navTabs != null)
            {
                for (int i = 0; i < _navTabs.Length; i++)
                {
                    if (_navTabs[i] == null) continue;
                    if (i == _activeTabIndex) _navTabs[i].AddToClassList("nav-tab-btn--selected");
                    else _navTabs[i].RemoveFromClassList("nav-tab-btn--selected");
                }
            }

            if (_tabOverlayHost == null) return;
            _tabOverlayHost.Clear();

            if (_activeTabIndex == 2) // Center Arena tab: transparent live 2.5D view
            {
                _tabOverlayHost.AddToClassList("hidden");
                return;
            }

            if (_activeTabIndex == 0)
            {
                OpenCharacterPanel();
                return;
            }

            if (_activeTabIndex == 3)
            {
                OpenFactionTrialModal();
                return;
            }

            // Pavilion (1) & World (4): Clean M4-M6 Stub Panels
            string title = _activeTabIndex == 1 ? "PAVILION OF LOST ARTS" : "MURIM WORLD & INVESTIGATION";
            string body = _activeTabIndex == 1
                ? "Gacha Banners, VIP Patronage, Alchemy Furnace, Blacksmith Forge & Martial Exchange (M3 / M5)."
                : "Regional Truce Meter: Uneasy Peace | Investigation Board: Clue I (Poisoned Ledger) unlocks at Third-Rate.";
            ShowStubPanel(title, body, _activeTabIndex == 4);
        }

        private void OpenCharacterPanel()
        {
            if (_tabOverlayHost == null) return;
            _tabOverlayHost.Clear();
            VisualElement view = characterPanelTemplate != null ? characterPanelTemplate.Instantiate() : new VisualElement();
            _tabOverlayHost.Add(view);
            _tabOverlayHost.RemoveFromClassList("hidden");

            void RefreshCharacterView()
            {
                var lblStats = view.Q<Label>("CharStatsSummaryLabel");
                var lblWeapon = view.Q<Label>("CharEquippedWeaponLabel");
                var stats = villageLoop != null ? villageLoop.GetEffectiveStats() : (cultivation != null ? cultivation.GetCurrentStats() : new CombatStats());
                long cp = villageLoop != null ? villageLoop.GetLiveCombatPower() : stats.ComputeCombatPower();
                string realmTitle = cultivation != null ? cultivation.GetFullRealmTitle() : "Body Tempering • Early";
                if (lblStats != null)
                    lblStats.text = $"Realm: {realmTitle} | ATK: {stats.attack:0} | Crit: {stats.critRate:0.#}% | CP: {NumberFormatter.Format(cp)}";
                if (lblWeapon != null)
                    lblWeapon.text = $"Equipped Weapon: {(villageLoop != null && villageLoop.EquippedWeapon != null ? villageLoop.EquippedWeapon.displayName : "None")}";
            }

            var btnIron = view.Q<Button>("BtnEquipIronSword");
            var btnSaber = view.Q<Button>("BtnEquipTrainingSaber");
            var btnUnequip = view.Q<Button>("BtnUnequipWeapon");
            var btnClose = view.Q<Button>("BtnCloseCharacterPanel");

            if (btnIron != null) btnIron.clicked += () => { if (villageLoop != null) villageLoop.EquipWeapon(villageLoop.ironSword); RefreshCharacterView(); };
            if (btnSaber != null) btnSaber.clicked += () => { if (villageLoop != null) villageLoop.EquipWeapon(villageLoop.trainingSaber); RefreshCharacterView(); };
            if (btnUnequip != null) btnUnequip.clicked += () => { villageLoop?.UnequipWeapon(); RefreshCharacterView(); };
            if (btnClose != null) btnClose.clicked += () => SelectTab(2);

            RefreshCharacterView();
        }

        public void OpenFactionTrialModal()
        {
            if (_tabOverlayHost == null) return;
            _tabOverlayHost.Clear();
            VisualElement view = factionTrialModalTemplate != null ? factionTrialModalTemplate.Instantiate() : new VisualElement();
            _tabOverlayHost.Add(view);
            _tabOverlayHost.RemoveFromClassList("hidden");

            var lblClue = view.Q<Label>("Clue01BannerLabel");
            var lblStatus = view.Q<Label>("FactionTrialStatusLabel");
            if (lblClue != null && factionTrials != null && factionTrials.clue01PoisonedLedger != null)
                lblClue.text = $"{factionTrials.clue01PoisonedLedger.title}: {factionTrials.clue01PoisonedLedger.summaryText}";
            if (lblStatus != null && factionTrials != null)
            {
                lblStatus.text = $"Faction: {factionTrials.JoinedFaction} | Orthodox Bounties: {factionTrials.OrthodoxBountiesCompleted}/3 | " +
                                 $"Bandit Chief: {(factionTrials.BanditChiefDefeated ? "Cleared" : "Pending")} | " +
                                 $"Blood Crucible: {(factionTrials.ActiveTrial == FactionTrialState.CultBloodCrucibleActive ? $"{factionTrials.BloodCrucibleRemainingSec:0}s (NO PILLS)" : "Ready")}";
            }

            var btnOrth = view.Q<Button>("BtnStartOrthodoxTrial");
            var btnCult = view.Q<Button>("BtnStartCultTrial");
            var btnClose = view.Q<Button>("BtnCloseFactionModal");

            if (btnOrth != null) btnOrth.clicked += () => { factionTrials?.StartOrthodoxLetterOfMeritTrial(); SelectTab(2); };
            if (btnCult != null) btnCult.clicked += () => { factionTrials?.StartCultBloodCrucibleTrial(); SelectTab(2); };
            if (btnClose != null) btnClose.clicked += () => SelectTab(2);
        }

        private void ShowStubPanel(string title, string desc, bool showTrialShortcut)
        {
            if (_tabOverlayHost == null) return;
            VisualElement view = stubTabPanelTemplate != null ? stubTabPanelTemplate.Instantiate() : new VisualElement();
            _tabOverlayHost.Add(view);
            _tabOverlayHost.RemoveFromClassList("hidden");

            var lblTitle = view.Q<Label>("StubTabTitle");
            var lblDesc = view.Q<Label>("StubTabDescription");
            var btnAct = view.Q<Button>("BtnStubAction");
            var btnClose = view.Q<Button>("BtnCloseStubPanel");

            if (lblTitle != null) lblTitle.text = title;
            if (lblDesc != null) lblDesc.text = desc;
            if (btnAct != null)
            {
                if (showTrialShortcut)
                {
                    btnAct.RemoveFromClassList("hidden");
                    btnAct.clicked += OpenFactionTrialModal;
                }
                else btnAct.AddToClassList("hidden");
            }
            if (btnClose != null) btnClose.clicked += () => SelectTab(2);
        }

        private void OnRefineOrBreakthroughClicked()
        {
            if (cultivation == null) return;
            if (cultivation.IsInMeridianRecovery)
            {
                cultivation.TryUseCalmingPill();
                return;
            }
            if (cultivation.IsAtPeakSubStage)
            {
                cultivation.CompleteMajorBreakthroughVictory();
            }
            else
            {
                cultivation.TryRefineSubStage();
            }
        }

        private void RefreshToggles()
        {
            if (hero == null) return;
            if (_btnAutoMove != null)
            {
                _btnAutoMove.text = hero.autoMoveEnabled ? "AUTO MOVE: ON" : "AUTO MOVE: OFF";
                _btnAutoMove.EnableInClassList("toggle-btn--active", hero.autoMoveEnabled);
            }
            if (_btnAutoSkills != null)
            {
                _btnAutoSkills.text = hero.autoSkillsEnabled ? "AUTO SKILL: ON" : "AUTO SKILL: OFF";
                _btnAutoSkills.EnableInClassList("toggle-btn--active", hero.autoSkillsEnabled);
            }
            if (_btnSpeed != null)
            {
                _btnSpeed.text = $"{hero.CurrentSpeedMultiplier:0}x SPEED";
            }
        }

        private void RefreshHud()
        {
            if (cultivation == null) return;

            if (_lblVip != null) _lblVip.text = $"VIP {cultivation.vipTier}";
            if (_lblRealm != null) _lblRealm.text = cultivation.GetFullRealmTitle();
            if (_lblSilver != null) _lblSilver.text = $"Silver: {NumberFormatter.Format(cultivation.silver)}";
            if (_lblJade != null) _lblJade.text = $"Jade: {NumberFormatter.Format(cultivation.boundJade)}";

            long cp = villageLoop != null ? villageLoop.GetLiveCombatPower() : cultivation.GetCurrentStats().ComputeCombatPower();
            if (_lblCp != null) _lblCp.text = $"CP {NumberFormatter.Format(cp)}";

            if (_lblQiPerSec != null) _lblQiPerSec.text = $"Qi/sec: +{NumberFormatter.Format(cultivation.CurrentQiPerSec)}/s";
            if (_lblDantian != null) _lblDantian.text = $"Dantian: {NumberFormatter.Format(cultivation.currentDantianQi)} / {NumberFormatter.Format(cultivation.CurrentDantianCap)}";

            if (_dantianFill != null)
            {
                float pct = Mathf.Clamp01((float)(cultivation.currentDantianQi / System.Math.Max(1.0, cultivation.CurrentDantianCap))) * 100f;
                _dantianFill.style.width = Length.Percent(pct);
            }

            if (_btnRefine != null)
            {
                if (cultivation.IsAtRealmCap) _btnRefine.text = "SAINT\nCAP";
                else if (cultivation.IsInMeridianRecovery) _btnRefine.text = $"RECOVER\n{Mathf.CeilToInt(cultivation.meridianRecoveryRemainingSec)}s";
                else if (cultivation.IsAtPeakSubStage) _btnRefine.text = cultivation.CanAttemptBreakthroughTrial ? "BREAK\nTRIAL!" : "FILL QI";
                else _btnRefine.text = cultivation.CanRefineSubStage ? "REFINE\nREADY!" : $"REFINE\n{NumberFormatter.Format(cultivation.CurrentRefineSilverCost)} Ag";
            }

            if (_lblTruce != null && factionTrials != null)
            {
                if (factionTrials.ActiveTrial == FactionTrialState.CultBloodCrucibleActive)
                    _lblTruce.text = $"BLOOD CRUCIBLE: {factionTrials.BloodCrucibleRemainingSec:0}s LEFT (NO PILLS!)";
                else
                    _lblTruce.text = $"QUIET VILLAGE • FACTION: {factionTrials.JoinedFaction.ToString().ToUpper()}";
            }

            if (_lblQuest != null && villageLoop != null && villageLoop.ActiveEnemy != null)
            {
                _lblQuest.text = $"Target: {villageLoop.ActiveEnemy.displayName} | Kills: {villageLoop.RoutineKillsCompleted}";
            }
        }

        private void PushChatLine(string line)
        {
            _chatLines.Enqueue("• " + line);
            while (_chatLines.Count > 2) _chatLines.Dequeue();
            if (_lblChat != null) _lblChat.text = string.Join("\n", _chatLines);
        }
    }
}
