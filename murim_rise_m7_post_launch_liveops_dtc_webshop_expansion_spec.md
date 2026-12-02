# MURIM RISE — M7 POST-LAUNCH LIVEOPS, DTC WEBSHOP & EXPANSION SPEC (ANTIGRAVITY EDITION)

## 1. Purpose & Scope

This specification defines **Milestone 7 (M7): Post-Launch LiveOps, DTC Webshop & Content Expansion** for **Murim Rise**. While Master Plan v2 establishes the core M0–M6 launch roadmap, M7 provides the live-service expansion layer required to sustain long-term retention, expand margins via a Direct-to-Consumer (DTC) webshop, deepen builds beyond the 2 starter skills per organization, and deliver the narrative climax of the **Heaven Usurping** conspiracy.

### Core M7 Deliverables
1. **Direct-to-Consumer (DTC) Webshop & Cross-Platform Wallet:** External web top-up portal (as outlined in Master Plan v2 Section 9) authenticated via game account ID / JWT link, offering bonus Jade (+10–15% web bonus) and VIP XP without platform store fees, synced instantaneously to the authoritative `currency_ledger`.
2. **Expanded Martial Mastery Trees & Seasonal Mythic Manuals:** Expands each of the 11 organizations beyond their launch kit (1 Passive + 2 Starter Skills) with unlockable **Tier-2 & Tier-3 Secret Arts**, meridian-linked passive nodes, and bi-weekly **Featured Limited Banner** rotations.
3. **High-Realm Regions & World Boss Roster:** Unlocks mid-to-endgame regions (**Black Wind Valley**, **Demon Mountain**, **Ancient Battlefield**, and the **Secret Summit** where the sabotaged duel occurred) alongside signature multi-phase bosses (*Black Python King*, *Iron Mountain Ape*, *Blood Moon Elder*, *Ancient Sword Spirit*).
4. **LiveOps Event Engine (1–2 Week Mini Event Passes & World Climax):** Server-configured event scheduler for rotating 1–2 week Mini Event Passes ($4.99–$9.99), double-drop weekends, and the multi-server/server-wide **Heaven Usurping Climax** raid uncovering the fate of the vanished Supreme Alliance Leader.

---

## 2. Non-Negotiable Engineering Guardrails
1. **Unified Ledger & Webshop Security:** DTC Webshop webhook fulfillment (Stripe / Xsolla / Paddle) MUST verify cryptographic webhook signatures, enforce `X-Idempotency-Key` / `provider_event_id` uniqueness, grant exact VIP XP (`$1 = 60 VIP XP`), and write to the same immutable `currency_ledger` as mobile IAPs.
2. **Zero-Client-Patch LiveOps Config:** Event schedules, bi-weekly Gacha banner rotations, drop tables, and Mini Event Pass reward tracks must be driven by versioned server JSON configs (`liveops_configs`) so new events launch without App Store / Play Store binary updates.
3. **Backward-Compatible Build Expansion:** New Tier-2/Tier-3 organization skills and meridian nodes must respect the M0 combat math (`CombatMath.cs`) and never invalidate existing Gacha Mythic manuals or paid Star-Up awakenings.
4. **Unity Editor & UI Toolkit Discipline:** Assemble all new M7 UI views (Event Hub, Mastery Tree, World Boss Raid HUD) in UI Toolkit (`.uxml`/`.uss`) and verify via EditMode/PlayMode tests and Unity MCP.

---

## 3. PostgreSQL Schema Extensions (EF Core)

| Table / Entity | Key Columns | Constraints & Notes |
| :--- | :--- | :--- |
| `webshop_orders` | `id (uuid PK)`, `player_id (uuid FK)`, `provider (Stripe/Xsolla)`, `provider_event_id (text unique)`, `sku_id (text)`, `usd_cents (int)`, `base_jade (bigint)`, `bonus_jade (bigint)`, `vip_xp_granted (bigint)`, `fulfilled_utc` | Unique `provider_event_id` prevents duplicate webhook fulfillment |
| `liveops_events` | `id (uuid PK)`, `event_key (text unique)`, `event_type (MiniPass/BannerRotation/BossRush/StoryClimax)`, `starts_utc`, `ends_utc`, `config_json (jsonb)`, `is_active (bool)` | Server-driven event calendar evaluated via `TimeProvider` |
| `player_event_progress` | `event_id (uuid FK)`, `player_id (uuid FK)`, `points (bigint)`, `has_premium_pass (bool)`, `claimed_tiers (jsonb)`, `updated_utc` | Composite PK `(event_id, player_id)` for 1–2 week Mini Event Passes |
| `player_mastery_nodes` | `player_id (uuid FK)`, `organization_id (text)`, `node_id (text)`, `rank (int)`, `unlocked_utc` | Composite PK `(player_id, organization_id, node_id)` for Tier-2/3 org skills |
| `world_boss_encounters` | `id (uuid PK)`, `boss_key (BlackPython/IronApe/BloodMoon/SwordSpirit/UsurperGrandmaster)`, `phase (int)`, `max_hp (bigint)`, `current_hp (bigint)`, `starts_utc`, `ends_utc`, `status (Active/Defeated/Expired)` | Supports multi-phase mechanics (poison pools, armor break, parry checks) |

---

## 4. Authoritative API Endpoint Contracts (M7)

All player endpoints require `Authorization: Bearer <jwt>` and `X-Idempotency-Key: <uuid>` on mutating `POST` routes.

### DTC Webshop & LiveOps Calendar
* `POST /api/webshop/webhook` — Unauthenticated external webhook endpoint secured via provider HMAC signature header. Validates `provider_event_id`, credits `base_jade + bonus_jade` and `vip_xp_granted` (`$1 = 60 VIP XP`) atomically inside `currency_ledger`, and triggers an in-game mailbox receipt.
* `GET /api/liveops/active` — Returns currently active events (1–2 week Mini Event Passes, Featured Limited Gacha rotations, bonus drop modifiers) and caller's progress.
* `POST /api/liveops/events/{eventKey}/claim` — Body: `{ "tier": 5 }`. Validates event points and `has_premium_pass` status, granting free and/or paid pass rewards atomically.

### Expanded Organization Mastery & World Bosses
* `GET /api/mastery/tree` — Returns the caller's active organization's expanded skill & meridian tree (Tier-1 launch kit + Tier-2/Tier-3 Secret Arts) and current node ranks.
* `POST /api/mastery/unlock` — Body: `{ "nodeId": "namgung_t2_sky_cleaver" }`. Validates realm prerequisite, consumes Technique Manuals / Refining Dust / Silver, and unlocks or upgrades the node (preserved cleanly across Sect Transfers/Betrayals if re-joined later).
* `GET /api/world-boss/active` — Returns active multi-phase World Boss (*Black Python King*, *Iron Mountain Ape*, *Blood Moon Elder*, *Ancient Sword Spirit*, or *Heaven Usurping Grandmaster*), active phase mechanics, and top damage rankings.
* `POST /api/world-boss/attack` — Body: `{ "encounterId": "<uuid>", "durationSeconds": 45.0, "totalDamageDealt": 240000, "mechanicChecksPassed": 3, "skillsCast": [...] }`. Verifies combat math + mechanic counters (e.g., Antidote active vs. Black Python King, timed parries vs. Ancient Sword Spirit), updates boss phase/HP, and records leaderboard contribution.

---

## 5. The 5 Antigravity Prompt Blocks (Execute Sequentially)

> **Usage Rule:** Feed one pass at a time into Antigravity. Do not advance to the next pass until `dotnet build` / `dotnet test` and Unity compilation/tests pass.

### Prompt 1 — Backend DTC Webshop Webhook & LiveOps Event Scheduler
```text
Read murim_rise_m7_liveops_expansion_spec.md. Execute PASS 1 only.
1. Add webshop_orders, liveops_events, and player_event_progress tables in Backend/MurimRise.Infrastructure.
2. Implement POST /api/webshop/webhook with HMAC signature verification, provider_event_id idempotency, bonus web Jade calculation, VIP XP grant ($1 = 60 XP), and atomic currency_ledger writes.
3. Implement GET /api/liveops/active and POST /api/liveops/events/{eventKey}/claim using TimeProvider for 1-2 week Mini Event Passes and bi-weekly banner schedules.
4. Write xUnit tests verifying webhook signature rejection, duplicate webhook idempotency, VIP level-up on web purchase, and Mini Event Pass tier claiming. Run `dotnet test` until green.
```

### Prompt 2 — Backend Expanded Organization Mastery Trees
```text
Execute PASS 2 of murim_rise_m7_liveops_expansion_spec.md.
1. In Shared/MurimRise.Core, extend the 11-organization catalog with Tier-2 and Tier-3 Secret Art nodes (preserving exact M0 balance scaling and realm gates).
2. Add player_mastery_nodes table and implement GET /api/mastery/tree and POST /api/mastery/unlock with atomic resource/manual deductions.
3. Ensure M4 Sect Transfer / Betrayal logic suspends non-active organization mastery nodes without deleting unlocked ranks so players never lose investment if they return.
4. Write xUnit tests covering node prerequisites, resource deductions, and cross-transfer mastery preservation. Run `dotnet test` until green.
```

### Prompt 3 — Backend Multi-Phase World Bosses & Heaven Usurping Climax
```text
Execute PASS 3 of murim_rise_m7_liveops_expansion_spec.md.
1. Add world_boss_encounters table and implement GET /api/world-boss/active and POST /api/world-boss/attack.
2. Support multi-phase boss transitions (100% -> 60% -> 25% HP) and mechanic counter verification (Antidote check for Black Python King, guard break for Iron Mountain Ape, parry count for Ancient Sword Spirit, and dual-faction Investigation Board clue check for the Heaven Usurping Grandmaster climax).
3. Write xUnit tests covering phase transitions, anti-cheat DPS validation, mechanic check bonuses, and climax reward distribution. Run `dotnet test` until green.
```

### Prompt 4 — Unity LiveOps Event Hub & Expanded Mastery Tree UI
```text
Execute PASS 4 of murim_rise_m7_liveops_expansion_spec.md in Unity 6.
1. Build the LiveOps Event Hub modal (accessible from the top Event & Deal Ribbon) in UI Toolkit (.uxml/.uss) displaying active 1-2 week Mini Event Passes, countdown timers, and free/premium track claims.
2. Expand the Character -> Martial Mastery view in UI Toolkit to render Tier-1, Tier-2, and Tier-3 organization skill nodes and equippable active skill loadouts.
3. Add PlayMode/EditMode tests and Unity MCP visual checks verifying pass claims and skill loadout swapping.
```

### Prompt 5 — Unity Endgame Regions, Multi-Phase World Bosses & Climax Audit
```text
Execute PASS 5 of murim_rise_m7_liveops_expansion_spec.md in Unity 6.
1. Add ScriptableObject configs and Editor builders ([MenuItem("MurimRise/M7/Generate Expansion Assets")]) for Black Wind Valley, Demon Mountain, Ancient Battlefield, Secret Summit, and the 5 multi-phase World Bosses.
2. Build the World Boss Raid HUD overlay (multi-bar HP, active phase mechanic indicator, parry/antidote prompt) and the Heaven Usurping Climax finale cut-in modal.
3. Run a Unity MCP Play Mode visual audit at 1080x2340 portrait resolution confirming 60 FPS performance, Safe Area compliance, and faction-reactive theme integrity.
```