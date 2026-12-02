using MurimRise.Core.Config;

namespace MurimRise.Domain.Entities;

public enum OrgEntryTrialStatus
{
    Active,
    Passed,
    Failed
}

public enum BetrayalEscapeStatus
{
    Active,
    Escaped,
    Failed
}

public sealed class PlayerOrgMembership
{
    public Guid PlayerId { get; set; }
    public FactionType Faction { get; set; } = FactionType.Unaffiliated;
    public string? OrgId { get; set; }
    public int OrgRank { get; set; } = 1; // 1 = Outer Disciple / Initiate .. 5 = Elder / General
    public long ContributionTokens { get; set; } = 0;
    public DateTime JoinedUtc { get; set; }
    public DateTime? TransferCooldownUntilUtc { get; set; }
    public DateTime? BetrayalCooldownUntilUtc { get; set; }
    public bool IsLeadershipHolder { get; set; } = false;
    public DateTime? ApostateUntilUtc { get; set; }
}

public sealed class OrgEntryTrial
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public string TargetOrgId { get; set; } = string.Empty;
    public OrgEntryTrialStatus Status { get; set; } = OrgEntryTrialStatus.Active;
    public DateTime StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
}

public sealed class OathbreakerBounty
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetPlayerId { get; set; }
    public FactionType FormerFaction { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public int TimesHunted { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public sealed class BetrayalEscapeSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public FactionType FromFaction { get; set; }
    public FactionType ToFaction { get; set; }
    public DateTime StartedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public BetrayalEscapeStatus Status { get; set; } = BetrayalEscapeStatus.Active;
}
