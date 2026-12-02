using MurimRise.Core.Config;

namespace MurimRise.Domain.Entities;

public enum MarketListingStatus
{
    Active,
    Sold,
    Cancelled
}

public enum CoopRaidStatus
{
    Active,
    Defeated,
    Expired
}

public sealed class CraftingJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public CraftingStationType Station { get; set; }
    public string RecipeId { get; set; } = string.Empty;
    public string OutputItemId { get; set; } = string.Empty;
    public long OutputQuantity { get; set; } = 1;
    public double OrgSynergyBonusPercent { get; set; }
    public DateTime StartedUtc { get; set; }
    public DateTime CompletesUtc { get; set; }
    public bool IsClaimed { get; set; }
}

public sealed class MarketListing
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SellerPlayerId { get; set; }
    public string ItemId { get; set; } = string.Empty;
    public MarketCurrencyKind Currency { get; set; }
    public long Quantity { get; set; }
    public long UnitPrice { get; set; }
    public MarketListingStatus Status { get; set; } = MarketListingStatus.Active;
    public DateTime CreatedUtc { get; set; }
    public DateTime? SoldUtc { get; set; }
}

public sealed class MarketPriceAverage
{
    public string ItemId { get; set; } = string.Empty;
    public MarketCurrencyKind Currency { get; set; }
    public long Rolling7DayAvgPrice { get; set; }
    public long TradeSampleCount { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class PlayerInvestigationClue
{
    public Guid PlayerId { get; set; }
    public string ClueId { get; set; } = string.Empty;
    public bool OrthodoxHalfUnlocked { get; set; }
    public bool CultHalfUnlocked { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class CoopBossRaid
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string BossId { get; set; } = "boss_hu_masked_executive";
    public string BossName { get; set; } = "Masked Executive of Heaven Usurping";
    public double MaxHp { get; set; } = 250_000.0;
    public double RemainingHp { get; set; } = 250_000.0;
    public CoopRaidStatus Status { get; set; } = CoopRaidStatus.Active;
    public DateTime StartedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
}

public sealed class CoopBossContribution
{
    public Guid RaidId { get; set; }
    public Guid PlayerId { get; set; }
    public double TotalDamage { get; set; }
    public bool RewardClaimed { get; set; }
    public DateTime UpdatedUtc { get; set; }
}
