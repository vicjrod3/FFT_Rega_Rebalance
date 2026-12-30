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

| Ability | User | Old -> new | Lv30 old / new | Lv50 old / new |
|---|---|---|---|---|
| Attack (sword) | Squire | PA x WP x 0.65 -> same | 66 / 66 | 118 / 118 |
| Attack (sword) | Knight | PA x WP x 0.65 -> same | 76 / 76 | 136 / 136 |
| Attack (sword) | Agrias | PA x WP x 0.65 -> same | 79 / 79 | 142 / 142 |
| Attack (fists) | Monk | punch (PA, Brave, Brawler) x 0.65 -> same | 38 / 38 | 49 / 49 |
| Fire | Black Mage | MA x 9 x Faith x 0.65 -> same | 31 / 31 | 40 / 40 |
| Fira | Black Mage | MA x 14 x Faith x 0.65 -> same | 49 / 49 | 62 / 62 |
| Firaga | Black Mage | MA x 18 x Faith x 0.65 -> same | 63 / 63 | 80 / 80 |
| Firaja | Black Mage | MA x 24 x Faith x 0.65 -> same | 83 / 83 | 107 / 107 |
| Cyclone | Monk | 1.5PA x (PA + 0) / 2 -> 0.8 punch | 130 / 31 | 213 / 39 |
| Aurablast | Monk | 1.5PA x (PA + 2) / 2 -> 0.9 punch | 149 / 35 | 238 / 44 |
| Shockwave | Monk | 1.5PA x (PA + 0) / 2 -> 0.8 punch | 130 / 31 | 213 / 39 |
| Pummel (average) | Monk | (1.5PA + PA / 2) x 1..9 hits -> 2-4 blows of half a punch | 132 / 58 | 168 / 74 |
| Ashura (Iaido) | Samurai | PA x (PA + 2) / 2 -> 1.2 punch stat, no Brawler | 73 / 26 | 116 / 33 |
| Chakra (HP) | Monk | PA x 5 x 1.5 -> PA x 3 x 1.5 | 99 / 59 | 126 / 76 |
| Rush (average) | Squire | PA x 1..4 -> PA x 1..4 x 0.65 | 25 / 16 | 32 / 21 |
| Throw Stone (average) | Squire | PA x 1..2 -> PA x 1..2 x 0.65 | 15 / 10 | 19 / 13 |
| Kotetsu | Samurai | MA x 12 -> MA x 5 x 0.65 | 109 / 30 | 140 / 38 |
| Ame-no-Murakumo | Samurai | MA x 14 -> MA x 4 x 0.65 | 127 / 24 | 163 / 30 |
| Muramasa | Samurai | MA x 18 -> MA x 6 x 0.65 | 164 / 36 | 210 / 45 |
| Kiku-ichimonji | Samurai | MA x 16 -> MA x 8 x 0.65 | 146 / 47 | 187 / 61 |
| Chirijiraden | Samurai | MA x 30 -> MA x 10 x 0.65 | 273 / 59 | 350 / 76 |
| Murasame | Samurai | MA x 12 -> MA x 10 x 0.65 | 109 / 59 | 140 / 76 |
| Geomancy | Geomancer | MA x (PA + 2) / 2 -> (PA + MA) x 13/8 x 2 x 0.65 | 46 / 36 | 72 / 47 |
| Geomancy | Knight | MA x (PA + 2) / 2 -> (PA + MA) x 13/8 x 2 x 0.65 | 52 / 41 | 82 / 52 |
| Geomancy | Black Mage | MA x (PA + 2) / 2 -> (PA + MA) x 13/8 x 2 x 0.65 | 57 / 42 | 90 / 53 |
| Jump (spear) | Dragoon | 1.5PA x WP -> 1.5PA x WP x 0.65 | 182 / 118 | 327 / 212 |
| Cure | White Mage | MA x 11 x Faith x 0.65 -> MA x 19 x Faith x 0.65 | 37 / 63 | 47 / 81 |
| Cura | White Mage | MA x 17 x Faith x 0.65 -> MA x 17 x Faith x 0.65 | 57 / 57 | 73 / 73 |
| Curaga | White Mage | MA x 22 x Faith x 0.65 -> MA x 20 x Faith x 0.65 | 73 / 67 | 94 / 85 |
| Curaja | White Mage | MA x 29 x Faith x 0.65 -> MA x 23 x Faith x 0.65 | 97 / 77 | 124 / 98 |
| Moogle | Summoner | MA x 8 x Faith x 0.65 -> MA x 15 x Faith x 0.65 | 27 / 50 | 34 / 64 |
| Potion | item | 20 + 10% max HP -> 25 + 15% max HP | 43 / 60 | 52 / 73 |
| Hi-Potion | item | 40 + 20% max HP -> 30 + 18% max HP | 86 / 71 | 104 / 87 |
| X-Potion | item | 80 + 30% max HP -> 40 + 22% max HP | 149 / 91 | 175 / 110 |
| Seraph Song (HP) | Bard | MA + 20 -> MA x 6 | 30 / 58 | 32 / 74 |
| Judgment Blade | Agrias | PA x (WP + 2) -> PA x (WP + 3) x 0.65 | 146 / 103 | 249 / 172 |
| Cleansing Strike | Agrias | PA x (WP + 3) -> PA x (WP + 4) x 0.65 | 158 / 110 | 264 / 182 |
| Hallowed Bolt | Agrias | PA x (WP + 4) -> PA x (WP + 5) x 0.65 | 170 / 118 | 280 / 192 |
| Divine Ruination | Agrias | PA x (WP + 5) -> PA x (WP + 6) x 0.65 | 182 / 126 | 295 / 202 |
| Crush / Duskblade / Shadowblade | Meliadoul | PA x WP -> PA x WP x 0.65 | 132 / 85 | 236 / 153 |
| Infernal Strike | Dark Knight | PA x WP x 0.8 -> PA x WP x 0.65 (formula 47) | 97 / 79 | 174 / 142 |
| Crushing Blow | Dark Knight | PA x (WP + 2) -> PA x (WP + 3) x 0.65 | 146 / 103 | 249 / 172 |
| Abyssal Blade (adjacent) | Dark Knight | PA x (WP + 3) -> PA x (WP + 3) x 0.65 | 158 / 103 | 264 / 172 |
| Unholy Sacrifice | Dark Knight | MA x (PA + 0.3 max HP / MA) -> same x 0.65 | 193 / 125 | 294 / 191 |
| Braver | Cloud | MA x 8 -> MA x 4 x 0.65 | 93 / 30 | 119 / 39 |
| Cross Slash | Cloud | MA x 12 -> MA x 6 x 0.65 | 140 / 45 | 179 / 58 |
| Meteorain | Cloud | MA x 20 -> MA x 8 x 0.65 | 233 / 61 | 298 / 77 |
| Omnislash | Cloud | MA x 30 -> MA x 9 x 0.65 | 349 / 68 | 447 / 87 |
| Cherry Blossom | Cloud | MA x 42 -> MA x 11 x 0.65 | 489 / 83 | 626 / 107 |
| Ice / Fire / Thunder Breath | Reis | MA x 12 -> MA x 5 x 0.65 | 170 / 46 | 218 / 59 |
| Holy Breath | Reis | MA x (MA + 20) / 2 -> MA x 10 x 0.65 | 242 / 92 | 346 / 118 |
| Celestial Void | Heaven/Nether user | MA x (MA + 8) / 2 -> MA x 4 x 0.65 | 106 / 29 | 159 / 37 |
| Heaven's Wrath | Heaven/Nether user | MA x (MA + 10) / 2 -> MA x 5 x 0.65 | 118 / 36 | 173 / 46 |
| Adamantine Blade | Heaven/Nether user | MA x (MA + 12) / 2 -> MA x 6 x 0.65 | 129 / 43 | 187 / 56 |
| Maelstrom | Heaven/Nether user | MA x (MA + 14) / 2 -> MA x 7 x 0.65 | 140 / 51 | 201 / 65 |
| Divinity | Heaven/Nether user | MA x (MA + 22) / 2 -> MA x 9 x 0.65 | 184 / 65 | 258 / 83 |
| Hell's Wrath | Heaven/Nether user | MA x 34 x inverse Faith -> same x 0.65 | 86 / 56 | 110 / 72 |
| Nether Blade | Heaven/Nether user | MA x 40 x inverse Faith -> same x 0.65 | 101 / 66 | 130 / 84 |
| Impiety | Heaven/Nether user | MA x 75 x inverse Faith -> same x 0.65 | 190 / 123 | 243 / 158 |
| Destroy | Construct | PA x 10 -> PA x 5 x 0.65 | 132 / 43 | 168 / 55 |
| Compress | Construct | PA x 12 -> PA x 6 x 0.65 | 158 / 51 | 202 / 66 |
| Pulverize | Construct | PA x 16 -> PA x 8 x 0.65 | 210 / 68 | 270 / 88 |
| Cat Scratch (average) | Monster | PA x 1..8 -> PA x 1..8 x 0.65 | 46 / 30 | 58 / 38 |
| Tail Sweep (average) | Monster | PA x 1..15 -> PA x 1..15 x 0.65 | 81 / 53 | 104 / 67 |
| Spin Punch / Bomblet / Heave | Monster | PA x (PA + Y) / 2 -> same x 0.65 | 56 / 37 | 90 / 59 |
| Tri-Flame | Hydra line | MA x (MA + 24) / 2 -> MA x 9 x 0.65 | 244 / 77 | 344 / 99 |
| Tri-Thunder | Hydra line | MA x (MA + 12) / 2 -> MA x 6 x 0.65 | 165 / 51 | 243 / 66 |

## Still open

- **Sanguine Sword:** the exe row says formula 60 (Chant's code). Check in the test what it really does.
- **Impiety:** 123 / 158 at Faith 35 vs 65 is the top of the Nether line. It's fine against high Faith, but it hits
  low-Faith targets much harder (inverse Faith). Watch it.
- **Traps:** the map traps (MapTrapFormationData) weren't read.
