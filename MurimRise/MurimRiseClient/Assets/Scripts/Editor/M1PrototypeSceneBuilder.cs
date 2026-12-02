using System.Collections.Generic;
using System.IO;
using MurimRise.Arena;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.Persistence;
using MurimRise.Rendering;
using MurimRise.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MurimRise.Editor
{
    public static class M1PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/M1_QuietVillagePrototype.unity";

        [MenuItem("MurimRise/Rebuild M1 Quiet Village Prototype")]
        public static void BuildAllM1AssetsAndScene()
        {
            Debug.Log("[MurimRise] === Starting M1 Quiet Village Prototype Full Build ===");
            EnsureFolders();

            // 1. Configure Texture Importers (Normal Maps, Sprites, Tileable 3D Arena Textures)
            ConfigureAllTextureImporters();

            // 2. Build M0 CultivationDatabase ScriptableObject from StreamingAssets JSON
            var db = BuildCultivationDatabaseSO();

            // 3. Build Shared 2D Skeletal AnimationClips & AnimatorController
            var skeletalController = BuildSkeletalAnimatorController();

            // 4. Build URP Materials
            var matStone = CreateUrpLit3DMaterial("Assets/Materials/Mat_ArenaStoneURP.mat",
                "Assets/Art/Arena/tex_arena_stone_albedo.png", "Assets/Art/Arena/tex_arena_stone_albedo_normal.png",
                new Vector2(6f, 4f), 0.16f, Color.white);
            var matWood = CreateUrpLit3DMaterial("Assets/Materials/Mat_ArenaWoodURP.mat",
                "Assets/Art/Arena/tex_wood_weathered_albedo.png", "Assets/Art/Arena/tex_wood_weathered_albedo_normal.png",
                new Vector2(2f, 2f), 0.12f, new Color(0.88f, 0.84f, 0.80f));
            var matVfxInk = CreateInkWashVfxMaterial("Assets/Materials/Mat_InkWashVFX.mat");

            // 5. Build Character Prefabs (Hero Modular Rig, Bandit Frame-by-Frame Mob, Gatekeeper Boss Modular Rig)
            var heroPrefab = BuildModularCharacterPrefab("Assets/Prefabs/Hero_QuietVillage.prefab",
                "Assets/Art/Characters/Hero", "hero", "hero_sword", skeletalController, false, 1.0f);
            var bossPrefab = BuildModularCharacterPrefab("Assets/Prefabs/Boss_GatekeeperElder.prefab",
                "Assets/Art/Characters/GatekeeperBoss", "boss", "boss_polearm", skeletalController, true, 1.24f);
            var banditPrefab = BuildBanditPrefab("Assets/Prefabs/Enemy_BanditScout.prefab");

            // 6. Build Playable 2.5D URP Scene
            BuildQuietVillageScene(db, matStone, matWood, matVfxInk, heroPrefab, banditPrefab, bossPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MurimRise] === M1 Quiet Village Prototype Build COMPLETE! ===");
        }

        private static void EnsureFolders()
        {
            string[] dirs = {
                "Assets/Data", "Assets/Materials", "Assets/Materials/Sprites",
                "Assets/Animations/MurimSkeletal", "Assets/Prefabs", "Assets/Scenes"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
            AssetDatabase.Refresh();
        }

        private static void ConfigureAllTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool dirty = false;
                if (path.EndsWith("_normal.png"))
                {
                    if (ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        dirty = true;
                    }
                    if (path.Contains("tex_arena_stone") || path.Contains("tex_wood"))
                    {
                        if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                    }
                }
                else if (path.Contains("tex_arena_stone") || path.Contains("tex_wood"))
                {
                    if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; dirty = true; }
                    if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                    if (ti.anisoLevel != 8) { ti.anisoLevel = 8; dirty = true; }
                }
                else
                {
                    if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    float targetPpu = path.Contains("/Characters/") ? 180f : (path.Contains("/Arena/prop_") ? 140f : 100f);
                    if (Mathf.Abs(ti.spritePixelsPerUnit - targetPpu) > 0.1f) { ti.spritePixelsPerUnit = targetPpu; dirty = true; }
                }

                if (dirty) ti.SaveAndReimport();
            }
        }

        private static CultivationDatabaseSO BuildCultivationDatabaseSO()
        {
            string assetPath = "Assets/Data/CultivationDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<CultivationDatabaseSO>(assetPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<CultivationDatabaseSO>();
                AssetDatabase.CreateAsset(db, assetPath);
            }
            string jsonPath = Path.Combine(Application.streamingAssetsPath, "DesignData", "cultivation_realms.json");
            db.LoadFromJson(File.ReadAllText(jsonPath));
            EditorUtility.SetDirty(db);
            return db;
        }

        private static Material CreateUrpLit3DMaterial(string matPath, string albedoPath, string normalPath, Vector2 tiling, float smoothness, Color tint)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = shader;

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.15f);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateInkWashVfxMaterial(string matPath)
        {
            var shader = Shader.Find("MurimRise/URP_InkWashVFX");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateLitSpriteMaterial(string nameKey, string normalPath, Color rimColor)
        {
            string matPath = $"Assets/Materials/Sprites/Mat_Lit_{nameKey}.mat";
            var shader = Shader.Find("MurimRise/URP_3D_LitSprite");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = shader;

            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (normal != null) mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1.25f);
            mat.SetColor("_RimColor", rimColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // --- Keyframed 2D Skeletal Animation Clip Helper ---
        private static void SetRotZ(AnimationClip clip, string path, params Keyframe[] keys)
        {
            var curve = new AnimationCurve(keys);
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", curve);
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, keys[keys.Length - 1].time, 0f));
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, keys[keys.Length - 1].time, 0f));
        }

        private static void SetPosY(AnimationClip clip, string path, params Keyframe[] keys)
        {
            clip.SetCurve(path, typeof(Transform), "localPosition.y", new AnimationCurve(keys));
        }

        private static void SetPosX(AnimationClip clip, string path, params Keyframe[] keys)
        {
            clip.SetCurve(path, typeof(Transform), "localPosition.x", new AnimationCurve(keys));
        }

        private static AnimationClip SaveClip(string name, bool loop, System.Action<AnimationClip> populate)
        {
            string path = $"Assets/Animations/MurimSkeletal/Anim_Murim_{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            else clip.ClearCurves();

            clip.frameRate = 30f;
            populate(clip);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildSkeletalAnimatorController()
        {
            const string P = "VisualRoot/Pelvis";
            const string T = "VisualRoot/Pelvis/Torso";
            const string H = "VisualRoot/Pelvis/Torso/Head";
            const string AL = "VisualRoot/Pelvis/Torso/ArmL";
            const string AR = "VisualRoot/Pelvis/Torso/ArmR";
            const string W = "VisualRoot/Pelvis/Torso/ArmR/WeaponPivot";
            const string S = "VisualRoot/Pelvis/Sash";
            const string LL = "VisualRoot/Pelvis/LegL";
            const string LR = "VisualRoot/Pelvis/LegR";

            var idle = SaveClip("Idle", true, c =>
            {
                SetPosY(c, P, new Keyframe(0f, 0.92f), new Keyframe(0.6f, 0.96f), new Keyframe(1.2f, 0.92f));
                SetRotZ(c, T, new Keyframe(0f, -2f), new Keyframe(0.6f, 2f), new Keyframe(1.2f, -2f));
                SetRotZ(c, H, new Keyframe(0f, 1f), new Keyframe(0.6f, -2f), new Keyframe(1.2f, 1f));
                SetRotZ(c, AR, new Keyframe(0f, -12f), new Keyframe(0.6f, -4f), new Keyframe(1.2f, -12f));
                SetRotZ(c, AL, new Keyframe(0f, 10f), new Keyframe(0.6f, 16f), new Keyframe(1.2f, 10f));
                SetRotZ(c, W, new Keyframe(0f, -22f), new Keyframe(0.6f, -16f), new Keyframe(1.2f, -22f));
                SetRotZ(c, S, new Keyframe(0f, -6f), new Keyframe(0.6f, 8f), new Keyframe(1.2f, -6f));
                SetRotZ(c, LL, new Keyframe(0f, -12f), new Keyframe(1.2f, -12f));
                SetRotZ(c, LR, new Keyframe(0f, 10f), new Keyframe(1.2f, 10f));
            });

            var run = SaveClip("Run", true, c =>
            {
                SetPosY(c, P, new Keyframe(0f, 0.90f), new Keyframe(0.15f, 0.99f), new Keyframe(0.30f, 0.90f), new Keyframe(0.45f, 0.99f), new Keyframe(0.60f, 0.90f));
                SetRotZ(c, T, new Keyframe(0f, -14f), new Keyframe(0.3f, -10f), new Keyframe(0.6f, -14f));
                SetRotZ(c, H, new Keyframe(0f, 10f), new Keyframe(0.6f, 10f));
                SetRotZ(c, LL, new Keyframe(0f, 34f), new Keyframe(0.3f, -32f), new Keyframe(0.6f, 34f));
                SetRotZ(c, LR, new Keyframe(0f, -32f), new Keyframe(0.3f, 34f), new Keyframe(0.6f, -32f));
                SetRotZ(c, AL, new Keyframe(0f, -28f), new Keyframe(0.3f, 30f), new Keyframe(0.6f, -28f));
                SetRotZ(c, AR, new Keyframe(0f, -38f), new Keyframe(0.3f, -18f), new Keyframe(0.6f, -38f));
                SetRotZ(c, W, new Keyframe(0f, -58f), new Keyframe(0.6f, -58f));
                SetRotZ(c, S, new Keyframe(0f, 22f), new Keyframe(0.3f, 36f), new Keyframe(0.6f, 22f));
            });

            var attack = SaveClip("Attack", false, c =>
            {
                SetPosX(c, P, new Keyframe(0f, 0f), new Keyframe(0.08f, -0.10f), new Keyframe(0.16f, 0.24f), new Keyframe(0.34f, 0f));
                SetRotZ(c, T, new Keyframe(0f, 12f), new Keyframe(0.08f, 20f), new Keyframe(0.16f, -22f), new Keyframe(0.34f, -2f));
                SetRotZ(c, AR, new Keyframe(0f, 45f), new Keyframe(0.08f, 105f), new Keyframe(0.16f, -68f), new Keyframe(0.34f, -12f));
                SetRotZ(c, W, new Keyframe(0f, 10f), new Keyframe(0.08f, 40f), new Keyframe(0.16f, -88f), new Keyframe(0.34f, -22f));
                SetRotZ(c, AL, new Keyframe(0f, -18f), new Keyframe(0.16f, 36f), new Keyframe(0.34f, 10f));
                SetRotZ(c, S, new Keyframe(0f, 0f), new Keyframe(0.16f, 38f), new Keyframe(0.34f, -6f));
            });

            var skillSlash = SaveClip("SkillSlash", false, c =>
            {
                SetPosY(c, P, new Keyframe(0f, 0.92f), new Keyframe(0.14f, 1.12f), new Keyframe(0.24f, 0.86f), new Keyframe(0.45f, 0.92f));
                SetPosX(c, P, new Keyframe(0f, 0f), new Keyframe(0.14f, -0.14f), new Keyframe(0.24f, 0.36f), new Keyframe(0.45f, 0f));
                SetRotZ(c, T, new Keyframe(0f, 18f), new Keyframe(0.14f, 28f), new Keyframe(0.24f, -30f), new Keyframe(0.45f, -2f));
                SetRotZ(c, AR, new Keyframe(0f, 80f), new Keyframe(0.14f, 138f), new Keyframe(0.24f, -85f), new Keyframe(0.45f, -12f));
                SetRotZ(c, W, new Keyframe(0f, 25f), new Keyframe(0.14f, 55f), new Keyframe(0.24f, -108f), new Keyframe(0.45f, -22f));
                SetRotZ(c, S, new Keyframe(0f, -10f), new Keyframe(0.24f, 48f), new Keyframe(0.45f, -6f));
            });

            var dash = SaveClip("Dash", false, c =>
            {
                SetPosY(c, P, new Keyframe(0f, 0.82f), new Keyframe(0.22f, 0.92f));
                SetRotZ(c, T, new Keyframe(0f, -34f), new Keyframe(0.22f, -4f));
                SetRotZ(c, LL, new Keyframe(0f, 42f), new Keyframe(0.22f, -10f));
                SetRotZ(c, LR, new Keyframe(0f, -42f), new Keyframe(0.22f, 10f));
                SetRotZ(c, AR, new Keyframe(0f, -55f), new Keyframe(0.22f, -12f));
                SetRotZ(c, S, new Keyframe(0f, 52f), new Keyframe(0.22f, 0f));
            });

            var parry = SaveClip("Parry", false, c =>
            {
                SetPosY(c, P, new Keyframe(0f, 0.86f), new Keyframe(0.28f, 0.92f));
                SetRotZ(c, T, new Keyframe(0f, 12f), new Keyframe(0.28f, 0f));
                SetRotZ(c, AR, new Keyframe(0f, 56f), new Keyframe(0.22f, 62f), new Keyframe(0.28f, -12f));
                SetRotZ(c, W, new Keyframe(0f, -48f), new Keyframe(0.22f, -42f), new Keyframe(0.28f, -22f));
                SetRotZ(c, AL, new Keyframe(0f, 44f), new Keyframe(0.28f, 10f));
            });

            var hit = SaveClip("Hit", false, c =>
            {
                SetPosX(c, P, new Keyframe(0f, -0.22f), new Keyframe(0.26f, 0f));
                SetRotZ(c, T, new Keyframe(0f, 24f), new Keyframe(0.26f, -2f));
                SetRotZ(c, H, new Keyframe(0f, 18f), new Keyframe(0.26f, 0f));
                SetRotZ(c, AR, new Keyframe(0f, -42f), new Keyframe(0.26f, -12f));
            });

            string ctrlPath = "Assets/Animations/MurimSkeletal/MurimSkeletalController.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = controller.layers[0].stateMachine;

            var sIdle = sm.AddState("Idle"); sIdle.motion = idle; sm.defaultState = sIdle;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            var sAtk = sm.AddState("Attack"); sAtk.motion = attack;
            var sSkill = sm.AddState("SkillSlash"); sSkill.motion = skillSlash;
            var sDash = sm.AddState("Dash"); sDash.motion = dash;
            var sParry = sm.AddState("Parry"); sParry.motion = parry;
            var sHit = sm.AddState("Hit"); sHit.motion = hit;

            // Clean return transitions from one-shot combat animations back to Idle
            AnimatorState[] oneShots = { sAtk, sSkill, sDash, sParry, sHit };
            foreach (var st in oneShots)
            {
                var tr = st.AddTransition(sIdle);
                tr.hasExitTime = true;
                tr.exitTime = 0.95f;
                tr.duration = 0.08f;
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static SpriteRenderer AddModularPart(Transform parent, string nodeName, string spritePath, string matKey, Vector3 localPos, Vector3 localScale, int sortingOrder, Color tint, Color rimColor)
        {
            var go = new GameObject(nodeName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = sortingOrder;
            sr.color = tint;

            string normalPath = spritePath.Replace(".png", "_normal.png");
            sr.sharedMaterial = CreateLitSpriteMaterial(matKey, normalPath, rimColor);
            return sr;
        }

        private static GameObject BuildModularCharacterPrefab(string prefabPath, string artFolder, string prefix, string weaponFile, AnimatorController controller, bool isBoss, float rootScale)
        {
            var root = new GameObject(isBoss ? "Boss_GatekeeperElder" : "Hero_QuietVillage");

            // Grounding Contact Shadow
            var shadowGo = new GameObject("ContactShadow");
            shadowGo.transform.SetParent(root.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(0.65f * rootScale, 0.55f * rootScale, 1f);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_contact_shadow.png");
            shadowSr.color = new Color(0.05f, 0.05f, 0.06f, 0.72f);
            shadowSr.sortingOrder = 1;

            // Realm Qi Lotus Ground Aura Ring (activates on Third-Rate breakthrough or on Boss!)
            var auraGo = new GameObject("QiAuraRing");
            auraGo.transform.SetParent(root.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            auraGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            auraGo.transform.localScale = Vector3.one * (0.48f * rootScale);
            var auraSr = auraGo.AddComponent<SpriteRenderer>();
            auraSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_qi_lotus.png");
            auraSr.color = isBoss ? new Color(0.92f, 0.42f, 0.28f, 0.55f) : new Color(0.45f, 0.90f, 0.78f, 0.7f);
            auraSr.sortingOrder = 2;
            auraGo.SetActive(isBoss);

            // Skeletal Visual Hierarchy
            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localScale = Vector3.one * rootScale;
            visualRoot.AddComponent<SpriteBillboard>();

            var pelvis = new GameObject("Pelvis").transform;
            pelvis.SetParent(visualRoot.transform, false);
            pelvis.localPosition = new Vector3(0f, 0.92f, 0f);

            var torso = new GameObject("Torso").transform;
            torso.SetParent(pelvis, false);
            torso.localPosition = new Vector3(0f, 0.30f, 0f);

            Color rimCol = isBoss ? new Color(0.95f, 0.55f, 0.28f, 0.42f) : new Color(0.88f, 0.74f, 0.48f, 0.35f);
            var allSrs = new List<SpriteRenderer>();

            // Back Leg & Front Leg (reusing the clean single leg sprite with subtle depth shading!)
            var legL = new GameObject("LegL").transform;
            legL.SetParent(pelvis, false);
            legL.localPosition = new Vector3(-0.14f, -0.02f, 0.03f);
            allSrs.Add(AddModularPart(legL, "LegL_Sprite", $"{artFolder}/{prefix}_leg.png", $"{prefix}_leg", new Vector3(0.06f, -0.44f, 0f), new Vector3(0.55f, 0.55f, 1f), 8, new Color(0.76f, 0.76f, 0.80f), rimCol));

            var legR = new GameObject("LegR").transform;
            legR.SetParent(pelvis, false);
            legR.localPosition = new Vector3(0.10f, -0.02f, -0.02f);
            allSrs.Add(AddModularPart(legR, "LegR_Sprite", $"{artFolder}/{prefix}_leg.png", $"{prefix}_leg", new Vector3(0.06f, -0.44f, 0f), new Vector3(0.56f, 0.56f, 1f), 11, Color.white, rimCol));

            // Split Martial Skirt & Trailing Waist Sash
            allSrs.Add(AddModularPart(pelvis, "Skirt", $"{artFolder}/{prefix}_skirt.png", $"{prefix}_skirt", new Vector3(0f, -0.22f, -0.01f), new Vector3(0.52f, 0.50f, 1f), 12, Color.white, rimCol));

            var sash = new GameObject("Sash").transform;
            sash.SetParent(pelvis, false);
            sash.localPosition = new Vector3(-0.10f, 0.06f, 0.04f);
            allSrs.Add(AddModularPart(sash, "Sash_Sprite", $"{artFolder}/{prefix}_sash.png", $"{prefix}_sash", new Vector3(-0.22f, -0.06f, 0f), new Vector3(-0.46f, 0.46f, 1f), 7, Color.white, rimCol));

            // Back Arm (ArmL)
            var armL = new GameObject("ArmL").transform;
            armL.SetParent(torso, false);
            armL.localPosition = new Vector3(0.24f, 0.28f, 0.04f);
            allSrs.Add(AddModularPart(armL, "ArmL_Sprite", $"{artFolder}/{prefix}_arm_l.png", $"{prefix}_arm_l", new Vector3(0.04f, -0.34f, 0f), new Vector3(-0.50f, 0.50f, 1f), 9, new Color(0.84f, 0.84f, 0.88f), rimCol));

            // Torso Hanfu Tunic
            allSrs.Add(AddModularPart(torso, "Torso_Sprite", $"{artFolder}/{prefix}_torso.png", $"{prefix}_torso", new Vector3(0f, 0.14f, 0f), new Vector3(0.54f, 0.54f, 1f), 13, Color.white, rimCol));

            // Head (4.5-head heroic manhwa proportion!)
            var head = new GameObject("Head").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0.02f, 0.52f, -0.02f);
            float headScale = isBoss ? 0.62f : 0.58f;
            allSrs.Add(AddModularPart(head, "Head_Sprite", $"{artFolder}/{prefix}_head.png", $"{prefix}_head", new Vector3(-0.04f, 0.24f, 0f), new Vector3(headScale, headScale, 1f), 15, Color.white, rimCol));

            // Sword Arm (ArmR) + Modular Weapon Pivot!
            var armR = new GameObject("ArmR").transform;
            armR.SetParent(torso, false);
            armR.localPosition = new Vector3(-0.22f, 0.28f, -0.04f);
            allSrs.Add(AddModularPart(armR, "ArmR_Sprite", $"{artFolder}/{prefix}_arm_r.png", $"{prefix}_arm_r", new Vector3(0.18f, -0.22f, 0f), new Vector3(0.54f, 0.54f, 1f), 17, Color.white, rimCol));

            var wpnPivot = new GameObject("WeaponPivot").transform;
            wpnPivot.SetParent(armR, false);
            wpnPivot.localPosition = new Vector3(0.46f, -0.24f, -0.02f);
            float wpnScale = isBoss ? 0.68f : 0.62f;
            allSrs.Add(AddModularPart(wpnPivot, "Weapon_Sprite", $"{artFolder}/{weaponFile}.png", weaponFile, new Vector3(0f, isBoss ? 0.52f : 0.44f, 0f), new Vector3(wpnScale, wpnScale, 1f), 16, Color.white, rimCol));

            // Wire Animator + CharacterVisualRig
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            var rig = root.AddComponent<CharacterVisualRig>();
            rig.visualRoot = visualRoot.transform;
            rig.animator = anim;
            rig.litSpriteRenderers = allSrs.ToArray();
            rig.contactShadowRenderer = shadowSr;
            rig.qiAuraRingRenderer = auraSr;

            if (isBoss)
            {
                var ec = root.AddComponent<EnemyController>();
                ec.enemyName = "Village Gatekeeper Elder";
                ec.isBreakthroughBoss = true;
                ec.attackRange = 2.4f;
                ec.moveSpeed = 2.65f;
                ec.maxGuardGauge = 100f;
                ec.visualRig = rig;
            }
            else
            {
                var hc = root.AddComponent<HeroController>();
                hc.visualRig = rig;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildBanditPrefab(string prefabPath)
        {
            var root = new GameObject("Enemy_BanditScout");

            var shadowGo = new GameObject("ContactShadow");
            shadowGo.transform.SetParent(root.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(0.62f, 0.50f, 1f);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_contact_shadow.png");
            shadowSr.color = new Color(0.05f, 0.05f, 0.06f, 0.72f);
            shadowSr.sortingOrder = 1;

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.AddComponent<SpriteBillboard>();

            var spriteGo = new GameObject("BanditFrameSprite");
            spriteGo.transform.SetParent(visualRoot.transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            spriteGo.transform.localScale = Vector3.one * 1.18f;

            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Bandit/bandit_idle_0.png");
            sr.sortingOrder = 12;
            sr.sharedMaterial = CreateLitSpriteMaterial("bandit_scout", "Assets/Art/Characters/Bandit/bandit_idle_0_normal.png", new Color(0.85f, 0.42f, 0.34f, 0.28f));

            var rig = root.AddComponent<CharacterVisualRig>();
            rig.visualRoot = visualRoot.transform;
            rig.litSpriteRenderers = new[] { sr };
            rig.contactShadowRenderer = shadowSr;
            rig.useFrameByFrameSprites = true;
            rig.frameTargetRenderer = sr;
            rig.idleFrames = LoadSprites("Assets/Art/Characters/Bandit/bandit_idle_", 4);
            rig.runFrames = LoadSprites("Assets/Art/Characters/Bandit/bandit_run_", 4);
            rig.attackFrames = LoadSprites("Assets/Art/Characters/Bandit/bandit_atk_", 2);
            rig.hitFrames = LoadSprites("Assets/Art/Characters/Bandit/bandit_hit_", 1);

            var ec = root.AddComponent<EnemyController>();
            ec.enemyName = "Quiet Village Bandit Scout";
            ec.isBreakthroughBoss = false;
            ec.visualRig = rig;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Sprite[] LoadSprites(string prefixPath, int count)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < count; i++)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{prefixPath}{i}.png");
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static void BuildQuietVillageScene(CultivationDatabaseSO db, Material matStone, Material matWood, Material matVfxInk,
            GameObject heroPrefab, GameObject banditPrefab, GameObject bossPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Atmospheric Misty Murim Lighting & Fog
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.30f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.18f, 0.22f, 0.27f);
            RenderSettings.fogDensity = 0.022f;

            // Fixed Angled 2.5D Camera (M1 Section 3: Pos (0, 11, -13), Rot (38, 0, 0), FOV 26 + slight Z-offset for upper 48% portrait viewport)
            var camRig = new GameObject("CameraRig");
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRig.transform, false);
            camGo.transform.position = new Vector3(0f, 11f, -15.2f);
            camGo.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 26f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.14f, 0.18f);
            camGo.AddComponent<AudioListener>();

            // Cool Twilight Moonlight Directional Light
            var dirLightGo = new GameObject("Directional Light (Twilight Moon)");
            dirLightGo.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.76f, 0.84f, 0.94f);
            dirLight.intensity = 1.05f;
            dirLight.shadows = LightShadows.Soft;

            // === 3D QUIET VILLAGE COURTYARD ARENA ===
            var arenaRoot = new GameObject("Arena_QuietVillage").transform;

            // Main Flagstone Floor Slab (marked static for mobile batching & baked GI budget)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Courtyard_FlagstoneFloor";
            floor.transform.SetParent(arenaRoot, false);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(14f, 0.5f, 9f);
            floor.GetComponent<Renderer>().sharedMaterial = matStone;
            GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);

            // Stone Perimeter Curbs & Weathered Cedar Courtyard Pillars
            CreateBox(arenaRoot, "Curb_Back", new Vector3(0f, 0.12f, 4.6f), new Vector3(14.6f, 0.45f, 0.6f), matStone);
            CreateBox(arenaRoot, "Curb_Left", new Vector3(-7.1f, 0.12f, 0f), new Vector3(0.6f, 0.45f, 9.4f), matStone);
            CreateBox(arenaRoot, "Curb_Right", new Vector3(7.1f, 0.12f, 0f), new Vector3(0.6f, 0.45f, 9.4f), matStone);

            CreateBox(arenaRoot, "ArchPillar_L", new Vector3(-4.6f, 1.8f, 4.4f), new Vector3(0.42f, 3.6f, 0.42f), matWood);
            CreateBox(arenaRoot, "ArchPillar_R", new Vector3(4.6f, 1.8f, 4.4f), new Vector3(0.42f, 3.6f, 0.42f), matWood);
            CreateBox(arenaRoot, "ArchBeam_Top", new Vector3(0f, 3.55f, 4.4f), new Vector3(10.2f, 0.36f, 0.52f), matWood);

            // Sumi-e Misty Mountain Panorama Backdrop
            var bgGo = new GameObject("Backdrop_MistyMountains");
            bgGo.transform.SetParent(arenaRoot, false);
            bgGo.transform.position = new Vector3(0f, 5.2f, 12.5f);
            bgGo.transform.localScale = new Vector3(2.45f, 2.25f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Arena/bg_quiet_village_mountains.png");
            bgSr.sortingOrder = -20;

            // 2.5D Stylized Arena Props (Pines, Courtyard Banners, Glowing Stone Lanterns + URP Point Lights!)
            var lanternLights = new List<Light>();
            var mistCards = new List<Transform>();

            Vector3[] pinePositions = { new Vector3(-6.4f, 0f, 4.8f), new Vector3(6.4f, 0f, 4.8f), new Vector3(-7.8f, 0f, 1.2f), new Vector3(7.8f, 0f, 1.2f) };
            foreach (var p in pinePositions)
                SpawnArenaProp(arenaRoot, "Prop_PineTree", "Assets/Art/Arena/prop_pine_tree.png", "prop_pine", p, 1.45f, -5);

            SpawnArenaProp(arenaRoot, "Prop_Banner_L", "Assets/Art/Arena/prop_courtyard_banner.png", "prop_banner", new Vector3(-3.3f, 0f, 4.2f), 0.92f, -3);
            SpawnArenaProp(arenaRoot, "Prop_Banner_R", "Assets/Art/Arena/prop_courtyard_banner.png", "prop_banner", new Vector3(3.3f, 0f, 4.2f), 0.92f, -3);

            Vector3[] lanternPositions = {
                new Vector3(-5.0f, 0f, 3.3f), new Vector3(5.0f, 0f, 3.3f),
                new Vector3(-5.2f, 0f, -2.6f), new Vector3(5.2f, 0f, -2.6f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                SpawnArenaProp(arenaRoot, $"Prop_StoneLantern_{i}", "Assets/Art/Arena/prop_stone_lantern.png", "prop_lantern", lanternPositions[i], 0.85f, i < 2 ? -2 : 22);
                var lGo = new GameObject($"LanternPointLight_{i}");
                lGo.transform.SetParent(arenaRoot, false);
                lGo.transform.position = lanternPositions[i] + new Vector3(0f, 1.95f, -0.35f);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.72f, 0.34f); // Warm paper lantern amber!
                pt.intensity = 4.2f;
                pt.range = 8.5f;
                lanternLights.Add(pt);
            }

            // Drifting Valley Mist Cards
            Vector3[] mistPos = { new Vector3(-3.2f, 0.9f, 5.2f), new Vector3(3.4f, 1.2f, 6.2f), new Vector3(0f, 0.6f, 4.9f) };
            for (int i = 0; i < mistPos.Length; i++)
            {
                var mGo = new GameObject($"ValleyMist_{i}");
                mGo.transform.SetParent(arenaRoot, false);
                mGo.transform.position = mistPos[i];
                mGo.transform.localScale = new Vector3(3.6f, 1.5f, 1f);
                var msr = mGo.AddComponent<SpriteRenderer>();
                msr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_mist_wisp.png");
                msr.color = new Color(0.76f, 0.82f, 0.86f, 0.35f);
                msr.sortingOrder = -8;
                mistCards.Add(mGo.transform);
            }

            var atmo = arenaRoot.gameObject.AddComponent<LanternFlickerAndMist>();
            atmo.lanternLights = lanternLights.ToArray();
            atmo.mistCards = mistCards.ToArray();

            // === CORE GAMEPLAY MANAGERS ===
            var managersGo = new GameObject("MurimRise_Managers");
            var saveService = managersGo.AddComponent<LocalSaveService>();
            var cultivation = managersGo.AddComponent<CultivationManager>();
            cultivation.database = db;
            cultivation.saveService = saveService;

            var encounter = managersGo.AddComponent<ArenaEncounterManager>();
            encounter.cultivation = cultivation;
            encounter.banditPrefab = banditPrefab;
            encounter.gatekeeperBossPrefab = bossPrefab;

            // World-Space Canvas for Color-Coded Floating Combat Numbers
            var worldCanvasGo = new GameObject("WorldCombatTextCanvas");
            var worldCanvas = worldCanvasGo.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.worldCamera = cam;
            worldCanvas.sortingOrder = 50;

            var vfxMgr = managersGo.AddComponent<MurimVfxAndAudioManager>();
            vfxMgr.inkWashVfxMaterial = matVfxInk;
            vfxMgr.slashArcSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_ink_slash.png");
            vfxMgr.parrySparkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_parry_spark.png");
            vfxMgr.qiLotusSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_qi_lotus.png");
            vfxMgr.telegraphCircleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_telegraph_circle.png");
            vfxMgr.sfxSwordSlash = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_sword_slash.wav");
            vfxMgr.sfxHitImpact = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_hit_impact.wav");
            vfxMgr.sfxPerfectParry = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_perfect_parry.wav");
            vfxMgr.sfxDashWhoosh = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_dash_whoosh.wav");
            vfxMgr.sfxQiRefine = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_qi_refine.wav");
            vfxMgr.sfxBreakthroughGong = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_breakthrough_gong.wav");
            vfxMgr.sfxTelegraphWarn = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_telegraph_warn.wav");
            vfxMgr.worldUiCanvas = worldCanvas;

            // Instantiate Hero in Quiet Village Courtyard
            var heroInstance = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
            heroInstance.transform.position = new Vector3(-1.4f, 0f, 0f);
            var heroCtrl = heroInstance.GetComponent<HeroController>();
            heroCtrl.cultivation = cultivation;
            heroCtrl.encounterManager = encounter;
            encounter.hero = heroCtrl;

            // === PORTRAIT MOBILE HUD (SECTION 10 ANATOMY) ===
            BuildPortraitMobileHud(cultivation, heroCtrl, encounter);

            // EventSystem using New Input System UI Module (Unity 6.6 template default!)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        }

        private static void SpawnArenaProp(Transform parent, string name, string spritePath, string matKey, Vector3 groundPos, float scale, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            float halfH = sp != null ? (sp.bounds.size.y * 0.5f * scale) : 1.2f;
            go.transform.position = groundPos + new Vector3(0f, halfH, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortOrder;
            sr.sharedMaterial = CreateLitSpriteMaterial(matKey, spritePath.Replace(".png", "_normal.png"), new Color(0.85f, 0.65f, 0.36f, 0.25f));
        }

        // === PORTRAIT MOBILE UI BUILDER (1080x2340 Safe Area, Weathered Ink & Bronze Theme — M1 Section 1 & 3) ===
        private static void BuildPortraitMobileHud(CultivationManager cultivation, HeroController hero, ArenaEncounterManager encounter)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color inkPanel = new Color(0.11f, 0.105f, 0.10f, 0.90f);
            Color bronzeTrim = new Color(0.68f, 0.52f, 0.30f, 1f);
            Color parchmentTxt = new Color(0.93f, 0.89f, 0.81f, 1f);
            Color goldTxt = new Color(0.95f, 0.80f, 0.44f, 1f);
            Color jadeFill = new Color(0.28f, 0.78f, 0.64f, 1f);
            Color crimsonFill = new Color(0.78f, 0.18f, 0.22f, 1f);

            var canvasGo = new GameObject("PortraitHUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot");
            var safeRt = safeGo.AddComponent<RectTransform>();
            safeRt.SetParent(canvasGo.transform, false);
            safeRt.anchorMin = Vector2.zero; safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero; safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            var hud = canvasGo.AddComponent<PortraitHudController>();
            hud.cultivation = cultivation;
            hud.hero = hero;
            hud.encounter = encounter;

            // 1. TOP STATUS BAR (10%: y 0.90 -> 1.00)
            var topBar = CreatePanel(safeRt, "TopStatusBar", new Vector2(0f, 0.90f), new Vector2(1f, 1f), inkPanel, bronzeTrim);
            // High-Res 2D Manhwa Hero Bust Portrait
            var portBg = CreatePanel(topBar, "HeroPortraitFrame", new Vector2(0.02f, 0.08f), new Vector2(0.18f, 0.92f), new Color(0.08f, 0.08f, 0.09f), bronzeTrim);
            var portImg = CreateUiImage(portBg, "HeroPortraitImg", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_hero_quiet_village.png"));
            portImg.preserveAspect = true;
            // VIP Badge
            var vipBadge = CreatePanel(portBg, "VipBadge", new Vector2(0f, 0f), new Vector2(1f, 0.28f), new Color(0.55f, 0.40f, 0.18f, 0.95f), Color.clear);
            hud.vipBadgeText = CreateText(vipBadge, "VipText", "VIP 0", font, 22, goldTxt, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Realm, Standing, CP & Hero HP Bar
            var infoArea = CreateRect(topBar, "InfoArea", new Vector2(0.20f, 0.08f), new Vector2(0.68f, 0.92f));
            hud.realmTitleText = CreateText(CreateRect(infoArea, "RealmRow", new Vector2(0f, 0.62f), new Vector2(1f, 1f)), "RealmTitle", "Body Tempering • Early", font, 30, goldTxt, TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.standingText = CreateText(CreateRect(infoArea, "StandRow", new Vector2(0f, 0.34f), new Vector2(0.55f, 0.64f)), "Standing", "Village rookie", font, 22, parchmentTxt, TextAnchor.MiddleLeft, FontStyle.Normal);
            hud.cpText = CreateText(CreateRect(infoArea, "CpRow", new Vector2(0.55f, 0.34f), new Vector2(1f, 0.64f)), "CP", "CP 1.2K", font, 24, new Color(0.98f, 0.72f, 0.36f), TextAnchor.MiddleRight, FontStyle.Bold);
            var hpBg = CreatePanel(infoArea, "HeroHpBg", new Vector2(0f, 0.06f), new Vector2(1f, 0.28f), new Color(0.16f, 0.08f, 0.08f), bronzeTrim);
            hud.heroHpFill = CreateFillBar(hpBg, "HeroHpFill", crimsonFill);

            // Wallet (Silver & Jade)
            var wallet = CreateRect(topBar, "WalletArea", new Vector2(0.70f, 0.10f), new Vector2(0.98f, 0.90f));
            hud.silverText = CreateText(CreateRect(wallet, "SilverRow", new Vector2(0f, 0.50f), new Vector2(1f, 1f)), "Silver", "1.8K", font, 26, parchmentTxt, TextAnchor.MiddleRight, FontStyle.Bold);
            CreateText(CreateRect(wallet, "SilverLbl", new Vector2(0f, 0.50f), new Vector2(0.45f, 1f)), "AgLbl", "SILVER", font, 19, new Color(0.72f, 0.72f, 0.70f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.jadeText = CreateText(CreateRect(wallet, "JadeRow", new Vector2(0f, 0f), new Vector2(1f, 0.50f)), "Jade", "320", font, 26, new Color(0.45f, 0.92f, 0.78f), TextAnchor.MiddleRight, FontStyle.Bold);
            CreateText(CreateRect(wallet, "JadeLbl", new Vector2(0f, 0f), new Vector2(0.45f, 0.50f)), "JdLbl", "JADE", font, 19, new Color(0.45f, 0.92f, 0.78f), TextAnchor.MiddleLeft, FontStyle.Bold);

            // 2. OVERLAY RIBBON: TRUCE METER + TRIAL BOSS BAR (top of 48% viewport)
            var truceBar = CreatePanel(safeRt, "TruceRibbon", new Vector2(0.08f, 0.858f), new Vector2(0.92f, 0.892f), new Color(0.08f, 0.09f, 0.10f, 0.78f), bronzeTrim);
            hud.truceRibbonText = CreateText(truceBar, "TruceText", "QUIET VILLAGE • TRUCE: UNEASY PEACE", font, 22, parchmentTxt, TextAnchor.MiddleCenter, FontStyle.Bold);

            var bossHud = CreatePanel(safeRt, "BossTrialHudPanel", new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.852f), new Color(0.14f, 0.07f, 0.08f, 0.90f), new Color(0.88f, 0.34f, 0.28f));
            var bossPort = CreateUiImage(CreateRect(bossHud, "BossPortRect", new Vector2(0.015f, 0.08f), new Vector2(0.16f, 0.92f)), "BossPortImg", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_boss_gatekeeper.png"));
            bossPort.preserveAspect = true;
            hud.bossNameText = CreateText(CreateRect(bossHud, "BossNameR", new Vector2(0.18f, 0.58f), new Vector2(0.80f, 0.96f)), "BossName", "Village Gatekeeper Elder", font, 26, new Color(1f, 0.82f, 0.56f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.trialTimerText = CreateText(CreateRect(bossHud, "BossTimerR", new Vector2(0.80f, 0.58f), new Vector2(0.98f, 0.96f)), "BossTimer", "90s", font, 26, goldTxt, TextAnchor.MiddleRight, FontStyle.Bold);
            var bHpBg = CreatePanel(bossHud, "BossHpBg", new Vector2(0.18f, 0.30f), new Vector2(0.98f, 0.54f), new Color(0.10f, 0.04f, 0.04f), Color.clear);
            hud.bossHpFill = CreateFillBar(bHpBg, "BossHpFill", new Color(0.86f, 0.20f, 0.22f));
            var bGuardBg = CreatePanel(bossHud, "BossGuardBg", new Vector2(0.18f, 0.10f), new Vector2(0.98f, 0.24f), new Color(0.10f, 0.09f, 0.05f), Color.clear);
            hud.bossGuardFill = CreateFillBar(bGuardBg, "BossGuardFill", new Color(0.94f, 0.72f, 0.24f));
            hud.bossHudPanel = bossHud.gameObject;
            bossHud.gameObject.SetActive(false);

            // 3. 2.5D LIVE VIEWPORT TOUCH ZONE (48%: y 0.42 -> 0.90) + FLOATING JOYSTICK!
            var joyZone = CreateRect(safeRt, "ViewportFloatingJoystickZone", new Vector2(0f, 0.42f), new Vector2(1f, 0.895f));
            var zoneImg = joyZone.gameObject.AddComponent<Image>();
            zoneImg.color = new Color(0f, 0f, 0f, 0f); // Transparent raycast target across full 2.5D arena!

            var joyBaseGo = new GameObject("FloatingJoystickBase");
            var joyBaseRt = joyBaseGo.AddComponent<RectTransform>();
            joyBaseRt.SetParent(joyZone, false);
            joyBaseRt.sizeDelta = new Vector2(220f, 220f);
            var joyBaseImg = joyBaseGo.AddComponent<Image>();
            joyBaseImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_joystick_base.png");
            joyBaseImg.raycastTarget = false;

            var joyKnobGo = new GameObject("FloatingJoystickKnob");
            var joyKnobRt = joyKnobGo.AddComponent<RectTransform>();
            joyKnobRt.SetParent(joyBaseRt, false);
            joyKnobRt.sizeDelta = new Vector2(92f, 92f);
            var joyKnobImg = joyKnobGo.AddComponent<Image>();
            joyKnobImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_joystick_knob.png");
            joyKnobImg.raycastTarget = false;

            var joyCtrl = joyZone.gameObject.AddComponent<FloatingJoystickUI>();
            joyCtrl.hero = hero;
            joyCtrl.joystickBase = joyBaseRt;
            joyCtrl.joystickKnob = joyKnobRt;

            // 4. COMBAT & CONTROL STRIP (12%: y 0.30 -> 0.42)
            var combatBar = CreatePanel(safeRt, "CombatControlStrip", new Vector2(0f, 0.30f), new Vector2(1f, 0.42f), inkPanel, bronzeTrim);

            // 3 Active Skill Buttons
            (hud.btnSkillSlash, hud.imgSlashCooldown) = CreateSkillButton(combatBar, "Skill_Slash", new Vector2(0.025f, 0.12f), new Vector2(0.185f, 0.88f), "Assets/Art/UI/icon_skill_slash.png", "SLASH [1]", font);
            (hud.btnSkillDash, hud.imgDashCooldown) = CreateSkillButton(combatBar, "Skill_Dash", new Vector2(0.20f, 0.12f), new Vector2(0.36f, 0.88f), "Assets/Art/UI/icon_skill_dash.png", "DASH [3]", font);
            (hud.btnSkillParry, hud.imgParryCooldown) = CreateSkillButton(combatBar, "Skill_Parry", new Vector2(0.375f, 0.12f), new Vector2(0.535f, 0.88f), "Assets/Art/UI/icon_skill_parry.png", "PARRY [4]", font);

            // Glowing Refine / Breakthrough Seal Button
            var refineRt = CreatePanel(combatBar, "Btn_RefineBreakthrough", new Vector2(0.555f, 0.08f), new Vector2(0.755f, 0.92f), new Color(0.22f, 0.18f, 0.12f), goldTxt);
            hud.imgRefineGlow = refineRt.GetComponent<Image>();
            var refineIcon = CreateUiImage(CreateRect(refineRt, "SealIcon", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f)), "SealImg", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_refine_seal.png"));
            refineIcon.color = new Color(1f, 1f, 1f, 0.42f);
            refineIcon.preserveAspect = true;
            hud.btnRefineOrBreakthrough = refineRt.gameObject.AddComponent<Button>();
            hud.txtRefineLabel = CreateText(refineRt, "RefineLbl", "REFINE", font, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Independent Hybrid Toggles (Auto-Move, Auto-Skill, 1x/2x/3x Speed)
            (hud.btnAutoMove, hud.imgAutoMoveBg, hud.txtAutoMove) = CreateTogglePill(combatBar, "Toggle_AutoMove", new Vector2(0.775f, 0.67f), new Vector2(0.98f, 0.93f), "AUTO MOVE: ON", font);
            (hud.btnAutoSkill, hud.imgAutoSkillBg, hud.txtAutoSkill) = CreateTogglePill(combatBar, "Toggle_AutoSkill", new Vector2(0.775f, 0.37f), new Vector2(0.98f, 0.63f), "AUTO SKILL: ON", font);
            (hud.btnSpeed, _, hud.txtSpeed) = CreateTogglePill(combatBar, "Toggle_Speed", new Vector2(0.775f, 0.07f), new Vector2(0.98f, 0.33f), "1x SPD", font);

            // 5. QUICK-ACTION & CHAT BAR (18%: y 0.12 -> 0.30)
            var quickBar = CreatePanel(safeRt, "QuickActionAndChatBar", new Vector2(0f, 0.12f), new Vector2(1f, 0.30f), new Color(0.09f, 0.085f, 0.08f, 0.92f), bronzeTrim);
            hud.txtQiPerSec = CreateText(CreateRect(quickBar, "QiRateR", new Vector2(0.03f, 0.74f), new Vector2(0.50f, 0.96f)), "QiRate", "Qi/sec: +2/s", font, 24, new Color(0.55f, 0.94f, 0.80f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.txtDantianProgress = CreateText(CreateRect(quickBar, "DantianLblR", new Vector2(0.50f, 0.74f), new Vector2(0.83f, 0.96f)), "DantianTxt", "Dantian: 0 / 100", font, 22, goldTxt, TextAnchor.MiddleRight, FontStyle.Bold);
            (hud.btnSimOffline4h, _, _) = CreateTogglePill(quickBar, "Btn_SimOffline4h", new Vector2(0.845f, 0.74f), new Vector2(0.97f, 0.95f), "+4H", font);
            var dantBg = CreatePanel(quickBar, "DantianBarBg", new Vector2(0.03f, 0.56f), new Vector2(0.97f, 0.72f), new Color(0.14f, 0.14f, 0.13f), bronzeTrim);
            hud.imgDantianFill = CreateFillBar(dantBg, "DantianFill", jadeFill);

            // Calming Pill Quick-Skip Button (visible only during Meridian Recovery!)
            (hud.btnCalmingPill, _, hud.txtCalmingPill) = CreateTogglePill(quickBar, "Btn_CalmingPill", new Vector2(0.56f, 0.08f), new Vector2(0.97f, 0.36f), "USE CALMING PILL (3)", font);
            hud.btnCalmingPill.gameObject.SetActive(false);

            // Compact 2-Line Murim Combat & Investigation Log
            var logBox = CreatePanel(quickBar, "ChatLogBox", new Vector2(0.03f, 0.07f), new Vector2(0.97f, 0.50f), new Color(0.06f, 0.06f, 0.06f, 0.75f), new Color(0.32f, 0.26f, 0.18f));
            hud.txtCombatLog = CreateText(CreateRect(logBox, "LogPad", new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.94f)), "LogTxt", "", font, 21, parchmentTxt, TextAnchor.UpperLeft, FontStyle.Normal);

            // M1 OFFLINE CLAIM SCROLL MODAL (Section 4D & Acceptance Check #2)
            var offlineModal = CreatePanel(safeRt, "OfflineClaimScrollModal", new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.74f), new Color(0.10f, 0.095f, 0.09f, 0.97f), goldTxt);
            hud.txtOfflineSummary = CreateText(CreateRect(offlineModal, "OfflineSummaryPad", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.92f)), "OfflineSummaryTxt", "OFFLINE CULTIVATION SCROLL", font, 26, parchmentTxt, TextAnchor.MiddleCenter, FontStyle.Bold);
            (hud.btnClaimOfflineScroll, _, _) = CreateTogglePill(offlineModal, "Btn_ClaimOffline", new Vector2(0.20f, 0.06f), new Vector2(0.80f, 0.20f), "CLAIM OFFLINE QI", font);
            hud.offlineScrollPanel = offlineModal.gameObject;
            offlineModal.gameObject.SetActive(false);

            // 6. BOTTOM FIVE-TAB NAVIGATION BAR (12%: y 0.00 -> 0.12)
            var navBar = CreatePanel(safeRt, "BottomNavBar", new Vector2(0f, 0f), new Vector2(1f, 0.12f), new Color(0.08f, 0.075f, 0.07f, 0.98f), bronzeTrim);
            string[] tabs = { "CHARACTER", "PAVILION", "ARENA", "ORG", "WORLD" };
            hud.navTabButtons = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                bool isArena = (i == 2);
                float x0 = i * 0.20f + 0.008f;
                float x1 = (i + 1) * 0.20f - 0.008f;
                var tabRt = CreatePanel(navBar, $"Tab_{tabs[i]}", new Vector2(x0, 0.12f), new Vector2(x1, 0.88f),
                    isArena ? new Color(0.45f, 0.34f, 0.17f, 0.96f) : new Color(0.14f, 0.13f, 0.12f, 0.92f),
                    isArena ? goldTxt : new Color(0.40f, 0.32f, 0.22f));
                hud.navTabButtons[i] = tabRt.gameObject.AddComponent<Button>();
                CreateText(tabRt, "TabLbl", tabs[i], font, isArena ? 24 : 20, isArena ? Color.white : parchmentTxt, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color bg, Color border)
        {
            var rt = CreateRect(parent, name, aMin, aMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            if (border.a > 0.01f)
            {
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = border;
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return rt;
        }

        private static Image CreateUiImage(Transform parent, string name, Vector2 aMin, Vector2 aMax, Sprite sp)
        {
            var rt = CreateRect(parent, name, aMin, aMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateFillBar(Transform parent, string name, Color fillColor)
        {
            var rt = CreateRect(parent, name, Vector2.zero, Vector2.one);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = fillColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, FontStyle style)
        {
            var rt = CreateRect(parent, name, Vector2.zero, Vector2.one);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        private static (Button, Image) CreateSkillButton(Transform parent, string name, Vector2 aMin, Vector2 aMax, string iconPath, string caption, Font font)
        {
            var rt = CreatePanel(parent, name, aMin, aMax, new Color(0.16f, 0.15f, 0.14f), new Color(0.76f, 0.58f, 0.34f));
            var btn = rt.gameObject.AddComponent<Button>();
            var icon = CreateUiImage(rt, "Icon", new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.95f), AssetDatabase.LoadAssetAtPath<Sprite>(iconPath));
            icon.preserveAspect = true;

            var cdRt = CreateRect(rt, "CooldownOverlay", Vector2.zero, Vector2.one);
            var cdImg = cdRt.gameObject.AddComponent<Image>();
            cdImg.color = new Color(0.04f, 0.04f, 0.05f, 0.72f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Vertical;
            cdImg.fillOrigin = (int)Image.OriginVertical.Bottom;
            cdImg.fillAmount = 0f;
            cdImg.raycastTarget = false;

            CreateText(CreateRect(rt, "Cap", new Vector2(0f, 0f), new Vector2(1f, 0.24f)), "Lbl", caption, font, 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            return (btn, cdImg);
        }

        private static (Button, Image, Text) CreateTogglePill(Transform parent, string name, Vector2 aMin, Vector2 aMax, string label, Font font)
        {
            var rt = CreatePanel(parent, name, aMin, aMax, new Color(0.24f, 0.20f, 0.14f, 0.94f), new Color(0.72f, 0.56f, 0.34f));
            var img = rt.GetComponent<Image>();
            var btn = rt.gameObject.AddComponent<Button>();
            var txt = CreateText(rt, "Lbl", label, font, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            return (btn, img, txt);
        }
    }
}
