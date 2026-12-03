using System;
using System.Collections.Generic;

namespace MurimRise.Core.Contracts
{
    public static class M7ErrorCodes
    {
        public const string InvalidWebhookSignature = "INVALID_WEBHOOK_SIGNATURE";
        public const string DuplicateWebhookEvent = "DUPLICATE_WEBHOOK_EVENT";
        public const string LiveOpsEventNotActive = "LIVEOPS_EVENT_NOT_ACTIVE";
        public const string InsufficientEventPoints = "INSUFFICIENT_EVENT_POINTS";
        public const string EventTierAlreadyClaimed = "EVENT_TIER_ALREADY_CLAIMED";
        public const string UnknownMasteryNode = "UNKNOWN_MASTERY_NODE";
        public const string MasteryRealmRequirementNotMet = "MASTERY_REALM_REQUIREMENT_NOT_MET";
        public const string MasteryWrongOrganization = "MASTERY_WRONG_ORGANIZATION";
        public const string MasteryMaxRankReached = "MASTERY_MAX_RANK_REACHED";
        public const string InsufficientRefiningDust = "INSUFFICIENT_REFINING_DUST";
        public const string WorldBossNotActive = "WORLD_BOSS_NOT_ACTIVE";
    }

    // --- DTC Webshop Webhook ---
    public sealed class WebshopWebhookRequest
    {
        public string Provider { get; set; } = "Stripe"; // Stripe | Xsolla | Paddle
        public string ProviderEventId { get; set; } = string.Empty;
        public Guid PlayerId { get; set; }
        public string SkuId { get; set; } = string.Empty;
        public int UsdCents { get; set; }
    }

    public sealed class WebshopWebhookResponse
    {
        public bool Fulfilled { get; set; }
        public bool WasDuplicate { get; set; }
        public long BaseJadeGranted { get; set; }
        public long BonusJadeGranted { get; set; }
        public long VipXpGranted { get; set; }
        public int NewVipLevel { get; set; }
        public string MailboxReceiptId { get; set; } = string.Empty;
    }

    // --- LiveOps Event Calendar & Mini Event Passes ---
    public sealed class LiveOpsEventViewDto
    {
        public Guid EventId { get; set; }
        public string EventKey { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public DateTime StartsUtc { get; set; }
        public DateTime EndsUtc { get; set; }
        public string ConfigJson { get; set; } = "{}";
        public long PlayerPoints { get; set; }
        public bool HasPremiumPass { get; set; }
        public List<int> ClaimedTiers { get; set; } = new List<int>();
    }

    public sealed class ClaimLiveOpsTierRequest
    {
        public int Tier { get; set; }
    }

    public sealed class ClaimLiveOpsTierResponse
    {
        public string EventKey { get; set; } = string.Empty;
        public int Tier { get; set; }
        public long JadeGranted { get; set; }
        public long SilverGranted { get; set; }
        public bool IncludedPremiumTrack { get; set; }
    }

    // --- Expanded Organization Mastery Tree ---
    public sealed class MasteryNodeViewDto
    {
        public string NodeId { get; set; } = string.Empty;
        public string OrganizationId { get; set; } = string.Empty;
        public string Tier { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int RequiredRealmIndex { get; set; }
        public int CurrentRank { get; set; }
        public int MaxRank { get; set; }
        public bool IsSuspended { get; set; }
    }

    public sealed class UnlockMasteryNodeRequest
    {
        public string NodeId { get; set; } = string.Empty;
    }

    public sealed class UnlockMasteryNodeResponse
    {
        public string NodeId { get; set; } = string.Empty;
        public int NewRank { get; set; }
        public long RemainingSilver { get; set; }
        public long RemainingRefiningDust { get; set; }
    }

    // --- Multi-Phase World Bosses & Heaven Usurping Climax ---
    public sealed class WorldBossRankingDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public long TotalDamage { get; set; }
    }

    public sealed class WorldBossActiveDto
    {
        public Guid EncounterId { get; set; }
        public string BossKey { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string RegionId { get; set; } = string.Empty;
        public int Phase { get; set; }
        public long MaxHp { get; set; }
        public long CurrentHp { get; set; }
        public string ActivePhaseMechanic { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public List<WorldBossRankingDto> TopRankings { get; set; } = new List<WorldBossRankingDto>();
    }

    public sealed class WorldBossAttackRequest
    {
        public Guid EncounterId { get; set; }
        public double DurationSeconds { get; set; }
        public double TotalDamageDealt { get; set; }
        public int MechanicChecksPassed { get; set; }
        public List<SkillCastRecordDto> SkillsCast { get; set; } = new List<SkillCastRecordDto>();
    }

    public sealed class WorldBossAttackResponse
    {
        public Guid EncounterId { get; set; }
        public long VerifiedDamageApplied { get; set; }
        public int NewPhase { get; set; }
        public long RemainingHp { get; set; }
        public bool BossDefeated { get; set; }
        public double MechanicBonusMultiplier { get; set; }
        public long SilverReward { get; set; }
        public long JadeClimaxBonus { get; set; }
    }
}
