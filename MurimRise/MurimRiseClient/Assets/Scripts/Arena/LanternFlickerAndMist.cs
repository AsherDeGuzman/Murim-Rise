using UnityEngine;

namespace MurimRise.Arena
{
    /// <summary>
    /// Subtle warm paper-lantern flicker and slow atmospheric valley mist drift in the 3D Quiet Village courtyard.
    /// </summary>
    public class LanternFlickerAndMist : MonoBehaviour
    {
        public Light[] lanternLights;
        public Transform[] mistCards;
        public float baseIntensity = 4.2f;
        public float flickerAmplitude = 0.45f;

        private Vector3[] _mistBasePositions;

        private void Start()
        {
            if (mistCards != null)
            {
                _mistBasePositions = new Vector3[mistCards.Length];
                for (int i = 0; i < mistCards.Length; i++)
                    if (mistCards[i] != null) _mistBasePositions[i] = mistCards[i].localPosition;
            }
        }

        private void Update()
        {
            float t = Time.time;
            if (lanternLights != null)
            {
                for (int i = 0; i < lanternLights.Length; i++)
                {
                    if (lanternLights[i] == null) continue;
                    float wave = Mathf.Sin(t * (3.1f + i * 0.7f)) * 0.6f + Mathf.Sin(t * (7.3f + i * 1.1f)) * 0.4f;
                    lanternLights[i].intensity = baseIntensity + wave * flickerAmplitude;
                }
            }

            if (mistCards != null && _mistBasePositions != null)
            {
                for (int i = 0; i < mistCards.Length; i++)
                {
                    if (mistCards[i] == null) continue;
                    float driftX = Mathf.Sin(t * (0.18f + i * 0.05f) + i * 1.7f) * 1.15f;
                    mistCards[i].localPosition = _mistBasePositions[i] + new Vector3(driftX, 0f, 0f);
                }
            }
        }
    }
}
