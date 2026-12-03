using MurimRise.Core.Config;

namespace MurimRise.Domain.Entities;

public enum LiveOpsEventType
{
    MiniPass,
    BannerRotation,
    BossRush,
    StoryClimax
}

public enum WorldBossStatus
{
    Active,
    Defeated,
    Expired
}

public sealed class WebshopOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public string Provider { get; set; } = "Stripe";
    public string ProviderEventId { get; set; } = string.Empty;
    public string SkuId { get; set; } = string.Empty;
    public int UsdCents { get; set; }
    public long BaseJade { get; set; }
    public long BonusJade { get; set; }
    public long VipXpGranted { get; set; }
    public DateTime FulfilledUtc { get; set; }
}

public sealed class LiveOpsEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventKey { get; set; } = string.Empty;
    public LiveOpsEventType EventType { get; set; }
    public DateTime StartsUtc { get; set; }
    public DateTime EndsUtc { get; set; }
    public string ConfigJson { get; set; } = "{}";
    public bool IsActive { get; set; } = true;
}

public sealed class PlayerEventProgress
{
    public Guid EventId { get; set; }
    public Guid PlayerId { get; set; }
    public long Points { get; set; }
    public bool HasPremiumPass { get; set; }
    public string ClaimedTiersJson { get; set; } = "[]";
    public DateTime UpdatedUtc { get; set; }
}

public sealed class PlayerMasteryNode
{
    public Guid PlayerId { get; set; }
    public string OrganizationId { get; set; } = string.Empty;
    public string NodeId { get; set; } = string.Empty;
    public int Rank { get; set; } = 1;
    public DateTime UnlockedUtc { get; set; }
}

public sealed class WorldBossEncounter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public WorldBossKey BossKey { get; set; }
    public int Phase { get; set; } = 1;
    public long MaxHp { get; set; }
    public long CurrentHp { get; set; }
    public DateTime StartsUtc { get; set; }
    public DateTime EndsUtc { get; set; }
    public WorldBossStatus Status { get; set; } = WorldBossStatus.Active;
}

public sealed class WorldBossRanking
{
    public Guid EncounterId { get; set; }
    public Guid PlayerId { get; set; }
    public long TotalDamage { get; set; }
    public DateTime UpdatedUtc { get; set; }
}
