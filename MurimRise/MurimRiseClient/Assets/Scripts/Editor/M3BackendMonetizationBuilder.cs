using System.IO;
using MurimRise.Backend;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.Editor
{
    public static class M3BackendMonetizationBuilder
    {
        private const string M3ScenePath = "Assets/Scenes/M3_AuthoritativeCore.unity";
        private const string M2ScenePath = "Assets/Scenes/M2_QuietVillageVerticalSlice.unity";
        private const string M1ScenePath = "Assets/Scenes/M1_QuietVillagePrototype.unity";

        [MenuItem("MurimRise/Rebuild M3 Authoritative Backend & Monetization Scene")]
        public static void BuildM3Scene()
        {
            Debug.Log("[MurimRise] === Starting M3 Authoritative Backend & Monetization Core Build ===");
            ConfigureM3Sprites();

            if (!File.Exists(M2ScenePath)) M2VerticalSliceBuilder.BuildAllM2AssetsAndScene();
            var scene = EditorSceneManager.OpenScene(M2ScenePath, OpenSceneMode.Single);

            // 1. Wire MurimBackendClient onto MurimRise_Managers
            var managers = GameObject.Find("MurimRise_Managers");
            var cultivation = managers.GetComponent<CultivationManager>();
            var vsState = managers.GetComponent<MurimVerticalSliceState>();
            var vfx = managers.GetComponent<MurimVfxAndAudioManager>();
            var hero = Object.FindAnyObjectByType<HeroController>();

            var backend = managers.GetComponent<MurimBackendClient>();
            if (backend == null) backend = managers.AddComponent<MurimBackendClient>();
            backend.cultivation = cultivation;
            backend.verticalState = vsState;

            // Assign M3 Monetization Audio Clips
            vfx.sfxGachaMythic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_gacha_pull_mythic.wav");
            vfx.sfxGachaCommon = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_gacha_pull_common.wav");
            vfx.sfxVipLevelUp = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_vip_levelup.wav");
            vfx.sfxRedEnvelope = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_red_envelope.wav");

            // 2. Locate Canvas, SafeAreaRoot, Pavilion Tab & Top-Right Drawer
            var canvasGo = GameObject.Find("PortraitHUD_Canvas_M2");
            var safeRt = canvasGo.transform.Find("SafeAreaRoot") as RectTransform;
            var theme = canvasGo.GetComponent<FactionThemeManager>();
            var m2Ui = canvasGo.GetComponent<M2VerticalSliceUiController>();

            var m3Ui = canvasGo.GetComponent<M3MonetizationAndAuthUiController>();
            if (m3Ui == null) m3Ui = canvasGo.AddComponent<M3MonetizationAndAuthUiController>();
            m3Ui.backend = backend;
            m3Ui.cultivation = cultivation;
            m3Ui.verticalState = vsState;
            m3Ui.hero = hero;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color inkPanel = new Color(0.10f, 0.095f, 0.095f, 0.95f);
            Color bronze = new Color(0.68f, 0.52f, 0.30f, 1f);
            Color gold = new Color(0.95f, 0.80f, 0.44f, 1f);
            Color parch = new Color(0.93f, 0.89f, 0.81f, 1f);

            // 3. Upgrade Pavilion Tab into Full M3 3-Sub-Tab Pavilion (Banners | VIP & Store | Red Envelopes & Alchemy)
            var pavPanel = safeRt.Find("TabPanel_Pavilion") as RectTransform;
            for (int i = pavPanel.childCount - 1; i >= 0; i--) Object.DestroyImmediate(pavPanel.GetChild(i).gameObject);

            CreateText(CreateRect(pavPanel, "Title", new Vector2(0.03f, 0.92f), new Vector2(0.97f, 0.985f)), "T", "PAVILION OF LOST ARTS — AUTHORITATIVE STORE", font, 25, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            (m3Ui.btnSubBanners, _)          = CreateBtn(pavPanel, "Sub_Banners",   new Vector2(0.03f, 0.84f), new Vector2(0.34f, 0.91f), "GACHA BANNERS", font, new Color(0.32f, 0.24f, 0.12f), gold);
            (m3Ui.btnSubVipStore, _)         = CreateBtn(pavPanel, "Sub_VipStore",  new Vector2(0.35f, 0.84f), new Vector2(0.66f, 0.91f), "VIP & PASSES",  font, new Color(0.24f, 0.18f, 0.14f), bronze);
            (m3Ui.btnSubEnvelopesAlchemy, _) = CreateBtn(pavPanel, "Sub_EnvAlch",   new Vector2(0.67f, 0.84f), new Vector2(0.97f, 0.91f), "ENVELOPES/ALCH",font, new Color(0.34f, 0.12f, 0.16f), bronze);

            // SUB-VIEW A: BANNERS (Featured & Core with M3 Banner Art + Published Drop Rates + Hard Pity)
            var subBan = CreateRect(pavPanel, "SubPanel_Banners", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.82f));
            m3Ui.subPanelBanners = subBan.gameObject;
            (m3Ui.btnSelectFeaturedBanner, _) = CreateBtn(subBan, "PickFeat", new Vector2(0f, 0.90f), new Vector2(0.49f, 0.99f), "FEATURED (Pity 50/100)", font, new Color(0.34f, 0.14f, 0.24f), gold);
            (m3Ui.btnSelectCoreBanner, _)     = CreateBtn(subBan, "PickCore", new Vector2(0.51f, 0.90f), new Vector2(1f, 0.99f), "CORE LOST ARTS (50/120)", font, new Color(0.14f, 0.26f, 0.24f), bronze);

            var banArtRt = CreateRect(subBan, "BannerArtwork", new Vector2(0f, 0.56f), new Vector2(1f, 0.88f));
            m3Ui.imgBannerArt = banArtRt.gameObject.AddComponent<Image>();
            m3Ui.spriteFeaturedBanner = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/M3/ui_gacha_banner_featured.png");
            m3Ui.spriteCoreBanner     = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/M3/ui_gacha_banner_core.png");
            m3Ui.imgBannerArt.sprite = m3Ui.spriteFeaturedBanner;
            m3Ui.imgBannerArt.preserveAspect = true;

            m3Ui.txtBannerDetails = CreateText(CreateRect(subBan, "BanDet", new Vector2(0.01f, 0.28f), new Vector2(0.99f, 0.54f)), "BD", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            var resBox = CreatePanel(subBan, "LastRollBox", new Vector2(0f, 0.15f), new Vector2(1f, 0.27f), new Color(0.06f, 0.06f, 0.07f, 0.9f), gold);
            m3Ui.txtBannerLastResult = CreateText(resBox, "LR", "", font, 20, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            (m3Ui.btnServerPull1x, _)  = CreateBtn(subBan, "Roll1x",  new Vector2(0f, 0.01f), new Vector2(0.48f, 0.13f), "SERVER DRAW 1x (160 JADE)", font, new Color(0.36f, 0.26f, 0.12f), gold);
            (m3Ui.btnServerPull10x, _) = CreateBtn(subBan, "Roll10x", new Vector2(0.52f, 0.01f), new Vector2(1f, 0.13f), "SERVER DRAW 10x (1,600 JADE)", font, new Color(0.48f, 0.34f, 0.14f), gold);

            // SUB-VIEW B: VIP PATRONAGE (0-15) & PASSES / RECEIPT VALIDATION
            var subVip = CreateRect(pavPanel, "SubPanel_VipStore", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.82f));
            m3Ui.subPanelVipStore = subVip.gameObject;
            var vipBox = CreatePanel(subVip, "VipBox", new Vector2(0f, 0.64f), new Vector2(1f, 0.99f), new Color(0.14f, 0.11f, 0.08f, 0.92f), gold);
            m3Ui.txtVipSummary = CreateText(CreateRect(vipBox, "VP", new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f)), "VT", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m3Ui.btnClaimDailyVipDrip, _) = CreateBtn(subVip, "BtnVipDrip", new Vector2(0f, 0.50f), new Vector2(1f, 0.61f), "CLAIM FREE DAILY LOGIN VIP XP (+25 XP, CAPS AT VIP 3)", font, new Color(0.18f, 0.38f, 0.30f), gold);
            (m3Ui.btnBuyFirstTopUp, _)     = CreateBtn(subVip, "BuyFirst",   new Vector2(0f, 0.35f), new Vector2(0.48f, 0.47f), "FIRST TOP-UP ($0.99)\nEpic Blade + 180 Jade", font, new Color(0.44f, 0.28f, 0.12f), gold);
            (m3Ui.btnBuyMonthlyJade, _)    = CreateBtn(subVip, "BuyMonthly", new Vector2(0.52f, 0.35f), new Vector2(1f, 0.47f), "MONTHLY JADE CARD ($4.99)\n+300 Market Jade + 10% Offl", font, new Color(0.14f, 0.34f, 0.28f), new Color(0.42f, 0.92f, 0.78f));
            (m3Ui.btnBuySupremeCult, _)    = CreateBtn(subVip, "BuySupreme", new Vector2(0f, 0.19f), new Vector2(0.48f, 0.32f), "SUPREME CULT CARD ($14.99)\n+980 Market Jade +4h Cap", font, new Color(0.32f, 0.16f, 0.42f), gold);
            (m3Ui.btnBuyWarPass, _)        = CreateBtn(subVip, "BuyWarPass", new Vector2(0.52f, 0.19f), new Vector2(1f, 0.32f), "30-DAY WAR PASS ($9.99)\n+600 Market Jade + Pass", font, new Color(0.46f, 0.14f, 0.18f), gold);
            CreateText(CreateRect(subVip, "CompNote", new Vector2(0f, 0.02f), new Vector2(1f, 0.16f)), "CN", "Compliance: Receipts validated via SHA-256 ledger + Idempotency + Regional Age-Gate.\nVIP XP granted strictly from real-money top-ups & free daily drip — NEVER Exchange trades.", font, 18, new Color(0.76f, 0.74f, 0.70f), TextAnchor.MiddleCenter, FontStyle.Italic);
            subVip.gameObject.SetActive(false);

            // SUB-VIEW C: FACTION RED ENVELOPES & ALCHEMY FURNACE
            var subEnv = CreateRect(pavPanel, "SubPanel_EnvelopesAlchemy", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.82f));
            m3Ui.subPanelEnvelopesAlchemy = subEnv.gameObject;
            var envBox = CreatePanel(subEnv, "EnvBox", new Vector2(0f, 0.56f), new Vector2(1f, 0.99f), new Color(0.20f, 0.07f, 0.09f, 0.92f), gold);
            m3Ui.txtRedEnvelopesSummary = CreateText(CreateRect(envBox, "EP", new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f)), "ET", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m3Ui.btnClaimTopEnvelope, _) = CreateBtn(subEnv, "ClaimEnv", new Vector2(0f, 0.43f), new Vector2(1f, 0.53f), "CLAIM ACTIVE FACTION RED ENVELOPE (+FREE JADE)", font, new Color(0.62f, 0.14f, 0.18f), gold);
            m3Ui.txtAlchemySummaryM3 = CreateText(CreateRect(subEnv, "AlcS", new Vector2(0f, 0.30f), new Vector2(1f, 0.41f)), "AS", "", font, 20, new Color(0.62f, 0.94f, 0.82f), TextAnchor.MiddleLeft, FontStyle.Bold);
            (m3Ui.btnCraftBtM3, _)   = CreateBtn(subEnv, "CraftBt",   new Vector2(0f, 0.16f), new Vector2(1f, 0.28f), "ALCHEMY: BREW BREAKTHROUGH PILL (5 Dew Lotus + 400 Ag)", font, new Color(0.28f, 0.22f, 0.12f), gold);
            (m3Ui.btnCraftCalmM3, _) = CreateBtn(subEnv, "CraftCalm", new Vector2(0f, 0.02f), new Vector2(0.48f, 0.14f), "BREW CALMING PILL (3 Lotus)", font, new Color(0.14f, 0.26f, 0.34f), bronze);
            (m3Ui.btnCraftHealM3, _) = CreateBtn(subEnv, "CraftHeal", new Vector2(0.52f, 0.02f), new Vector2(1f, 0.14f), "BREW HEALING PILL (2 Lotus)", font, new Color(0.14f, 0.30f, 0.20f), bronze);
            subEnv.gameObject.SetActive(false);

            // 4. COLLAPSIBLE SIDE DEAL & TRIGGER PACK RIBBON OVERLAY (Section 10!)
            var ribbonRoot = CreateRect(safeRt, "CollapsibleSideDealRibbon", new Vector2(0.81f, 0.45f), new Vector2(0.985f, 0.73f));
            (m3Ui.btnToggleDealRibbon, m3Ui.txtDealRibbonToggle) = CreateBtn(ribbonRoot, "Btn_ToggleDeals", new Vector2(0.05f, 0.84f), new Vector2(1f, 1f), "DEALS v", font, new Color(0.32f, 0.20f, 0.10f, 0.92f), gold);

            var ribBody = CreateRect(ribbonRoot, "DealRibbonBody", new Vector2(0f, 0f), new Vector2(1f, 0.82f));
            m3Ui.dealRibbonBody = ribBody.gameObject;
            m3Ui.btnRibbonFirstTopUp  = CreateRibbonIconBtn(ribBody, "Rib_FirstTopUp", new Vector2(0.08f, 0.75f), new Vector2(0.98f, 0.98f), "Assets/Art/UI/M3/icon_first_topup_blade.png", "$0.99", font);
            m3Ui.btnRibbonWarPass     = CreateRibbonIconBtn(ribBody, "Rib_WarPass",    new Vector2(0.08f, 0.50f), new Vector2(0.98f, 0.73f), "Assets/Art/UI/M3/icon_war_pass_seal.png", "WAR PASS", font);
            m3Ui.btnRibbonRedEnvelope = CreateRibbonIconBtn(ribBody, "Rib_RedEnv",     new Vector2(0.08f, 0.25f), new Vector2(0.98f, 0.48f), "Assets/Art/UI/M3/icon_red_envelope.png", "ENVELOPE", font);
            var trigBtn = CreateRibbonIconBtn(ribBody, "Rib_Trigger", new Vector2(0.08f, 0f), new Vector2(0.98f, 0.23f), "Assets/Art/UI/M3/icon_trigger_pack.png", "2h PACK", font);
            m3Ui.btnRibbonTriggerPack = trigBtn;
            m3Ui.txtRibbonTriggerLabel = trigBtn.GetComponentInChildren<Text>();
            trigBtn.gameObject.SetActive(false);

            // 5. SERVER AUTH, IMMUTABLE LEDGER & ANTI-CHEAT AUDIT BUTTON (inside Top-Right Drawer) + MODAL!
            var drawerRt = safeRt.Find("TopRightSlideOutDrawer") as RectTransform;
            if (drawerRt != null)
            {
                // Make room cleanly at y 0.34 -> 0.43 for the Server/Ledger/Anti-Cheat Audit button!
                var dBody = drawerRt.Find("DBody") as RectTransform;
                if (dBody != null) dBody.anchorMin = new Vector2(0.05f, 0.45f);
                (m3Ui.btnOpenServerLedgerModal, _) = CreateBtn(drawerRt, "Btn_ServerLedgerAudit", new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.435f), "SERVER AUTH, SHA-256 LEDGER & ANTI-CHEAT AUDIT", font, new Color(0.18f, 0.24f, 0.38f), gold);
            }

            var ledgerOverlay = CreatePanel(safeRt, "ServerLedgerAndAntiCheat_Modal", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.72f), Color.clear);
            var ledgerCard = CreatePanel(ledgerOverlay, "LedgerCard", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.88f), inkPanel, gold);
            if (theme != null) { theme.themedPanelBackgrounds.Add(ledgerCard.GetComponent<Image>()); theme.themedTrimOutlines.Add(ledgerCard.GetComponent<Outline>()); }

            CreateText(CreateRect(ledgerCard, "LT", new Vector2(0.04f, 0.91f), new Vector2(0.80f, 0.98f)), "LT", "AUTHORITATIVE SERVER, LEDGER & ANTI-CHEAT", font, 23, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            (m3Ui.btnCloseServerLedgerModal, _) = CreateBtn(ledgerCard, "LClose", new Vector2(0.82f, 0.915f), new Vector2(0.96f, 0.975f), "X", font, new Color(0.45f, 0.16f, 0.16f), gold);
            m3Ui.txtServerSessionHeader = CreateText(CreateRect(ledgerCard, "LHdr", new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.90f)), "LH", "", font, 19, new Color(0.55f, 0.94f, 0.82f), TextAnchor.MiddleLeft, FontStyle.Bold);
            m3Ui.txtLedgerAndAuditBody = CreateText(CreateRect(ledgerCard, "LBody", new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.78f)), "LB", "", font, 18, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m3Ui.btnToggleAgeGate, m3Ui.txtAgeGateLabel) = CreateBtn(ledgerCard, "BtnAgeGate", new Vector2(0.04f, 0.04f), new Vector2(0.49f, 0.15f), "AGE-GATE: VERIFIED", font, new Color(0.18f, 0.34f, 0.24f), gold);
            (m3Ui.btnTestAntiCheatTamper, _) = CreateBtn(ledgerCard, "BtnTestCheat", new Vector2(0.51f, 0.04f), new Vector2(0.96f, 0.15f), "TEST TAMPERED PACKET\n(Verify Anti-Cheat Reject)", font, new Color(0.50f, 0.14f, 0.18f), new Color(1f, 0.55f, 0.55f));
            m3Ui.serverLedgerModal = ledgerOverlay.gameObject;
            ledgerOverlay.gameObject.SetActive(false);

            // Save M3 Scene & register as Scene 0 in Build Settings (keeping M2 & M1 preserved!)
            EditorSceneManager.SaveScene(scene, M3ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(M3ScenePath, true),
                new EditorBuildSettingsScene(M2ScenePath, true),
                new EditorBuildSettingsScene(M1ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[MurimRise] === M3 Authoritative Core Scene Build COMPLETE! ===");
        }

        private static void ConfigureM3Sprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI/M3" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                if (ti.textureType != TextureImporterType.Sprite || !ti.alphaIsTransparency)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.alphaIsTransparency = true;
                    ti.SaveAndReimport();
                }
            }
        }

        private static RectTransform CreateRect(Transform p, string n, Vector2 mn, Vector2 mx)
        {
            var go = new GameObject(n); var rt = go.AddComponent<RectTransform>();
            rt.SetParent(p, false); rt.anchorMin = mn; rt.anchorMax = mx; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreatePanel(Transform p, string n, Vector2 mn, Vector2 mx, Color bg, Color border)
        {
            var rt = CreateRect(p, n, mn, mx);
            rt.gameObject.AddComponent<Image>().color = bg;
            if (border.a > 0.01f) { var ol = rt.gameObject.AddComponent<Outline>(); ol.effectColor = border; ol.effectDistance = new Vector2(2f, -2f); }
            return rt;
        }

        private static Text CreateText(Transform p, string n, string txt, Font f, int sz, Color c, TextAnchor al, FontStyle st)
        {
            var rt = CreateRect(p, n, Vector2.zero, Vector2.one); var t = rt.gameObject.AddComponent<Text>();
            t.font = f; t.text = txt; t.fontSize = sz; t.color = c; t.alignment = al; t.fontStyle = st; t.raycastTarget = false; return t;
        }

        private static (Button, Text) CreateBtn(Transform p, string n, Vector2 mn, Vector2 mx, string lbl, Font f, Color bg, Color border)
        {
            var rt = CreatePanel(p, n, mn, mx, bg, border);
            var btn = rt.gameObject.AddComponent<Button>();
            var txt = CreateText(rt, "Lbl", lbl, f, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            return (btn, txt);
        }

        private static Button CreateRibbonIconBtn(Transform p, string n, Vector2 mn, Vector2 mx, string iconPath, string caption, Font f)
        {
            var rt = CreatePanel(p, n, mn, mx, new Color(0.12f, 0.10f, 0.10f, 0.90f), new Color(0.90f, 0.72f, 0.36f));
            var btn = rt.gameObject.AddComponent<Button>();
            var icRt = CreateRect(rt, "Ic", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.96f));
            var ic = icRt.gameObject.AddComponent<Image>();
            ic.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            ic.preserveAspect = true; ic.raycastTarget = false;
            CreateText(CreateRect(rt, "Cap", new Vector2(0f, 0f), new Vector2(1f, 0.28f)), "Lbl", caption, f, 15, new Color(1f, 0.90f, 0.60f), TextAnchor.MiddleCenter, FontStyle.Bold);
            return btn;
        }
    }
}
