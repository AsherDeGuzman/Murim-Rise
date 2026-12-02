# MURIM RISE — MASTER PLAN & GAME DESIGN BLUEPRINT (v2)

## 1. Executive Summary
**Murim Rise** is a portrait-first, 2.5D hybrid idle MMORPG set in a grounded, politically charged martial arts world. Players begin as nameless outsiders in Quiet Village, prove their worth to enter either the **Orthodox Alliance (*Jeongpa*)** or the **Heavenly Demon Cult (*Ma-Gyo*)**, pass an organization's initiation trial, and climb from Body Tempering to **Martial Saint** while unraveling the shadow conspiracy of **Heaven Usurping**.

### High-Level Product Definition
| Element | Direction |
| :--- | :--- |
| **Title** | *Murim Rise* (Store subtitle option: *Murim Rise: Idle Martial RPG*) |
| **Platform & Orientation** | Mobile-first (iOS & Android); portrait orientation for one-handed play |
| **Engine & Pipeline** | **Unity 6** (Unity 6.3 LTS or Unity 6.6) using **3D URP** |
| **Perspective** | **2.5D** (fixed angled camera over stylized 3D arenas) |
| **Art Style** | **Modern Manhwa + Ink-Wash VFX** — Stylized Heroic (4–5 head) 2D skeletal sprites inside misty, dynamically lit 3D arenas |
| **Combat Model** | **Seamless Hybrid** — Auto-Everything default with instant floating-joystick override and independent Auto-Move / Auto-Skill toggles |
| **Business Model** | **Top-Up-for-Power Live-Service** — VIP Tiers, Gacha Banners, Top-Up Milestones, Monthly Cards & Seasonal War Passes |
| **Core Differentiators** | Asymmetric faction politics, all 11 organizations with entry trials & betrayal, *Vacant Thrones* + *Heaven Usurping* mystery, and 4-week seasonal faction wars |

### Visual Rules of Thumb (2.5D Unity Pipeline)
1. **Lit Sprites with Grounding Shadows:** Use Unity 3D URP Lit sprite shaders with simple normal maps so arena lanterns and qi bursts illuminate character robes, paired with soft contact shadows beneath feet.
2. **Muted Arenas, Bold Faction VFX:** Keep 3D environments atmospheric and slightly desaturated (ink, slate, misty pine) so manhwa silhouettes and ink-wash VFX pop—such as jade/violet poisons for the Tang Clan vs. crimson/black slashes for the Blood Demon Hall.
3. **High-Res 2D Portraits for UI:** Use Stylized Heroic (4–5 head) 2D skeletal sprites (Unity 2D Animation or Spine) in the 2.5D arena for clarity and fast cosmetic swaps, paired with full-proportion manhwa bust art for dialogue, breakthrough cut-ins, and leadership screens.

---

## 2. Design Pillars & Player Experience
* **Always Progressing:** Cultivation, training, missions, and crafting continue offline, validated server-side.
* **Choose Your Allegiance:** The Orthodox Alliance and Heavenly Demon Cult are mechanically, politically, and narratively distinct.
* **Build a Martial Identity:** Organization, weapon, martial arts, meridians, and equipment create recognizable builds.
* **Belong to a Living Murim:** Organizations, rivalries, territory, shared bosses, trade, and 30-day leadership give progression social purpose.
* **Change the World Together:** Regional Truce Meters and seasonal faction wars reshape server control and advance the *Heaven Usurping* conspiracy.

---

## 3. World, Lore & Main Conflict: *The Vacant Thrones*

### The Sabotaged Duel
Ten years ago, the **Supreme Alliance Leader** and the **Heavenly Demon** clashed in a legendary duel to decide the fate of the Central Plains. Neither walked away whole: the Alliance Leader vanished without a trace, and the Heavenly Demon retreated gravely wounded into seclusion on Demon Mountain. A fragile **Ten-Year Truce** has held only because neither side knows the other's true strength—and now, the truce is cracking.

### The Shadow Villain: *Heaven Usurping*
**Heaven Usurping** is a covert syndicate of disgraced masters, exiled strategists, and renegade alchemists determined to tear down both the Alliance and the Cult. Players investigate how they sabotaged the two greatest martial artists across three interlocking clues:
1. **The Silent Catalyst (Inside Betrayal):** Traitors planted in both camps introduced a dormant, dual-half toxin designed to detonate only when two Transcendent-level qi signatures violently collided.
2. **The Buried Inversion Array:** A subterranean suppression array secretly carved beneath the duel site inverted both masters' final techniques at the climax of the clash.
3. **The Aftermath:** The Heavenly Demon fought free through sheer willpower and sealed himself away to suppress internal devastation, while the Alliance Leader disappeared—leaving only a broken sword and a trail of cover-ups.

### The Regional Truce Meter & Investigation Board
* **Regional Truce Meter:** Replaces cosmic vein-draining. As both factions complete missions, hunt bosses, and raid supply lines, each region escalates through **Uneasy Peace → Border Skirmishes → Broken Truce**, visually transforming the 2.5D arenas (banners, burning watchtowers, enforcers) and triggering seasonal stronghold clashes.
* **Investigation Board:** Orthodox players uncover doctored council records and missing poison ledgers; Cult players trace corrupted Shadow/Nether intel. Boss drops, scouting rumors, and seasonal war climaxes fill out a visual Investigation Board inside the World tab, culminating in co-op raids against masked *Heaven Usurping* executives.

---

## 4. Factions, All 11 Organizations & Betrayal

### Phase 1: Quiet Village (Unaffiliated Tutorial)
All players start unaffiliated in **Quiet Village** at the **Body Tempering** realm, learning idle cultivation, hybrid combat controls, and starter weapons while uncovering the first *Heaven Usurping* lead.

### Phase 2: Faction Entry Trials (Unlocked at Third-Rate Warrior)
* **Orthodox Alliance (*Jeongpa*) — *The Letter of Merit*:** Reach Third-Rate Warrior, defeat the Quiet Village Bandit Chief, and earn a Recommendation Seal via 3 village defense bounties.
* **Heavenly Demon Cult (*Ma-Gyo*) — *The Blood Crucible*:** Reach Third-Rate Warrior and survive a 60-second solo 2.5D survival trial (or defeat a Cult Enforcer) with no healing pills allowed.

### Phase 3: All 11 Playable Organizations (Available at Launch)
Every organization uses the shared 2D skeletal rig differentiated by modular robes, weapon sprites, and ink-wash VFX shaders, launching with **1 unique passive trait + 2 signature starter skills** (expanded via seasonal updates and Gacha manuals).

#### Orthodox Alliance (7 Sects & Clans)
| Organization | Combat Identity | Entry Requirement |
| :--- | :--- | :--- |
| **Namgung Clan** | Direct swordsmanship, burst | Sword Proficiency Lv. 3 + land 3 timed parries in a 1v1 Sword Intent duel |
| **Mount Hua Sect** | Speed, sword combos | Sword Proficiency Lv. 3 + clear a timed speed-trial before the incense burns out |
| **Wudang Sect** | Balanced internal arts, counters | Minimum Internal Energy (Qi) threshold + survive a counter-stance duel |
| **Shaolin Sect** | Defense, body refinement | Body Tempering / HP threshold + endure 30s against an iron-staff monk |
| **Tang Clan** | Poison, hidden weapons, traps | Hidden Weapon Lv. 3 + brew a Basic Antidote / Poison Vial via Alchemy |
| **Zhuge Clan** | Strategy, formations, support | Solve a 2.5D Formation Array positioning puzzle + minimum Insight |
| **Beggars' Sect** | Mobility, intel, disruption | Fist/Palm Lv. 3 + complete 3 Quiet Village rumor/scouting missions |

#### Heavenly Demon Cult (4 Demon Halls)
| Demon Hall | Combat Identity | Entry Requirement |
| :--- | :--- | :--- |
| **Blood Demon Hall** | Lifesteal, berserker sustain | Clear a duel after dropping below 30% HP |
| **Shadow Demon Hall** | Crit burst, evasion, stealth | Manually evade 5 telegraphed strikes without taking damage |
| **Asura Demon Hall** | Heavy weapons, raw damage | Saber/Spear Lv. 3 + break an enemy's guard gauge in a brute-force duel |
| **Nether Demon Hall** | Curses, DoT, forbidden arts | Collect 3 Forbidden Lore Fragments + pass a Qi Deviation trial |

### Betrayal & Sect Transfer System
| Tier | Scope | Process | Cost & Cooldown |
| :--- | :--- | :--- | :--- |
| **Sect Transfer** | Same faction | Formal release + pass new organization's entry test | **Severance Edict** (high clan merit or Jade) + 7–14 day cooldown |
| **Faction Betrayal** | Cross-faction (Alliance ↔ Cult) | Fight through a **2.5D Escape Gauntlet** against former sect Enforcers + pass rival faction's trial | **Apostate's Blood Oath** (rare Jade/VIP item or long exile quest) + 30-day cooldown |

* **Oathbreaker Bounty:** Defectors carry an *Apostate* title for 3–7 days and appear on their former faction's opt-in Rivalry Bounty board (never risking idle progress). Defectors keep old Investigation Board clues and unlock the rival faction's half of the *Heaven Usurping* mystery.
* **Paid Progress Protection:** Martial Realm, Internal Energy, Meridians, Equipment, VIP tier, and all **Gacha Manuals & Mythic Weapons** are permanently preserved. Only Organization Rank resets to Outer Disciple/Initiate and old starter skills lock until the new test is passed.
* **Anti-Abuse Guardrails:** Cross-faction betrayal is **locked during War Week (Week 3) and Resolution Week (Week 4)**. Sitting Leaders, Clan Masters, and Demon Lords must abdicate first. Underdog factions receive discounted/waived transfer costs for incoming defectors.

---

## 5. Progression & Breakthroughs

### Grounded Realm Ladder (Capped at Martial Saint)
Each realm contains **Early, Middle, Late, and Peak** sub-stages. Cosmic tiers are removed to keep the tone grounded in Murim martial mastery.

| Realm | Political Standing | 2.5D Visual / Combat Milestone |
| :--- | :--- | :--- |
| **Body Tempering** | Village rookie | Crisp physical strikes, dust & ink trails |
| **Third-Rate** | Local sect disciple / Cult initiate | Basic Qi flashes on skills |
| **Second-Rate** | Border field operative | Distinct faction-colored weapon trails |
| **First-Rate** | Recognized elite fighter | **Weapon Qi:** sustained aura coating weapon |
| **Peak Expert** | Clan captain / major wall | **Qi Projection:** ranged ink-wash slash waves |
| **Profound Master** | Hall Commander / Sect Elder | **Martial Intent:** arena lighting shifts on ultimates |
| **Supreme Master** | Clan Head / Demon Lord rival | **Body Reconstruction:** permanent glowing meridian aura |
| **Transcendent** | Top 10 in Murim; succession contender | **Air Qi:** detached strikes, full-screen manhwa cut-ins |
| **Martial Saint** | Era-defining legend | Unique server-level presence & mythic aura |

### Four Streamlined Progression Pillars
1. **Cultivation (Dantian + Internal Energy):** Core idle engine and offline cap.
2. **Meridians:** Unlocks at Third-Rate; passive build specialization tree.
3. **Martial Mastery (Techniques + Weapon Proficiency):** Active 2.5D combat kit, move unlocks, and VFX/multiplier upgrades.
4. **Murim Standing (Reputation + Investigation):** Unlocks faction ranks, council votes, and *Heaven Usurping* story leads.

---

## 6. Core Gameplay Loop & Seamless Hybrid Combat

### Control Architecture
* **Auto-Everything (Default):** Movement, basic attacks, and skill rotations run automatically for routine farming.
* **Instant Floating Joystick Override:** Touching and dragging anywhere in the 2.5D viewport spawns a floating joystick that immediately overrides AI movement for dodging poison pools and boss slams; releasing for ~1.5s resumes Auto-Move.
* **Independent Toggles:** Dedicated HUD toggles for **Auto-Move**, **Auto-Skills**, and **2x/3x Speed**, with **Auto-Basic Attack** active whenever in weapon range for fluid one-handed play.
* **Manual Skill Bonus:** Manual dodging, parrying, and skill timing allow players to clear bosses and trials roughly **15–25% above pure auto-battle power**.
* **Validation:** Manual movement runs smoothly client-side; ranked/high-value combat summaries (stat caps, DPS ceilings, cooldowns, clear times) are verified server-side.

---

## 7. Crafting & The Martial Exchange (Economy)

### Three Streamlined Crafting Stations
*(Herbalism is folded into automated idle gathering/scouting; Poison is folded into Alchemy.)*

| Station | Outputs | Economic & War Role | Organization Synergy |
| :--- | :--- | :--- | :--- |
| **Alchemy Furnace** | Breakthrough Pills, Calming Pills, buffs, poisons & antidotes | Permanent consumable sink for breakthroughs & War Week | Tang Clan, Blood & Nether Halls |
| **Blacksmith Forge** | Armor, accessories, affix rerolls, **Refinement Stones** | Supports Gacha Mythic weapons with refinement & armor builds | Asura Hall, Shaolin, Namgung |
| **Formation Workshop** | Personal Qi arrays, 2.5D traps, **Supply Line War Kits** | Directly fuels War Week battlefield modifiers | Zhuge Clan |

### The Martial Exchange (Marketplace) & Anti-RMT Rules
* **Two-Tier Currency:** Common mats/starter gear trade in **Silver**; rare boss drops, crafted high-roll armor, and top Breakthrough Pills trade in **Market Jade** (unbound Jade). **VIP XP is earned strictly from real-money top-ups**, never Marketplace trades.
* **Economic Sinks:** 5–10% Marketplace tax (slightly discounted at mid-VIP tiers), consumable destruction, gear dismantling, and seasonal War Kits.
* **Account-Bound Items:** Gacha Martial Manuals, VIP milestone rewards, *Heaven Usurping* relics, and leadership trophies remain bound.
* **Anti-RMT Guardrails:** Dynamic price bands (±30–50% of rolling 7-day average), anonymous lowest-price-first listings (no direct 1-on-1 trade), **Bind-on-Purchase** (1-trade rule), and a Third-Rate + Faction Trial gate for selling.

---

## 8. Seasonal Faction Wars & 30-Day Leadership

### 4-Week Seasonal Cycle (Synced to War Pass)
| Week | Phase | Core Activity | Betrayal |
| :--- | :--- | :--- | :--- |
| **Week 1** | **Preparation** (*Uneasy Peace*) | Stockpile pills/kits, upgrade formations, set 2.5D garrisons | Open |
| **Week 2** | **Escalation** (*Border Skirmishes*) | Push Regional Truce Meter, qualify for Leadership Trials, gather *Heaven Usurping* clues | Open |
| **Week 3** | **War Week** (*Broken Truce*) | Main Faction War strongholds + Alliance Assembly & Heavenly Demon Succession finals | **Locked** |
| **Week 4** | **Resolution** (*The Reckoning*) | New 30-day leaders crowned; **Heaven Usurping Executive** co-op boss spawns; territory & payouts settle | **Locked** |

### Asymmetric Leadership Paths (30-Day Terms)
* **Orthodox Alliance:** 7 **Clan Masters** (top seasonal performer per clan). **Alliance Leader** decided 50/50 by the **Martial Assembly** (2.5D tournament) and **Alliance Council Vote** (weighted votes from Clan Masters and active high-merit members).
* **Heavenly Demon Cult:** 4 **Demon Lords** (Hall Trials + War Week score). **Heavenly Demon** decided purely by the **Blood Succession Gauntlet** (PvE damage trials + 1v1 2.5D final), gaining authority to appoint Demon Generals.

### Three-Front Participation & Leadership Guardrails
* **Three War Fronts:** **Frontline Strongholds** (PvP/high-CP raids), **Supply Lines & Sabotage** (async PvE/crafting by all players that apply direct buffs/debuffs to Frontline fortresses), and **The Shadow Front** (co-op *Heaven Usurping* interception guaranteeing personal rewards).
* **Leader Powers & Limits:** 2.5D hub statue, exclusive aura, server banner, **Coronation Red Envelope** shower for the whole faction, and 1–2 daily Strategic Decrees (e.g., *Qi Surge*, *War Rally*). No hidden unbeatable PvP stats or player-kick powers. Underdog point scaling protects lower-population factions.

---

## 9. Monetization & Store Compliance

### Full Top-Up-for-Power Stack
1. **VIP Tiers (*Murim Patronage*, 12–15 Tiers):** Cumulative top-up progression (plus minor daily login VIP XP drip up to VIP 2–3). Unlocks 2x/3x battle speed, extended offline caps, extra Alchemy/Blacksmith queues, bonus boss entries, reduced market tax, prestige courtyard themes, and **Faction Red Envelopes** (gifting free Jade/Qi to allies on major milestones).
2. **Gacha Banners (*Pavilion of Lost Arts*):**
   * *Core Banner:* Rare → Mythic/Forbidden Martial Manuals & signature weapons (duplicates star-up/awaken skills and upgrade 2.5D VFX).
   * *Featured Limited Banner (2-Week Rotation):* Faction Mythic arts & *Heaven Usurping* relics with visible **hard pity counters** (e.g., Legendary at 50, Featured Mythic at 100–120).
3. **Top-Up Milestones:**
   * *First Top-Up (~$0.99+):* Signature Epic weapon, starter manual, and ink-wash aura.
   * *Cumulative Tracks:* Permanent + weekly reset top-up ladders.
   * *Trigger Pop-Up Packs (2-Hour Window):* Contextual offers upon hitting new Martial Realms, unlocking regions, or failing a Breakthrough Trial twice.
4. **Passes & Subscriptions:** Monthly Jade Card ($4.99), Supreme Cultivation Card ($14.99), 30-Day Seasonal War Pass ($9.99–$19.99), and 1–2 Week Mini Event Passes ($4.99–$9.99).
5. **Direct-to-Consumer (DTC) Webshop:** Planned post-launch web top-up portal offering bonus Jade to improve margins.

### Compliance Guardrails
* All gacha rolls, pity increments, VIP XP grants, and IAP receipt validations run strictly on the authoritative backend with an immutable currency ledger.
* Exact per-item drop rates and pity rules are published directly inside the banner UI, with regional age-gating hooks built into the store layer for global App Store / Play Store compliance.

---

## 10. UI/UX & Portrait Mobile Design

### Portrait Screen Anatomy
* **Top Status Bar (~10%):** High-res 2D bust portrait + VIP badge, Martial Realm, CP, Silver & Jade wallet.
* **Event & Deal Ribbon (Overlay):** Thin Regional Truce Meter at top-center; collapsible side icon ribbon for Top-Up deals, War Pass, and Trigger Packs (grouped to prevent red-dot fatigue).
* **2.5D Live Viewport (~48%):** Interactive lit 3D arena; touch-and-drag spawns the floating joystick.
* **Combat & Control Strip (~12%):** 3–4 active skills, glowing **Refine / Breakthrough** button, and Auto-Move / Auto-Skill / Speed toggles.
* **Quick-Action & Chat Bar (~18%):** Qi/sec rate, quest/*Heaven Usurping* clue tracker, offline-claim chest, collapsible 2-line chat.
* **Bottom Navigation Bar (~12%) — 5 Thumb-Zone Tabs:**
  1. **Character:** 4 progression pillars, equipment, high-res portrait, cosmetic wardrobe.
  2. **Pavilion:** Gacha banners, VIP Patronage, Jade Store, Crafting & Martial Exchange.
  3. **Arena (Center Home):** Live 2.5D viewport, Breakthrough Trials, Boss Hunts.
  4. **Organization:** Clan/Hall hub, entry trials, ranks, Betrayal/Transfer hall, Leadership screens.
  5. **World:** Murim map, Regional Truce Meter, Investigation Board, PvP/Tournaments. *(Friends, Mail, Rankings, Collection Book, and Settings live in a top-right slide-out drawer.)*

### UX Signatures
* **Faction-Reactive UI Theme:** Shifts dynamically from Weathered Ink & Bronze (Quiet Village) → Jade & Gold (Orthodox Alliance) → Obsidian & Crimson (Heavenly Demon Cult), flipping immediately upon Betrayal.
* **Offline Claim Scroll:** Transparent ink-wash summary of time away, Qi earned, loot found, and VIP/Jade Card bonuses.
* **Mobile Ergonomics:** Unity Safe Area anchors, 14pt+ readable typography, clean K/M/B number formatting, and color-coded combat text.

---

## 11. Technical Architecture (Unity 6 & Authoritative Backend)
* **Client Engine:** **Unity 6.3 LTS** (supported through Dec 2027) or **Unity 6.6** (Fast Enter Play Mode, Native Dictionary Serialization, Content Directories) with **3D URP**.
* **UI & Animation:** uGUI or UI Toolkit with Safe Area support; Unity 2D Animation or Spine for modular 4–5 head skeletal rigs; Shader Graph for ink-wash VFX and lit sprites.
* **Performance Budget:** Locked camera, baked 3D environment lighting, target under ~100 draw calls for cool, battery-friendly idle sessions on mid-range mobile devices.
* **Authoritative Backend:** Recommended **ASP.NET Core (C#)** to share core data models and progression/combat formulas directly with the Unity client. Handles auth, server-timestamped offline gains, immutable Jade/Silver ledgers, atomic Marketplace trades, gacha RNG/pity, and regional Truce Meter / Season state.
* **Data Architecture:** ScriptableObjects for local prototyping mirrored to server JSON/database schemas.

---

## 12. Phased Build Roadmap & Risk Mitigations

### Build Order
1. **M0 — Economy & Systems Sheet:** Idle Qi/sec curves, breakthrough sinks, VIP/Gacha drop tables, and 11-org starter kit balance.
2. **M1 — Unity 2.5D Core Prototype:** 1 lit 3D arena, 1 skeletal sprite, floating joystick + auto toggles, idle Qi gain, and 1 Breakthrough Trial.
3. **M2 — Quiet Village Vertical Slice:** Final Manhwa + Ink-Wash visual bar, 5-tab UI shell, 3 enemies + 1 boss, Faction Entry Trials, and offline claim scroll.
4. **M3 — Authoritative Backend & Monetization Core:** Auth, server saves, offline calculation, IAP receipt validation, Gacha/VIP ledger, and anti-cheat combat summary checks.
5. **M4 — All 11 Organizations & Betrayal:** Shared-rig modular robes/VFX, 11 entry trials, Organization hub, and Sect Transfer / Escape Gauntlet betrayal flow.
6. **M5 — Economy, Social & Investigation:** 3 Crafting stations, Martial Exchange with Anti-RMT bands, Co-op bosses, and *Heaven Usurping* Investigation Board.
7. **M6 — Seasonal Wars & Leadership Launch:** 4-week War cycle, Regional Truce Meter, 3 War Fronts, Alliance Assembly / Blood Succession, and Red Envelopes.

### Key Risks & Mitigations
* **11-Org Content Bloat:** Mitigate via shared 2D skeletal rigs, shader-driven VFX palettes, and compact launch kits (1 passive + 2 starter skills per org).
* **Whale vs. F2P Imbalance:** Mitigate via Faction Red Envelopes, 3-Front War contribution (Supply Lines & Shadow Front), and a 15–25% manual skill bonus.
* **Marketplace RMT & Inflation:** Mitigate via dynamic price bands, anonymous listings, Bind-on-Purchase, and heavy consumable/War Kit sinks.
* **Faction Population Skew:** Mitigate via underdog war point scaling and discounted Betrayal transfers toward the smaller faction.