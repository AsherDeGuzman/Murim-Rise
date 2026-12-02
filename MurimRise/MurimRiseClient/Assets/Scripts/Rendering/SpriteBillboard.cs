using UnityEngine;

namespace MurimRise.Rendering
{
    /// <summary>
    /// Grounds 2D sprites cleanly inside the angled 3D URP 2.5D arena (M1 Section 2 & 3).
    /// Supports upright Y-axis cylindrical billboarding or gentle camera-pitch alignment
    /// without inverting character horizontal facing scale.
    /// </summary>
    public class SpriteBillboard : MonoBehaviour
    {
        [Tooltip("If true, aligns slightly toward camera pitch (recommended for angled 2.5D cameras). If false, stays strictly vertical.")]
        public bool matchCameraPitch = false;

        [Range(0f, 1f)]
        [Tooltip("Blend factor when matchCameraPitch is enabled (0.25-0.45 keeps grounded silhouettes crisp).")]
        public float pitchFollowWeight = 0.30f;

        private Camera _mainCam;

        private void LateUpdate()
        {
            if (_mainCam == null)
            {
                _mainCam = Camera.main;
                if (_mainCam == null) return;
            }

            Vector3 camForward = _mainCam.transform.forward;
            if (!matchCameraPitch)
            {
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(camForward.normalized, Vector3.up);
            }
            else
            {
                Vector3 flat = new Vector3(camForward.x, 0f, camForward.z);
                if (flat.sqrMagnitude < 0.0001f) return;
                Quaternion upright = Quaternion.LookRotation(flat.normalized, Vector3.up);
                Quaternion full = Quaternion.LookRotation(camForward.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(upright, full, pitchFollowWeight);
            }
        }
    }
}
