# MURIM RISE — M2 QUIET VILLAGE VERTICAL SLICE SPEC (ANTIGRAVITY EDITION)

## 1. Purpose & Agent-Friendly Unity Setup
This specification defines **Milestone 2 (M2): Quiet Village Vertical Slice** for **Murim Rise**. It upgrades the M1 prototype into a complete, polished **20–30 minute playable vertical slice** in **Unity 6 (3D URP)**—featuring the 5-tab portrait UI shell, faction-reactive ink-wash themes, 3 enemies + 1 regional boss, both playable Faction Entry Trials, the first *Heaven Usurping* lore lead, and the Offline Claim Scroll.

### Mandatory Antigravity + Unity Setup
1. **Enable Unity MCP Server:** Turn on `Project Settings > AI > Unity MCP Server` and connect it in Antigravity's `Manage MCP Servers` panel so the agent can enter Play Mode, inspect hierarchies, run Unity Test Framework suites, and capture visual audit screenshots.
2. **No Hand-Edited Scene/Prefab YAML:** Never manually edit `.unity` or `.prefab` YAML files. All scene wiring, prefab generation, and `ScriptableObject` population must be executed via deterministic **C# Editor Builder scripts** (`[MenuItem("MurimRise/M2/...")]`).
3. **UI Toolkit (UXML/USS) for the 5-Tab Shell:** Build the entire portrait HUD, 5-tab navigation, Character/Inventory views, Faction Trial modals, and Offline Claim Scroll in plain-text `.uxml` and `.uss`. Reserve uGUI strictly for world-space floating combat text.
4. **Zero Duplicated Formulas:** All Qi/sec, sub-stage costs, CP, and combat damage math must call `Shared/MurimRise.Core`.
5. **Interface-First Persistence (`IGameBackend`):** Route every state mutation (`Sync`, `OfflineClaim`, `Refine`, `Equip`, `CompleteTrial`) through `IGameBackend` (backed by `LocalSaveService` in M2, swapped 1-for-1 with `HttpBackendService` in M3).

---

## 2. Unity Folder Layout (M2 Expansion)
```text
Assets/_MurimRise/
├── Editor/
│   ├── M2_ContentGenerator.cs        # Generates Quiet Village SOs (enemies, weapons, pills, clues)
│   └── M2_SceneBuilder.cs            # Builds/updates M2_QuietVillage.unity deterministically
├── ScriptableObjects/
│   ├── QuietVillage/
│   │   ├── Enemies/                  # VillageRogue, ForestBoar, BanditScout, BanditChief
│   │   ├── Equipment/                # IronSword, TrainingSaber
│   │   ├── Consumables/              # QiGatheringPill, CalmingPill
│   │   └── Lore/                     # Clue01_PoisonedLedger.asset
├── UI/
│   ├── UXML/
│   │   ├── PortraitHud.uxml          # 6-zone portrait layout + Safe Area container
│   │   ├── OfflineClaimScroll.uxml   # Ink-wash offline summary modal
│   │   ├── CharacterPanel.uxml       # 4 pillars, weapon equip, live CP
│   │   ├── FactionTrialModal.uxml    # Letter of Merit vs. Blood Crucible selector
│   │   └── StubTabPanels.uxml        # Clean M4–M6 placeholders (Pavilion, Org, World)
│   └── USS/
│       ├── BaseLayout.uss            # Portrait zones (10% / 48% / 12% / 18% / 12%), 14pt+ typography
│       ├── Theme_Unaffiliated.uss    # Weathered Ink & Bronze (Quiet Village default)
│       ├── Theme_Orthodox.uss        # Jade & Gold calligraphy accents
│       └── Theme_Cult.uss            # Obsidian & Crimson brushstrokes
├── Scripts/
│   ├── UI/
│   │   ├── ThemeManager.cs           # Swaps USS theme stylesheets at runtime
│   │   ├── PortraitHudPresenter.cs   # Binds PlayerState & MurimRise.Core to UXML
│   │   ├── OfflineClaimPresenter.cs  # Displays Offline Claim Scroll & invokes IGameBackend
│   │   └── FloatingCombatText.cs     # World-space damage numbers (White/Gold/Violet/Crimson)
│   ├── Content/
│   │   ├── QuietVillageLoopManager.cs # Enemy wave cycling, loot drops, Bandit Chief spawn
│   │   └── FactionEntryTrialManager.cs # Letter of Merit (Orthodox) & Blood Crucible (Cult)
└── Tests/
    ├── EditMode/                     # M2_ThemeAndFormattingTests.cs, M2_EquipmentCpTests.cs
    └── PlayMode/                     # M2_FactionTrialFlowTests.cs, M2_OfflineClaimTests.cs
```

---

## 3. ScriptableObject Schemas (Art-Swap Ready)
Every visual asset (sprite, bust portrait, VFX prefab) is referenced strictly via `ScriptableObject` fields so placeholder art can be swapped for final Manhwa + Ink-Wash assets without changing C# code.

| ScriptableObject | Required Fields | M2 Quiet Village Assets |
| :--- | :--- | :--- |
| `EnemyConfigSO` | `enemyId`, `displayName`, `isBoss`, `maxHp`, `atk`, `def`, `silverDropMin/Max`, `lootTable`, `spriteAsset`, `telegraphRadius`, `telegraphDuration`, `interruptWindowDuration` | `VillageRogue`, `ForestBoar`, `BanditScout`, `BanditChief` (Boss) |
| `WeaponConfigSO` | `weaponId`, `displayName`, `weaponFamily`, `rarity`, `bonusAtk`, `bonusCritRate`, `iconSprite`, `weaponSprite`, `inkVfxPrefab` | `IronSword` (+18 ATK), `TrainingSaber` (+22 ATK, +3% Crit) |
| `ConsumableConfigSO` | `itemId`, `displayName`, `consumableType` (`BreakthroughPill` / `CalmingPill`), `iconSprite` | `QiGatheringPill`, `CalmingPill` |
| `LoreClueConfigSO` | `clueId`, `title`, `summaryText`, `factionTag`, `portraitSprite` | `Clue01_PoisonedLedger` (First *Heaven Usurping* lead) |

---

## 4. Portrait UI Layout & Faction-Reactive USS Tokens

### Portrait Screen Anatomy (`1080 × 2340` Reference, Safe Area Compliant)
| Zone | Height | Contents |
| :--- | :--- | :--- |
| **Top Status Bar** | `10%` | High-res 2D bust portrait slot + VIP badge, Martial Realm, live CP (`K/M/B`), Silver & Jade wallet |
| **Event & Deal Ribbon** | Overlay | Thin Regional Truce Meter at top-center; collapsible side icon for Deals/Passes |
| **2.5D Live Viewport** | `48%` | Transparent pass-through (`picking-mode: ignore` except floating joystick touch zone) |
| **Combat & Control Strip** | `12%` | 3–4 active skill buttons, glowing **Refine / Breakthrough** button, toggles for **Auto-Move**, **Auto-Skills**, **2x/3x Speed** |
| **Quick-Action & Chat Bar** | `18%` | Qi/sec readout, active quest / *Heaven Usurping* clue tracker, Offline Claim chest icon, 2-line collapsible chat |
| **Bottom Navigation Bar** | `12%` | 5 thumb-zone tabs: **Character**, **Pavilion**, **Arena (Center)**, **Organization**, **World** + top-right slide-out drawer |

### Faction-Reactive USS Theme Tokens
Define CSS custom properties in `:root` across three swappable `.uss` files:

| Token | `Theme_Unaffiliated.uss` (Quiet Village) | `Theme_Orthodox.uss` (Jeongpa) | `Theme_Cult.uss` (Ma-Gyo) |
| :--- | :--- | :--- | :--- |
| `--bg-panel` | `#1C1A17` (Weathered Ink) | `#141F1C` (Deep Jade Slate) | `#161012` (Obsidian Ink) |
| `--accent-primary` | `#B08D57` (Aged Bronze) | `#2E8B6E` (Imperial Jade) | `#B81D24` (Blood Crimson) |
| `--accent-secondary` | `#D8C7A6` (Parchment) | `#D4AF37` (Calligraphy Gold) | `#E05A47` (Ember Brush) |
| `--text-primary` | `#F2ECE1` | `#F4F7F5` | `#F5EBEB` |

---

## 5. Quiet Village Progression & Faction Entry Trials
1. **Body Tempering Arc (Early → Peak):** Player farms the 3 Quiet Village enemies, equips dropped starter weapons (`IronSword` / `TrainingSaber`) in the **Character** tab to raise CP, refines sub-stages using M0 costs, and defeats the **Quiet Village Bandit Chief** (featuring a `1.2s` red ground slam telegraph and `0.8s` red-flash interruptible cast).
2. **First *Heaven Usurping* Clue:** Upon reaching **Third-Rate Warrior**, a dialogue/clue modal triggers—introducing Orthodox and Cult recruiters investigating a poisoned ledger found on the Bandit Chief (`Clue01_PoisonedLedger`).
3. **Faction Entry Trials (Both Playable):**
   * **Orthodox Alliance (*The Letter of Merit*):** Complete 3 Quiet Village defense bounties + defeat the **Bandit Chief** → grants **Recommendation Seal**, sets faction to `Orthodox`, and swaps UI to `Theme_Orthodox.uss`.
   * **Heavenly Demon Cult (*The Blood Crucible*):** Survive a **60-second solo 2.5D survival trial** (or defeat a Cult Enforcer) with **healing pills explicitly disabled** → sets faction to `Cult` and swaps UI to `Theme_Cult.uss`.

---

## 6. The 5 Antigravity Prompt Blocks (Execute Sequentially)
**Usage Rule:** Run Antigravity in **Planning Mode** with Unity MCP connected. Do not advance to the next pass until Unity compiles cleanly and all EditMode/PlayMode tests for the current pass are green.

### Prompt 1 — Quiet Village Data & Editor Content Pipeline
```text
Read murim_rise_m2_vertical_slice_spec.md. Execute PASS 1 only.
1. Create the ScriptableObject classes in Assets/_MurimRise/Scripts/Content/: EnemyConfigSO, WeaponConfigSO, ConsumableConfigSO, and LoreClueConfigSO (keeping all sprite/portrait/VFX references art-swap ready).
2. Create an Editor script Assets/_MurimRise/Editor/M2_ContentGenerator.cs with [MenuItem("MurimRise/M2/Generate Quiet Village Assets")] that deterministically creates and saves:
   - Enemies: VillageRogue, ForestBoar, BanditScout, and BanditChief (Boss with 1.2s slam telegraph & 0.8s interrupt window)
   - Weapons: IronSword (+18 ATK) and TrainingSaber (+22 ATK, +3% Crit)
   - Consumables: QiGatheringPill and CalmingPill
   - Lore: Clue01_PoisonedLedger
3. Write an EditMode test verifying all generated assets load cleanly and have valid non-zero stats. Never hand-edit YAML.
```

### Prompt 2 — 5-Tab Portrait UI Shell & Faction-Reactive Themes
```text
Execute PASS 2 of murim_rise_m2_vertical_slice_spec.md using Unity UI Toolkit (UXML/USS).
1. Create BaseLayout.uss and PortraitHud.uxml matching the 6 portrait zones (Top Status 10%, Event Ribbon overlay, 2.5D Viewport 48% pass-through, Combat Strip 12%, Quick-Action/Chat 18%, Bottom Nav 12% with 5 tabs: Character, Pavilion, Arena, Organization, World) wrapped in a Safe Area container for 1080x2340 portrait screens.
2. Create Theme_Unaffiliated.uss, Theme_Orthodox.uss, and Theme_Cult.uss using the exact color tokens in Section 4, plus ThemeManager.cs to swap themes at runtime.
3. Build PortraitHudPresenter.cs binding live Realm, Qi/sec, CP (formatted K/M/B), Silver, Jade, and Refine/Auto toggles from MurimRise.Core and IGameBackend.
4. Add EditMode tests verifying K/M/B number formatting and ThemeManager stylesheet switching.
```

### Prompt 3 — Quiet Village Combat Loop, Drops & Equipment
```text
Execute PASS 3 of murim_rise_m2_vertical_slice_spec.md.
1. Implement QuietVillageLoopManager.cs to cycle through VillageRogue, ForestBoar, and BanditScout, dropping Silver and starter weapons (IronSword / TrainingSaber), and spawning the BanditChief boss on demand or after wave completion.
2. Wire CharacterPanel.uxml so players can equip/unequip weapons and immediately see ATK, CritRate, and CP recalculate via MurimRise.Core.CombatMath.
3. Implement world-space FloatingCombatText.cs with color-coded feedback (White normal, Gold crit, Violet poison, Crimson lifesteal).
4. Add PlayMode tests verifying enemy defeat awards Silver/loot and equipping a weapon increases CP accurately.
```

### Prompt 4 — Faction Entry Trials & First Heaven Usurping Lead
```text
Execute PASS 4 of murim_rise_m2_vertical_slice_spec.md.
1. Implement FactionEntryTrialManager.cs and FactionTrialModal.uxml.
2. Trigger Clue01_PoisonedLedger popup when the player reaches Third-Rate Warrior.
3. Implement both playable Faction Entry Trials:
   - Orthodox Alliance (The Letter of Merit): tracks 3 village defense bounties + BanditChief defeat -> awards Recommendation Seal and switches ThemeManager to Theme_Orthodox.uss.
   - Heavenly Demon Cult (The Blood Crucible): 60-second solo 2.5D survival trial with healing pills disabled -> awards Cult entry and switches ThemeManager to Theme_Cult.uss.
4. Write PlayMode tests verifying both trial completion paths, healing-pill lockout during Blood Crucible, and automatic UI theme switching.
```

### Prompt 5 — Offline Claim Scroll, Scene Builder & MCP Visual Audit
```text
Execute PASS 5 of murim_rise_m2_vertical_slice_spec.md.
1. Create OfflineClaimScroll.uxml and OfflineClaimPresenter.cs displaying time away, capped seconds, efficiency %, Qi earned, and a Claim button routed through IGameBackend (plus a debug "+4 Hours Offline" trigger).
2. Create Assets/_MurimRise/Editor/M2_SceneBuilder.cs ([MenuItem("MurimRise/M2/Build Quiet Village Scene")]) to assemble M2_QuietVillage.unity cleanly with the 3D URP courtyard, warm point-light lanterns, URP Lit sprite shader, soft contact shadows, and PortraitHud UIDocument.
3. Run a Unity MCP Play Mode visual audit at 1080x2340 portrait resolution: verify Safe Area alignment, 14pt+ text legibility, no HUD overlap over the 48% 2.5D arena, and confirm the scene stays under 100 draw calls at 60 FPS.
```