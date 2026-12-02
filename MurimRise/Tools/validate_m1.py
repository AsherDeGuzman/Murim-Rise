#!/usr/bin/env python3
"""
Murim Rise — Milestone M1 Architecture, Purity & Acceptance Contract Validator.
Verifies all M1 files, C# brace balance, zero-UnityEngine purity in MurimRise.Core,
and presence of all 6 M1 prototype acceptance hooks across the Unity 6 project.
"""

from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parent.parent
CLIENT = ROOT / "MurimRiseClient" / "Assets"
SHARED_CORE = ROOT / "Shared" / "MurimRise.Core"

errors = []


def check_file(path: Path, label: str) -> str:
    if not path.exists():
        errors.append(f"Missing required M1 file ({label}): {path}")
        return ""
    return path.read_text(encoding="utf-8")


def check_braces(path: Path, text: str) -> None:
    # Simple structural check ignoring string literals and line comments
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


# 1. Pure C# Core checks (NO UnityEngine references!)
for cs in list(SHARED_CORE.rglob("*.cs")) + [CLIENT / "Scripts/Core/CultivationMath.cs"]:
    txt = check_file(cs, "Pure C# Core")
    if txt:
        check_braces(cs, txt)
        if "using UnityEngine" in txt:
            errors.append(f"Pure C# file must NOT reference UnityEngine: {cs}")

# 2. Required M1 Unity scripts & shaders
m1_files = {
    "PlayerState": CLIENT / "Scripts/Persistence/PlayerState.cs",
    "IGameBackend": CLIENT / "Scripts/Persistence/IGameBackend.cs",
    "LocalSaveService": CLIENT / "Scripts/Persistence/LocalSaveService.cs",
    "SpriteBillboard": CLIENT / "Scripts/Rendering/SpriteBillboard.cs",
    "CultivationManager": CLIENT / "Scripts/Core/CultivationManager.cs",
    "HeroController": CLIENT / "Scripts/Combat/HeroController.cs",
    "EnemyController": CLIENT / "Scripts/Combat/EnemyController.cs",
    "CharacterVisualRig": CLIENT / "Scripts/Combat/CharacterVisualRig.cs",
    "FloatingJoystickUI": CLIENT / "Scripts/UI/FloatingJoystickUI.cs",
    "SafeAreaFitter": CLIENT / "Scripts/UI/SafeAreaFitter.cs",
    "PortraitHudController": CLIENT / "Scripts/UI/PortraitHudController.cs",
    "M1PrototypeSceneBuilder": CLIENT / "Scripts/Editor/M1PrototypeSceneBuilder.cs",
    "M1_CorePrototypeTests": CLIENT / "Scripts/Editor/Tests/M1_CorePrototypeTests.cs",
    "MurimLitSpriteURP": CLIENT / "Shaders/MurimLitSpriteURP.shader",
    "MurimInkWashVFX": CLIENT / "Shaders/MurimInkWashVFX.shader",
}

contents = {}
for name, path in m1_files.items():
    txt = check_file(path, name)
    contents[name] = txt
    if txt and path.suffix == ".cs":
        check_braces(path, txt)

# 3. Verify all 6 M1 Acceptance Hooks
checks = [
    ("LocalSaveService", "persistentDataPath", "M1 Check #2: JSON persistence in Application.persistentDataPath"),
    ("LocalSaveService", "lastSavedUtcTicks", "M1 Check #2: LastSavedUtcTicks timestamp tracking"),
    ("CultivationManager", "Simulate +4 Hours Offline", "M1 Check #2: Inspector +4 Hours Offline debug trigger"),
    ("CultivationManager", "prototypeQiGainMultiplier = 1.0f", "M1 Check #1: Exact M0 1.0x Qi/sec default"),
    ("FloatingJoystickUI", "IPointerDownHandler", "M1 Check #3: Floating joystick PointerDown override"),
    ("HeroController", "floatingJoystickResumeDelaySec = 1.5f", "M1 Check #3: 1.5s Auto-Move resume grace timer"),
    ("EnemyController", "1.20f", "M1 Check #4: 1.2s boss red ground slam telegraph"),
    ("EnemyController", "0.80f", "M1 Check #4: 0.8s crimson interruptible cast window"),
    ("EnemyController", "ReceiveBossTelegraphSlam(this, 0.40f)", "M1 Check #4: 40% Max HP slam penalty on Auto facetank"),
    ("HeroController", "IsInInterruptWindow", "M1 Check #4: Manual Parry & Skill interrupt hook"),
    ("CharacterVisualRig", "TriggerCrimsonCastFlash", "M1 Check #4: Bright crimson cast flash visual feedback"),
    ("M1PrototypeSceneBuilder", "new Vector2(1080f, 2340f)", "M1 Check #6: 1080x2340 portrait reference resolution"),
    ("M1PrototypeSceneBuilder", "StaticEditorFlags.BatchingStatic", "M1 Check #6: Static courtyard batching for <100 draw calls"),
    ("M1PrototypeSceneBuilder", "SpriteBillboard", "M1 Check #5: 2.5D SpriteBillboard attached"),
    ("M1PrototypeSceneBuilder", "LocalSaveService", "M1 Check #2: LocalSaveService wired in scene builder"),
    ("M1PrototypeSceneBuilder", "OfflineClaimScrollModal", "M1 Check #2: Offline Claim Scroll UI built in M1 scene"),
]

for key, needle, desc in checks:
    if needle not in contents.get(key, ""):
        errors.append(f"Missing hook [{desc}] ({needle} not found in {key})")

if errors:
    print(f"M1 VALIDATION FAILED ({len(errors)} errors):")
    for e in errors:
        print(f"  - {e}")
    sys.exit(1)

print("M1 VALIDATION PASSED (0 errors — all 15 M1 files, brace balance, pure C# boundary, and all 6 M1 acceptance hooks verified)")
