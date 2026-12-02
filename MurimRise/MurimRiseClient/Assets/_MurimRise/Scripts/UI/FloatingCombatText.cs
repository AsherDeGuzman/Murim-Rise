using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.M2.UI
{
    public enum CombatTextKind
    {
        Normal,     // White
        Critical,   // Gold
        Poison,     // Violet
        Lifesteal,  // Crimson
        Exposed     // Amber
    }

    /// <summary>
    /// World-space uGUI floating combat text with M2 Spec color-coded feedback:
    /// White (normal), Gold (crit), Violet (poison), Crimson (lifesteal).
    /// </summary>
    public class FloatingCombatText : MonoBehaviour
    {
        public float riseSpeed = 1.35f;
        public float lifetimeSec = 0.85f;

        private Text _label;
        private float _elapsed;
        private Color _baseColor;
        private Camera _cam;

        public static Color GetColor(CombatTextKind kind) => kind switch
        {
            CombatTextKind.Critical  => new Color(1.00f, 0.84f, 0.22f, 1f), // Gold
            CombatTextKind.Poison    => new Color(0.66f, 0.33f, 0.97f, 1f), // Violet
            CombatTextKind.Lifesteal => new Color(0.86f, 0.15f, 0.15f, 1f), // Crimson
            CombatTextKind.Exposed   => new Color(0.96f, 0.62f, 0.05f, 1f), // Amber
            _                        => Color.white                         // Normal
        };

        public static FloatingCombatText Spawn(Canvas worldCanvas, Vector3 worldPos, string text, CombatTextKind kind, int fontSize = 28)
        {
            if (worldCanvas == null) return null;

            var go = new GameObject("FloatingCombatText");
            go.transform.SetParent(worldCanvas.transform, false);
            go.transform.position = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 1.65f, 0f);
            go.transform.localScale = Vector3.one * 0.012f;

            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = text;
            txt.fontSize = kind == CombatTextKind.Critical ? fontSize + 6 : fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = GetColor(kind);
            txt.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var comp = go.AddComponent<FloatingCombatText>();
            comp._label = txt;
            comp._baseColor = txt.color;
            return comp;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            transform.position += Vector3.up * (riseSpeed * Time.deltaTime);

            if (_cam == null) _cam = Camera.main;
            if (_cam != null) transform.rotation = _cam.transform.rotation;

            if (_label != null)
            {
                float alpha = Mathf.Clamp01(1f - (_elapsed / Mathf.Max(0.1f, lifetimeSec)));
                _label.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }

            if (_elapsed >= lifetimeSec)
                Destroy(gameObject);
        }
    }
}
