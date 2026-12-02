using System;
using System.Text;
using MurimRise.Backend;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.UI
{
    /// <summary>
    /// Milestone M3 UI Controller:
    /// - Upgraded Pavilion Tab with 3 sub-views: Banners (Core & Featured + published rates/pity/awakening),
    ///   VIP & Store (VIP 0-15, Daily VIP Drip, First Top-Up, Monthly/Supreme Cards, War Pass),
    ///   and Red Envelopes & Alchemy
    /// - Collapsible Side Deal & Trigger Pop-Up Ribbon (Section 10 — reduces red-dot fatigue!)
    /// - Server Auth, Immutable Currency Ledger & Anti-Cheat Audit Modal (with live forged-packet rejection test!)
    /// </summary>
    public class M3MonetizationAndAuthUiController : MonoBehaviour
    {
        [Header("Core Systems")]
        public MurimBackendClient backend;
        public CultivationManager cultivation;
        public MurimVerticalSliceState verticalState;
        public HeroController hero;

        [Header("Pavilion 3 Sub-Tabs")]
        public Button btnSubBanners;
        public Button btnSubVipStore;
        public Button btnSubEnvelopesAlchemy;
        public GameObject subPanelBanners;
        public GameObject subPanelVipStore;
        public GameObject subPanelEnvelopesAlchemy;

        [Header("Banners Sub-View")]
        public Button btnSelectFeaturedBanner;
        public Button btnSelectCoreBanner;
        public Image imgBannerArt;
        public Sprite spriteFeaturedBanner;
        public Sprite spriteCoreBanner;
        public Text txtBannerDetails;
        public Text txtBannerLastResult;
        public Button btnServerPull1x;
        public Button btnServerPull10x;

        [Header("VIP & Store Sub-View")]
        public Text txtVipSummary;
        public Button btnClaimDailyVipDrip;
        public Button btnBuyFirstTopUp;
        public Button btnBuyMonthlyJade;
        public Button btnBuySupremeCult;
        public Button btnBuyWarPass;

        [Header("Red Envelopes & Alchemy Sub-View")]
        public Text txtRedEnvelopesSummary;
        public Button btnClaimTopEnvelope;
        public Text txtAlchemySummaryM3;
        public Button btnCraftBtM3;
        public Button btnCraftCalmM3;
        public Button btnCraftHealM3;

        [Header("Collapsible Side Deal & Event Ribbon Overlay (Section 10)")]
        public Button btnToggleDealRibbon;
        public Text txtDealRibbonToggle;
        public GameObject dealRibbonBody;
        public Button btnRibbonFirstTopUp;
        public Button btnRibbonWarPass;
        public Button btnRibbonRedEnvelope;
        public Button btnRibbonTriggerPack;
        public Text txtRibbonTriggerLabel;

        [Header("Server Auth, Immutable Ledger & Anti-Cheat Modal")]
        public Button btnOpenServerLedgerModal;
        public GameObject serverLedgerModal;
        public Button btnCloseServerLedgerModal;
        public Text txtServerSessionHeader;
        public Text txtLedgerAndAuditBody;
        public Button btnToggleAgeGate;
        public Text txtAgeGateLabel;
        public Button btnTestAntiCheatTamper;

        private string _selectedBannerId = "banner_featured_rotation_01";
        private string _lastRollText = "Tap 1x or 10x to run authoritative server RNG + Awakening check.";

        private void Start()
        {
            WireUi();
            if (backend != null)
            {
                backend.OnBackendStateChanged += RefreshM3Ui;
                backend.OnTriggerOfferSpawned += _ => RefreshM3Ui();
                backend.OnRedEnvelopeAvailable += _ => RefreshM3Ui();
            }
            SelectPavilionSubTab(0);
            RefreshM3Ui();
        }

        private void WireUi()
        {
            if (btnSubBanners != null) btnSubBanners.onClick.AddListener(() => SelectPavilionSubTab(0));
            if (btnSubVipStore != null) btnSubVipStore.onClick.AddListener(() => SelectPavilionSubTab(1));
            if (btnSubEnvelopesAlchemy != null) btnSubEnvelopesAlchemy.onClick.AddListener(() => SelectPavilionSubTab(2));

            if (btnSelectFeaturedBanner != null) btnSelectFeaturedBanner.onClick.AddListener(() => { _selectedBannerId = "banner_featured_rotation_01"; RefreshM3Ui(); });
            if (btnSelectCoreBanner != null) btnSelectCoreBanner.onClick.AddListener(() => { _selectedBannerId = "banner_core_lost_arts"; RefreshM3Ui(); });

            if (btnServerPull1x != null) btnServerPull1x.onClick.AddListener(() => DoServerPull(1));
            if (btnServerPull10x != null) btnServerPull10x.onClick.AddListener(() => DoServerPull(10));

            if (btnClaimDailyVipDrip != null) btnClaimDailyVipDrip.onClick.AddListener(() => backend?.TryClaimDailyVipDrip());
            if (btnBuyFirstTopUp != null) btnBuyFirstTopUp.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("first_topup_099", "SandboxDev"));
            if (btnBuyMonthlyJade != null) btnBuyMonthlyJade.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("monthly_jade_499", "SandboxDev"));
            if (btnBuySupremeCult != null) btnBuySupremeCult.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("supreme_cult_1499", "SandboxDev"));
            if (btnBuyWarPass != null) btnBuyWarPass.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("war_pass_999", "SandboxDev"));

            if (btnClaimTopEnvelope != null) btnClaimTopEnvelope.onClick.AddListener(ClaimFirstAvailableEnvelope);
            if (btnCraftBtM3 != null) btnCraftBtM3.onClick.AddListener(() => { verticalState?.TryCraftPill("breakthrough"); RefreshM3Ui(); });
            if (btnCraftCalmM3 != null) btnCraftCalmM3.onClick.AddListener(() => { verticalState?.TryCraftPill("calming"); RefreshM3Ui(); });
            if (btnCraftHealM3 != null) btnCraftHealM3.onClick.AddListener(() => { verticalState?.TryCraftPill("healing"); RefreshM3Ui(); });

            // Collapsible Side Deal Ribbon
            if (btnToggleDealRibbon != null) btnToggleDealRibbon.onClick.AddListener(() =>
            {
                if (dealRibbonBody != null) dealRibbonBody.SetActive(!dealRibbonBody.activeSelf);
                if (txtDealRibbonToggle != null && dealRibbonBody != null)
                    txtDealRibbonToggle.text = dealRibbonBody.activeSelf ? "DEALS v" : "DEALS <";
            });
            if (btnRibbonFirstTopUp != null) btnRibbonFirstTopUp.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("first_topup_099", "SandboxDev"));
            if (btnRibbonWarPass != null) btnRibbonWarPass.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("war_pass_999", "SandboxDev"));
            if (btnRibbonRedEnvelope != null) btnRibbonRedEnvelope.onClick.AddListener(ClaimFirstAvailableEnvelope);
            if (btnRibbonTriggerPack != null) btnRibbonTriggerPack.onClick.AddListener(() => backend?.ValidatePurchaseReceipt("trigger_pack_199", "SandboxDev"));

            // Server Auth, Ledger & Anti-Cheat Modal
            if (btnOpenServerLedgerModal != null) btnOpenServerLedgerModal.onClick.AddListener(() => { if (serverLedgerModal != null) serverLedgerModal.SetActive(true); RefreshM3Ui(); });
            if (btnCloseServerLedgerModal != null) btnCloseServerLedgerModal.onClick.AddListener(() => { if (serverLedgerModal != null) serverLedgerModal.SetActive(false); });
            if (btnToggleAgeGate != null) btnToggleAgeGate.onClick.AddListener(() =>
            {
                if (backend != null) backend.SignInOrRenameAccount(backend.username, backend.regionCode, !backend.ageGateConfirmed);
            });
            if (btnTestAntiCheatTamper != null) btnTestAntiCheatTamper.onClick.AddListener(RunTamperedAntiCheatTest);
        }

        private void DoServerPull(int count)
        {
            if (backend == null) return;
            var res = backend.ExecuteAuthoritativeGachaRoll(_selectedBannerId, count);
            _lastRollText = res.message;
            RefreshM3Ui();
        }

        private void ClaimFirstAvailableEnvelope()
        {
            if (backend == null) return;
            var env = backend.activeRedEnvelopes.Find(e => !e.claimedByMe && e.remainingSlots > 0);
            if (env != null) backend.TryClaimRedEnvelope(env.envelopeId);
            RefreshM3Ui();
        }

        private void RunTamperedAntiCheatTest()
        {
            if (backend == null) return;
            var fake = new CombatSummaryDto
            {
                trialMode = "CultBloodCrucible",
                victory = true,
                elapsedSec = 0.4f,          // Impossible speed hack!
                totalDamageDealt = 999999f, // Impossible DPS hack!
                bossMaxHp = 1500f,
                skillCasts = 40,            // Cooldown hack!
                healingPillsUsed = 2,       // Blood Crucible violation!
                clientReportedCp = 500000f,
                sessionNonce = "tamper_test"
            };
            backend.ValidateCombatSummary(fake, hero != null ? hero.GetEffectiveStats() : new CombatStats());
            RefreshM3Ui();
        }

        public void SelectPavilionSubTab(int idx)
        {
            if (subPanelBanners != null) subPanelBanners.SetActive(idx == 0);
            if (subPanelVipStore != null) subPanelVipStore.SetActive(idx == 1);
            if (subPanelEnvelopesAlchemy != null) subPanelEnvelopesAlchemy.SetActive(idx == 2);
            RefreshM3Ui();
        }

        public void RefreshM3Ui()
        {
            if (backend == null || cultivation == null) return;

            bool isFeat = _selectedBannerId.Contains("featured");
            if (imgBannerArt != null) imgBannerArt.sprite = isFeat ? spriteFeaturedBanner : spriteCoreBanner;

            if (txtBannerDetails != null)
            {
                string rates = isFeat
                    ? "FEATURED LIMITED (14d): Mythic Feat 0.60% | Mythic Std 0.60% | Leg 4.80% | Epic 19% | Rare 75%\n" +
                      $"HARD PITY: Legendary {backend.featuredLegendaryPity}/50  |  Featured Mythic {backend.featuredMythicPity}/100  (All Account-Bound)"
                    : "CORE LOST ARTS BANNER: Mythic/Forbidden 1.00% | Legendary 4.00% | Epic 18% | Rare 77%\n" +
                      $"HARD PITY: Legendary {backend.coreLegendaryPity}/50  |  Mythic {backend.coreMythicPity}/120  (All Account-Bound)";
                txtBannerDetails.text = $"{rates}\nWallet: {NumberFormatter.Format(cultivation.boundJade)} Bound Jade  |  {NumberFormatter.Format(backend.marketJade)} Market Jade (Unbound)  |  Owned Entries: {backend.awakenedStars.Count}";
            }
            if (txtBannerLastResult != null) txtBannerLastResult.text = _lastRollText;

            if (txtVipSummary != null)
            {
                txtVipSummary.text =
                    $"MURIM PATRONAGE: VIP {cultivation.vipTier} / 15   ({backend.vipXp} VIP XP — Strictly Real-Money/Drip, NEVER Exchange)\n" +
                    $"Offline Cap: {backend.CurrentOfflineCapHours:0}h  |  Exchange Tax: {backend.CurrentMarketplaceTaxPercent:0.#}% (10%->5%)  |  Total Spend: ${backend.totalTopUpUsd:0.00}\n" +
                    $"First Top-Up: {(backend.firstTopUpClaimed ? "CLAIMED (Ink-Steel Weapon)" : "AVAILABLE ($0.99+)")}  |  War Pass: {backend.activeWarPassTier.ToUpper()}\n" +
                    $"Cards: Monthly Jade [{(backend.monthlyJadeCardActive ? "ACTIVE" : "OFF")}]  |  Supreme Cult [{(backend.supremeCultivationCardActive ? "ACTIVE +4h" : "OFF")}]";
            }

            if (txtRedEnvelopesSummary != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("FACTION RED ENVELOPES (Gifted to Allies at VIP 3/5/7/9/10/12/14/15):");
                int avail = 0;
                foreach (var e in backend.activeRedEnvelopes)
                {
                    if (!e.claimedByMe && e.remainingSlots > 0) avail++;
                    sb.AppendLine($"• [{e.envelopeTier.ToUpper()}] {e.senderUsername} — Pool {e.totalBoundJadePool} Jade ({e.remainingSlots} left) {(e.claimedByMe ? "[CLAIMED]" : "[OPEN]")}");
                }
                if (backend.activeRedEnvelopes.Count == 0) sb.AppendLine("• No active envelopes right now.");
                txtRedEnvelopesSummary.text = sb.ToString();
                if (btnClaimTopEnvelope != null) btnClaimTopEnvelope.interactable = avail > 0;
            }

            if (txtAlchemySummaryM3 != null && verticalState != null)
            {
                txtAlchemySummaryM3.text = $"ALCHEMY FURNACE — Dew Lotus Herbs: {verticalState.herbDewLotus} | Breakthrough Pills: {cultivation.breakthroughPills} | Calming: {cultivation.calmingPills} | Heal: {verticalState.healingPills}";
            }

            // Side Ribbon Trigger Pack visibility
            if (btnRibbonTriggerPack != null)
            {
                bool hasTrig = backend.activeTriggerOffers.Count > 0;
                btnRibbonTriggerPack.gameObject.SetActive(hasTrig);
                if (hasTrig && txtRibbonTriggerLabel != null)
                {
                    var o = backend.activeTriggerOffers[0];
                    long remMin = Math.Max(1, (o.expiresAtUtcUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()) / 60);
                    txtRibbonTriggerLabel.text = $"2h PACK\n{remMin}m";
                }
            }

            // Server Auth, Ledger & Anti-Cheat Modal
            if (txtServerSessionHeader != null)
            {
                string mode = backend.isConnectedToLiveAspNetServer ? "LIVE ASP.NET CORE (localhost:5188)" : "LOCAL SHA-256 AUTHORITATIVE MIRROR";
                txtServerSessionHeader.text = $"MODE: {mode}\nACCOUNT: {backend.username} ({backend.accountId}) | Region: {backend.regionCode} | Age-Gate: {(backend.ageGateConfirmed ? "VERIFIED" : "BLOCKED")}";
            }
            if (txtAgeGateLabel != null)
                txtAgeGateLabel.text = backend.ageGateConfirmed ? "AGE-GATE: VERIFIED (IAP ON)" : "AGE-GATE: RESTRICTED (IAP BLOCKED)";

            if (txtLedgerAndAuditBody != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== IMMUTABLE SHA-256 CURRENCY LEDGER (LATEST 6) ===");
                int show = Mathf.Min(6, backend.immutableLedger.Count);
                for (int i = 0; i < show; i++)
                {
                    var e = backend.immutableLedger[i];
                    string sign = e.delta >= 0 ? "+" : "";
                    sb.AppendLine($"[{e.entryHash.Substring(0, 6)}] {e.currencyType}: {sign}{e.delta} -> {e.balanceAfter} ({e.reason})");
                }
                sb.AppendLine("\n=== ANTI-CHEAT COMBAT VALIDATION AUDIT ===");
                if (backend.antiCheatAuditHistory.Count == 0)
                    sb.AppendLine("• No trial summaries submitted yet. Clear a Trial or tap 'TEST TAMPERED PACKET' below!");
                else
                {
                    int aShow = Mathf.Min(4, backend.antiCheatAuditHistory.Count);
                    for (int i = 0; i < aShow; i++) sb.AppendLine("• " + backend.antiCheatAuditHistory[i]);
                }
                txtLedgerAndAuditBody.text = sb.ToString();
            }
        }
    }
}
