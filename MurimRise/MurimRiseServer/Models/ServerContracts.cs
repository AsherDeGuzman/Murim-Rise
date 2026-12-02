using System.Text.Json.Serialization;

namespace MurimRiseServer.Models;

public sealed record AuthRegisterRequest(string Username, string Password, string RegionCode = "GLOBAL", bool AgeGateConfirmed = true);
public sealed record AuthLoginRequest(string Username, string Password);
public sealed record AuthGuestRequest(string DeviceId, string RegionCode = "GLOBAL", bool AgeGateConfirmed = true);

public sealed record AuthResponse(
    bool Success,
    string Message,
    string? AccountId,
    string? Username,
    string? AccessToken,
    long ExpiresAtUtcUnix,
    PlayerSaveSnapshot? Profile);

public sealed class PlayerSaveSnapshot
{
    public string AccountId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string RegionCode { get; set; } = "GLOBAL";
    public bool AgeGateConfirmed { get; set; } = true;
    public long LastServerSeenUtcTicks { get; set; } = DateTime.UtcNow.Ticks;
    public string LastDailyVipDripDateUtc { get; set; } = string.Empty;

    // Progression (Mirrors M0/M2 Client)
    public int RealmIndex { get; set; } = 0;
    public int SubStageIndex { get; set; } = 0;
    public double CurrentDantianQi { get; set; } = 0.0;
    public string FactionId { get; set; } = "unaffiliated";
    public int MeridianDuLevel { get; set; } = 0;
    public int MeridianRenLevel { get; set; } = 0;
    public int SwordUpgradeLevel { get; set; } = 0;
    public int RobeUpgradeLevel { get; set; } = 0;
    public int TechniqueLevel { get; set; } = 1;
    public int WeaponProficiencyLevel { get; set; } = 1;
    public int BreakthroughTrialConsecutiveFails { get; set; } = 0;

    // Authoritative Currencies (Mutated ONLY through ImmutableLedgerAndStore!)
    public long Silver { get; set; } = 1800;
    public long BoundJade { get; set; } = 320;
    public long MarketJade { get; set; } = 0;
    public long VipXp { get; set; } = 0;
    public int VipTier { get; set; } = 0;

    // Monetization & Passes
    public bool FirstTopUpClaimed { get; set; } = false;
    public decimal TotalTopUpUsd { get; set; } = 0m;
    public decimal WeeklyTopUpUsd { get; set; } = 0m;
    public long MonthlyJadeCardExpiryUtcTicks { get; set; } = 0;
    public long SupremeCultivationCardExpiryUtcTicks { get; set; } = 0;
    public string ActiveWarPassTier { get; set; } = "none"; // none | standard | sovereign
    public List<TriggerOfferDto> ActiveTriggerOffers { get; set; } = new();

    // Pavilion Gacha Pity & Owned Account-Bound Manuals/Weapons/Relics (itemId -> awakening stars 1..5)
    public int CoreLegendaryPity { get; set; } = 0;
    public int CoreMythicPity { get; set; } = 0;
    public int FeaturedLegendaryPity { get; set; } = 0;
    public int FeaturedMythicPity { get; set; } = 0;
    public bool GuaranteedNextFeaturedMythic { get; set; } = false;
    public Dictionary<string, int> AwakenedCollectionStars { get; set; } = new();
    public int TotalManualsOwned { get; set; } = 1;

    // Faction Trials & Inventory
    public bool BanditChiefDefeated { get; set; } = false;
    public bool BloodCrucibleCleared { get; set; } = false;
    public int BreakthroughPills { get; set; } = 2;
    public int CalmingPills { get; set; } = 3;
    public int HealingPills { get; set; } = 5;
    public int HerbDewLotus { get; set; } = 12;
}

public sealed class CurrencyLedgerEntry
{
    public string EntryId { get; set; } = Guid.NewGuid().ToString("N");
    public string AccountId { get; set; } = string.Empty;
    public long UtcTimestampUnix { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public string CurrencyType { get; set; } = string.Empty; // silver | bound_jade | market_jade | vip_xp
    public long Delta { get; set; }
    public long BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string PrevHash { get; set; } = string.Empty;
    public string EntryHash { get; set; } = string.Empty;
}

public sealed record OfflineClaimResponse(
    bool Success,
    string Message,
    double ElapsedSeconds,
    double CappedSeconds,
    double CapHours,
    double QiEarned,
    long SilverEarned,
    int HerbsFound,
    float VipAndCardBonusPercent,
    PlayerSaveSnapshot Profile);

public sealed record GachaRollRequest(string BannerId, int PullCount, string IdempotencyKey);

public sealed record GachaRollItemResult(
    string ItemId,
    string Name,
    string Category,
    string Rarity,
    bool AccountBound,
    bool IsDuplicateAwakening,
    int NewStarLevel,
    bool TriggeredHardPity);

public sealed record GachaRollResponse(
    bool Success,
    string Message,
    string BannerId,
    long JadeSpent,
    int LegendaryPityAfter,
    int MythicPityAfter,
    List<GachaRollItemResult> Results,
    PlayerSaveSnapshot Profile);

public sealed record ReceiptValidationRequest(
    string Platform,        // AppleAppStore | GooglePlay | SandboxDev
    string ProductId,       // first_topup_099 | monthly_jade_499 | supreme_cult_1499 | war_pass_999 | war_pass_1999 | jade_pack_499 | trigger_pack
    string ReceiptToken,
    string TransactionId,
    string RegionCode = "GLOBAL",
    bool AgeGateConfirmed = true);

public sealed record ReceiptValidationResponse(
    bool Success,
    string Message,
    string ProductId,
    long MarketJadeGranted,
    long BoundJadeGranted,
    long VipXpGranted,
    int NewVipTier,
    FactionRedEnvelopeDto? RedEnvelopeTriggered,
    PlayerSaveSnapshot Profile);

public sealed class TriggerOfferDto
{
    public string OfferId { get; set; } = Guid.NewGuid().ToString("N");
    public string TriggerId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Contents { get; set; } = string.Empty;
    public decimal PriceUsd { get; set; }
    public long ExpiresAtUtcUnix { get; set; }
    public bool Claimed { get; set; }
}

public sealed class FactionRedEnvelopeDto
{
    public string EnvelopeId { get; set; } = Guid.NewGuid().ToString("N");
    public string SenderUsername { get; set; } = string.Empty;
    public string FactionId { get; set; } = "unaffiliated";
    public string EnvelopeTier { get; set; } = "minor";
    public long TotalBoundJadePool { get; set; }
    public int QiBonusPercent { get; set; }
    public int RemainingSlots { get; set; }
    public List<string> ClaimedAccountIds { get; set; } = new();
}

public sealed record CombatSummaryRequest(
    string TrialMode,        // BreakthroughGatekeeper | OrthodoxBanditChief | CultBloodCrucible
    bool Victory,
    float ElapsedSec,
    float TotalDamageDealt,
    float BossMaxHp,
    int SkillCasts,
    int PerfectParries,
    int PerfectDodges,
    int HealingPillsUsed,
    float ClientReportedCp,
    string SessionNonce);

public sealed record CombatValidationResponse(
    bool Verified,
    string Message,
    List<string> AuditFlags,
    TriggerOfferDto? TriggerOfferUnlocked,
    PlayerSaveSnapshot Profile);

public sealed class AntiCheatAuditEntry
{
    public long UtcUnix { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public string AccountId { get; set; } = string.Empty;
    public string TrialMode { get; set; } = string.Empty;
    public bool Verified { get; set; }
    public List<string> Flags { get; set; } = new();
    public float ObservedDps { get; set; }
    public float MaxAllowedDps { get; set; }
    public float ElapsedSec { get; set; }
}
