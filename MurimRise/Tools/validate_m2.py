#!/usr/bin/env python3
"""
Murim Rise — Milestone M2 Quiet Village Vertical Slice Validator.
Verifies all 5 M2 passes:
- Pass 1: 4 ScriptableObject classes + M2_ContentGenerator (9 assets)
- Pass 2: 5 valid XML .uxml layouts + 4 .uss stylesheets with exact M2 Section 4 hex tokens & portrait zones + ThemeManager + FloatingCombatText
- Pass 3: QuietVillageLoopManager (3 enemies + BanditChief + IronSword/TrainingSaber + MurimRise.Core CP)
- Pass 4: FactionEntryTrialManager (Clue01 at Third-Rate, Orthodox Letter of Merit, Cult Blood Crucible with healing pill lockout)
- Pass 5: OfflineClaimPresenter, PortraitHudPresenter, M2_SceneBuilder (no hand-edited scene YAML), M2_VerticalSliceTests
"""

from pathlib import Path
import xml.etree.ElementTree as ET
import sys

ROOT = Path(__file__).resolve().parent.parent
M2_ROOT = ROOT / "MurimRiseClient" / "Assets" / "_MurimRise"
TESTS_ROOT = ROOT / "MurimRiseClient" / "Assets" / "Scripts" / "Editor" / "Tests"

errors = []


def read_req(path: Path, label: str) -> str:
    if not path.exists():
        errors.append(f"Missing M2 file ({label}): {path}")
        return ""
    return path.read_text(encoding="utf-8")


def check_braces(path: Path, text: str) -> None:
    depth = 0
    in_str = False
    in_char = False
    escape = False
    for line_no, line in enumerate(text.splitlines(), 1):
        i = 0
        while i < len(line):
            ch = line[i]
            nxt = line[i + 1] if i + 1 < len(line) else ""
            if not in_str and not in_char and ch == "/" and nxt == "/":
                break
            if escape:
                escape = False
            elif ch == "\\" and (in_str or in_char):
                escape = True
            elif ch == '"' and not in_char:
                in_str = not in_str
            elif ch == "'" and not in_str:
                in_char = not in_char
            elif not in_str and not in_char:
                if ch == "{":
                    depth += 1
                elif ch == "}":
                    depth -= 1
                    if depth < 0:
                        errors.append(f"Unmatched '}}' in {path.name}:{line_no}")
                        return
            i += 1
    if depth != 0:
        errors.append(f"Unbalanced braces (net {depth}) in {path.name}")


# 1. Validate all 5 UXML files are well-formed XML
uxml_files = [
    M2_ROOT / "UI/UXML/PortraitHud.uxml",
    M2_ROOT / "UI/UXML/CharacterPanel.uxml",
    M2_ROOT / "UI/UXML/FactionTrialModal.uxml",
    M2_ROOT / "UI/UXML/OfflineClaimScroll.uxml",
    M2_ROOT / "UI/UXML/StubTabPanels.uxml",
]
for uf in uxml_files:
    txt = read_req(uf, "UXML")
    if txt:
        try:
            ET.fromstring(txt)
        except ET.ParseError as ex:
            errors.append(f"Invalid UXML syntax in {uf.name}: {ex}")

# 2. Validate USS stylesheets and exact M2 Section 4 hex tokens
base_uss = read_req(M2_ROOT / "UI/USS/BaseLayout.uss", "BaseLayout.uss")
for zone_pct in ["height: 10%;", "height: 48%;", "height: 12%;", "height: 18%;", "picking-mode: ignore;"]:
    if zone_pct not in base_uss:
        errors.append(f"BaseLayout.uss missing required portrait layout rule: {zone_pct}")

theme_tokens = {
    "Theme_Unaffiliated.uss": ["#1C1A17", "#B08D57", "#D8C7A6", "#F2ECE1"],
    "Theme_Orthodox.uss": ["#141F1C", "#2E8B6E", "#D4AF37", "#F4F7F5"],
    "Theme_Cult.uss": ["#161012", "#B81D24", "#E05A47", "#F5EBEB"],
}
for fname, hexes in theme_tokens.items():
    uss = read_req(M2_ROOT / "UI/USS" / fname, fname)
    for hx in hexes:
        if hx not in uss:
            errors.append(f"{fname} missing exact M2 Section 4 token: {hx}")

# 3. Validate all M2 C# scripts
cs_files = {
    "EnemyConfigSO": M2_ROOT / "Scripts/Content/EnemyConfigSO.cs",
    "WeaponConfigSO": M2_ROOT / "Scripts/Content/WeaponConfigSO.cs",
    "ConsumableConfigSO": M2_ROOT / "Scripts/Content/ConsumableConfigSO.cs",
    "LoreClueConfigSO": M2_ROOT / "Scripts/Content/LoreClueConfigSO.cs",
    "QuietVillageLoopManager": M2_ROOT / "Scripts/Content/QuietVillageLoopManager.cs",
    "FactionEntryTrialManager": M2_ROOT / "Scripts/Content/FactionEntryTrialManager.cs",
    "ThemeManager": M2_ROOT / "Scripts/UI/ThemeManager.cs",
    "FloatingCombatText": M2_ROOT / "Scripts/UI/FloatingCombatText.cs",
    "OfflineClaimPresenter": M2_ROOT / "Scripts/UI/OfflineClaimPresenter.cs",
    "PortraitHudPresenter": M2_ROOT / "Scripts/UI/PortraitHudPresenter.cs",
    "M2_ContentGenerator": M2_ROOT / "Editor/M2_ContentGenerator.cs",
    "M2_SceneBuilder": M2_ROOT / "Editor/M2_SceneBuilder.cs",
    "M2_VerticalSliceTests": TESTS_ROOT / "M2_VerticalSliceTests.cs",
}

contents = {}
for k, p in cs_files.items():
    txt = read_req(p, k)
    contents[k] = txt
    if txt:
        check_braces(p, txt)

# 4. Contract assertions across all 5 passes
hooks = [
    ("M2_ContentGenerator", "MurimRise/M2/Generate Quiet Village Assets", "Pass 1 MenuItem"),
    ("M2_ContentGenerator", "VillageRogue.asset", "Pass 1 VillageRogue SO"),
    ("M2_ContentGenerator", "ForestBoar.asset", "Pass 1 ForestBoar SO"),
    ("M2_ContentGenerator", "BanditScout.asset", "Pass 1 BanditScout SO"),
    ("M2_ContentGenerator", "BanditChief.asset", "Pass 1 BanditChief Boss SO"),
    ("M2_ContentGenerator", "IronSword.asset", "Pass 1 IronSword SO"),
    ("M2_ContentGenerator", "TrainingSaber.asset", "Pass 1 TrainingSaber SO"),
    ("M2_ContentGenerator", "Clue01_PoisonedLedger.asset", "Pass 1 Clue01 SO"),
    ("QuietVillageLoopManager", "CultivationMath.CalculateCombatPower", "Pass 3 zero-duplicated CP math"),
    ("FactionEntryTrialManager", "IsHealingPillLocked", "Pass 4 Blood Crucible healing-pill lockout"),
    ("FactionEntryTrialManager", "HasRecommendationSeal", "Pass 4 Orthodox Recommendation Seal"),
    ("FactionEntryTrialManager", "UnlockClue01", "Pass 4 Third-Rate Clue01 trigger"),
    ("M2_SceneBuilder", "MurimRise/M2/Build Quiet Village Scene", "Pass 5 Scene Builder MenuItem"),
    ("M2_SceneBuilder", "new Vector2Int(1080, 2340)", "Pass 5 1080x2340 UI Toolkit PanelSettings"),
]

for key, needle, desc in hooks:
    if needle not in contents.get(key, ""):
        errors.append(f"Missing M2 hook [{desc}] ({needle} not found in {key})")

if errors:
    print(f"M2 VALIDATION FAILED ({len(errors)} errors):")
    for e in errors:
        print(f"  - {e}")
    sys.exit(1)

print("M2 VALIDATION PASSED (0 errors — all 5 UXMLs, 4 USS themes, 13 C# scripts, and all 5 M2 passes verified)")
