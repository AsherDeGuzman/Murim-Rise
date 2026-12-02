using MurimRise.Core.Config;

namespace MurimRise.Domain.Entities;

public sealed class SeasonState
{
    public int SeasonNumber { get; set; } = 1;
    public int CurrentWeek { get; set; } = 1; // 1..4
    public double RegionalTrucePercent { get; set; } = 10.0;
    public double OrthodoxWarScore { get; set; } = 0.0;
    public double CultWarScore { get; set; } = 0.0;
    public double OrthodoxSupplyBuffPct { get; set; } = 0.0;
    public double CultSupplyBuffPct { get; set; } = 0.0;
    public DateTime StartedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class WarFrontContribution
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int SeasonNumber { get; set; }
    public Guid PlayerId { get; set; }
    public FactionType Faction { get; set; }
    public string? OrgId { get; set; }
    public WarFrontKind Front { get; set; }
    public double PointsAwarded { get; set; }
    public DateTime CreatedUtc { get; set; }
}

public sealed class LeadershipCandidacy
{
    public int SeasonNumber { get; set; }
    public Guid PlayerId { get; set; }
    public FactionType Faction { get; set; }
    public string? OrgId { get; set; }
    public double AssemblyOrGauntletScore { get; set; }
    public long CouncilVotesReceived { get; set; }
    public LeadershipTitle CrownedTitle { get; set; } = LeadershipTitle.None;
    public DateTime? TermExpiresUtc { get; set; }
}

public sealed class AllianceCouncilVote
{
    public int SeasonNumber { get; set; }
    public Guid VoterPlayerId { get; set; }
    public Guid CandidatePlayerId { get; set; }
    public int VoteWeight { get; set; }
    public DateTime VotedUtc { get; set; }
}

public sealed class StrategicDecree
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public FactionType Faction { get; set; }
    public Guid IssuedByPlayerId { get; set; }
    public StrategicDecreeKind DecreeKind { get; set; }
    public double BonusPercent { get; set; }
    public DateTime IssuedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
}

public sealed class FactionRedEnvelope
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public FactionType Faction { get; set; }
    public Guid SenderPlayerId { get; set; }
    public string SenderDisplayName { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public long RemainingJadePool { get; set; }
    public int RemainingSlots { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
}

public sealed class RedEnvelopeClaim
{
    public Guid EnvelopeId { get; set; }
    public Guid ClaimerPlayerId { get; set; }
    public long JadeClaimed { get; set; }
    public DateTime ClaimedUtc { get; set; }
}
