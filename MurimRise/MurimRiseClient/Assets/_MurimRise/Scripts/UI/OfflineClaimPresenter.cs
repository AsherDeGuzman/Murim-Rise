using System;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.Persistence;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M2.UI
{
    /// <summary>
    /// M2 Pass 5 Offline Claim Scroll Presenter (UI Toolkit):
    /// Displays time away, capped seconds, efficiency %, Qi earned, and routes Claim through IGameBackend.
    /// </summary>
    public class OfflineClaimPresenter : MonoBehaviour
    {
        public CultivationManager cultivation;
        public VisualTreeAsset offlineScrollTemplate;

        private VisualElement _hostContainer;
        private VisualElement _scrollRoot;
        private Label _lblTimeAway;
        private Label _lblEfficiency;
        private Label _lblRewards;
        private Button _btnClaim;
        private Button _btnClose;

        public bool IsOpen => _hostContainer != null && !_hostContainer.ClassListContains("hidden");
        public event Action<OfflineClaimResult> OnClaimed;

        public void Bind(VisualElement modalHost)
        {
            _hostContainer = modalHost;
            if (_hostContainer == null) return;

            if (cultivation != null)
            {
                cultivation.OnOfflineScrollAvailable -= Show;
                cultivation.OnOfflineScrollAvailable += Show;
                if (cultivation.PendingOfflineClaim != null && cultivation.PendingOfflineClaim.hasClaimableReward)
                    Show(cultivation.PendingOfflineClaim);
            }
        }

        public void TriggerDebugFourHoursOffline()
        {
            if (cultivation == null) return;
            var result = cultivation.SimulateOfflineHours(4.0);
            if (result != null && result.hasClaimableReward)
                Show(result);
        }

        public void Show(OfflineClaimResult claim)
        {
            if (_hostContainer == null || claim == null || !claim.hasClaimableReward) return;

            _hostContainer.Clear();
            if (offlineScrollTemplate != null)
            {
                _scrollRoot = offlineScrollTemplate.Instantiate();
                _hostContainer.Add(_scrollRoot);
            }
            else
            {
                _scrollRoot = BuildFallbackCard();
                _hostContainer.Add(_scrollRoot);
            }

            _lblTimeAway = _scrollRoot.Q<Label>("OfflineTimeAwayLabel");
            _lblEfficiency = _scrollRoot.Q<Label>("OfflineEfficiencyLabel");
            _lblRewards = _scrollRoot.Q<Label>("OfflineRewardsLabel");
            _btnClaim = _scrollRoot.Q<Button>("BtnClaimOfflineReward");
            _btnClose = _scrollRoot.Q<Button>("BtnCloseOfflineScroll");

            double awayH = claim.secondsAway / 3600.0;
            double cappedH = claim.cappedSeconds / 3600.0;

            if (_lblTimeAway != null)
                _lblTimeAway.text = $"Time Away: {awayH:0.##} hrs (Capped: {cappedH:0.##} / {claim.capHours:0.#} hrs, {Math.Round(claim.cappedSeconds):N0}s)";
            if (_lblEfficiency != null)
                _lblEfficiency.text = $"Efficiency: {claim.efficiency * 100.0:0}%  |  Rate: {NumberFormatter.Format(claim.qiPerSecUsed)} Qi/sec";
            if (_lblRewards != null)
                _lblRewards.text = $"Qi Earned: +{NumberFormatter.Format(claim.qiEarned)} Qi  |  Silver: +{NumberFormatter.Format(claim.silverEarned)} Ag";

            if (_btnClaim != null)
                _btnClaim.clicked += () => Claim(claim);
            if (_btnClose != null)
                _btnClose.clicked += Hide;

            _hostContainer.RemoveFromClassList("hidden");
        }

        public bool Claim(OfflineClaimResult claimSnapshot = null)
        {
            bool claimed = cultivation != null && cultivation.ClaimPendingOfflineScroll();
            Hide();
            if (claimed)
                OnClaimed?.Invoke(claimSnapshot);
            return claimed;
        }

        public void Hide()
        {
            if (_hostContainer != null)
            {
                _hostContainer.AddToClassList("hidden");
                _hostContainer.Clear();
            }
        }

        private static VisualElement BuildFallbackCard()
        {
            var card = new VisualElement();
            card.AddToClassList("modal-card");
            card.Add(new Label("OFFLINE CULTIVATION SCROLL") { name = "OfflineTitle" });
            card.Add(new Label { name = "OfflineTimeAwayLabel" });
            card.Add(new Label { name = "OfflineEfficiencyLabel" });
            card.Add(new Label { name = "OfflineRewardsLabel" });
            card.Add(new Button { name = "BtnClaimOfflineReward", text = "CLAIM OFFLINE EARNINGS" });
            card.Add(new Button { name = "BtnCloseOfflineScroll", text = "CLOSE" });
            return card;
        }
    }
}
