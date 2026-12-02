using System;
using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.M2.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M6.World
{
    public enum LocalTruceStage
    {
        UneasyPeace = 0,
        BorderSkirmishes = 1,
        BrokenTruce = 2
    }

    public enum LocalWarFront
    {
        FrontlineStrongholds,
        SupplyLinesSabotage,
        ShadowFront
    }

    [Serializable]
    public sealed class LocalRedEnvelope
    {
        public string envelopeId;
        public FactionThemeKind faction;
        public string label;
        public long remainingJadePool;
        public int remainingSlots;
        public bool claimedByLocalPlayer;
    }

    /// <summary>
    /// M6 Unity UI Toolkit Presenter & 2.5D Arena Truce Visual Controller:
    /// - 4-Week Seasonal Cycle & Regional Truce Meter (toggles 2.5D banners / burning watchtowers on escalation!)
    /// - Three War Fronts with Supply Line War Kit fortress buff & Underdog Point Scaling
    /// - Asymmetric 30-Day Leadership Decrees (max 2/day, QiSurge wires into CultivationManager.decreeMultiplier!)
    /// - Faction Red Envelope shower claiming
    /// </summary>
    public class SeasonalWarAndLeadershipPresenter : MonoBehaviour
    {
        public const int MaxDailyDecrees = 2;

        [Header("Core References")]
        public CultivationManager cultivation;
        public FactionThemeKind playerFaction = FactionThemeKind.Orthodox;

        [Header("2.5D Arena Truce Visuals (Optional Scene Hooks)")]
        public GameObject[] borderSkirmishBannerObjects;
        public GameObject[] brokenTruceFireObjects;

        [Header("Live Seasonal State")]
        public int seasonNumber = 1;
        public int currentWeek = 1; // 1=Prep, 2=Escalation, 3=War Week (Locked), 4=Resolution (Locked)
        public double regionalTrucePercent = 10.0;
        public double orthodoxWarScore = 0.0;
        public double cultWarScore = 0.0;
        public double supplyLineFortressBuffPct = 0.0;
        public int ownFactionActiveCount = 50;
        public int rivalFactionActiveCount = 50;
        public int supplyWarKitsOwned = 2;

        [Header("Leadership & Decrees")]
        public bool isSittingLeader = false;
        public int decreesIssuedToday = 0;
        public bool warRallyActive = false;

        public readonly List<LocalRedEnvelope> ActiveEnvelopes = new List<LocalRedEnvelope>();

        public LocalTruceStage CurrentTruceStage
            => regionalTrucePercent >= 67.0 ? LocalTruceStage.BrokenTruce
             : (regionalTrucePercent >= 34.0 ? LocalTruceStage.BorderSkirmishes : LocalTruceStage.UneasyPeace);

        public bool IsBetrayalOpen => currentWeek == 1 || currentWeek == 2;

        public double UnderdogMultiplier
        {
            get
            {
                if (ownFactionActiveCount >= rivalFactionActiveCount) return 1.0;
                double ratio = rivalFactionActiveCount / (double)Math.Max(1, ownFactionActiveCount);
                return Math.Min(1.50, Math.Max(1.0, ratio));
            }
        }

        public event Action<LocalTruceStage> OnTruceStageEscalated;
        public event Action<string> OnStatusMessage;

        public double ContributeToWarFront(LocalWarFront front, double rawPoints = 200.0, bool consumeWarKit = false)
        {
            double pts = Math.Max(1.0, rawPoints);
            double fortressBonus = 0.0;

            if (front == LocalWarFront.SupplyLinesSabotage)
            {
                if (consumeWarKit && supplyWarKitsOwned > 0)
                {
                    supplyWarKitsOwned--;
                    supplyLineFortressBuffPct = Math.Min(25.0, supplyLineFortressBuffPct + 5.0);
                    pts *= 1.5;
                }
                else
                {
                    supplyLineFortressBuffPct = Math.Min(25.0, supplyLineFortressBuffPct + 1.5);
                }
            }
            else if (front == LocalWarFront.FrontlineStrongholds)
            {
                fortressBonus = supplyLineFortressBuffPct;
            }

            double decreeMult = warRallyActive ? 1.10 : 1.00;
            double awarded = Math.Round(pts * (1.0 + fortressBonus / 100.0) * UnderdogMultiplier * decreeMult, 2);

            if (playerFaction == FactionThemeKind.Cult) cultWarScore += awarded;
            else orthodoxWarScore += awarded;

            LocalTruceStage prevStage = CurrentTruceStage;
            regionalTrucePercent = Math.Min(100.0, regionalTrucePercent + Math.Min(15.0, Math.Max(2.0, awarded / 80.0)));
            ApplyArenaTruceVisuals();
            if (CurrentTruceStage != prevStage)
                OnTruceStageEscalated?.Invoke(CurrentTruceStage);

            if (cultivation != null)
                cultivation.silver += front == LocalWarFront.ShadowFront ? 2000L : 850L;

            OnStatusMessage?.Invoke($"[{front}] +{awarded:0} War Score (Underdog {UnderdogMultiplier:0.00}x, Fortress +{fortressBonus:0.#}%).");
            return awarded;
        }

        public void ApplyArenaTruceVisuals()
        {
            var stage = CurrentTruceStage;
            bool showBanners = stage >= LocalTruceStage.BorderSkirmishes;
            bool showFire = stage >= LocalTruceStage.BrokenTruce;

            if (borderSkirmishBannerObjects != null)
            {
                foreach (var go in borderSkirmishBannerObjects)
                    if (go != null) go.SetActive(showBanners);
            }
            if (brokenTruceFireObjects != null)
            {
                foreach (var go in brokenTruceFireObjects)
                    if (go != null) go.SetActive(showFire);
            }
        }

        public bool TryIssueStrategicDecree(string decreeKind)
        {
            if (!isSittingLeader)
            {
                OnStatusMessage?.Invoke("Only sitting 30-day faction leaders can issue Strategic Decrees.");
                return false;
            }
            if (decreesIssuedToday >= MaxDailyDecrees)
            {
                OnStatusMessage?.Invoke($"Daily Strategic Decree limit ({MaxDailyDecrees}/day) reached.");
                return false;
            }

            decreesIssuedToday++;
            if (string.Equals(decreeKind, "QiSurge", StringComparison.OrdinalIgnoreCase))
            {
                if (cultivation != null) cultivation.decreeMultiplier = Math.Max(cultivation.decreeMultiplier, 0.15);
                OnStatusMessage?.Invoke("Issued Strategic Decree: QI SURGE (+15% Faction Idle Qi/sec for 4h)!");
            }
            else
            {
                warRallyActive = true;
                OnStatusMessage?.Invoke("Issued Strategic Decree: WAR RALLY (+10% Faction War Score for 4h)!");
            }
            return true;
        }

        public bool TryAbdicateLeadership()
        {
            if (!isSittingLeader) return false;
            isSittingLeader = false;
            OnStatusMessage?.Invoke("Leadership title formally abdicated.");
            return true;
        }

        public void SpawnCoronationRedEnvelope(string leaderName, long pool = 6000, int slots = 60)
        {
            ActiveEnvelopes.Add(new LocalRedEnvelope
            {
                envelopeId = Guid.NewGuid().ToString("N"),
                faction = playerFaction,
                label = $"Coronation Red Envelope — {leaderName}",
                remainingJadePool = pool,
                remainingSlots = slots
            });
        }

        public long TryClaimNextFactionRedEnvelope()
        {
            for (int i = 0; i < ActiveEnvelopes.Count; i++)
            {
                var env = ActiveEnvelopes[i];
                if (env.faction != playerFaction || env.claimedByLocalPlayer || env.remainingSlots <= 0 || env.remainingJadePool <= 0)
                    continue;

                long share = Math.Max(1L, env.remainingJadePool / env.remainingSlots);
                env.remainingJadePool = Math.Max(0L, env.remainingJadePool - share);
                env.remainingSlots--;
                env.claimedByLocalPlayer = true;

                if (cultivation != null) cultivation.boundJade += share;
                OnStatusMessage?.Invoke($"Claimed {share} Bound Jade from {env.label}!");
                return share;
            }
            return 0L;
        }

        public void Bind(VisualElement root, Action onClose)
        {
            if (root == null) return;

            var frontsView = root.Q<VisualElement>("WarFrontsView");
            var leadView = root.Q<VisualElement>("LeadershipView");
            var envView = root.Q<VisualElement>("RedEnvelopesView");

            var lblHeader = root.Q<Label>("SeasonHeaderLabel");
            var lblTruce = root.Q<Label>("TruceStageSummaryLabel");
            var truceFill = root.Q<VisualElement>("RegionalTruceFill");
            var lblScores = root.Q<Label>("WarScoresLabel");
            var lblDecrees = root.Q<Label>("DailyDecreeCountLabel");
            var lblEnvs = root.Q<Label>("EnvelopeStatusLabel");

            void Refresh()
            {
                string phase = currentWeek == 1 ? "PREPARATION" : (currentWeek == 2 ? "ESCALATION" : (currentWeek == 3 ? "WAR WEEK" : "RESOLUTION"));
                if (lblHeader != null) lblHeader.text = $"SEASON {seasonNumber} • WEEK {currentWeek}: {phase}";
                if (lblTruce != null) lblTruce.text = $"Regional Truce Meter: {regionalTrucePercent:0}% ({CurrentTruceStage}) | Betrayal: {(IsBetrayalOpen ? "OPEN" : "LOCKED")}";
                if (truceFill != null) truceFill.style.width = Length.Percent((float)Math.Clamp(regionalTrucePercent, 0.0, 100.0));
                if (lblScores != null) lblScores.text = $"Orthodox: {orthodoxWarScore:0} | Cult: {cultWarScore:0} | Fortress Buff: +{supplyLineFortressBuffPct:0.#}% | Underdog: {UnderdogMultiplier:0.00}x";
                if (lblDecrees != null) lblDecrees.text = $"Strategic Decrees Issued Today: {decreesIssuedToday} / {MaxDailyDecrees}";
                if (lblEnvs != null) lblEnvs.text = $"Faction Red Envelopes Available: {ActiveEnvelopes.Count}";
            }

            void ShowTab(int idx)
            {
                frontsView?.EnableInClassList("hidden", idx != 0);
                leadView?.EnableInClassList("hidden", idx != 1);
                envView?.EnableInClassList("hidden", idx != 2);
                Refresh();
            }

            var bTabF = root.Q<Button>("BtnWarTabFronts");
            var bTabL = root.Q<Button>("BtnWarTabLeadership");
            var bTabE = root.Q<Button>("BtnWarTabEnvelopes");
            if (bTabF != null) bTabF.clicked += () => ShowTab(0);
            if (bTabL != null) bTabL.clicked += () => ShowTab(1);
            if (bTabE != null) bTabE.clicked += () => ShowTab(2);

            var bFront = root.Q<Button>("BtnFrontlineRaid");
            var bSup = root.Q<Button>("BtnSupplyLineKit");
            var bShad = root.Q<Button>("BtnShadowFrontCoop");
            var bQi = root.Q<Button>("BtnIssueQiSurge");
            var bRally = root.Q<Button>("BtnIssueWarRally");
            var bAbd = root.Q<Button>("BtnAbdicateLeader");
            var bClaim = root.Q<Button>("BtnClaimFactionEnvelope");
            var bClose = root.Q<Button>("BtnCloseSeasonalWar");

            if (bFront != null) bFront.clicked += () => { ContributeToWarFront(LocalWarFront.FrontlineStrongholds, 300); Refresh(); };
            if (bSup != null) bSup.clicked += () => { ContributeToWarFront(LocalWarFront.SupplyLinesSabotage, 200, true); Refresh(); };
            if (bShad != null) bShad.clicked += () => { ContributeToWarFront(LocalWarFront.ShadowFront, 250); Refresh(); };
            if (bQi != null) bQi.clicked += () => { TryIssueStrategicDecree("QiSurge"); Refresh(); };
            if (bRally != null) bRally.clicked += () => { TryIssueStrategicDecree("WarRally"); Refresh(); };
            if (bAbd != null) bAbd.clicked += () => { TryAbdicateLeadership(); Refresh(); };
            if (bClaim != null) bClaim.clicked += () => { TryClaimNextFactionRedEnvelope(); Refresh(); };
            if (bClose != null) bClose.clicked += () => onClose?.Invoke();

            Refresh();
        }
    }
}
