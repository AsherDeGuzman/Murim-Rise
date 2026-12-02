using System;
using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.M2.UI;
using MurimRise.M4.Organizations;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M4.UI
{
    /// <summary>
    /// M4 Pass 4 Organization Hub & Recruitment Hall UI Toolkit Presenter:
    /// - Recruitment Hall: faction-filtered browsing, entry requirement inspection, live VFX preview
    /// - Member Hub: Org Rank (Outer Disciple/Initiate..Elder/General), contribution tokens, Contribution Shop
    /// - Betrayal & Transfer Hall: Sect Transfer vs Cross-Faction Betrayal confirmation, War Week lock display, Paid Progress Protection
    /// </summary>
    public class OrganizationHubPresenter : MonoBehaviour
    {
        [Header("Catalog & Systems")]
        public OrganizationConfigSO[] all11Organizations;
        public ModularCharacterAppearance characterAppearance;
        public OrganizationSkillExecutor skillExecutor;
        public EscapeGauntletManager escapeGauntlet;
        public ThemeManager themeManager;
        public CultivationManager cultivation;

        [Header("Live Membership State")]
        public FactionThemeKind currentFaction = FactionThemeKind.Orthodox;
        public OrganizationConfigSO currentOrganization;
        public int orgRank = 1;
        public long contributionTokens = 6000;
        public int currentSeasonWeek = 1; // Weeks 3 & 4 lock betrayal!
        public bool isSittingLeader = false;
        public bool isApostate = false;

        public OrganizationConfigSO SelectedRecruitmentOrg { get; private set; }
        public event Action<OrganizationConfigSO> OnOrganizationJoined;
        public event Action<string> OnStatusMessage;

        private VisualElement _root;
        private VisualElement _recruitmentView;
        private VisualElement _memberHubView;
        private VisualElement _betrayalView;
        private Label _lblApostateBadge;
        private Label _lblSelectedOrgDetails;
        private Label _lblMemberOrg;
        private Label _lblMemberRank;
        private Label _lblWarLockStatus;
        private Label _lblOathbreakers;
        private ScrollView _orgListScroll;

        public List<OrganizationConfigSO> GetFactionEligibleOrganizations(FactionThemeKind faction)
        {
            var filtered = new List<OrganizationConfigSO>();
            if (all11Organizations == null) return filtered;

            foreach (var org in all11Organizations)
            {
                if (org == null) continue;
                if (faction == FactionThemeKind.Unaffiliated || org.faction == faction)
                    filtered.Add(org);
            }
            return filtered;
        }

        public void Bind(VisualElement hubRoot, Action onClose)
        {
            _root = hubRoot;
            if (_root == null) return;

            _recruitmentView = _root.Q<VisualElement>("RecruitmentHallView");
            _memberHubView = _root.Q<VisualElement>("MemberHubView");
            _betrayalView = _root.Q<VisualElement>("BetrayalHallView");
            _lblApostateBadge = _root.Q<Label>("ApostateBadgeLabel");
            _lblSelectedOrgDetails = _root.Q<Label>("SelectedOrgDetailsLabel");
            _lblMemberOrg = _root.Q<Label>("MemberOrgNameLabel");
            _lblMemberRank = _root.Q<Label>("MemberRankLabel");
            _lblWarLockStatus = _root.Q<Label>("WarWeekLockStatusLabel");
            _lblOathbreakers = _root.Q<Label>("OathbreakerBoardLabel");
            _orgListScroll = _root.Q<ScrollView>("RecruitmentOrgList");

            var btnRecruit = _root.Q<Button>("BtnSubTabRecruitment");
            var btnMember = _root.Q<Button>("BtnSubTabMemberHub");
            var btnBetray = _root.Q<Button>("BtnSubTabBetrayal");
            if (btnRecruit != null) btnRecruit.clicked += () => ShowSubTab(0);
            if (btnMember != null) btnMember.clicked += () => ShowSubTab(1);
            if (btnBetray != null) btnBetray.clicked += () => ShowSubTab(2);

            var btnPreview = _root.Q<Button>("BtnPreviewOrgVfx");
            var btnJoin = _root.Q<Button>("BtnJoinSelectedOrg");
            var btnShop = _root.Q<Button>("BtnClaimContributionShopPill");
            var btnTransfer = _root.Q<Button>("BtnConfirmSectTransfer");
            var btnStartBetray = _root.Q<Button>("BtnStartCrossFactionBetrayal");
            var btnClose = _root.Q<Button>("BtnCloseOrgHub");

            if (btnPreview != null) btnPreview.clicked += PreviewSelectedOrganization;
            if (btnJoin != null) btnJoin.clicked += () => JoinOrganization(SelectedRecruitmentOrg);
            if (btnShop != null) btnShop.clicked += RedeemContributionShopCalmingPill;
            if (btnTransfer != null) btnTransfer.clicked += () => TrySectTransfer(SelectedRecruitmentOrg);
            if (btnStartBetray != null) btnStartBetray.clicked += TryLaunchBetrayalGauntlet;
            if (btnClose != null) btnClose.clicked += () => onClose?.Invoke();

            PopulateRecruitmentList();
            RefreshView();
        }

        public void ShowSubTab(int index)
        {
            _recruitmentView?.EnableInClassList("hidden", index != 0);
            _memberHubView?.EnableInClassList("hidden", index != 1);
            _betrayalView?.EnableInClassList("hidden", index != 2);
            RefreshView();
        }

        public void PopulateRecruitmentList()
        {
            if (_orgListScroll == null) return;
            _orgListScroll.Clear();

            var eligible = GetFactionEligibleOrganizations(currentFaction);
            foreach (var org in eligible)
            {
                var captured = org;
                var btn = new Button(() =>
                {
                    SelectedRecruitmentOrg = captured;
                    RefreshView();
                })
                {
                    text = $"{org.displayName} ({org.primaryVfxHex}) — {org.passiveName}"
                };
                btn.AddToClassList("secondary-action-btn");
                _orgListScroll.Add(btn);
            }

            if (SelectedRecruitmentOrg == null && eligible.Count > 0)
                SelectedRecruitmentOrg = eligible[0];
        }

        public void PreviewSelectedOrganization()
        {
            if (SelectedRecruitmentOrg == null) return;
            characterAppearance?.ApplyOrganization(SelectedRecruitmentOrg);
            OnStatusMessage?.Invoke($"Previewing {SelectedRecruitmentOrg.displayName} VFX ({SelectedRecruitmentOrg.primaryVfxHex}) on shared 2D skeletal rig.");
        }

        public bool JoinOrganization(OrganizationConfigSO target)
        {
            if (target == null) return false;
            if (currentFaction != FactionThemeKind.Unaffiliated && target.faction != currentFaction)
            {
                OnStatusMessage?.Invoke($"Cannot join {target.displayName} — belongs to rival faction!");
                return false;
            }

            currentFaction = target.faction;
            currentOrganization = target;
            orgRank = 1;
            skillExecutor?.SetOrganization(target);
            themeManager?.ApplyTheme(currentFaction);
            OnOrganizationJoined?.Invoke(target);
            OnStatusMessage?.Invoke($"Joined {target.displayName}! Unlocked {target.passiveName}, {target.skill1.displayName}, and {target.skill2.displayName}.");
            RefreshView();
            return true;
        }

        public bool TrySectTransfer(OrganizationConfigSO target)
        {
            if (target == null || target.faction != currentFaction)
            {
                OnStatusMessage?.Invoke("Sect Transfer requires a target organization within your current faction.");
                return false;
            }

            // Convert remaining tokens to Silver at 50% penalty while preserving all paid progress
            long convertedSilver = contributionTokens / 2;
            contributionTokens = 0;
            if (cultivation != null) cultivation.silver += convertedSilver;

            currentOrganization = target;
            orgRank = 1;
            skillExecutor?.SetOrganization(target);
            OnStatusMessage?.Invoke($"Transferred to {target.displayName}! Rank reset to 1, +{convertedSilver} Silver from tokens. Paid progress 100% preserved.");
            RefreshView();
            return true;
        }

        public bool TryLaunchBetrayalGauntlet()
        {
            if (currentSeasonWeek == 3 || currentSeasonWeek == 4)
            {
                OnStatusMessage?.Invoke("Cross-faction betrayal is LOCKED during War Week (Week 3) and Resolution Week (Week 4)!");
                return false;
            }
            if (isSittingLeader)
            {
                OnStatusMessage?.Invoke("Sitting Leaders, Clan Masters, and Demon Lords must abdicate before defecting!");
                return false;
            }
            if (escapeGauntlet == null) return false;

            FactionThemeKind targetFaction = currentFaction == FactionThemeKind.Orthodox
                ? FactionThemeKind.Cult
                : FactionThemeKind.Orthodox;
            escapeGauntlet.StartEscapeGauntlet(currentFaction, targetFaction);
            return true;
        }

        public bool RedeemContributionShopCalmingPill()
        {
            if (contributionTokens < 500) return false;
            contributionTokens -= 500;
            if (cultivation != null) cultivation.calmingPills++;
            OnStatusMessage?.Invoke("Redeemed 1x Calming Pill from Organization Contribution Shop.");
            RefreshView();
            return true;
        }

        public void RefreshView()
        {
            if (_lblApostateBadge != null)
                _lblApostateBadge.EnableInClassList("hidden", !isApostate);

            if (_lblSelectedOrgDetails != null && SelectedRecruitmentOrg != null)
            {
                _lblSelectedOrgDetails.text =
                    $"{SelectedRecruitmentOrg.displayName}\n" +
                    $"Entry: {SelectedRecruitmentOrg.entryRequirementSummary}\n" +
                    $"Passive: {SelectedRecruitmentOrg.passiveName} — {SelectedRecruitmentOrg.passiveDescription}\n" +
                    $"Skills: {SelectedRecruitmentOrg.skill1.displayName} ({SelectedRecruitmentOrg.skill1.cooldownSec:0}s) & {SelectedRecruitmentOrg.skill2.displayName} ({SelectedRecruitmentOrg.skill2.cooldownSec:0}s)";
            }

            if (_lblMemberOrg != null)
                _lblMemberOrg.text = $"Current Organization: {(currentOrganization != null ? currentOrganization.displayName : "Unaffiliated")}";
            if (_lblMemberRank != null)
            {
                string rankTitle = currentFaction == FactionThemeKind.Cult ? $"Initiate Tier {orgRank}/5" : $"Disciple Tier {orgRank}/5";
                _lblMemberRank.text = $"Rank: {rankTitle} | Contribution Tokens: {contributionTokens}";
            }
            if (_lblWarLockStatus != null)
            {
                bool locked = currentSeasonWeek == 3 || currentSeasonWeek == 4;
                _lblWarLockStatus.text = $"Season Week {currentSeasonWeek} ({(locked ? "BETRAYAL LOCKED" : "Betrayal Open")}) | Leader Lock: {(isSittingLeader ? "MUST ABDICATE" : "Clear")}";
            }
            if (_lblOathbreakers != null && escapeGauntlet != null)
            {
                _lblOathbreakers.text = $"Active Oathbreaker Bounties: {escapeGauntlet.ActiveOathbreakerBounties.Count}";
            }
        }
    }
}
