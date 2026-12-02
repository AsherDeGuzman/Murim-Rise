# Murim Rise — Milestone M0: Economy & Systems Sheet (Canonical v2.0)

> Strictly aligned with `murim_rise_master_plan_v2.md`, `murim_rise_m0_economy_systems_sheet.md`, and the M1–M4 technical specifications (`Unity 6 3D URP` + `Shared/MurimRise.Core` `.NET Standard 2.1` + `ASP.NET Core` authoritative backend).

## Canonical M0 Deliverables

- **Machine-Readable Design Schemas (`MurimRise/DesignData/` — mirrored to `MurimRise/MurimRiseClient/Assets/StreamingAssets/DesignData/`):**
  - `cultivation_realms.json` — 9 Grounded Realms × 4 Sub-Stages (36 milestones), exact `Cost(R, s)` curve, offline rules, Zero-RNG Breakthroughs (30-min Meridian Recovery), Combat & CP formulas
  - `monetization_vip_gacha.json` — Currency exchange (`$1 = 60 Jade`), VIP 0–15 (`$1 = 60 VIP XP`, `15 XP/day` F2P drip), Pavilion of Lost Arts Gacha (`150/1500 Jade`, 10-pull Epic+ guarantee, 50/100/120 hard pity, 60/40/20/10 duplicate shards), Top-Up Milestones & Passes
  - `organizations.json` — All 11 Playable Organizations (7 Orthodox Alliance + 4 Heavenly Demon Cult), Day-1 kits (1 Passive + 2 Starter Skills), M4 VFX hex palettes, M2 faction UI theme tokens, Betrayal & Sect Transfer rules
  - `economy_crafting_seasons.json` — 3 Crafting Stations (with all 9 canonical Breakthrough Pill recipes + Calming Pill), Martial Exchange Anti-RMT rules, 4-Week Seasonal War Cycle, 30-Day Asymmetric Leadership & *Heaven Usurping* Investigation Board
- **Shared Pure C# M0 Core (`MurimRise/Shared/MurimRise.Core/`):**
  - Zero `UnityEngine` dependencies (`.NET Standard 2.1` + Unity `.asmdef`)
  - `Formulas/CultivationMath.cs`, `Formulas/CombatMath.cs`, `Formulas/NumberFormatter.cs`
  - `Config/RealmTable.cs`, `Config/VipTable.cs`, `Config/GachaTables.cs`, `Config/OrganizationCatalog.cs`
- **Automated Verification & Balance Simulation:**
  - `MurimRise/DesignData/validate_m0.ps1` — Full schema, formula, cross-reference & StreamingAssets parity validator
  - `MurimRise/Tools/m0_balance_simulator.py` — 36-stage pacing, 15–25% Manual Skill Bonus proof, 100,000-pull CSPRNG Gacha Monte Carlo & 11-org kit parity auditor
  - `MurimRise/DesignData/M0_Balance_Simulation_Report.md` — Generated simulation & balance audit output

---

## 1. Idle Qi/sec, 36 Sub-Stage Curve & Zero-RNG Breakthrough Sinks

- **Effective Qi/sec (Additive):** `Qi/sec = BaseQi(R) * (1 + M_dantian + M_meridian + M_VIP/Card + M_decree)`
- **Sub-Stage Energy Cost:** `Cost(R, s) = 100 * 4.2^(R - 1) * 1.45^(s - 1)` for `R in 1..9`, `s in 1..4`
- **Server-Authoritative Offline Earnings:** `OfflineQi = Qi/sec * min(Δt_away, Cap_hours * 3600) * Efficiency` (`0.85` base, `0.95` VIP 7+, `1.00` VIP 10+ or Supreme Card)
- **Breakthrough Trial Failure Rule:** Zero RNG failure; losing a 2.5D trial triggers a **30-minute Meridian Recovery** cooldown (`1800s`, instant reset via `1x Calming Pill` or `50 Jade`) with **zero Qi lost**.

| # | Realm | Target F2P Clear Time | Base Qi/s | Early / Mid / Late / Peak Qi | Breakthrough Pill Sink | Base Offline Cap | Auto / Manual Trial CP |
|---|---|---|---:|---|---|---:|---:|
| 1 | **Body Tempering** | 20–30 min (Tutorial) | 2 / s | 100 / 145 / 210 / 305 | 1× Qi Gathering Pill (Free/Quest) | 4 hrs | 1,650 / 1,320 |
| 2 | **Third-Rate** | Day 1–2 | 8 / s | 420 / 609 / 883 / 1.28K | 2× Meridian Opening Pill | 6 hrs | 3,200 / 2,560 |
| 3 | **Second-Rate** | Day 3–5 | 30 / s | 1.76K / 2.56K / 3.71K / 5.38K | 3× Spirit Essence Pill | 8 hrs | 6,500 / 5,200 |
| 4 | **First-Rate** | Week 2 | 110 / s | 7.41K / 10.7K / 15.6K / 22.6K | 5× Bone Tempering Pill | 8 hrs | 14,500 / 11,600 |
| 5 | **Peak Expert** | Weeks 3–4 (First Wall) | 380 / s | 31.1K / 45.1K / 65.4K / 94.9K | 8× Pure Yang / Yin Pill | 10 hrs | 34,000 / 27,200 |
| 6 | **Profound Master** | Month 2 | 1.3K / s | 130.7K / 189.5K / 274.8K / 398K | 12× Heart-Intent Elixir | 10 hrs | 82,000 / 65,600 |
| 7 | **Supreme Master** | Months 3–4 | 4.2K / s | 548.9K / 795.9K / 1.15M / 1.67M | 20× Dragon-Blood Pill | 12 hrs | 200,000 / 160,000 |
| 8 | **Transcendent** | Months 5–7 | 13K / s | 2.31M / 3.34M / 4.85M / 7.03M | 35× Heaven-Forged Pill | 12 hrs | 500,000 / 400,000 |
| 9 | **Martial Saint** | Month 8+ (Endgame Cap) | 40K / s | 9.68M / 14.04M / 20.36M / 29.5M | 50× Saint Ascension Elixir | 12 hrs | Grounded Cap |

---

## 2. Combat Power (CP) & 15–25% Manual Skill Bonus

- **Core Damage Formula:** `Damage = ATK * SkillMult * (1000 / (1000 + DEF_eff)) * (1 + CritDmg_if_crit) * (1 + Elem/FactionBonus)`
- **Combat Power Formula:** `CP = (ATK * 4.0) + (HP * 0.4) + (DEF * 3.5) + (CritRate% * 120) + (MasteryScore * 15)`
- **Manual Skill Bonus:** Boss telegraphs deal `35–45%` Max HP (`1.2s` red ground slam) if facetanked on Auto-Move; landing a **Timed Parry / Interrupt** during the `0.8s` red-flash cast window applies `2.5s Exposed (+30% damage taken)`, enabling manual clears **20% below Auto-Battle CP** (within the 15–25% target).

---

## 3. VIP Patronage (0–15) & Pavilion of Lost Arts Gacha

- **Currency Exchange:** `\$1.00 USD = 60 Jade` (`120 Jade/\$1` on first purchase per tier). Single pull = `150 Jade`; 10-Pull = `1,500 Jade`.
- **VIP Patronage:** `\$1 USD = 60 VIP XP`; F2P daily login drip = `15 VIP XP/day` (capped at VIP 3). VIP XP is NEVER earned from Marketplace trades.
  - Key milestones: VIP 1 (`\$1`, 2x Speed, +1h Cap), VIP 3 (`\$15`, 3x Speed, +1 Forge), VIP 5 (`\$75`, 8% Market Tax, +3h Cap), VIP 7 (`\$300`, 95% Offline Eff, +1 Formation), VIP 8 (`\$500`, 6% Market Tax, +15% Idle Qi), VIP 10 (`\$1,200`, 100% Offline Eff, Faction Red Envelopes), VIP 11–15 (`\$2,000–\$12,000`, +5%–15% Flat Combat Mult, Mythic Aura, Weekly Supreme Red Envelopes).
- **Gacha Drop Tables (100.00% Published Item Rates):**
  - **Core (`core_pavilion`):** Mythic `1.0%`, Legendary `4.0%`, Epic `18.0%`, Rare `77.0%` | Pity: 10-pull Epic+, 50 Legendary+, 120 Mythic.
  - **Featured Limited (`featured_limited`, 14-day rotation):** Mythic `1.2%` (`0.6%` Featured + `0.6%` Standard; 50/50 then 100% Featured on 2nd), Legendary `4.8%`, Epic `19.0%`, Rare `75.0%` | Pity: 10-pull Epic+, 50 Legendary+, 100 Featured Mythic.
  - **Duplicate Awakening:** `60` Mythic / `40` Legendary / `20` Epic / `10` Rare Shards (excess Rare → Refining Dust); `+12%` skill multiplier per star (`+60%` max at 5★); 2.5D VFX upgrades at 3★ & 5★.

---

## 4. All 11 Organizations — Day-1 Starter Kit Matrix

All 11 organizations share `hero_murim_2d_skeletal_v1` with modular robes/weapons and `SG_InkSlash_Modular.shadergraph` driven by per-org hex palettes, launching with **1 Passive Trait + 2 Starter Skills**:

- **Orthodox Alliance (7):** `namgung` (`#38BDF8`), `mount_hua` (`#F472B6`), `wudang` (`#2DD4BF`), `shaolin` (`#F59E0B`), `tang` (`#A855F7`), `zhuge` (`#6366F1`), `beggars` (`#D97706`)
- **Heavenly Demon Cult (4):** `blood_demon` (`#DC2626`), `shadow_demon` (`#7E22CE`), `asura_demon` (`#EA580C`), `nether_demon` (`#10B981`)
- **Betrayal & Transfer Guardrails:** Same-faction Sect Transfer (`Severance Edict`, 7–14d CD, rank reset, 50% unspent token → Silver) vs. Cross-Faction Betrayal (`Apostate's Blood Oath`, 2.5D Escape Gauntlet, 30d CD, 3–7d `Apostate` opt-in bounty). **Paid Progress Protection** preserves Realm, Qi, Meridians, Equipment, VIP, and all Gacha Manuals/Weapons. Locked during War Week (Week 3) & Resolution Week (Week 4) and for sitting leaders.
