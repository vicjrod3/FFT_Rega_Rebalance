# Battle audit: every story battle, bosses against vanilla (2026-12-31; recommendations only, nothing built)

Regabond asked for three things:
- go through all battles and recommend changes to gear, jobs, units, weapons and items;
- keep boss fights about as hard as vanilla's, by the numbers;
- add job diversity, so players fight the new features instead of mostly Knights and Thieves.

**Data:**
- tools/encounter_dump.py writes research/data/encounters.tsv: every ENTD unit.
- tools/battle_audit.py writes research/data/battle_audit_*.tsv: battles, bosses, premium and HP fixes.
- Vanilla numbers come from the game exe (job, weapon, armor and item records; layouts from skeewirt's
  fft-tic-reference). Ours come from Options/Base.

Ids are BA1….

## 1. How the bosses compare with vanilla
**The model:**
- A boss at its ENTD level against an on-level party reference: a Knight with the best shop sword, helmet and armor.
- It counts hits to KO the boss and the boss's hits to KO the Knight.
- Damage is PA × WP for vanilla, and 0.65 × PA × WP × spread for our core.
- Brave, evasion, reactions and abilities are left out, because Regabond asked for the raw numbers.

**What it shows:**
- **Every fight is about 4× longer to finish and about 2× safer to survive.** For example, Elmdor at Limberry Keep
  takes 2.0 → 9.0 hits, and he needs 2.1 → 9.6 hits to KO the Knight.
  - That's the 3.0 core working as designed: a Knight takes about 8 hits, so fights run 2–3× vanilla's length.
  - So "as hard as vanilla" can't mean the same hit counts.
- **It means the boss stands the same distance above its own troops as in vanilla.** I call that the boss's
  **premium**: its HP, PA and MA divided by a generic enemy Knight's at the same level.
  - Vanilla's premium is how the game makes a boss feel like a boss. If we keep it, the boss feels the same inside
    our longer fights.

**Premium kept, per boss** (research/data/battle_audit_premium.tsv; 1.00 means exactly vanilla's):
| Boss (battle) | HP premium, vanilla → ours | kept | PA kept | Cause |
|---|---|---|---|---|
| Zalbag (401 Ziekden) | 1.41 → 1.25 | 0.89 | 1.00 | HP multiplier capped at 255 |
| Vormav-type Divine Knight (403 Dorter, 440, 461, 462) | 1.43–1.49 → 1.24 | 0.83–0.87 | ~1.0 | cap |
| Wiegraf (424 Vaults, 432 Riovanes Keep) | 1.66 → 1.24 | **0.74** | 1.09 | cap |
| Elmdor (433 Roof, 456 Keep, 457 Undercroft) | 1.70 → 1.24 | **0.73** | 1.0–1.08 | cap |
| Elmdor, Ch4 Sanctuary row (462) | 1.67 → 1.25 | **0.75** | 1.15 | cap |
| Celia / Lettie (433, 454, 456) | 1.38–1.44 → 1.19–1.24 | 0.86 | 1.0–1.2 | cap |
| Balk (439 Lost Halidom, 447 Beddha) | 1.37–1.39 → 1.15 | 0.83 | 1.06–1.16 | cap |
| Dycedarg (459) | 1.42 → 1.25 | 0.88 | 1.21 | cap |
| Gafgarion (405, 414, 415), Izlude, Zalmo, Kletian, Malak, Delita | — | 0.92–1.04 | 1.0–1.35 | fine |
| Cúchulainn (416) | 0.49 → 0.77 | **1.57** | 1.00 | its 65 multiplier doubled |
| Belias (432 Gigas row) | 0.80 → 0.81 | 1.01 | **0.82** | PA |
| Zalera (457 Death Seraph) | 0.62 → 0.87 | **1.40** | 0.94 | multiplier doubled |
| Adrammelech (459 The Wroth) | 0.79 → 0.81 | 1.03 | **0.79** | PA |
| Hashmal (440 Bringer of Order) | 0.60 → 0.87 | **1.45** | 1.01 | multiplier doubled |
| Ultima (441 High Seraph) | 0.62 → 1.42 | **2.29** | **0.78** | multiplier doubled; PA |
| Ultima 2nd form (441 Arch Seraph) | 1.26 → 1.13 | 0.90 | **0.74** | monster base |
| Ultima Demons (456) | 1.68 → 1.44 | 0.86 | 0.77–0.83 | monster base, PA |

**Why this happens:**
- Core 3.0 step 1 raised every job's HP multiplier by the Squire's step (80 → 158, ×1.98).
- Vanilla's tough story rows (Wiegraf 200, Elmdor 190, Vormav 165) would need 326–395. The value is one byte, so
  they stop at 255. Generic Knights went 120 → 205, so the gap between boss and troops shrank.
- The Lucavi with small vanilla multipliers (Cúchulainn 65, Hashmal 83, Zalera 85, Ultima 70) doubled with
  everyone else and became tankier than vanilla.

**Recommendations:**
- **BA1. Restore boss HP through HP growth, not the multiplier (data, JobData).** A faster HP growth constant gives
  the HP back without passing the 255 cap. Computed so each boss's premium matches vanilla at its main battle's level
  (research/data/battle_audit_hpfix.tsv):

  | Row | Boss | HP growth 30 → | HP at that level, now → new |
  |---|---|---|---|
  | 8 | Zalbag (Ch1 row) | 17 | 203 → 230 (L8) |
  | 36 | Divine Knight (Vormav) | 22 | solved over L9–58; within 3% except L9 (−7%) |
  | 40 | Wiegraf (White Knight) | 17 | 304 → 405 (L27) |
  | 27 | Elmdor (Ark Knight) | 17 | 336 → 460 (L33) |
  | 51 | Elmdor (Ch4 row) | 19 | 411 → 546 (L47) |
  | 45 / 46 | Celia / Lettie | 23 | 312 → about 355 / 297 → about 340 |
  | 43 | Balk | 22 | 418 → 511 (L55) |
  | 9 | Dycedarg | 24 | 390 → 444 (L43) |

  - These rows are enemy-only, so no playable character changes.
  - One row is used at several levels: Wiegraf's at 20/27/28, Elmdor's at 33/41/43. Growth 17 overshoots a little
    at the higher levels (about +5%), which is acceptable for later appearances.
- **BA2. Trim the Lucavi that got too tanky (data, JobData HPMultiplier).** Ultima ("High Seraph")
  158 → 70, Cúchulainn 158 → 100, Hashmal 178 → 125, Zalera 178 → 125. That brings each to vanilla's premium.
- **BA3. Give back the Lucavi's PA (data, JobData PAMultiplier):**
  - Belias, Adrammelech: 139–142 → 170.
  - Ultima ("High Seraph"): 113 → 145.
  - Ultima's second form ("Arch Seraph"): 120 → 160.
  - Ultima Demons: 140 → 170.
  The monster-pass PA tuning (tune_monster_pa) left these under vanilla's premium; this restores ×1.0.
- **BA4. Keep "Boss level bonus" at +0 and never add levels to bosses** (N6 E6). Levels push the boss and its
  growth together, so BA1–BA3 are the precise fix.
- **BA5. Re-check after BA1–BA3** with tools/battle_audit.py. Every boss should show HP and PA premium kept within
  0.95–1.05. The tool prints both.

**What the numbers don't cover:**
- Boss abilities (Shirahadori, Stasis Sword, Ultima, Lucavi spells) use the core 0.65 scale like player abilities.
  The spell column shows bosses' spells at 3.5–6 casts to KO our Knight, against 3–6 in vanilla, so they're already
  close.
- Brave and Faith, and the difficulty multiplier on Hard, are unchanged.

**Built 2026-12-31 (BA1–BA5; Regabond's boss rule):** tools/boss_premium.py solves each row against vanilla's
premium over every story battle it fights in, and writes both JobData copies.
- BA1 HP growth: 8 → 17, 9 → 24, 27 → 17, 36 → 22, 40 → 17, 43 → 22, 45/46 → 23, 51 → 19.
- BA2 HP multiplier: Zalera 178 → 127, Hashmal 178 → 123, Ultima 158 → 68, Cúchulainn 158 → 99.
- BA3 PA multiplier: Belias 142 → 174, Zalera 145 → 147, Ultima 113 → 146, Adrammelech 139 → 172, Ultima's second
  form 120 → 155, Ultima Demon 140 → 174.
- BA5 check: every appearance is within 5% of vanilla's premium except:
  - Vormav's row at L9 (−7%);
  - the Ultima Demon at L30 (+12%; one row spans L30–47).
- Caveat: the Lucavi use the monster base. The vanilla monster PA/MA base is assumed equal to ours, because the vanilla
  spawn row isn't in our sources. Their HP premium also relies on the 35 → 120 monster HP base.
- Untested in game.

## 2. Job diversity (Regabond: "fight the new features")
**Today:**
- Story generics are Squire 143, Knight 88, White Mage 70, Archer 43, Thief 30.
- Geomancer appears in one battle (460). Performer / Dancer, Mime, Dark Knight and Onion Knight appear in none.

**The rules for every swap below:**
- Never touch a named unit, guest or scripted unit.
- Keep the battle within its 9-look budget.
- Keep the generic's level and its "auto" gear (our flat-WP gear rules apply).
- Change only the job byte, the skillsets and the R/S/M.

**What each new job shows the player:**
| Job (as enemy) | What it shows | AI note (research/enemy_ai.md) |
|---|---|---|
| Chemist with Oil Flask | oil, then fire for extra damage | rare (Regabond): two in the game, BA36 and BA38, both next to Black Mages |
| Geomancer | terrain on-hit innate | passive, so the AI gets it free |
| Monk | the new Monk arts | uses them well |
| Squire / Knight | new abilities (Stand Fast, Defend, Rampart-adjacent) | Defend use to be checked |
| Performer | songs while dancing (K1), Encore Step, Dread March | untested on AI |
| Time Mage | Haste/Slow pressure | fine |
| Dark Knight (WotL Restoration job) | HP/Brave trades | needs WotL Restoration loaded; ENTD with its job id breaks without it |
| Mime | copies the last action | only next to an acting ally |

## 3. Per battle (story battles; party level = median fixed generic level)
Format: generic jobs now → BA swap. Named units stay. Gear stays auto unless stated.

Swaps rework (Regabond, 2026-12-31): spread the swaps over the full chapter-appropriate roster. Oil Flask Chemists
are rare, two in the whole game (BA36, BA38), both next to Black Mages. Each swap adds at most one look; every battle
stays inside its 9-look story budget. Letters (BA15b) mark the extra swaps of one battle.
**Lesson rule (Regabond, 2026-12-31):** never swap a unit that teaches a terrain or positional lesson (high-ground
snipers, a unit guarding a choke point, a bridge or a ledge). Such units are flagged "lesson unit" in the tables.
Story battles place their units with the battle event's WarpUnit commands, not the ENTD x/y (only a parking column).
tools/battle_positions.py lists each slot's real starting tile and height: it reads the event and the map through Mod
Studio's readers. Every swap is checked with it before it is built.

**Tier rule (Regabond, 2026-12-31):** a battle's swaps use only jobs at or below the job-tree tier a party could
plausibly have by then:
- Ch1 (L1–8): base jobs only (Squire, Chemist, Knight, Archer, Monk, White/Black Mage, Thief). A Time Mage is allowed
  only where vanilla already fields one.
- Ch2 from L13: tier 2 (Time Mage, Mystic, Orator, Geomancer, Lancer).
- Ch3 from L24: Samurai, Ninja, Summoner. Arithmetician and Performer start in Ch4.
- Ch4: Mime from L36, Dark Knight (WotL) from L45.
"(tier)" marks a swap changed by this rule. Regabond's own picks override it where he says so. Chapter 1 is locked (BA8 settled by the position check).
Roster by chapter (the jobs available in principle):
- Ch1: Squire, Chemist, Knight, Archer, Monk, White/Black/Time Mage, Thief, Orator, Geomancer, Lancer.
- Ch2 adds Mystic and Summoner.
- Ch3 adds Samurai, Ninja, Arithmetician and Performer.
- Ch4 adds Mime, and Dark Knight when WotL Restoration is loaded (otherwise the swap uses the job in brackets).

### Item seeding (Regabond, 2026-12-31)
Each battle seeds 1–3 key pieces on chosen units (Items column). Everything else stays on auto-equip.
- **What the pieces do:**
  - fit the unit's role or secondary skillset (MA gear on casters and on units with a magic secondary, PA gear on
    Martial Arts or Steel units, Move/Jump on flankers and Throw Items units);
  - give shields to Guardian units.
- **Rules:**
  - Only items sold by that point (shop progress: Ch1 ≤4, Ch2 ≤8, Ch3 ≤12). No Legendary or rare items, except a
    unit's E3 trophy.
  - gear_rules.md and the stacking caps apply.
- **Economy:** a seeded piece can drop through E1 (15%). Every pick here is already in shops at that point, so drops
  don't break the economy.
- **Consumables:** the ENTD can't hold them, so Throw Items units get Move/Jump gear to reach allies instead.

### Chapter 1 (Regabond's list)
| Battle | Enemies now | Recommendation | Items (seeded; the rest auto) |
|---|---|---|---|
| 388 Gariland (L1) | Squire ×4, Chemist | **BA6** keep vanilla. | none (the tutorial-level opener stays plain) |
| 389 Mandalia (L1) | Squire ×4, Thief, Red Panther | **BA7** one Squire → Archer. | the new Archer: Battle Boots (Move +1), so it kites |
| 385 Dorter Slums (L3) | Archer ×3, Black Mage ×2, Knight; White Knight | **BA8** the Archer in slot 5 (L3, starts at (9,7) on the ground, height 3) → White Mage (Regabond). The slot-6 Archer starts on the rooftop corner at (9,14), height 17, the map's highest tile: **lesson unit, never swap**. The slot-4 Archer (8,4, height 7) also stays. Positions come from the battle event's WarpUnit (event 34; tools/battle_positions.py) and the map's tile heights. | White Mage (slot 5): Mythril Vest (MA +1) on its heals. The rooftop sniper: unchanged (lesson unit) |
| 386 Sand Rat's Sietch (L3) | Knight ×3, Monk ×2, Archer | **BA9** one Knight → Squire (Steel, plus Evasive Stance as support so the AI uses Defend). | Squire (Steel): Bronze Helm (HP), with Evasive Stance it is the tank. One Monk: Headband (PA +1) |
| 395 Brigands' Den (L5) | Thief ×3, White Mage ×2; Knight | **BA10** one Thief → Archer (tier: no Time Mage in the vanilla fight). | Knight (lieutenant): Iron Sword (PA +1, Speed −1; its E3 trophy). One White Mage: Mythril Vest |
| 399 Lenalian Plateau (L5) | Knight ×2, Black Mage ×2, Time Mage; Knight | **BA11** one Knight → Mystic (Regabond's pick; overrides the tier rule). | Mystic: Mythril Helm (MA +1). Knight lieutenant: Mythril Sword (its E3 trophy). One Black Mage: Flame Rod |
| 400 Windmill Shed (L6) | Monk ×2, Knight; White Knight, Chocobo | **BA12** the two Monks get different ability sets (one with Inner Calm). | Monk with Inner Calm: Headband. White Knight: Mythril Sword (trophy) |
| 401 Ziekden (L8) | Knight ×4, Black Mage ×2; Knights, Zalbag | **BA13** one Knight → Lancer (Regabond's pick; overrides the tier rule), one Knight → Squire (Steel; Evasive Stance support for Defend). BA1 for Zalbag. | Lancer: Spiked Boots (Jump +1) for its dive. Knight lieutenant: Knightslayer (trophy). Black Mage: Thunder Rod |

### Chapter 2 (LOCKED by Regabond 2026-12-31: team loadouts)
From Chapter 2 on, each battle mixes a few job swaps with several **loadouts**: a secondary skillset plus a
support, reaction or movement on a unit that keeps its job. A loadout costs no look. Loadouts use the ENTD unit's
secondary (byte 11), reaction, support and movement fields.
- **AI notes** (research/enemy_ai.md): the AI uses secondary skillsets and Throw Items (vanilla Chemists do).
  Passive supports and reactions (Guardian, Counter, Parry) need no AI.
- **What each skillset shows** (JobCommandData):
  - Fundaments: Steel (Brave on an ally within 2).
  - Arts of War: Stand Fast (self Brave +10, no knockback).
  - Martial Arts: Inner Calm.
  - White Magicks: Prayer (ally Faith +10).
  - Items: Throw Bombs.
  - Defend is the Evasive Stance command every unit has. The AI only takes the stance when Evasive Stance is its
    equipped support, so a "Defend" unit gets that support.
- **Self-buffs and Steel** (Stand Fast, Inner Calm, Steel) are flagged "AI check" until the AI piece confirms they're
  used.
- **Lesson units:** each slot is picked with tools/battle_positions.py when the battle is built, never a lesson unit.
- **Monks:** no Ch2 Monk swaps. Martial Arts appears as a Knight's secondary instead.
- **Team loadouts (Regabond, 2026-12-31):** Regabond sets the primary jobs. Every other ability (secondary, reaction,
  support, movement) is designed per battle as a team, so the units combo. Each row ends with "Why it's interesting".
  - R/S/M picks follow the tier rule: base-job abilities before L13, tier-2 (Swiftspell, Critical Quick, Attack
    Boost) from L13.
  - Every slot is checked with tools/battle_positions.py when it's built. Lesson units keep their vanilla setup.

| Battle | Enemies now | Recommendation | Items (seeded; the rest auto) |
|---|---|---|---|
| 403 Dorter (L9) | Thief ×2, Archer ×2, Black Mage ×2; Divine Knight | Primary jobs as drafted (no swaps). Slot 4 Archer (5,8 roof): Items + **Throw Items** (BA14), Concentration. Slot 5 Archer (3,8): Aim + Speed Surge. Slot 1 Thief: Arts of War (Stand Fast, AI check) + Vigilance (BA14b). Slot 6 Thief: Steal + Gil Snapper. Slot 7 Black Mage: Items (BA14c, Phoenix Down) + Magick Counter. Slot 8 Black Mage: Black Magicks + Arcane Strength. **Why it's interesting:** the roof line is self-sustaining. The Throw Items Archer revives and potions the mages from range, the mages punish whoever climbs, and the Thieves come down to strip you. Kill the Archer first or the fight drags. | Throw Items Archer: Battle Boots (Move +1) to reach the mages. Black Mage with Items: Hempen Robe (HP). Black Magicks mage: Wizard's Hat |
| 405 Zeirchele Falls (L9) | Knight ×5; Gafgarion | All five stay Knights (BA15, secondaries only). Knight A (slot 4, L11): Fundaments (Steel) + Guardian, beside Gafgarion. Knight B (slot 8): Martial Arts (Inner Calm) + Counter. Knight C (slot 5): Items + Throw Items. Knight D (slot 6): Black Magicks + Parry (Regabond: less healing on Gafgarion's team). Knight E (slot 7) keeps vanilla. **Why it's interesting:** a Knight wall with one lifeline. Steel raises Gafgarion's Brave, Guardian stops you breaking his gear, and Knight D adds magic damage. The item Knight is the team's only sustain, so take it out and the wall stops recovering. | Guardian Knight A: Mythril Shield (Silence ward). Knight D (Black Magicks): Mythril Sword (MA +1). Martial Arts Knight B: Headband (PA +1) |
| 407 Zaland (L11) | Knight ×2, Black Mage ×2, Archer ×2 | **BA16** one Archer → **Thief** (Regabond). No other swaps. The Thief (ex-slot 6, 1,10): Steal + Move +1, aimed at your back line. The slot 5 Archer: Fundaments (Steel) + Concentration, Steeling the slot 4 Knight. Slot 1 Knight: Items + Throw Items. Slot 4 Knight: Arts of War + Parry. Slot 2 Black Mage: Black Magicks + Magick Counter. Slot 3 Black Mage: White Magicks (Cure) + Arcane Strength. **Why it's interesting:** a pincer. The Thief flanks to steal while the Steeled Knight hits hard up front. The mage pair is both damage and a backup healer, and the item Knight keeps them alive. | Thief: Battle Boots (Move +1) for the flank. Knight with Arts of War: Iron Sword. White Magicks Black Mage: Mythril Vest |
| 409 Balias Tor (L12) | Knight ×2, Archer ×2, Summoner ×2 | **BA17** both Summoners stay; one Knight → **Lancer** (Regabond). The Lancer: Jump + Items (Phoenix Down) + Counter Tackle; it jumps the back line. The other Knight: Fundaments (Steel) + Guardian, beside the Summoners. Summoner A: Black Magicks (secondary) + Magick Counter. Summoner B: White Magicks + Arcane Defense. Archer A: Items + Throw Items. Archer B: Aim + Speed Surge. **Why it's interesting:** the Summoners' charge times are the clock. The Lancer's Jump pulls your units out of position just as the summons land, while the Guardian Knight screens the casters and the item Archer revives anything you kill. | Lancer: Spiked Boots. Guardian Knight: Mythril Shield. Summoner with Black Magicks: Wizard's Hat |
| 411 Goug Lowtown (L13) | Thief ×4, Archer ×2, Summoner ×2 | **BA18** one Thief → **Geomancer** (Regabond). No other swaps. Geomancer: Geomancy + Attack Boost, on the high roof ledge (Ignore Weather not needed). Thief A (slot 2, L15): Steal + Sticky Fingers. Thief B (slot 3): Items + Throw Items. Thief C (slot 9): Fundaments (Steel) + Vigilance. The slot 10 L1 Thief stays as it is (scripted). Archer A: Aim + Concentration. Archer B: Items + Archer's Bane. Summoner A: Summon + Critical Quick. Summoner B: Time Magicks (Haste) + Mana Shield. **Why it's interesting:** a back-alley ambush in layers. Hasted Thieves rush to steal, the Geomancer turns the rooftops' terrain on whoever climbs, and the Summoners behind them need a real push to reach. | Geomancer: Headband (PA +1). Summoner with Time Magicks: Mythril Vest. Throw Items Thief: Battle Boots |
| 413 Balias Swale (L14) | Knight ×2, Archer ×2, Black Mage ×2 | **BA19** one Black Mage → **White Mage with Black Magicks as secondary** (Regabond). No other swaps. The slot 2 Archer on the peak (1,10, height 14.5) is a **lesson unit**: no changes. The White Mage: White Magicks / Black Magicks + Arcane Defense, so it heals and nukes. The other Black Mage: Time Magicks (Haste, Slow) + Swiftspell. Slot 1 Knight: Fundaments (Steel) + Guardian, beside the sniper ridge. Slot 4 Knight: Martial Arts (Chakra, Inner Calm) + Counter. The slot 3 Archer (10,9): Items + Throw Items. **Why it's interesting:** a tempo fight. Slow on your front line and Haste on their Knights decide the trades, the hybrid White Mage flexes between healing and burst, and the ridge sniper still punishes the low ground. | White Mage with Black Magicks: Wizard's Robe (MA +2, the Ch2 caster's prize). Martial Arts Knight: Headband. Swiftspell Black Mage: Mythril Helm |
| 414 Golgollada (L15) | Knight ×3, Archer ×2, Time Mage ×2; Gafgarion | **BA20** one Time Mage → White Mage (as drafted). The remaining Time Mage: Time Magicks (Haste on Gafgarion, Slow) + Swiftspell. The White Mage: White Magicks + Items (Phoenix Down). Knight A next to Gafgarion: Fundaments (Steel) + Guardian (BA20b). Knight B: Arts of War (Rend Speed) + Parry. Knight C: Martial Arts + Counter. Archer A: Items + Throw Items (BA20c). Archer B: Aim + Concentration. **Why it's interesting:** everything feeds Gafgarion. Haste, Steel and Guardian make him a hasted, high-Brave Fell Knight whose Fell Sword scales, so you need to break the support chain (the Time Mage first) before he snowballs. | Time Mage (Haste on Gafgarion): Mythril Vest. Guardian Knight: Golden Shield (halves Dark, Gafgarion's theme). Martial Arts Knight: Headband |
| 415 Lionel Gate (L15) | Knight ×3, Archer ×2, Summoner; Gafgarion | **BA21** one Knight → Geomancer, **BA21b** one Archer → Mystic (as drafted). Geomancer: Geomancy + Attack Boost at the gate. Mystic: Mystic Arts (Doubt Faith on your casters) + Absorb MP. The Summoner: Summon + Items (BA21d). Knight A: Martial Arts + Counter (BA21c). Knight B: Fundaments (Steel) + Guardian, beside Gafgarion. The other Archer: Fundaments (Steel) + Parry (BA21e). **Why it's interesting:** the gate is a choke point. The Mystic weakens your magic as you approach, the Geomancer hits you with terrain in the gap, and two Steel users push Gafgarion's Brave toward his Fell Sword cap. | Mystic: Mythril Helm. Geomancer: Power Gauntlets (PA). Guardian Knight: Mythril Shield |
| 416 Oratory (L30) | Cúchulainn and 2 summons | BA2 (built). | — |

### Chapter 3 (team loadouts; Regabond's calls complete 2026-12-31: "that'll cover chapter 3")
Same scheme as Chapter 2: 1–2 job swaps and 2–3 loadouts per battle. The tier rule applies: tier-2 jobs from the
start; Samurai, Ninja and Summoner from L24.

| Battle | Enemies now | Recommendation | Items (seeded; the rest auto) |
|---|---|---|---|
| 417 Gollund (L20) | Thief ×3, Chemist ×2, Orator | **BA22** one Thief → Geomancer. The Orator on the cliff (2,5, height 16) is a **lesson unit** (a gunner on high ground): no changes. Geomancer (ex-slot 4, 2,7): Geomancy + Attack Boost. Thief A (slot 1, L21): Steal + Sticky Fingers. Thief B (slot 5, 1,1): Fundaments (Steel) + Vigilance, steeling the Geomancer. Chemist A (slot 2): Items / White Magicks + Auto-Potion. Chemist B (slot 3): Items + Throw Items + Safeguard. **Why it's interesting:** a dirty-tricks fight. The Thieves strip your gear while the Chemists keep everyone topped up from the slope, and the Orator shoots down from the cliff. Rushing the healers means climbing into the gunner's sightline. | Throw Items Chemist: Germinas Boots (Move/Jump +1) to reach allies on the slope. Thief with Steel: Headband. Geomancer: Power Gauntlets |
| 420 Lesalia Postern (L21) | Knight ×3, Monk ×2; Zalmo | No job swaps (Regabond). **BA23** Knight A keeps its job with Time Magicks as secondary (Haste on Zalmo, Slow on you) + Mana Shield. Knight B beside Zalmo: Fundaments (Steel) + Guardian. Knight C: Arts of War (Rend Magick on your casters) + Parry. Monk A: Martial Arts + Counter. Monk B: Items + Throw Items + Lifefont. **Why it's interesting:** protect-the-preacher in reverse. A Hasted, Guardian-covered Zalmo keeps casting while the Monk wall counters anything that rushes him. Slow or break the Time Magicks Knight first or Zalmo gets two turns to your one. | Time Magicks Knight A: Mythril Sword (MA +1) and Mythril Helm (MA +1) for its spells. Guardian Knight B beside Zalmo: Golden Shield (halves Dark). Martial Arts Monk: Jujitsu Gi (PA +1). |
| 422 Vaults 2nd (L24) | Dragoon ×3, Time Mage ×2, Chemist; Izlude | **BA24** one Dragoon → Ninja. Ninja: Throw + Steal + Vigilance (Dual Wield waits for Ch4). Dragoon A: Jump + Fundaments (Steel) + Dragonheart. Dragoon B: Jump + Items + Counter Tackle. Time Mage A: Time Magicks (Haste on the Dragoons) + Swiftspell. Time Mage B: Black Magicks + Critical Quick. Chemist: Items + Time Magicks (Slow). **Why it's interesting:** Jump timing is the threat. Hasted Dragoons land sooner than you expect, the Ninja picks off whoever dodges, and Swiftspell means the Time Mage reacts within a turn. Spread out or eat two Jumps at once. | Dragoons: Mythril Spear (halves Lightning, immune Silence) on one. Swiftspell Time Mage: Wizard's Robe. Ninja: Battle Boots |
| 423 Vaults 3rd (L23) | Knight ×2, Archer ×2, Summoner; Izlude | **BA25** the corner Knight → Geomancer (Regabond): slot 1, starting at (9,9) in the north-east corner, floor height 7 like the rest of the room, so not a lesson unit. Battle 423 has no WarpUnit in its event; its ENTD x/y are the real tiles (map 59, 12×11). Geomancer: Geomancy + Attack Boost. The other Knight (slot 2, mid-room at 7,6): Martial Arts + Parry, guarding Izlude. Archer A: Items + Throw Items. Archer B: Aim (charged shots) + Concentration. Summoner: Summon + Time Magicks (Haste on Izlude) + Halve MP. **Why it's interesting:** a short, tight vault. Izlude gets Haste and a Parry bodyguard, the Summoner's big charge lands every few turns, and the item Archer keeps the line alive. The Summoner is the clock you have to stop. | Geomancer (slot 1): Power Gauntlets (PA). Summoner (Haste on Izlude): Mythril Vest. Parry Knight (slot 2): Ice Shield |
| 424 Vaults 1st (L23) | Knight ×4, Archer ×2, Black Mage; Wiegraf | **BA26** one Knight → Lancer, **BA26b** one Archer → White Mage. Lancer: Jump + Items + Dragonheart. White Mage: White Magicks + Time Magicks (Haste) + Arcane Defense. Knight A beside Wiegraf: Fundaments (Steel) + Guardian. Knight B: Martial Arts + Counter. Knight C: Arts of War (Rend Power) + Parry. Black Mage: Black Magicks + Swiftspell. **Why it's interesting:** Wiegraf's honour guard. Steel and Haste make his Holy Sword hit harder and sooner, Guardian protects his gear, and the Lancer dives your back line while the White Mage undoes your damage. Kill the healer or the guard never thins. BA1 for Wiegraf. | White Mage: Wizard's Robe. Guardian Knight beside Wiegraf: Ice Shield. Lancer: Spiked Boots. Black Mage: Magepower Gloves (MA) |
| 426 Grogh Heights (L26) | Squire ×2, Chemist ×2, Archer, Thief, Knight, Chocobo | **BA27** one Squire → **Performer** (Regabond; overrides the tier rule). Performer: Songs (Battle Chant, Seraph Song) / Dance (Slow Dance) + Encore Step (movement), singing from the middle of the band. The other Squire: Fundaments (Steel, Rush) + Counter Tackle. Knight: Fundaments (Steel) + Guardian, beside the Performer. Chemist A: Items + Throw Items. Chemist B: Items + Black Magicks. Archer: Aim + Concentration. Thief: Steal + Move +2. **Why it's interesting:** a deserter band with a bard. Two Steel users and Battle Chant stack Brave across the group while Encore Step heals whoever moves next to the Performer, so the band's hits grow every round. Silence or reach the Performer, which is guarded by Guardian and Counter Tackle, before the Brave snowballs. | Performer: Lamia's Harp (songs). Steel Squire: Headband (PA +1). Thief: Germinas Boots. |
| 428 Yardrow (L26) | Ninja ×3, Summoner ×2; Malak | **BA28** one Summoner → Time Mage. Time Mage: Time Magicks (Haste on the Ninjas) + Swiftspell. Ninja A: Throw + Steal + Vigilance. Ninja B: Throw + Fundaments (Steel) + Counter. Ninja C: Throw + Items + Move +2. The other Summoner: Summon + White Magicks + Halve MP. **Why it's interesting:** speed kills. Hasted Ninjas throw before you set up, Malak hits from range, and the Summoner heals or nukes depending on what you leave open. You need Slow or a choke to survive the opening. | Swiftspell Time Mage: Magepower Gloves. Ninja with Steel: Headband. Summoner (heals or nukes): Wizard's Robe |
| 430 Yuguewood (L27) | **All undead** (battle data): slots 1, 3 undead Black Mages (job 66), slots 2, 4 undead Time Mages (job 68), slot 5 Ghoul, 6 Ghast, 7 Revenant. No living enemies, no named units. | No job changes (Regabond). **BA29** the coven's sustain is **Death**, which heals an Undead target (formula 14) instead of killing it (vanilla amount; Regabond: no cap). The Ghoul, Ghast and Revenant also absorb Dark (vanilla job data), but no Dark-element spell exists in Black or Time Magicks, so Death stays the sustain. Black Mage A (slot 1): Black Magicks + Time Magicks (Stop, Slow) + Swiftspell, so Death lands fast. Black Mage B (slot 3): Black Magicks + Magick Counter. Time Mage A (slot 2): Time Magicks (Haste on the undead) + Black Magicks (Death on a hurt ally) + Mana Shield. Time Mage B (slot 4): Time Magicks (Slow, Stop) + Arcane Defense. **No** White Magicks, Items or Phoenix Downs: healing and revives hurt or kill undead. The monsters rise on their own when KO'd. **Why it's interesting:** a necromancer coven. Haste on the dead, Stop and Slow on you, and the mages Death their own allies back to strength. Your Cure and Phoenix Down are weapons here, so a White Mage or Chemist becomes your damage dealer. | Swiftspell Black Mage A: Wizard's Robe (MA +2, also helps Death land). Time Mage B (Slow/Stop): Mage's Cloak (magic evasion 20). Time Mage A: Mythril Vest (MA +1). |
| 431 Riovanes Gate (L28) | Knight ×4, Archer ×3; Malak | **BA30** one Knight → Samurai, **BA30b** one Archer → Geomancer. Samurai: Iaido + Doublehand. Geomancer: Geomancy + Attack Boost. Knight A: Fundaments (Steel) + Guardian, steeling the Samurai. Knight B: Martial Arts + Counter. Knight C (slot 8, 4,10): Arts of War + Parry. Archer A: Items + Throw Items. Archer B: Aim + Concentration. **Why it's interesting:** a castle gate that hits back. The Samurai's Iaido sweeps the courtyard, the Steeled front line trades well, and the archers on the walls revive and snipe. Breaking in means taking the Samurai's sweep. | Samurai: Power Gauntlets (PA), its Iaido scales. Guardian Knight: Ice Shield. Throw Items Archer: Germinas Boots |
| 432 Riovanes Keep | Belias summons, Wiegraf | BA1, BA3 (built). | — |
| 433 Riovanes Roof | Elmdor, Celia, Lettie | BA1 (built). | — |

#### Ch3 secondaries revised: every skillset shown (Regabond, 2026-12-31)
In Ch3 the tier rule doesn't apply to secondaries. Primary jobs stay as locked. The secondaries below replace the ones
in the rows above where they differ. Reactions, supports, movement and the "why" lines stay unless noted.

**417 Gollund**
- Thief A: **Speechcraft** (Threaten, Praise).
- Thief B: Fundaments (Steel).
- Chemist A: White Magicks.
- Chemist B: **Throw** (knives from the slope) + Throw Items.
- Geomancer: **Martial Arts**.

**420 Postern**
- Knight A: Time Magicks.
- Knight B: Fundaments (Steel) + Guardian.
- Knight C: **Iaido** + Parry (a Knight drawing blades).
- Monk A: **Mystic Arts** (Doubt Faith on your casters, shielding Zalmo) + Counter.
- Monk B: Items + Throw Items.

**422 Vaults 2nd**
- Dragoon A: Fundaments.
- Dragoon B: Items.
- Ninja: **Steal**.
- Time Mage A: **Black Magicks** + Swiftspell.
- Time Mage B: **Summon** + Critical Quick.
- Chemist: Time Magicks.

**423 Vaults 3rd**
- Geomancer (slot 1): **Arts of War**.
- Knight (slot 2): Martial Arts + Parry.
- Archer A: Items + Throw Items.
- Archer B: **Jump** (it leaps off the shelves).
- Summoner: Time Magicks.

**424 Vaults 1st**
- Lancer: Items.
- White Mage: Time Magicks.
- Knight A: Fundaments + Guardian.
- Knight B: Martial Arts + Counter.
- Knight C: **Jump** + Parry.
- Black Mage: Time Magicks + Swiftspell.

**426 Grogh**
- Performer: Performance.
- Squire: **Bardsong** as its secondary, a second Battle Chant singer.
- Knight: Fundaments (Steel) + Guardian.
- Chemist A: Throw Items.
- Chemist B: Black Magicks.
- Thief: Items.

**428 Yardrow**
- Time Mage: **Arithmeticks** (rev; AI3 aims its Math Skill: Slow or Stop on your side, Haste on its Ninjas).
- Ninja A: Steal.
- Ninja B: Fundaments.
- Ninja C: Items.
- Summoner: **White Magicks**.

**430 Yuguewood:** unchanged (the undead coven with Death).

**431 Riovanes Gate**
- Samurai: **Arts of War** + Doublehand.
- Geomancer: Items.
- Knight A: Fundaments + Guardian.
- Knight B: Martial Arts + Counter.
- Knight C: Time Magicks (Haste on the Samurai).
- Archer A: Items + Throw Items.
- Archer B: **Geomancy**.

| Skillset | As a secondary in Ch3 | Also as a primary |
|---|---|---|
| Fundaments | 417, 420, 422, 424, 428, 431 | 426 Squire |
| Items | 420, 422, 423, 424, 426, 428, 431 | 417 Chemists |
| Arts of War | 423, 431 | the Knights |
| Martial Arts | 417, 423, 424, 431 | 420 Monks |
| White Magicks | 417, 428 | 424 White Mage |
| Black Magicks | 422, 426 | 430 undead mages |
| Time Magicks | 420, 422, 423, 424, 431 | 422, 428, 430 Time Mages |
| Summon | 422 | 423, 428 Summoners |
| Steal | 422, 428 | 417, 426 Thieves |
| Speechcraft | 417 | 417 Orator |
| Mystic Arts | 420 | — |
| Geomancy | 431 | 417, 423, 431 Geomancers |
| Jump | 423, 424 | 422 Dragoons, 424 Lancer |
| Iaido | 420 | 431 Samurai |
| Throw | 417 | 422, 428 Ninjas |
| Performance (Bardsong) | 426 | 426 Performer |
| Aim | — (needs a bow) | 423, 424, 426, 431 Archers |
| Arithmeticks | 428 (rev) | — (BA37 in Ch4) |

### Ch1–3 re-review (rev), 2026-12-31
Applied since the drafts:
- **Oil:** allowed wherever the enemy team has fire (built: OilCheck).
- **AI1/AI2:** Defend, Oil, Brave, Faith and stat buffs are now worth something to the AI.
- **Ch1 loadouts:** units keep their jobs and get a loadout where the tier allows.
- **Skillset showcase:** extended to Ch2.
- **Hard extras:** champion where no story leader leads the enemy, elite where one does.

Regabond's explicit picks are unchanged. Only changes are listed; everything else stays as in the rows above.

**Chapter 1**
- BA6 Gariland: no change (vanilla). The Chemist has no fire on its team, so OilCheck removes Oil Flask from it.
  Hard: champion.
- BA7 Mandalia (rev): one Squire that keeps its job gets Evasive Stance as its support. Now that the AI values
  Defend (AI1), it guards when hurt. Hard: champion.
- BA8 Dorter Slums (rev): the Knight gets Arts of War (Stand Fast, now valued by AI2). The two Black Mages give the
  team fire, but nobody there has Items, so no Oil. Hard: elite (an extra Archer on the second roof).
- BA9 Sand Rat's Sietch (rev): Monk B gets Martial Arts with Inner Calm as its pick (AI2). Hard: elite.
- BA10 Brigands' Den (rev):
  - one Thief gets Items (Potions; no fire, so no Oil);
  - the White Mages' Prayer on the Knight lieutenant is now worth a turn to the AI.
  - Hard: elite.
- BA11 Lenalian (rev): one remaining Knight gets Items + Throw Items. With the Black Mages' Fire and the Flame Rod,
  it can throw Oil Flask: oil, then fire, as an early lesson. Hard: elite.
- BA12 Windmill Shed: no change. Hard: elite.
- BA13 Ziekden (rev): one remaining Knight gets Items. The Black Mages bring fire, so Oil is live. Hard: no extra (a
  boss fight).

**Chapter 2**
- BA14 Dorter (rev): no data change. Oil is now live: the Black Mages bring fire, so the roof Items Archer and the
  Items Black Mage can oil whoever climbs before the Black Magicks mage casts. Hard: elite.
- BA15 Zeirchele (rev):
  - Knight D's Black Magicks gives fire, so Knight C (Items) can throw Oil;
  - Knight E gets Arts of War (Stand Fast) instead of its vanilla setup (still a Knight; secondaries only).
  - Hard: elite (a 6th Knight with Arts of War).
- BA16 Zaland (rev): the Black Mages bring fire, so the Items Knight's Oil is live. Hard: champion.
- BA17 Balias Tor (rev): Ifrit is the fire source, so the Lancer's Items and Archer A's Throw Items can oil. Hard:
  champion.
- BA18 Goug (rev): Archer B's secondary goes from Items + Archer's Bane to **Speechcraft** (Praise on the Thieves),
  to show Speechcraft in Ch2. Fire only comes from the Summoners' Ifrit or Magma Surge on lava, so Oil depends on
  the draw. Hard: champion.
- BA19 Balias Swale (rev): the White Mage's Black Magicks and the Black Mage bring fire, so the Throw Items Archer's
  Oil is live. Hard: champion.
- BA20 Golgollada (rev): no fire, so no Oil. The White Mage's Prayer on Gafgarion is now valued. Hard: elite (a second
  Haste Time Mage).
- BA21 Lionel Gate (rev): the other Archer goes from Fundaments + Parry to **Throw** + Parry (throwing knives, to
  show Throw in Ch2). The Summoner's Items gets Oil when Ifrit is in its kit. Hard: elite.

**Chapter 3**
- BA22 Gollund (rev): no fire, so the Chemists keep no Oil. That fits the dirty-tricks theme; nothing else changes.
  Hard: champion.
- BA23 Lesalia: no change (Regabond's Knight with Time Magicks). Hard: elite.
- BA24 Vaults 2nd (rev): Time Mage A's Black Magicks gives fire, so the Chemist's Oil is live. Hard: elite.
- BA25 Vaults 3rd: no change. Hard: elite.
- BA26 Vaults 1st (rev): the Black Mage brings fire, so the Lancer's Items can oil. Hard: elite.
- BA27 Grogh (rev): Chemist B's Black Magicks gives fire, so Chemist A's Throw Items can oil for it. The band now
  has oil, then fire, on top of the Brave stack. Hard: champion.
- BA28 Yardrow (rev): the Time Mage's secondary goes from Black Magicks to **Arithmeticks**. AI3 makes its Math
  Skill hit your side (Slow, Stop) and spare its Ninjas. Hard: elite.
- BA29 Yuguewood (rev): Death stays the coven's sustain (vanilla, no cap). The Ghoul, Ghast and Revenant also absorb
  Dark, but nothing in the coven's kit is Dark, so it changes nothing. Hard: champion (an undead Black Mage at
  party + 5).
- BA30 Riovanes Gate: no fire unless the Geomancer draws Magma Surge on lava, so no change. Hard: elite.

### Chapter 4 (team loadouts, for Regabond's review)
Every job is available: Arithmetician and Performer from the start, Mime from L36, Dark Knight (WotL) from L45.
Loadouts lean on the late abilities: Encore Step, Dread March, Dual Wield and Doublehand, Swiftspell, and reactions
such as Shirahadori, Reflexes and First Strike. Items go up to shop tier 14 (no Legendary or rare items).

| Battle | Enemies now | Recommendation | Items (seeded; the rest auto) |
|---|---|---|---|
| 442 Dugeura Pass (L31) | Black Mage ×2, Dragoon ×2, Knight, Archer | **BA33** the Knight → Samurai: Iaido + Doublehand + Shirahadori. Dragoon A: Jump + Fundaments (Steel) + Dragonheart, steeling the Samurai. Dragoon B: Jump + Items + Throw Items. Black Mage A: Black Magicks + Swiftspell. Black Mage B: Time Magicks (Slow, Haste) + Mana Shield. Archer: Aim + Archer's Bane. **Why it's interesting:** the opening Ch4 lesson in tempo. A Steeled Samurai sweeps with Iaido while Hasted Dragoons drop out of the sky, and Swiftspell punishes anyone left in the open. | Samurai: Power Garb (PA). Swiftspell Black Mage: Black Robe. Dragoons: Mythril Spear on one (halves Lightning). |
| 443 Bervenia (L32) | Summoner ×2, Archer ×2, Ninja; Meliadoul | **BA34** one Summoner → Performer: Dance + Songs + Encore Step (support), dancing next to Meliadoul. The Ninja: Throw + Fundaments (Steel) + First Strike. The other Summoner: Summon + Time Magicks + Halve MP. Archer A: Items + Throw Items. Archer B: Aim + Concentration. **Why it's interesting:** a song-and-blade duet. The Performer's dances and Encore Step heals keep Meliadoul's Crush attacks coming, and the Steeled Ninja guards her with First Strike. Silence or reach the Performer and the duet falls apart. | Performer: Lamia's Harp (songs). Summoner: Black Robe. Ninja: Germinas Boots. |
| 445 Outlying Church (L33) | Knight ×3, Mystic ×2; Zalmo | **BA35** one Knight → Geomancer, **BA35b** one Mystic → White Mage. Geomancer: Geomancy + Attack Boost. White Mage: White Magicks + Time Magicks + Arcane Defense. The other Mystic: Mystic Arts (Doubt Faith, Foxbird) + Absorb MP. Knight A beside Zalmo: Fundaments (Steel) + Guardian. Knight B: Martial Arts + Counter. **Why it's interesting:** a faith war. The Mystic drops your casters' Faith while Zalmo and the White Mage cast at full strength behind a Guardian, so your magic shrinks as theirs grows. | White Mage: White Robe. Mystic: Japa Mala. Guardian Knight: Diamond Shield. |
| 447 Beddha (L32) | Knight ×2, Archer ×2, Machinist ×3, Black Mage; Balk | **BA36** one Knight → Chemist with Oil Flask, next to the Black Mage (one of the game's two Oil Chemists): Items + Auto-Potion; the Black Mage lights the oil. The other Knight: Fundaments (Steel) + Guardian. Machinist A: Aimed Shot + Counter. Machinist B: Aimed Shot + Items. Archer A: Items + Throw Items. Archer B: Aim + Archer's Bane. Black Mage: Black Magicks (Fire) + Swiftspell. **Why it's interesting:** oil, then fire. The Chemist oils whoever leads, the Swiftspell Black Mage ignites it the same turn, and the gunners keep your healers busy from range. | Black Mage: Flame Rod (Fire). Oil Chemist: Germinas Boots. Guardian Knight: Flame Shield (absorbs Fire, so the oil fire doesn't hurt it). |
| 448 Besselat South (L34) | Knight ×3, Archer ×2, Ninja, Thief | **BA37** one Knight → Arithmetician (confirmed: AI3 picks its Math Skill target pair each turn, so it only fires at a net gain against your side). Knight A: Fundaments (Steel) + Guardian. Knight B: Arts of War + Parry. Ninja: Throw + Steal + Reflexes. Thief: Martial Arts + Move +2. Archer A: Items + Throw Items. Archer B: Aim + Concentration. **Why it's interesting:** the Arithmetician's area spells punish formation-keeping while the Ninja and Thief harass the edges. You have to spread out against math and bunch up against thieves. | Arithmetician: Mage's Cloak. Ninja: Battle Boots. Thief: Headband (PA for Martial Arts). |
| 449 Besselat North (L35) | Archer ×2, Dragoon ×2, Summoner, Monk | One Dragoon: Jump + Fundaments (Steel) + Doublehand. The other: Jump + Items + Dragonheart. Summoner: Summon + Time Magicks + Swiftspell. Monk: Martial Arts + Counter + Lifefont. Archer A: Items + Throw Items. Archer B: Aim + Archer's Bane. **Why it's interesting:** Doublehand Jump hits like a truck. Swiftspell summons punish anyone who bunches up to dodge it. | Summoner: Black Robe. Doublehand Dragoon: Power Garb. |
| 450 Besselat Sluice (L36) | Knight ×4, Archer ×2, Black Mage ×2 | **BA38** one Knight → Chemist with Oil Flask (the second and last), **BA38b** one Knight → Samurai. Oil Chemist: Items + Auto-Potion, beside a Black Mage. Samurai: Iaido + Doublehand + Shirahadori. Knight A: Martial Arts + Counter. Knight B: Fundaments (Steel) + Guardian. Black Mage A: Black Magicks (Fire) + Swiftspell. Black Mage B: Time Magicks + Mana Shield. Archers: one Items + Throw Items, one Aim + Concentration. **Why it's interesting:** the sluice gates funnel you into a kill zone of oil, fire and Iaido. Open the gates on your terms. | Black Mage A: Flame Rod. Samurai: Power Garb. Guardian Knight: Flame Shield. |
| 452 Mount Germinas (L36) | Archer ×3, Thief ×2, Ninja | **BA39** one Archer → Performer (Encore Step), **BA39b** one Thief → Mime. Performer: Dance + Songs + Encore Step. Mime next to the Ninja (it copies the Ninja's throws). Ninja: Throw + Steal + Reflexes. Thief: Steal + Vigilance. Archer A: Items + Throw Items. Archer B: Aim + Concentration. **Why it's interesting:** a mountain ambush that doubles up. Every Ninja throw comes twice through the Mime, and the Performer heals the skirmishers between rushes. | Performer: Lamia's Harp. Ninja: Germinas Boots. Thief: Hermes Shoes. |
| 453 Lake Poescas (L37) | Archer ×2, Revenant ×2, Mystic, Summoner | Archer A: Fundaments (Steel) + Archer's Bane. Archer B: Items + Throw Items. Mystic: Mystic Arts + Time Magicks (Haste on the Revenants). Summoner: Summon + Halve MP. **Why it's interesting:** Hasted undead tanks in front, while charge-time casters behind them need protecting. | Mystic: Japa Mala. Summoner: Black Robe. |
| 435 Vaults 4th (L49) | Knight ×3, Monk ×2, Archer | **BA31** one Knight → Dark Knight (Samurai without WotL) with Dread March, **BA31b** the Archer → Performer (Encore Step). Dark Knight: Fell Sword skills + Doublehand. Performer: Dance + Songs. Monk A: Fundaments (Steel) + Shirahadori, steeling the Dark Knight. Monk B: Martial Arts + Counter. Knight A: Martial Arts + Doublehand. Knight B: Arts of War + Parry. **Why it's interesting:** Brave-fuelled. Steel and Dread March push the Dark Knight's damage as your Brave drops, and the Performer keeps it standing. | Dark Knight: Crystal Mail. Performer: Lamia's Harp. Shirahadori Monk: Power Garb. |
| 436 Vaults 5th (L52) | Black Mage ×2, Summoner ×2, Time Mage; Divine Knight | **BA32** one Summoner → Geomancer: Geomancy + Attack Boost. Black Mage A: Black Magicks + Time Magicks + Swiftspell. Black Mage B: Black Magicks + Magick Counter. Time Mage: Time Magicks + White Magicks + Mana Shield. Summoner: Summon + Halve MP. **Why it's interesting:** a caster gauntlet. Swiftspell and Magick Counter make casting into them costly, and the Geomancer pressures your front. | Swiftspell Black Mage: Lambent Hat. Time Mage: Black Robe. Summoner: Magick Ring. |
| 438 Necrohol (L52) | Time Mage ×2, Ninja ×2, Samurai ×2; Kletian | **BA32d** one Time Mage → Mime. The other Time Mage: Time Magicks (Haste on Kletian) + Swiftspell. Samurai A: Fundaments (Steel) + Guardian. Samurai B: Iaido + Doublehand. Ninja A: Steal + Reflexes. Ninja B: Throw + Dual Wield. **Why it's interesting:** Kletian's spells come twice when the Mime copies them, Hasted, while the Ninjas strip your back line. | Time Mage: Black Robe. Dual Wield Ninja: Hermes Shoes. Guardian Samurai: Crystal Helm. |
| 439 Lost Halidom (L49) | Chemist, Hydras, Tiamat, Dark Behemoth; Balk | **BA32g** the Chemist: Items + White Magicks + Auto-Potion. **Why it's interesting:** a monster pen with a field medic. The Chemist keeps the beasts standing. | Chemist: Germinas Boots. |
| 457 Undercroft (L43) | undead, Knight ×2; Elmdor, Zalera | **BA40** one Knight → Ninja (Dual Wield) + Reflexes. The other Knight: Fundaments (Steel) + Guardian. **Why it's interesting:** the living guards hit while the undead soak. | Ninja: Hermes Shoes. Guardian Knight: Diamond Shield. |
| 459 Eagrose Keep (L38) | Knight ×5; Dycedarg, Adrammelech | **BA41** one Knight → Lancer, **BA41b** one → Samurai. Lancer: Jump + Dragonheart. Samurai: Iaido + Doublehand. Knight A beside Dycedarg: Fundaments (Steel) + Guardian. Knight B: Martial Arts + Counter. Knight C: Arts of War + Parry. **Why it's interesting:** the Beoulve house guard is the full Knight toolkit. Steel and Guardian feed Dycedarg, and the Lancer and Samurai break your formation. | Samurai: Power Garb. Guardian Knight: Diamond Shield. Lancer: Germinas Boots. |
| 460 Mullonde Cathedral (L39) | Geomancer ×2, Orator ×2, White Mage, Summoner | **BA42** one Orator → Performer (Encore Step), **BA42b** one Geomancer → Mime. Performer: Dance + Songs. The other Orator: Speechcraft + Mana Shield. Geomancer: Geomancy + Attack Boost. White Mage: White Magicks + Time Magicks + Swiftspell. Summoner: Summon + Halve MP. **Why it's interesting:** a congregation of support. Orator talk-downs and Performer songs turn the fight into attrition while the White Mage keeps everyone up. | White Mage: White Robe. Performer: Lamia's Harp. Summoner: Magick Ring. |
| 440, 441, 454, 456, 461, 462 | story and boss battles | BA1–BA3 (built), Genji award at 456 (built). No swaps. | — |
### Oil Flask audit (2026-12-31, Regabond: "anyone with Items could end up with Oil")
**How enemies get Items abilities** (skeewirt/fft-tic-reference: Unit_InitAbilitiesFromJob,
Unit_QueueJobAbilitiesToLearn, Unit_TryLearnAbility).
- Enemies need no stock to use an item.
- **Enemy Chemists** (their own job, default skillset) learn every Items slot, guaranteed, Oil Flask included.
- **Units with Items as a secondary** roll each slot by its learn chance (ChanceToLearn) and pay for it with their
  Chemist JP. Oil Flask's learn chance was 50%, so about half of them could throw Oil.
- The AI can throw it. It values Oil at only +7 (research/enemy_ai.md), so it rarely does.

**Fix (data, built 2026-12-31):** Oil Flask's (ability 376) learn chance is now 0, in both AbilityData.xml copies.
- Items secondaries never get Oil Flask. That covers every Items loadout in Ch1–4 and the random squads (BA14 Archer,
  BA15 Knight C, the Ch3 Items units, the Hard "Items + Throw Items" upgrade).
- Enemy Chemists still learn it, as their own job. That's the "Chemists only" rule.
- Players buy abilities with JP, which doesn't use the learn chance.

**Regabond's rule (2026-12-31):** Oil is fine in any battle, even early, as long as the enemy team can deal fire damage
at all: Fire spells, Flame Rod or fire weapons, fire Geomancy, Ifrit, or monster fire breath. Without a fire
source, no Oil. Oil is never forced.

**Story battles that have enemy Chemists** (shipped ENTD; "random 2nd" = secondary 254, rolled by the game):

| Battle | Fire source on the enemy team | Oil |
|---|---|---|
| 387 (Knight, 3 Archers, Chemist, Delita, Chocobo) | none fixed; random 2nds could roll Black Magicks | remove, unless a fire 2nd is rolled |
| 388 Gariland (4 Squires, Chemist) | none | remove |
| 417 Gollund (3 Thieves, 2 Chemists, Orator) | none fixed | remove, unless a fire 2nd is rolled |
| 422 Vaults 2nd (Nightblade, 3 Dragoons, Chemist, 2 Time Mages) | Time Mages may roll Black Magicks | per roll |
| 426 Grogh (Squires, Chemists, Archer, Thief, Astrologer, Knight) | none fixed; our planned Ch3 loadout gives Chemist B Black Magicks | keep (Chemist B) |
| 439 (Machinist, Chemist, Hydra, Greater Hydra, Tiamat, Dark Behemoth) | Hydras and Tiamat breathe fire | **keep** |
| 447 Beddha (BA36 Oil Chemist) | Black Mage | **keep** |
| 450 Sluice (BA38 Oil Chemist) | 2 Black Mages | **keep** |
| 463 (5 Chemists) | none fixed | remove, unless a fire 2nd is rolled |
| 464 (Chemist, 2 Thieves, Behemoths) | none fixed | remove, unless a fire 2nd is rolled |
| 465 (2 Chemists, Pig, 2 Blue Dragons) | none (Blue Dragons are ice) | remove, unless a fire 2nd is rolled |

Most enemy secondaries are rolled by the game (254), and random squads redraw jobs at battle load. So the dependable
way to follow the rule is one check when the battle is built, not per-battle data.

**Proposed (code, not built; needs Regabond's OK):** once, after the enemy units are placed:
- if the enemy team has any fire source, every enemy with Items as its primary or secondary gets Oil Flask;
- if not, Oil Flask is removed from them.

Fire sources are the learned Fire spells, Ifrit, fire Geomancy, a fire-element weapon, and the fire-breath monsters.
This covers story and random battles, and replaces the learn-chance-0 stopgap for enemies.

**Built now (stopgap):** Oil Flask's learn chance is 0. Items secondaries never have Oil, and Chemists always do (as
their own job). Under the rule, the removals above still need the proposed check.

### Hard (Tactician) picks, for Regabond's review (not built)
On Tactician, numbers match normal, and each story battle adds 1–2 extra or upgraded units (research/hard_mode.md).
- **Extra units** copy one of the battle's own generics, so they cost no look. They're placed on a free tile next to
  their original.
- **Upgrades** change a loadout or move one job up a tier (inside the look budget).
- **Caps:** party + enemies ≤ 16 drawn units.

**Ch1**
- 388 Gariland: an extra Squire.
- 389 Mandalia: an extra Squire.
- 385 Dorter Slums: an extra Archer on the second roof (a lesson echo).
- 386 Sand Rat's Sietch: an extra Knight.
- 395 Brigands' Den: an extra Thief.
- 399 Lenalian: the Time Mage gets Black Magicks.
- 400 Windmill: an extra Monk.
- 401 Ziekden: an extra Knight with Arts of War.

**Ch2**
- 403 Dorter: an extra Black Mage.
- 405 Zeirchele: a 6th Knight with Arts of War.
- 407 Zaland: an extra Knight.
- 409 Balias Tor: an extra Archer.
- 411 Goug: an extra Thief.
- 413 Balias Swale: an extra Knight with Steel.
- 414 Golgollada: a second Time Mage (Haste).
- 415 Lionel Gate: an extra Knight with Martial Arts.

**Ch3**
- 417 Gollund: an extra Chemist.
- 420 Postern: an extra Monk.
- 422 Vaults 2nd: an extra Dragoon.
- 423 Vaults 3rd: an extra Archer.
- 424 Vaults 1st: an extra Knight with Guardian.
- 426 Grogh: an extra Squire with Steel.
- 428 Yardrow: an extra Ninja.
- 430 Yuguewood: an extra undead Black Mage.
- 431 Riovanes Gate: an extra Archer on the wall.

**Ch4**
- 442 Dugeura: an extra Dragoon.
- 443 Bervenia: an extra Archer.
- 445 Church: an extra Knight with Guardian.
- 447 Beddha: an extra Machinist.
- 448 Besselat S: an extra Knight.
- 449 Besselat N: an extra Dragoon.
- 450 Sluice: an extra Black Mage.
- 452 Germinas: an extra Ninja.
- 453 Poescas: an extra Revenant.
- 435 Vaults 4th: a second Performer.
- 436 Vaults 5th: an extra Black Mage.
- 438 Necrohol: an extra Ninja.
- 457 Undercroft: an extra Knight.
- 459 Eagrose: a 6th Knight.
- 460 Mullonde: an extra Geomancer.

Boss-only battles (BA1–BA3 bosses) get no extras.

**Hard level shift (built):** on Tactician the party level the game uses for relative and random enemy levels is +2,
so those enemies are 2 levels higher and the E5 floor of story generics becomes party level − 0. Fixed-level units
(bosses, named characters) are +2 as well (Regabond: shift all fights), so bosses keep their gap over their troops.

**Champion (built for random battles):** the extra unit takes the look and job of the battle's highest-ranked enemy job
(a look already loaded, so no budget cost). It gets party level + 5, random gear by that level, a synergy secondary
and, for casters, Swiftspell. In story battles with a leader, the extra would be an elite instead (picks above, for
review).

**Random battles (built):** one "randomly present" enemy on its own tile becomes always present (+1 unit, the
champion). One human generic without a set secondary gets an upgraded loadout:
- casters: Time (or Black) Magicks;
- Chemist: White Magicks;
- everyone else: Items + Throw Items.

### E3 trophies (built 2026-12-31)
Each lieutenant drops a piece it wears as its war trophy. Rare pieces are skipped. Only an empty trophy slot is filled.
- 395 Brigands' Den Knight: Iron Sword.
- 399 Lenalian Knight: Mythril Sword.
- 400 Windmill White Knight: Mythril Sword.
- 401 Ziekden Knight: Knightslayer.
- 423 Izlude: Platinum Armor.
- 424 Wiegraf: Diamond Sword.
- 432 Wiegraf: Diamond Armor.
- 438 Kletian: Black Garb.
- 439 Balk: Luminous Robe (his Blaster is rare).
- 443 Meliadoul: Carabineer Mail.
- 447 Balk: Luminous Robe (his Glacial Gun is rare).
- 461 Kletian: Gaia Gear.

### E5 exemptions (built 2026-12-31)
Story generics are raised to party level − 2, except these, which keep their own levels:
- every level 1–2 unit (scene actors, e.g. Riovanes Keep's three White Knights and Goug's level-1 Thief);
- 387 Orbonne's chocobo;
- 419 Sal Ghidos' level-33 Thief;
- 441 Airship Graveyard 2's four Ultima Demons (staggered 30–39);
- 470's two Summoners and 471's four Ultima Demons (staggered waves).
Bosses and named units are never raised (E6).

## 4. Random battles (summary; details in research/encounters_n6.md E8)
- They're 76% monsters, and the humans are mostly Archers and Black Mages. Mission formations and regional squads are
  N6 E8 and missions R1/R2.
- **BA43.** The human slots of random formations follow the squads list in E8, inside the 4-look limit, until
  E14 (the HD look fix) is built and tested.

## 5. Items and trophies
- Story trophies today are mostly fine and on-tier: Iron Sword, High Potion, Mythril Helm, Protect Ring, Angel Ring,
  Circlet, Germinas Boots.
- **BA44.** Diamond Armor (442) and Carabineer Mail (449) are good mid-Ch4 trophies. Keep them, since they're the
  "a bit above flat" Legendary-adjacent pieces gear_rules.md allows as drops.
- **BA45.** With N6 E1 (enemy loot) live, the auto-gear generics already drop shop-tier gear. Story trophies should
  stay the hand-placed specials.
- **BA46.** Check every fixed story gear piece against gear_rules.md: Genji (done), Masamune (Elmdor), Ragnarok
  (Airship). A rare an enemy carries should be protected or rewarded on purpose. Elmdor's Safeguard covers all his
  slots, so his Masamune can't be stolen either. The Masamune isn't part of the award: decide whether it should be,
  or whether it stays unobtainable from him.

## 6. Order I'd suggest
1. BA1–BA3: data only, a small tool run, re-checked by BA5. These bring the boss feel back.
2. BA6–BA42 swaps through tools/gen_entd.py (writes Options/Encounters copies like the level options; vanilla files
   kept for rollback).
3. Random squads (N6 E8) and missions, after the next test confirms the look rules.

## Built 2026-12-31: Ch1-4 loadouts (Regabond: "Your ch1-4 revisions look good. Let's use them.")
- `tools/story_loadouts.py` holds the picks above as per-slot edits (the Ch1 list with its rev changes, the locked Ch2
  table with BA18/BA21 rev, the Ch3 table with its revised secondaries, the Ch4 table) and writes
  `src/RegabondMod/StoryLoadoutsData.cs`: 469 edits on 199 units in 40 battles. `StoryLoadouts.cs` applies them to the
  battle's entries in memory at battle load, before Hard's edits; the battle files stay vanilla.
- Each edit checks the slot still holds the vanilla job (another mod's battle files are left alone). Dark Knight falls
  back to Samurai without WotL Restoration; a Performer on a woman is the Dancer without it.
- Lesson units (385 slots 4 and 6, 411 slot 10, 413 slot 2, 417 slot 6) and lieutenants' E3 trophy pieces are untouched.
- Left out where the ENTD has one support slot: 403 slot 4 keeps Throw Items (not also Concentration); 417 slot 3 keeps
  Throw Items (not also Safeguard). Performers keep their own Performance kit (no second Performance secondary).
  "Stays a Knight with Arts of War" picks (BA8, BA15 Knight E) are the unit's own primary, so no edit.
- The Hard (Tactician) elite/champion picks per battle are not built yet (section "Hard picks").
- Tests\nostoryloadouts.txt turns them off. Untested.
