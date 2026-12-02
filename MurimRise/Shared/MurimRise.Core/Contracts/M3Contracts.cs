using System;
using System.Collections.Generic;

namespace MurimRise.Core.Contracts
{
    public static class ErrorCodes
    {
        public const string MissingIdempotencyKey = "MISSING_IDEMPOTENCY_KEY";
        public const string InsufficientQi = "INSUFFICIENT_QI";
        public const string PeakRequiresBreakthrough = "PEAK_REQUIRES_BREAKTHROUGH";
        public const string InsufficientJade = "INSUFFICIENT_JADE";
        public const string InsufficientPills = "INSUFFICIENT_PILLS";
        public const string MeridianRecoveryActive = "MERIDIAN_RECOVERY_ACTIVE";
        public const string DailyVipAlreadyClaimed = "DAILY_VIP_ALREADY_CLAIMED";
        public const string DuplicateReceipt = "DUPLICATE_RECEIPT";
        public const string InvalidReceipt = "INVALID_RECEIPT";
        public const string InvalidBanner = "INVALID_BANNER";
        public const string InvalidPullCount = "INVALID_PULL_COUNT";
        public const string TrialNotFound = "TRIAL_NOT_FOUND";
        public const string TrialExpired = "TRIAL_EXPIRED";
        public const string CombatVerificationRejected = "COMBAT_VERIFICATION_REJECTED";
    }

    public sealed class ApiErrorResponse
    {
        public string ErrorCode { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    // --- Pass 1: Auth & Player Profile ---
    public sealed class GuestAuthRequest
    {
        public string DeviceId { get; set; } = string.Empty;
    }

    public sealed class GuestAuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public Guid PlayerId { get; set; }
        public bool IsNewAccount { get; set; }
    }

    public sealed class InventoryItemDto
    {
        public string ItemId { get; set; } = string.Empty;
        public string ItemType { get; set; } = string.Empty;
        public long Quantity { get; set; }
        public int StarLevel { get; set; }
    }

    public sealed class PlayerStateDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public int RealmIndex { get; set; }
        public int SubStage { get; set; }
        public double CurrentQi { get; set; }
        public double QiPerSec { get; set; }
        public long Silver { get; set; }
        public long Jade { get; set; }
        public int VipLevel { get; set; }
        public long VipXp { get; set; }
        public bool HasSupremeCard { get; set; }
        public DateTime? MeridianRecoveryUntilUtc { get; set; }
        public List<InventoryItemDto> Inventory { get; set; } = new List<InventoryItemDto>();
    }

    // --- Pass 2: Cultivation & Offline Claims ---
    public sealed class CultivationSyncResponse
    {
        public double QiAdded { get; set; }
        public double CurrentQi { get; set; }
        public double QiPerSec { get; set; }
    }

    public sealed class OfflineClaimResponseDto
    {
        public double SecondsAway { get; set; }
        public double CappedSeconds { get; set; }
        public double Efficiency { get; set; }
        public double QiEarned { get; set; }
        public double CurrentQi { get; set; }
    }

    public sealed class RefineResponseDto
    {
        public int RealmIndex { get; set; }
        public int SubStage { get; set; }
        public double QiSpent { get; set; }
        public double CurrentQi { get; set; }
    }

    // --- Pass 3: Ledger, VIP & Mockable IAP ---
    public sealed class VipDailyClaimResponse
    {
        public long VipXpGranted { get; set; }
        public long TotalVipXp { get; set; }
        public int VipLevel { get; set; }
    }

    public sealed class IapVerifyRequest
    {
        public string Platform { get; set; } = "Mock";
        public string ProductId { get; set; } = string.Empty;
        public string ReceiptToken { get; set; } = string.Empty;
    }

    public sealed class IapVerifyResponse
    {
        public string ProductId { get; set; } = string.Empty;
        public long JadeGranted { get; set; }
        public long VipXpGranted { get; set; }
        public bool WasFirstPurchaseBonus { get; set; }
        public long TotalJade { get; set; }
        public int VipLevel { get; set; }
        public long TotalVipXp { get; set; }
    }

    public sealed class CurrencyLedgerEntryDto
    {
        public Guid Id { get; set; }
        public string CurrencyType { get; set; } = string.Empty;
        public long Delta { get; set; }
        public long BalanceAfter { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedUtc { get; set; }
    }

    // --- Pass 4: Gacha Engine (Pavilion of Lost Arts) ---
    public sealed class GachaPityStateDto
    {
        public string BannerId { get; set; } = string.Empty;
        public int PullsSinceEpic { get; set; }
        public int PullsSinceLegendary { get; set; }
        public int PullsSinceMythic { get; set; }
        public bool GuaranteedFeaturedNext { get; set; }
    }

    public sealed class PublishedGachaItemDto
    {
        public string ItemId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ItemType { get; set; } = string.Empty;
        public string Rarity { get; set; } = string.Empty;
        public double DropRatePercent { get; set; }
    }

    public sealed class GachaBannerViewDto
    {
        public string BannerId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int SinglePullJadeCost { get; set; }
        public int TenPullJadeCost { get; set; }
        public int LegendaryHardPity { get; set; }
        public int MythicHardPity { get; set; }
        public bool TenPullEpicPlusGuarantee { get; set; }
        public List<PublishedGachaItemDto> PublishedRates { get; set; } = new List<PublishedGachaItemDto>();
        public GachaPityStateDto PlayerPity { get; set; } = new GachaPityStateDto();
    }

    public sealed class GachaPullRequest
    {
        public string BannerId { get; set; } = "featured_limited";
        public int Count { get; set; } = 1;
    }

    public sealed class GachaPullItemResultDto
    {
        public string ItemId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ItemType { get; set; } = string.Empty;
        public string Rarity { get; set; } = string.Empty;
        public bool IsDuplicate { get; set; }
        public int ShardsGranted { get; set; }
        public int RefiningDustGranted { get; set; }
        public bool TriggeredHardPity { get; set; }
    }

    public sealed class GachaPullResponse
    {
        public long RemainingJade { get; set; }
        public List<GachaPullItemResultDto> Results { get; set; } = new List<GachaPullItemResultDto>();
        public GachaPityStateDto UpdatedPity { get; set; } = new GachaPityStateDto();
    }

    // --- Pass 5: Combat Verification & Breakthrough Trials ---
    public sealed class TrialBossConfigDto
    {
        public string BossName { get; set; } = string.Empty;
        public int TargetRealm { get; set; }
        public double BossMaxHp { get; set; }
        public double BossDef { get; set; }
        public double RecommendedAutoCp { get; set; }
        public double ClearableManualCp { get; set; }
        public int TimeLimitSeconds { get; set; }
    }

    public sealed class TrialStartResponse
    {
        public Guid TrialSessionId { get; set; }
        public TrialBossConfigDto BossConfig { get; set; } = new TrialBossConfigDto();
        public DateTime ExpiresUtc { get; set; }
    }

    public sealed class SkillCastRecordDto
    {
        public string SkillId { get; set; } = string.Empty;
        public double CastAtSeconds { get; set; }
        public double CooldownSeconds { get; set; }
    }

    public sealed class TrialCompleteRequest
    {
        public Guid TrialSessionId { get; set; }
        public string Outcome { get; set; } = "Victory"; // Victory | Defeat
        public double DurationSeconds { get; set; }
        public double TotalDamageDealt { get; set; }
        public int InterruptsLanded { get; set; }
        public List<SkillCastRecordDto> SkillsCast { get; set; } = new List<SkillCastRecordDto>();
    }

    public sealed class TrialCompleteResponse
    {
        public string Status { get; set; } = string.Empty; // Passed | Failed | Rejected
        public string Message { get; set; } = string.Empty;
        public int RealmIndex { get; set; }
        public int SubStage { get; set; }
        public double CurrentQi { get; set; }
        public DateTime? MeridianRecoveryUntilUtc { get; set; }
    }

    public sealed class TrialRecoverRequest
    {
        public string Method { get; set; } = "CalmingPill"; // CalmingPill | Jade
    }

    public sealed class TrialRecoverResponse
    {
        public bool Recovered { get; set; }
        public string MethodUsed { get; set; } = string.Empty;
        public long RemainingJade { get; set; }
        public long RemainingCalmingPills { get; set; }
    }
}
