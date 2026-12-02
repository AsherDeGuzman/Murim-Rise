using System;
using System.Collections.Generic;

namespace MurimRise.Core.Contracts
{
    public static class M5ErrorCodes
    {
        public const string UnknownRecipe = "UNKNOWN_RECIPE";
        public const string CraftingQueueFull = "CRAFTING_QUEUE_FULL";
        public const string InsufficientIngredients = "INSUFFICIENT_INGREDIENTS";
        public const string InsufficientSilver = "INSUFFICIENT_SILVER";
        public const string CraftNotReady = "CRAFT_NOT_READY";
        public const string CraftJobNotFound = "CRAFT_JOB_NOT_FOUND";
        public const string MarketSellingGateNotMet = "MARKET_SELLING_GATE_NOT_MET";
        public const string ItemIsAccountBound = "ITEM_IS_ACCOUNT_BOUND";
        public const string ItemIsBindOnPurchase = "ITEM_IS_BIND_ON_PURCHASE";
        public const string PriceOutsideAntiRmtBand = "PRICE_OUTSIDE_ANTI_RMT_BAND";
        public const string NoMatchingMarketListing = "NO_MATCHING_MARKET_LISTING";
        public const string UnknownInvestigationClue = "UNKNOWN_INVESTIGATION_CLUE";
        public const string CoopRaidNotActive = "COOP_RAID_NOT_ACTIVE";
    }

    // --- Crafting ---
    public sealed class StartCraftRequest
    {
        public string RecipeId { get; set; } = string.Empty;
    }

    public sealed class CraftJobDto
    {
        public Guid JobId { get; set; }
        public string Station { get; set; } = string.Empty;
        public string RecipeId { get; set; } = string.Empty;
        public string OutputItemId { get; set; } = string.Empty;
        public DateTime StartedUtc { get; set; }
        public DateTime CompletesUtc { get; set; }
        public bool IsClaimed { get; set; }
        public double OrgSynergyBonusPercent { get; set; }
    }

    public sealed class ClaimCraftResponse
    {
        public Guid JobId { get; set; }
        public string OutputItemId { get; set; } = string.Empty;
        public long QuantityGranted { get; set; }
    }

    // --- Martial Exchange (Anti-RMT Anonymous Marketplace) ---
    public sealed class CreateMarketListingRequest
    {
        public string ItemId { get; set; } = string.Empty;
        public long Quantity { get; set; } = 1;
        public long UnitPrice { get; set; }
    }

    public sealed class MarketListingDto
    {
        public Guid ListingId { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public long Quantity { get; set; }
        public long UnitPrice { get; set; }
        public long Rolling7DayAverage { get; set; }
        public long MinAllowedPrice { get; set; }
        public long MaxAllowedPrice { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    public sealed class BuyLowestMarketRequest
    {
        public string ItemId { get; set; } = string.Empty;
        public long MaxUnitPrice { get; set; }
    }

    public sealed class BuyLowestMarketResponse
    {
        public Guid MatchedListingId { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public long QuantityPurchased { get; set; }
        public long TotalPaid { get; set; }
        public long SellerTaxDeducted { get; set; }
        public double SellerTaxPercent { get; set; }
        public bool BoundOnPurchase { get; set; } = true;
        public long VipXpGranted { get; set; } = 0; // Strictly ALWAYS 0 for Marketplace trades!
    }

    // --- Investigation Board & Co-op Bosses ---
    public sealed class InvestigationPillarStateDto
    {
        public string ClueId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Revelation { get; set; } = string.Empty;
        public bool OrthodoxHalfUnlocked { get; set; }
        public string OrthodoxEvidence { get; set; } = string.Empty;
        public bool CultHalfUnlocked { get; set; }
        public string CultEvidence { get; set; } = string.Empty;
        public bool IsFullySolved => OrthodoxHalfUnlocked && CultHalfUnlocked;
    }

    public sealed class UnlockClueRequest
    {
        public string ClueId { get; set; } = string.Empty;
        public string Source { get; set; } = "BossDrop";
    }

    public sealed class CoopBossRaidDto
    {
        public Guid RaidId { get; set; }
        public string BossId { get; set; } = string.Empty;
        public string BossName { get; set; } = string.Empty;
        public double MaxHp { get; set; }
        public double RemainingHp { get; set; }
        public string Status { get; set; } = string.Empty;
        public int ParticipantCount { get; set; }
    }

    public sealed class CoopBossContributeRequest
    {
        public Guid RaidId { get; set; }
        public double DamageDealt { get; set; }
    }

    public sealed class CoopBossContributeResponse
    {
        public Guid RaidId { get; set; }
        public double RemainingBossHp { get; set; }
        public bool BossDefeated { get; set; }
        public long SilverReward { get; set; }
        public string? UnlockedClueId { get; set; }
    }
}
