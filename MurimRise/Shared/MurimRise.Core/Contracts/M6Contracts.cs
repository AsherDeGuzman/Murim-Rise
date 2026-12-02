using System;
using System.Collections.Generic;

namespace MurimRise.Core.Contracts
{
    public static class M6ErrorCodes
    {
        public const string InvalidWarFront = "INVALID_WAR_FRONT";
        public const string MissingWarKit = "MISSING_WAR_KIT";
        public const string AlreadyVotedThisSeason = "ALREADY_VOTED_THIS_SEASON";
        public const string WrongFactionForCouncilVote = "WRONG_FACTION_FOR_COUNCIL_VOTE";
        public const string NotSittingLeader = "NOT_SITTING_LEADER";
        public const string DailyDecreeLimitReached = "DAILY_DECREE_LIMIT_REACHED";
        public const string EnvelopeNotFound = "ENVELOPE_NOT_FOUND";
        public const string EnvelopeWrongFaction = "ENVELOPE_WRONG_FACTION";
        public const string EnvelopeAlreadyClaimed = "ENVELOPE_ALREADY_CLAIMED";
        public const string EnvelopeEmpty = "ENVELOPE_EMPTY";
    }

    public sealed class SeasonStateDto
    {
        public int SeasonNumber { get; set; }
        public int CurrentWeek { get; set; } // 1..4
        public string PhaseName { get; set; } = string.Empty;
        public bool BetrayalOpen { get; set; }
        public double RegionalTrucePercent { get; set; }
        public string TruceStage { get; set; } = string.Empty;
        public double OrthodoxWarScore { get; set; }
        public double CultWarScore { get; set; }
        public double OrthodoxSupplyFortressBuffPct { get; set; }
        public double CultSupplyFortressBuffPct { get; set; }
        public double OrthodoxUnderdogMultiplier { get; set; }
        public double CultUnderdogMultiplier { get; set; }
    }

    public sealed class WarFrontContributeRequest
    {
        public string Front { get; set; } = "FrontlineStrongholds"; // FrontlineStrongholds | SupplyLinesSabotage | ShadowFront
        public double RawPoints { get; set; } = 100.0;
        public bool ConsumeSupplyWarKit { get; set; } = false;
    }

    public sealed class WarFrontContributeResponse
    {
        public string Front { get; set; } = string.Empty;
        public double AwardedWarPoints { get; set; }
        public double UnderdogMultiplierApplied { get; set; }
        public double FortressBuffBonusAppliedPct { get; set; }
        public double NewRegionalTrucePercent { get; set; }
        public string NewTruceStage { get; set; } = string.Empty;
        public long PersonalSilverReward { get; set; }
    }

    public sealed class SubmitLeadershipScoreRequest
    {
        public double TrialScore { get; set; }
    }

    public sealed class CastCouncilVoteRequest
    {
        public Guid CandidatePlayerId { get; set; }
    }

    public sealed class CastCouncilVoteResponse
    {
        public Guid CandidatePlayerId { get; set; }
        public int VoteWeightApplied { get; set; }
        public long CandidateTotalVotes { get; set; }
    }

    public sealed class CrownedLeaderDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string Faction { get; set; } = string.Empty;
        public string? OrgId { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime TermExpiresUtc { get; set; }
    }

    public sealed class CrownSeasonLeadersResponse
    {
        public int SeasonNumber { get; set; }
        public List<CrownedLeaderDto> CrownedLeaders { get; set; } = new List<CrownedLeaderDto>();
        public int CoronationRedEnvelopesSpawned { get; set; }
    }

    public sealed class IssueDecreeRequest
    {
        public string DecreeKind { get; set; } = "QiSurge"; // QiSurge | WarRally
    }

    public sealed class StrategicDecreeDto
    {
        public Guid DecreeId { get; set; }
        public string Faction { get; set; } = string.Empty;
        public string DecreeKind { get; set; } = string.Empty;
        public double BonusPercent { get; set; }
        public DateTime IssuedUtc { get; set; }
        public DateTime ExpiresUtc { get; set; }
    }

    public sealed class CreateRedEnvelopeRequest
    {
        public long TotalJadePool { get; set; } = 3000;
        public int RecipientSlots { get; set; } = 30;
        public string Label { get; set; } = "VIP Faction Red Envelope";
    }

    public sealed class FactionRedEnvelopeViewDto
    {
        public Guid EnvelopeId { get; set; }
        public string Faction { get; set; } = string.Empty;
        public string SenderDisplayName { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public long RemainingJadePool { get; set; }
        public int RemainingSlots { get; set; }
        public DateTime ExpiresUtc { get; set; }
    }

    public sealed class ClaimRedEnvelopeResponse
    {
        public Guid EnvelopeId { get; set; }
        public long JadeClaimed { get; set; }
        public int RemainingSlots { get; set; }
        public long PlayerTotalJade { get; set; }
    }
}
