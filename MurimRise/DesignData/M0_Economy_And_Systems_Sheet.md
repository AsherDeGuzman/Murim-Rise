# Murim Rise — Milestone M0: Economy & Systems Sheet

> Strictly aligned with [Murim_Rise_Master_Plan_v2.pdf](file:///d:/MurimRise/Murim_Rise_Master_Plan_v2.pdf) (Unity 6.6 `6000.6.11f1` 3D URP client + ASP.NET Core authoritative backend data architecture).

All numbers below are backed by canonical machine-readable JSON schemas in `d:\MurimRise\DesignData\`, ready to be imported into Unity `ScriptableObjects` (M1) and mirrored directly to the ASP.NET Core server (M3):

- [cultivation_realms.json](file:///d:/MurimRise/DesignData/cultivation_realms.json)
- [organizations.json](file:///d:/MurimRise/DesignData/organizations.json)
- [monetization_vip_gacha.json](file:///d:/MurimRise/DesignData/monetization_vip_gacha.json)
- [economy_crafting_seasons.json](file:///d:/MurimRise/DesignData/economy_crafting_seasons.json)
- Automated verification script: [validate_m0.ps1](file:///d:/MurimRise/DesignData/validate_m0.ps1)

---

## 1. Grounded Realm Ladder, Idle Qi/sec Curves & Zero-RNG Breakthrough Sinks

- **9 Major Realms × 4 Sub-Stages** (`Early`, `Middle`, `Late`, `Peak`) = **36 stages**, strictly capped at **Martial Saint** (no cosmic tiers).
- **Zero-RNG Breakthroughs**:
  - Sub-stage advances: instant `Refine` tap when Dantian is full (consumes Silver, never fails).
  - Major breakthroughs: require full Internal Energy + crafted Alchemy Breakthrough Pill + herbs + Silver + clearing a playable **2.5D Breakthrough Trial**.
  - Defeat in the 2.5D trial NEVER deletes stored Internal Energy; it applies a `Meridian Recovery` cooldown skippable via a crafted `Calming Pill`.
- **Manual Skill Bonus**: Manual dodging (`0.35s` i-frames, `+18%` counter bonus), timed parrying (`0.25s` window), and skill timing allow clearing Breakthrough Trials at **20% lower CP** than pure auto-battle (within the Master Plan's 15–25% target).

| # | Realm | Political Standing | Base Qi/sec | Full-Realm Idle Time | Next Breakthrough Trial (Auto CP / Manual CP) | Pill Sink | Recovery CD |
|---|---|---|---:|---:|---|---|---:|
| 0 | **Body Tempering** | Village rookie | 4.0 | 11.1 min | Gatekeeper Duel (620 / 495) | 1× Third-Rate Pill | 5 min |
| 1 | **Third-Rate** | Local sect disciple / Cult initiate | 18.0 | 1.23 hr | Qi Deviation Survival (1,950 / 1,560) | 2× Second-Rate Pill | 10 min |
| 2 | **Second-Rate** | Border field operative | 72.0 | 3.70 hr | Telegraphed Boss Check (5,400 / 4,320) | 3× First-Rate Pill | 15 min |
| 3 | **First-Rate** | Recognized elite fighter | 260.0 | 8.88 hr | Gatekeeper Duel (14,500 / 11,600) | 4× Peak Expert Pill | 20 min |
| 4 | **Peak Expert** | Clan captain / major wall | 920.0 | 17.75 hr | Qi Deviation Survival (38,500 / 30,800) | 5× Profound Pill | 30 min |
| 5 | **Profound Master** | Hall Commander / Sect Elder | 3,200.0 | 31.06 hr | Telegraphed Boss Check (102K / 81.6K) | 6× Supreme Pill | 40 min |
| 6 | **Supreme Master** | Clan Head / Demon Lord rival | 11,000.0 | 49.87 hr | Gatekeeper Duel (275K / 220K) | 8× Transcendent Pill | 60 min |
| 7 | **Transcendent** | Top 10 in Murim; succession contender | 38,000.0 | 75.01 hr | Telegraphed Boss Check (740K / 592K) | 10× Martial Saint Pill | 90 min |
| 8 | **Martial Saint** | Era-defining legend | 130,000.0 | 109.04 hr | **Grounded Realm Cap** | — | — |

---

## 2. All 11 Playable Organizations — Compact Launch Kit Balance

Every organization shares the 4–5-head 2D skeletal rig (`hero_murim_2d_skeletal_v1`), differentiated by modular robes, weapon sprites, and ink-wash VFX shader palettes. Each launches with **1 unique passive** and **2 signature starter skills**.

### Orthodox Alliance (Jeongpa — Jade & Gold Theme) — 7 Sects & Clans

| Organization | Identity | Primary Weapon | Crafting Synergy | Direct Skill Mult/s | Passive Trait | Starter Skills (2) |
|---|---|---|---|---:|---|---|
| **Namgung Clan** | Direct swordsmanship; burst | Sword | Blacksmith (+8%) | 0.750 | *Emperor's Sword Intent* | Heaven-Splitting Thrust / Creation Sword Wave |
| **Mount Hua Sect** | Speed; sword combos | Sword | — | 0.775 | *Twenty-Four Plum Petals* | Falling Blossom Flurry / Plum Phantom Dance |
| **Wudang Sect** | Balanced internal arts; counters | Sword | — | 0.652 | *Soft Overcomes Hard* | Taiji Circle Deflection / Cloud-Dispelling Palm & Sword |
| **Shaolin Sect** | Defense; body refinement | Staff | Blacksmith (+8%) | 0.650 | *Golden Bell Body* | Arhat Sweeping Staff / Vajra Quake Slam |
| **Tang Clan** | Poison; hidden weapons; traps | Hidden Weapon | Alchemy (+10%) | 0.593 (+Venom DoT) | *Sichuan Venom Mastery* | Rain of Thousand Needles / Violet Miasma Snare |
| **Zhuge Clan** | Strategy; formations; support | Feather Fan | Formation (+12%) | 0.590 (+Zone/Vuln) | *Eight Trigrams Foresight* | Bagua Binding Sigil / Formation of Shifting Stars |
| **Beggars' Sect** | Mobility; intel; disruption | Fist / Palm | — | 0.716 | *Thousand Eyes of the Alley* | Dog-Beating Trip Strike / Subduing Dragon Palm |

### Heavenly Demon Cult (Ma-Gyo — Obsidian & Crimson Theme) — 4 Demon Halls

| Demon Hall | Identity | Primary Weapon | Crafting Synergy | Direct Skill Mult/s | Passive Trait | Starter Skills (2) |
|---|---|---|---|---:|---|---|
| **Blood Demon Hall** | Lifesteal; berserker sustain | Saber | Alchemy (+8%) | 0.745 | *Crimson Bloodlust* | Crimson Fang Rend / Blood Sea Eruption |
| **Shadow Demon Hall** | Critical burst; evasion; stealth | Hidden Weapon | — | 0.731 | *Phantom Execution* | Nightstep Ambush / Eclipse Severance |
| **Asura Demon Hall** | Heavy weapons; raw damage | Saber / Spear | Blacksmith (+10%) | 0.734 | *Asura's Crushing Might* | Mountain-Cleaving Chop / Six-Armed Asura Tempest |
| **Nether Demon Hall** | Curses; DoT; forbidden arts | Curse Talisman | Alchemy (+8%) | 0.595 (+Curse DoT) | *Nether Soul Curse* | Wailing Yin Palm / Abyssal Soul Harvest |

### Betrayal & Sect Transfer Guardrails
- **Sect Transfer (Same Faction)**: `Severance Edict` (5,000 Clan Merit or 800 Jade) + 10-day default cooldown (7–14 range) + pass new org entry trial.
- **Faction Betrayal (Cross-Faction)**: `Apostate's Blood Oath` (2,400 Jade or long exile quest) + 2.5D Escape Gauntlet + pass rival faction trial + 30-day cooldown + 5-day `Apostate` title (opt-in bounty board, zero idle progress loss).
- **Paid Progress Protection**: Martial Realm, Internal Energy, Meridians, Equipment, VIP tier, Gacha Manuals, and Mythic Weapons are permanently preserved.
- **Anti-Abuse**: Locked during Season Week 3 & Week 4; sitting leaders must abdicate first; underdog faction gets 50% discount (waived below 40% population ratio).

---

## 3. VIP Patronage (15 Tiers), Gacha Drop Tables & Passes

- **VIP 0–15**: Free daily login VIP XP drip (`25 XP/day`) reaches **VIP 3 in 28 days** (unlocking `2x` at VIP 1, `3x` at VIP 3, `12h` offline cap, and `9.0%` tax). VIP XP is NEVER earned from Marketplace trades.
- **Marketplace Tax Discount**: Smoothly scales from `10.0%` (VIP 0–1) down to `5.0%` (VIP 11–15).
- **Offline Cap Scaling**: `8h` (VIP 0) → `24h` (VIP 15).
- **Faction Red Envelopes**: Granted at VIP 3, 5, 7, 9, 10, 12, 14, and 15 (gifting Bound Jade & Qi boosts to allies).
- **Pavilion of Lost Arts Gacha** (`160 Jade` single / `1,600 Jade` 10-pull, all pulls `Account-Bound`):
  - **Core Banner**: Mythic/Forbidden `1.00%` (4 items × `0.25%`), Legendary `4.00%` (4 items × `1.00%`), Epic `18.00%` (4 items × `4.50%`), Rare `77.00%` (`25% + 26% + 26%`) = **100.00%**. Hard pity: Legendary at `50`, Mythic at `120`.
  - **Featured Limited Banner (14-day rotation)**: Featured Mythic `0.60%`, Standard Mythic `0.60%`, Legendary `4.80%`, Epic `19.00%`, Rare `75.00%` = **100.00%**. Hard pity: Legendary at `50`, Featured Mythic at `100`.
- **Top-Up & Passes**: First Top-Up (`\$0.99+`), Permanent & Weekly Cumulative Tracks, 2-hour Trigger Pop-Up Packs, Monthly Jade Card (`\$4.99`), Supreme Cultivation Card (`\$14.99`), 30-Day Seasonal War Pass (`\$9.99` / `\$19.99`), Mini Event Passes (`\$4.99–\$9.99`).

---

## 4. Crafting, Martial Exchange & 4-Week Seasonal War Cycle

- **Three Stations**: `Alchemy Furnace`, `Blacksmith Forge`, `Formation Workshop` (Herbalism folded into idle gathering; Poison folded into Alchemy).
- **Two-Tier Currency + Anti-RMT**: `Silver` & `Market Jade` (unbound) vs. `Bound Jade`; `5–10%` tax; dynamic price bands (`±30%` consumables / `±50%` rare armor & boss drops vs. rolling 7-day average); anonymous lowest-price-first listings; Bind-on-Purchase; `Third-Rate + Faction Trial` selling gate.
- **4-Week Season Cycle**: Week 1 *Preparation (Uneasy Peace)* → Week 2 *Escalation (Border Skirmishes)* → Week 3 *War Week (Broken Truce, Betrayal Locked)* → Week 4 *Resolution (The Reckoning, Betrayal Locked, Masked Heaven Usurping Executive Co-op Boss)*.

---

## 5. Planned Workspace Architecture (Starting in Milestone M1)

```text
d:\MurimRise\
├── Murim_Rise_Master_Plan_v2.pdf   # Master blueprint
├── DesignData\                     # Canonical M0 JSON tables & validator (shared by Unity & Server)
├── MurimRiseClient\                # Unity 6000.6.11f1 (3D URP) project — add this folder in Unity Hub!
└── MurimRiseServer\                # ASP.NET Core (C#) Authoritative Backend (built in M3)
```
