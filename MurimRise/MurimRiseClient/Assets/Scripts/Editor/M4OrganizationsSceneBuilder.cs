using System.Collections.Generic;
using System.IO;
using MurimRise.Backend;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Organizations;
using MurimRise.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.Editor
{
    public static class M4OrganizationsSceneBuilder
    {
        private const string M4ScenePath = "Assets/Scenes/M4_ElevenOrganizationsAndBetrayal.unity";
        private const string M3ScenePath = "Assets/Scenes/M3_AuthoritativeCore.unity";
        private const string M2ScenePath = "Assets/Scenes/M2_QuietVillageVerticalSlice.unity";
        private const string M1ScenePath = "Assets/Scenes/M1_QuietVillagePrototype.unity";

        [MenuItem("MurimRise/Rebuild M4 All 11 Organizations & Betrayal Scene")]
        public static void BuildM4Scene()
        {
            Debug.Log("[MurimRise] === Starting M4 All 11 Organizations & Betrayal Full Build ===");
            ConfigureAllM4Importers();

            if (!File.Exists(M3ScenePath)) M3BackendMonetizationBuilder.BuildM3Scene();
            var scene = EditorSceneManager.OpenScene(M3ScenePath, OpenSceneMode.Single);

            // 1. Author 11 Complete Frame-by-Frame AnimatorControllers (44 .anim clips!) + 11 URP Lit Sprite Materials!
            var orgControllers = new RuntimeAnimatorController[11];
            var orgMaterials   = new Material[11];
            var orgCrests      = new Sprite[11];
            var orgS1Icons     = new Sprite[11];
            var orgS2Icons     = new Sprite[11];

            for (int i = 0; i < OrganizationCatalog.All11.Length; i++)
            {
                var kit = OrganizationCatalog.All11[i];
                orgControllers[i] = BuildOrgAnimatorController(kit);
                orgMaterials[i]   = CreateOrgLitMat(kit);
                orgCrests[i]      = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Organizations/crest_{kit.key}.png");
                orgS1Icons[i]     = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Organizations/icon_s1_{kit.key}.png");
                orgS2Icons[i]     = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Organizations/icon_s2_{kit.key}.png");
            }

            // 2. Wire OrganizationManager onto MurimRise_Managers
            var managers    = GameObject.Find("MurimRise_Managers");
            var cultivation = managers.GetComponent<CultivationManager>();
            var vsState     = managers.GetComponent<MurimVerticalSliceState>();
            var backend     = managers.GetComponent<MurimBackendClient>();
            var encounter   = managers.GetComponent<ArenaEncounterManager>();
            var hero        = Object.FindAnyObjectByType<HeroController>();

            var canvasGo = GameObject.Find("PortraitHUD_Canvas_M2");
            // Update Portrait CanvasScaler strictly to 1080 x 2340 per M1 architecture md!
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.referenceResolution = new Vector2(1080f, 2340f);

            var safeRt = canvasGo.transform.Find("SafeAreaRoot") as RectTransform;
            var theme  = canvasGo.GetComponent<FactionThemeManager>();
            var m2Ui   = canvasGo.GetComponent<M2VerticalSliceUiController>();

            var orgMgr = managers.GetComponent<OrganizationManager>();
            if (orgMgr == null) orgMgr = managers.AddComponent<OrganizationManager>();
            orgMgr.cultivation = cultivation;
            orgMgr.verticalState = vsState;
            orgMgr.backend = backend;
            orgMgr.hero = hero;
            orgMgr.encounter = encounter;
            orgMgr.themeManager = theme;
            orgMgr.defaultHeroController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/FrameByFrame/HeroFBF/HeroFBF.controller");
            orgMgr.orgAnimControllers = orgControllers;
            orgMgr.orgLitMaterials = orgMaterials;
            orgMgr.orgCrestSprites = orgCrests;
            orgMgr.orgSkill1Icons = orgS1Icons;
            orgMgr.orgSkill2Icons = orgS2Icons;
            orgMgr.zoneVenomMistSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_zone_venom_mist.png");
            orgMgr.zoneBaguaArraySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_zone_bagua_array.png");
            orgMgr.zoneNetherCurseSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_zone_nether_curse.png");
            orgMgr.sfxThunderSlash = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_thunder_slash.wav");
            orgMgr.sfxVenomMist = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_venom_mist.wav");
            orgMgr.sfxBaguaArray = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_bagua_array.wav");
            orgMgr.sfxBetrayalAlarm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_betrayal_alarm.wav");

            // 3. Upgrade Combat Control Strip to 4 Active Skill Slots (S1, Signature S2, Dash, Parry) + Org Trial Overlay Banner
            var m4Ui = canvasGo.GetComponent<M4OrganizationAndBetrayalUi>();
            if (m4Ui == null) m4Ui = canvasGo.AddComponent<M4OrganizationAndBetrayalUi>();
            m4Ui.orgManager = orgMgr;
            m4Ui.verticalState = vsState;
            m4Ui.hero = hero;
            m4Ui.m2Ui = m2Ui;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color bronze = new Color(0.68f, 0.52f, 0.30f, 1f);
            Color gold   = new Color(0.95f, 0.80f, 0.44f, 1f);
            Color parch  = new Color(0.93f, 0.89f, 0.81f, 1f);

            var combatBar = safeRt.Find("CombatControlStrip") as RectTransform;
            if (combatBar != null)
            {
                // Reposition existing 3 skill buttons cleanly to make room for Signature Skill 2 [2]!
                var s1 = combatBar.Find("Skill_Slash") as RectTransform;
                var d1 = combatBar.Find("Skill_Dash") as RectTransform;
                var p1 = combatBar.Find("Skill_Parry") as RectTransform;
                var rf = combatBar.Find("Btn_RefineBreakthrough") as RectTransform;
                if (s1 != null) { s1.anchorMin = new Vector2(0.015f, 0.12f); s1.anchorMax = new Vector2(0.140f, 0.88f); }
                if (d1 != null) { d1.anchorMin = new Vector2(0.285f, 0.12f); d1.anchorMax = new Vector2(0.410f, 0.88f); }
                if (p1 != null) { p1.anchorMin = new Vector2(0.420f, 0.12f); p1.anchorMax = new Vector2(0.545f, 0.88f); }
                if (rf != null) { rf.anchorMin = new Vector2(0.558f, 0.08f); rf.anchorMax = new Vector2(0.752f, 0.92f); }

                if (s1 != null)
                {
                    m4Ui.imgHudSkill1Icon = s1.Find("Icon")?.GetComponent<Image>();
                    m4Ui.txtHudSkill1Caption = s1.Find("Cap/Lbl")?.GetComponent<Text>();
                    m4Ui.defaultSlashIcon = m4Ui.imgHudSkill1Icon != null ? m4Ui.imgHudSkill1Icon.sprite : null;
                }

                // Add Signature Skill 2 Button right at Slot 2!
                var s2Rt = CreatePanel(combatBar, "Skill_OrgSignature2", new Vector2(0.150f, 0.12f), new Vector2(0.275f, 0.88f), new Color(0.18f, 0.14f, 0.20f), gold);
                m4Ui.btnHudSkill2 = s2Rt.gameObject.AddComponent<Button>();
                var s2Ic = CreateRect(s2Rt, "Icon", new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.95f)).gameObject.AddComponent<Image>();
                m4Ui.defaultSkill2Icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_refine_seal.png");
                s2Ic.sprite = m4Ui.defaultSkill2Icon; s2Ic.preserveAspect = true; s2Ic.raycastTarget = false;
                m4Ui.imgHudSkill2Icon = s2Ic;

                var s2Cd = CreateRect(s2Rt, "CD", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                s2Cd.color = new Color(0.04f, 0.04f, 0.05f, 0.72f); s2Cd.type = Image.Type.Filled; s2Cd.fillMethod = Image.FillMethod.Vertical; s2Cd.fillOrigin = (int)Image.OriginVertical.Bottom; s2Cd.fillAmount = 0f; s2Cd.raycastTarget = false;
                m4Ui.imgHudSkill2Cooldown = s2Cd;
                m4Ui.txtHudSkill2Caption = CreateText(CreateRect(s2Rt, "Cap", new Vector2(0f, 0f), new Vector2(1f, 0.24f)), "Lbl", "ORG S2 [2]", font, 15, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // Org Entry Trial / Escape Gauntlet Live Objective Banner over Courtyard
            var objBan = CreatePanel(safeRt, "OrgTrialObjectiveBanner", new Vector2(0.06f, 0.69f), new Vector2(0.94f, 0.735f), new Color(0.10f, 0.16f, 0.22f, 0.92f), gold);
            m4Ui.txtOrgTrialBannerOverlay = CreateText(objBan, "ObjTxt", "", font, 20, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            m4Ui.orgTrialBannerObj = objBan.gameObject;
            objBan.gameObject.SetActive(false);

            // 4. Upgrade ORG Tab into Complete 3-Sub-Tab Organization Hub (Faction Trials | All 11 Organizations | Betrayal & Transfer Hall)
            var orgPanel = safeRt.Find("TabPanel_Organization") as RectTransform;
            var factionTrialsSub = CreateRect(orgPanel, "SubPanel_FactionTrials", new Vector2(0f, 0f), new Vector2(1f, 0.83f));
            // Move existing M2 Faction Trial cards cleanly inside SubPanel_FactionTrials!
            var existingChildren = new List<Transform>();
            for (int i = 0; i < orgPanel.childCount; i++)
            {
                var ch = orgPanel.GetChild(i);
                if (ch.name != "Title" && ch.name != "SubPanel_FactionTrials") existingChildren.Add(ch);
            }
            foreach (var ch in existingChildren) ch.SetParent(factionTrialsSub, false);
            m4Ui.subPanelFactionTrials = factionTrialsSub.gameObject;

            (m4Ui.btnSubFactionTrials, _) = CreateBtn(orgPanel, "Sub_Faction", new Vector2(0.03f, 0.84f), new Vector2(0.34f, 0.905f), "FACTION TRIALS", font, new Color(0.16f, 0.28f, 0.24f), bronze);
            (m4Ui.btnSubElevenOrgs, _)    = CreateBtn(orgPanel, "Sub_11Orgs",  new Vector2(0.35f, 0.84f), new Vector2(0.66f, 0.905f), "ALL 11 ORGS",    font, new Color(0.32f, 0.24f, 0.12f), gold);
            (m4Ui.btnSubBetrayalHall, _)  = CreateBtn(orgPanel, "Sub_Betray",  new Vector2(0.67f, 0.84f), new Vector2(0.97f, 0.905f), "BETRAYAL HALL",  font, new Color(0.38f, 0.12f, 0.16f), new Color(0.95f, 0.36f, 0.38f));

            // SUB-PANEL B: ALL 11 PLAYABLE ORGANIZATIONS BROWSER & ENTRY TRIAL LAUNCHER!
            var p11 = CreateRect(orgPanel, "SubPanel_ElevenOrgs", new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.825f));
            m4Ui.subPanelElevenOrgs = p11.gameObject;

            CreateText(CreateRect(p11, "OrthHdr", new Vector2(0f, 0.94f), new Vector2(1f, 0.99f)), "OH", "ORTHODOX ALLIANCE — 7 SECTS & CLANS", font, 19, new Color(0.42f, 0.90f, 0.76f), TextAnchor.MiddleLeft, FontStyle.Bold);
            // Row 1 (4 Orthodox) & Row 2 (3 Orthodox)
            for (int i = 0; i < 7; i++)
            {
                int row = i < 4 ? 0 : 1;
                int col = i < 4 ? i : (i - 4);
                int colsInRow = row == 0 ? 4 : 3;
                float w = 1f / colsInRow;
                float yMax = row == 0 ? 0.935f : 0.845f;
                float yMin = row == 0 ? 0.855f : 0.765f;
                var kit = OrganizationCatalog.All11[i];
                (m4Ui.orgSelectButtons[i], _) = CreateBtn(p11, "OrgBtn_" + kit.key, new Vector2(col * w + 0.006f, yMin), new Vector2((col + 1) * w - 0.006f, yMax), kit.displayName.Replace(" Sect", "").Replace(" Clan", ""), font, new Color(0.10f, 0.22f, 0.19f), kit.vfxPrimary);
            }

            CreateText(CreateRect(p11, "CultHdr", new Vector2(0f, 0.70f), new Vector2(1f, 0.75f)), "CH", "HEAVENLY DEMON CULT — 4 DEMON HALLS", font, 19, new Color(0.96f, 0.36f, 0.40f), TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 7; i < 11; i++)
            {
                int col = i - 7;
                float w = 0.25f;
                var kit = OrganizationCatalog.All11[i];
                (m4Ui.orgSelectButtons[i], _) = CreateBtn(p11, "OrgBtn_" + kit.key, new Vector2(col * w + 0.006f, 0.61f), new Vector2((col + 1) * w - 0.006f, 0.695f), kit.displayName.Replace(" Demon Hall", ""), font, new Color(0.24f, 0.08f, 0.12f), kit.vfxPrimary);
            }

            // Selected Organization Crest + Passive + Exact 2 Starter Skills Detail Card!
            var detailCard = CreatePanel(p11, "SelectedOrgCard", new Vector2(0f, 0.13f), new Vector2(1f, 0.59f), new Color(0.08f, 0.08f, 0.09f, 0.94f), gold);
            m4Ui.imgSelectedOrgCrest = CreateRect(detailCard, "Crest", new Vector2(0.02f, 0.56f), new Vector2(0.22f, 0.95f)).gameObject.AddComponent<Image>();
            m4Ui.imgSelectedOrgCrest.preserveAspect = true;
            m4Ui.imgSelectedSkill1Icon = CreateRect(detailCard, "S1Ic", new Vector2(0.02f, 0.08f), new Vector2(0.14f, 0.46f)).gameObject.AddComponent<Image>();
            m4Ui.imgSelectedSkill1Icon.preserveAspect = true;
            m4Ui.imgSelectedSkill2Icon = CreateRect(detailCard, "S2Ic", new Vector2(0.15f, 0.08f), new Vector2(0.27f, 0.46f)).gameObject.AddComponent<Image>();
            m4Ui.imgSelectedSkill2Icon.preserveAspect = true;

            m4Ui.txtSelectedOrgHeader = CreateText(CreateRect(detailCard, "Hdr", new Vector2(0.24f, 0.78f), new Vector2(0.98f, 0.96f)), "H", "", font, 21, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            m4Ui.txtSelectedOrgDetails = CreateText(CreateRect(detailCard, "Det", new Vector2(0.28f, 0.05f), new Vector2(0.98f, 0.76f)), "D", "", font, 18, parch, TextAnchor.UpperLeft, FontStyle.Normal);

            (m4Ui.btnStartOrgEntryTrial, m4Ui.txtStartOrgTrialLabel) = CreateBtn(p11, "Btn_StartOrgTrial", new Vector2(0f, 0.01f), new Vector2(1f, 0.11f), "START ENTRY TRIAL", font, new Color(0.38f, 0.28f, 0.12f), gold);

            // SUB-PANEL C: SECT TRANSFER & CROSS-FACTION BETRAYAL HALL
            var pBet = CreateRect(orgPanel, "SubPanel_BetrayalHall", new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.825f));
            m4Ui.subPanelBetrayalHall = pBet.gameObject;
            var betBox = CreatePanel(pBet, "BetBox", new Vector2(0f, 0.46f), new Vector2(1f, 0.99f), new Color(0.14f, 0.07f, 0.08f, 0.94f), new Color(0.90f, 0.32f, 0.34f));
            m4Ui.txtBetrayalStatus = CreateText(CreateRect(betBox, "BP", new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f)), "BT", "", font, 19, parch, TextAnchor.UpperLeft, FontStyle.Normal);

            (m4Ui.btnSectTransfer, _)    = CreateBtn(pBet, "BtnTransfer", new Vector2(0f, 0.33f), new Vector2(1f, 0.43f), "SECT TRANSFER (Same Faction — Severance Edict: 5K Merit / 800 Jade)", font, new Color(0.18f, 0.30f, 0.34f), gold);
            (m4Ui.btnFactionBetrayal, _) = CreateBtn(pBet, "BtnBetray",   new Vector2(0f, 0.20f), new Vector2(1f, 0.31f), "DECLARE FACTION BETRAYAL (2.5D ESCAPE GAUNTLET — Apostate's Blood Oath)", font, new Color(0.56f, 0.12f, 0.16f), new Color(1f, 0.48f, 0.48f));

            (m4Ui.btnCycleSeasonWeek, m4Ui.txtSeasonWeekLabel)    = CreateBtn(pBet, "BtnSeasonW", new Vector2(0f, 0.09f), new Vector2(0.49f, 0.18f), "SEASON WEEK: W1 (OPEN)", font, new Color(0.22f, 0.20f, 0.16f), bronze);
            (m4Ui.btnToggleLeaderGuard, m4Ui.txtLeaderGuardLabel) = CreateBtn(pBet, "BtnLeaderG", new Vector2(0.51f, 0.09f), new Vector2(1f, 0.18f), "LEADER GUARD: OFF", font, new Color(0.22f, 0.18f, 0.22f), bronze);
            (m4Ui.btnResetCooldownDebug, _)                       = CreateBtn(pBet, "BtnDebugCD", new Vector2(0f, 0.01f), new Vector2(1f, 0.075f), "TEST HELPER: CLEAR COOLDOWN & +5,000 CLAN MERIT", font, new Color(0.16f, 0.16f, 0.18f), bronze);
            pBet.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, M4ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(M4ScenePath, true),
                new EditorBuildSettingsScene(M3ScenePath, true),
                new EditorBuildSettingsScene(M2ScenePath, true),
                new EditorBuildSettingsScene(M1ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[MurimRise] === M4 All 11 Organizations & Betrayal Build COMPLETE! ===");
        }

        private static void ConfigureAllM4Importers()
        {
            string[] paths = { "Assets/Art/Characters", "Assets/Art/UI/Organizations", "Assets/Art/VFX" };
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", paths);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool dirty = false;
                if (path.EndsWith("_normal.png"))
                {
                    if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                }
                else
                {
                    if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    float ppu = path.Contains("/Characters/") ? 180f : 100f;
                    if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.1f) { ti.spritePixelsPerUnit = ppu; dirty = true; }
                }
                if (dirty) ti.SaveAndReimport();
            }
        }

        private static AnimatorController BuildOrgAnimatorController(OrgKitDefinition kit)
        {
            string dir = $"Assets/Animations/Organizations/Org_{kit.key}";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string spDir = $"Assets/Art/Characters/Org_{kit.key}";
            string pfx = $"org_{kit.key}";

            string ctrlPath = $"{dir}/Org_{kit.key}.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;

            var cIdle = MakeClip($"{dir}/Anim_{pfx}_Idle.anim", spDir, pfx, "idle", 6f, true);
            var cRun  = MakeClip($"{dir}/Anim_{pfx}_Run.anim",  spDir, pfx, "run", 10f, true);
            var cS1   = MakeClip($"{dir}/Anim_{pfx}_Skill1.anim", spDir, pfx, "s1", 11f, false);
            var cS2   = MakeClip($"{dir}/Anim_{pfx}_Skill2.anim", spDir, pfx, "s2", 10f, false);

            var sIdle  = sm.AddState("Idle"); sIdle.motion = cIdle; sm.defaultState = sIdle;
            var sRun   = sm.AddState("Run");  sRun.motion = cRun;
            var sAtk   = sm.AddState("Attack"); sAtk.motion = cS1;
            var sSkill = sm.AddState("SkillSlash"); sSkill.motion = cS2;
            var sDash  = sm.AddState("Dash"); sDash.motion = cRun;
            var sParry = sm.AddState("Parry"); sParry.motion = cS1;
            var sHit   = sm.AddState("Hit"); sHit.motion = cIdle;

            foreach (var st in new[] { sAtk, sSkill, sDash, sParry, sHit })
            {
                var tr = st.AddTransition(sIdle);
                tr.hasExitTime = true; tr.exitTime = 0.96f; tr.duration = 0.04f;
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimationClip MakeClip(string outPath, string spDir, string pfx, string stateKey, float fps, bool loop)
        {
            var frames = new List<Sprite>();
            for (int i = 0; i < 4; i++)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{spDir}/{pfx}_{stateKey}_{i}.png");
                if (sp != null) frames.Add(sp);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, outPath); }
            else clip.ClearCurves();
            clip.frameRate = fps;

            var binding = EditorCurveBinding.PPtrCurve("VisualRoot/FrameSprite", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Count + (loop ? 1 : 0)];
            for (int i = 0; i < frames.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            if (loop && frames.Count > 0) keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / fps, value = frames[0] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var cfg = AnimationUtility.GetAnimationClipSettings(clip); cfg.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, cfg);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static Material CreateOrgLitMat(OrgKitDefinition kit)
        {
            string matPath = $"Assets/Materials/Sprites/Mat_Lit_Org_{kit.key}.mat";
            var shader = Shader.Find("MurimRise/URP_3D_LitSprite");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = shader;

            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Characters/Org_{kit.key}/org_{kit.key}_idle_0_normal.png");
            if (normal != null) mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1.25f);
            mat.SetColor("_RimColor", new Color(kit.vfxPrimary.r, kit.vfxPrimary.g, kit.vfxPrimary.b, 0.42f));
            EditorUtility.SetDirty(mat);
            return mat;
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
            var txt = CreateText(rt, "Lbl", lbl, f, 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            return (btn, txt);
        }
    }
}
