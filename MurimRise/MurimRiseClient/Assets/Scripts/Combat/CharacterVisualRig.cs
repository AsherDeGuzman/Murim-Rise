using System.Collections;
using UnityEngine;

namespace MurimRise.Combat
{
    /// <summary>
    /// Controls a 2D skeletal or frame-by-frame lit sprite character in the 2.5D URP arena:
    /// drives Unity Animator states, horizontal facing flip, hit-flash shader pulse,
    /// realm Qi aura glow, and grounding contact shadow.
    /// </summary>
    public class CharacterVisualRig : MonoBehaviour
    {
        [Header("Rig References")]
        public Transform visualRoot;
        public Animator animator;
        public SpriteRenderer[] litSpriteRenderers;
        public SpriteRenderer contactShadowRenderer;
        public SpriteRenderer qiAuraRingRenderer;

        [Header("Frame-by-Frame Optional Override (Used for Bandit Mob Sheet)")]
        public bool useFrameByFrameSprites = false;
        public SpriteRenderer frameTargetRenderer;
        public Sprite[] idleFrames;
        public Sprite[] runFrames;
        public Sprite[] attackFrames;
        public Sprite[] hitFrames;
        public float framesPerSecond = 8f;

        private MaterialPropertyBlock _mpb;
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static readonly int HitFlashColorId = Shader.PropertyToID("_HitFlashColor");
        private static readonly int AuraGlowId = Shader.PropertyToID("_AuraGlow");

        private string _currentState = "Idle";
        private float _frameTimer;
        private int _frameIndex;
        private Coroutine _flashRoutine;
        private bool _facingRight = true;
        private Vector3 _baseVisualScale = Vector3.one;

        public bool FacingRight => _facingRight;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (visualRoot != null) _baseVisualScale = visualRoot.localScale;
            if (litSpriteRenderers == null || litSpriteRenderers.Length == 0)
                litSpriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void Update()
        {
            if (qiAuraRingRenderer != null && qiAuraRingRenderer.gameObject.activeSelf)
            {
                qiAuraRingRenderer.transform.Rotate(0f, 0f, 38f * Time.deltaTime, Space.Self);
            }

            if (useFrameByFrameSprites && frameTargetRenderer != null)
            {
                UpdateFrameByFrameSprite();
            }
        }

        private void UpdateFrameByFrameSprite()
        {
            Sprite[] clip = idleFrames;
            float fps = framesPerSecond;
            if (_currentState == "Run" && runFrames != null && runFrames.Length > 0) { clip = runFrames; fps = 10f; }
            else if ((_currentState == "Attack" || _currentState == "SkillSlash") && attackFrames != null && attackFrames.Length > 0) { clip = attackFrames; fps = 7f; }
            else if (_currentState == "Hit" && hitFrames != null && hitFrames.Length > 0) { clip = hitFrames; fps = 6f; }

            if (clip == null || clip.Length == 0) return;

            _frameTimer += Time.deltaTime * fps;
            if (_frameTimer >= 1f)
            {
                _frameTimer -= 1f;
                _frameIndex = (_frameIndex + 1) % clip.Length;
            }
            frameTargetRenderer.sprite = clip[_frameIndex % clip.Length];
        }

        public void SetFacing(bool faceRight)
        {
            if (_facingRight == faceRight) return;
            _facingRight = faceRight;
            if (visualRoot != null)
            {
                Vector3 s = _baseVisualScale;
                s.x = Mathf.Abs(s.x) * (_facingRight ? 1f : -1f);
                visualRoot.localScale = s;
            }
        }

        public void PlayState(string stateName)
        {
            if (_currentState == stateName && stateName != "Attack" && stateName != "SkillSlash" && stateName != "Parry" && stateName != "Hit")
                return;

            _currentState = stateName;
            _frameIndex = 0;
            _frameTimer = 0f;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(stateName, 0, 0f);
            }
        }

        public void TriggerHitFlash(float duration = 0.12f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(HitFlashRoutine(duration));
        }

        private IEnumerator HitFlashRoutine(float duration)
        {
            SetShaderColor(HitFlashColorId, new Color(1f, 0.96f, 0.88f, 1f));
            SetShaderFloat(HitFlashId, 0.85f);
            yield return new WaitForSeconds(duration);
            SetShaderFloat(HitFlashId, 0f);
            _flashRoutine = null;
        }

        /// <summary>
        /// M1 Section 4C: Boss flashes bright crimson for 0.8s during interruptible cast window.
        /// </summary>
        public void TriggerCrimsonCastFlash(float duration = 0.8f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(CrimsonCastFlashRoutine(duration));
        }

        public void StopCastFlash()
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
            SetShaderFloat(HitFlashId, 0f);
        }

        private IEnumerator CrimsonCastFlashRoutine(float duration)
        {
            SetShaderColor(HitFlashColorId, new Color(1f, 0.12f, 0.16f, 1f));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float pulse = 0.45f + 0.50f * Mathf.Abs(Mathf.Sin(elapsed * 18f));
                SetShaderFloat(HitFlashId, pulse);
                elapsed += Time.deltaTime;
                yield return null;
            }
            SetShaderFloat(HitFlashId, 0f);
            _flashRoutine = null;
        }

        private void SetShaderColor(int propId, Color col)
        {
            if (litSpriteRenderers == null) return;
            foreach (var sr in litSpriteRenderers)
            {
                if (sr == null || sr == contactShadowRenderer || sr == qiAuraRingRenderer) continue;
                sr.GetPropertyBlock(_mpb);
                _mpb.SetColor(propId, col);
                sr.SetPropertyBlock(_mpb);
            }
        }

        public void SetRealmAura(Color auraColor, bool showLotusRing)
        {
            if (litSpriteRenderers != null)
            {
                foreach (var sr in litSpriteRenderers)
                {
                    if (sr == null || sr == contactShadowRenderer || sr == qiAuraRingRenderer) continue;
                    sr.GetPropertyBlock(_mpb);
                    _mpb.SetColor(AuraGlowId, auraColor);
                    sr.SetPropertyBlock(_mpb);
                }
            }
            if (qiAuraRingRenderer != null)
            {
                qiAuraRingRenderer.gameObject.SetActive(showLotusRing);
                qiAuraRingRenderer.color = new Color(auraColor.r, auraColor.g, auraColor.b, 0.72f);
            }
        }

        private void SetShaderFloat(int propId, float val)
        {
            if (litSpriteRenderers == null) return;
            foreach (var sr in litSpriteRenderers)
            {
                if (sr == null || sr == contactShadowRenderer || sr == qiAuraRingRenderer) continue;
                sr.GetPropertyBlock(_mpb);
                _mpb.SetFloat(propId, val);
                sr.SetPropertyBlock(_mpb);
            }
        }
    }
}
