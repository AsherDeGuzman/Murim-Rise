# MURIM RISE — M1 UNITY 6 2.5D CORE PROTOTYPE ARCHITECTURE

## 1. Unity 6 Project Setup & Baseline
* **Recommended Version:** **Unity 6.3 LTS** (supported through December 2027) for maximum live-service stability, or **Unity 6.6** for Native Dictionary Serialization and Fast Enter Play Mode ahead of Unity 6.7 LTS.
* **Template:** **Universal 3D (URP)** — configured for **Mobile (iOS/Android)** in **Portrait** orientation (`1080 × 2340` reference resolution).
* **Essential Packages:**
  * `Input System` (Enhanced Touch API for the floating joystick)
  * `Universal RP` (3D URP + Shader Graph for lit sprites and ink-wash VFX)
  * `2D Animation` (modular skeletal rigging for the 4–5 head placeholder rig)
  * `TextMeshPro` (crisp mobile UI text)

---

## 2. Folder & Assembly Architecture (M3-Ready)
Split pure game math from Unity `MonoBehaviour` code on Day 1 so `MurimRise.Core` can be shared directly with the **ASP.NET Core (C#)** backend in M3 with zero rewrites.

```text
Assets/
└── _MurimRise/
    ├── Core/                  # Pure C# Assembly (NO UnityEngine references!)
    │   ├── Formulas/          # QiFormula.cs, DamageFormula.cs, CpCalculator.cs
    │   ├── Models/            # PlayerState.cs, RealmData.cs, SkillData.cs
    │   └── Offline/           # OfflineRewardCalculator.cs
    ├── ScriptableObjects/     # Unity data assets mirroring M0 tables
    │   ├── Realms/            # RealmConfigSO.cs (9 Realms)
    │   ├── Skills/            # SkillConfigSO.cs (Starter Kits)
    │   └── Enemies/           # EnemyConfigSO.cs (1 Mob + 1 Trial Boss)
    ├── Scripts/
    │   ├── Combat/            # HybridMovementController.cs, CombatController.cs, BossTelegraph.cs
    │   ├── Cultivation/       # IdleCultivationManager.cs, BreakthroughTrialManager.cs
    │   ├── Rendering/         # SpriteBillboard.cs
    │   ├── Persistence/       # LocalSaveService.cs (swapped for HTTP API in M3)
    │   └── UI/                # PortraitHudController.cs, FloatingJoystickUI.cs, SafeAreaFitter.cs
    ├── Art/
    │   ├── Shaders/           # SG_URP_LitSprite.shadergraph, SG_InkSlash.shadergraph
    │   ├── Sprites/           # Placeholder hero + boss rigs
    │   └── Arena/             # 1 misty courtyard ground + lanterns
    └── Scenes/
        └── M1_Prototype.unity
```

---

## 3. 2.5D Scene Hierarchy & Rendering Setup

### Scene Hierarchy (`M1_Prototype.unity`)
```text
M1_Prototype
├── _Managers                  # GameBootstrap, IdleCultivationManager, BreakthroughTrialManager
├── CameraRig
│   └── MainCamera             # Pos (0, 11, -13), Rot (38°, 0, 0), FOV 26°
├── Environment_Courtyard      # Baked static 3D floor, stone walls, 2 warm point-light lanterns, mist particles
├── Actors
│   ├── Player                 # CharacterController + HybridMovementController + CombatController
│   │   ├── VisualRoot         # SpriteRenderer (URP Lit Sprite) + SpriteBillboard.cs
│   │   ├── ContactShadow      # Soft dark quad decal 0.02m above ground
│   │   └── InkVfxAnchor       # ParticleSystem / Shader Graph slash trails
│   └── EnemyPool              # 1 Bandit mob + 1 Gatekeeper Boss (with GroundTelegraph projector)
└── Canvas_PortraitHUD         # Scale With Screen Size (1080x2340, Match 0.5)
    └── SafeAreaPanel          # Top Status, 2.5D Touch Zone (Floating Joystick), Control Strip, Offline Scroll
```

### Framing the Upper 48% Viewport
Because portrait mobile HUDs occupy the bottom ~42% of the screen, offset the camera target slightly **downward on the Z-axis** (or adjust `MainCamera` lens shift Y) so the player and boss stay cleanly centered inside the **upper 48% live arena** without ducking behind the skill bar.

### Grounding 2D Sprites in 3D URP
* **URP Lit Sprite Shader:** Create a URP **Lit Shader Graph** with **Alpha Clipping** enabled (`Threshold: 0.5`), feeding the sprite texture into `Base Color` and a simple flat/beveled normal map into `Normal (Tangent Space)` so courtyard lanterns and Qi bursts realistically light the character's robes.
* **Shadows Without Artifacts:** Pair a **soft blob/contact shadow quad** directly under the character's feet with `Cast Shadows: TwoSided` only if directional ground shadows are desired—keeping draw calls well under the **~100 draw-call** mobile budget.

---

## 4. Core M1 Systems & Code Contracts

### A. Pure C# Math (`MurimRise.Core`)
```csharp
namespace MurimRise.Core
{
    public static class CultivationMath
    {
        public static double GetEffectiveQiPerSec(double baseQi, double dantianMult, double meridianMult, double vipCardMult, double decreeMult)
            => baseQi * (1.0 + dantianMult + meridianMult + vipCardMult + decreeMult);

        public static double GetSubStageCost(int realmIndex, int subStage)
            => 100.0 * System.Math.Pow(4.2, realmIndex - 1) * System.Math.Pow(1.45, subStage - 1);

        public static double CalculateOfflineQi(double qiPerSec, double secondsAway, double capHours, double efficiency = 0.85)
        {
            double clampedSeconds = System.Math.Min(System.Math.Max(0, secondsAway), capHours * 3600.0);
            return qiPerSec * clampedSeconds * efficiency;
        }
    }
}
```

### B. Hybrid Floating-Joystick Controller (`HybridMovementController.cs`)
1. **Default State (`AutoMove = true`):** AI moves the player into weapon range of the nearest enemy (or stands in the center meditating when idle).
2. **Instant Touch Override:** Attach a transparent `TouchZone` UI panel over the 48% 2.5D viewport. On `PointerDown`, spawn the floating joystick visual at the touch coordinates and immediately switch control to manual `Vector2` input mapped onto the 3D XZ plane.
3. **Smooth Auto-Resume:** On `PointerUp`, hide the joystick and start a **1.5-second grace timer**. If `AutoMove` is enabled and no new touch occurs, AI pathing smoothly resumes.

### C. Breakthrough Trial & Manual Skill Bonus (`BreakthroughTrialManager.cs`)
Build **one complete Gatekeeper Boss** to prove the **15–25% manual skill bonus** from M0:
* **Telegraphed Heavy Slam:** Projects a filling red circle/cone onto the 3D courtyard floor for `1.2s`. Facetanking on Auto-Move deals **40% Max HP**; dragging out with the floating joystick avoids all damage.
* **Parry / Interrupt Window:** Boss flashes bright crimson for `0.8s` before casting. Tapping a Parry/Interrupt skill (or manually timing Skill 1/2 with `AutoSkills = false`) cancels the cast and applies **`Exposed` (+30% damage taken for 2.5s)**.
* **Zero-RNG Outcome:** Winning advances the realm (e.g., *Body Tempering Peak → Third-Rate Early*) and swaps the sprite's ink-wash VFX tier. Losing triggers a **30-minute Meridian Recovery** timer (with a debug/Calming Pill instant-reset button) without touching stored Qi.

### D. Local Offline Persistence (`LocalSaveService.cs`)
Serialize `PlayerState` to JSON in `Application.persistentDataPath` storing `LastSavedUtcTicks`. On app launch (or via an Inspector **"Simulate +4 Hours Offline"** debug button), compute `OfflineQi` and display the **Offline Claim Scroll** UI.

---

## 5. M1 Prototype Acceptance Checklist
Do not move to M2 (Quiet Village Vertical Slice & final art) until all **6 checks** pass on a real phone or Unity Device Simulator:

1. **Idle Loop:** Qi ticks smoothly per second; tapping **Refine** advances Early → Mid → Late → Peak sub-stages using the exact M0 costs.
2. **Offline Claim:** Closing and reopening the app (or triggering the +4 hr debug button) displays the Offline Claim Scroll with accurate capped Qi.
3. **Hybrid Feel:** Dragging anywhere in the 2.5D arena spawns the floating joystick cleanly with one thumb, overrides auto-battle immediately, and resumes auto-move ~1.5s after release.
4. **Skill Bonus Proven:** A player at ~80% of the recommended CP loses the Gatekeeper Breakthrough Trial on pure Auto, but wins by manually dodging the red ground slam and landing the interrupt.
5. **Visual Proof:** The 2D placeholder sprite receives warm light from a 3D courtyard lantern and casts a clean ground contact shadow without clipping or z-fighting.
6. **Mobile Budget:** Runs at locked **60 FPS** under **~100 draw calls** with Safe Area anchors intact on a portrait phone aspect ratio.