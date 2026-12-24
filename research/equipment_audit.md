# Equipment audit (2026-12-23; rounds 2 and 3 on 2026-12-24)

## Round 3 (2026-12-24): Regabond's answers and what 2.15.0 did

### 1. Magic evasion: Regabond was right, M-Ev works on most spells

My round-2 reading was wrong about which flag the gate tests. The facts, from fft_enhanced.exe:

- The hit routine starts at 0x309B6A: it stores the ability id in [0x7B0778], then copies that ability's 20-byte
  action row (0x2BB060 returns 0x78B2E0 + 20 x id; the table is AbilityActionData, filled at 0x2BAE24) into 0x7B0794.
  So 0x7B0794 + 6 = [0x7B079A] is the action row's **Flags4** byte, not the AI flags.
- The evasion gate at 0x30588C: `cmp word [0x7B0778],0` (ability 0 = the plain Attack always rolls), else
  `test byte [0x7B079A],2` - **Flags4 bit 0x02** - and skip to 0x305A30 when clear.
- Which evasion is rolled comes from the formula: physical formulas call the physical gather (0x3055F0: class, shield,
  accessory P-Ev), magic formulas the magical gather (0x306D70: shield and accessory M-Ev, no class evasion).
- My round-2 count used the AI flag "Evadeable" from AbilityData, which is a different field (AI hints). Counting
  Flags4 bit 0x02 instead: **72 of 157 magic-formula abilities can be magically evaded**: all black magick (Fire to
  Firaja, Thunder, Blizzard lines, Flare, Bio), Time magick (Slow, Stop, Immobilize, Gravity), status magick (Poison,
  Toad, Death, Blind, Silence, Berserk, Confuse, Sleep, Zombie, Doubt/Faith, Disable, Dispel, Break...), Mystic arts,
  Drain/Syphon, and the breaths. **Not evadeable:** Holy, Meteor, Ultima, summons, Geomancy, the -ja status spells,
  Holy Sword skills, Saps, Unholy Darkness. Physical: 52 roll P-Ev (Attack, Steal, Rend, monster attacks, Aurablast,
  Pummel, Tri-Attack); Shockwave, Crush, Duskblade, Judgment Blade and the like skip evasion.
- So the "Evadeable" pair in the data is just the AI hint; Regabond's guess (Evadeable = physical evasion) is close:
  the physical/magic choice is the formula's, and evadeable-or-not is Flags4 bit 0x02.

What changed: the wiki export now reads Flags4 and lists each ability's evasion (physical / magic / none);
equipment_abilities.py counts M-Ev in EHP vs magic; the glossary text is fixed. With magic evasion confirmed, 2.15.0
applies **full P13** (the magic shields keep their M-Ev identity; physical shields trade M-Ev for P-Ev).

Not checked yet: whether Faith or Reflect change the magic roll (they come later in the formula, not at the gate).

### 2. Sage's Ring (WotL accessory): pick one

It gives Absorb all 8 elements + Boost all 8. Absorb-all makes the wearer heal from every elemental spell and most
monster attacks; Boost-all is a mage's damage ring. Together they are two Legendary items in one slot.

**My pick: drop Absorb, keep Boost, and add Half all elements.** It stays the best mage accessory (Boost everything)
and a good defensive one, but enemies can't be healed by your own Firaja anymore, and AI won't avoid hitting it.
A "massive physical weakness" isn't something the game has as a flag (only elemental Weak); faking it would need code.
Dropping Boost instead leaves an absorb-all ring that breaks elemental fights - the worst of the three.

### 3. Golden Staff

Holy is now a **25%** chance (WeaponHooks GoldenStaffCast; text "casts Holy (25%)"). 25% is a bit above the 19%
standard proc because Holy is the staff's whole identity and the staff swings for little.

### 4. Masterwork squash: a new anchor

The top sold piece is often a late Ch3/Ch4 piece that outclasses the rest (Katana 15, Sword 10). Proposed anchor:
**the mean of the line's median sold Masterwork and the WP that kills a typical Lv33 (Ch3) target in 5 hits**
(5 hits = the target fight length after 2.4's 2-3x pacing). Masterwork pieces sit within +-10% of it; Legendary and
rare pieces go above, from features.

| Line | Top sold WP | Median WP | WP for 5 hits at Lv33 | Proposed anchor | Band |
|---|---|---|---|---|---|
| Knife | 6 | 6 | 8 | 7 | 6-8 |
| NinjaBlade | 8 | 7 | 7 | 7 | 6-8 |
| Sword | 10 | 8.5 | 8 | 8 | 7-9 |
| KnightSword | 11 | 11 | 13 | 12 | 10-14 |
| Katana | 15 | 11 | 13 | 12 | 10-14 |
| Axe | 8 | 7 | 9 | 8 | 7-9 |
| Flail | 10 | 9 | 10 | 10 | 9-11 |
| Gun | 5 | 4.5 | 8 | 6 | 5-7 |
| Crossbow | 9 | 6.5 | 8 | 7 | 6-8 |
| Bow | 8 | 6 | 8 | 7 | 6-8 |
| Instrument | 8 | 7.5 | 9 | 8 | 7-9 |
| Book | 6 | 5 | 9 | 7 | 6-8 |
| Polearm | 8 | 7 | 8 | 8 | 7-9 |
| Pole | 8 | 6 | 7 | 6 | 5-7 |
| Bag | 9 | 8 | 12 | 10 | 9-11 |
| Cloth | 7 | 6.5 | 9 | 8 | 7-9 |

Price as a lever (for the currency pass): pieces that stay above the band because of a feature keep it but cost
more - Kiku-ichimonji/Masamune line katanas, Sword's top piece, Ninja blades with a proc, Flails with Ashura-style
area, Cloth with Haste-type features. I'll mark them "price" in the squash table when currency starts.

Identities (Regabond: undecided) stay as ideas in tools/masterwork_squash.py.

### 5. Rods and staves with no spell

| Item | Option A | Option B | Option C |
|---|---|---|---|
| Rod (Ch1) | casts Fire, Thunder or Blizzard at random | Slow proc (19%) | no spell, MA +1 (the plain starter) |
| Wizard's Rod (Ch3) | casts Firaga, Thundaga or Blizzaga at random | casts Flare at 25% | Silence proc + MA +2 (anti-mage) |
| Oak Staff (Ch1) | casts Protect on the target (support) | Slow proc (19%) | no spell, MP +10 |
| Mage's Staff (Ch2) | casts Syphon (drains MP) | Berserk proc | casts Faith on the target |

My picks: Rod C (keep it the plain starter, MA +1), Wizard's Rod A (random -aga, it's the late black-magick rod),
Oak Staff C (MP +10), Mage's Staff A (Syphon: fits the MP-cost plan, P4).

### 7. Axe cleave (2.16.0, test switch Tests\axecleave.txt)

- The game's area routine 0x27FFE8 takes a 20-byte action record (+0 unit, +1 action kind, +2 ability id, +0xA
  target kind, +0xC/+0xE/+0x10 target x/level/y). The action kind maps through a byte table to a class; class 8 is the
  weapon Attack (the hit routine's class-8 branch at 0x309ED1 reads the attacker's right-hand weapon at unit +0x20),
  and its area is the target tile only (0x280A98).
- Abilities go through 0x280B40, which reads the ability's action row (0 Range, 1 Area, 2 Vertical, 3-6 Flags1-4).
  Flags2 0x02 = "3 directions" (only Tri-Attack and Tri-Breath), Flags2 0x04 = linear; both start the area at the
  caster. Flags2 0x40 = hits enemies only (summons, damaging katanas), 0x80 = allies only (songs, Moogle).
- The hook (AxeCleave.cs): for a class-8 record whose unit holds an axe in either hand, run 0x280B40 on a copy of the
  record with ability 340 (Tri-Attack), then clear the area mark (tile +5 bit 0x80) on tiles holding the attacker's
  allies (team bits, unit +0x1EE & 0x30). Axes' Ashura is off while the switch is on.
- In-game test (2.18.0, 2026-12-24): the targeting screen marked 3 tiles with 2 foes, but only the target was hit.
  Why: when an action runs (0x281CE8; the AI forecast 0x283C00 too), its area comes from 0x281C24, which sends
  class-8 attacks (class bitmask 0x506) to 0x280170, a one-tile routine, not to 0x27FFE8. The unit list 0x282754
  then takes every unit on a marked tile, so the fix is the area alone.
- 2.18.1: 0x281C24 hooked too: for an axe Attack, the same Tri-Attack area plus ally unmarking; returns 0 (what
  0x280170 gives on success), -1 only when Tri-Attack can't reach (then the original runs). The log line says
  "axe cleave (target)" for the targeting screen and "axe cleave (hit)" for the attack.
- Side effect to watch: 0x282BDC (a reaction check on single-target attacks, ability 0x1C5) also uses 0x280170 and
  wants exactly one unit. It isn't hooked, so it still sees one tile.
- In-game test (2.18.1, 2026-12-24): a foe on a side tile took the hit (target tile empty); an ally beside the
  attacker was left out twice and kept full HP. Not seen yet: two foes damaged by one swing, AI axe users.
- 2.19.0 (Regabond: "Make it permanent"): always on with battle code changes; the test switch is gone. Axes are back
  to formula 1 with no option (no Ashura), and their text says "On hit: strikes the front and both side tiles;
  allies are spared".

### 8. Spell + status on one weapon (2.18.0, test switch Tests\procstack.txt)

- Formula 1 (weapon + status) = 0x306C90 (evasion), 0x306EF0 (weapon damage, ends with the proc check 0x306C10),
  then 0x306944 when the proc landed. 0x306944 saves result bytes 0/2/+0x2C and calls 0x30698C, which writes the
  hit's 6-byte status record at 0x7B07B0 (type byte + 5 status bytes, loaded from the table at 0x80FBA0 + 6 x id)
  into the result: AllOrNothing ORs the bytes into result +0x1D, Random/Separate/Cancel have their own paths.
- Formula 2 (weapon + spell) = 0x306C90, 0x306EF0, then, when the proc flag 0x7B0790 bit 0x80 is set, it queues the
  weapon option byte [0x7B077D] as a spell ([0x7B0768] = spell, [0x7B076A] = 1).
- 0x306224 ("finalize", inside 0x306EF0) moves damage to healing on absorb, so it must not run twice; the status step
  doesn't touch damage, so running it once more is safe.
- The hook: in the proc check, for a formula-2 weapon listed in WeaponHooks.ExtraStatus, roll the extra chance
  (Brave rules apply); on a hit, swap the listed status record into 0x7B07B0, run 0x306944, put the old record back.
  The spell decision is untouched. This roll is one extra random draw, only on those weapons' hits.
- Test pairing: Flame Rod (Fire every hit) + Oil 19% (record 101, the Flail of Flame's).

### 9. What 2.15.0 changed

- **P2 option B:** every human job's HP multiplier x0.85 (armor jobs) or x0.80 (the rest), live and Options/Base;
  every helmet/armor/hat/clothing/robe's HP set to its round-2 target (k x the wearer's base HP at the item's tier,
  x1.2 rare, minus features) x the same factor. Gear is now 60-68% of a unit's HP; totals at Lv50 with best gear:
  Knight 441 (was 447), Thief 273 (295), Black Mage 229 (225). Monsters and gear-less bosses unchanged.
- **P1 WotL items:** our WotLItemWeaponData/ArmorData/ShieldData overlays: weapons at the line's ceiling +1/+2
  (Onion Sword 14, Fell Swords 11-15, Durandal 14...), Valhalla's KO proc -> Stop, Onion Shield 50/40, WotL armor HP
  by the same formula, Brass Coronet and Sage's Robe MP 100 -> 60.
- **Full P13** evasion (shields and cloaks, physical vs magic identities).
- **Golden Staff** Holy 25%.
- Not built yet: axe cleave, the spell + status proc hook (code research, next).

## Round 2 (2026-12-24): Regabond's review

**What Regabond said:** the first pass missed part of what makes an item (Ninja Gear's Invisible, for one). Items may be
off the curve when they have a redeeming or damning feature. Picks: P1 yes once abilities are checked, P2 yes if the
formula counts evasion and abilities, P3 yes, P4 yes, P5-P7 as a Masterwork squash, P8 asks whether procs can stack,
P9 careful, P10 no (axes should be area melee instead), P11 yes, P12 yes, P13 yes. The rules he gave are now in
DESIGN.md ("Equipment rules").

### 1. The abilities re-check

- **New spreadsheet columns** (`balance/equipment_audit.xlsx`, chapter is now the second column):
  - *Abilities*: everything the item does in one cell: stats, always-on and battle-start statuses, immunities,
    absorb/null/half/weak/boost elements, on-hit proc with its chance, element, range, hand flags (Doublehand,
    dual-wield, Throw-able, two-handed only), parry, evasion, women-only, and our code rules (axe/flail/bag rolls, guns,
    magic guns, Brave-scaled swords).
  - *Feature score* and *Redeeming / damning*: a rough value of the non-stat features (1 point ≈ PA/MA +1; always
    Haste/Reraise/Invisible 4, starting Invisible 2.5, Speed +1 2.5, Protect 2.5, a Stone/KO proc 3...). Code:
    `tools/equipment_abilities.py`.
  - *EHP front / side / back / vs magic* (see 3).
- **What changed in the verdicts:**

  | Item | First pass | With its abilities |
  |---|---|---|
  | Ninja Gear | dead (HP 18) | Speed +1 and Invisible at battle start: strong. P9 becomes "a little HP (~90-100), keep it under the curve" |
  | Zeus Mace | weak (8 hits) | PA +2, Thundara proc, Lightning half/boost: justified, keep |
  | White Staff | weak | immune Doom/Sleep, cures Doom: a support stick, keep |
  | Chaos Blade, Chirijiraden | strong | strong AND carry Stone / Fira procs: the trim stands |
  | Javelin II, Dragon Whisker, Whale Whisker | strong | no features at all: the trim stands |
  | Battle Axe, bags, books | weak | small features only (Ashura, MA +1, Fervor): still weak |
  | Robes, hats with MA/MP | HP low | the HP target is now lowered for their features (see 2) |
- **P1 re-check (WotL items):** nothing in their abilities justifies the original numbers. Notes for the rescale:
  - Most WotL weapons have **no** feature at all (Onion Sword, Francisca, Golden Axe, Moonsilk Blade, Vesper,
    Sagittarius, Gae Bolg, Gungnir): pure stat sticks, so they get the Legendary-squash treatment hardest.
  - Moonblade (always Haste), Durandal (always Protect + Shell), Orochi (drains HP), the Fell Swords (Doom/Stop/KO
    procs) carry features: keep the features, cut WP more.
  - Onion gear is the Onion Knight's only strength (that job has no skillset): it may sit ~20% above other Legendary.
  - Fell Swords are Dark Knight gear and feed its skills; Valhalla's KO proc → Stop stays proposed.
  - Tynar Rouge (15 points: PA/MA +3, Haste, Protect, Shell) and Sage's Ring (absorbs all 8 elements) are the
    strongest accessories in the game. Tynar Rouge is trimmed in 2.14.0 (P11); Sage's Ring needs a call (absorb all →
    halve all?).

### 2. HP formula (P2, round 2): gear ≥ 60% of HP

**Rule:** item HP = k × the wearer's base HP at the item's tier × 1.2 if rare × (1 − 3% per feature point, at most
−40%). MP and the armor type's own evasion are not counted as features.

| Slot | k | Gear share with both pieces |
|---|---|---|
| Heavy armor + helmet | 1.5 + 0.65 | 68% of a Knight's HP |
| Clothing + hat | 1.2 + 0.5 | 63% of a Thief's |
| Robe + hat | 1.0 + 0.5 | 60% of a Black Mage's |

Best on-tier gear, now → round 2 (DLC items left out):

| Level | Unit | HP now (gear %) | HP round 2 (gear %) | EHP front | EHP back | vs spells |
|---|---|---|---|---|---|---|
| 10 | Knight | 129 (55%) | 169 (66%) | 184 → 241 | 129 → 169 | 129 → 169 |
| 10 | Thief | 91 (48%) | 117 (59%) | 174 → 224 | 96 → 123 | 91 → 117 |
| 10 | Black Mage | 65 (35%) | 98 (57%) | 81 → 122 | 65 → 98 | 65 → 98 |
| 20 | Knight | 213 (60%) | 249 (65%) | 304 → 356 | 213 → 249 | 213 → 249 |
| 20 | Thief | 145 (52%) | 175 (60%) | 287 → 346 | 158 → 190 | 145 → 175 |
| 20 | Black Mage | 98 (36%) | 134 (53%) | 122 → 168 | 98 → 134 | 98 → 134 |
| 35 | Knight | 302 (58%) | 350 (64%) | 539 → 625 | 378 → 438 | 302 → 350 |
| 35 | Thief | 237 (56%) | 267 (61%) | 479 → 539 | 263 → 297 | 237 → 267 |
| 35 | Black Mage | 170 (45%) | 222 (58%) | 212 → 278 | 170 → 222 | 170 → 222 |
| 50 | Knight | 447 (62%) | 507 (67%) | 639 → 724 | 447 → 507 | 447 → 507 |
| 50 | Thief | 295 (53%) | 339 (59%) | 610 → 700 | 335 → 385 | 295 → 339 |
| 50 | Black Mage | 225 (45%) | 284 (57%) | 281 → 355 | 225 → 284 | 225 → 284 |

- (The Black Mage lands a little under 60% because hats are sized for the Thief.)
- **The catch: units get 15-45% more HP, so fights get longer.** Two ways to take the rule:
  - **A. Raise gear** (the table above). Hits to KO go from ~5 to ~6 for Knights and Thieves, more for mages.
  - **B. Same totals as today:** cut job base HP (heavy jobs about −15%, mages about −25%) and scale item HP to match.
    Gear share is the same as A; fight length doesn't change. Naked units become fragile.
- Recommendation: **B**, because fight length is already tuned (5-6 hits). Your call.
- Per-item targets (A) are in the spreadsheet column "HP target (P2)".

### 3. Effective HP, and which attacks skip evasion

- **EHP** = HP × Protect/Shell factor (×1.5 always on, ×1.25 battle-start) ÷ the product of (1 − evasion) for every
  layer that applies from that side. Class evasion counts from the front, shields from the front and sides, the
  accessory slot (cloaks + our armor evasion) from every side.
- **Code finding (fft_enhanced.exe 0x30588C):** for anything but the plain Attack, the evasion roll only happens when
  the ability carries the **Evadeable** flag. By the ability table:
  - 63 of 95 physical abilities can be evaded. **Not evadeable:** the Holy Sword skills, Crush Armor/Helm/Weapon/
    Accessory, Shockwave, Doom Fist, Duskblade, Shadowblade, Leg/Arm Shot, Seal Evil, Braver, Omnislash, Spin Punch,
    Featherbomb, Feral Spin, Earthsplitter, Steal Gil/EXP.
  - **Only 9 of 154 magical abilities can be evaded:** Flame Attack, Blaster, Dread Gaze, Peck, Breathe Fire and the
    four breaths. **Magic evasion does nothing against spells.**
- So today **M-Ev on shields, cloaks and robes only works against a few monster attacks.** That's why EHP vs magic
  counts HP and Shell only.
- **This changes P13.** A magic shield that trades physical evasion for magic evasion would just get worse. In 2.14.0 I
  only applied P13's raises (no item lost evasion). To make magic shields real, pick one:
  - **(a)** Data: mark the spell families that should be dodgeable as Evadeable in our AbilityData (needs one in-game
    test that the flag is what the game reads). Then cut the magic line's P-Ev as P13 proposed.
  - **(b)** Code: let magic evasion count against every magical ability (one small hook on the same check).
  - **(c)** Leave it: magic shields stay anti-breath, and their identity comes from Shell, element halving and
    immunities instead.

### 4. Can procs stack? (P8)

- **Several statuses on one weapon: yes, already, with data.** A weapon's on-hit row (ItemOptions) can list several
  statuses: *Separate* rolls each one on its own, *AllOrNothing* lands all of them together, *Random* picks one. No
  code needed.
- **A spell cast plus a status on the same weapon: needs code.** A weapon has one proc field, used either as a status
  row (formula 1) or as a spell (formula 2). A second proc would be a hook after the first one (same place as our
  19%/50% proc hook). Effort: medium; risk: low-medium. Worth it only if you want combos like "casts Fire and inflicts
  Oil".

### 5. Axes as area melee (replaces P10)

- **The game already has this shape:** the Hydra family's Tri-Attack is flagged *Melee3Directions*: it hits the tiles
  in front and to both sides of the attacker.
- **Plan:** when the attacker holds an axe, give the plain Attack Tri-Attack's area flag. The targeting preview and the
  hits then come from the game's own code, as for Tri-Attack (copy-vanilla rule).
- **Feasibility:** likely, but it needs the routine that builds the Attack's area from the weapon (not mapped yet) and
  one in-game test. Effort: medium-high. The Ashura proc would go away (and with it the mage-axe issue).
- Question for you: should a cleave hit allies on those tiles too (Tri-Attack does)?

### 6. Broken gear at the Poachers' Den

- **Not done yet.** `research/poachers_den.md` has the plan only: find the Den's stock array, then add 1 to it for
  every item a party member loses to Rend/Steal. Effort: medium.

### 7. What 2.14.0 changes (built from the picks)

- **P3:** clothing P-Ev and robe M-Ev on the ladder 5 / 8 / 10 / 12 / 15 (Ch1-Ch4, rare). Changes: Mythril Vest 5 → 8,
  Jujitsu Gi and Power Garb 8 → 10, Gaia Gear 8 → 12, Ninja Gear and Rubber Suit 12 → 15, Chameleon and White Robe
  8 → 10, Black Robe 12 → 10, Lordly Robe 12 → 15. Escutcheon II 50/40 → 45/35. Defender parry 60 → 45.
- **P13 (raises only, see 3):** shields Buckler 15/5, Round 20/5, Bronze 15/10, Mythril 15/20, Golden 20/20, Ice and
  Flame 30/5, Diamond 30/25, Platinum 38/10, Crystal 35/30, Genji 40/10, Kaiser 35/35, Venetian 40/38. Cloaks Leather
  18/15, Mage's 15/20, Elven 28/25, Vampire 30/35.
- **P11:** Tynar Rouge PA/MA +1 and Haste only; Brigand's Gloves and Empyreal Armband lose Speed +1 (our
  `WotLItemEquipBonusData.xml`, read by WotL Restoration).
- **P12:** every equip-bonus row in our table now names the items that use it; stale comments fixed (Dagger "+1
  Speed", Crystal Mail "Protect" on a row Carabineer Mail uses).
- **Rods and staves always cast** their spell on hit (code: `WeaponHooks.RodStaffCast`). Affects Thunder/Flame/Ice/
  Poison Rod, Golden Staff (Holy!), Zeus Mace (Thundara). Item text says "always casts".
- Item descriptions were rebuilt from the tables (16 items).

### 8. Masterwork squash (P5-P7, draft; nothing built)

**Goal (Regabond):** narrow the stat gap between early and late Masterwork gear, so older pieces stay a real pick. Damage
type, range, statuses and spells tell them apart.

**Rule, per weapon line** (Masterwork tier only; Common and Legendary untouched; `tools/masterwork_squash.py`):
- **Ceiling T** = the highest WP among the line's shop-sold Masterwork pieces. It doesn't change, so late-game fight
  length stays where it is.
- **Band** = 85% of T up to T. Pieces below the band come up to its floor.
- **Unsold (rare) Masterwork** may sit at T + 1. Above that they come down (the old P7 trims: Javelin II 16 → 9, the
  Whiskers 12 → 9, Fallingstar Bag 14 → 10, Wyrmweave Silk 10 → 8, Omnilex 8 → 7).
- **In lines with T ≥ 10, a strong feature costs 1 WP** (feature score ≥ 2.5).
- Rods and staves are left out: they're judged by the spell they now cast every hit.
- Every piece with no feature gets an identity idea from its family's role (element, status, range, spell).

**What it does:**
- 39 pieces change WP, nearly all upward.
- After the squash, a Ch2 Masterwork piece does 85-100% of the Ch4 piece's damage at Lv50 (today: 50-70% in katanas,
  poles and swords).
- **The cost:** Ch2 Masterwork become strong in Ch2. Blood Sword goes to 3.6 hits, the Ch2 katanas to 3.8, Cypress Pole
  to 3.6 (target 5-6).
- Two levers if that's too much:
  - lower the band floor to 75%;
  - keep the floor and push Ch2 Masterwork prices up in the currency pass (my recommendation: price is the gate, the
    numbers stay flat).

| Line (ceiling) | Item (tier) | WP now → proposed | Hits at its tier | Features / identity |
|---|---|---|---|---|
| Knife (6) | Platinum Dagger (Ch2) | 5 → **6** | 5.9 → 4.9 | inflicts Oil |
|  | Main Gauche (Ch3) | 5 → **6** | 7.0 → 5.8 | inflicts Poison |
|  | Orichalcum Dirk (Ch3) | 6 | 6.2 | inflicts Immobilize |
|  | Assassin's Dagger (Ch3) | 6 | 6.7 | inflicts Doom |
|  | Air Knife (Ch4) | 6 | 6.9 | boosts Wind; Wind element; inflicts Slow |
|  | Zwill Straightblade (rare) | 7 | 6.3 | inflicts Sleep |
| NinjaBlade (8) | Ninja Blade (Ch3) | 6 → **7** | 5.4 → 4.6 | idea: Speed +1 (the plain fast blade) |
|  | Kunai (Ch3) | 6 → **7** | 5.8 → 5.0 | inflicts Immobilize |
|  | Kodachi (Ch3) | 7 | 4.7 | idea: keep parry 20 as its identity; add "immune Slow" |
|  | Ninja Longblade (Ch3) | 8 | 4.4 | Dark element; inflicts Blind |
|  | Spellbinder (Ch4) | 8 | 4.7 | inflicts Silence |
| Sword (10) | Blood Sword (Ch2) | 6 → **9** | 5.3 → 3.6 | drains HP |
|  | Coral Sword (Ch2) | 8 → **9** | 3.7 → 3.3 | Lightning element |
|  | Ancient Sword (Ch3) | 7 → **9** | 5.4 → 4.2 | inflicts Immobilize |
|  | Sleep Blade (Ch3) | 7 → **9** | 5.0 → 3.9 | immune Sleep; inflicts Sleep |
|  | Diamond Sword (Ch3) | 9 | 4.2 | idea: half Earth (stone-hard blade) |
|  | Platinum Sword (Ch3) | 9 | 4.5 | idea: keeps M-Ev 10; add Holy element |
|  | Icebrand (Ch4) | 10 | 3.8 | boosts Ice; Ice element |
|  | Runeblade (Ch4) | 10 | 4.1 | MA +2 |
|  | Nagnarok (rare) | 4 → **9** | 9.9 → 4.4 | inflicts Toad |
| KnightSword (11) | Defender (rare) | 11 | 5.4 | always Regen |
| Katana (15) | Ashura (Ch2) | 8 → **13** | 6.2 → 3.8 | idea: Fire element |
|  | Kotetsu (Ch2) | 8 → **13** | 6.2 → 3.8 | Dark element; inflicts Blind |
|  | Bizen Osafune (Ch2) | 9 → **13** | 5.9 → 4.1 | casts Empowerment |
|  | Murasame (Ch3) | 11 → **13** | 5.1 → 4.3 | drains HP |
|  | Ame-no-Murakumo (Ch3) | 11 → **13** | 5.5 → 4.7 | inflicts Slow |
|  | Kiyomori (Ch3) | 12 → **13** | 5.9 → 5.4 | starts with Protect |
|  | Muramasa (Ch4) | 14 | 5.4 | inflicts Confuse |
|  | Kiku-ichimonji (Ch4) | 15 | 4.4 | idea: Wind element + boosts Wind |
| Axe (8) | Giant's Axe (Ch2) | 6 → **7** | 6.4 → 5.5 | casts Ashura |
|  | Slasher (Ch3) | 8 | 5.0 | casts Ashura |
| Flail (10) | Iron Flail (Ch2) | 7 → **9** | 6.9 → 5.3 | casts Rush |
|  | Flail of Flame (Ch3) | 9 | 5.2 | Fire element; inflicts Oil |
|  | Morning Star (Ch3) | 10 | 5.4 | casts Rush |
|  | Scorpion Tail (rare) | 10 | 5.3 | inflicts Poison |
| Gun (5) | Romandan Pistol (Ch2) | 4 → **5** | 7.1 → 5.7 | idea: range 8 (sniper pistol) |
|  | Mythril Gun (Ch3) | 5 | 7.0 | MA +1 |
|  | Stoneshooter (rare) | 6 | 7.4 | starts with Immobilize; Earth element; inflicts Stone |
|  | Glacial Gun (rare) | 6 | 7.4 | Ice element; casts Blizzara (Faith/3, wielder's MA) |
|  | Blaze Gun (rare) | 6 | 7.4 | Fire element; casts Fira (Faith/3, wielder's MA) |
|  | Blaster (rare) | 6 | 7.4 | Lightning element; casts Thundara (Faith/3, wielder's MA) |
| Crossbow (9) | Crossbow (Ch2) | 6 → **8** | 5.5 → 4.1 | inflicts Oil |
|  | Poison Crossbow (Ch3) | 6 → **8** | 6.2 → 4.7 | inflicts Poison |
|  | Hunting Crossbow (Ch3) | 7 → **8** | 5.4 → 4.7 | inflicts Slow |
|  | Gastrophetes (Ch4) | 9 | 4.6 | idea: range 5 (siege bow: longest crossbow) |
| Bow (8) | Ice Bow (Ch2) | 5 → **7** | 6.4 → 4.6 | Ice element / idea: Ice + Slow proc |
|  | Lightning Bow (Ch2) | 5 → **7** | 6.6 → 4.7 | Lightning element / idea: Lightning + Immobilize proc |
|  | Mythril Bow (Ch3) | 6 → **7** | 6.2 → 5.4 | MA +1 |
|  | Windslash Bow (Ch3) | 7 | 5.4 | Wind element / idea: Wind + boosts Wind |
|  | Artemis Bow (Ch4) | 8 | 5.2 | idea: Holy element |
| Instrument (8) | Lamia's Harp (Ch2) | 7 | 5.7 | immune Confuse; Wind element; inflicts Confuse |
|  | Bloodstring Harp (Ch3) | 8 | 5.5 | drains HP |
|  | Faerie Harp (rare) | 7 | 6.3 | heals the target |
| Book (6) | Battle Folio (Ch2) | 5 → **6** | 8.0 → 6.6 | casts Trepidation |
|  | Bestiary (Ch3) | 5 → **6** | 8.1 → 6.8 | casts Fervor |
|  | Papyrus Codex (Ch3) | 6 | 7.3 | casts Induration |
|  | Omnilex (rare) | 8 → **7** | 5.6 → 6.3 | casts Harmony |
| Polearm (8) | Javelin (Ch2) | 6 → **7** | 4.5 → 3.8 | idea: Throw-able ammo already; add Wind element |
|  | Spear (Ch2) | 6 → **7** | 5.5 → 4.7 | idea: Immobilize proc moves here from Obelisk |
|  | Mythril Spear (Ch3) | 7 | 4.6 | immune Silence / idea: MA +1 (Mythril rule) |
|  | Partisan (Ch3) | 8 | 4.7 | inflicts Immobilize |
|  | Obelisk (Ch4) | 8 | 5.2 | inflicts Immobilize |
|  | Holy Lance (rare) | 9 | 4.4 | boosts Holy; Holy element |
|  | Dragon Whisker (rare) | 12 → **9** | 3.3 → 4.4 | idea: Dragon-slayer: Disable proc |
|  | Javelin (rare) | 16 → **9** | 2.5 → 4.4 | idea: Throw-able ammo already; add Wind element |
| Pole (8) | Cypress Pole (Ch2) | 4 → **7** | 6.3 → 3.6 | idea: Water element |
|  | Battle Bamboo (Ch2) | 4 → **7** | 7.1 → 4.1 | casts Intimidate |
|  | Musk Pole (Ch3) | 6 → **7** | 4.7 → 4.0 | inflicts Oil |
|  | Iron Fan (Ch3) | 6 → **7** | 5.1 → 4.3 | Wind element; casts Wind Slash |
|  | Gokuu's Pole (Ch3) | 7 | 4.7 | idea: range 3 is its identity (keep) |
|  | Eight-fluted Pole (Ch4) | 8 | 4.1 | Cancel: Disable, Immobilize, Stop, Slow, Poison, Toad, Oil, Silence, Blind |
|  | Ivory Pole (rare) | 8 | 4.4 | always Atheist; inflicts Atheist |
|  | Whale Whisker (rare) | 12 → **9** | 3.0 → 4.0 | idea: Water element + casts Torrent (Geomancy) |
| Bag (9) | Catskin Bag (Ch3) | 7 → **8** | 8.7 → 7.5 | MA +1; Earth element |
|  | Proudhide Bag (Ch3) | 8 | 7.3 | always Regen; Earth element |
|  | Hardscale Bag (Ch4) | 9 | 7.0 | Speed +1; Earth element |
|  | Fallingstar Bag (rare) | 14 → **10** | 4.9 → 6.8 | Earth element / idea: casts Meteor-lite? or Speed +1 |
| Cloth (7) | Damask Cloth (Ch3) | 6 | 6.8 | inflicts Oil |
|  | Cashmere (Ch3) | 7 | 5.7 | inflicts Charm |
|  | Wyrmweave Silk (rare) | 10 → **8** | 4.4 → 5.6 | idea: parry 50 + reach 2 (keep) |

**Also part of the squash:**
- **Duplicate procs (P8):** Mythril Knife → Slow, Kunai → Silence, Obelisk → Disable, Crossbow → Blind. These stay
  proposed; the identity column above uses the freed statuses.
- **Rods and staves:**
  - Plain Rod, Wizard's Rod, Oak Staff and Mage's Staff cast nothing.
  - Ideas: Rod casts Fire? (Flame Rod's job), Wizard's Rod keeps MA +2 only, Oak Staff casts Cure (Medicine's healing
    staff), Mage's Staff casts Protect.
  - Needs your call, since every hit now casts.

### 10. Open

1. P2: A or B?
2. Magic evasion: (a), (b) or (c)?
3. Axes: build the cleave? Hit allies too?
4. Second proc hook (spell + status): want it?
5. Masterwork squash (section 8): approve the rule (85% band, ceiling unchanged)? 75% floor instead? Price as the Ch2
   gate? Approve or edit the identity ideas.
6. Sage's Ring (absorb all elements): trim?
7. Golden Staff now casts Holy on every hit: keep, or give it a weaker spell?

---

## Round 1 (2026-12-23)

Regabond: "double check ALL equipment and make sure everything has a reason for existing, their hp/mp numbers need to be
roughly set with our stat/lvl progression, and that damage numbers, procs, and buffs/debuffs are balanced correctly".
Additions relayed later: use item evasion as a full design lever, and mine the other balance mods for ideas (with credit).

**Files:**
- `balance/equipment_audit.xlsx` (and `.csv`): one row per item, 284 items. Columns: tier, shop, WP/parry/formula/
  element/proc, damage at Lv10/20/35/50 and at the item's own tier, hits to KO at its tier, HP/MP and the HP target (P2),
  shield/accessory/item evasion, bonuses, what Regabond changed vs vanilla, role, flag, proposal.
- `tools/equipment_audit.py` builds it. `tools/equipment_notes.py` holds the role, flag and proposal text.

**How to read the numbers:**
- **Data:** our live tables over vanilla for ids 0-260. Items 261-315 come from WotL Restoration's own tables; we ship no
  overrides for them, and with the default "Never" option they stay out of shops.
- **Stats and HP:** the growth model in `balance/pacing.py`, which was checked against play.
- **Damage:** uses our battle-code rules:
  - axes roll 75-100% of PA, flails and bags 50-100%;
  - guns deal WP × (6 + Lv/20);
  - fists deal PA × (Brave+40)/60 × PA, with Brawler growing with level;
  - Doublehand is ×1.5;
  - procs are 19%, or 50% on axes and flails;
  - katanas and knight swords scale with Brave (70 assumed).
- **The item's tier:** the level of its shop unlock. Unsold (rare) items are judged at Lv50.
- **Natural users:** Knight for swords, Thief for knives, Geomancer for axes and flails, Dancer for bags, and so on.
- **Hits to KO:** against the "typical target" at that level, the average of four:
  - an on-level Knight (armor + helm);
  - a Thief (clothing + hat);
  - a Black Mage (robe + hat);
  - the median monster family.
- **Our target:** about 5-6 hits for normal gear (fights 2-3× vanilla) and about 4 for rare/legendary gear.

**Model fix found on the way:** `balance/pacing.py` had two shop unlocks in the wrong order. Vanilla prices show that
Save Elmdor comes before Kill Miluda, and Meet Velius before Save Rafa. That made Chainmail look stronger than Bronze
Armor, and the same for Iron vs Mythril Sword. Now fixed (Elmdor Lv8, Miluda Lv12, Velius Lv33, Rafa Lv36). It barely
moves the pacing proposal's tables.

## Top findings

1. **WotL Restoration's 40 items are on vanilla-size numbers:**

   | Item | Numbers | Hits to KO |
   |---|---|---|
   | Onion Sword | WP 50 | 0.8 |
   | Valhalla | WP 40, 19% KO proc | 1.5 |
   | Gungnir | WP 29 | 1.4 |
   | Golden Axe | WP 30 | 1.5 |
   | Onion Armor | 250 HP | — |
   | Onion Helm | 200 HP | — |
   | Onion Shield | 80/75 evasion | — |
   | Tynar Rouge | PA/MA +3 with Haste, Shell and Protect | — |

   - Ten of them would one- or two-shot anything.
   - They're given as story rewards, rendezvous rewards and starting gear, so shops staying shut doesn't keep them out.
   - Fixing them is data only: WotL reads `WotLItem*Data.xml` overlays from our mod (P1).
2. **Gear is more than half of everyone's HP, and the heavy curve is lumpy:**
   - Body armor gives 48% of a Knight's own HP at Lv1, then 113-132% from Lv15 on. Helms give 24% early and 50-60% late.
   - A Lv50 Knight is 167 HP of body plus 280 HP of gear (62%). A Thief is 53% gear, a Black Mage 45%.
   - P2 sets every body/head piece to a fixed share of its wearer's base HP at that tier.
   - This smooths the curve (early pieces go up, late heavy pieces go down ~12%) and lands gear at ~55% (Knight), ~49%
     (Thief) and ~42% (mage).
3. **Evasion stacks to an 8% front hit chance on a Knight:**
   - The stack: class 30, Escutcheon II 50, Featherweave 40, and Defender's parry 60, with our innate Parry.
   - Item evasion (the 2.4.6 hook) is small and sane: clothing 5-12, robes M-Ev 5-12. Nothing comes near the 80% slot
     cap. The best Ninja is ~24% hit from the front and ~48% from behind.
   - P3 trims the two outliers and turns clothing and robe evasion into a clean five-step ladder.
4. **Damage outliers:**

   | Kind | Items |
   |---|---|
   | Too strong | Materia Blade Plus (DLC, WP 8 + MA 3 at Lv1: 2.3 hits); Akademy Tunic (64 HP + Shell at Lv1: 237% of a Lv1 body); Chaos Blade (3.0 hits); Chirijiraden (3.2); Javelin II (2.5); Whale Whisker (3.0); Dragon Whisker (3.3); Coral Sword (3.7 at Lv18) |
   | Too weak | Battle Axe (10.7 hits); bags (7-9); books (7-8); the rare guns (7.4); Mythril Sword (WP 4 after Iron Sword's 5) |
   | Not judged on damage | Rods (14-33 hits). They're caster sticks, but get an idea from another mod below |

5. **The same proc on many items:**

   | Proc | Items |
   |---|---|
   | Poison | 6: Dagger, Mythril Knife, Main Gauche, Serpent Staff, Poison Crossbow, Scorpion Tail |
   | Immobilize | 6: Orichalcum Dirk, Kunai, Ancient Sword, Partisan, Obelisk, Yoichi Bow |
   | Oil | 5: Platinum Dagger, Crossbow, Flail of Flame, Musk Pole, Damask Cloth |
   | Blind | 5 |

   - Two of these pairs are in the same weapon line on back-to-back tiers: Dagger and Mythril Knife, Partisan and Obelisk.
6. **Still open from the 2026-12-21 review:** axes' Ashura proc scales with the wielder's MA (the "mage axe").
   Antidote's idea (below) gives axes a better identity that fixes it.
7. **Dead items:**
   - Ninja Gear: HP 18 at a Lv50 tier, 13% of its wearer's base.
   - Nagnarok: a WP 4 joke sword. Fine as a parry stick, if we want it.
   - A stale table comment: the Dagger comment still says "+1 Speed", which was removed.

## HP and MP (P2, P4)

**Rule:** HP bonus = k × the wearer's base HP at the item's tier level, rounded to 2. Rare items get ×1.2.

| Slot | k | Wearer used | Lv20 / Lv35 / Lv50 target |
|---|---|---|---|
| Heavy armor | 1.0 | Knight | 85 / 126 / 167 |
| Helmet | 0.4 | Knight | 34 / 50 / 67 |
| Clothing | 0.75 | Thief | 52 / 77 / 103 |
| Hat | 0.3 | Thief | 21 / 31 / 41 |
| Robe | 0.45 | Black Mage | 28 / 41 / 55 |
| Hair adornment | 0.15 | Thief | immunity slot |

**Totals with the best on-tier gear, now → P2:**

| Level | Knight | Thief | Black Mage |
|---|---|---|---|
| Lv10 | 129 → 129 | 91 → 91 | 65 → 72 |
| Lv20 | 213 → 197 | 145 → 137 | 98 → 102 |
| Lv35 | 302 → 282 | 237 → 207 | 170 → 162 |
| Lv50 | 447 → 393 | 295 → 269 | 225 → 212 |

- Hits to KO stay in the 4-6 band.
- Each item's own target is in the spreadsheet (column "HP target (P2)").
- **Biggest changes:**

  | Change | Items |
  |---|---|
  | Up | Leather Armor 16 → 32, Linen Cuirass 32 → 44, Clothing 10 → 20, Leather Clothing 19 → 28, Hempen Robe 8 → 18 |
  | Down | Golden Armor 112 → 88, Genji Armor 200 → 162, Maximillian 220 → 200, Brigandine 75 → 58, the Ch3-4 helms −12 to −20, the late hats −8 to −14 |

- **Alternative (if gear should be a smaller share):** k = 0.7 / 0.3 / 0.55 / 0.25 / 0.35 puts gear at ~40% of HP.
  Fights get shorter unless job HP rises to match.
- **MP (P4):**
  - Robes give 0.9-1.2× a Black Mage's base MP at their tier. That's fine; the other mods mostly add MP rather than
    cut it.
  - Keep MP on robes, mage hats and caster clothing only.
  - The WotL MP pieces need trimming: Brass Coronet and Sage's Robe give 100 MP each, 1.5× a Lv50 mage's base. Target
    ~60 (P1).

## Evasion (P3)

**What stacks** (front hits roll each layer separately):
- Class evasion counts only from the front.
- Shields count from the front and sides.
- The accessory slot counts from every direction. It holds mantles plus our item evasion, capped at 80.
- Weapon parry counts only with Parry. Knights have it innate in Regabond.

| Build (top gear) | Front | Side | Back |
|---|---|---|---|
| Knight: class 30, Escutcheon II 50/40, Featherweave 40, Defender parry 60 | **8%** | 30% | 60% |
| Knight, P3 (shield 45, parry 45) | 13% | 33% | 60% |
| Knight, Crystal Shield 35, Featherweave, Defender | 11% | 39% | 60% |
| Ninja: class 50, Black Garb 12 + Featherweave 40 (slot 52) | 24% | 48% | 48% |
| Thief: class 45, clothing 12 + Featherweave 40 | 26% | 48% | 48% |
| Black Mage vs magic: Black Robe M 12 + Featherweave M 30 (slot 42) | 58% hit | | |

**Tiers (P3):**

| Slot | Ch1 | Ch2 | Ch3 | Ch4 | Rare |
|---|---|---|---|---|---|
| Clothing P-Ev | 5 | 8 | 10 | 12 | 15 |
| Robe M-Ev | 5 | 8 | 10 | 12 | 15 |

- Heavy armor and helmets stay at 0. Hats stay at 0 except Thief's Cap (P-Ev 10).
- The light-armor trade then reads clearly: about 25% less HP than heavy armor, for 5-15 evasion all around.
- **Two trims:** Escutcheon II 50/40 → 45/35 (as the 2026-12-21 review proposed), and Defender parry 60 → 45.
- **WotL shields:** Onion Shield 80/75 → ~50/40 (legendary, just above Escutcheon II), and Reverie Shield stays at
  50/25 (P1).

**P3 steep (variant):** evasion carries more of the light-armor identity.

| Slot | Ch1 | Ch2 | Ch3 | Ch4 | Rare | HP share (P2 k) |
|---|---|---|---|---|---|---|
| Clothing P-Ev | 8 | 12 | 16 | 20 | 24 | 0.6 (P3: 0.75) |
| Robe M-Ev | 8 | 12 | 16 | 20 | 24 | 0.4 (P3: 0.45) |
| Thief's Cap P-Ev | | | | 12 | | |

| Build (top gear, steep) | Front | Back |
|---|---|---|
| Ninja: class 50, rare clothing 24 + Featherweave 40 (slot 64) | 18% | 36% |
| Thief: class 45, Ch4 clothing 20 + Featherweave 40 (slot 60) | 22% | 40% |
| Black Mage vs magic: Ch4 robe 20 + a magic cloak 35 (P13, slot 55) | 45% hit | |

- Every slot stays under the 80 cap.
- HP drops a little: a Lv50 Thief has 251 HP (P3: 269, now: 295); a Lv50 Black Mage 206 (P3: 212).
- The trade-off: fights against Thieves and Ninjas swing more on luck. P3 as written keeps that small.
- Physical/magic shields and cloaks: see P13.

## Weapon damage (P5-P7)

Hits to KO at each weapon's own tier (full table in the spreadsheet). The lines read well apart from the items below.

| Line | Tier progression (hits at tier) | Verdict |
|---|---|---|
| Swords | 6.0, 6.0, 4.7, **7.0** (Mythril), 5.3, **3.7** (Coral), 5.4, 5.0, 4.2, 4.5, 3.8, 4.1 | P5 |
| Knives | 4.8-7.0 | OK |
| Ninja blades | 4.0-5.8 | OK (dual wield doubles it) |
| Katanas | 4.4-6.2; Chirijiraden **3.2** | P7 |
| Knight swords | Defender 5.4, StQ 4.9, Excalibur 4.2, Ragnarok 3.7, Chaos Blade **3.0** | P7 |
| Axes | Battle Axe **10.7**, Giant's 6.4, Slasher 5.0 | P6 |
| Flails (Geomancer) | 6.9, 5.2, 5.4, 5.3 | OK |
| Bags (Dancer) | **8.7, 7.3, 7.0**, Fallingstar 4.9 | P6 |
| Books | **8.0, 8.1, 7.3**, Omnilex 5.6 | P6 |
| Guns | 7.1, 7.0, then rare guns **7.4** | P6 (rare guns) |
| Bows, crossbows | 4.6-7.9 | OK |
| Polearms | 4.4-5.5; Dragon Whisker **3.3**, Javelin II **2.5** | P7 |
| Poles | 4.1-7.1; Whale Whisker **3.0** | P7 |
| Rods | 14-33 | caster sticks; see the idea from Medicine |

**Doublehand (×1.5) and Dual Wield (×2 swings):** the 3-hit items above become 2-hit items with them. That's why P7
trims the top end rather than the middle.

## Procs and buffs/debuffs (P8)

**Rates:**
- Weapon procs are 19%, or 50% for axes (Ashura) and flails (Rush).
- The target's Brave scales Sleep/Charm/Traitor (down) and Doom/Confuse/Berserk (up).
- Magic guns cast at Faith/3.

**Strong procs:**
- Chaos Blade (Stone) and Valhalla (KO, WotL) remove a unit outright on 19% of hits.
- Assassin's Dagger and Arondight (Doom) do the same on a delay.
- Chaos Blade is fine at WP 16. Valhalla's KO should become Stop or Doom when P1 rescales it.

**Duplicate procs → one identity per line:**

| Item | Now | Proposal |
|---|---|---|
| Mythril Knife | Poison (= Dagger) | Slow |
| Obelisk | Immobilize (= Partisan) | Disable |
| Kunai | Immobilize | Silence (anti-mage ninja) |
| Musk Pole | Oil | keep (Oil + fire combo on the pole line) |
| Crossbow / Platinum Dagger | Oil | keep one; Crossbow → Blind |
| Poison Crossbow | Poison | keep (it's in the name) |

**Equip bonuses** (from the earlier review, now applied):
- Speed +1 is down to a few mid/late items: Akademy Blade, Green Beret, Lambent Hat, Thief's Cap, Ninja Gear, Hermes
  Shoes, Hardscale Bag.
- PA +2 is on Bracers, Zeus Mace, Lordly Robe and Genji Gloves (with MA +2); Headband and Power Garb are +1.
- No new stacking problem found.
- **WotL accessories** are the outliers:
  - Tynar Rouge: PA +3, MA +3, Haste, Shell, Protect. Proposal: PA/MA +1, Haste only.
  - Brigand's Gloves: Sp +1 and Haste. Proposal: Haste only.
  - Empyreal Armband: Sp +1 and immunities. Proposal: drop Sp.

## Ideas from other mods

All read as data and docs only (item tables, readmes); none carries a no-AI notice. **Credit any idea we adopt in the
patch notes.**

| Mod (author) | What it does with items | Fits us? |
|---|---|---|
| **Antidote** (wakkoswami; port of the PS1 hack) | Axes cast Rend Helm/Armor/Weapon: they break gear. Cloths cast Speedsap/Powersap/Mindsap. Flails are all elemental and cast spells. Books inflict statuses. Early shields/cloaks +5 P-Ev; weapons with ≤20 Ev +5. Heavy body armor HP +30%. | **Yes: axes break gear** (replaces Ashura, fixes the mage axe, P10). **Yes: cloths sap stats** (a Dancer/Bard identity). Shield/cloak bumps are already in our tables |
| **Medicine's Item Balance** (Medicine) | Elemental rods use formula 4 (always cast their element spell). Oak/healing staves heal (formula 7). Real M-Ev on mid shields (Round 10/20, Mythril 17/29). Featherweave 25/50 (a magic mantle). MP on hats/hairpins (Barrette MP 65). Magic guns WP 14-16. | **Yes: rods cast their element** (gives rods a reason beyond MA; P13). **Yes: a magic-mantle vs physical-mantle split** (P3 follow-up). Maybe: staves heal |
| **Difficulty Enhanced, Original Ed.** (ninjere; credits Antidote, Harder Story Battles, Archael's 1.3) | "Every item has a page-2 effect": an element on most weapons, M-Ev on all shields, HP+MP on armor and clothing, procs or immunities nearly everywhere. Katanas cast spells. | Partly: our tables already give most items an effect. Adopt "every shield has some M-Ev" as a rule |
| **FFTIVC XII** (Nyoki) | Katanas cast Geomancy terrain spells (Sinkhole, Torrent, Magma Surge...). Staves heal (formula 7). Muramasa drains HP. Platinum Shield 45/0 vs Kaiser 30/40: shields split into physical and magic. | **Yes: the physical/magic shield split**, same as Medicine's mantle idea. Katana terrain casts: maybe (they'd use the wielder's MA, the same problem as the mage axe) |
| **Ivalice ReMixed port** (unofficial; Lion War ReMixed) | Katanas parry 40 and +2 WP. Bows +2-6 WP. Many custom ItemOptions rows (e.g. Sleep Blade rolls one of seven statuses). | Maybe: one "Random" multi-status option row for a Ch3 weapon. Bow buffs: no (ours are fine) |

## Proposals (approve by number)

1. **P1: rescale WotL Restoration's items** through `WotLItem*Data.xml` overlays in our mod (data only; WotL merges
   them).
   - Legendary target: about 4 hits at Lv50, so WP ≈ 1.2-1.4× the best vanilla item of the line:

     | Item | Now → proposed |
     |---|---|
     | Moonblade | 20 → 12 |
     | Onion Sword | 50 → 14 |
     | Ras Algethi | 12 → 9 |
     | Fomalhaut | 18 → 11 |
     | Francisca | 24 → 11 |
     | Golden Axe | 30 → 13 |
     | Orochi | 20 → 11 |
     | Moonsilk Blade | 26 → 12 |
     | Vesper | 36 → 16 |
     | Sagittarius Bow | 24 → 12 |
     | Durandal | 26 → 17 |
     | Gae Bolg | 24 → 12 |
     | Gungnir | 29 → 14 |
     | Fell Swords | 16/20/24/32/40 → 12/13/14/15/17 |

   - Valhalla: KO → Stop.
   - Armor HP to the P2 legendary targets (helm ~80, armor ~200, clothing ~124, hat ~50, robe ~66). Onion Shield
     50/40. MP pieces ~60. Tynar Rouge, Brigand's Gloves and Empyreal Armband as in the procs section.
2. **P2: HP formula for helms, armor, clothing, hats, robes** (table above; per-item targets in the spreadsheet).
3. **P3: evasion ladder** (clothing P-Ev / robe M-Ev 5-8-10-12-15), Escutcheon II 45/35, Defender parry 45. Or
   **P3 steep** (8-12-16-20-24 with less clothing/robe HP; table in the Evasion section). Pairs with P13.
4. **P4: MP stays roughly as is.** Robe MP ≈ 1× mage base MP at the tier; trim only the WotL pieces (in P1).
5. **P5: sword ladder.** Mythril Sword WP 4 → 5, Coral Sword WP 8 → 6 (or round-2 option B: spellblade at WP 8),
   Diamond Sword 9 → 8. Optional: Icebrand 10 → 9.
6. **P6: weak lines up.**

   | Item | WP now → proposed |
   |---|---|
   | Battle Axe | 3 → 5 |
   | Iron Flail | 7 → 8 |
   | Catskin Bag | 7 → 9 |
   | Proudhide Bag | 8 → 10 |
   | Hardscale Bag | 9 → 11 |
   | Battle Folio | 5 → 6 |
   | Bestiary | 5 → 7 |
   | Papyrus Codex | 6 → 7 |
   | Stoneshooter, Glacial Gun, Blaze Gun, Blaster | 6 → 8 |

7. **P7: strong outliers down.**

   | Item | Now → proposed |
   |---|---|
   | Chaos Blade | WP 20 → 16 |
   | Chirijiraden | WP 22 → 19 |
   | Javelin II | WP 16 → 12 |
   | Dragon Whisker | WP 12 → 11 |
   | Whale Whisker | WP 12 → 10 |
   | Materia Blade Plus | WP 8 → 5, MA +3 → +2 |
   | Akademy Tunic | HP 64 → 20, Shell from always → at battle start |
   | Akademy Beret | HP 20 → 8 |

8. **P8: one proc identity per line** (table above): Mythril Knife Slow, Obelisk Disable, Kunai Silence, Crossbow Blind.
9. **P9: Ninja Gear back to life.** HP ~100-124, keep Sp +1 and Invisible at battle start, P-Ev 15.
10. **P10: axes break gear** (Antidote's idea). Replace the Ashura proc with Rend Helm / Rend Armor / Rend Weapon by
    axe (data: the OptionsAbilityId of the three axes). This settles the mage-axe issue. Credit Antidote.
11. **P11: the WotL accessory trims** (if P1 is taken in parts).
12. **P12: housekeeping.** Fix the stale Dagger comment. The model fix in pacing.py is already done.
13. **P13: physical vs magic shields and cloaks** (idea from Medicine's Item Balance and FFTIVC XII; credit both).
    - Every shield keeps at least 5 M-Ev (Difficulty Enhanced's rule).
    - The physical line keeps the front-line role. The magic line trades P-Ev for M-Ev and leans on its elements and
      immunities.
    - Shields (P-Ev/M-Ev, now → proposed):

      | Shield (tier) | Line | Now | Proposed |
      |---|---|---|---|
      | Escutcheon (Ch1) | both | 10/5 | = |
      | Bronze Shield (Ch1) | magic | 15/5 | 10/10 |
      | Buckler (Ch1) | physical | 15/0 | 15/5 |
      | Round Shield (Ch2) | physical | 20/0 | 20/5 |
      | Mythril Shield (Ch2, Silence immune) | magic | 15/15 | 10/20 |
      | Golden Shield (Ch2, half Dark) | magic | 20/5 | 12/20 |
      | Ice / Flame Shield (Ch3, absorb) | physical | 30/0 | 28/5 |
      | Aegis Shield (Ch3, Shell) | magic | 10/50 | 5/40 |
      | Diamond Shield (Ch3, half Earth) | magic | 30/15 | 20/25 |
      | Platinum Shield (Ch4) | physical | 35/10 | 38/5 |
      | Crystal Shield (Ch4) | magic | 35/15 | 22/30 |
      | Genji Shield (Ch4) | physical | 35/10 | 40/5 |
      | Kaiser Shield (rare, boosts 3 elements) | magic | 35/20 | 20/35 |
      | Venetian Shield (rare, halves 3 elements) | magic | 40/25 | 25/38 |
      | Escutcheon II (rare) | both | 50/40 | 45/35 (P3) |

    - Cloaks (all directions):

      | Cloak (tier) | Line | Now | Proposed |
      |---|---|---|---|
      | Shoulder Cape (Ch1) | both | 10/10 | = |
      | Leather Cloak (Ch2) | physical | 15/15 | 18/8 |
      | Mage's Cloak (Ch2, MA +1) | magic | 15/15 | 8/20 |
      | Elven Cloak (Ch3) | physical | 25/25 | 28/12 |
      | Vampire Cape (Ch3) | magic | 30/30 | 15/35 |
      | Featherweave Cloak (Ch4) | physical | 40/30 | 40/15 |
      | Invisibility Cloak (rare) | physical | 35/10 | = |

    - Rods always casting their element (Medicine's formula 4 on Flame/Ice/Thunder Rod) stays an idea that needs one
      test.
