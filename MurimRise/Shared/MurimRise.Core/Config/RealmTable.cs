using System;
using System.Collections.Generic;

namespace MurimRise.Core.Config
{
    public sealed class RealmDefinition
    {
        public int RealmNumber { get; }          // 1..9
        public int RealmIndex => RealmNumber - 1; // 0..8
        public string Id { get; }
        public string Name { get; }
        public string PoliticalStanding { get; }
        public double BaseQiPerSec { get; }
        public double BaseOfflineCapHours { get; }
        public string BreakthroughPillId { get; }
        public string BreakthroughPillName { get; }
        public int BreakthroughPillQty { get; }

        public RealmDefinition(
            int realmNumber,
            string id,
            string name,
            string politicalStanding,
            double baseQiPerSec,
            double baseOfflineCapHours,
            string breakthroughPillId,
            string breakthroughPillName,
            int breakthroughPillQty)
        {
            RealmNumber = realmNumber;
            Id = id;
            Name = name;
            PoliticalStanding = politicalStanding;
            BaseQiPerSec = baseQiPerSec;
            BaseOfflineCapHours = baseOfflineCapHours;
            BreakthroughPillId = breakthroughPillId;
            BreakthroughPillName = breakthroughPillName;
            BreakthroughPillQty = breakthroughPillQty;
        }
    }

    /// <summary>
    /// Canonical M0 Grounded Realm Ladder (9 Realms x 4 Sub-Stages = 36 Milestones, capped at Martial Saint).
    /// Matches murim_rise_m0_economy_systems_sheet.md Section 1 & M3 Spec Pass 2.
    /// </summary>
    public static class RealmTable
    {
        public const int MaxRealmNumber = 9;
        public const int SubStagesPerRealm = 4;

        public static readonly string[] SubStageNames = { "Early", "Middle", "Late", "Peak" };

        public static readonly IReadOnlyList<RealmDefinition> All = new[]
        {
            new RealmDefinition(1, "body_tempering",  "Body Tempering",  "Village rookie",                         2.0,     4.0,  "pill_qi_gathering",     "Qi Gathering Pill",     1),
            new RealmDefinition(2, "third_rate",      "Third-Rate",      "Local sect disciple / Cult initiate",    8.0,     6.0,  "pill_meridian_opening", "Meridian Opening Pill", 2),
            new RealmDefinition(3, "second_rate",     "Second-Rate",     "Border field operative",                 30.0,    8.0,  "pill_spirit_essence",   "Spirit Essence Pill",   3),
            new RealmDefinition(4, "first_rate",      "First-Rate",      "Recognized elite fighter",               110.0,   8.0,  "pill_bone_tempering",   "Bone Tempering Pill",   5),
            new RealmDefinition(5, "peak_expert",     "Peak Expert",     "Clan captain / major wall",              380.0,   10.0, "pill_pure_yang_yin",    "Pure Yang / Yin Pill",  8),
            new RealmDefinition(6, "profound_master", "Profound Master", "Hall Commander / Sect Elder",            1300.0,  10.0, "pill_heart_intent",     "Heart-Intent Elixir",   12),
            new RealmDefinition(7, "supreme_master",  "Supreme Master",  "Clan Head / Demon Lord rival",           4200.0,  12.0, "pill_dragon_blood",     "Dragon-Blood Pill",     20),
            new RealmDefinition(8, "transcendent",    "Transcendent",    "Top 10 in Murim; succession contender",  13000.0, 12.0, "pill_heaven_forged",    "Heaven-Forged Pill",    35),
            new RealmDefinition(9, "martial_saint",   "Martial Saint",   "Era-defining legend",                    40000.0, 12.0, "pill_saint_ascension",  "Saint Ascension Elixir",50)
        };

        public static RealmDefinition GetByNumber(int realmNumber)
        {
            int idx = Math.Clamp(realmNumber, 1, MaxRealmNumber) - 1;
            return All[idx];
        }

        public static string GetSubStageLabel(int subStageNumber)
        {
            int idx = Math.Clamp(subStageNumber, 1, SubStagesPerRealm) - 1;
            return SubStageNames[idx];
        }
    }
}
