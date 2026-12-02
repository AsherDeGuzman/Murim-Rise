# MURIM RISE — M6 SEASONAL WARS & LEADERSHIP SPEC (ANTIGRAVITY EDITION)

## 1. Purpose & Scope
This specification defines **Milestone 6 (M6): Seasonal Wars & Leadership** for **Murim Rise**. It bridges the authoritative ASP.NET Core backend and the Unity 6 + UI Toolkit client across **5 sequential passes** tailored for Antigravity, bringing together the 4-week seasonal war cycle, Regional Truce Meter, three-front warfare, asymmetric 30-day leadership thrones, Strategic Decrees, and Faction / Coronation Red Envelopes.

### Core M6 Deliverables
1. **4-Week Seasonal Cycle & Regional Truce Meter:** Synced to the 30-day Seasonal War Pass across **Week 1: Preparation (*Uneasy Peace*)**, **Week 2: Escalation (*Border Skirmishes*)**, **Week 3: War Week (*Broken Truce*)**, and **Week 4: Resolution (*The Reckoning*)**, escalating regional meters and locking cross-faction betrayal during Weeks 3 and 4.
2. **Three-Front Participation:**
   * **Frontline Strongholds:** PvP / high-CP fortress raids and 2.5D garrison defenses.
   * **Supply Lines & Sabotage:** Asynchronous PvE, crafting, and supply deliveries by all players (including F2P and mid-spenders) that apply direct battlefield buffs/debuffs to Frontline fortresses.
   * **The Shadow Front:** Co-op interception of *Heaven Usurping* operatives, feeding the Investigation Board and spawning a **Heaven Usurping Executive** co-op boss in Week 4.
3. **Asymmetric 30-Day Leadership & Guardrails:**
   * **Orthodox Alliance (*Jeongpa*):** 7 **Clan Masters** (top seasonal performer per clan) + **Alliance Leader** decided **50/50** by the **Martial Assembly** (2.5D tournament) and **Alliance Council Vote** (weighted votes from Clan Masters and active high-merit members).
   * **Heavenly Demon Cult (*Ma-Gyo*):** 4 **Demon Lords** (Hall Trials + War Week score) + **Heavenly Demon** decided purely by the **Blood Succession Gauntlet** (PvE damage trials + 1v1 2.5D final), with authority to appoint Demon Generals.
   * **Guardrails:** 30-day terms, sitting leaders/masters/lords must abdicate before transferring/defecting, no hidden unbeatable PvP stats or player-kick powers, and automatic underdog point scaling + bonus rewards for smaller-population factions.
4. **Strategic Decrees & Red Envelopes:** 1–2 daily Strategic Decrees (e.g., *Qi Surge*, *War Rally*) and **Coronation / Faction Red Envelopes** gifting free Jade/Qi to allies without letting a single whale or top guild unilaterally decide the server outcome.

---

## 2. Non-Negotiable Engineering Guardrails
1. **Zero Client-Trusted Season or Election State:** Season week transitions, Regional Truce Meter progression, stronghold ownership, council vote weights, gauntlet/tournament outcomes, decree cooldowns, and Red Envelope claims are computed and verified on the authoritative ASP.NET Core backend using `TimeProvider`.
2. **Mandatory Idempotency Keys:** Every mutating `POST` endpoint (supply deliveries, stronghold raids, council votes, decree activations, Red Envelope sends/claims) requires an `X-Idempotency-Key` header backed by PostgreSQL `idempotency_records`.
3. **Atomic Transactions & Row-Level Locks:** Red Envelope Jade deductions/claims, supply contributions, stronghold score updates, and season payout settlements run inside PostgreSQL transactions with row locking (`FOR UPDATE` / optimistic concurrency) and append to `currency_ledger` without awarding VIP XP from claimed Red Envelopes.
4. **Population-Fairness & Async Inclusion:** All war score, Truce Meter, and reward calculations support asynchronous participation and apply underdog population scaling so low-activity time zones and smaller factions remain competitive and earn personal rewards regardless of faction outcome.
5. **Unity Editor & UI Toolkit Discipline:** Do not hand-edit `.unity` or `.prefab` YAML. Build/update scenes and assets via C# Editor builder scripts (`[MenuItem("MurimRise/...")]`), assemble UI in UI Toolkit (`.uxml`/`.uss`), and validate via EditMode/PlayMode tests and Unity MCP.

---

## 3. PostgreSQL Schema Extensions (EF Core)

### New & Extended Tables
| Table / Entity | Key Columns | Constraints & Notes |
| :--- | :--- | :--- |
| `seasons` | `id (uuid PK)`, `season_number (int unique)`, `starts_utc`, `ends_utc`, `active_week (1..4)`, `phase (Preparation/Escalation/War/Resolution)`, `winning_faction (None/Orthodox/Cult)` | Drives 4-week cycle, betrayal lockouts (Weeks 3–4), and War Pass alignment |
| `region_truce_states` | `season_id (uuid FK)`, `region_id (string)`, `truce_points (long)`, `stage (UneasyPeace/BorderSkirmishes/BrokenTruce)`, `controlling_faction (None/Orthodox/Cult)`, `supply_buff_tier (int)` | Composite PK `(season_id, region_id)`; tracks meter & fortress modifiers |
| `stronghold_raids` | `id (uuid PK)`, `season_id (uuid FK)`, `region_id (string)`, `stronghold_id (string)`, `attacker_player_id (uuid FK)`, `defender_faction (Orthodox/Cult)`, `score_delta (long)`, `created_utc` | Records Frontline Stronghold raid outcomes and war points |
| `leadership_terms` | `id (uuid PK)`, `season_id (uuid FK)`, `faction (Orthodox/Cult)`, `role (AllianceLeader/ClanMaster/HeavenlyDemon/DemonLord/DemonGeneral)`, `organization_id (string null)`, `holder_player_id (uuid FK)`, `tournament_score (long)`, `council_votes (long)`, `appointed_by_player_id (uuid null)`, `starts_utc`, `ends_utc` | Enforces 30-day term, abdication check on transfer/betrayal, and decree rights |
| `council_votes` | `season_id (uuid FK)`, `voter_player_id (uuid FK)`, `candidate_player_id (uuid FK)`, `vote_weight (long)`, `cast_utc` | Composite PK `(season_id, voter_player_id)` for Orthodox Alliance Leader vote |
| `strategic_decrees` | `id (uuid PK)`, `leadership_term_id (uuid FK)`, `decree_type (QiSurge/WarRally/RegionFocus)`, `region_id (string null)`, `activated_utc`, `expires_utc` | Enforces 1–2 daily decrees per leader/term |
| `red_envelopes` | `id (uuid PK)`, `sender_player_id (uuid FK)`, `faction (Orthodox/Cult)`, `envelope_type (Faction/Coronation)`, `total_jade (long)`, `remaining_jade (long)`, `total_slots (int)`, `slots_remaining (int)`, `expires_utc`, `created_utc` | Escrows sender Jade and distributes shares atomically |
| `red_envelope_claims` | `envelope_id (uuid FK)`, `claimer_player_id (uuid FK)`, `jade_claimed (long)`, `claimed_utc` | Composite PK `(envelope_id, claimer_player_id)` prevents double-claiming |

---

## 4. Authoritative API Endpoint Contracts (M6)

All authenticated endpoints require `Authorization: Bearer <jwt>`. All mutating `POST` endpoints require `X-Idempotency-Key: <uuid>`.

### Season, Truce Meter & Three-Front Warfare
* `GET /api/season/current` — Returns active season (`1..4` week phase), Regional Truce Meters (`UneasyPeace` → `BorderSkirmishes` → `BrokenTruce`), underdog scaling factors per faction, and War Week / Resolution Week betrayal lock status.
* `POST /api/season/supply-contribute` — Body: `{ "regionId": "iron_ridge", "warKitQuantity": 5 }`. Consumes crafted **Supply Line War Kits** (from Formation Workshop) or scouting/PvE completion proof, advances Regional Truce Meter & faction supply tier, grants personal & faction points with underdog scaling, and applies buffs/debuffs to Frontline Strongholds.
* `POST /api/season/stronghold/raid` — Body: `{ "regionId": "iron_ridge", "strongholdId": "ridge_keep_01", "durationSeconds": 38.0, "totalDamageDealt": 92000, "interruptsLanded": 1, "skillsCast": [...] }`. Validates combat summary server-side (snapshot stats, 15–25% manual skill bonus, cooldowns) and awards Frontline Stronghold war points.
* `POST /api/season/shadow-front/claim` — Records interception of *Heaven Usurping* border operatives or Week 4 Executive co-op boss contribution, granting personal rewards and Truce/Investigation progress regardless of faction win/loss.

### 30-Day Leadership, Decrees & Red Envelopes
* `GET /api/leadership/current` — Returns current Orthodox and Cult leaders (`AllianceLeader`, 7 `ClanMasters`, `HeavenlyDemon`, 4 `DemonLords`, appointed `DemonGenerals`), active Strategic Decrees, and candidate standings.
* `POST /api/leadership/council-vote` — Body: `{ "candidatePlayerId": "<uuid>" }`. Allows eligible Orthodox Clan Masters and high-merit members to cast weighted votes during Week 3's **Alliance Assembly & Council Vote** (50/50 split with 2.5D tournament score).
* `POST /api/leadership/decree/activate` — Body: `{ "decreeType": "QiSurge", "regionId": "central_plains" }`. Enforces leader/demon role authorization and 1–2 daily decree limits using `TimeProvider`.
* `POST /api/leadership/abdicate` — Voluntarily vacates a leadership/master/lord seat so the player can initiate a Sect Transfer or Faction Betrayal.
* `POST /api/red-envelopes/send` — Body: `{ "envelopeType": "Faction", "totalJade": 600, "totalSlots": 20 }`. Validates VIP/Coronation eligibility, deducts `totalJade` atomically with `currency_ledger` entry, and creates a `red_envelopes` pool for faction members.
* `POST /api/red-envelopes/claim` — Body: `{ "envelopeId": "<uuid>" }`. Row-locks the envelope and claim record so a faction member claims a share once atomically (writing `currency_ledger` without granting VIP XP).

---

## 5. The 5 Antigravity Prompt Blocks (Execute Sequentially)

> **Usage Rule:** Feed one pass at a time into Antigravity. Do not advance to the next pass until `dotnet build` / `dotnet test` and Unity compilation/tests pass.

### Prompt 1 — Backend 4-Week Season, Truce Meter & Underdog Scaling
```text
Read murim_rise_m6_wars_leadership_spec.md. Execute PASS 1 only.
1. Add seasons and region_truce_states tables and a TimeProvider-driven season phase evaluator (Week 1: Preparation / UneasyPeace, Week 2: Escalation / BorderSkirmishes, Week 3: War / BrokenTruce, Week 4: Resolution / TheReckoning).
2. Implement GET /api/season/current and underdog population scaling helpers so smaller-population factions receive automatic point scaling and bonus rewards, and expose clear War Week / Resolution Week flags for M4 betrayal lockouts.
3. Write xUnit tests using FakeTimeProvider verifying week transitions, Truce Meter stage escalations, and underdog scaling math. Run `dotnet test` until green.
```

### Prompt 2 — Backend Three-Front Warfare (Supply Lines, Strongholds & Shadow Front)
```text
Execute PASS 2 of murim_rise_m6_wars_leadership_spec.md.
1. Add stronghold_raids table and three-front war services: Supply Lines & Sabotage (buffing/debuffing fortresses), Frontline Strongholds (verified raid score), and The Shadow Front (Heaven Usurping interception & Week 4 Executive boss rewards).
2. Implement POST /api/season/supply-contribute, POST /api/season/stronghold/raid, and POST /api/season/shadow-front/claim with idempotency, combat verification, and personal reward guarantees regardless of faction outcome.
3. Write xUnit tests covering supply buffs, stronghold raids, Shadow Front rewards, and underdog point multipliers. Run `dotnet test` until green.
```

### Prompt 3 — Backend 30-Day Leadership, Council Votes, Decrees & Red Envelopes
```text
Execute PASS 3 of murim_rise_m6_wars_leadership_spec.md.
1. Add leadership_terms, council_votes, strategic_decrees, red_envelopes, and red_envelope_claims tables.
2. Implement GET /api/leadership/current, POST /api/leadership/council-vote (50/50 tournament + weighted council vote for Orthodox Alliance Leader; Blood Succession Gauntlet winner for Heavenly Demon), POST /api/leadership/decree/activate (1-2 daily decrees, no hidden unbeatable PvP stats or kick powers), POST /api/leadership/abdicate, POST /api/red-envelopes/send, and POST /api/red-envelopes/claim (atomic row lock, ledger entry, zero VIP XP from claims).
3. Write xUnit tests covering council vote weighting, daily decree limits, abdication before betrayal/transfer, and concurrent Red Envelope claims preventing over-claim. Run `dotnet test` until green.
```

### Prompt 4 — Unity Season HUD, Truce Meter & Three-Front War UI
```text
Execute PASS 4 of murim_rise_m6_wars_leadership_spec.md in Unity 6.
1. Build the Regional Truce Meter overlay strip, season phase banner (Weeks 1–4), and Three-Front War view (Frontline Strongholds, Supply Lines & Sabotage, Shadow Front) using UI Toolkit (.uxml/.uss) in portrait layout.
2. Add arena visual state hooks for Truce Meter escalation stages (UneasyPeace, BorderSkirmishes, BrokenTruce) and faction-reactive styling.
3. Add PlayMode tests and Unity MCP visual checks verifying Truce Meter rendering, war front actions, and portrait layout.
```

### Prompt 5 — Unity Leadership Thrones, Decrees & Red Envelope UI
```text
Execute PASS 5 of murim_rise_m6_wars_leadership_spec.md in Unity 6.
1. Build the 30-day Leadership view inside the Organization tab using UI Toolkit (.uxml/.uss) showing Alliance Leader / 7 Clan Masters (tournament + council vote) and Heavenly Demon / 4 Demon Lords / Generals (Blood Succession Gauntlet), plus Strategic Decree triggers and Abdicate confirmation.
2. Build the Faction / Coronation Red Envelope send and claim drawer/modal wired to /api/red-envelopes/*.
3. Add PlayMode tests and Unity MCP visual inspection confirming leadership display, decree activation, and Red Envelope claiming.
```
````[cite: 1]

If you want to start implementing right now, would you like to begin **M1** in Unity or **M3 Pass 1** on the backend?