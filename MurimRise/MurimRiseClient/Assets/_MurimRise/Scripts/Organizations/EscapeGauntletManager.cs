using System;
using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.M2.UI;
using MurimRise.M4.UI;
using UnityEngine;

namespace MurimRise.M4.Organizations
{
    [Serializable]
    public sealed class OathbreakerBoardEntry
    {
        public string targetDisplayName;
        public FactionThemeKind formerFaction;
        public string title = "Apostate";
        public DateTime expiresUtc;
        public bool isActive = true;
    }

    /// <summary>
    /// M4 Pass 5 — Solo 2.5D Escape Gauntlet Manager:
    /// Former sect Enforcers ambush the defecting player at the sect gates, requiring manual
    /// floating-joystick dodging and skill timing. On victory, flips ThemeManager immediately
    /// (Theme_Orthodox.uss <-> Theme_Cult.uss), grants the "Apostate" badge (5 days), preserves
    /// all paid/core progress + old Heaven Usurping clues, and registers an Oathbreaker Bounty.
    /// </summary>
    public class EscapeGauntletManager : MonoBehaviour
    {
        public const int EnforcerWavesRequired = 3;
        public const float GauntletTimeLimitSec = 90f;
        public const int ApostateDurationDays = 5;

        [Header("References")]
        public ThemeManager themeManager;
        public OrganizationHubPresenter orgHub;
        public CultivationManager cultivation;

        public bool IsGauntletActive { get; private set; }
        public FactionThemeKind FromFaction { get; private set; }
        public FactionThemeKind ToFaction { get; private set; }
        public int EnforcersDefeated { get; private set; }
        public float TimeRemainingSec { get; private set; }
        public string ActiveTitleBadge { get; private set; } = string.Empty;

        public readonly List<OathbreakerBoardEntry> ActiveOathbreakerBounties = new List<OathbreakerBoardEntry>();

        public event Action<FactionThemeKind, FactionThemeKind> OnGauntletStarted;
        public event Action<bool, FactionThemeKind> OnGauntletResolved;
        public event Action<OathbreakerBoardEntry> OnOathbreakerRegistered;

        private void Update()
        {
            if (!IsGauntletActive) return;
            TimeRemainingSec = Mathf.Max(0f, TimeRemainingSec - Time.deltaTime);
            if (TimeRemainingSec <= 0f)
            {
                FailGauntlet();
            }
        }

        public void StartEscapeGauntlet(FactionThemeKind fromFaction, FactionThemeKind toFaction)
        {
            FromFaction = fromFaction;
            ToFaction = toFaction;
            EnforcersDefeated = 0;
            TimeRemainingSec = GauntletTimeLimitSec;
            IsGauntletActive = true;
            OnGauntletStarted?.Invoke(fromFaction, toFaction);
        }

        public void RecordEnforcerDefeated()
        {
            if (!IsGauntletActive) return;
            EnforcersDefeated++;
            if (EnforcersDefeated >= EnforcerWavesRequired)
            {
                CompleteGauntletVictory();
            }
        }

        public void CompleteGauntletVictory(string playerDisplayName = "Nameless Disciple")
        {
            if (!IsGauntletActive) return;
            IsGauntletActive = false;

            // Flip UI theme immediately (Theme_Orthodox.uss <-> Theme_Cult.uss)
            themeManager?.ApplyTheme(ToFaction);

            // Display "Apostate" title badge & update Organization Hub (Paid Progress Protection guaranteed!)
            ActiveTitleBadge = "Apostate";
            if (orgHub != null)
            {
                long silverFromTokens = orgHub.contributionTokens / 2;
                orgHub.contributionTokens = 0;
                if (cultivation != null) cultivation.silver += silverFromTokens;

                orgHub.currentFaction = ToFaction;
                orgHub.currentOrganization = null;
                orgHub.orgRank = 1;
                orgHub.isApostate = true;
                orgHub.PopulateRecruitmentList();
                orgHub.RefreshView();
            }

            // Populate World tab's Oathbreaker Bounty board for the former faction (5 days)
            var bounty = new OathbreakerBoardEntry
            {
                targetDisplayName = playerDisplayName,
                formerFaction = FromFaction,
                title = "Apostate",
                expiresUtc = DateTime.UtcNow.AddDays(ApostateDurationDays),
                isActive = true
            };
            ActiveOathbreakerBounties.Add(bounty);
            OnOathbreakerRegistered?.Invoke(bounty);
            OnGauntletResolved?.Invoke(true, ToFaction);
        }

        public void FailGauntlet()
        {
            if (!IsGauntletActive) return;
            IsGauntletActive = false;
            OnGauntletResolved?.Invoke(false, FromFaction);
        }
    }
}
