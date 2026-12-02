using System.Collections.Generic;

namespace MurimRise.Core.Config
{
    public enum GachaRarity
    {
        Rare = 1,
        Epic = 2,
        Legendary = 3,
        MythicStandard = 4,
        MythicFeatured = 5
    }

    public sealed class GachaBannerDefinition
    {
        public string BannerId { get; }
        public string LegacyId { get; }
        public string DisplayName { get; }
        public bool IsFeaturedLimited { get; }
        public int LegendaryHardPity { get; }
        public int MythicHardPity { get; }
        public double MythicRatePercent { get; }
        public double LegendaryRatePercent { get; }
        public double EpicRatePercent { get; }
        public double RareRatePercent { get; }

        public GachaBannerDefinition(
            string bannerId,
            string legacyId,
            string displayName,
            bool isFeaturedLimited,
            int legendaryHardPity,
            int mythicHardPity,
            double mythicRatePercent,
            double legendaryRatePercent,
            double epicRatePercent,
            double rareRatePercent)
        {
            BannerId = bannerId;
            LegacyId = legacyId;
            DisplayName = displayName;
            IsFeaturedLimited = isFeaturedLimited;
            LegendaryHardPity = legendaryHardPity;
            MythicHardPity = mythicHardPity;
            MythicRatePercent = mythicRatePercent;
            LegendaryRatePercent = legendaryRatePercent;
            EpicRatePercent = epicRatePercent;
            RareRatePercent = rareRatePercent;
        }
    }

    /// <summary>
    /// Canonical M0 Pavilion of Lost Arts Gacha rates, pity rules, and duplicate shard conversion.
    /// Matches murim_rise_m0_economy_systems_sheet.md Section 3 & M3 Spec Pass 4.
    /// </summary>
    public static class GachaTables
    {
        public const int SinglePullJadeCost = 150;
        public const int TenPullJadeCost = 1500;
        public const int MaxAwakeningStars = 5;
        public const double AwakeningSkillMultiplierPerStar = 0.12; // +12% per star (+60% max at 5*)

        public static readonly GachaBannerDefinition CoreBanner = new GachaBannerDefinition(
            bannerId: "core_pavilion",
            legacyId: "banner_core_lost_arts",
            displayName: "Pavilion of Lost Arts — Core Banner",
            isFeaturedLimited: false,
            legendaryHardPity: 50,
            mythicHardPity: 120,
            mythicRatePercent: 1.0,
            legendaryRatePercent: 4.0,
            epicRatePercent: 18.0,
            rareRatePercent: 77.0);

        public static readonly GachaBannerDefinition FeaturedLimitedBanner = new GachaBannerDefinition(
            bannerId: "featured_limited",
            legacyId: "banner_featured_rotation_01",
            displayName: "Featured Limited Banner — Echoes of the Vacant Throne",
            isFeaturedLimited: true,
            legendaryHardPity: 50,
            mythicHardPity: 100,
            mythicRatePercent: 1.2, // 0.6% Featured + 0.6% Standard; 100% Featured on 2nd
            legendaryRatePercent: 4.8,
            epicRatePercent: 19.0,
            rareRatePercent: 75.0);

        public static readonly IReadOnlyList<GachaBannerDefinition> AllBanners = new[]
        {
            CoreBanner,
            FeaturedLimitedBanner
        };

        public static int GetDuplicateShards(GachaRarity rarity) => rarity switch
        {
            GachaRarity.MythicFeatured => 60,
            GachaRarity.MythicStandard => 60,
            GachaRarity.Legendary => 40,
            GachaRarity.Epic => 20,
            _ => 10
        };

        public static double GetAwakeningMultiplierBonus(int starLevel)
        {
            int clamped = starLevel < 0 ? 0 : (starLevel > MaxAwakeningStars ? MaxAwakeningStars : starLevel);
            return clamped * AwakeningSkillMultiplierPerStar;
        }
    }
}
