using System;
using System.Collections.Generic;
using System.IO;
using MurimRise.Data;
using UnityEngine;

namespace MurimRise.Core
{
    /// <summary>
    /// Milestone M2 Vertical Slice persistent state:
    /// - Faction allegiance (Quiet Village -> Orthodox Alliance / Heavenly Demon Cult)
    /// - Phase 2 Faction Entry Trials (The Letter of Merit & The Blood Crucible)
    /// - Four Progression Pillars (Cultivation, Meridians, Martial Mastery, Murim Standing)
    /// - Alchemy crafting & idle gathered Dew Lotus herbs, Healing Pills, Equipment upgrades
    /// - Regional Truce Meter, Heaven Usurping Investigation Board, Collection Book, Mail
    /// - Offline Claim Scroll UTC timestamp calculator
    /// </summary>
    public class MurimVerticalSliceState : MonoBehaviour
    {
        private const string PrefLastSeenUtc = "MurimRise_LastSeenUtcTicks";

        [Header("Core Reference")]
        public CultivationManager cultivation;

        [Header("Faction & Allegiance")]
        public FactionId currentFaction = FactionId.Unaffiliated;

        [Header("Phase 2 — Orthodox Alliance: The Letter of Merit")]
        public int bountyBanditScoutsDefeated;
        public int bountyKnifeThrowersDefeated;
        public int bountyHighwayBruisersDefeated;
        public const int BountyScoutsGoal = 3;
        public const int BountyKnivesGoal = 2;
        public const int BountyBruisersGoal = 1;
        public bool hasRecommendationSeal;
        public bool banditChiefDefeated;

        [Header("Phase 2 — Heavenly Demon Cult: The Blood Crucible")]
        public bool bloodCrucibleCleared;

        [Header("Four Progression Pillars (M2 Live Upgrades)")]
        public int meridianRenLevel;   // HP & Qi Regen (Unlocks at Third-Rate)
        public int meridianDuLevel;    // ATK & Crit DMG (Unlocks at Third-Rate)
        public int weaponProficiencyLevel = 1;
        public int weaponProficiencyXp;
        public int techniqueLevel = 1;
        public int murimReputation = 10;

        [Header("Equipment & Inventory")]
        public int swordUpgradeLevel = 0;
        public int robeUpgradeLevel = 0;
        public int herbDewLotus = 12;
        public int healingPills = 5;

        [Header("Pavilion Gacha Prototype (M0 Drop Table + Hard Pity)")]
        public int coreLegendaryPity;   // Hard pity 50
        public int featuredMythicPity;  // Hard pity 100
        public int totalManualsOwned = 1;
        public string lastGachaPullSummary = "No draws yet (Legendary 50 / Featured Mythic 100 hard pity).";

        [Header("World: Regional Truce Meter & Investigation Board")]
        [Range(0f, 100f)]
        public float regionalTruceMeterPercent = 14f;
        public List<InvestigationClueEntry> investigationClues = new List<InvestigationClueEntry>();
        public readonly HashSet<string> discoveredCollectionIds = new HashSet<string>();
        public bool welcomeMailClaimed;

        [Header("Offline Claim Scroll")]
        public OfflineClaimSummary pendingOfflineSummary;
        private double _herbGatherAccum;

        public event Action OnVerticalSliceChanged;
        public event Action<FactionId> OnFactionJoined;
        public event Action<string> OnToastMessage;

        public int CompletedVillageBounties
        {
            get
            {
                int c = 0;
                if (bountyBanditScoutsDefeated >= BountyScoutsGoal) c++;
                if (bountyKnifeThrowersDefeated >= BountyKnivesGoal) c++;
                if (bountyHighwayBruisersDefeated >= BountyBruisersGoal) c++;
                return c;
            }
        }

        public bool IsThirdRateOrHigher => cultivation != null && cultivation.realmIndex >= 1;
        public bool CanSwearOrthodoxAlliance => currentFaction == FactionId.Unaffiliated && IsThirdRateOrHigher && hasRecommendationSeal && banditChiefDefeated;
        public bool CanSwearHeavenlyDemonCult => currentFaction == FactionId.Unaffiliated && IsThirdRateOrHigher && bloodCrucibleCleared;

        public string TrucePhaseLabel
        {
            get
            {
                if (regionalTruceMeterPercent >= 67f) return "Broken Truce";
                if (regionalTruceMeterPercent >= 34f) return "Border Skirmishes";
                return "Uneasy Peace";
            }
        }

        public List<OrganizationSummaryData> All11Organizations { get; private set; } = new List<OrganizationSummaryData>();

        private void Awake()
        {
            InitInvestigationBoard();
            LoadOrganizationsJson();
            discoveredCollectionIds.Add("npc_village_elder");
            discoveredCollectionIds.Add("npc_orthodox_envoy");
            discoveredCollectionIds.Add("npc_cult_emissary");
            ComputeOfflineGainsOnStartup();
        }

        private void Update()
        {
            // Herbalism folded into automated idle gathering (Master Plan Section 07)
            _herbGatherAccum += Time.deltaTime;
            if (_herbGatherAccum >= 18.0)
            {
                _herbGatherAccum = 0.0;
                herbDewLotus++;
                OnVerticalSliceChanged?.Invoke();
            }
        }

        private void OnApplicationQuit() => SaveTimestamp();
        private void OnApplicationPause(bool paused) { if (paused) SaveTimestamp(); }

        private void SaveTimestamp()
        {
            PlayerPrefs.SetString(PrefLastSeenUtc, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }

        private void InitInvestigationBoard()
        {
            investigationClues.Clear();
            investigationClues.Add(new InvestigationClueEntry
            {
                id = "clue_01",
                title = "I. The Silent Catalyst (Inside Betrayal)",
                summary = "Dormant dual-half toxin planted in both camps to detonate when two Transcendent Qi signatures collided.",
                orthodoxLead = "Quiet Village apothecary ledger missing 40 vials of Pale Lotus catalyst.",
                cultLead = "Intercepted Nether Hall reagent tag found near the Duel Valley ridge.",
                unlocked = true // Uncovered in Phase 1 Quiet Village tutorial!
            });
            investigationClues.Add(new InvestigationClueEntry
            {
                id = "clue_02",
                title = "II. The Buried Inversion Array",
                summary = "Subterranean suppression array carved beneath the duel site inverted both masters' final techniques.",
                orthodoxLead = "Zhuge geomagnetic survey notes — unlock by swearing into Orthodox Alliance.",
                cultLead = "Shadow Hall excavation map — unlock by swearing into Heavenly Demon Cult.",
                unlocked = false
            });
            investigationClues.Add(new InvestigationClueEntry
            {
                id = "clue_03",
                title = "III. The Aftermath & Broken Sword",
                summary = "Heavenly Demon sealed himself on Demon Mountain; Alliance Leader vanished leaving only a shattered sword.",
                orthodoxLead = "Masked Heaven Usurping insignia etched on a broken jian hilt.",
                cultLead = "Blood-script decree warning of traitors wearing both banners.",
                unlocked = false
            });
        }

        private void LoadOrganizationsJson()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "DesignData", "organizations.json");
            if (!File.Exists(path)) return;
            var root = JsonUtility.FromJson<OrganizationsRootData>(File.ReadAllText(path));
            if (root != null && root.organizations != null)
                All11Organizations = new List<OrganizationSummaryData>(root.organizations);
        }

        // --- Offline Claim Scroll Calculator (Server-timestamp prototype mirror) ---
        public void ComputeOfflineGainsOnStartup()
        {
            string saved = PlayerPrefs.GetString(PrefLastSeenUtc, "");
            double elapsedSec = 0.0;
            if (long.TryParse(saved, out long ticks))
            {
                elapsedSec = (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds;
            }
            else
            {
                // First-ever launch: seed a 15-minute Quiet Village arrival scroll so players can experience the Offline Claim Scroll immediately!
                elapsedSec = 900.0;
            }

            if (elapsedSec >= 60.0)
            {
                pendingOfflineSummary = BuildOfflineSummary(elapsedSec);
            }
            SaveTimestamp();
        }

        public void SimulateOfflineTimeHours(double hours)
        {
            pendingOfflineSummary = BuildOfflineSummary(hours * 3600.0);
            OnVerticalSliceChanged?.Invoke();
        }

        private OfflineClaimSummary BuildOfflineSummary(double rawSeconds)
        {
            int vip = cultivation != null ? cultivation.vipTier : 0;
            int rIdx = cultivation != null ? Mathf.Clamp(cultivation.realmIndex, 0, 8) : 0;
            double capHours = CultivationMath.BaseOfflineCapHoursByRealm[rIdx] + CultivationMath.GetVipOfflineCapBonusHours(vip);
            double capped = Math.Min(rawSeconds, capHours * 3600.0);
            double qiRate = cultivation != null ? cultivation.CurrentQiPerSec : 2.0;
            double eff = CultivationMath.GetOfflineEfficiency(vip, false); // Exact M0 md: 85% base, 95% VIP 7, 100% VIP 10/Supreme
            double qi = CultivationMath.CalculateOfflineQi(qiRate, capped, capHours, eff);
            long silver = (long)Math.Max(50, Math.Round((capped / 60.0) * 18.0));
            int herbs = Math.Max(1, (int)(capped / 120.0));

            return new OfflineClaimSummary
            {
                elapsedSeconds = rawSeconds,
                cappedSeconds = capped,
                capHours = capHours,
                qiEarned = qi,
                silverEarned = silver,
                herbsFound = herbs,
                vipBonusPercent = (float)(eff * 100.0)
            };
        }

        public bool ClaimOfflineScroll()
        {
            if (pendingOfflineSummary == null) return false;
            var s = pendingOfflineSummary;
            cultivation?.AddCombatRewards(s.qiEarned, s.silverEarned);
            herbDewLotus += s.herbsFound;
            pendingOfflineSummary = null;
            SaveTimestamp();
            OnToastMessage?.Invoke($"Claimed Offline Scroll: +{NumberFormatter.Format(s.qiEarned)} Qi, +{NumberFormatter.Format(s.silverEarned)} Silver, +{s.herbsFound} Dew Lotus!");
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        // --- Combat Kill Tracking, Bounties, Collection Book & Truce Meter ---
        public void RecordEnemyDefeated(EnemyArchetype archetype)
        {
            discoveredCollectionIds.Add(archetype.ToString());
            weaponProficiencyXp += 20;
            if (weaponProficiencyXp >= weaponProficiencyLevel * 60)
            {
                weaponProficiencyXp = 0;
                weaponProficiencyLevel++;
                OnToastMessage?.Invoke($"Sword Proficiency reached Lv.{weaponProficiencyLevel}!");
            }

            if (UnityEngine.Random.value < 0.45f) herbDewLotus++;

            bool sealedNow = false;
            switch (archetype)
            {
                case EnemyArchetype.BanditScout:
                    if (bountyBanditScoutsDefeated < BountyScoutsGoal) bountyBanditScoutsDefeated++;
                    break;
                case EnemyArchetype.BanditKnifeThrower:
                    if (bountyKnifeThrowersDefeated < BountyKnivesGoal) bountyKnifeThrowersDefeated++;
                    break;
                case EnemyArchetype.HighwayBruiser:
                    if (bountyHighwayBruisersDefeated < BountyBruisersGoal) bountyHighwayBruisersDefeated++;
                    break;
                case EnemyArchetype.BossBanditChief:
                    banditChiefDefeated = true;
                    murimReputation += 120;
                    regionalTruceMeterPercent = Mathf.Min(100f, regionalTruceMeterPercent + 16f);
                    OnToastMessage?.Invoke("Quiet Village Bandit Chief defeated! Letter of Merit boss requirement complete!");
                    break;
                case EnemyArchetype.BossCultEnforcer:
                    bloodCrucibleCleared = true;
                    murimReputation += 120;
                    regionalTruceMeterPercent = Mathf.Min(100f, regionalTruceMeterPercent + 18f);
                    OnToastMessage?.Invoke("Cult Enforcer bested in the Blood Crucible! You may swear into the Heavenly Demon Cult!");
                    break;
            }

            if (!hasRecommendationSeal && CompletedVillageBounties >= 3)
            {
                hasRecommendationSeal = true;
                sealedNow = true;
                murimReputation += 80;
                regionalTruceMeterPercent = Mathf.Min(100f, regionalTruceMeterPercent + 10f);
            }
            else
            {
                regionalTruceMeterPercent = Mathf.Min(100f, regionalTruceMeterPercent + 1.5f);
            }

            if (sealedNow)
                OnToastMessage?.Invoke("All 3 Village-Defense Bounties cleared! Earned the Orthodox Recommendation Seal!");

            OnVerticalSliceChanged?.Invoke();
        }

        public void RecordBloodCrucibleSurvived()
        {
            bloodCrucibleCleared = true;
            murimReputation += 120;
            regionalTruceMeterPercent = Mathf.Min(100f, regionalTruceMeterPercent + 18f);
            OnToastMessage?.Invoke("Survived 60s Blood Crucible without healing pills! Heavenly Demon Cult awaits your oath!");
            OnVerticalSliceChanged?.Invoke();
        }

        // --- Swear Faction Allegiance (Triggers Immediate Faction-Reactive UI Theme Switch!) ---
        public bool TrySwearAllegiance(FactionId faction)
        {
            if (faction == FactionId.OrthodoxAlliance && !CanSwearOrthodoxAlliance)
            {
                OnToastMessage?.Invoke("Orthodox Alliance requires: Third-Rate Warrior + 3 Village Bounties + Bandit Chief defeated.");
                return false;
            }
            if (faction == FactionId.HeavenlyDemonCult && !CanSwearHeavenlyDemonCult)
            {
                OnToastMessage?.Invoke("Heavenly Demon Cult requires: Third-Rate Warrior + clear 60s Blood Crucible (no healing pills).");
                return false;
            }

            currentFaction = faction;
            murimReputation += 250;
            if (investigationClues.Count > 1) investigationClues[1].unlocked = true;

            string fName = faction == FactionId.OrthodoxAlliance ? "Orthodox Alliance (Jeongpa)" : "Heavenly Demon Cult (Ma-Gyo)";
            OnToastMessage?.Invoke($"ALLEGIANCE SWORN: Joined {fName}! UI theme, aura & Investigation Board updated!");
            OnFactionJoined?.Invoke(faction);
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        // --- Four Progression Pillar Upgrades (Character Tab) ---
        public float GetTotalBonusAttack() => meridianDuLevel * 14f + swordUpgradeLevel * 18f + (weaponProficiencyLevel - 1) * 8f;
        public float GetTotalBonusHp() => meridianRenLevel * 95f + robeUpgradeLevel * 120f;
        public float GetTechniqueDamageFactor() => 1f + (techniqueLevel - 1) * 0.10f;

        public bool TryUpgradeMeridian(bool isDuOffense)
        {
            if (!IsThirdRateOrHigher) { OnToastMessage?.Invoke("Meridians unlock at Third-Rate Warrior!"); return false; }
            long cost = 400 + (isDuOffense ? meridianDuLevel : meridianRenLevel) * 250;
            if (cultivation == null || cultivation.silver < cost) { OnToastMessage?.Invoke($"Need {NumberFormatter.Format(cost)} Silver."); return false; }
            cultivation.silver -= cost;
            if (isDuOffense) meridianDuLevel++; else meridianRenLevel++;
            OnToastMessage?.Invoke(isDuOffense ? $"Du Vessel (Offense) -> Lv.{meridianDuLevel}!" : $"Ren Vessel (Sustain) -> Lv.{meridianRenLevel}!");
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeEquipment(bool isSword)
        {
            int cur = isSword ? swordUpgradeLevel : robeUpgradeLevel;
            long cost = 300 + cur * 220;
            if (cultivation == null || cultivation.silver < cost) { OnToastMessage?.Invoke($"Need {NumberFormatter.Format(cost)} Silver."); return false; }
            cultivation.silver -= cost;
            if (isSword) swordUpgradeLevel++; else robeUpgradeLevel++;
            OnToastMessage?.Invoke(isSword ? $"Tempered Iron Jian +{swordUpgradeLevel}!" : $"Refined Frontier Robe +{robeUpgradeLevel}!");
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeTechnique()
        {
            long cost = 350 + techniqueLevel * 300;
            if (cultivation == null || cultivation.silver < cost) { OnToastMessage?.Invoke($"Need {NumberFormatter.Format(cost)} Silver."); return false; }
            cultivation.silver -= cost;
            techniqueLevel++;
            OnToastMessage?.Invoke($"Martial Mastery Techniques -> Lv.{techniqueLevel} (+10% Skill Multiplier)!");
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        // --- Basic Alchemy Furnace (Pavilion Tab — M0 Sinks) ---
        public bool TryCraftPill(string pillType)
        {
            if (cultivation == null) return false;
            if (pillType == "breakthrough")
            {
                if (herbDewLotus < 5 || cultivation.silver < 400) { OnToastMessage?.Invoke("Need 5 Dew Lotus + 400 Silver."); return false; }
                herbDewLotus -= 5; cultivation.silver -= 400; cultivation.breakthroughPills++;
                OnToastMessage?.Invoke("Alchemy Furnace brewed 1x Breakthrough Pill!");
            }
            else if (pillType == "calming")
            {
                if (herbDewLotus < 3 || cultivation.silver < 250) { OnToastMessage?.Invoke("Need 3 Dew Lotus + 250 Silver."); return false; }
                herbDewLotus -= 3; cultivation.silver -= 250; cultivation.calmingPills++;
                OnToastMessage?.Invoke("Alchemy Furnace brewed 1x Meridian Calming Pill!");
            }
            else // healing pill
            {
                if (herbDewLotus < 2 || cultivation.silver < 150) { OnToastMessage?.Invoke("Need 2 Dew Lotus + 150 Silver."); return false; }
                herbDewLotus -= 2; cultivation.silver -= 150; healingPills++;
                OnToastMessage?.Invoke("Alchemy Furnace brewed 1x Herbal Healing Pill!");
            }
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        // --- Pavilion of Lost Arts Local Prototype Pull (Mirrors M0 Drop Rates & 50/100 Pity!) ---
        public bool TryPrototypeGachaPull(int count)
        {
            long jadeCost = count * 160;
            if (cultivation == null || cultivation.boundJade < jadeCost)
            {
                OnToastMessage?.Invoke($"Need {jadeCost} Jade for {count}x draw.");
                return false;
            }
            cultivation.boundJade -= jadeCost;
            string best = "Rare: Wandering Warrior Qi Notes";
            int bestRank = 0;

            for (int i = 0; i < count; i++)
            {
                coreLegendaryPity++;
                featuredMythicPity++;
                float roll = UnityEngine.Random.Range(0f, 100f);

                if (featuredMythicPity >= 100 || roll < 1.2f)
                {
                    featuredMythicPity = 0;
                    best = "MYTHIC: Heaven Usurping Inversion Seal!"; bestRank = 3;
                    totalManualsOwned++;
                }
                else if (coreLegendaryPity >= 50 || roll < 6.0f)
                {
                    coreLegendaryPity = 0;
                    if (bestRank < 2) { best = "LEGENDARY: Mount Hua Seven-Blossom Manual!"; bestRank = 2; }
                    totalManualsOwned++;
                }
                else if (roll < 25.0f)
                {
                    if (bestRank < 1) { best = "EPIC: Cold-Iron Martial Sword!"; bestRank = 1; }
                }
            }

            lastGachaPullSummary = $"Last {count}x Draw -> {best}  (Pity: Leg {coreLegendaryPity}/50 | Mythic {featuredMythicPity}/100)";
            OnToastMessage?.Invoke(best);
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        public bool TryClaimWelcomeMail()
        {
            if (welcomeMailClaimed || cultivation == null) return false;
            welcomeMailClaimed = true;
            cultivation.silver += 1500;
            cultivation.boundJade += 480;
            herbDewLotus += 10;
            OnToastMessage?.Invoke("Claimed Welcome Mail: +1,500 Silver, +480 Bound Jade, +10 Dew Lotus!");
            OnVerticalSliceChanged?.Invoke();
            return true;
        }

        public string GetActiveQuestSummary()
        {
            if (currentFaction != FactionId.Unaffiliated)
                return $"Sworn to {(currentFaction == FactionId.OrthodoxAlliance ? "Orthodox Alliance" : "Heavenly Demon Cult")}! Investigate Heaven Usurping in World tab.";
            if (!IsThirdRateOrHigher)
                return $"Quest: Reach Third-Rate Warrior & clear Village Bounties ({CompletedVillageBounties}/3).";
            if (!hasRecommendationSeal && !bloodCrucibleCleared)
                return $"Quest: Open ORG tab -> Earn Letter of Merit ({CompletedVillageBounties}/3) OR clear Blood Crucible!";
            return "Quest: Open ORG tab to finish your Faction Entry Trial & swear allegiance!";
        }
    }
}
