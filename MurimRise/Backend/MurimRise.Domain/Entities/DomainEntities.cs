namespace MurimRise.Domain.Entities;

public enum CurrencyType
{
    Silver,
    Jade,
    VipXp
}

public enum StorePlatform
{
    Apple,
    Google,
    Mock
}

public enum InventoryItemType
{
    Manual,
    Weapon,
    Pill,
    Shard,
    Dust,
    Relic
}

public enum TrialSessionStatus
{
    Active,
    Passed,
    Failed,
    Rejected
}

public sealed class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DeviceId { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public DateTime CreatedUtc { get; set; }
    public Player? Player { get; set; }
}

public sealed class Player
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Account? Account { get; set; }
    public string DisplayName { get; set; } = "Nameless Disciple";
    public int RealmIndex { get; set; } = 1; // 1..9 (Body Tempering .. Martial Saint)
    public int SubStage { get; set; } = 1;   // 1..4 (Early .. Peak)
    public double CurrentQi { get; set; } = 0.0;
    public long Silver { get; set; } = 1800;
    public long Jade { get; set; } = 320;
    public int VipLevel { get; set; } = 0;   // 0..15
    public long VipXp { get; set; } = 0;
    public bool HasSupremeCard { get; set; } = false;
    public DateTime LastSavedUtc { get; set; }
    public DateTime? LastDailyVipClaimUtc { get; set; }
    public DateTime? MeridianRecoveryUntilUtc { get; set; }
    public uint RowVersion { get; set; }     // PostgreSQL xmin optimistic concurrency token
}

public sealed class CurrencyLedgerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public CurrencyType CurrencyType { get; set; }
    public long Delta { get; set; }
    public long BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
}

public sealed class IdempotencyRecord
{
    public string Key { get; set; } = string.Empty;
    public Guid PlayerId { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public string ResponseBody { get; set; } = "{}";
    public DateTime CreatedUtc { get; set; }
}

public sealed class IapReceipt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public StorePlatform StorePlatform { get; set; }
    public string ReceiptToken { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
    public int UsdCents { get; set; }
    public long JadeGranted { get; set; }
    public long VipXpGranted { get; set; }
    public DateTime VerifiedUtc { get; set; }
}

public sealed class PlayerFirstPurchaseFlag
{
    public Guid PlayerId { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public DateTime ClaimedUtc { get; set; }
}

public sealed class GachaPityState
{
    public Guid PlayerId { get; set; }
    public string BannerId { get; set; } = string.Empty;
    public int PullsSinceEpic { get; set; }
    public int PullsSinceLegendary { get; set; }
    public int PullsSinceMythic { get; set; }
    public bool GuaranteedFeaturedNext { get; set; }
}

public sealed class PlayerInventoryItem
{
    public Guid PlayerId { get; set; }
    public string ItemId { get; set; } = string.Empty;
    public InventoryItemType ItemType { get; set; }
    public long Quantity { get; set; }
    public int StarLevel { get; set; }
    public bool IsBound { get; set; } = false; // Enforces M5 Bind-on-Purchase (1-trade rule) & Account-Bound items
}

public sealed class TrialSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PlayerId { get; set; }
    public int TargetRealm { get; set; }
    public double SnapshotAtk { get; set; }
    public double SnapshotHp { get; set; }
    public double SnapshotDef { get; set; }
    public double SnapshotCp { get; set; }
    public DateTime StartedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public TrialSessionStatus Status { get; set; } = TrialSessionStatus.Active;
}
