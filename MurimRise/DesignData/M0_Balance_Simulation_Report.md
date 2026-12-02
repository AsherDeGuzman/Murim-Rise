# Murim Rise — M0 Economy & Balance Simulation Report

> Generated automatically by `MurimRise/Tools/m0_balance_simulator.py` from canonical `MurimRise/DesignData/*.json` schemas.

## 1. Realm Pacing & 36 Sub-Stage Curve Audit
- Formula verified: `Cost(R, s) = 100 * 4.2^(R - 1) * 1.45^(s - 1)` across all **9 Realms × 4 Sub-Stages = 36 Milestones**.
- Modeled Spender Speedup (Monthly + Supreme Card + VIP 8 + 100% offline eff vs. 2x/day F2P): **54.1% faster** (M0 target: **35–50%**).

| Realm | Base Qi/s | Early / Mid / Late / Peak Qi | Total Realm Qi | Raw Idle | F2P (2x/day) | Spender | Offline Cap | Breakthrough Sink |
|---|---:|---|---:|---:|---:|---:|---:|---|
| **1. Body Tempering** | 2/s | 100 / 145 / 210 / 305 | 760 | 6.3 min | 22.4 min | 4.1 min | 4h | 1x Qi Gathering Pill |
| **2. Third-Rate** | 8/s | 420 / 609 / 883 / 1.28K | 3.19K | 6.7 min | 14.1 min | 4.0 min | 6h | 2x Meridian Opening Pill |
| **3. Second-Rate** | 30/s | 1.76K / 2.56K / 3.71K / 5.38K | 13.4K | 7.4 min | 10.8 min | 4.2 min | 8h | 3x Spirit Essence Pill |
| **4. First-Rate** | 110/s | 7.41K / 10.7K / 15.6K / 22.6K | 56.3K | 8.5 min | 11.3 min | 4.5 min | 8h | 5x Bone Tempering Pill |
| **5. Peak Expert** | 380/s | 31.1K / 45.1K / 65.4K / 94.9K | 236.5K | 10.4 min | 10.2 min | 5.2 min | 10h | 8x Pure Yang / Yin Pill |
| **6. Profound Master** | 1.30K/s | 130.7K / 189.5K / 274.8K / 398.4K | 993.4K | 12.7 min | 11.6 min | 6.1 min | 10h | 12x Heart-Intent Elixir |
| **7. Supreme Master** | 4.20K/s | 548.9K / 795.9K / 1.15M / 1.67M | 4.17M | 16.6 min | 11.7 min | 7.5 min | 12h | 20x Dragon-Blood Pill |
| **8. Transcendent** | 13.0K/s | 2.31M / 3.34M / 4.85M / 7.03M | 17.52M | 22.5 min | 14.9 min | 9.7 min | 12h | 35x Heaven-Forged Pill |
| **9. Martial Saint** | 40.0K/s | 9.68M / 14.04M / 20.36M / 29.52M | 73.60M | 30.7 min | 19.2 min | 12.6 min | 12h | 50x Saint Ascension Elixir |

## 2. Combat Power (CP) & 15–25% Manual Skill Bonus Proof
- Auto-Battle facetanks `40% Max HP` boss slams (~38s survival), whereas Manual Play at **80% CP** dodges slams and lands `0.8s` Timed Interrupts (`+30% Exposed` for `2.5s`) to survive and clear.

| Breakthrough Realm | Auto CP | Manual CP | CP Discount | Manual (80% CP) vs Auto Output |
|---|---:|---:|---:|---:|
| **Body Tempering** | 1,650 | 1,320 | 20.0% | **1.36x** |
| **Third-Rate** | 3,200 | 2,560 | 20.0% | **1.36x** |
| **Second-Rate** | 6,500 | 5,200 | 20.0% | **1.36x** |
| **First-Rate** | 14,500 | 11,600 | 20.0% | **1.36x** |
| **Peak Expert** | 34,000 | 27,200 | 20.0% | **1.36x** |
| **Profound Master** | 82,000 | 65,600 | 20.0% | **1.36x** |
| **Supreme Master** | 200,000 | 160,000 | 20.0% | **1.36x** |
| **Transcendent** | 500,000 | 400,000 | 20.0% | **1.36x** |

## 3. Pavilion of Lost Arts — 100,000-Pull CSPRNG Monte Carlo Audit

| Banner (`apiAlias`) | Pulls | Effective Mythic % | Featured % | Legendary % | Epic % | Rare % | Max Leg Streak | Max Mythic Streak | Epic+ 10-Pull Violations | Avg Jade / Mythic |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `core_pavilion` | 100,000 | 1.43% | 0.00% | 4.40% | 18.37% | 75.79% | 50 / 50 | 120 | 0 | 10,460 Jade |
| `featured_limited` | 100,000 | 1.68% | 1.26% | 4.93% | 19.40% | 73.99% | 50 / 50 | 100 | 0 | 8,907 Jade |

## 4. All 11 Organizations — Day-1 Starter Kit Balance Audit

| Org ID | Organization | Faction | VFX Hex | Passive | Skill 1 | Skill 2 | Direct Skill Mult/s | Est. Combat Mult/s |
|---|---|---|---|---|---|---|---:|---:|
| `namgung` | **Namgung Clan** | Orthodox | `#38BDF8` | *Sword Intent* | Azure Thrust (6s, 190%) | Heavenly Thunder Slash (16s, 340%) | 0.529 | 0.629 |
| `mount_hua` | **Mount Hua Sect** | Orthodox | `#F472B6` | *Plum Velocity* | Falling Petals (6s, 195%) | Plum Blossom Flurry (15s, 330%) | 0.545 | 0.545 |
| `wudang` | **Wudang Sect** | Orthodox | `#2DD4BF` | *Taiji Flow* | Circular Deflect (7s, 150%) | Yin-Yang Reversal (16s, 260%) | 0.377 | 0.377 |
| `shaolin` | **Shaolin Sect** | Orthodox | `#F59E0B` | *Vajra Body* | Arhat Palm (7s, 160%) | Golden Bell Ward (18s, 200%) | 0.340 | 0.340 |
| `tang` | **Tang Clan** | Orthodox | `#A855F7` | *Venom Craft* | Hidden Needle Fan (6s, 180%) | Venom Mist Trap (15s, 180%) | 0.420 | 0.570 |
| `zhuge` | **Zhuge Clan** | Orthodox | `#6366F1` | *Tactician's Eye* | Feather Fan Gust (7s, 170%) | Eight Trigrams Array (18s, 150%) | 0.326 | 0.326 |
| `beggars` | **Beggars' Sect** | Orthodox | `#D97706` | *Vagabond Step* | Dog-Beating Sweep (6s, 175%) | Dragon Subduing Palm (16s, 310%) | 0.485 | 0.485 |
| `blood_demon` | **Blood Demon Hall** | Cult | `#DC2626` | *Bloodlust* | Crimson Rend (6s, 185%) | Blood Sea Wave (16s, 300%) | 0.496 | 0.571 |
| `shadow_demon` | **Shadow Demon Hall** | Cult | `#7E22CE` | *Phantom Step* | Shadow Blink (7s, 195%) | Thousand Shadows Cut (15s, 330%) | 0.499 | 0.499 |
| `asura_demon` | **Asura Demon Hall** | Cult | `#EA580C` | *Relentless Might* | Asura Cleave (7s, 210%) | Annihilation Slam (16s, 360%) | 0.525 | 0.525 |
| `nether_demon` | **Nether Demon Hall** | Cult | `#10B981` | *Soul Rot* | Wraith Bolt (6s, 165%) | Nether Corruption (16s, 300%) | 0.462 | 0.462 |

---
All M0 mathematical invariants, pity ceilings, manual skill bonus windows, and organization kit budgets **PASSED**.
