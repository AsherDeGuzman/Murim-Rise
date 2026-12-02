# MURIM RISE — M4 ALL 11 ORGANIZATIONS & BETRAYAL SPEC (ANTIGRAVITY EDITION)

## 1. Purpose & Architecture Overview

This specification defines **Milestone 4 (M4): All 11 Organizations & Betrayal** for **Murim Rise**. It expands the M2/M3 foundation so players can browse all **11 launch organizations** (7 Orthodox Alliance sects/clans, 4 Heavenly Demon Cult halls), pass their unique **Entry Requirements**, equip their **1 Passive Trait + 2 Starter Skills** on a shared 2D skeletal rig with shader-driven VFX palettes, and execute **Sect Transfers** or **Cross-Faction Betrayals** (complete with the 2.5D Escape Gauntlet and Oathbreaker Bounty).

### Dual-Stack Scope (Backend + Unity 6)

* **Shared (`Shared/MurimRise.Core`):** Organization enums, 11-org starter kit configs (exact M0 multipliers/cooldowns), Betrayal rules, and DTOs.

* **Authoritative Backend (`Backend/`):** Organization membership, contribution/rank progression, Entry Trial verification, Sect Transfer / Faction Betrayal state machine, Oathbreaker Bounty registry, and War Week / Leadership lockouts.

* **Unity 6 Client (`UnityClient/`):** Shared 4–5 head 2D skeletal rig with modular robe/weapon swappers, URP Shader Graph faction VFX palette tinting, Recruitment Hall & Organization Hub UI (UI Toolkit), and the 2.5D Escape Gauntlet encounter.

## 2. Non-Negotiable Guardrails

1. **Zero Content Bloat (Shared Rig Mandate):** All 11 organizations MUST share a single base 2D skeletal rig. Differentiate organizations exclusively via modular robe/weapon sprite swaps and a single URP Shader Graph (`SG_InkSlash_Modular.shadergraph`) driven by per-organization color palettes.

2. **Paid Progress Protection (Hard Rule):** Switching organizations or defecting factions must **NEVER** delete or reduce Martial Realm, Internal Energy, Meridians, Equipment, VIP Tier, or any Gacha Manuals / Mythic Weapons. Only `organization_rank` resets to `OuterDisciple` / `Initiate`, unspent clan tokens convert to Silver at a 50% penalty, and the previous organization's 2 starter skills lock until the new organization's entry test is passed.

3. **Anti-Abuse Lockouts:** Cross-faction betrayal is strictly rejected (`403 Forbidden`) during **War Week (Week 3)** and **Resolution Week (Week 4)**, or if the player holds an active **Alliance Leader, Heavenly Demon, Clan Master, or Demon Lord** title without abdicating first.

4. **Deterministic Unity Builds:** Never hand-edit `.unity` or `.prefab` YAML. Generate all 11 `OrganizationConfigSO` assets and skill presets via C# Editor scripts (`[MenuItem("MurimRise/M4/...")]`).

## 3. PostgreSQL Schema Expansion (EF Core)

| Table | Key Columns | Constraints & Notes | 
| ----- | ----- | ----- | 
| `player_org_memberships` | `player_id` (uuid PK/FK), `faction` (Unaffiliated/Orthodox/Cult), `org_id` (text null), `org_rank` (int, 1=Outer/Initiate..5=Elder/General), `contribution_tokens` (bigint), `joined_utc`, `transfer_cooldown_until_utc`, `betrayal_cooldown_until_utc`, `is_leadership_holder` (bool) | Tracks active org, rank, and separate cooldowns for Transfer (7–14d) vs. Betrayal (30d) | 
| `org_entry_trials` | `id` (uuid PK), `player_id` (uuid FK), `target_org_id` (text), `status` (Active/Passed/Failed), `started_utc`, `completed_utc` | Authoritative record of passed organization initiation tests | 
| `oathbreaker_bounties` | `id` (uuid PK), `target_player_id` (uuid FK), `former_faction` (Orthodox/Cult), `expires_utc`, `times_hunted` (int), `is_active` (bool) | Active for 3–7 days post-defection; opt-in Rivalry Bounty board without risking idle progress | 
| `betrayal_escape_sessions` | `id` (uuid PK), `player_id` (uuid FK), `from_faction`, `to_faction`, `started_utc`, `expires_utc`, `status` (Active/Escaped/Failed) | Tracks the 2.5D Escape Gauntlet against former sect Enforcers | 

## 4. All 11 Organizations — Launch Config Matrix

Every organization launches with **1 Passive Trait + 2 Starter Skills** (exact M0 balance) and a distinct **VFX Palette** for `SG_InkSlash_Modular.shadergraph`:

### Orthodox Alliance (7 Sects & Clans)

| Org ID | VFX Palette (Primary / Accent) | Entry Requirement | Passive + 2 Starter Skills | 
| ----- | ----- | ----- | ----- | 
| `namgung` | Electric Cyan `#38BDF8` / White | Sword Lv. 3 + 3 timed parries in 1v1 duel | *Sword Intent* (+40% every 4th hit) / **Azure Thrust** (6s, 190%) / **Heavenly Thunder Slash** (16s, 340%, +30% vs. staggered) | 
| `mount_hua` | Plum Pink `#F472B6` / Ink Black | Sword Lv. 3 + timed incense speed-trial | *Plum Velocity* (+12% ASPD; crits -0.5s S1 CD) / **Falling Petals** (6s, 3x65%) / **Plum Blossom Flurry** (15s, 6x55% + 2s speed) | 
| `wudang` | Jade Teal `#2DD4BF` / Gold | Min Qi threshold + counter-stance duel | *Taiji Flow* (+10% Qi regen; 15% reflect) / **Circular Deflect** (7s, 150% + 2s parry) / **Yin-Yang Reversal** (16s, 260% + -20% enemy ATK) | 
| `shaolin` | Temple Gold `#F59E0B` / Bronze | Min HP threshold + endure 30s vs. iron-staff monk | *Vajra Body* (+15% Max HP, +10% DEF) / **Arhat Palm** (7s, 160% + knockback) / **Golden Bell Ward** (18s, 25% HP shield + 200% AoE) | 
| `tang` | Venom Violet `#A855F7` / Jade | Hidden Weapon Lv. 3 + brew Basic Antidote/Poison | *Venom Craft* (Poison 3% ATK/s, 5 stacks) / **Hidden Needle Fan** (6s, 3x60% + 2 Poison) / **Venom Mist Trap** (15s, 4s zone, 45%/s + 20% Slow) | 
| `zhuge` | Astral Indigo `#6366F1` / Gold | 2.5D Formation Array puzzle + min Insight | *Tactician's Eye* (+10% Skill Haste party) / **Feather Fan Gust** (7s, 170% AoE pull) / **Eight Trigrams Array** (18s, 6s zone, +20% ATK / -15% enemy DEF) | 
| `beggars` | Amber Dust `#D97706` / Slate | Fist/Palm Lv. 3 + 3 Quiet Village scouting missions | *Vagabond Step* (+15% Move Speed, +8% Evasion) / **Dog-Beating Sweep** (6s, 175% + Interrupt) / **Dragon Subduing Palm** (16s, 310% + Armor Break) | 

### Heavenly Demon Cult (4 Demon Halls)

| Org ID | VFX Palette (Primary / Accent) | Entry Requirement | Passive + 2 Starter Skills | 
| ----- | ----- | ----- | ----- | 
| `blood_demon` | Blood Crimson `#DC2626` / Black | Clear duel after dropping below 30% HP | *Bloodlust* (+8% Lifesteal; up to +20% ATK at low HP) / **Crimson Rend** (6s, 185% + 25% heal) / **Blood Sea Wave** (16s, 300% + 120% Bleed) | 
| `shadow_demon` | Abyssal Purple `#7E22CE` / Silver | Manually evade 5 telegraphed strikes without hit | *Phantom Step* (+10% Crit; manual dodge = next hit Crit) / **Shadow Blink** (7s, teleport 195%) / **Thousand Shadows Cut** (15s, 330% + 2s stealth) | 
| `asura_demon` | Ember Scarlet `#EA580C` / Charcoal | Saber/Spear Lv. 3 + break enemy guard gauge | *Relentless Might* (+12% Heavy DMG; +20% guard shred) / **Asura Cleave** (7s, 210% arc) / **Annihilation Slam** (16s, 360% + 2s stun) | 
| `nether_demon` | Spectral Green `#10B981` / Obsidian | 3 Forbidden Lore Fragments + Qi Deviation trial | *Soul Rot* (Curse: -10% heal, +10% DoT taken) / **Wraith Bolt** (6s, 165% + spread Curse) / **Nether Corruption** (16s, 5s zone, 60%/s + Qi drain) | 

## 5. Authoritative API Endpoints (M4 Additions)

All mutating `POST` endpoints require `Authorization: Bearer <jwt>` and `X-Idempotency-Key: <uuid>`.

* `GET /api/organizations` — Returns all 11 organizations, their requirements, starter kits, and whether the player meets prerequisites.

* `POST /api/organizations/{orgId}/trial/start` — Validates faction alignment and prerequisites (weapon level / stat / quest), creates an `org_entry_trials` session.

* `POST /api/organizations/{orgId}/trial/complete` — Verifies trial completion (reusing M3 `CombatVerifier` for combat trials), assigns `org_id`, sets `org_rank = 1`, unlocks the 1 Passive + 2 Starter Skills.

* `POST /api/organizations/transfer` — Body: `{ "targetOrgId": "namgung", "paymentMethod": "Merit|Jade" }`. Validates same-faction target, cooldown expired, consumes **Severance Edict**, resets rank to 1, converts unspent tokens to Silver (50% penalty), sets 7–14d cooldown.

* `POST /api/organizations/betray/start` — Validates **not** War/Resolution Week, not holding active leadership, 30d cooldown expired, consumes **Apostate's Blood Oath** (waived/discounted if defecting to underdog faction), creates a `betrayal_escape_sessions` row.

* `POST /api/organizations/betray/complete` — Verifies Escape Gauntlet victory, flips `faction`, preserves all paid/core progress + old *Heaven Usurping* clues, creates a 5-day `oathbreaker_bounties` record, and returns updated state so Unity flips the UI theme immediately.

* `GET /api/bounties/oathbreakers` — Returns active opt-in Oathbreaker targets for the player's faction.

## 6. The 5 Antigravity Prompt Blocks (Execute Sequentially)

**Usage Rule:** Execute one pass at a time. Confirm `dotnet test` (Passes 1–2) and Unity EditMode/PlayMode tests + MCP audit (Passes 3–5) are green before advancing.

### Prompt 1 — Shared 11-Org Configs & Backend Membership/Entry Trials

```
Read murim_rise_m4_organizations_betrayal_spec.md. Execute PASS 1 only.
1. In Shared/MurimRise.Core, add OrganizationId enum, OrganizationConfig catalog for all 11 organizations (exact M0 passives, 2 starter skills, cooldowns, multipliers, VFX hex palettes, and entry requirements), and M4 request/response DTOs.
2. In Backend/MurimRise.Infrastructure, add EF Core migrations for player_org_memberships, org_entry_trials, oathbreaker_bounties, and betrayal_escape_sessions.
3. Implement GET /api/organizations, POST /api/organizations/{orgId}/trial/start, and POST /api/organizations/{orgId}/trial/complete (reusing M3 CombatVerifier).
4. Write xUnit integration tests verifying prerequisite validation, joining Orthodox vs. Cult organizations, and unlocking starter kits. Run `dotnet test` until green.

```

### Prompt 2 — Backend Sect Transfer, Cross-Faction Betrayal & Guardrails

```
Execute PASS 2 of murim_rise_m4_organizations_betrayal_spec.md.
1. Implement POST /api/organizations/transfer (same-faction Severance Edict, 7-14d cooldown, rank reset to 1, 50% token-to-Silver conversion).
2. Implement POST /api/organizations/betray/start, POST /api/organizations/betray/complete, and GET /api/bounties/oathbreakers:
   - Enforce War Week (Week 3) & Resolution Week (Week 4) lockout and active leadership lockout.
   - Apply underdog population discount when defecting to the smaller faction.
   - Guarantee Paid Progress Protection: Realm, Qi, Meridians, Equipment, VIP, and all Gacha Manuals/Weapons remain untouched; old Heaven Usurping clues persist.
   - Register a 5-day Oathbreaker Bounty on the former faction's board.
3. Write xUnit tests for War Week lockout, leadership lockout, paid-progress preservation, and Oathbreaker Bounty creation. Run `dotnet test` until green.

```

### Prompt 3 — Unity Shared 2D Skeletal Rig, Modular Swapper & Shader VFX

```
Execute PASS 3 of murim_rise_m4_organizations_betrayal_spec.md in Unity 6.
1. Create OrganizationConfigSO and Editor generator Assets/_MurimRise/Editor/M4_OrganizationGenerator.cs ([MenuItem("MurimRise/M4/Generate 11 Organizations")]) mirroring Shared/MurimRise.Core.
2. Build ModularCharacterAppearance.cs attached to the shared 4-5 head 2D skeletal rig so swapping OrganizationConfigSO updates robe/weapon sprite attachments and sets primary/accent color properties on SG_InkSlash_Modular.shadergraph via MaterialPropertyBlock (zero material duplication).
3. Implement OrganizationSkillExecutor.cs supporting all 11 starter kits (passives, dashes, ground zones, shields, lifesteal, interrupts).
4. Add EditMode tests verifying all 11 OrganizationConfigSOs load cleanly and apply distinct VFX palettes without breaking the shared rig.

```

### Prompt 4 — Organization Hub & Recruitment Hall UI (UI Toolkit)

```
Execute PASS 4 of murim_rise_m4_organizations_betrayal_spec.md using Unity UI Toolkit (UXML/USS).
1. Replace the M2 Organization stub tab with OrganizationHub.uxml containing:
   - Recruitment Hall: browse all faction-eligible organizations, inspect entry requirements, and preview signature 2.5D ink-wash skill animations before committing.
   - Member Hub: display current Organization Rank (Outer Disciple/Initiate to Elder/General), contribution tokens, shared facility bonuses, and Contribution Shop.
   - Betrayal & Transfer Hall: clear side-by-side modal for Sect Transfer vs. Cross-Faction Betrayal showing cooldowns, War Week lock status, and the Paid Progress Protection guarantee.
2. Wire all actions through IGameBackend (supporting both LocalSaveService and HttpBackendService).
3. Add PlayMode tests verifying Recruitment Hall filtering by faction and Transfer/Betrayal confirmation flows.

```

### Prompt 5 — 2.5D Escape Gauntlet, Oathbreaker UI & MCP Visual Audit

```
Execute PASS 5 of murim_rise_m4_organizations_betrayal_spec.md.
1. Build EscapeGauntletManager.cs: a solo 2.5D trial where former sect Enforcers ambush the defecting player at the sect gates, requiring manual floating-joystick movement and skill timing to escape.
2. On Escape Gauntlet victory, call POST /api/organizations/betray/complete, trigger ThemeManager to flip the UI theme (Theme_Orthodox.uss <-> Theme_Cult.uss), display the "Apostate" title badge, and populate the World tab's Oathbreaker Bounty list.
3. Run a Unity MCP Play Mode audit at 1080x2340 portrait resolution verifying:
   - Smooth 11-org appearance & VFX palette swaps under 100 draw calls at 60 FPS.
   - Clean UI theme flip upon Betrayal with Safe Area compliance intact.

```