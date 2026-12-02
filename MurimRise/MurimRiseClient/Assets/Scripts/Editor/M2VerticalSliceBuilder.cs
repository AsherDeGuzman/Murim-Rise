using System.Collections.Generic;
using System.IO;
using MurimRise.Arena;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MurimRise.Editor
{
    public static class M2VerticalSliceBuilder
    {
        private const string M2ScenePath = "Assets/Scenes/M2_QuietVillageVerticalSlice.unity";
        private const string M1ScenePath = "Assets/Scenes/M1_QuietVillagePrototype.unity";

        [MenuItem("MurimRise/Rebuild M2 Quiet Village Vertical Slice")]
        public static void BuildAllM2AssetsAndScene()
        {
            Debug.Log("[MurimRise] === Starting M2 Quiet Village Vertical Slice Full Build ===");
            EnsureFolders();
            ConfigureAllM2Importers();

            var db = AssetDatabase.LoadAssetAtPath<CultivationDatabaseSO>("Assets/Data/CultivationDatabase.asset");
            if (db == null)
            {
                M1PrototypeSceneBuilder.BuildAllM1AssetsAndScene();
                db = AssetDatabase.LoadAssetAtPath<CultivationDatabaseSO>("Assets/Data/CultivationDatabase.asset");
            }

            var matStone  = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_ArenaStoneURP.mat");
            var matWood   = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_ArenaWoodURP.mat");
            var matVfxInk = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_InkWashVFX.mat");

            // 1. Author REAL Unity Frame-by-Frame Sprite AnimationClips & AnimatorControllers for ALL characters, mobs, bosses & NPCs!
            var ctrlHero     = BuildFrameAnimatorController("HeroFBF", "Assets/Art/Characters/HeroFrames", "hero_f", true, false);
            var ctrlScout    = BuildFrameAnimatorController("BanditScout", "Assets/Art/Characters/Bandit", "bandit", false, false);
            var ctrlKnife    = BuildFrameAnimatorController("BanditKnife", "Assets/Art/Characters/BanditKnife", "knife", false, false);
            var ctrlBruiser  = BuildFrameAnimatorController("BanditBruiser", "Assets/Art/Characters/BanditBruiser", "bruiser", false, false);
            var ctrlChief    = BuildFrameAnimatorController("BossBanditChief", "Assets/Art/Characters/BossBanditChief", "chief", false, false);
            var ctrlEnforcer = BuildFrameAnimatorController("BossCultEnforcer", "Assets/Art/Characters/BossCultEnforcer", "enforcer", false, false);

            var ctrlElder    = BuildFrameAnimatorController("NpcVillageElder", "Assets/Art/Characters/NpcVillageElder", "npc_elder", false, true);
            var ctrlOrthodox = BuildFrameAnimatorController("NpcOrthodoxEnvoy", "Assets/Art/Characters/NpcOrthodoxEnvoy", "npc_orthodox", false, true);
            var ctrlCult     = BuildFrameAnimatorController("NpcCultEmissary", "Assets/Art/Characters/NpcCultEmissary", "npc_cult", false, true);

            // 2. Build Frame-by-Frame Lit-Sprite Prefabs
            var heroPrefab     = BuildHeroFbfPrefab("Assets/Prefabs/Hero_QuietVillage_M2.prefab", ctrlHero);
            var scoutPrefab    = BuildEnemyFbfPrefab("Assets/Prefabs/Enemy_BanditScout_M2.prefab", "Quiet Village Bandit Scout", EnemyArchetype.BanditScout, "Assets/Art/Characters/Bandit/bandit_idle_0.png", ctrlScout, 1.15f, false, false, false, 2.0f, 2.5f, new Color(0.85f, 0.45f, 0.34f, 0.28f));
            var knifePrefab    = BuildEnemyFbfPrefab("Assets/Prefabs/Enemy_BanditKnifeThrower.prefab", "Shadow-Poison Knife-Thrower", EnemyArchetype.BanditKnifeThrower, "Assets/Art/Characters/BanditKnife/knife_idle_0.png", ctrlKnife, 1.12f, false, true, false, 4.7f, 2.85f, new Color(0.32f, 0.88f, 0.72f, 0.34f));
            var bruiserPrefab  = BuildEnemyFbfPrefab("Assets/Prefabs/Enemy_HighwayBruiser.prefab", "Iron-Fist Highway Bruiser", EnemyArchetype.HighwayBruiser, "Assets/Art/Characters/BanditBruiser/bruiser_idle_0.png", ctrlBruiser, 1.30f, false, false, true, 2.2f, 2.05f, new Color(0.92f, 0.62f, 0.28f, 0.32f));
            var chiefPrefab    = BuildEnemyFbfPrefab("Assets/Prefabs/Boss_BanditChief.prefab", "Quiet Village Bandit Chief", EnemyArchetype.BossBanditChief, "Assets/Art/Characters/BossBanditChief/chief_idle_0.png", ctrlChief, 1.38f, true, false, false, 2.5f, 2.65f, new Color(0.95f, 0.34f, 0.28f, 0.44f));
            var enforcerPrefab = BuildEnemyFbfPrefab("Assets/Prefabs/Boss_CultEnforcer.prefab", "Heavenly Demon Cult Enforcer", EnemyArchetype.BossCultEnforcer, "Assets/Art/Characters/BossCultEnforcer/enforcer_idle_0.png", ctrlEnforcer, 1.35f, true, false, false, 2.5f, 2.90f, new Color(0.94f, 0.16f, 0.24f, 0.50f));
            var gatekeeperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Boss_GatekeeperElder.prefab");

            var npcElderPrefab    = BuildNpcPrefab("Assets/Prefabs/Npc_VillageElder.prefab", "npc_village_elder", "Village Elder Han", "Quiet Village Mentor", "A decade ago, the Supreme Alliance Leader and Heavenly Demon clashed in Duel Valley. Look closely at our missing apothecary ledger—a hidden syndicate called Heaven Usurping poisoned both camps. Clear 3 Village Bounties and strengthen your Dantian!", "Assets/Art/Characters/NpcVillageElder/npc_elder_idle_0.png", "Assets/Art/Portraits/portrait_npc_village_elder.png", ctrlElder);
            var npcOrthodoxPrefab = BuildNpcPrefab("Assets/Prefabs/Npc_OrthodoxEnvoy.prefab", "npc_orthodox_envoy", "Envoy Seo (Jeongpa)", "Orthodox Alliance Recruiter", "To earn The Letter of Merit and enter the Orthodox Alliance: reach Third-Rate Warrior, complete 3 Quiet Village defense bounties for a Recommendation Seal, and defeat the Bandit Chief. Open the ORG tab when ready!", "Assets/Art/Characters/NpcOrthodoxEnvoy/npc_orthodox_idle_0.png", "Assets/Art/Portraits/portrait_npc_orthodox_envoy.png", ctrlOrthodox);
            var npcCultPrefab     = BuildNpcPrefab("Assets/Prefabs/Npc_CultEmissary.prefab", "npc_cult_emissary", "Emissary Baek (Ma-Gyo)", "Heavenly Demon Cult Emissary", "Strength is the only decree on Demon Mountain. Reach Third-Rate Warrior and enter The Blood Crucible: survive 60 seconds solo—or fell our Cult Enforcer—with NO healing pills allowed. Open the ORG tab to bleed for your oath!", "Assets/Art/Characters/NpcCultEmissary/npc_cult_idle_0.png", "Assets/Art/Portraits/portrait_npc_cult_emissary.png", ctrlCult);

            // 3. Build Complete M2 Vertical Slice Scene
            BuildM2Scene(db, matStone, matWood, matVfxInk, heroPrefab, scoutPrefab, knifePrefab, bruiserPrefab,
                gatekeeperPrefab, chiefPrefab, enforcerPrefab, npcElderPrefab, npcOrthodoxPrefab, npcCultPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MurimRise] === M2 Quiet Village Vertical Slice Build COMPLETE! ===");
        }

        private static void EnsureFolders()
        {
            string[] dirs = { "Assets/Animations/FrameByFrame", "Assets/Materials/Sprites", "Assets/Prefabs", "Assets/Scenes" };
            foreach (var d in dirs) if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
        }

        private static void ConfigureAllM2Importers()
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
                    if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                }
                else if (path.Contains("tex_arena_stone") || path.Contains("tex_wood"))
                {
                    if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; dirty = true; }
                }
                else
                {
                    if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    float ppu = path.Contains("/Characters/") ? 180f : (path.Contains("/Arena/prop_") ? 140f : 100f);
                    if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.1f) { ti.spritePixelsPerUnit = ppu; dirty = true; }
                }
                if (dirty) ti.SaveAndReimport();
            }
        }

        // --- Genuine Unity Frame-by-Frame Sprite AnimationClip Builder ---
        private static AnimationClip BuildSpriteFrameClip(string outPath, string spriteDir, string prefix, string stateKey, int maxFrames, float fps, bool loop)
        {
            var frames = new List<Sprite>();
            for (int i = 0; i < maxFrames; i++)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/{prefix}_{stateKey}_{i}.png");
                if (sp != null) frames.Add(sp);
            }
            if (frames.Count == 0)
            {
                var fb = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteDir}/{prefix}_idle_0.png");
                if (fb != null) frames.Add(fb);
            }

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, outPath); }
            else clip.ClearCurves();

            clip.frameRate = fps;
            var binding = EditorCurveBinding.PPtrCurve("VisualRoot/FrameSprite", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Count + (loop ? 1 : 0)];
            for (int i = 0; i < frames.Count; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            }
            if (loop && frames.Count > 0)
            {
                keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / fps, value = frames[0] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildFrameAnimatorController(string id, string spriteDir, string prefix, bool isHeroFullKit, bool idleOnlyNpc)
        {
            string dir = $"Assets/Animations/FrameByFrame/{id}";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            string ctrlPath = $"{dir}/{id}.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;

            var cIdle = BuildSpriteFrameClip($"{dir}/Anim_{id}_Idle.anim", spriteDir, prefix, "idle", 4, idleOnlyNpc ? 4f : 6f, true);
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle; sm.defaultState = sIdle;

            if (!idleOnlyNpc)
            {
                var cRun = BuildSpriteFrameClip($"{dir}/Anim_{id}_Run.anim", spriteDir, prefix, "run", 4, 10f, true);
                var cAtk = BuildSpriteFrameClip($"{dir}/Anim_{id}_Attack.anim", spriteDir, prefix, "atk", 4, 10f, false);
                var cHit = BuildSpriteFrameClip($"{dir}/Anim_{id}_Hit.anim", spriteDir, prefix, "hit", 2, 8f, false);

                var sRun = sm.AddState("Run"); sRun.motion = cRun;
                var sAtk = sm.AddState("Attack"); sAtk.motion = cAtk;
                var sHit = sm.AddState("Hit"); sHit.motion = cHit;
                AddReturnToIdle(sAtk, sIdle);
                AddReturnToIdle(sHit, sIdle);

                if (isHeroFullKit)
                {
                    var cSkill = BuildSpriteFrameClip($"{dir}/Anim_{id}_SkillSlash.anim", spriteDir, prefix, "skill", 4, 11f, false);
                    var cDash  = BuildSpriteFrameClip($"{dir}/Anim_{id}_Dash.anim", spriteDir, prefix, "dash", 4, 14f, false);
                    var cParry = BuildSpriteFrameClip($"{dir}/Anim_{id}_Parry.anim", spriteDir, prefix, "parry", 4, 12f, false);
                    var cMed   = BuildSpriteFrameClip($"{dir}/Anim_{id}_Meditate.anim", spriteDir, prefix, "meditate", 4, 5f, true);

                    var sSkill = sm.AddState("SkillSlash"); sSkill.motion = cSkill;
                    var sDash  = sm.AddState("Dash"); sDash.motion = cDash;
                    var sParry = sm.AddState("Parry"); sParry.motion = cParry;
                    var sMed   = sm.AddState("Meditate"); sMed.motion = cMed;
                    AddReturnToIdle(sSkill, sIdle);
                    AddReturnToIdle(sDash, sIdle);
                    AddReturnToIdle(sParry, sIdle);
                }
            }

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void AddReturnToIdle(AnimatorState from, AnimatorState idle)
        {
            var tr = from.AddTransition(idle);
            tr.hasExitTime = true;
            tr.exitTime = 0.96f;
            tr.duration = 0.04f;
        }

        private static Material CreateLitSpriteMat(string key, string normalPath, Color rimCol)
        {
            string path = $"Assets/Materials/Sprites/Mat_Lit_{key}.mat";
            var shader = Shader.Find("MurimRise/URP_3D_LitSprite");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (n != null) mat.SetTexture("_BumpMap", n);
            mat.SetFloat("_BumpScale", 1.25f);
            mat.SetColor("_RimColor", rimCol);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildHeroFbfPrefab(string prefabPath, AnimatorController ctrl)
        {
            var root = new GameObject("Hero_QuietVillage_M2");
            var shadowSr = AddShadow(root.transform, 0.72f);
            var auraSr = AddQiAura(root.transform, 0.52f, new Color(0.45f, 0.90f, 0.78f, 0.72f), false);

            var vr = new GameObject("VisualRoot");
            vr.transform.SetParent(root.transform, false);

            var fs = new GameObject("FrameSprite");
            fs.transform.SetParent(vr.transform, false);
            fs.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            fs.transform.localScale = Vector3.one * 1.22f;

            var sr = fs.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/HeroFrames/hero_f_idle_0.png");
            sr.sortingOrder = 15;
            sr.sharedMaterial = CreateLitSpriteMat("hero_fbf", "Assets/Art/Characters/HeroFrames/hero_f_idle_0_normal.png", new Color(0.88f, 0.74f, 0.48f, 0.35f));

            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            var rig = root.AddComponent<CharacterVisualRig>();
            rig.visualRoot = vr.transform;
            rig.animator = anim;
            rig.litSpriteRenderers = new[] { sr };
            rig.contactShadowRenderer = shadowSr;
            rig.qiAuraRingRenderer = auraSr;

            var hc = root.AddComponent<HeroController>();
            hc.visualRig = rig;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildEnemyFbfPrefab(string prefabPath, string displayName, EnemyArchetype arch, string idleSpritePath,
            AnimatorController ctrl, float scale, bool isBoss, bool isRanged, bool usesSlam, float atkRange, float moveSpd, Color rimCol)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var shadowSr = AddShadow(root.transform, 0.68f * scale);
            SpriteRenderer auraSr = isBoss ? AddQiAura(root.transform, 0.54f * scale, new Color(0.95f, 0.28f, 0.26f, 0.65f), true) : null;

            var vr = new GameObject("VisualRoot");
            vr.transform.SetParent(root.transform, false);

            var fs = new GameObject("FrameSprite");
            fs.transform.SetParent(vr.transform, false);
            fs.transform.localPosition = new Vector3(0f, 1.05f * scale, 0f);
            fs.transform.localScale = Vector3.one * scale;

            var sr = fs.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(idleSpritePath);
            sr.sortingOrder = isBoss ? 14 : 12;
            sr.sharedMaterial = CreateLitSpriteMat(arch.ToString(), idleSpritePath.Replace(".png", "_normal.png"), rimCol);

            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            var rig = root.AddComponent<CharacterVisualRig>();
            rig.visualRoot = vr.transform;
            rig.animator = anim;
            rig.litSpriteRenderers = new[] { sr };
            rig.contactShadowRenderer = shadowSr;
            rig.qiAuraRingRenderer = auraSr;

            var ec = root.AddComponent<EnemyController>();
            ec.enemyName = displayName;
            ec.archetype = arch;
            ec.isBreakthroughBoss = isBoss;
            ec.isRangedThrower = isRanged;
            ec.usesMiniTelegraphSlam = usesSlam;
            ec.attackRange = atkRange;
            ec.moveSpeed = moveSpd;
            ec.visualRig = rig;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildNpcPrefab(string prefabPath, string id, string npcName, string role, string dialogue,
            string idleSpritePath, string portraitPath, AnimatorController ctrl)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var shadowSr = AddShadow(root.transform, 0.62f);

            var vr = new GameObject("VisualRoot");
            vr.transform.SetParent(root.transform, false);
            var fs = new GameObject("FrameSprite");
            fs.transform.SetParent(vr.transform, false);
            fs.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            fs.transform.localScale = Vector3.one * 1.08f;

            var sr = fs.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(idleSpritePath);
            sr.sortingOrder = 4;
            sr.sharedMaterial = CreateLitSpriteMat(id, idleSpritePath.Replace(".png", "_normal.png"), new Color(0.85f, 0.78f, 0.56f, 0.30f));

            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            var rig = root.AddComponent<CharacterVisualRig>();
            rig.visualRoot = vr.transform;
            rig.animator = anim;
            rig.litSpriteRenderers = new[] { sr };
            rig.contactShadowRenderer = shadowSr;

            var npc = root.AddComponent<QuietVillageNpc>();
            npc.npcId = id;
            npc.npcName = npcName;
            npc.npcRoleTitle = role;
            npc.dialogueLine = dialogue;
            npc.portraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            npc.visualRig = rig;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static SpriteRenderer AddShadow(Transform parent, float sc)
        {
            var go = new GameObject("ContactShadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(sc, sc * 0.82f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_contact_shadow.png");
            sr.color = new Color(0.05f, 0.05f, 0.06f, 0.72f);
            sr.sortingOrder = 1;
            return sr;
        }

        private static SpriteRenderer AddQiAura(Transform parent, float sc, Color col, bool active)
        {
            var go = new GameObject("QiAuraRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * sc;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_qi_lotus.png");
            sr.color = col;
            sr.sortingOrder = 2;
            go.SetActive(active);
            return sr;
        }

        // === COMPLETE M2 QUIET VILLAGE VERTICAL SLICE SCENE ===
        private static void BuildM2Scene(CultivationDatabaseSO db, Material matStone, Material matWood, Material matVfxInk,
            GameObject heroPrefab, GameObject scoutPrefab, GameObject knifePrefab, GameObject bruiserPrefab,
            GameObject gatekeeperPrefab, GameObject chiefPrefab, GameObject enforcerPrefab,
            GameObject npcElderPrefab, GameObject npcOrthodoxPrefab, GameObject npcCultPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.30f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.18f, 0.22f, 0.27f);
            RenderSettings.fogDensity = 0.021f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 7.6f, -13.2f);
            camGo.transform.rotation = Quaternion.Euler(27f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.14f, 0.18f);
            camGo.AddComponent<AudioListener>();

            var dirLightGo = new GameObject("Directional Light (Twilight Moon)");
            dirLightGo.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.78f, 0.85f, 0.95f);
            dirLight.intensity = 1.05f;
            dirLight.shadows = LightShadows.Soft;

            // 3D Lit Quiet Village Courtyard Arena
            var arenaRoot = new GameObject("Arena_QuietVillage").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Courtyard_FlagstoneFloor";
            floor.transform.SetParent(arenaRoot, false);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(14f, 0.5f, 9f);
            floor.GetComponent<Renderer>().sharedMaterial = matStone;

            CreateBox(arenaRoot, "Curb_Back", new Vector3(0f, 0.12f, 4.6f), new Vector3(14.6f, 0.45f, 0.6f), matStone);
            CreateBox(arenaRoot, "Curb_Left", new Vector3(-7.1f, 0.12f, 0f), new Vector3(0.6f, 0.45f, 9.4f), matStone);
            CreateBox(arenaRoot, "Curb_Right", new Vector3(7.1f, 0.12f, 0f), new Vector3(0.6f, 0.45f, 9.4f), matStone);
            CreateBox(arenaRoot, "ArchPillar_L", new Vector3(-4.6f, 1.8f, 4.4f), new Vector3(0.42f, 3.6f, 0.42f), matWood);
            CreateBox(arenaRoot, "ArchPillar_R", new Vector3(4.6f, 1.8f, 4.4f), new Vector3(0.42f, 3.6f, 0.42f), matWood);
            CreateBox(arenaRoot, "ArchBeam_Top", new Vector3(0f, 3.55f, 4.4f), new Vector3(10.2f, 0.36f, 0.52f), matWood);

            var bgGo = new GameObject("Backdrop_MistyMountains");
            bgGo.transform.SetParent(arenaRoot, false);
            bgGo.transform.position = new Vector3(0f, 5.2f, 12.5f);
            bgGo.transform.localScale = new Vector3(2.45f, 2.25f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Arena/bg_quiet_village_mountains.png");
            bgSr.sortingOrder = -20;

            var themedBanners = new List<SpriteRenderer>();
            var lanternLights = new List<Light>();
            var mistCards = new List<Transform>();

            Vector3[] pines = { new Vector3(-6.4f, 0f, 4.8f), new Vector3(6.4f, 0f, 4.8f), new Vector3(-7.8f, 0f, 1.2f), new Vector3(7.8f, 0f, 1.2f) };
            foreach (var p in pines) SpawnProp(arenaRoot, "Prop_Pine", "Assets/Art/Arena/prop_pine_tree.png", "prop_pine", p, 1.45f, -5);

            themedBanners.Add(SpawnProp(arenaRoot, "Prop_Banner_L", "Assets/Art/Arena/prop_courtyard_banner.png", "prop_banner", new Vector3(-3.3f, 0f, 4.2f), 0.92f, -3));
            themedBanners.Add(SpawnProp(arenaRoot, "Prop_Banner_R", "Assets/Art/Arena/prop_courtyard_banner.png", "prop_banner", new Vector3(3.3f, 0f, 4.2f), 0.92f, -3));

            Vector3[] lPos = { new Vector3(-5.0f, 0f, 3.3f), new Vector3(5.0f, 0f, 3.3f), new Vector3(-5.2f, 0f, -2.6f), new Vector3(5.2f, 0f, -2.6f) };
            for (int i = 0; i < lPos.Length; i++)
            {
                SpawnProp(arenaRoot, $"Prop_Lantern_{i}", "Assets/Art/Arena/prop_stone_lantern.png", "prop_lantern", lPos[i], 0.85f, i < 2 ? -2 : 22);
                var lg = new GameObject($"LanternPointLight_{i}");
                lg.transform.SetParent(arenaRoot, false);
                lg.transform.position = lPos[i] + new Vector3(0f, 1.95f, -0.35f);
                var pt = lg.AddComponent<Light>();
                pt.type = LightType.Point; pt.color = new Color(1.0f, 0.72f, 0.34f); pt.intensity = 4.2f; pt.range = 8.5f;
                lanternLights.Add(pt);
            }

            Vector3[] mPos = { new Vector3(-3.2f, 0.9f, 5.2f), new Vector3(3.4f, 1.2f, 6.2f), new Vector3(0f, 0.6f, 4.9f) };
            for (int i = 0; i < mPos.Length; i++)
            {
                var mg = new GameObject($"ValleyMist_{i}");
                mg.transform.SetParent(arenaRoot, false);
                mg.transform.position = mPos[i];
                mg.transform.localScale = new Vector3(3.6f, 1.5f, 1f);
                var msr = mg.AddComponent<SpriteRenderer>();
                msr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_mist_wisp.png");
                msr.color = new Color(0.76f, 0.82f, 0.86f, 0.34f);
                msr.sortingOrder = -8;
                mistCards.Add(mg.transform);
            }

            var atmo = arenaRoot.gameObject.AddComponent<LanternFlickerAndMist>();
            atmo.lanternLights = lanternLights.ToArray();
            atmo.mistCards = mistCards.ToArray();

            // 3 Animated Quiet Village NPCs Standing Along Rear Courtyard Porch!
            var npc1 = ((GameObject)PrefabUtility.InstantiatePrefab(npcElderPrefab)).GetComponent<QuietVillageNpc>();
            npc1.transform.position = new Vector3(0f, 0f, 3.55f);
            var npc2 = ((GameObject)PrefabUtility.InstantiatePrefab(npcOrthodoxPrefab)).GetComponent<QuietVillageNpc>();
            npc2.transform.position = new Vector3(-2.3f, 0f, 3.45f);
            var npc3 = ((GameObject)PrefabUtility.InstantiatePrefab(npcCultPrefab)).GetComponent<QuietVillageNpc>();
            npc3.transform.position = new Vector3(2.3f, 0f, 3.45f);
            npc3.visualRig?.SetFacing(false);

            // Core Managers
            var managersGo = new GameObject("MurimRise_Managers");
            var cultivation = managersGo.AddComponent<CultivationManager>();
            cultivation.database = db;

            var vsState = managersGo.AddComponent<MurimVerticalSliceState>();
            vsState.cultivation = cultivation;

            var encounter = managersGo.AddComponent<ArenaEncounterManager>();
            encounter.cultivation = cultivation;
            encounter.verticalState = vsState;
            encounter.banditPrefab = scoutPrefab;
            encounter.knifeThrowerPrefab = knifePrefab;
            encounter.highwayBruiserPrefab = bruiserPrefab;
            encounter.gatekeeperBossPrefab = gatekeeperPrefab;
            encounter.banditChiefBossPrefab = chiefPrefab;
            encounter.cultEnforcerBossPrefab = enforcerPrefab;
            encounter.portraitGatekeeper = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_boss_gatekeeper.png");
            encounter.portraitBanditChief = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_boss_bandit_chief.png");
            encounter.portraitCultEnforcer = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_boss_cult_enforcer.png");

            var worldCanvasGo = new GameObject("WorldCombatTextCanvas");
            var worldCanvas = worldCanvasGo.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.worldCamera = cam;
            worldCanvas.sortingOrder = 50;

            var vfx = managersGo.AddComponent<MurimVfxAndAudioManager>();
            vfx.inkWashVfxMaterial = matVfxInk;
            vfx.slashArcSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_ink_slash.png");
            vfx.parrySparkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_parry_spark.png");
            vfx.qiLotusSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_qi_lotus.png");
            vfx.telegraphCircleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_telegraph_circle.png");
            vfx.throwingKnifeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_throwing_knife.png");
            vfx.sfxSwordSlash = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_sword_slash.wav");
            vfx.sfxHitImpact = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_hit_impact.wav");
            vfx.sfxPerfectParry = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_perfect_parry.wav");
            vfx.sfxDashWhoosh = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_dash_whoosh.wav");
            vfx.sfxQiRefine = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_qi_refine.wav");
            vfx.sfxBreakthroughGong = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_breakthrough_gong.wav");
            vfx.sfxTelegraphWarn = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_telegraph_warn.wav");
            vfx.sfxKnifeThrow = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_knife_throw.wav");
            vfx.sfxScrollOpen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_scroll_open.wav");
            vfx.sfxBountyComplete = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_bounty_complete.wav");
            vfx.sfxFactionSworn = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_faction_sworn.wav");
            vfx.sfxHealPill = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_heal_pill.wav");
            vfx.worldUiCanvas = worldCanvas;

            var heroInst = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
            heroInst.transform.position = new Vector3(-1.4f, 0f, -0.3f);
            var heroCtrl = heroInst.GetComponent<HeroController>();
            heroCtrl.cultivation = cultivation;
            heroCtrl.verticalState = vsState;
            heroCtrl.encounterManager = encounter;
            encounter.hero = heroCtrl;

            // Build Complete M2 Portrait 5-Tab UI, Theme Engine, Offline Scroll, NPC Modal & Drawer
            BuildM2PortraitUi(cultivation, vsState, heroCtrl, encounter, new[] { npc1, npc2, npc3 }, themedBanners);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, M2ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(M2ScenePath, true),
                new EditorBuildSettingsScene(M1ScenePath, true)
            };
        }

        private static void BuildM2PortraitUi(CultivationManager cultivation, MurimVerticalSliceState vsState, HeroController hero,
            ArenaEncounterManager encounter, QuietVillageNpc[] npcs, List<SpriteRenderer> themedBanners)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color inkPanel = new Color(0.11f, 0.105f, 0.10f, 0.91f);
            Color bronze = new Color(0.68f, 0.52f, 0.30f, 1f);
            Color parch = new Color(0.93f, 0.89f, 0.81f, 1f);
            Color gold = new Color(0.95f, 0.80f, 0.44f, 1f);

            var canvasGo = new GameObject("PortraitHUD_Canvas_M2");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot");
            var safeRt = safeGo.AddComponent<RectTransform>();
            safeRt.SetParent(canvasGo.transform, false);
            safeRt.anchorMin = Vector2.zero; safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero; safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            var theme = canvasGo.AddComponent<FactionThemeManager>();
            theme.verticalState = vsState;
            theme.themedArenaBanners.AddRange(themedBanners);

            var hud = canvasGo.AddComponent<PortraitHudController>();
            hud.cultivation = cultivation;
            hud.verticalState = vsState;
            hud.hero = hero;
            hud.encounter = encounter;

            var m2Ui = canvasGo.AddComponent<M2VerticalSliceUiController>();
            m2Ui.cultivation = cultivation;
            m2Ui.state = vsState;
            m2Ui.hero = hero;
            m2Ui.encounter = encounter;
            m2Ui.themeManager = theme;
            m2Ui.villageNpcs = npcs;
            hud.verticalUi = m2Ui;

            // --- 1. TOP STATUS BAR (10%) ---
            var topBar = CreateThemedPanel(safeRt, "TopStatusBar", new Vector2(0f, 0.90f), new Vector2(1f, 1f), inkPanel, bronze, theme);
            var portFrame = CreateThemedPanel(topBar, "HeroPortFrame", new Vector2(0.015f, 0.08f), new Vector2(0.165f, 0.92f), new Color(0.08f, 0.08f, 0.09f), bronze, theme);
            var pImg = CreateUiImage(portFrame, "HeroPort", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_hero_quiet_village.png"));
            pImg.preserveAspect = true;
            var vipBar = CreatePanel(portFrame, "VipBadge", new Vector2(0f, 0f), new Vector2(1f, 0.28f), new Color(0.50f, 0.36f, 0.16f, 0.95f), Color.clear);
            hud.vipBadgeText = CreateText(vipBar, "VipTxt", "VIP 0", font, 20, gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            var info = CreateRect(topBar, "Info", new Vector2(0.18f, 0.08f), new Vector2(0.62f, 0.92f));
            hud.realmTitleText = CreateText(CreateRect(info, "R", new Vector2(0f, 0.62f), new Vector2(1f, 1f)), "RealmTitle", "Body Tempering • Early", font, 27, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            theme.themedAccentTexts.Add(hud.realmTitleText);
            hud.standingText = CreateText(CreateRect(info, "S", new Vector2(0f, 0.34f), new Vector2(0.55f, 0.64f)), "Stand", "Village rookie", font, 20, parch, TextAnchor.MiddleLeft, FontStyle.Normal);
            hud.cpText = CreateText(CreateRect(info, "C", new Vector2(0.55f, 0.34f), new Vector2(1f, 0.64f)), "CP", "CP 1.2K", font, 22, new Color(0.98f, 0.74f, 0.38f), TextAnchor.MiddleRight, FontStyle.Bold);
            var hpBg = CreatePanel(info, "HpBg", new Vector2(0f, 0.06f), new Vector2(1f, 0.28f), new Color(0.16f, 0.08f, 0.08f), bronze);
            hud.heroHpFill = CreateFillBar(hpBg, "HpFill", new Color(0.78f, 0.18f, 0.22f));

            var wallet = CreateRect(topBar, "Wallet", new Vector2(0.635f, 0.10f), new Vector2(0.875f, 0.90f));
            CreateText(CreateRect(wallet, "AgL", new Vector2(0f, 0.50f), new Vector2(0.42f, 1f)), "AgL", "SILVER", font, 17, new Color(0.75f, 0.74f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.silverText = CreateText(CreateRect(wallet, "AgV", new Vector2(0.40f, 0.50f), new Vector2(1f, 1f)), "AgV", "1.8K", font, 24, parch, TextAnchor.MiddleRight, FontStyle.Bold);
            CreateText(CreateRect(wallet, "JdL", new Vector2(0f, 0f), new Vector2(0.42f, 0.50f)), "JdL", "JADE", font, 17, new Color(0.45f, 0.92f, 0.78f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.jadeText = CreateText(CreateRect(wallet, "JdV", new Vector2(0.40f, 0f), new Vector2(1f, 0.50f)), "JdV", "320", font, 24, new Color(0.45f, 0.92f, 0.78f), TextAnchor.MiddleRight, FontStyle.Bold);

            // Top-Right Slide-Out Drawer Menu Button
            var drawerBtnRt = CreateThemedPanel(topBar, "Btn_MenuDrawer", new Vector2(0.89f, 0.16f), new Vector2(0.985f, 0.84f), new Color(0.20f, 0.18f, 0.14f), bronze, theme);
            m2Ui.btnOpenDrawer = drawerBtnRt.gameObject.AddComponent<Button>();
            CreateText(drawerBtnRt, "DrawerLbl", "MENU", font, 20, gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            // --- 2. OVERLAY RIBBON + NPC QUICK-TALK + TRIAL BOSS HUD ---
            var truceBar = CreateThemedPanel(safeRt, "TruceRibbon", new Vector2(0.05f, 0.860f), new Vector2(0.95f, 0.892f), new Color(0.08f, 0.09f, 0.10f, 0.80f), bronze, theme);
            hud.truceRibbonText = CreateText(truceBar, "TruceTxt", "QUIET VILLAGE • TRUCE: UNEASY PEACE (14%)", font, 20, parch, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Compact NPC Talk Pills along upper edge of courtyard so players can talk to all 3 NPCs with 1 tap!
            (m2Ui.btnNpcVillageElder, _, _)  = CreateButtonPill(safeRt, "Btn_NpcElder", new Vector2(0.04f, 0.818f), new Vector2(0.34f, 0.852f), "TALK: ELDER HAN", font, new Color(0.18f, 0.16f, 0.13f, 0.82f), bronze);
            (m2Ui.btnNpcOrthodoxEnvoy, _, _) = CreateButtonPill(safeRt, "Btn_NpcOrthodox", new Vector2(0.355f, 0.818f), new Vector2(0.655f, 0.852f), "TALK: JEONGPA", font, new Color(0.10f, 0.22f, 0.19f, 0.84f), new Color(0.38f, 0.82f, 0.68f));
            (m2Ui.btnNpcCultEmissary, _, _)  = CreateButtonPill(safeRt, "Btn_NpcCult", new Vector2(0.67f, 0.818f), new Vector2(0.96f, 0.852f), "TALK: MA-GYO", font, new Color(0.22f, 0.08f, 0.11f, 0.84f), new Color(0.88f, 0.26f, 0.30f));

            var bossHud = CreatePanel(safeRt, "BossTrialHudPanel", new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.814f), new Color(0.15f, 0.06f, 0.08f, 0.92f), new Color(0.88f, 0.30f, 0.26f));
            hud.bossPortraitImg = CreateUiImage(CreateRect(bossHud, "BPort", new Vector2(0.015f, 0.08f), new Vector2(0.15f, 0.92f)), "BPortImg", Vector2.zero, Vector2.one, encounter.portraitGatekeeper);
            hud.bossPortraitImg.preserveAspect = true;
            hud.bossNameText = CreateText(CreateRect(bossHud, "BN", new Vector2(0.17f, 0.56f), new Vector2(0.79f, 0.96f)), "BN", "Boss", font, 24, new Color(1f, 0.82f, 0.54f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.trialTimerText = CreateText(CreateRect(bossHud, "BT", new Vector2(0.80f, 0.56f), new Vector2(0.98f, 0.96f)), "BT", "90s", font, 24, gold, TextAnchor.MiddleRight, FontStyle.Bold);
            hud.bossHpFill = CreateFillBar(CreatePanel(bossHud, "BHpBg", new Vector2(0.17f, 0.28f), new Vector2(0.98f, 0.52f), new Color(0.10f, 0.04f, 0.04f), Color.clear), "BHpFill", new Color(0.86f, 0.18f, 0.22f));
            hud.bossGuardFill = CreateFillBar(CreatePanel(bossHud, "BGdBg", new Vector2(0.17f, 0.09f), new Vector2(0.98f, 0.23f), new Color(0.10f, 0.09f, 0.05f), Color.clear), "BGdFill", new Color(0.95f, 0.72f, 0.24f));
            hud.bossHudPanel = bossHud.gameObject;
            bossHud.gameObject.SetActive(false);

            // --- 3. 2.5D LIVE VIEWPORT FLOATING JOYSTICK ZONE (48%) ---
            var joyZone = CreateRect(safeRt, "ViewportFloatingJoystickZone", new Vector2(0f, 0.42f), new Vector2(1f, 0.815f));
            joyZone.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var joyBaseGo = new GameObject("FloatingJoystickBase");
            var joyBaseRt = joyBaseGo.AddComponent<RectTransform>();
            joyBaseRt.SetParent(joyZone, false); joyBaseRt.sizeDelta = new Vector2(220f, 220f);
            var jbImg = joyBaseGo.AddComponent<Image>(); jbImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_joystick_base.png"); jbImg.raycastTarget = false;
            var joyKnobGo = new GameObject("FloatingJoystickKnob");
            var joyKnobRt = joyKnobGo.AddComponent<RectTransform>();
            joyKnobRt.SetParent(joyBaseRt, false); joyKnobRt.sizeDelta = new Vector2(92f, 92f);
            var jkImg = joyKnobGo.AddComponent<Image>(); jkImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_joystick_knob.png"); jkImg.raycastTarget = false;
            var joyCtrl = joyZone.gameObject.AddComponent<FloatingJoystickUI>();
            joyCtrl.hero = hero; joyCtrl.joystickBase = joyBaseRt; joyCtrl.joystickKnob = joyKnobRt;

            // --- 4. COMBAT & CONTROL STRIP (12%) ---
            var combatBar = CreateThemedPanel(safeRt, "CombatControlStrip", new Vector2(0f, 0.30f), new Vector2(1f, 0.42f), inkPanel, bronze, theme);
            (hud.btnSkillSlash, hud.imgSlashCooldown) = CreateSkillBtn(combatBar, "Skill_Slash", new Vector2(0.02f, 0.12f), new Vector2(0.175f, 0.88f), "Assets/Art/UI/icon_skill_slash.png", "SLASH [1]", font);
            (hud.btnSkillDash, hud.imgDashCooldown)   = CreateSkillBtn(combatBar, "Skill_Dash",  new Vector2(0.19f, 0.12f), new Vector2(0.345f, 0.88f), "Assets/Art/UI/icon_skill_dash.png",  "DASH [2]", font);
            (hud.btnSkillParry, hud.imgParryCooldown) = CreateSkillBtn(combatBar, "Skill_Parry", new Vector2(0.36f, 0.12f), new Vector2(0.515f, 0.88f), "Assets/Art/UI/icon_skill_parry.png", "PARRY [3]", font);

            var refineRt = CreatePanel(combatBar, "Btn_RefineBreakthrough", new Vector2(0.535f, 0.08f), new Vector2(0.745f, 0.92f), new Color(0.22f, 0.18f, 0.12f), gold);
            hud.imgRefineGlow = refineRt.GetComponent<Image>();
            var sealImg = CreateUiImage(CreateRect(refineRt, "Seal", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f)), "SealImg", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/icon_refine_seal.png"));
            sealImg.color = new Color(1f, 1f, 1f, 0.42f); sealImg.preserveAspect = true;
            hud.btnRefineOrBreakthrough = refineRt.gameObject.AddComponent<Button>();
            hud.txtRefineLabel = CreateText(refineRt, "RefineLbl", "REFINE", font, 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            (hud.btnAutoMove, hud.imgAutoMoveBg, hud.txtAutoMove)   = CreateButtonPill(combatBar, "Toggle_AutoMove",  new Vector2(0.765f, 0.68f), new Vector2(0.985f, 0.93f), "AUTO MOVE: ON", font, new Color(0.24f, 0.20f, 0.14f), bronze);
            (hud.btnAutoSkill, hud.imgAutoSkillBg, hud.txtAutoSkill) = CreateButtonPill(combatBar, "Toggle_AutoSkill", new Vector2(0.765f, 0.38f), new Vector2(0.985f, 0.63f), "AUTO SKILL: ON", font, new Color(0.24f, 0.20f, 0.14f), bronze);
            (hud.btnSpeed, _, hud.txtSpeed)                          = CreateButtonPill(combatBar, "Toggle_Speed",     new Vector2(0.765f, 0.08f), new Vector2(0.985f, 0.33f), "1x SPD", font, new Color(0.24f, 0.20f, 0.14f), bronze);

            // --- 5. QUICK-ACTION & CHAT BAR (18%) ---
            var quickBar = CreateThemedPanel(safeRt, "QuickActionAndChatBar", new Vector2(0f, 0.12f), new Vector2(1f, 0.30f), new Color(0.09f, 0.085f, 0.08f, 0.93f), bronze, theme);
            hud.txtQiPerSec = CreateText(CreateRect(quickBar, "QiR", new Vector2(0.025f, 0.78f), new Vector2(0.55f, 0.97f)), "QiR", "Qi/sec: +32/s", font, 21, new Color(0.55f, 0.94f, 0.80f), TextAnchor.MiddleLeft, FontStyle.Bold);
            hud.txtDantianProgress = CreateText(CreateRect(quickBar, "DanL", new Vector2(0.55f, 0.78f), new Vector2(0.975f, 0.97f)), "DanL", "Dantian: 0 / 480", font, 20, gold, TextAnchor.MiddleRight, FontStyle.Bold);
            hud.imgDantianFill = CreateFillBar(CreatePanel(quickBar, "DanBg", new Vector2(0.025f, 0.63f), new Vector2(0.975f, 0.76f), new Color(0.14f, 0.14f, 0.13f), bronze), "DanFill", new Color(0.28f, 0.78f, 0.64f));

            // Quest Tracker + Healing Pill (Locked in Blood Crucible!) + Offline Claim Chest + Calming Pill
            m2Ui.txtQuestTracker = CreateText(CreateRect(quickBar, "QuestTrk", new Vector2(0.025f, 0.42f), new Vector2(0.60f, 0.61f)), "QuestTrk", "Quest: Reach Third-Rate Warrior", font, 19, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            (m2Ui.btnHealPill, _, m2Ui.txtHealPillLabel) = CreateButtonPill(quickBar, "Btn_HealPill", new Vector2(0.615f, 0.41f), new Vector2(0.79f, 0.61f), "HEAL (5)", font, new Color(0.14f, 0.32f, 0.24f), new Color(0.40f, 0.86f, 0.64f));
            (m2Ui.btnOfflineChest, _, _) = CreateButtonPill(quickBar, "Btn_OfflineChest", new Vector2(0.80f, 0.41f), new Vector2(0.975f, 0.61f), "OFFLINE", font, new Color(0.36f, 0.26f, 0.12f), gold);
            var redDot = CreatePanel(m2Ui.btnOfflineChest.transform, "RedDot", new Vector2(0.84f, 0.72f), new Vector2(0.98f, 1.02f), new Color(0.94f, 0.22f, 0.24f), Color.white);
            m2Ui.offlineChestRedDot = redDot.gameObject;

            var logBox = CreatePanel(quickBar, "ChatLogBox", new Vector2(0.025f, 0.06f), new Vector2(0.975f, 0.38f), new Color(0.06f, 0.06f, 0.06f, 0.78f), new Color(0.32f, 0.26f, 0.18f));
            hud.txtCombatLog = CreateText(CreateRect(logBox, "LogPad", new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.94f)), "LogTxt", "", font, 19, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (hud.btnCalmingPill, _, hud.txtCalmingPill) = CreateButtonPill(quickBar, "Btn_CalmingPill", new Vector2(0.58f, 0.09f), new Vector2(0.96f, 0.34f), "CALMING PILL (3)", font, new Color(0.16f, 0.32f, 0.44f), new Color(0.55f, 0.88f, 1f));
            hud.btnCalmingPill.gameObject.SetActive(false);

            // --- 6. FIVE FULL-FEATURED TAB OVERLAYS (y 0.12 -> 0.90) ---
            // TAB 0: CHARACTER
            var pChar = CreateThemedPanel(safeRt, "TabPanel_Character", new Vector2(0.02f, 0.125f), new Vector2(0.98f, 0.895f), inkPanel, bronze, theme);
            m2Ui.panelCharacter = pChar.gameObject;
            CreateText(CreateRect(pChar, "Title", new Vector2(0.04f, 0.91f), new Vector2(0.96f, 0.98f)), "T", "CHARACTER — FOUR PROGRESSION PILLARS & GEAR", font, 26, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var charPort = CreateUiImage(CreateRect(pChar, "CPort", new Vector2(0.04f, 0.64f), new Vector2(0.34f, 0.90f)), "CPortImg", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Portraits/portrait_hero_quiet_village.png"));
            charPort.preserveAspect = true;
            m2Ui.txtCharPillarsSummary = CreateText(CreateRect(pChar, "Pillars", new Vector2(0.36f, 0.56f), new Vector2(0.96f, 0.90f)), "P", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            m2Ui.txtCharEquipSummary = CreateText(CreateRect(pChar, "Equip", new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.55f)), "E", "", font, 21, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            (m2Ui.btnUpMeridianDu, _, _)  = CreateButtonPill(pChar, "UpDu",   new Vector2(0.04f, 0.28f), new Vector2(0.48f, 0.38f), "UPGRADE DU MERIDIAN (ATK)", font, new Color(0.24f, 0.18f, 0.14f), bronze);
            (m2Ui.btnUpMeridianRen, _, _) = CreateButtonPill(pChar, "UpRen",  new Vector2(0.52f, 0.28f), new Vector2(0.96f, 0.38f), "UPGRADE REN MERIDIAN (HP)", font, new Color(0.16f, 0.24f, 0.20f), bronze);
            (m2Ui.btnUpTechnique, _, _)   = CreateButtonPill(pChar, "UpTech", new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.25f), "UPGRADE MARTIAL TECHNIQUES (+10% SKILL DMG)", font, new Color(0.26f, 0.20f, 0.12f), gold);
            (m2Ui.btnUpSword, _, _)       = CreateButtonPill(pChar, "UpSwd",  new Vector2(0.04f, 0.04f), new Vector2(0.48f, 0.13f), "TEMPER IRON JIAN (+18 ATK)", font, new Color(0.20f, 0.18f, 0.18f), bronze);
            (m2Ui.btnUpRobe, _, _)        = CreateButtonPill(pChar, "UpRob",  new Vector2(0.52f, 0.04f), new Vector2(0.96f, 0.13f), "REFINE FRONTIER ROBE (+120 HP)", font, new Color(0.20f, 0.18f, 0.18f), bronze);
            pChar.gameObject.SetActive(false);

            // TAB 1: PAVILION (Gacha + VIP + Alchemy Furnace + Martial Exchange Preview)
            var pPav = CreateThemedPanel(safeRt, "TabPanel_Pavilion", new Vector2(0.02f, 0.125f), new Vector2(0.98f, 0.895f), inkPanel, bronze, theme);
            m2Ui.panelPavilion = pPav.gameObject;
            CreateText(CreateRect(pPav, "Title", new Vector2(0.04f, 0.91f), new Vector2(0.96f, 0.98f)), "T", "PAVILION OF LOST ARTS, VIP & ALCHEMY FURNACE", font, 25, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            m2Ui.txtPavilionBannerInfo = CreateText(CreateRect(pPav, "BanInfo", new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.90f)), "B", "", font, 21, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m2Ui.btnPull1x, _, _)  = CreateButtonPill(pPav, "Pull1",  new Vector2(0.04f, 0.50f), new Vector2(0.48f, 0.60f), "DRAW 1x (160 JADE)", font, new Color(0.32f, 0.24f, 0.12f), gold);
            (m2Ui.btnPull10x, _, _) = CreateButtonPill(pPav, "Pull10", new Vector2(0.52f, 0.50f), new Vector2(0.96f, 0.60f), "DRAW 10x (1,600 JADE)", font, new Color(0.42f, 0.30f, 0.14f), gold);
            m2Ui.txtPavilionInventory = CreateText(CreateRect(pPav, "InvInfo", new Vector2(0.04f, 0.30f), new Vector2(0.96f, 0.47f)), "I", "", font, 21, new Color(0.68f, 0.94f, 0.84f), TextAnchor.UpperLeft, FontStyle.Normal);
            (m2Ui.btnCraftBtPill, _, _)   = CreateButtonPill(pPav, "CraftBt",   new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.27f), "ALCHEMY: BREW BREAKTHROUGH PILL (5 Lotus + 400 Ag)", font, new Color(0.28f, 0.22f, 0.12f), gold);
            (m2Ui.btnCraftCalmPill, _, _) = CreateButtonPill(pPav, "CraftCalm", new Vector2(0.04f, 0.05f), new Vector2(0.48f, 0.14f), "BREW CALMING PILL (3 Lotus)", font, new Color(0.14f, 0.24f, 0.32f), bronze);
            (m2Ui.btnCraftHealPill, _, _) = CreateButtonPill(pPav, "CraftHeal", new Vector2(0.52f, 0.05f), new Vector2(0.96f, 0.14f), "BREW HEALING PILL (2 Lotus)", font, new Color(0.14f, 0.28f, 0.20f), bronze);
            pPav.gameObject.SetActive(false);

            // TAB 3: ORGANIZATION (Phase 2 Faction Entry Trials + Swear Allegiance + All 11 Orgs Preview!)
            var pOrg = CreateThemedPanel(safeRt, "TabPanel_Organization", new Vector2(0.02f, 0.125f), new Vector2(0.98f, 0.895f), inkPanel, bronze, theme);
            m2Ui.panelOrganization = pOrg.gameObject;
            CreateText(CreateRect(pOrg, "Title", new Vector2(0.04f, 0.91f), new Vector2(0.96f, 0.98f)), "T", "ORGANIZATION & PHASE 2 FACTION ENTRY TRIALS", font, 25, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            m2Ui.txtOrgStatus = CreateText(CreateRect(pOrg, "Status", new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.90f)), "St", "", font, 21, gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Orthodox Alliance Card (Jade & Gold)
            var orthCard = CreatePanel(pOrg, "OrthodoxCard", new Vector2(0.04f, 0.51f), new Vector2(0.96f, 0.80f), new Color(0.08f, 0.18f, 0.15f, 0.95f), new Color(0.38f, 0.82f, 0.68f));
            m2Ui.txtOrthodoxChecklist = CreateText(CreateRect(orthCard, "Chk", new Vector2(0.03f, 0.36f), new Vector2(0.97f, 0.96f)), "O", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m2Ui.btnLaunchBanditChiefTrial, _, _) = CreateButtonPill(orthCard, "FightChief", new Vector2(0.03f, 0.06f), new Vector2(0.49f, 0.31f), "CHALLENGE BANDIT CHIEF", font, new Color(0.14f, 0.38f, 0.30f), gold);
            (m2Ui.btnSwearOrthodox, _, _)          = CreateButtonPill(orthCard, "SwearOrth",  new Vector2(0.51f, 0.06f), new Vector2(0.97f, 0.31f), "SWEAR ORTHODOX OATH", font, new Color(0.46f, 0.36f, 0.14f), gold);

            // Heavenly Demon Cult Card (Obsidian & Crimson)
            var cultCard = CreatePanel(pOrg, "CultCard", new Vector2(0.04f, 0.21f), new Vector2(0.96f, 0.49f), new Color(0.14f, 0.06f, 0.09f, 0.95f), new Color(0.88f, 0.24f, 0.30f));
            m2Ui.txtCultChecklist = CreateText(CreateRect(cultCard, "Chk", new Vector2(0.03f, 0.36f), new Vector2(0.97f, 0.96f)), "C", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m2Ui.btnLaunchBloodCrucible, _, _) = CreateButtonPill(cultCard, "BloodCruc", new Vector2(0.03f, 0.06f), new Vector2(0.49f, 0.31f), "ENTER BLOOD CRUCIBLE (60s)", font, new Color(0.52f, 0.12f, 0.16f), new Color(1f, 0.45f, 0.45f));
            (m2Ui.btnSwearCult, _, _)           = CreateButtonPill(cultCard, "SwearCult", new Vector2(0.51f, 0.06f), new Vector2(0.97f, 0.31f), "SWEAR DEMON CULT OATH", font, new Color(0.32f, 0.08f, 0.14f), new Color(1f, 0.45f, 0.45f));

            m2Ui.txtAll11OrgsPreview = CreateText(CreateRect(pOrg, "Orgs11", new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.19f)), "11", "", font, 19, new Color(0.84f, 0.80f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Normal);
            pOrg.gameObject.SetActive(false);

            // TAB 4: WORLD (Murim Map + Regional Truce Meter + Heaven Usurping Investigation Board)
            var pWorld = CreateThemedPanel(safeRt, "TabPanel_World", new Vector2(0.02f, 0.125f), new Vector2(0.98f, 0.895f), inkPanel, bronze, theme);
            m2Ui.panelWorld = pWorld.gameObject;
            CreateText(CreateRect(pWorld, "Title", new Vector2(0.04f, 0.91f), new Vector2(0.96f, 0.98f)), "T", "CENTRAL PLAINS MAP & HEAVEN USURPING BOARD", font, 25, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var mapImg = CreateUiImage(CreateRect(pWorld, "MapRect", new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.90f)), "MapImg", Vector2.zero, Vector2.one, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_murim_map.png"));
            mapImg.preserveAspect = true;
            m2Ui.txtWorldTruceStatus = CreateText(CreateRect(pWorld, "TrLbl", new Vector2(0.04f, 0.49f), new Vector2(0.96f, 0.55f)), "TrL", "REGIONAL TRUCE METER", font, 21, gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            m2Ui.imgWorldTruceFill = CreateFillBar(CreatePanel(pWorld, "TrBg", new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.485f), new Color(0.14f, 0.12f, 0.12f), bronze), "TrF", new Color(0.88f, 0.34f, 0.24f));
            m2Ui.txtInvestigationBoard = CreateText(CreateRect(pWorld, "Board", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.42f)), "IB", "", font, 20, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            pWorld.gameObject.SetActive(false);

            // --- 7. BOTTOM FIVE-TAB NAVIGATION BAR (12%) ---
            var navBar = CreateThemedPanel(safeRt, "BottomNavBar", new Vector2(0f, 0f), new Vector2(1f, 0.12f), new Color(0.08f, 0.075f, 0.07f, 0.98f), bronze, theme);
            string[] tabLabels = { "CHARACTER", "PAVILION", "ARENA", "ORG", "WORLD" };
            hud.navTabButtons = new Button[5];
            m2Ui.navTabBackgrounds = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                float x0 = i * 0.20f + 0.008f, x1 = (i + 1) * 0.20f - 0.008f;
                var tabRt = CreatePanel(navBar, $"Tab_{tabLabels[i]}", new Vector2(x0, 0.12f), new Vector2(x1, 0.88f), new Color(0.14f, 0.13f, 0.12f, 0.92f), bronze);
                hud.navTabButtons[i] = tabRt.gameObject.AddComponent<Button>();
                m2Ui.navTabBackgrounds[i] = tabRt.GetComponent<Image>();
                CreateText(tabRt, "Lbl", tabLabels[i], font, i == 2 ? 23 : 20, i == 2 ? Color.white : parch, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // --- 8. INK-WASH OFFLINE CLAIM SCROLL MODAL ---
            var scrollOverlay = CreatePanel(safeRt, "OfflineClaimScroll_Modal", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.68f), Color.clear);
            var scrollCard = CreateRect(scrollOverlay, "ScrollCard", new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.84f));
            var scrollImg = scrollCard.gameObject.AddComponent<Image>();
            scrollImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_offline_scroll_bg.png");
            scrollImg.preserveAspect = false;
            CreateText(CreateRect(scrollCard, "ScrollTitle", new Vector2(0.10f, 0.82f), new Vector2(0.90f, 0.91f)), "ST", "OFFLINE CULTIVATION SCROLL", font, 30, new Color(0.18f, 0.13f, 0.08f), TextAnchor.MiddleCenter, FontStyle.Bold);
            m2Ui.txtOfflineScrollBody = CreateText(CreateRect(scrollCard, "ScrollBody", new Vector2(0.12f, 0.26f), new Vector2(0.88f, 0.80f)), "SB", "", font, 23, new Color(0.14f, 0.11f, 0.09f), TextAnchor.UpperLeft, FontStyle.Bold);
            (m2Ui.btnClaimOfflineScroll, _, _) = CreateButtonPill(scrollCard, "BtnClaimScroll", new Vector2(0.14f, 0.11f), new Vector2(0.68f, 0.21f), "CLAIM CULTIVATION", font, new Color(0.18f, 0.44f, 0.34f), gold);
            (m2Ui.btnCloseOfflineScroll, _, _) = CreateButtonPill(scrollCard, "BtnCloseScroll", new Vector2(0.71f, 0.11f), new Vector2(0.88f, 0.21f), "LATER", font, new Color(0.28f, 0.22f, 0.18f), bronze);
            m2Ui.offlineScrollModal = scrollOverlay.gameObject;
            scrollOverlay.gameObject.SetActive(false);

            // --- 9. NPC MANHWA BUST DIALOGUE MODAL ---
            var npcOverlay = CreatePanel(safeRt, "NpcDialogue_Modal", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.62f), Color.clear);
            var npcCard = CreateThemedPanel(npcOverlay, "NpcCard", new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.74f), inkPanel, gold, theme);
            m2Ui.imgNpcPortrait = CreateUiImage(CreateRect(npcCard, "NPort", new Vector2(0.04f, 0.36f), new Vector2(0.42f, 0.92f)), "NPortImg", Vector2.zero, Vector2.one, npcs[0].portraitSprite);
            m2Ui.imgNpcPortrait.preserveAspect = true;
            m2Ui.txtNpcName = CreateText(CreateRect(npcCard, "NName", new Vector2(0.45f, 0.78f), new Vector2(0.96f, 0.92f)), "NN", "NPC", font, 28, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            m2Ui.txtNpcRole = CreateText(CreateRect(npcCard, "NRole", new Vector2(0.45f, 0.66f), new Vector2(0.96f, 0.78f)), "NR", "Role", font, 20, new Color(0.62f, 0.90f, 0.80f), TextAnchor.MiddleLeft, FontStyle.Italic);
            m2Ui.txtNpcBody = CreateText(CreateRect(npcCard, "NBody", new Vector2(0.45f, 0.22f), new Vector2(0.96f, 0.65f)), "NB", "", font, 21, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m2Ui.btnCloseNpcModal, _, _) = CreateButtonPill(npcCard, "BtnCloseNpc", new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.18f), "UNDERSTOOD", font, new Color(0.32f, 0.24f, 0.14f), gold);
            m2Ui.npcDialogueModal = npcOverlay.gameObject;
            npcOverlay.gameObject.SetActive(false);

            // --- 10. TOP-RIGHT SLIDE-OUT DRAWER (Friends, Mail, Rankings, Collection Book, Settings) ---
            var drawerPanel = CreateThemedPanel(safeRt, "TopRightSlideOutDrawer", new Vector2(0.18f, 0.20f), new Vector2(0.98f, 0.895f), new Color(0.08f, 0.08f, 0.085f, 0.97f), gold, theme);
            CreateText(CreateRect(drawerPanel, "DT", new Vector2(0.05f, 0.90f), new Vector2(0.78f, 0.98f)), "DT", "MURIM MENU DRAWER", font, 26, gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            (m2Ui.btnCloseDrawer, _, _) = CreateButtonPill(drawerPanel, "DClose", new Vector2(0.80f, 0.91f), new Vector2(0.96f, 0.97f), "X", font, new Color(0.42f, 0.16f, 0.16f), gold);
            m2Ui.txtDrawerBody = CreateText(CreateRect(drawerPanel, "DBody", new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.88f)), "DB", "", font, 21, parch, TextAnchor.UpperLeft, FontStyle.Normal);
            (m2Ui.btnDrawerClaimMail, _, _) = CreateButtonPill(drawerPanel, "DClaimMail", new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.33f), "CLAIM WELCOME MAIL (+1.5K Ag, +480 Jade)", font, new Color(0.20f, 0.42f, 0.30f), gold);
            (m2Ui.btnDrawerSimOffline, _, _) = CreateButtonPill(drawerPanel, "DSimOff", new Vector2(0.05f, 0.13f), new Vector2(0.95f, 0.22f), "TEST: SIMULATE 2 HOURS OFFLINE SCROLL", font, new Color(0.36f, 0.26f, 0.14f), gold);
            (m2Ui.btnDrawerToggleFastPace, _, m2Ui.txtDrawerPaceLabel) = CreateButtonPill(drawerPanel, "DPace", new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.11f), "QI PACE: 8x FAST TEST", font, new Color(0.20f, 0.20f, 0.24f), bronze);
            m2Ui.slideOutDrawerPanel = drawerPanel.gameObject;
            drawerPanel.gameObject.SetActive(false);
        }

        // --- Compact UI Factory Helpers ---
        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static SpriteRenderer SpawnProp(Transform parent, string name, string spritePath, string matKey, Vector3 groundPos, float scale, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            float halfH = sp != null ? (sp.bounds.size.y * 0.5f * scale) : 1.2f;
            go.transform.position = groundPos + new Vector3(0f, halfH, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = sortOrder;
            sr.sharedMaterial = CreateLitSpriteMat(matKey, spritePath.Replace(".png", "_normal.png"), new Color(0.85f, 0.65f, 0.36f, 0.25f));
            return sr;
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

        private static RectTransform CreateThemedPanel(Transform p, string n, Vector2 mn, Vector2 mx, Color bg, Color border, FactionThemeManager tm)
        {
            var rt = CreatePanel(p, n, mn, mx, bg, border);
            tm.themedPanelBackgrounds.Add(rt.GetComponent<Image>());
            var ol = rt.GetComponent<Outline>();
            if (ol != null) tm.themedTrimOutlines.Add(ol);
            return rt;
        }

        private static Image CreateUiImage(Transform p, string n, Vector2 mn, Vector2 mx, Sprite sp)
        {
            var rt = CreateRect(p, n, mn, mx); var img = rt.gameObject.AddComponent<Image>(); img.sprite = sp; img.raycastTarget = false; return img;
        }

        private static Image CreateFillBar(Transform p, string n, Color col)
        {
            var rt = CreateRect(p, n, Vector2.zero, Vector2.one); var img = rt.gameObject.AddComponent<Image>();
            img.color = col; img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillAmount = 1f; img.raycastTarget = false; return img;
        }

        private static Text CreateText(Transform p, string n, string txt, Font f, int sz, Color c, TextAnchor al, FontStyle st)
        {
            var rt = CreateRect(p, n, Vector2.zero, Vector2.one); var t = rt.gameObject.AddComponent<Text>();
            t.font = f; t.text = txt; t.fontSize = sz; t.color = c; t.alignment = al; t.fontStyle = st; t.raycastTarget = false; return t;
        }

        private static (Button, Image) CreateSkillBtn(Transform p, string n, Vector2 mn, Vector2 mx, string iconPath, string cap, Font f)
        {
            var rt = CreatePanel(p, n, mn, mx, new Color(0.16f, 0.15f, 0.14f), new Color(0.76f, 0.58f, 0.34f));
            var btn = rt.gameObject.AddComponent<Button>();
            var ic = CreateUiImage(rt, "Icon", new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.95f), AssetDatabase.LoadAssetAtPath<Sprite>(iconPath));
            ic.preserveAspect = true;
            var cd = CreateRect(rt, "CD", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            cd.color = new Color(0.04f, 0.04f, 0.05f, 0.72f); cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Vertical; cd.fillOrigin = (int)Image.OriginVertical.Bottom; cd.fillAmount = 0f; cd.raycastTarget = false;
            CreateText(CreateRect(rt, "Cap", new Vector2(0f, 0f), new Vector2(1f, 0.24f)), "Lbl", cap, f, 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            return (btn, cd);
        }

        private static (Button, Image, Text) CreateButtonPill(Transform p, string n, Vector2 mn, Vector2 mx, string lbl, Font f, Color bg, Color border)
        {
            var rt = CreatePanel(p, n, mn, mx, bg, border);
            var img = rt.GetComponent<Image>();
            var btn = rt.gameObject.AddComponent<Button>();
            var txt = CreateText(rt, "Lbl", lbl, f, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            return (btn, img, txt);
        }
    }
}
