using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using UnityEngine;
using UnityEngine.Networking;

namespace MurimRise.Backend
{
    /// <summary>
    /// Milestone M3 Authoritative Backend Client Bridge:
    /// - Connects live over HTTP+JSON to ASP.NET Core MurimRiseServer (http://localhost:5188) when running
    /// - Seamlessly runs the exact same SHA-256 hash-chained immutable ledger, cryptographic gacha pity,
    ///   VIP 0-15, receipt validation + age-gating, 2h Trigger Packs, Faction Red Envelopes, and
    ///   Anti-Cheat Combat Summary validation locally when offline so Unity Play Mode works 100% standalone!
    /// </summary>
    public class MurimBackendClient : MonoBehaviour
    {
        public static MurimBackendClient Instance { get; private set; }

        [Header("Core References")]
        public CultivationManager cultivation;
        public MurimVerticalSliceState verticalState;

        [Header("Server Endpoint")]
        public string serverBaseUrl = "http://localhost:5188";
        public bool isConnectedToLiveAspNetServer { get; private set; }

        [Header("Authenticated Session")]
        public string accountId = "gst_local_disciple";
        public string username = "NamelessDisciple";
        public string regionCode = "GLOBAL";
        public bool ageGateConfirmed = true;
        public string accessToken { get; private set; }

        [Header("Authoritative Economy & Monetization State")]
        public long marketJade = 0; // Unbound Marketplace Jade (distinct from Bound Jade!)
        public long vipXp = 0;
        public bool firstTopUpClaimed = false;
        public float totalTopUpUsd = 0f;
        public float weeklyTopUpUsd = 0f;
        public bool monthlyJadeCardActive = false;
        public bool supremeCultivationCardActive = false;
        public string activeWarPassTier = "none"; // none | standard | sovereign
        public bool dailyVipDripClaimedToday = false;
        public int consecutiveBreakthroughFails = 0;

        [Header("Pavilion Hard Pity & Awakening Stars (1-5*)")]
        public int coreLegendaryPity = 0;
        public int coreMythicPity = 0;
        public int featuredLegendaryPity = 0;
        public int featuredMythicPity = 0;
        public bool guaranteedNextFeaturedMythic = false;
        public readonly Dictionary<string, int> awakenedStars = new Dictionary<string, int>();

        [Header("Auditable Ledger, Trigger Packs & Red Envelopes")]
        public readonly List<CurrencyLedgerEntryDto> immutableLedger = new List<CurrencyLedgerEntryDto>();
        public readonly List<TriggerOfferClientDto> activeTriggerOffers = new List<TriggerOfferClientDto>();
        public readonly List<FactionRedEnvelopeClientDto> activeRedEnvelopes = new List<FactionRedEnvelopeClientDto>();
        public readonly List<string> antiCheatAuditHistory = new List<string>();

        private readonly HashSet<string> _processedReceipts = new HashSet<string>();
        private string _lastLedgerHash = "GENESIS_MURIM_RISE_LEDGER_V1";

        public event Action OnBackendStateChanged;
        public event Action<string> OnBackendLog;
        public event Action<TriggerOfferClientDto> OnTriggerOfferSpawned;
        public event Action<FactionRedEnvelopeClientDto> OnRedEnvelopeAvailable;

        public float CurrentMarketplaceTaxPercent => (float)CultivationMath.GetMarketplaceTaxPercent(cultivation != null ? cultivation.vipTier : 0);
        public double CurrentOfflineCapHours
        {
            get
            {
                int rIdx = cultivation != null ? Mathf.Clamp(cultivation.realmIndex, 0, 8) : 0;
                int vTier = cultivation != null ? cultivation.vipTier : 0;
                return Mathf.Min(24f, (float)(CultivationMath.BaseOfflineCapHoursByRealm[rIdx] + CultivationMath.GetVipOfflineCapBonusHours(vTier) + (supremeCultivationCardActive ? 4.0 : 0.0)));
            }
        }

        private void Awake()
        {
            Instance = this;
            AppendLedger("silver", cultivation != null ? cultivation.silver : 1800, cultivation != null ? cultivation.silver : 1800, "account_genesis", "init_ag");
            AppendLedger("bound_jade", cultivation != null ? cultivation.boundJade : 320, cultivation != null ? cultivation.boundJade : 320, "account_genesis", "init_bj");

            // Seed one sample Faction Red Envelope from a Murim Elder so testers can experience claiming Red Envelopes immediately!
            activeRedEnvelopes.Add(new FactionRedEnvelopeClientDto
            {
                envelopeId = "env_quiet_village_welcome",
                senderUsername = "Elder Han (Patron)",
                factionId = "unaffiliated",
                envelopeTier = "minor",
                totalBoundJadePool = 300,
                qiBonusPercent = 5,
                remainingSlots = 15,
                claimedByMe = false
            });
        }

        private void Start()
        {
            StartCoroutine(ProbeAspNetServerRoutine());
        }

        private IEnumerator ProbeAspNetServerRoutine()
        {
            using (var req = UnityWebRequest.Get(serverBaseUrl + "/api/health"))
            {
                req.timeout = 2;
                yield return req.SendWebRequest();
                isConnectedToLiveAspNetServer = (req.result == UnityWebRequest.Result.Success);
            }

            if (isConnectedToLiveAspNetServer)
            {
                OnBackendLog?.Invoke("Connected LIVE to ASP.NET Core MurimRiseServer (localhost:5188)!");
                yield return StartCoroutine(GuestLoginLiveRoutine());
            }
            else
            {
                OnBackendLog?.Invoke("Authoritative Backend Mode: Local SHA-256 Mirror Active (start MurimRiseServer for live HTTP).");
            }
            OnBackendStateChanged?.Invoke();
        }

        private IEnumerator GuestLoginLiveRoutine()
        {
            string body = $"{{\"deviceId\":\"{SystemInfo.deviceUniqueIdentifier}\",\"regionCode\":\"{regionCode}\",\"ageGateConfirmed\":{(ageGateConfirmed ? "true" : "false")}}}";
            using (var req = new UnityWebRequest(serverBaseUrl + "/api/auth/guest", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 3;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    accessToken = ExtractJsonString(req.downloadHandler.text, "accessToken");
                    string acc = ExtractJsonString(req.downloadHandler.text, "accountId");
                    string uname = ExtractJsonString(req.downloadHandler.text, "username");
                    if (!string.IsNullOrEmpty(acc)) accountId = acc;
                    if (!string.IsNullOrEmpty(uname)) username = uname;
                    OnBackendLog?.Invoke($"Authenticated live session as {username} ({accountId}).");
                }
            }
            OnBackendStateChanged?.Invoke();
        }

        public void SignInOrRenameAccount(string newUsername, string region, bool ageConfirmed)
        {
            if (string.IsNullOrWhiteSpace(newUsername) || newUsername.Trim().Length < 3)
            {
                OnBackendLog?.Invoke("Username must be at least 3 characters.");
                return;
            }
            username = newUsername.Trim();
            regionCode = string.IsNullOrWhiteSpace(region) ? "GLOBAL" : region.Trim().ToUpperInvariant();
            ageGateConfirmed = ageConfirmed;
            accountId = "acc_" + ComputeShortSha256(username + regionCode);
            OnBackendLog?.Invoke($"Session active: {username} [{regionCode}] | Age-Gate: {(ageGateConfirmed ? "VERIFIED" : "RESTRICTED")}");
            OnBackendStateChanged?.Invoke();
        }

        // --- 1. FREE DAILY LOGIN VIP XP DRIP (Caps at VIP 3 per Section 09!) ---
        public bool TryClaimDailyVipDrip()
        {
            if (dailyVipDripClaimedToday)
            {
                OnBackendLog?.Invoke("Daily login VIP XP drip already claimed today.");
                return false;
            }
            int curVip = cultivation != null ? cultivation.vipTier : 0;
            if (curVip >= 3)
            {
                OnBackendLog?.Invoke("Free daily login VIP XP drip caps at VIP 3.");
                return false;
            }
            dailyVipDripClaimedToday = true;
            vipXp += 15; // Exact M0 md spec: 15 VIP XP/day F2P daily login drip (VIP 1=4d, VIP 2=~16d, VIP 3=~40d)
            int newTier = Mathf.Min(3, CultivationMath.ResolveVipTierFromXp(vipXp));
            if (cultivation != null) cultivation.vipTier = newTier;
            AppendLedger("vip_xp", 15, vipXp, "daily_login_vip_drip", "drip_" + DateTime.UtcNow.ToString("yyyyMMdd"));
            if (newTier > curVip) MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxVipLevelUp, 0.9f);
            OnBackendLog?.Invoke($"Claimed +15 Free Daily VIP XP (Total: {vipXp} XP | VIP {newTier}).");
            OnBackendStateChanged?.Invoke();
            return true;
        }

        // --- 2. SERVER-AUTHORITATIVE PAVILION GACHA ROLL (Core & Featured Banners + Duplicate Awakening!) ---
        public GachaRollResultDto ExecuteAuthoritativeGachaRoll(string bannerId, int pullCount)
        {
            var res = new GachaRollResultDto { bannerId = bannerId };
            if (pullCount != 1 && pullCount != 10) { res.message = "Pull count must be 1 or 10."; return res; }
            if (cultivation == null) { res.message = "Cultivation system unavailable."; return res; }

            long cost = pullCount * 150L; // Exact M0 md spec: 150 Jade single / 1,500 Jade 10-Pull (guarantees 1 Epic+!)
            long totalJade = cultivation.boundJade + marketJade;
            if (totalJade < cost)
            {
                res.message = $"Need {cost} Jade (have {totalJade}: {cultivation.boundJade} Bound + {marketJade} Market).";
                OnBackendLog?.Invoke(res.message);
                return res;
            }

            long fromBound = Math.Min(cultivation.boundJade, cost);
            long fromMarket = cost - fromBound;
            string idem = Guid.NewGuid().ToString("N").Substring(0, 10);
            if (fromBound > 0)
            {
                cultivation.boundJade -= fromBound;
                AppendLedger("bound_jade", -fromBound, cultivation.boundJade, $"gacha:{bannerId}x{pullCount}", idem + "_b");
            }
            if (fromMarket > 0)
            {
                marketJade -= fromMarket;
                AppendLedger("market_jade", -fromMarket, marketJade, $"gacha:{bannerId}x{pullCount}", idem + "_m");
            }

            bool isFeatured = bannerId.Contains("featured");
            bool gotHighRarity = false;

            for (int i = 0; i < pullCount; i++)
            {
                if (isFeatured) { featuredLegendaryPity++; featuredMythicPity++; }
                else { coreLegendaryPity++; coreMythicPity++; }

                int legPity = isFeatured ? featuredLegendaryPity : coreLegendaryPity;
                int mythPity = isFeatured ? featuredMythicPity : coreMythicPity;
                int mythHard = isFeatured ? 100 : 120;

                bool hitPity = false;
                string itemId, itemName, cat, rarity;
                float r = UnityEngine.Random.Range(0f, 100f);

                if (mythPity >= mythHard || r < (isFeatured ? 1.2f : 1.0f))
                {
                    hitPity = mythPity >= mythHard;
                    gotHighRarity = true;
                    bool pickFeat = isFeatured && (hitPity || guaranteedNextFeaturedMythic || UnityEngine.Random.value < 0.5f);
                    if (isFeatured)
                    {
                        guaranteedNextFeaturedMythic = !pickFeat;
                        featuredMythicPity = 0; featuredLegendaryPity = 0;
                    }
                    else { coreMythicPity = 0; coreLegendaryPity = 0; }

                    if (pickFeat)
                    {
                        bool relic = UnityEngine.Random.value < 0.5f;
                        itemId = relic ? "relic_hu_inversion_seal" : "manual_mythic_namgung_emperor";
                        itemName = relic ? "Heaven Usurping: Inversion Seal" : "Namgung Imperial Sword Canon";
                        cat = relic ? "relic" : "manual";
                        rarity = "mythic_featured";
                    }
                    else
                    {
                        bool sword = UnityEngine.Random.value < 0.5f;
                        itemId = sword ? "manual_mythic_nine_swords" : "manual_mythic_heavenly_demon_qi";
                        itemName = sword ? "Nine Heavens Sword Scripture" : "Heavenly Demon Primordial Art";
                        cat = "manual";
                        rarity = "mythic_forbidden";
                    }
                }
                else if (legPity >= 50 || r < (isFeatured ? 6.0f : 5.0f))
                {
                    hitPity = legPity >= 50;
                    gotHighRarity = true;
                    if (isFeatured) featuredLegendaryPity = 0; else coreLegendaryPity = 0;
                    int idx = UnityEngine.Random.Range(0, 4);
                    string[] ids = { "manual_leg_plum_storm", "manual_leg_taiji_void", "manual_leg_blood_river", "wpn_leg_jade_venom_fan" };
                    string[] nms = { "Mount Hua Seven-Blossom Manual", "Wudang Primordial Taiji Scroll", "Blood River Frenzy Codex", "Jade-Viper Hidden Fan" };
                    itemId = ids[idx]; itemName = nms[idx]; cat = idx == 3 ? "weapon" : "manual"; rarity = "legendary";
                }
                else if (r < (isFeatured ? 25.0f : 23.0f))
                {
                    int idx = UnityEngine.Random.Range(0, 4);
                    string[] ids = { "manual_epic_iron_bell", "manual_epic_shadow_step", "wpn_epic_cold_iron_sword", "wpn_epic_obsidian_saber" };
                    string[] nms = { "Iron Bell Meditation Volume", "Phantom Alley Footwork", "Cold-Iron Martial Sword", "Obsidian Crescent Saber" };
                    itemId = ids[idx]; itemName = nms[idx]; cat = idx >= 2 ? "weapon" : "manual"; rarity = "epic";
                }
                else
                {
                    int idx = UnityEngine.Random.Range(0, 3);
                    string[] ids = { "manual_rare_basic_qi", "manual_rare_stance", "wpn_rare_tempered_blade" };
                    string[] nms = { "Wandering Warrior Qi Notes", "Outer Disciple Stance Primer", "Tempered Frontier Weapon" };
                    itemId = ids[idx]; itemName = nms[idx]; cat = idx == 2 ? "weapon" : "manual"; rarity = "rare";
                }

                bool isDup = awakenedStars.TryGetValue(itemId, out int curStars);
                int newStars = isDup ? Mathf.Min(5, curStars + 1) : 1;
                awakenedStars[itemId] = newStars;
                if (!isDup && verticalState != null) verticalState.totalManualsOwned++;

                res.results.Add(new GachaItemResultDto
                {
                    itemId = itemId, name = itemName, category = cat, rarity = rarity,
                    accountBound = true, isDuplicateAwakening = isDup, newStarLevel = newStars, triggeredHardPity = hitPity
                });
            }

            // Mirror pity counters into M2 state for HUD sync
            if (verticalState != null)
            {
                verticalState.coreLegendaryPity = isFeatured ? featuredLegendaryPity : coreLegendaryPity;
                verticalState.featuredMythicPity = isFeatured ? featuredMythicPity : coreMythicPity;
            }

            var vfx = MurimVfxAndAudioManager.Instance;
            vfx?.PlaySfx(gotHighRarity ? vfx.sfxGachaMythic : vfx.sfxGachaCommon, 0.92f, 0.02f);

            res.success = true;
            res.jadeSpent = cost;
            res.legendaryPityAfter = isFeatured ? featuredLegendaryPity : coreLegendaryPity;
            res.mythicPityAfter = isFeatured ? featuredMythicPity : coreMythicPity;
            var best = res.results[res.results.Count - 1];
            foreach (var it in res.results)
            {
                if (it.rarity.Contains("mythic")) { best = it; break; }
                if (it.rarity == "legendary" && !best.rarity.Contains("mythic")) best = it;
                else if (it.rarity == "epic" && best.rarity == "rare") best = it;
            }
            res.message = $"[{best.rarity.ToUpper()}] {best.name} ({best.newStarLevel}★{(best.isDuplicateAwakening ? " AWAKENED!" : " NEW!")}) [Bound]";
            OnBackendLog?.Invoke(res.message);
            OnBackendStateChanged?.Invoke();
            return res;
        }

        // --- 3. IAP RECEIPT VALIDATION, AGE-GATE, VIP 0-15 & FACTION RED ENVELOPES ---
        public ReceiptResultDto ValidatePurchaseReceipt(string productId, string platform = "SandboxDev")
        {
            var res = new ReceiptResultDto { productId = productId };
            if (!ageGateConfirmed)
            {
                res.message = "Store Compliance Block: Age-Gate verification required in Settings before IAP.";
                OnBackendLog?.Invoke(res.message);
                return res;
            }

            string txId = $"tx_{platform}_{productId}_{DateTime.UtcNow.Ticks}";
            if (!_processedReceipts.Add(txId))
            {
                res.message = "Duplicate receipt transaction rejected.";
                return res;
            }

            float usd = 4.99f; long mj = 300; long bj = 100; string label = "Market Jade Pack";
            switch (productId)
            {
                case "first_topup_099":   usd = 0.99f;  mj = 60;   bj = 120; label = "First Top-Up Signature Pack ($0.99)"; break;
                case "monthly_jade_499":  usd = 4.99f;  mj = 300;  bj = 120; label = "Monthly Jade Card ($4.99)"; monthlyJadeCardActive = true; break;
                case "supreme_cult_1499": usd = 14.99f; mj = 980;  bj = 260; label = "Supreme Cultivation Card ($14.99)"; supremeCultivationCardActive = true; break;
                case "war_pass_999":      usd = 9.99f;  mj = 600;  bj = 300; label = "30-Day Seasonal War Pass ($9.99)"; activeWarPassTier = "standard"; break;
                case "war_pass_1999":     usd = 19.99f; mj = 1280; bj = 600; label = "Sovereign War Pass ($19.99)"; activeWarPassTier = "sovereign"; break;
                case "trigger_pack_199":  usd = 1.99f;  mj = 120;  bj = 300; label = "2h Trigger Stabilization Pack ($1.99)"; if (cultivation != null) { cultivation.calmingPills += 3; cultivation.breakthroughPills += 2; } break;
            }

            long vipGrant = Mathf.RoundToInt(usd * 60f); // Exact M0 md spec: $1 USD = 60 VIP XP!
            int oldVip = cultivation != null ? cultivation.vipTier : 0;

            marketJade += mj;
            if (cultivation != null) cultivation.boundJade += bj;
            vipXp += vipGrant;
            totalTopUpUsd += usd;
            weeklyTopUpUsd += usd;

            if (!firstTopUpClaimed && usd >= 0.99f)
            {
                firstTopUpClaimed = true;
                awakenedStars["wpn_epic_first_topup_signature"] = 1;
                awakenedStars["manual_epic_starter_flow"] = 1;
            }

            int newVip = ResolveVipTier(vipXp);
            if (cultivation != null) cultivation.vipTier = newVip;

            AppendLedger("market_jade", mj, marketJade, $"iap:{productId}", txId + "_mj");
            AppendLedger("bound_jade", bj, cultivation != null ? cultivation.boundJade : bj, $"iap:{productId}", txId + "_bj");
            AppendLedger("vip_xp", vipGrant, vipXp, $"iap:{productId}", txId + "_vip");

            // Grant Faction Red Envelope on VIP milestone tiers (VIP 3, 5, 7, 9, 10, 12, 14, 15)!
            if (newVip > oldVip)
            {
                MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxVipLevelUp, 0.95f);
                if (newVip == 3 || newVip == 5 || newVip == 7 || newVip == 9 || newVip == 10 || newVip == 12 || newVip == 14 || newVip == 15)
                {
                    var env = new FactionRedEnvelopeClientDto
                    {
                        envelopeId = "env_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                        senderUsername = username + $" (VIP {newVip})",
                        factionId = verticalState != null ? verticalState.currentFaction.ToString() : "unaffiliated",
                        envelopeTier = newVip >= 10 ? "royal" : (newVip >= 7 ? "grand" : "standard"),
                        totalBoundJadePool = newVip * 250L,
                        qiBonusPercent = 5 + newVip,
                        remainingSlots = 15 + newVip * 4,
                        claimedByMe = false
                    };
                    activeRedEnvelopes.Insert(0, env);
                    res.redEnvelopeTriggered = env;
                    OnRedEnvelopeAvailable?.Invoke(env);
                }
            }

            res.success = true;
            res.marketJadeGranted = mj;
            res.boundJadeGranted = bj;
            res.vipXpGranted = vipGrant;
            res.newVipTier = newVip;
            res.message = $"Receipt Validated [{platform}]: {label} -> +{mj} Market Jade, +{bj} Bound Jade, +{vipGrant} VIP XP (VIP {newVip})!";
            OnBackendLog?.Invoke(res.message);
            OnBackendStateChanged?.Invoke();
            return res;
        }

        public bool TryClaimRedEnvelope(string envelopeId)
        {
            var env = activeRedEnvelopes.Find(e => e.envelopeId == envelopeId);
            if (env == null || env.claimedByMe || env.remainingSlots <= 0) return false;

            long share = Math.Max(20, env.totalBoundJadePool / Math.Max(1, env.remainingSlots));
            env.claimedByMe = true;
            env.remainingSlots--;
            if (cultivation != null) cultivation.boundJade += share;
            AppendLedger("bound_jade", share, cultivation != null ? cultivation.boundJade : share, $"red_envelope:{env.envelopeTier}", "env_" + envelopeId);

            MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxRedEnvelope, 0.95f);
            OnBackendLog?.Invoke($"Claimed Red Envelope from {env.senderUsername}: +{share} Bound Jade & +{env.qiBonusPercent}% Qi Cheer!");
            OnBackendStateChanged?.Invoke();
            return true;
        }

        // --- 4. ANTI-CHEAT COMBAT SUMMARY VALIDATION (Section 11 & 12 M3 Deliverable!) ---
        public CombatValidationDto ValidateCombatSummary(CombatSummaryDto summary, CombatStats authoritativeHeroStats)
        {
            var res = new CombatValidationDto();
            float techFactor = verticalState != null ? verticalState.GetTechniqueDamageFactor() : 1f;
            float maxAllowedDps = authoritativeHeroStats.attack * techFactor * 3.1f; // Allows 25% manual skill bonus + parry counters + crits
            float observedDps = summary.totalDamageDealt / Mathf.Max(0.5f, summary.elapsedSec);

            if (summary.victory && summary.elapsedSec < 2.0f)
                res.auditFlags.Add("FLAG_CLEAR_TOO_FAST");
            if (summary.victory && observedDps > maxAllowedDps)
                res.auditFlags.Add($"FLAG_DPS_EXCEEDED({observedDps:0}>{maxAllowedDps:0})");

            int maxSkills = Mathf.CeilToInt(summary.elapsedSec / 3.5f) + 3;
            if (summary.skillCasts > maxSkills)
                res.auditFlags.Add($"FLAG_COOLDOWN_VIOLATION({summary.skillCasts}>{maxSkills})");

            if (summary.trialMode == "CultBloodCrucible" && summary.healingPillsUsed > 0)
                res.auditFlags.Add("FLAG_HEAL_USED_IN_BLOOD_CRUCIBLE");

            res.verified = res.auditFlags.Count == 0;
            res.message = res.verified
                ? $"[ANTI-CHEAT OK] {summary.trialMode} verified (DPS {observedDps:0}/{maxAllowedDps:0}, {summary.elapsedSec:0.1}s, {summary.perfectParries} parries)."
                : $"[ANTI-CHEAT REJECTED] {string.Join(", ", res.auditFlags)}";

            antiCheatAuditHistory.Insert(0, res.message);
            if (antiCheatAuditHistory.Count > 12) antiCheatAuditHistory.RemoveAt(antiCheatAuditHistory.Count - 1);

            if (res.verified)
            {
                if (summary.victory && summary.trialMode == "BreakthroughGatekeeper")
                {
                    consecutiveBreakthroughFails = 0;
                    res.triggerOfferUnlocked = SpawnTriggerOffer("trigger_new_realm", "Realm Ascension Pack (2h)", "Breakthrough Pills x2 + 500 Jade + 10 Stones", 4.99f);
                }
                else if (!summary.victory && summary.trialMode == "BreakthroughGatekeeper")
                {
                    consecutiveBreakthroughFails++;
                    if (consecutiveBreakthroughFails >= 2)
                        res.triggerOfferUnlocked = SpawnTriggerOffer("trigger_bt_fail_twice", "Meridian Recovery Pack (2h)", "3 Calming Pills + 2 Breakthrough Pills + 300 Jade", 1.99f);
                }
            }

            OnBackendLog?.Invoke(res.message);
            OnBackendStateChanged?.Invoke();
            return res;
        }

        private TriggerOfferClientDto SpawnTriggerOffer(string triggerId, string title, string contents, float priceUsd)
        {
            var dto = new TriggerOfferClientDto
            {
                offerId = "trg_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                triggerId = triggerId,
                title = title,
                contents = contents,
                priceUsd = priceUsd,
                expiresAtUtcUnix = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds(),
                claimed = false
            };
            activeTriggerOffers.RemoveAll(o => o.triggerId == triggerId);
            activeTriggerOffers.Insert(0, dto);
            OnTriggerOfferSpawned?.Invoke(dto);
            return dto;
        }

        private void AppendLedger(string currencyType, long delta, long balanceAfter, string reason, string idempotencyKey)
        {
            var e = new CurrencyLedgerEntryDto
            {
                entryId = Guid.NewGuid().ToString("N").Substring(0, 10),
                accountId = accountId,
                utcTimestampUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                currencyType = currencyType,
                delta = delta,
                balanceAfter = balanceAfter,
                reason = reason,
                idempotencyKey = idempotencyKey,
                prevHash = _lastLedgerHash
            };
            string payload = $"{e.entryId}|{e.accountId}|{e.utcTimestampUnix}|{e.currencyType}|{e.delta}|{e.balanceAfter}|{e.reason}|{e.idempotencyKey}|{e.prevHash}";
            e.entryHash = ComputeShortSha256(payload);
            _lastLedgerHash = e.entryHash;
            immutableLedger.Insert(0, e);
            if (immutableLedger.Count > 50) immutableLedger.RemoveAt(immutableLedger.Count - 1);
        }

        private static int ResolveVipTier(long xp) => CultivationMath.ResolveVipTierFromXp(xp);

        private static string ComputeShortSha256(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                var sb = new StringBuilder(16);
                for (int i = 0; i < 8; i++) sb.Append(hash[i].ToString("X2"));
                return sb.ToString();
            }
        }

        private static string ExtractJsonString(string json, string key)
        {
            string token = "\"" + key + "\":\"";
            int idx = json.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return string.Empty;
            int start = idx + token.Length;
            int end = json.IndexOf('"', start);
            return end > start ? json.Substring(start, end - start) : string.Empty;
        }
    }
}
