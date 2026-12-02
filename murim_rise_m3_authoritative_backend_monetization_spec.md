# MURIM RISE — M3 AUTHORITATIVE BACKEND & MONETIZATION SPEC (ANTIGRAVITY EDITION)

## 1. Purpose & Repository Architecture

This specification defines **Milestone 3 (M3): Authoritative Backend & Monetization Core** for **Murim Rise**. It is structured as a **contract-first, test-driven engineering spec** optimized for execution in an agentic IDE (Antigravity) across **5 sequential passes**.

### Solution Layout

```
MurimRise/
├── docker-compose.yml            # PostgreSQL 16 + Adminer (local dev/test)
├── MurimRise.sln
├── Shared/
│   └── MurimRise.Core/           # .NET Standard 2.1 (NO UnityEngine refs)
│       ├── Formulas/             # CultivationMath.cs, CombatMath.cs
│       ├── Config/               # RealmTable.cs, VipTable.cs, GachaTables.cs
│       └── Contracts/            # Request/Response DTOs, Enums, ErrorCodes
├── Backend/
│   ├── MurimRise.Api/            # ASP.NET Core 8/9 Web API, JWT Auth, Middleware
│   ├── MurimRise.Domain/         # Entities, Domain Services, GachaEngine, CombatVerifier
│   ├── MurimRise.Infrastructure/ # EF Core, Npgsql, Migrations, Repositories, MockIapValidator
│   └── MurimRise.Tests/          # xUnit Unit + Integration Tests (Testcontainers / Docker Postgres)
└── UnityClient/                  # References Shared/MurimRise.Core; swaps LocalSaveService -> HttpBackendService

```

## 2. Non-Negotiable Engineering Guardrails

Enforce these rules across every pass and endpoint:

1. **Zero Client-Trusted Math:** Clients never submit currency deltas, Qi gains, or reward grants. Clients send *intents* (`Refine`, `PullGacha`, `CompleteTrial`) and receive authoritative server state.

2. **Mandatory Idempotency Keys:** Every state-mutating `POST` endpoint requires an `X-Idempotency-Key` header (UUID). Persist `(IdempotencyKey, PlayerId, Endpoint, StatusCode, ResponseJson, CreatedUtc)` in PostgreSQL. Replaying the same key returns the cached response without re-executing the mutation.

3. **Atomic Row-Level Locks:** Wrap Jade/Silver deductions, Gacha rolls, VIP XP grants, and ledger inserts inside a single PostgreSQL transaction using `SELECT ... FOR UPDATE` (or EF Core optimistic concurrency with retry) so concurrent requests can never double-spend or produce negative balances.

4. **Cryptographic RNG Only:** All Gacha rolls must use `System.Security.Cryptography.RandomNumberGenerator`. Never use `System.Random`.

5. **Deterministic Time (`TimeProvider`):** Inject `TimeProvider` (or `IClock`) into all cultivation, offline-cap, cooldown, and daily login services so xUnit tests simulate 1h / 4h / 24h offline windows deterministically.

6. **Store Compliance:** Expose exact per-item drop rates and live player pity counters via `/api/gacha/banners` directly from server config.

## 3. PostgreSQL Database Schema (EF Core Entities)

| Table | Key Columns | Constraints & Notes | 
| ----- | ----- | ----- | 
| `accounts` | `id` (uuid PK), `device_id` (text unique), `email` (text unique null), `password_hash` (text null), `created_utc` | Supports guest/device login + account upgrade | 
| `players` | `id` (uuid PK), `account_id` (uuid FK), `display_name`, `realm_index` (1..9), `sub_stage` (1..4), `current_qi` (double), `silver` (bigint), `jade` (bigint), `vip_level` (0..15), `vip_xp` (bigint), `has_supreme_card` (bool), `last_saved_utc`, `last_daily_vip_claim_utc`, `meridian_recovery_until_utc`, `row_version` (xid/uint) | `silver >= 0`, `jade >= 0` check constraints | 
| `currency_ledger` | `id` (uuid PK), `player_id` (uuid FK), `currency_type` (Silver/Jade/VipXp), `delta` (bigint), `balance_after` (bigint), `reason` (text), `idempotency_key` (text), `created_utc` | **Append-only** immutable audit log; indexed by `(player_id, created_utc)` | 
| `idempotency_records` | `key` (text PK), `player_id` (uuid), `endpoint` (text), `status_code` (int), `response_body` (jsonb), `created_utc` | Prevents duplicate grants/charges on mobile retries | 
| `iap_receipts` | `id` (uuid PK), `player_id` (uuid FK), `store_platform` (Apple/Google/Mock), `receipt_token` (text unique), `product_id` (text), `usd_cents` (int), `jade_granted` (bigint), `vip_xp_granted` (bigint), `verified_utc` | Unique constraint on `receipt_token` prevents replay | 
| `player_first_purchase_flags` | `player_id` (uuid FK), `product_id` (text), `claimed_utc` | Composite PK `(player_id, product_id)` for double-Jade first-buy & First Top-Up pack | 
| `gacha_pity_states` | `player_id` (uuid FK), `banner_id` (text), `pulls_since_epic` (int), `pulls_since_legendary` (int), `pulls_since_mythic` (int), `guaranteed_featured_next` (bool) | Composite PK `(player_id, banner_id)` | 
| `player_inventory_items` | `player_id` (uuid FK), `item_id` (text), `item_type` (Manual/Weapon/Pill/Shard/Dust), `quantity` (bigint), `star_level` (int) | Stores owned manuals, weapons, awakening shards, Calming/Breakthrough pills | 
| `trial_sessions` | `id` (uuid PK), `player_id` (uuid FK), `target_realm` (int), `snapshot_atk` (double), `snapshot_hp` (double), `snapshot_def` (double), `snapshot_cp` (double), `started_utc`, `expires_utc`, `status` (Active/Passed/Failed/Rejected) | Server-signed session for anti-cheat combat verification | 

## 4. Authoritative API Endpoint Contracts

All authenticated endpoints require `Authorization: Bearer <jwt>`. All mutating `POST` endpoints require `X-Idempotency-Key: <uuid>`.

### Pass 1 — Auth & Player Profile

* `POST /api/auth/guest` — Body: `{ "deviceId": "string" }` → Returns `{ "accessToken", "playerId", "isNewAccount" }`.

* `GET /api/player/profile` — Returns full `PlayerStateDto` (Realm, SubStage, Qi, QiPerSec, Silver, Jade, VipLevel, VipXp, MeridianRecoveryUntilUtc, Inventory summary).

### Pass 2 — Cultivation & Offline Claims

* `POST /api/cultivation/sync` — Calculates elapsed Qi since `last_saved_utc` using `TimeProvider`, updates `current_qi` and `last_saved_utc`. Returns `{ "qiAdded", "currentQi", "qiPerSec" }`.

* `POST /api/cultivation/offline-claim` — Computes `OfflineQi = QiPerSec * min(secondsAway, capHours * 3600) * efficiency` (`0.85` base, `0.95` VIP 7+, `1.00` VIP 10+ or Supreme Card). Returns `{ "secondsAway", "cappedSeconds", "efficiency", "qiEarned", "currentQi" }`.

* `POST /api/cultivation/refine` — Validates `current_qi >= Cost(R, s)` where `Cost(R, s) = 100 * 4.2^(R-1) * 1.45^(s-1)`. Deducts Qi and advances `sub_stage` (`1 -> 2 -> 3 -> 4`). Rejects if at Peak (`4`) (must clear Breakthrough Trial).

### Pass 3 — Ledger, VIP & Mockable IAP

* `POST /api/vip/daily-claim` — Grants `15` VIP XP once per UTC day; recalculates `vip_level` against M0 thresholds (`$1 = 60 XP` up to VIP 15 `$12,000 = 720,000 XP`).

* `POST /api/iap/verify` — Body: `{ "platform": "Mock", "productId": "jade_pack_60", "receiptToken": "mock-uuid" }`. Validates via `IIapReceiptValidator`, applies First Top-Up / 2x first-buy Jade bonus, grants VIP XP (`$1 = 60 VIP XP`), writes immutable `currency_ledger` entries atomically.

* `GET /api/economy/ledger?limit=50` — Returns recent `currency_ledger` entries for audit/debugging.

### Pass 4 — Gacha Engine (*Pavilion of Lost Arts*)

* `GET /api/gacha/banners` — Returns active banners (`core_pavilion`, `featured_limited`), exact published per-rarity & per-item drop rates, and caller's live pity counters.

* `POST /api/gacha/pull` — Body: `{ "bannerId": "featured_limited", "count": 10 }` (`count` must be `1` or `10`).

  * Deducts `150` Jade (1x) or `1,500` Jade (10x) atomically with row lock + ledger entry.

  * Rolls using `RandomNumberGenerator` enforcing exact M0 rules:

    * **Core Banner:** Mythic 1.0%, Legendary 4.0%, Epic 18.0%, Rare 77.0%; Legendary+ pity at 50; random Mythic pity at 120.

    * **Featured Limited Banner:** Mythic 1.2% (50% Featured, 100% on next Mythic if lost 50/50), Legendary 4.8%, Epic 19.0%, Rare 75.0%; Legendary+ pity at 50; Featured Mythic pity at 100.

    * **10-Pull Guarantee:** At least 1 Epic+ per 10-pull.

    * **Duplicates:** Convert to Awakening Shards (60 Mythic / 40 Legendary / 20 Epic / 10 Rare; excess Rare converts to Refining Dust).

  * Returns `{ "remainingJade", "results": [...], "updatedPity": {...} }`.

### Pass 5 — Combat Verification & Breakthrough Trials

* `POST /api/combat/trial/start` — Validates player is at `sub_stage == 4` (Peak), `current_qi >= PeakCost`, has required Breakthrough Pills, and `meridian_recovery_until_utc <= UtcNow`. Creates a `trial_sessions` row with a server-side stat snapshot (`ATK`, `HP`, `DEF`, `CP`). Returns `{ "trialSessionId", "bossConfig", "expiresUtc" }`.

* `POST /api/combat/trial/complete` — Body: `{ "trialSessionId", "outcome": "Victory|Defeat", "durationSeconds": 42.5, "totalDamageDealt": 18500, "interruptsLanded": 2, "skillsCast": [...] }`.

  * **Anti-Cheat Verification:**

    1. Verify session is `Active`, owned by caller, and not expired.

    2. Compute theoretical max DPS from snapshot stats, allowing the **15–25% manual skill bonus** and `+30% Exposed` multiplier (`2.5s` per valid interrupt).

    3. Reject (`422 Unprocessable Entity`, status `Rejected`) if `totalDamageDealt` exceeds theoretical ceiling by `>10%`, `durationSeconds` is below minimum possible clear time, or skill cast intervals violate cooldowns.

  * **On Verified Victory:** Consume Breakthrough Pills, advance `realm_index + 1`, reset `sub_stage = 1`, reset `current_qi = 0`.

  * **On Defeat:** Keep `current_qi` and Breakthrough Pills intact; set `meridian_recovery_until_utc = UtcNow + 30 minutes`.

* `POST /api/combat/trial/recover` — Body: `{ "method": "CalmingPill|Jade" }`. Consumes 1x Calming Pill or 50 Jade (with ledger entry) to clear `meridian_recovery_until_utc`.

## 5. The 5 Antigravity Prompt Blocks (Execute Sequentially)

**Usage Rule:** Feed one pass at a time into Antigravity. Do not advance to the next pass until `dotnet build` and `dotnet test` pass 100%.

### Prompt 1 — Skeleton, Docker Postgres, Auth & Profile

```
Read murim_rise_m3_backend_spec.md. Execute PASS 1 only.
1. Create the .NET solution structure: Shared/MurimRise.Core (.NET Standard 2.1), Backend/MurimRise.Api, Backend/MurimRise.Domain, Backend/MurimRise.Infrastructure, Backend/MurimRise.Tests, and docker-compose.yml (PostgreSQL 16).
2. Implement EF Core DbContext, initial migration for accounts, players, and idempotency_records, plus IdempotencyMiddleware enforcing X-Idempotency-Key on all mutating POST routes.
3. Implement JWT Auth (POST /api/auth/guest) and GET /api/player/profile.
4. Write xUnit integration tests verifying guest registration, JWT auth, profile persistence, and idempotency replay. Run `dotnet test` and confirm all tests pass before finishing.

```

### Prompt 2 — Authoritative Cultivation & Offline Claims

```
Execute PASS 2 of murim_rise_m3_backend_spec.md.
1. In Shared/MurimRise.Core, implement CultivationMath and RealmTable matching M0 exactly:
   - BaseQi(R1..R9): 2, 8, 30, 110, 380, 1300, 4200, 13000, 40000
   - OfflineCapHours(R1..R9): 4, 6, 8, 8, 10, 10, 12, 12, 12
   - SubStageCost(R, s) = 100 * 4.2^(R-1) * 1.45^(s-1)
   - Offline efficiency: 0.85 base, 0.95 VIP 7+, 1.00 VIP 10+ or Supreme Card
2. Inject TimeProvider across cultivation services and implement POST /api/cultivation/sync, POST /api/cultivation/offline-claim, and POST /api/cultivation/refine.
3. Write deterministic xUnit tests using a FakeTimeProvider simulating 1h, 4h, and 24h offline (verifying cap clamping), sub-stage refinement, and Peak-stage blocking. Run `dotnet test` until green.

```

### Prompt 3 — Immutable Ledger, VIP Patronage & Mockable IAP

```
Execute PASS 3 of murim_rise_m3_backend_spec.md.
1. Add currency_ledger (append-only), iap_receipts, and player_first_purchase_flags tables with PostgreSQL check constraints (silver >= 0, jade >= 0) and row-level locking.
2. Implement VipTable (VIP 1..15 cumulative XP thresholds at 60 XP per $1) and POST /api/vip/daily-claim (15 VIP XP/day).
3. Create IIapReceiptValidator with MockIapValidator and implement POST /api/iap/verify (handling 60 Jade/$1, 2x first-purchase pack bonus, First Top-Up flag, VIP XP grant, and duplicate receipt rejection) plus GET /api/economy/ledger.
4. Write xUnit tests covering atomic ledger writes, duplicate receipt rejection, VIP level-ups, and concurrent purchase safety. Run `dotnet test` until green.

```

### Prompt 4 — Gacha Engine (Pavilion of Lost Arts)

```
Execute PASS 4 of murim_rise_m3_backend_spec.md.
1. Add gacha_pity_states and player_inventory_items tables.
2. Implement GachaEngine using System.Security.Cryptography.RandomNumberGenerator with exact M0 Core & Featured Limited banner rates, 10-pull Epic+ guarantee, 50-pull Legendary+ pity, 100/120-pull Mythic hard pity, 50/50 featured guarantee, and duplicate shard conversion (60/40/20/10).
3. Implement GET /api/gacha/banners (published odds + live pity) and POST /api/gacha/pull (1x=150 Jade, 10x=1500 Jade) inside an atomic row-locked transaction with ledger logging.
4. Write xUnit tests including a 10,000-pull statistical distribution check, exact hard-pity trigger tests, and a parallel concurrency test firing two simultaneous 10-pulls on a 1,500 Jade balance (ensuring exactly one succeeds and balance never goes negative). Run `dotnet test` until green.

```

### Prompt 5 — Combat Summary Verification & Unity Client Interface

```
Execute PASS 5 of murim_rise_m3_backend_spec.md.
1. Add trial_sessions table and implement CombatVerifier in MurimRise.Domain using M0 damage/CP formulas, allowing the 15-25% manual skill bonus and +30% Exposed interrupt window while rejecting impossible DPS, invalid cooldowns, or speed-hacked clear times.
2. Implement POST /api/combat/trial/start, POST /api/combat/trial/complete (zero-RNG victory advancement or 30-min Meridian Recovery on defeat with zero Qi lost), and POST /api/combat/trial/recover (Calming Pill or 50 Jade).
3. In Shared/MurimRise.Core, define IGameBackend interface matching all M3 endpoints, and provide a ready-to-drop Unity HttpBackendService.cs sample using UnityWebRequest + X-Idempotency-Key headers.
4. Write xUnit tests for valid manual clear, valid defeat + Meridian Recovery + Calming Pill reset, and anti-cheat rejection of forged high-DPS / speed-hack payloads. Run `dotnet test` until green.

```