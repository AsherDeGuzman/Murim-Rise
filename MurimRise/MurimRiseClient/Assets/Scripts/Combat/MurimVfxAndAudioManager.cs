using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.Combat
{
    /// <summary>
    /// Spawns ink-wash sword slashes, parry sparks, dynamic 3D Qi point lights (which illuminate
    /// normal-mapped lit sprites!), ground telegraph AoE rings, floating color-coded combat text,
    /// and plays all synthesized martial arts SFX.
    /// </summary>
    public class MurimVfxAndAudioManager : MonoBehaviour
    {
        public static MurimVfxAndAudioManager Instance { get; private set; }

        [Header("VFX Materials & Sprites")]
        public Material inkWashVfxMaterial;
        public Sprite slashArcSprite;
        public Sprite parrySparkSprite;
        public Sprite qiLotusSprite;
        public Sprite telegraphCircleSprite;
        public Sprite throwingKnifeSprite;

        [Header("Audio SFX Clips")]
        public AudioSource sfxSource;
        public AudioClip sfxSwordSlash;
        public AudioClip sfxHitImpact;
        public AudioClip sfxPerfectParry;
        public AudioClip sfxDashWhoosh;
        public AudioClip sfxQiRefine;
        public AudioClip sfxBreakthroughGong;
        public AudioClip sfxTelegraphWarn;
        public AudioClip sfxKnifeThrow;
        public AudioClip sfxScrollOpen;
        public AudioClip sfxBountyComplete;
        public AudioClip sfxFactionSworn;
        public AudioClip sfxHealPill;
        public AudioClip sfxGachaMythic;
        public AudioClip sfxGachaCommon;
        public AudioClip sfxVipLevelUp;
        public AudioClip sfxRedEnvelope;

        [Header("Floating Combat Text Canvas")]
        public Canvas worldUiCanvas;
        public Font combatFont;

        private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");
        private static readonly int InkEdgeId = Shader.PropertyToID("_InkEdgeColor");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

        private void Awake()
        {
            Instance = this;
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }
            if (combatFont == null)
                combatFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void PlaySfx(AudioClip clip, float volume = 0.85f, float pitchJitter = 0.06f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            sfxSource.PlayOneShot(clip, volume);
        }

        public void SpawnSlashVfx(Vector3 worldPos, bool facingRight, Color coreColor, float scale = 1.6f, bool emitQiLight = false)
        {
            if (slashArcSprite == null) return;
            var go = new GameObject("VFX_InkSlash");
            go.transform.position = worldPos + new Vector3(facingRight ? 0.65f : -0.65f, 1.05f, -0.25f);
            go.transform.localScale = new Vector3(facingRight ? scale : -scale, scale, 1f);
            go.transform.rotation = Quaternion.Euler(14f, 0f, Random.Range(-14f, 12f));

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = slashArcSprite;
            sr.sortingOrder = 25;
            if (inkWashVfxMaterial != null)
            {
                var mat = new Material(inkWashVfxMaterial);
                mat.SetColor(CoreColorId, coreColor);
                mat.SetColor(InkEdgeId, new Color(0.08f, 0.07f, 0.07f, 1f));
                sr.material = mat;
                StartCoroutine(AnimateVfxDissolve(go, mat, 0.28f));
            }
            else
            {
                sr.color = coreColor;
                Destroy(go, 0.28f);
            }

            if (emitQiLight) SpawnBurstLight(worldPos + Vector3.up * 1.1f, coreColor, 4.5f, 0.24f);
        }

        public void SpawnThrowingKnife(EnemyController owner, HeroController target, Vector3 startPos, Vector3 dir, float speed, float damage)
        {
            if (throwingKnifeSprite == null) return;
            PlaySfx(sfxKnifeThrow, 0.72f, 0.08f);
            var go = new GameObject("VFX_ThrowingKnife");
            var proj = go.AddComponent<ThrowingKnifeProjectile>();
            proj.Launch(owner, target, startPos, dir, speed, damage, throwingKnifeSprite);
        }

        public void SpawnParryOrImpactSpark(Vector3 worldPos, Color color, float scale = 1.35f)
        {
            if (parrySparkSprite == null) return;
            var go = new GameObject("VFX_Spark");
            go.transform.position = worldPos + new Vector3(0f, 1.1f, -0.35f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = parrySparkSprite;
            sr.color = color;
            sr.sortingOrder = 30;
            StartCoroutine(AnimateScaleFade(go, sr, 0.26f, scale * 0.6f, scale * 1.45f));
            SpawnBurstLight(worldPos + Vector3.up * 1.1f, color, 6.0f, 0.28f);
        }

        public void SpawnBreakthroughBurst(Vector3 worldPos, Color qiColor)
        {
            PlaySfx(sfxBreakthroughGong, 1.0f, 0.02f);
            SpawnBurstLight(worldPos + Vector3.up * 1.5f, qiColor, 9.5f, 1.1f);
            if (qiLotusSprite == null) return;

            var go = new GameObject("VFX_BreakthroughLotus");
            go.transform.position = worldPos + new Vector3(0f, 0.08f, 0f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = qiLotusSprite;
            sr.color = qiColor;
            sr.sortingOrder = 5;
            StartCoroutine(AnimateScaleFade(go, sr, 1.1f, 0.8f, 3.8f, 95f));
        }

        public GameObject SpawnTelegraphCircle(Vector3 groundPos, float radius, float duration)
        {
            PlaySfx(sfxTelegraphWarn, 0.65f, 0.04f);
            var root = new GameObject("VFX_BossTelegraph");
            root.transform.position = new Vector3(groundPos.x, 0.05f, groundPos.z);
            root.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            float diameter = radius * 2f;
            var outer = new GameObject("OuterRing");
            outer.transform.SetParent(root.transform, false);
            outer.transform.localScale = Vector3.one * (diameter * 0.42f);
            var outerSr = outer.AddComponent<SpriteRenderer>();
            outerSr.sprite = telegraphCircleSprite;
            outerSr.color = new Color(0.95f, 0.18f, 0.22f, 0.85f);
            outerSr.sortingOrder = 3;

            var fill = new GameObject("InnerFillProgress");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localScale = Vector3.zero;
            var fillSr = fill.AddComponent<SpriteRenderer>();
            fillSr.sprite = telegraphCircleSprite;
            fillSr.color = new Color(1f, 0.34f, 0.24f, 0.55f);
            fillSr.sortingOrder = 4;

            StartCoroutine(AnimateTelegraphFill(root, fill.transform, diameter * 0.42f, duration));
            return root;
        }

        public void SpawnBurstLight(Vector3 pos, Color color, float intensity, float duration)
        {
            var go = new GameObject("VFX_QiPointLight");
            go.transform.position = pos;
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = color;
            lt.intensity = intensity;
            lt.range = 6.5f;
            StartCoroutine(FadePointLight(go, lt, intensity, duration));
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, int fontSize = 30)
        {
            if (worldUiCanvas == null) return;
            var go = new GameObject("CombatText");
            go.transform.SetParent(worldUiCanvas.transform, false);
            go.transform.position = worldPos + new Vector3(Random.Range(-0.3f, 0.3f), 1.95f, -0.4f);
            go.transform.localScale = Vector3.one * 0.012f;

            var txt = go.AddComponent<Text>();
            txt.font = combatFont;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.04f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);

            StartCoroutine(AnimateFloatingText(go, txt, 0.85f));
        }

        private IEnumerator AnimateVfxDissolve(GameObject go, Material mat, float duration)
        {
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                mat.SetFloat(DissolveId, u * 0.92f);
                go.transform.localScale *= 1f + Time.deltaTime * 0.55f;
                yield return null;
            }
            if (mat != null) Destroy(mat);
            if (go != null) Destroy(go);
        }

        private IEnumerator AnimateScaleFade(GameObject go, SpriteRenderer sr, float duration, float startScale, float endScale, float spinSpeed = 0f)
        {
            Color baseCol = sr.color;
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(startScale, endScale, 1f - Mathf.Pow(1f - u, 3f));
                go.transform.localScale = Vector3.one * s;
                if (spinSpeed != 0f) go.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
                sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * (1f - u));
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator AnimateTelegraphFill(GameObject root, Transform fillTf, float targetScale, float duration)
        {
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                fillTf.localScale = Vector3.one * (targetScale * u);
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        private IEnumerator FadePointLight(GameObject go, Light lt, float startIntensity, float duration)
        {
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                lt.intensity = Mathf.Lerp(startIntensity, 0f, t / duration);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator AnimateFloatingText(GameObject go, Text txt, float duration)
        {
            Color c = txt.color;
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                go.transform.position += Vector3.up * (1.25f * Time.deltaTime);
                txt.color = new Color(c.r, c.g, c.b, 1f - Mathf.Pow(u, 2f));
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
