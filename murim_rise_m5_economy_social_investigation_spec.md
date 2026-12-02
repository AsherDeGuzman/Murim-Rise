# MURIM RISE — M5 ECONOMY, SOCIAL & INVESTIGATION SPEC (ANTIGRAVITY EDITION)

## 1. Purpose & Scope
This specification defines **Milestone 5 (M5): Economy, Social & Investigation** for **Murim Rise**. It bridges the authoritative ASP.NET Core backend and the Unity 6 + UI Toolkit client across **5 sequential passes** tailored for Antigravity, bringing together crafting, player trading with anti-RMT protection, co-op boss encounters, and the **Heaven Usurping** conspiracy investigation.

### Core M5 Deliverables
1. **Three Streamlined Crafting Stations:**
   * **Alchemy Furnace:** Breakthrough Pills, Calming Pills, combat buffs, poisons & antidotes (with Herbalism folded into idle gathering/scouting and Poison folded into Alchemy).
   * **Blacksmith Forge:** Armor, accessories, affix reroll scrolls, and **Refinement Stones**.
   * **Formation Workshop:** Personal Qi-boost arrays, 2.5D stronghold traps, and **Supply Line War Kits**.
2. **The Martial Exchange (Marketplace) & Anti-RMT Guardrails:**
   * **Two-Tier Currency Flow:** Common mats/starter gear trade in **Silver**; rare boss drops, high-roll crafted armor, and top Breakthrough Pills trade in **Market Jade** (unbound Jade). **VIP XP is earned strictly from real-money top-ups**, never Marketplace trades.
   * **Anti-RMT Protection:** Dynamic price bands (±30–50% of rolling 7-day average), anonymous lowest-price-first listings (no direct 1-on-1 trade), **Bind-on-Purchase** (1-trade rule), bound-item listing rejection, and a **Third-Rate + Faction Trial** selling gate.
3. **Co-Op Expeditions & Boss Hunts:** Shared-world/party boss encounters with contribution-based rewards and organization synergies.
4. ***Heaven Usurping* Investigation Board:** Asymmetric clues across Orthodox Alliance (doctored council records, missing poison ledgers) and Heavenly Demon Cult (corrupted Shadow/Nether intel), fed by boss drops, scouting rumors, and cross-faction Betrayal access.

---

## 2. Non-Negotiable Engineering Guardrails
1. **Zero Client-Trusted Math & State:** Crafting completion timers, recipe material deductions, marketplace price bands, tax calculations, co-op boss damage bounds, and clue unlocks are validated strictly on the authoritative backend.
2. **Mandatory Idempotency Keys:** Every mutating `POST` endpoint requires an `X-Idempotency-Key` header backed by PostgreSQL `idempotency_records`.
3. **Atomic Row-Level Locks:** Marketplace purchases, escrow deductions, currency transfers, and crafting claims execute inside single PostgreSQL transactions (`FOR UPDATE` / optimistic concurrency) and append to `currency_ledger`.
4. **Deterministic Time (`TimeProvider`):** Inject `TimeProvider` into all crafting job timers, 7-day rolling price-band calculations, and co-op boss windows so xUnit tests run deterministically.
5. **Unity Editor & UI Toolkit Discipline:** Never hand-edit `.unity` or `.prefab` YAML. Build/update UI views inside the **Pavilion** and **World** tabs via UI Toolkit (`.uxml`/`.uss`) and verify with EditMode/PlayMode tests and Unity MCP.

---

## 3. PostgreSQL Schema Extensions (EF Core)

| Table / Entity | Key Columns | Constraints & Notes |
| :--- | :--- | :--- |
| `crafting_jobs` | `id` (uuid PK), `player_id` (uuid FK), `station` (`Alchemy`/`Blacksmith`/`Formation`), `recipe_id` (string), `quantity` (int), `started_utc`, `completes_utc`, `status` (`InProgress`/`Claimed`/`Cancelled`) | Active jobs per station capped by base slots + VIP Patronage bonus slots |
| `market_listings` | `id` (uuid PK), `seller_player_id` (uuid FK), `item_id` (string), `item_type` (string), `currency_type` (`Silver`/`MarketJade`), `unit_price` (bigint), `quantity_remaining` (int), `listed_utc`, `expires_utc`, `status` (`Active`/`Sold`/`Cancelled`/`Expired`) | Seller ID never exposed in public queries; sorted lowest-price-first |
| `market_price_history` | `id` (uuid PK), `item_id` (string), `currency_type` (`Silver`/`MarketJade`), `unit_price` (bigint), `quantity` (int), `recorded_utc` | Feeds 7-day rolling average for ±30–50% dynamic price bands |
| `market_transactions` | `id` (uuid PK), `listing_id` (uuid FK), `buyer_player_id` (uuid FK), `seller_player_id` (uuid FK), `currency_type` (`Silver`/`MarketJade`), `gross_amount` (bigint), `tax_amount` (bigint), `net_to_seller` (bigint), `idempotency_key` (text), `created_utc` | Atomic settlement; buyer receives `BindOnPurchase` (`is_bound = true`) item |
| `coop_boss_sessions` | `id` (uuid PK), `boss_id` (string), `region_id` (string), `spawned_utc`, `expires_utc`, `max_hp` (long), `current_hp` (long), `status` (`Active`/`Defeated`/`Expired`) | Tracks shared/party boss HP and reward windows |
| `coop_boss_contributions` | `boss_session_id` (uuid FK), `player_id` (uuid FK), `damage_dealt` (long), `reward_claimed` (bool) | Composite PK `(boss_session_id, player_id)` for contribution rewards |
| `investigation_clues` | `clue_id` (string PK), `chapter` (int), `faction_track` (`Shared`/`Orthodox`/`Cult`), `title` (string), `summary` (string), `sabotage_layer` (`Catalyst`/`Array`/`Aftermath`), `prerequisite_clue_id` (string null) | Catalog of *Heaven Usurping* conspiracy evidence |
| `player_investigation_clues` | `player_id` (uuid FK), `clue_id` (string FK), `unlocked_source` (`Boss`/`Scouting`/`Betrayal`/`Quest`), `unlocked_utc` | Composite PK `(player_id, clue_id)` |

---

## 4. Authoritative API Endpoint Contracts (M5)
All authenticated endpoints require `Authorization: Bearer <jwt>`. All mutating `POST` endpoints require `X-Idempotency-Key: <uuid>`.

### Crafting Stations (Alchemy, Blacksmith, Formation)
* `GET /api/crafting/stations` — Returns the 3 stations (`alchemy`, `blacksmith`, `formation`), unlocked recipes, organization craft synergies (e.g., Tang Clan poison/antidote bonus, Zhuge Clan array bonus), active crafting jobs, and max queue slots (base + VIP Patronage bonus).
* `POST /api/crafting/start` — Body: `{ "station": "alchemy", "recipeId": "breakthrough_pill_r2", "quantity": 1 }`. Validates available queue slot (`activeCount < maxSlots`), consumes required materials/Silver atomically, creates `crafting_jobs` row using `TimeProvider`, and applies organization synergy bonuses.
* `POST /api/crafting/claim` — Body: `{ "jobId": "<uuid>" }`. Uses `TimeProvider` to verify `completes_utc <= UtcNow`, marks job `Claimed`, and grants crafted items (pills, refinement stones, gear, or War Kits) into player inventory.

### The Martial Exchange (Marketplace & Anti-RMT)
* `GET /api/market/listings?itemId=...&currencyType=...` — Returns aggregated/anonymous active offers sorted lowest-price-first, active price band `minPrice`/`maxPrice` (7-day rolling average ± 30–50%), and caller's effective tax rate (`10%` base, `8%` at VIP 5+, `6%` at VIP 8+).
* `POST /api/market/list` — Body: `{ "itemId": "...", "quantity": 5, "currencyType": "MarketJade", "unitPrice": 120 }`.
  * Enforces selling gate: `realm_index >= 2` (Third-Rate) AND Faction Entry Trial completed.
  * Rejects non-tradeable/bound items (Gacha manuals, VIP milestone items, *Heaven Usurping* relics, leadership trophies, or previously purchased `BindOnPurchase` items).
  * Enforces dynamic price band (`minPrice <= unitPrice <= maxPrice`).
  * Escrows item quantity and creates an anonymous `market_listings` row.
* `POST /api/market/buy` — Body: `{ "listingId": "<uuid>", "quantity": 2 }`. Runs inside a row-locked transaction: deducts buyer's Silver or MarketJade (with `currency_ledger` entry), deducts tax (`5–10%` adjusted by VIP tier), credits seller net proceeds (**never granting VIP XP**), records `market_price_history`, and grants buyer a **Bind-on-Purchase** (`is_bound = true`, 1-trade rule) item.
* `POST /api/market/cancel` — Body: `{ "listingId": "<uuid>" }`. Cancels active listing and returns remaining escrowed items to seller.

### Co-Op Bosses & *Heaven Usurping* Investigation Board
* `GET /api/coop/bosses` — Returns active co-op bosses, remaining HP, and caller's current contribution score.
* `POST /api/coop/bosses/contribute` — Body: `{ "bossSessionId": "<uuid>", "damageDealt": 45000, "durationSeconds": 30.0, "skillsCast": [...] }`. Validates damage against snapshot stat/DPS bounds (including 15–25% manual skill bonus & organization buffs), updates boss HP and `coop_boss_contributions`, and distributes contribution rewards + possible clue drop on defeat.
* `GET /api/investigation/board` — Returns unlocked and locked *Heaven Usurping* clues across the three sabotage layers (**Silent Catalyst**, **Buried Inversion Array**, **Aftermath**), respecting faction track and any clues unlocked via cross-faction Betrayal.
* `POST /api/investigation/scout-unlock` — Body: `{ "clueId": "clue_02" }`. Consumes scouting/intel resources or quest completion flag and unlocks eligible clue on the player's Investigation Board.

---

## 5. The 5 Antigravity Prompt Blocks (Execute Sequentially)
**Usage Rule:** Feed one pass at a time into Antigravity. Do not advance to the next pass until `dotnet build` / `dotnet test` and Unity compilation/tests pass.

### Prompt 1 — Backend 3-Station Crafting Queue
```text
Read murim_rise_m5_economy_social_investigation_spec.md. Execute PASS 1 only.
1. Add crafting_jobs table and shared recipe catalog in Shared/MurimRise.Core for the 3 stations (Alchemy Furnace, Blacksmith Forge, Formation Workshop) with organization synergies and VIP extra queue slot support.
2. Implement GET /api/crafting/stations, POST /api/crafting/start, and POST /api/crafting/claim using TimeProvider, idempotency, and atomic inventory/ledger transactions.
3. Write xUnit tests covering queue slot limits (including VIP bonus slots), timer completion via FakeTimeProvider, organization synergy procs, and item grants. Run `dotnet test` until green.
```

### Prompt 2 — Backend Martial Exchange & Anti-RMT Guardrails
```text
Execute PASS 2 of murim_rise_m5_economy_social_investigation_spec.md.
1. Add market_listings, market_price_history, and market_transactions tables.
2. Implement GET /api/market/listings, POST /api/market/list, POST /api/market/buy, and POST /api/market/cancel enforcing:
   - Two-tier currency (Silver vs. MarketJade) with zero VIP XP from trades
   - Dynamic ±30–50% price band from 7-day rolling average
   - Anonymous lowest-price-first matching (no direct 1-on-1 trade)
   - Bind-on-Purchase (1-trade rule) and bound-item rejection on listing
   - Third-Rate + Faction Trial selling gate and VIP 5/8 tax reductions
3. Write xUnit tests covering price-band rejection, anonymous lowest-price matching, Bind-on-Purchase blocking re-listing, selling gate enforcement, and concurrent buy safety. Run `dotnet test` until green.
```

### Prompt 3 — Backend Co-Op Bosses & *Heaven Usurping* Investigation Board
```text
Execute PASS 3 of murim_rise_m5_economy_social_investigation_spec.md.
1. Add coop_boss_sessions, coop_boss_contributions, investigation_clues, and player_investigation_clues tables.
2. Seed clues covering the 3 sabotage layers (Silent Catalyst dual-half toxin, Buried Inversion Array, Aftermath) across Orthodox, Cult, and shared tracks, plus Betrayal unlock support.
3. Implement GET /api/coop/bosses, POST /api/coop/bosses/contribute, GET /api/investigation/board, and POST /api/investigation/scout-unlock.
4. Write xUnit tests covering co-op boss damage/contribution, clue unlocking, and cross-faction Betrayal clue access. Run `dotnet test` until green.
```

### Prompt 4 — Unity Crafting & Martial Exchange UI (Pavilion Tab)
```text
Execute PASS 4 of murim_rise_m5_economy_social_investigation_spec.md in Unity 6.
1. Build the 3-station Crafting sub-view (Alchemy Furnace, Blacksmith Forge, Formation Workshop) and Martial Exchange sub-view inside the Pavilion tab using UI Toolkit (.uxml/.uss).
2. Display active crafting queues, VIP extra slot badges, dynamic price band indicators, tax rate, and Bind-on-Purchase labels cleanly in portrait layout.
3. Add PlayMode/EditMode tests and Unity MCP visual checks verifying station switching, queue timers, and marketplace listing/buying flows.
```

### Prompt 5 — Unity Co-Op Bosses & *Heaven Usurping* Investigation Board UI
```text
Execute PASS 5 of murim_rise_m5_economy_social_investigation_spec.md in Unity 6.
1. Build the Co-Op Boss encounter hook/panel and the visual *Heaven Usurping* Investigation Board inside the World tab using UI Toolkit (.uxml/.uss), connecting the 3 sabotage layers (Silent Catalyst, Buried Inversion Array, Aftermath) and unlocked evidence nodes.
2. Add PlayMode tests and Unity MCP visual inspection verifying clue rendering, faction-track filtering, and co-op contribution updates.
```