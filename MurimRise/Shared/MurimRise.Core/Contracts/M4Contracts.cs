using System;
using System.Collections.Generic;
using MurimRise.Core.Config;

namespace MurimRise.Core.Contracts
{
    public static class M4ErrorCodes
    {
        public const string UnknownOrganization = "UNKNOWN_ORGANIZATION";
        public const string WrongFactionForOrg = "WRONG_FACTION_FOR_ORG";
        public const string PrerequisitesNotMet = "PREREQUISITES_NOT_MET";
        public const string TransferCooldownActive = "TRANSFER_COOLDOWN_ACTIVE";
        public const string BetrayalCooldownActive = "BETRAYAL_COOLDOWN_ACTIVE";
        public const string BetrayalLockedDuringWarOrResolution = "BETRAYAL_LOCKED_WAR_OR_RESOLUTION";
        public const string SittingLeaderMustAbdicate = "SITTING_LEADER_MUST_ABDICATE";
        public const string SameFactionBetrayalInvalid = "SAME_FACTION_BETRAYAL_INVALID";
        public const string CrossFactionTransferInvalid = "CROSS_FACTION_TRANSFER_INVALID";
        public const string InsufficientContributionTokens = "INSUFFICIENT_CONTRIBUTION_TOKENS";
        public const string EscapeSessionNotFound = "ESCAPE_SESSION_NOT_FOUND";
    }

    public sealed class OrganizationOverviewDto
    {
        public string OrgId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Faction { get; set; } = string.Empty;
        public string PrimaryVfxHex { get; set; } = string.Empty;
        public string AccentVfxHex { get; set; } = string.Empty;
        public string EntryRequirementSummary { get; set; } = string.Empty;
        public string PassiveName { get; set; } = string.Empty;
        public string PassiveDescription { get; set; } = string.Empty;
        public string Skill1Name { get; set; } = string.Empty;
        public double Skill1CooldownSec { get; set; }
        public double Skill1Multiplier { get; set; }
        public string Skill2Name { get; set; } = string.Empty;
        public double Skill2CooldownSec { get; set; }
        public double Skill2Multiplier { get; set; }
        public bool MeetsPrerequisites { get; set; }
    }

    public sealed class OrgTrialStartResponse
    {
        public Guid TrialId { get; set; }
        public string TargetOrgId { get; set; } = string.Empty;
        public DateTime StartedUtc { get; set; }
    }

    public sealed class OrgTrialCompleteRequest
    {
        public Guid TrialId { get; set; }
        public bool Victory { get; set; } = true;
        public double DurationSeconds { get; set; } = 30.0;
        public double TotalDamageDealt { get; set; } = 1200.0;
        public int InterruptsLanded { get; set; } = 1;
        public List<SkillCastRecordDto> SkillsCast { get; set; } = new List<SkillCastRecordDto>();
    }

    public sealed class OrgTrialCompleteResponse
    {
        public string Status { get; set; } = string.Empty;
        public string OrgId { get; set; } = string.Empty;
        public int OrgRank { get; set; }
        public string PassiveUnlocked { get; set; } = string.Empty;
        public List<string> StarterSkillsUnlocked { get; set; } = new List<string>();
    }

    public sealed class SectTransferRequest
    {
        public string TargetOrgId { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = "Merit"; // Merit | Jade
    }

    public sealed class SectTransferResponse
    {
        public string NewOrgId { get; set; } = string.Empty;
        public int OrgRank { get; set; }
        public long SilverFromConvertedTokens { get; set; }
        public long RemainingJade { get; set; }
        public DateTime TransferCooldownUntilUtc { get; set; }
        public bool PaidProgressPreserved { get; set; } = true;
    }

    public sealed class BetrayStartRequest
    {
        public string TargetFaction { get; set; } = "Cult"; // Orthodox | Cult
    }

    public sealed class BetrayStartResponse
    {
        public Guid EscapeSessionId { get; set; }
        public string FromFaction { get; set; } = string.Empty;
        public string ToFaction { get; set; } = string.Empty;
        public long JadeCostCharged { get; set; }
        public bool UnderdogDiscountApplied { get; set; }
        public DateTime ExpiresUtc { get; set; }
    }

    public sealed class BetrayCompleteRequest
    {
        public Guid EscapeSessionId { get; set; }
        public bool Escaped { get; set; } = true;
        public double DurationSeconds { get; set; } = 40.0;
        public double TotalDamageDealt { get; set; } = 1500.0;
        public int InterruptsLanded { get; set; } = 1;
    }

    public sealed class BetrayCompleteResponse
    {
        public string Status { get; set; } = string.Empty;
        public string NewFaction { get; set; } = string.Empty;
        public int OrgRank { get; set; }
        public string ApostateTitle { get; set; } = "Apostate";
        public DateTime ApostateUntilUtc { get; set; }
        public DateTime BetrayalCooldownUntilUtc { get; set; }
        public Guid OathbreakerBountyId { get; set; }
        public bool PaidProgressPreserved { get; set; } = true;
        public bool OldInvestigationCluesPreserved { get; set; } = true;
    }

    public sealed class OathbreakerBountyDto
    {
        public Guid BountyId { get; set; }
        public Guid TargetPlayerId { get; set; }
        public string TargetDisplayName { get; set; } = string.Empty;
        public string FormerFaction { get; set; } = string.Empty;
        public DateTime ExpiresUtc { get; set; }
        public int TimesHunted { get; set; }
        public bool IsActive { get; set; }
    }
}
