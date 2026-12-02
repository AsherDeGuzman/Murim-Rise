using System;

namespace MurimRise.Core.Config
{
    public enum SeasonPhase
    {
        Preparation = 1, // Week 1: Uneasy Peace (Betrayal Open)
        Escalation = 2,  // Week 2: Border Skirmishes (Betrayal Open)
        WarWeek = 3,     // Week 3: Broken Truce (Betrayal Locked)
        Resolution = 4   // Week 4: The Reckoning (Betrayal Locked)
    }

    public enum TruceMeterStage
    {
        UneasyPeace = 0,      // 0..33%
        BorderSkirmishes = 1, // 34..66%
        BrokenTruce = 2       // 67..100%
    }

    public enum WarFrontKind
    {
        FrontlineStrongholds = 1, // PvP / high-CP raids
        SupplyLinesSabotage = 2,  // Async PvE / crafting War Kits -> buffs/debuffs Frontline
        ShadowFront = 3           // Co-op Heaven Usurping interception -> guaranteed personal rewards
    }

    public enum LeadershipTitle
    {
        None = 0,
        ClanMaster = 1,            // Orthodox (7)
        SupremeAllianceLeader = 2, // Orthodox (1): 50% Martial Assembly + 50% Council Vote
        DemonLord = 3,             // Cult (4)
        HeavenlyDemon = 4          // Cult (1): 100% Blood Succession Gauntlet
    }

    public enum StrategicDecreeKind
    {
        QiSurge = 1,   // +15% faction Idle Qi/sec for 4 hours
        WarRally = 2   // +10% faction War Score for 4 hours
    }

    /// <summary>
    /// Canonical M6 4-Week Seasonal War, Regional Truce Meter, Underdog Scaling,
    /// and 30-Day Asymmetric Leadership Formulas (Master Plan Section 8 & DesignData/economy_crafting_seasons.json).
    /// </summary>
    public static class SeasonalWarCatalog
    {
        public const int CycleDurationWeeks = 4;
        public const int LeadershipTermDays = 30;
        public const int MaxDailyStrategicDecrees = 2;
        public const int OrthodoxClanMasterCount = 7;
        public const int CultDemonLordCount = 4;
        public const int ClanMasterVoteWeight = 5;
        public const int ActiveMemberVoteWeight = 1;
        public const double MaxUnderdogMultiplier = 1.50;
        public const double MaxSupplyLineFortressBuffPercent = 25.0;

        public static bool IsBetrayalOpen(int seasonWeek) => seasonWeek is 1 or 2;

        public static SeasonPhase GetPhaseForWeek(int week) => week switch
        {
            1 => SeasonPhase.Preparation,
            2 => SeasonPhase.Escalation,
            3 => SeasonPhase.WarWeek,
            _ => SeasonPhase.Resolution
        };

        public static TruceMeterStage ResolveTruceStage(double trucePercent)
        {
            if (trucePercent >= 67.0) return TruceMeterStage.BrokenTruce;
            if (trucePercent >= 34.0) return TruceMeterStage.BorderSkirmishes;
            return TruceMeterStage.UneasyPeace;
        }

        /// <summary>
        /// Underdog Point Scaling formula from M0 economy_crafting_seasons.json:
        /// min(1.50, max(1.00, majorityActiveCount / max(1, underdogActiveCount)))
        /// </summary>
        public static double CalculateUnderdogMultiplier(int ownFactionActiveCount, int rivalFactionActiveCount)
        {
            if (ownFactionActiveCount >= rivalFactionActiveCount) return 1.00;
            double ratio = rivalFactionActiveCount / (double)Math.Max(1, ownFactionActiveCount);
            return Math.Min(MaxUnderdogMultiplier, Math.Max(1.00, ratio));
        }

        /// <summary>
        /// Orthodox Supreme Alliance Leader composite score: 50% Martial Assembly + 50% Alliance Council Vote.
        /// </summary>
        public static double CalculateAllianceLeaderCompositeScore(
            double assemblyScore,
            double maxAssemblyScore,
            long councilVotes,
            long maxCouncilVotes)
        {
            double normAssembly = maxAssemblyScore > 0 ? Math.Clamp(assemblyScore / maxAssemblyScore, 0.0, 1.0) : 0.0;
            double normVote = maxCouncilVotes > 0 ? Math.Clamp(councilVotes / (double)maxCouncilVotes, 0.0, 1.0) : 0.0;
            return (0.50 * normAssembly) + (0.50 * normVote);
        }
    }
}
