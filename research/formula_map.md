# Formula map (2026-12-30)

Regabond asked: check every damage formula in use, who uses it, and fit it to the plan.
- **The plan:** physical about 6 hits; spells by tier; heals 1.5–2 hits; status and utility low.
- **How this was read:** from the game's exe tables, every skillset (jobs and uniques, 176) and every monster
  skillset (48), with our action overrides applied. Formula names come from skeewirt's fft-tic-reference (CC BY 4.0).
- **The numbers:** `tools/formula_curves.py` writes them to `balance/formula_curves.csv`. Its assumptions are in
  `balance/formula_curves_assumptions.md`.

## In the core now (×0.65 and the spread)

| Formula | What | Users |
|---|---|---|
| 1, 2, 3, 5, 6, 7 | weapon attacks; weapon power squared is Aim / Charge | everyone's Attack, monster physical skills (Choco Beak, Tackle, Bite, Claw, Tentacles ...), counters |
| 8 | magic damage, with Faith | Black Magic, summons, Holy, Meteor, Flare, Bio, Ultima, the uniques' spells |
| 12 | magic healing | the Cure line, Moogle, Faerie |
| 31 | Nether Iaido (inverse Faith) | the Nether line, new |
| 32 | Draw Out (no Faith) | Kotetsu, Ame-no-Murakumo, Muramasa, Kiku-ichimonji, Chirijiraden |
| 35 | Draw Out heal | Murasame |
| 36 | Geomancy | (PA + MA) / 2 × 3.25 |
| 45–48, 103 | Holy Sword, Dark Sword, Crushing Blow | |
| 49 | PA × (PA + Y) / 2 | the Monk's moves on the punch stat (MonkArts); the monster users (Bomblet, Choco Pellets, Spin Punch, Feral Spin, Heave, Snakecharm) keep the game's math, new |
| 50 | Pummel | per-blow rolls |
| 55 | PA × random hits | Rush, Throw Stone, Cat Scratch, Tail Sweep, new |
| 66 | constructs: PA × Y, the user takes a share | Worker 8 line, new; Y halved |
| 78 | MA × Y, no Faith | Cloud's Limits, the breaths, Gigaflare, Midgardsormr; now also Holy Breath, the Heaven's line, Tri-Thunder / Tri-Flame and Nanoflare |
| 99 | Throw | |
| 100 | Jump | new: a spear Jump is 1.5× an attack, as in vanilla |
| 104, 105 | Abyssal Blade, Unholy Sacrifice | after the Dark Knight Brave multiplier |

## Left as they are, and why

- **Percentages scale with the target.** Gravity, Graviga and Lich (9); Raise and Arise (13); Death (14); Drain,
  Syphon, Invigoration and Empowerment (15, 16); Blood Drain (71); Bloodfeast and Drain Touch (77); Twister and
  Tri-Breath (83); Rend MP (44).
- **Status, buffs and utility deal no damage.** Formulas 10, 11, 18, 20–23, 26, 27, 34, 37–43, 51, 53, 54, 56–59,
  61, 63–65, 80, 81, 85–93, 97, 98.
- **Fixed by HP lost:** Revengeance, Vengeance, Blade Burst, Almagest, Karma, Ascension and Goblin Punch (67, 69,
  79), and Self-Destruct (82). They're situational, and they track HP, not stats.
- **Hooks own them:** songs and dances (28, 29: PerformerHooks), Chakra (52: PA × 3, MP a quarter), potions
  (PotionHooks), magic guns (4: WeaponHooks), Chant (60: max HP / 5).
- **Small monster heals:** Choco Cure, Life Nymph (76) and Magick Nymph (84) are MA × 1–3. Left low: monster
  support.
- **Arithmeticks** cast the spell's own formula, so they're in the core through it.

## Old and new at Lv30 and Lv50

The model was corrected on 2026-12-30: the game's growth rule, flat weapon power and flat armour. See
balance/formula_curves_assumptions.md.
Knight swords WP 7 and spell tiers 12 / 17 / 20 / 25 (S2) since the evening of 2026-12-30 (Regabond).


| Ability | User | Old -> new | Lv30 old / new | Lv50 old / new |
|---|---|---|---|---|
| Attack (sword) | Squire | PA x 5 x 0.65 -> same | 29 / 29 | 36 / 36 |
| Attack (knight sword) | Knight | PA x 7 x 0.65 -> same | 50 / 50 | 68 / 68 |
| Attack (knight sword) | Agrias | PA x 7 x 0.65 -> same | 55 / 55 | 68 / 68 |
| Attack (fists) | Monk | punch (PA, Brave, Brawler) x 0.65 -> same | 38 / 38 | 50 / 50 |
| Fire | Black Mage | MA x 12 x Faith x 0.65 -> same | 40 / 40 | 53 / 53 |
| Fira | Black Mage | MA x 17 x Faith x 0.65 -> same | 56 / 56 | 75 / 75 |
| Firaga | Black Mage | MA x 20 x Faith x 0.65 -> same | 66 / 66 | 88 / 88 |
| Firaja | Black Mage | MA x 25 x Faith x 0.65 -> same | 82 / 82 | 110 / 110 |
| Cyclone | Monk | 1.5PA x (PA + 0) / 2 -> 0.8 punch | 127 / 30 | 217 / 40 |
| Aurablast | Monk | 1.5PA x (PA + 2) / 2 -> 0.9 punch | 146 / 34 | 242 / 45 |
| Shockwave | Monk | 1.5PA x (PA + 0) / 2 -> 0.8 punch | 127 / 30 | 217 / 40 |
| Pummel (average) | Monk | (1.5PA + PA / 2) x 1..9 hits -> 2-4 blows of half a punch | 130 / 57 | 170 / 75 |
| Ashura (Iaido) | Samurai | PA x (PA + 2) / 2 -> 1.2 punch stat, no Brawler | 72 / 26 | 112 / 33 |
| Chakra (HP) | Monk | PA x 5 x 1.5 -> PA x 3 x 1.5 | 98 / 58 | 128 / 76 |
| Rush (average) | Squire | PA x 1..4 -> PA x 1..4 x 0.65 | 22 / 15 | 28 / 18 |
| Throw Stone (average) | Squire | PA x 1..2 -> PA x 1..2 x 0.65 | 14 / 9 | 16 / 11 |
| Kotetsu | Samurai | MA x 12 -> MA x 5 x 0.65 | 108 / 29 | 132 / 36 |
| Ame-no-Murakumo | Samurai | MA x 14 -> MA x 4 x 0.65 | 126 / 23 | 154 / 29 |
| Muramasa | Samurai | MA x 18 -> MA x 6 x 0.65 | 162 / 35 | 198 / 43 |
| Kiku-ichimonji | Samurai | MA x 16 -> MA x 8 x 0.65 | 144 / 47 | 176 / 57 |
| Chirijiraden | Samurai | MA x 30 -> MA x 10 x 0.65 | 270 / 58 | 330 / 72 |
| Murasame | Samurai | MA x 12 -> MA x 10 x 0.65 | 108 / 58 | 132 / 72 |
| Geomancy | Geomancer | MA x (PA + 2) / 2 -> (PA + MA) x 13/8 x 2 x 0.65 | 40 / 34 | 72 / 46 |
| Geomancy | Knight | MA x (PA + 2) / 2 -> (PA + MA) x 13/8 x 2 x 0.65 | 46 / 38 | 76 / 51 |
| Geomancy | Black Mage | MA x (PA + 2) / 2 -> (PA + MA) x 13/8 x 2 x 0.65 | 54 / 40 | 88 / 53 |
| Jump (spear) | Dragoon | 1.5PA x WP -> 1.5PA x WP x 0.65 | 90 / 58 | 112 / 73 |
| Cure | White Mage | MA x 11 x Faith x 0.65 -> MA x 19 x Faith x 0.65 | 36 / 63 | 45 / 78 |
| Cura | White Mage | MA x 17 x Faith x 0.65 -> MA x 17 x Faith x 0.65 | 56 / 56 | 70 / 70 |
| Curaga | White Mage | MA x 22 x Faith x 0.65 -> MA x 20 x Faith x 0.65 | 73 / 66 | 91 / 82 |
| Curaja | White Mage | MA x 29 x Faith x 0.65 -> MA x 23 x Faith x 0.65 | 96 / 76 | 119 / 95 |
| Moogle | Summoner | MA x 8 x Faith x 0.65 -> MA x 15 x Faith x 0.65 | 26 / 49 | 33 / 62 |
| Potion | item | 20 + 10% max HP -> 25 + 15% max HP | 43 / 60 | 50 / 70 |
| Hi-Potion | item | 40 + 20% max HP -> 30 + 18% max HP | 86 / 72 | 100 / 84 |
| X-Potion | item | 80 + 30% max HP -> 40 + 22% max HP | 149 / 91 | 169 / 106 |
| Seraph Song (HP) | Bard | MA + 20 -> MA x 6 | 29 / 54 | 32 / 72 |
| Judgment Blade (area) | Agrias | PA x (WP + 3) -> PA x (WP + 0) x 0.65 | 120 / 55 | 150 / 68 |
| Cleansing Strike | Agrias | PA x (WP + 4) -> PA x (WP + 3) x 0.65 | 132 / 78 | 165 / 98 |
| Northswain's Strike | Agrias | PA x (WP + 3) -> PA x (WP + 2) x 0.65 | 120 / 70 | 150 / 88 |
| Hallowed Bolt (area) | Agrias | PA x (WP + 5) -> PA x (WP + 1) x 0.65 | 144 / 62 | 180 / 78 |
| Divine Ruination (area) | Agrias | PA x (WP + 6) -> PA x (WP + 1) x 0.65 | 156 / 62 | 195 / 78 |
| Crush / Duskblade / Shadowblade | Meliadoul | PA x WP -> PA x WP x 0.65 | 91 / 59 | 119 / 77 |
| Infernal Strike | Dark Knight | PA x WP x 0.8 -> PA x WP x 0.65 (formula 47) | 48 / 39 | 60 / 49 |
| Crushing Blow | Dark Knight | PA x (WP + 3) x 0.65 -> PA x (WP + 2) x 0.65 | 62 / 55 | 78 / 68 |
| Abyssal Blade (adjacent) | Dark Knight | PA x (WP + 2) x 0.65 -> PA x (WP + 1) x 0.65 | 55 / 47 | 68 / 58 |
| Unholy Sacrifice | Dark Knight | MA x (PA + 0.3 max HP / MA) x 0.65 -> same x 0.65 x 0.5 | 123 / 62 | 187 / 94 |
| Braver | Cloud | MA x 8 -> MA x 4 x 0.65 | 88 / 29 | 120 / 39 |
| Cross Slash | Cloud | MA x 12 -> MA x 6 x 0.65 | 132 / 43 | 180 / 58 |
| Meteorain | Cloud | MA x 20 -> MA x 8 x 0.65 | 220 / 57 | 300 / 78 |
| Omnislash | Cloud | MA x 30 -> MA x 9 x 0.65 | 330 / 64 | 450 / 88 |
| Cherry Blossom | Cloud | MA x 42 -> MA x 11 x 0.65 | 462 / 79 | 630 / 107 |
| Ice / Fire / Thunder Breath | Reis | MA x 12 -> MA x 5 x 0.65 | 168 / 46 | 216 / 58 |
| Holy Breath | Reis | MA x (MA + 20) / 2 -> MA x 10 x 0.65 | 238 / 91 | 342 / 117 |
| Celestial Void | Heaven/Nether user | MA x (MA + 8) / 2 -> MA x 9 x 0.65 | 104 / 64 | 154 / 82 |
| Heaven's Wrath | Heaven/Nether user | MA x (MA + 10) / 2 -> MA x 10 x 0.65 | 116 / 72 | 168 / 91 |
| Ashura (Heaven) | Heaven/Nether user | MA x (MA + 11) / 2 -> MA x 11 x 0.65 | 121 / 79 | 175 / 100 |
| Adamantine Blade | Heaven/Nether user | MA x (MA + 12) / 2 -> MA x 11 x 0.65 | 126 / 79 | 182 / 100 |
| Maelstrom | Heaven/Nether user | MA x (MA + 14) / 2 -> MA x 12 x 0.65 | 138 / 86 | 196 / 109 |
| Divinity | Heaven/Nether user | MA x (MA + 22) / 2 -> MA x 16 x 0.65 | 182 / 114 | 252 / 146 |
| Hell's Wrath | Heaven/Nether user | MA x 34 x inverse Faith -> same x 0.65 | 85 / 55 | 108 / 70 |
| Nether Ashura | Heaven/Nether user | MA x 37 x inverse Faith -> same x 0.65 | 93 / 60 | 118 / 77 |
| Nether Blade | Heaven/Nether user | MA x 40 x inverse Faith -> same x 0.65 | 100 / 65 | 127 / 83 |
| Nether Maelstrom | Heaven/Nether user | MA x 46 x inverse Faith -> same x 0.65 | 115 / 75 | 147 / 95 |
| Corporeal Void | Heaven/Nether user | MA x 27 x inverse Faith -> same x 0.65 | 68 / 44 | 86 / 56 |
| Impiety | Heaven/Nether user | MA x 75 x inverse Faith -> same x 0.65 | 188 / 122 | 239 / 155 |
| Destroy | Construct | PA x 10 -> PA x 5 x 0.65 | 130 / 42 | 170 / 55 |
| Compress | Construct | PA x 12 -> PA x 6 x 0.65 | 156 / 51 | 204 / 66 |
| Pulverize | Construct | PA x 16 -> PA x 8 x 0.65 | 208 / 68 | 272 / 88 |
| Cat Scratch (average) | Monster | PA x 1..8 -> PA x 1..8 x 0.65 | 45 / 29 | 58 / 38 |
| Tail Sweep (average) | Monster | PA x 1..15 -> PA x 1..15 x 0.65 | 80 / 52 | 104 / 68 |
| Spin Punch / Bomblet / Heave | Monster | PA x (PA + Y) / 2 -> same x 0.65 | 55 / 36 | 91 / 59 |
| Tri-Flame | Hydra line | MA x (MA + 24) / 2 -> MA x 9 x 0.65 | 240 / 76 | 348 / 99 |
| Tri-Thunder | Hydra line | MA x (MA + 12) / 2 -> MA x 6 x 0.65 | 162 / 51 | 246 / 66 |
| Steel Needle (trap) | map trap | max HP / 5 -> same | 46 / 46 | 60 / 60 |

## Heaven's and Nether lines against vanilla (Regabond 2026-12-30)

Regabond asked for vanilla ratios. The ratio is the ability's damage over a same-level Squire's sword attack. Vanilla
uses vanilla growth: raw PA and MA 8.2 at Lv30 and 10.3 at Lv50, the same weapons, a Faith 35 caster and a Faith 65
target.

| Ability | Vanilla ratio Lv30 / Lv50 | Before the pass | After the pass |
|---|---|---|---|
| Celestial Void | 0.93 / 0.76 | 1.61 / 1.35 | 0.98 / 0.70 |
| Heaven's Wrath | 1.04 / 0.84 | 1.79 / 1.47 | 1.09 / 0.79 |
| Ashura | 1.10 / 0.88 | 1.86 / 1.53 | 1.21 / 0.86 |
| Adamantine Blade | 1.15 / 0.92 | 1.95 / 1.58 | 1.21 / 0.86 |
| Maelstrom | 1.26 / 1.00 | 2.12 / 1.70 | 1.32 / 0.94 |
| Divinity | 1.70 / 1.31 | 2.79 / 2.19 | 1.76 / 1.25 |
| Hell's Wrath .. Nether Maelstrom | 0.85–1.15 / 0.61–0.82 | 1.3–1.8 / 0.9–1.3 | same as vanilla |
| Corporeal Void | 0.68 / 0.48 | 1.03 / 0.75 | same as vanilla |
| Impiety | 1.88 / 1.34 | 2.88 / 2.06 | 1.86 / 1.34 |

- **Heaven's line:** it uses formula 78 (MA × Y), with Y set from those ratios: 9, 10, 11, 11, 12, 16.
- **Nether line:** it keeps vanilla's formula and Y. With the core, its ratio comes back to vanilla's on its own,
  because the core scales the attack and the skill alike.
- **Zodiark** stays as it is (Regabond: rare, meant to be strong).

## Traps

The game's trap step reads the map's hidden tiles (skeewirt's fft-tic-reference: MoveFind_ApplyTrap and
MoveFindItems).

**Who triggers them:** any unit, of either team, that stops on a hidden tile and doesn't have Move-Find Item. A
unit with Move-Find Item gets the tile's item instead.

**Where:** 52 traps on 13 maps: maps 71, 72, 75 (Mount Bervenia) and 76, with three or four
each, and the Deep Dungeon floors (maps 105–113, four each).

| Trap | Count | Vanilla | Now |
|---|---|---|---|
| Death Trap | 22 | Doom, always unless immune | unchanged (Regabond: keep 100%) |
| Steel Needle | 13 | max HP / 5 | unchanged: 1.2 hits of the 6-hit pacing, and it scales with the unit |
| Sleeping Gas | 12 | Sleep, always unless immune | unchanged |
| Degenerator | 5 | one level down, for good | unchanged |

TrapHooks.cs only logs: the battle log writes a "trap:" line for each one. Its chance constants are all 100.

## Still open

- **Sanguine Sword:** the exe row says formula 60 (Chant's code). Check in the test what it really does.

## Heaven's and Nether strikes (Regabond 2026-12-30: hits only on targets, vanilla-comparable)

- **Vanilla** (skeewirt's fft-tic-reference):
  - Formulas 30 and 31 strike 1–10 times, weighted 5/5/10/10/20/20/10/10/5/5 %, so 5.5 on average.
  - Each strike lands on a random tile of the area: up to 5 tiles, because the area is 1 around the aimed tile.
  - Every unit in the area therefore takes 5.5 / 5 = 1.1 strikes on average, whether it stands alone or in a crowd.
    Strikes on empty tiles are wasted.
- **Now** (HeavenNether.cs):
  - Each strike picks only area tiles that hold a unit, of any team, as vanilla hits anyone there.
  - Each strike's damage is × units / tiles of the area. That keeps every unit at 1.1 strikes' worth on average.

| Units in a 5-tile area | Vanilla strikes per unit | New strikes per unit | New damage per strike | Expected per unit |
|---|---|---|---|---|
| 1 | 1.1 | 5.5 | × 1/5 | 1.1 strikes' worth, same as vanilla |
| 2 | 1.1 | 2.75 | × 2/5 | same |
| 3 | 1.1 | 1.83 | × 3/5 | same |
| 5 | 1.1 | 1.1 | × 1 | same |

- **Why the Heaven's line needed a strike count:** it now runs on formula 78, which the game strikes once, so the hook
  rolls the same weighted count for it. Without that it would have struck only once.
- **The tables above show one strike.** A unit takes 1.1 of them on average, before and after.
