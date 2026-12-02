# MURIM RISE — M0 ECONOMY & SYSTEMS SHEET

## 1. Idle Qi/sec & Realm Progression Curves
**9 Martial Realms** × **4 Sub-Stages (Early, Middle, Late, Peak)** = **36 Total Milestones** from *Body Tempering* to *Martial Saint*.

### Core Formulas
* **Effective Qi/sec:**
  $$\text{Qi/sec} = \text{BaseQi}(R) \times (1 + M_{\text{dantian}} + M_{\text{meridian}} + M_{\text{VIP/Card}} + M_{\text{decree}})$$
  *(Additive multipliers prevent runaway exponential inflation.)*
* **Sub-Stage Energy Cost:**
  $$\text{Cost}(R, s) = 100 \times 4.2^{(R - 1)} \times 1.45^{(s - 1)}$$
  *(Where $R \in \{1..9\}$ is Realm index and $s \in \{1..4\}$ is sub-stage.)*
* **Server-Authoritative Offline Earnings:**
  $$\text{OfflineQi} = \text{Qi/sec} \times \min(\Delta t_{\text{away}}, \text{Cap}_{\text{hours}} \times 3600) \times 0.85$$
  *(85% base efficiency; VIP 7 = 95%, VIP 10 / Supreme Card = 100%.)*

### Realm Pacing & Breakthrough Sinks (F2P Baseline)
*Assumes F2P player logging in 2x/day; spenders with Jade Cards + VIP + Pills typically clear 35–50% faster.*

| Realm ($R$) | Target F2P Clear Time | Base Qi/sec | Peak Stage Qi Cost | Breakthrough Sink (Alchemy) | Offline Cap Base |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1. Body Tempering** | 20–30 min (Tutorial) | 2 / sec | 305 | 1x Qi Gathering Pill (Free/Quest) | 4 hrs |
| **2. Third-Rate** | Day 1–2 | 8 / sec | 1.28K | 2x Meridian Opening Pill | 6 hrs |
| **3. Second-Rate** | Day 3–5 | 30 / sec | 5.38K | 3x Spirit Essence Pill | 8 hrs |
| **4. First-Rate** | Week 2 | 110 / sec | 22.6K | 5x Bone Tempering Pill | 8 hrs |
| **5. Peak Expert** | Weeks 3–4 (First Wall) | 380 / sec | 94.9K | 8x Pure Yang / Yin Pill | 10 hrs |
| **6. Profound Master** | Month 2 | 1.3K / sec | 398K | 12x Heart-Intent Elixir | 10 hrs |
| **7. Supreme Master** | Months 3–4 | 4.2K / sec | 1.67M | 20x Dragon-Blood Pill | 12 hrs |
| **8. Transcendent** | Months 5–7 | 13K / sec | 7.03M | 35x Heaven-Forged Pill | 12 hrs |
| **9. Martial Saint** | Month 8+ (Endgame) | 40K / sec | 29.5M | 50x Saint Ascension Elixir | 12 hrs |

* **Breakthrough Trial Failure Rule:** Zero RNG failure; losing the 2.5D trial triggers a **30-minute Meridian Recovery** cooldown (instant reset via 1x crafted **Calming Pill** or 50 Jade) with zero Qi lost.

---

## 2. Combat Power (CP) & The 15–25% Manual Skill Bonus
* **Core Damage Formula:**
  $$\text{Damage} = \text{ATK} \times \text{SkillMult} \times \left(\frac{1000}{1000 + \text{DEF}_{\text{eff}}}\right) \times (1 + \text{CritDmg}_{\text{if crit}}) \times (1 + \text{Elem/FactionBonus})$$
* **Combat Power (CP) Formula:**
  $$\text{CP} = (\text{ATK} \times 4.0) + (\text{HP} \times 0.4) + (\text{DEF} \times 3.5) + (\text{CritRate\%} \times 120) + (\text{MasteryScore} \times 15)$$
* **Manual Skill Bonus Tuning:** Boss telegraphs (slams, poison pools, sword-intent waves) deal **35–45% of max HP** if facetanked on Auto-Move. Manually dodging avoids the hit; landing a **Timed Parry / Interrupt** during red-flash cast windows applies a **2.5s Exposed debuff (+30% damage taken)**—enabling manual players to clear trials **15–25% above pure auto-battle CP**.

---

## 3. VIP Patronage & Gacha Drop Tables

### Baseline Currency Exchange
* **Standard Rate:** $1.00 USD = 60 Jade (First-time double bonus per pack tier = 120 Jade/$1).
* **Single Pull Cost:** 150 Jade (10-Pull = 1,500 Jade).

### VIP Tiers (*Murim Patronage*)
*1 USD spent = 60 VIP XP. F2P players earn 15 VIP XP/day from daily login streaks (VIP 1 in 4 days, VIP 2 in ~16 days, VIP 3 in ~40 days).*

| VIP Tier | Cumulative USD | Key Perks Unlocked |
| :--- | :--- | :--- |
| **VIP 1** | $1 | 2x Battle Speed, +1 hr Offline Cap, VIP 1 Starter Pack |
| **VIP 2** | $5 | +1 Alchemy Furnace queue slot, +2 hrs Offline Cap |
| **VIP 3** | $15 | 3x Battle Speed, +1 Blacksmith Forge queue slot |
| **VIP 4** | $35 | +5% Idle Qi/sec, +1 Daily Boss Entry |
| **VIP 5** | $75 | Marketplace Tax reduced (10% → 8%), +3 hrs Offline Cap |
| **VIP 6** | $150 | +10% Idle Qi/sec, +1 Daily Dungeon Entry, Exclusive Ink Frame |
| **VIP 7** | $300 | 95% Offline Efficiency, +1 Formation Workshop slot |
| **VIP 8** | $500 | Marketplace Tax reduced (8% → 6%), +15% Idle Qi/sec |
| **VIP 9** | $800 | +2 Daily Boss Entries, Exclusive 2.5D Courtyard Theme |
| **VIP 10** | $1,200 | 100% Offline Efficiency, Unlocks Faction Red Envelopes |
| **VIP 11–12** | $2,000–$3,500 | +20%–25% Idle Qi/sec, +5%–8% Flat Combat Multiplier, Server Entry Banner |
| **VIP 13–15** | $5,000–$12,000 | +10%–15% Flat Combat Multiplier, Mythic Aura, Weekly Supreme Red Envelopes |

### Gacha Drop Tables (*Pavilion of Lost Arts*)
| Rarity | Core Banner Rate | Featured Limited Banner Rate | Duplicate Conversion (Awakening) |
| :--- | :--- | :--- | :--- |
| **Mythic / Forbidden** | 1.0% | 1.2% (50% Featured; 100% on 2nd) | 60 Shards (Star-Up 1★ → 5★; upgrades 2.5D VFX at 3★ & 5★) |
| **Legendary** | 4.0% | 4.8% | 40 Shards |
| **Epic** | 18.0% | 19.0% | 20 Shards |
| **Rare** | 77.0% | 75.0% | 10 Shards (excess converts to Refining Dust) |

* **Hard Pity Rules (Published in UI):** 10-Pull guarantees 1 Epic+; Legendary+ guaranteed at 50 pulls; Featured Mythic guaranteed at 100 pulls (Limited) or random Mythic at 120 pulls (Core).
* **Awakening Power Budget:** +12% skill multiplier per star (+60% max at 5★) plus utility perks at 3★/5★.

---

## 4. All 11 Organizations — Starter Skill Kit Balance Matrix
Normalized Day-1 budget per organization: **1 Passive Trait + 2 Starter Skills** (Skill 1: 6–8s CD, ~160–220% ATK value; Skill 2: 14–18s CD, ~280–360% ATK or high utility).

### Orthodox Alliance (7 Sects & Clans)
| Organization | Passive Trait | Skill 1 (Short CD) | Skill 2 (Signature) |
| :--- | :--- | :--- | :--- |
| **Namgung Clan** | *Sword Intent:* Every 4th basic attack deals +40% bonus damage | **Azure Thrust** (6s): 190% ATK linear pierce | **Heavenly Thunder Slash** (16s): 340% ATK burst; +30% vs. staggered foes |
| **Mount Hua Sect** | *Plum Velocity:* +12% Attack Speed; crits reduce Skill 1 CD by 0.5s | **Falling Petals** (6s): 3-hit combo (65% ATK each) | **Plum Blossom Flurry** (15s): 6-hit rapid dash (55% ATK/hit) + 2s speed buff |
| **Wudang Sect** | *Taiji Flow:* +10% Qi regen; 15% of damage taken reflects as Qi damage | **Circular Deflect** (7s): 150% ATK + 2s parry shield | **Yin-Yang Reversal** (16s): 260% ATK cone + 20% enemy ATK debuff (5s) |
| **Shaolin Sect** | *Vajra Body:* +15% Max HP & +10% DEF | **Arhat Palm** (7s): 160% ATK + brief knockback | **Golden Bell Ward** (18s): 25% Max HP shield (5s) + 200% ATK shockwave |
| **Tang Clan** | *Venom Craft:* Attacks apply 1 stack of Poison (3% ATK/s, max 5 stacks) | **Hidden Needle Fan** (6s): 3 needles (60% ATK each) + 2 Poison stacks | **Venom Mist Trap** (15s): 2.5D ground zone (4s), 45% ATK/s + 20% Slow |
| **Zhuge Clan** | *Tactician's Eye:* +10% Skill Haste for self and co-op party | **Feather Fan Gust** (7s): 170% ATK AoE + pulls enemies inward | **Eight Trigrams Array** (18s): 2.5D ground zone (6s); +20% ATK inside, -15% enemy DEF |
| **Beggars' Sect** | *Vagabond Step:* +15% Move Speed & +8% Evasion | **Dog-Beating Sweep** (6s): 175% ATK arc + Interrupts casts | **Dragon Subduing Palm** (16s): 310% ATK heavy shockwave + Armor Break (4s) |

### Heavenly Demon Cult (4 Demon Halls)
| Demon Hall | Passive Trait | Skill 1 (Short CD) | Skill 2 (Signature) |
| :--- | :--- | :--- | :--- |
| **Blood Demon Hall** | *Bloodlust:* +8% Lifesteal; gain up to +20% ATK as HP drops | **Crimson Rend** (6s): 185% ATK + heals for 25% of damage dealt | **Blood Sea Wave** (16s): 300% ATK wide slash + 4s Bleed (120% ATK total) |
| **Shadow Demon Hall** | *Phantom Step:* +10% Crit Rate; manual dodges guarantee next hit Crits | **Shadow Blink** (7s): Teleport behind target for 195% ATK | **Thousand Shadows Cut** (15s): 330% ATK single-target + 2s untargetable stealth |
| **Asura Demon Hall** | *Relentless Might:* +12% Heavy Weapon DMG; attacks shred 20% extra guard | **Asura Cleave** (7s): 210% ATK heavy arc | **Annihilation Slam** (16s): 360% ATK ground smash; stuns non-bosses for 2s |
| **Nether Demon Hall** | *Soul Rot:* Skills apply Curse (-10% healing & +10% DoT taken for 6s) | **Wraith Bolt** (6s): 165% ATK ranged bolt + spreads Curse | **Nether Corruption** (16s): 2.5D cursed zone (5s), 60% ATK/s + drains enemy Qi |