using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MurimRise.UI
{
    /// <summary>
    /// Faction-Reactive UI Theme Engine (Master Plan Section 10 UX Signature):
    /// Weathered Ink & Bronze (Quiet Village) -> Jade & Gold (Orthodox Alliance) -> Obsidian & Crimson (Heavenly Demon Cult),
    /// transforming immediately upon swearing allegiance or betrayal!
    /// </summary>
    public class FactionThemeManager : MonoBehaviour
    {
        public MurimVerticalSliceState verticalState;

        [Header("Registered UI Targets")]
        public List<Image> themedPanelBackgrounds = new List<Image>();
        public List<Outline> themedTrimOutlines = new List<Outline>();
        public List<Text> themedAccentTexts = new List<Text>();
        public List<SpriteRenderer> themedArenaBanners = new List<SpriteRenderer>();

        public Color CurrentPrimary { get; private set; }
        public Color CurrentSecondary { get; private set; }
        public Color CurrentAccent { get; private set; }

        private void Start()
        {
            if (verticalState != null)
            {
                verticalState.OnFactionJoined += ApplyFactionTheme;
                ApplyFactionTheme(verticalState.currentFaction);
            }
            else
            {
                ApplyFactionTheme(FactionId.Unaffiliated);
            }
        }

        public void ApplyFactionTheme(FactionId faction)
        {
            Color panelBg, trim, accent, bannerTint;

            switch (faction)
            {
                case FactionId.OrthodoxAlliance:
                    // Jade and Gold
                    panelBg    = new Color(0.08f, 0.17f, 0.15f, 0.93f);
                    trim       = new Color(0.78f, 0.64f, 0.30f, 1f);
                    accent     = new Color(0.37f, 0.82f, 0.70f, 1f);
                    bannerTint = new Color(0.55f, 0.96f, 0.84f, 1f);
                    break;

                case FactionId.HeavenlyDemonCult:
                    // Obsidian and Crimson
                    panelBg    = new Color(0.09f, 0.06f, 0.08f, 0.94f);
                    trim       = new Color(0.70f, 0.14f, 0.19f, 1f);
                    accent     = new Color(0.92f, 0.28f, 0.33f, 1f);
                    bannerTint = new Color(0.95f, 0.32f, 0.36f, 1f);
                    break;

                default:
                    // Weathered Ink and Bronze (Quiet Village)
                    panelBg    = new Color(0.11f, 0.105f, 0.10f, 0.91f);
                    trim       = new Color(0.68f, 0.52f, 0.30f, 1f);
                    accent     = new Color(0.92f, 0.78f, 0.45f, 1f);
                    bannerTint = Color.white;
                    break;
            }

            CurrentPrimary = panelBg;
            CurrentSecondary = trim;
            CurrentAccent = accent;

            foreach (var img in themedPanelBackgrounds) if (img != null) img.color = panelBg;
            foreach (var ol in themedTrimOutlines) if (ol != null) ol.effectColor = trim;
            foreach (var txt in themedAccentTexts) if (txt != null) txt.color = accent;
            foreach (var sr in themedArenaBanners) if (sr != null) sr.color = bannerTint;
        }
    }
}
