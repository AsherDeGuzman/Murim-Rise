using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M2.UI
{
    public enum FactionThemeKind
    {
        Unaffiliated = 0,
        Orthodox = 1,
        Cult = 2
    }

    /// <summary>
    /// Swaps UI Toolkit USS faction stylesheets at runtime (M2 Spec Section 4):
    /// Theme_Unaffiliated.uss -> Theme_Orthodox.uss (Jeongpa) <-> Theme_Cult.uss (Ma-Gyo).
    /// </summary>
    public class ThemeManager : MonoBehaviour
    {
        [Header("UI Toolkit Document & Stylesheets")]
        public UIDocument uiDocument;
        public StyleSheet baseLayoutSheet;
        public StyleSheet unaffiliatedTheme;
        public StyleSheet orthodoxTheme;
        public StyleSheet cultTheme;

        public FactionThemeKind ActiveTheme { get; private set; } = FactionThemeKind.Unaffiliated;
        public StyleSheet ActiveThemeSheet { get; private set; }

        public event Action<FactionThemeKind> OnThemeChanged;

        private void Start()
        {
            ApplyTheme(ActiveTheme);
        }

        public void ApplyTheme(FactionThemeKind theme)
        {
            ActiveTheme = theme;
            StyleSheet targetSheet = GetSheetForTheme(theme);
            ActiveThemeSheet = targetSheet;

            VisualElement root = uiDocument != null ? uiDocument.rootVisualElement : null;
            ApplyThemeToRoot(root, theme);
            OnThemeChanged?.Invoke(theme);
        }

        /// <summary>
        /// Direct VisualElement overload so EditMode/PlayMode tests can verify USS swapping deterministically.
        /// </summary>
        public void ApplyThemeToRoot(VisualElement root, FactionThemeKind theme)
        {
            ActiveTheme = theme;
            StyleSheet targetSheet = GetSheetForTheme(theme);
            ActiveThemeSheet = targetSheet;

            if (root == null) return;

            if (baseLayoutSheet != null && !root.styleSheets.Contains(baseLayoutSheet))
                root.styleSheets.Add(baseLayoutSheet);

            RemoveIfPresent(root, unaffiliatedTheme);
            RemoveIfPresent(root, orthodoxTheme);
            RemoveIfPresent(root, cultTheme);

            if (targetSheet != null)
                root.styleSheets.Add(targetSheet);
        }

        public StyleSheet GetSheetForTheme(FactionThemeKind theme) => theme switch
        {
            FactionThemeKind.Orthodox => orthodoxTheme,
            FactionThemeKind.Cult => cultTheme,
            _ => unaffiliatedTheme
        };

        private static void RemoveIfPresent(VisualElement root, StyleSheet sheet)
        {
            if (sheet != null && root.styleSheets.Contains(sheet))
                root.styleSheets.Remove(sheet);
        }
    }
}
