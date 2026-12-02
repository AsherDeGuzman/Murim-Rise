using System.IO;
using MurimRise.Arena;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.M2.Content;
using MurimRise.M2.UI;
using MurimRise.Persistence;
using MurimRise.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace MurimRise.M2.Editor
{
    /// <summary>
    /// M2 Pass 5 deterministic Unity 6 Scene Builder (zero hand-edited scene YAML).
    /// Builds Assets/_MurimRise/Scenes/M2_QuietVillage.unity with 3D URP courtyard,
    /// warm point-light lanterns, URP Lit sprite actor, contact shadows, and UI Toolkit PortraitHud.
    /// </summary>
    public static class M2_SceneBuilder
    {
        public const string ScenePath = "Assets/_MurimRise/Scenes/M2_QuietVillage.unity";
        public const string PanelSettingsPath = "Assets/_MurimRise/UI/M2_PortraitPanelSettings.asset";

        [MenuItem("MurimRise/M2/Build Quiet Village Scene")]
        public static void BuildQuietVillageScene()
        {
            // Ensure all M2 Quiet Village SO assets exist first
            M2_ContentGenerator.GenerateAllQuietVillageAssets();

            string sceneDir = Path.GetDirectoryName(ScenePath);
            if (!string.IsNullOrEmpty(sceneDir) && !Directory.Exists(sceneDir))
                Directory.CreateDirectory(sceneDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Atmospheric Misty Murim Lighting & Fog
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.28f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.16f, 0.20f, 0.25f);
            RenderSettings.fogDensity = 0.020f;

            // CameraRig: Portrait upper-48% 2.5D framing
            var camRig = new GameObject("CameraRig");
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRig.transform, false);
            camGo.transform.position = new Vector3(0f, 11f, -15.2f);
            camGo.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 26f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.14f, 0.18f);
            camGo.AddComponent<AudioListener>();

            // Directional Moonlight
            var dirLightGo = new GameObject("DirectionalLight_Moon");
            dirLightGo.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.76f, 0.84f, 0.94f);
            dirLight.intensity = 1.05f;
            dirLight.shadows = LightShadows.Soft;

            // Static 3D URP Courtyard Environment (<100 draw calls budget)
            var envRoot = new GameObject("Environment_QuietVillageCourtyard").transform;
            var matStone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_ArenaStoneURP.mat");
            var matWood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_ArenaWoodURP.mat");

            CreateStaticBox(envRoot, "Courtyard_Floor", new Vector3(0f, -0.25f, 0f), new Vector3(14f, 0.5f, 9f), matStone);
            CreateStaticBox(envRoot, "Curb_Back", new Vector3(0f, 0.12f, 4.6f), new Vector3(14.6f, 0.45f, 0.6f), matStone);
            CreateStaticBox(envRoot, "Pillar_L", new Vector3(-4.6f, 1.8f, 4.4f), new Vector3(0.42f, 3.6f, 0.42f), matWood);
            CreateStaticBox(envRoot, "Pillar_R", new Vector3(4.6f, 1.8f, 4.4f), new Vector3(0.42f, 3.6f, 0.42f), matWood);
            CreateStaticBox(envRoot, "ArchBeam", new Vector3(0f, 3.55f, 4.4f), new Vector3(10.2f, 0.36f, 0.52f), matWood);

            // Warm Point-Light Lanterns illuminating lit sprites
            var lanternLights = new Light[2];
            Vector3[] lanternPos = { new Vector3(-4.8f, 2.0f, 3.0f), new Vector3(4.8f, 2.0f, 3.0f) };
            for (int i = 0; i < lanternPos.Length; i++)
            {
                var lGo = new GameObject($"LanternPointLight_{i}");
                lGo.transform.SetParent(envRoot, false);
                lGo.transform.position = lanternPos[i];
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.72f, 0.34f);
                pt.intensity = 4.2f;
                pt.range = 8.5f;
                lanternLights[i] = pt;
            }
            var flicker = envRoot.gameObject.AddComponent<LanternFlickerAndMist>();
            flicker.lanternLights = lanternLights;

            // Lit 2D Hero Actor with Contact Shadow + SpriteBillboard
            var actorsRoot = new GameObject("Actors").transform;
            var heroGo = new GameObject("Player_QuietVillage");
            heroGo.transform.SetParent(actorsRoot, false);
            heroGo.transform.position = new Vector3(-1.4f, 0f, 0f);

            var shadowGo = new GameObject("ContactShadow");
            shadowGo.transform.SetParent(heroGo.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(0.65f, 0.55f, 1f);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_contact_shadow.png");
            shadowSr.color = new Color(0.05f, 0.05f, 0.06f, 0.72f);
            shadowSr.sortingOrder = 1;

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(heroGo.transform, false);
            visualRoot.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            visualRoot.AddComponent<SpriteBillboard>();
            var heroSr = visualRoot.AddComponent<SpriteRenderer>();
            heroSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/HeroFrames/hero_f_idle_0.png");
            heroSr.sortingOrder = 10;
            var litShader = Shader.Find("MurimRise/URP_3D_LitSprite");
            if (litShader != null) heroSr.sharedMaterial = new Material(litShader);

            // World-Space Canvas strictly for FloatingCombatText (M2 Spec Section 1)
            var worldCanvasGo = new GameObject("WorldFloatingCombatTextCanvas");
            var worldCanvas = worldCanvasGo.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.worldCamera = cam;
            worldCanvas.sortingOrder = 50;

            // Core Managers (_Managers)
            var managersGo = new GameObject("_Managers");
            var saveSvc = managersGo.AddComponent<LocalSaveService>();
            var cult = managersGo.AddComponent<CultivationManager>();
            cult.database = AssetDatabase.LoadAssetAtPath<CultivationDatabaseSO>("Assets/Data/CultivationDatabase.asset");
            cult.saveService = saveSvc;

            var loopMgr = managersGo.AddComponent<QuietVillageLoopManager>();
            loopMgr.cultivation = cult;
            loopMgr.worldCombatTextCanvas = worldCanvas;
            loopMgr.villageRogue = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/VillageRogue.asset");
            loopMgr.forestBoar = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/ForestBoar.asset");
            loopMgr.banditScout = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/BanditScout.asset");
            loopMgr.banditChiefBoss = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>($"{M2_ContentGenerator.EnemiesDir}/BanditChief.asset");
            loopMgr.ironSword = AssetDatabase.LoadAssetAtPath<WeaponConfigSO>($"{M2_ContentGenerator.EquipmentDir}/IronSword.asset");
            loopMgr.trainingSaber = AssetDatabase.LoadAssetAtPath<WeaponConfigSO>($"{M2_ContentGenerator.EquipmentDir}/TrainingSaber.asset");

            // UI Toolkit PortraitHud UIDocument + PanelSettings (1080 x 2340)
            var panelSettings = LoadOrCreatePanelSettings();
            var uiGo = new GameObject("UI_PortraitHud");
            var uiDoc = uiGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_MurimRise/UI/UXML/PortraitHud.uxml");

            var themeMgr = uiGo.AddComponent<ThemeManager>();
            themeMgr.uiDocument = uiDoc;
            themeMgr.baseLayoutSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/BaseLayout.uss");
            themeMgr.unaffiliatedTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/Theme_Unaffiliated.uss");
            themeMgr.orthodoxTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/Theme_Orthodox.uss");
            themeMgr.cultTheme = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_MurimRise/UI/USS/Theme_Cult.uss");

            var trialMgr = managersGo.AddComponent<FactionEntryTrialManager>();
            trialMgr.cultivation = cult;
            trialMgr.villageLoop = loopMgr;
            trialMgr.themeManager = themeMgr;
            trialMgr.clue01PoisonedLedger = AssetDatabase.LoadAssetAtPath<LoreClueConfigSO>($"{M2_ContentGenerator.LoreDir}/Clue01_PoisonedLedger.asset");

            var offlinePres = uiGo.AddComponent<OfflineClaimPresenter>();
            offlinePres.cultivation = cult;
            offlinePres.offlineScrollTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_MurimRise/UI/UXML/OfflineClaimScroll.uxml");

            var hudPres = uiGo.AddComponent<PortraitHudPresenter>();
            hudPres.uiDocument = uiDoc;
            hudPres.characterPanelTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_MurimRise/UI/UXML/CharacterPanel.uxml");
            hudPres.factionTrialModalTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_MurimRise/UI/UXML/FactionTrialModal.uxml");
            hudPres.stubTabPanelTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_MurimRise/UI/UXML/StubTabPanels.uxml");
            hudPres.cultivation = cult;
            hudPres.villageLoop = loopMgr;
            hudPres.factionTrials = trialMgr;
            hudPres.themeManager = themeMgr;
            hudPres.offlinePresenter = offlinePres;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MurimRise][M2] Built Quiet Village scene cleanly at {ScenePath}");
        }

        private static PanelSettings LoadOrCreatePanelSettings()
        {
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                ps.referenceResolution = new Vector2Int(1080, 2340);
                ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                ps.match = 0.5f;
                AssetDatabase.CreateAsset(ps, PanelSettingsPath);
            }
            EditorUtility.SetDirty(ps);
            return ps;
        }

        private static void CreateStaticBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        }
    }
}
