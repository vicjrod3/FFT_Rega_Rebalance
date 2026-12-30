# N3: monster pass (2026-12-30)

## Built (Regabond 2026-12-30: M1, M2, M4 and M4b; untested)
- **M1, stats:** monster PA multipliers x1.335 and MA x1.092 of the pre-N3 values. Monster PA and MA now average
  about 110% of a human's at Lv10/30/50 (a human generic: raw 6, C 40, M 100). Growth and spawn rows are not changed.
- **M1, natural weapon:** a monster's bare-hand hit uses power 5.5 instead of the fist's 3 (WeaponHooks.FistXa,
  unit +6 bit 0x20). Human fists and the Monk keep 3.
- **M2, HP:** HP multipliers set so small monsters take about 6 player hits and big ones (Dryad .. Tiamat) about 8.5,
  averaged over Lv10/30/50.
- **M4b, physical specials:** these are a share of the monster's own attack (MonkArts.Percent49, through the game's
  boost step, so Attack Boost, zodiac, Protect, criticals and evasion still apply):
  - 1.3 attacks: Choco Pellets, Spin Punch, the Grenade's Bomblet, Feral Spin, Heave, Cat Scratch;
  - 1.5 attacks: Tail Sweep.
  - Cat Scratch and Tail Sweep moved from formula 55 (PA x 1..Y) to formula 49, so they no longer vary. Their
    descriptions lost "varies greatly" and the random-damage flag.
  - The Scaling line of all seven reads "PA and Brave".
- **M4, magic specials:** the monster-only MA skills use the natural power too: MA x 5.5 x 1.0, or x 1.5 for the
  signature ones. Y is set to 6 / 8 and DamageCore.MonsterSkill rescales the game's result to the exact 5.5 x
  multiple, after element, zodiac and Shell and before the core's x0.65.
  - 1.0: Bomblet (Bomb), Flame Attack, Spark, the four Animas, Featherbomb, Leaf Rain, Earthsplitter.
  - 1.5: Choco Meteor, Breathe Fire, Gigaflare, Ice / Fire / Thunder Breath, Tri-Flame, Tri-Thunder.
- **Not changed:**
  - Skills a player job also uses (Fira, Titan, Bahamut, Nether Ashura, Throw Stone, Pummel, Geomancy's Torrent /
    Wind Blast / Tanglevine, Bizen Osafune) work the same when a monster casts them.
  - The basic formula-1 skills (Choco Beak, Tackle, Claw, Tentacles, Chop, Talon Dive, Charge ...) are the monster's
    attack, so they follow M1 by themselves.
  - Percentage, fixed, drain, status and self-KO skills, elements, statuses, Speed and Move.
- **After the formula audit** (Regabond, 2026-12-30):
  - Tiamat's Dark Whisper moved from formula 94 (MA x (MA + Y) / 2, outside the core) to formula 78 under the
    monster rule, at 1.5.
  - Choco Cure and Life Nymph heal MA x 5.5 x 1.05, about 1.5-1.9 hits.
  - Magick Nymph restores a quarter of that as MP.
  - The rescale is DamageCore.MonsterHeal; these heals are not in the core, so there is no x0.65.
- **Tools:** tools/monster_n3.py (stats and skill data), tools/monster_n3_text.py (descriptions), tools/monster_pass.py
  (the model below).

### Final model (Lv10 / 30 / 50; one hit = a same-level Squire's HP / 6)
| Monster | HP Lv10/30/50 | player hits to kill | Attack | attacks to KO a Squire | strongest skill (hits, Lv30) |
|---|---|---|---|---|---|
| Chocobo | 148/236/323 | 5.4/6.1/6.5 | 23/36/47 | 7.1/6.3/6.4 | Choco Beak 0.95 hits |
| Black Chocobo | 145/236/327 | 5.3/6.1/6.6 | 26/40/53 | 6.3/5.7/5.6 | Choco Meteor 1.67 hits |
| Red Chocobo | 148/236/323 | 5.4/6.1/6.5 | 26/36/51 | 6.3/6.3/5.9 | Choco Meteor 1.67 hits |
| Goblin | 154/235/316 | 5.6/6.1/6.4 | 26/36/51 | 6.3/6.3/5.9 | Tackle 0.95 hits |
| Black Goblin | 148/236/323 | 5.4/6.1/6.5 | 26/40/53 | 6.3/5.7/5.6 | Spin Punch 1.35 hits |
| Gobbledygook | 152/234/317 | 5.5/6.1/6.4 | 26/40/51 | 6.3/5.7/5.9 | - |
| Bomb | 145/236/327 | 5.3/6.1/6.6 | 26/40/53 | 6.3/5.7/5.6 | Bite 1.05 hits |
| Grenade | 145/236/327 | 5.3/6.1/6.6 | 26/40/51 | 6.3/5.7/5.9 | Bomblet 1.35 hits |
| Exploder | 154/234/313 | 5.6/6.1/6.3 | 26/36/47 | 6.3/6.3/6.4 | Bomblet 1.22 hits |
| Red Panther | 145/236/327 | 5.3/6.1/6.6 | 26/36/47 | 6.3/6.3/6.4 | Cat Scratch 1.22 hits |
| Coeurl | 154/235/316 | 5.6/6.1/6.4 | 26/40/51 | 6.3/5.7/5.9 | Cat Scratch 1.35 hits |
| Vampire Cat | 154/234/313 | 5.6/6.1/6.3 | 26/36/51 | 6.3/6.3/5.9 | Cat Scratch 1.22 hits |
| Piscodaemon | 150/234/318 | 5.5/6.1/6.4 | 26/36/47 | 6.3/6.3/6.4 | Tentacles 0.95 hits |
| Squidraken | 154/235/316 | 5.6/6.1/6.4 | 26/36/51 | 6.3/6.3/5.9 | Tentacles 0.95 hits |
| Mindflayer | 150/234/318 | 5.5/6.1/6.4 | 26/40/51 | 6.3/5.7/5.9 | Tentacles 1.05 hits |
| Skeleton | 154/235/316 | 5.6/6.1/6.4 | 26/40/51 | 6.3/5.7/5.9 | Chop 1.05 hits |
| Bonesnatch | 145/236/327 | 5.3/6.1/6.6 | 26/40/51 | 6.3/5.7/5.9 | Water Anima 1.11 hits |
| Skeletal Fiend | 150/236/322 | 5.5/6.1/6.5 | 23/36/47 | 7.1/6.3/6.4 | Ice Anima 1.02 hits |
| Ghoul | 145/236/327 | 5.3/6.1/6.6 | 26/40/51 | 6.3/5.7/5.9 | Ectoplasm 1.05 hits |
| Ghast | 145/236/327 | 5.3/6.1/6.6 | 26/40/53 | 6.3/5.7/5.6 | Ectoplasm 1.05 hits |
| Revenant | 150/234/318 | 5.5/6.1/6.4 | 23/36/47 | 7.1/6.3/6.4 | Ectoplasm 0.95 hits |
| Floating Eye | 145/236/327 | 5.3/6.1/6.6 | 26/36/51 | 6.3/6.3/5.9 | Wing Buffet 0.95 hits |
| Ahriman | 143/236/329 | 5.2/6.1/6.6 | 26/40/53 | 6.3/5.7/5.6 | Wing Buffet 1.05 hits |
| Plague Horror | 145/236/327 | 5.3/6.1/6.6 | 26/36/47 | 6.3/6.3/6.4 | Wing Buffet 0.95 hits |
| Jura Aevis | 145/236/327 | 5.3/6.1/6.6 | 26/36/51 | 6.3/6.3/5.9 | Torrent 1.21 hits |
| Steelhawk | 145/236/327 | 5.3/6.1/6.6 | 26/36/51 | 6.3/6.3/5.9 | Talon Dive 0.95 hits |
| Cockatrice | 150/236/322 | 5.5/6.1/6.5 | 26/36/51 | 6.3/6.3/5.9 | Featherbomb 1.02 hits |
| Pig | 142/237/332 | 5.2/6.2/6.7 | 23/36/47 | 7.1/6.3/6.4 | Reckless Charge 0.95 hits |
| Swine | 148/236/323 | 5.4/6.1/6.5 | 23/36/47 | 7.1/6.3/6.4 | Reckless Charge 0.95 hits |
| Wild Boar | 148/236/323 | 5.4/6.1/6.5 | 26/40/53 | 6.3/5.7/5.6 | Reckless Charge 1.05 hits |
| Dryad | 226/328/431 | 8.2/8.5/8.7 | 26/40/53 | 6.3/5.7/5.6 | Tanglevine 1.32 hits |
| Treant | 222/331/439 | 8.1/8.6/8.8 | 26/36/47 | 6.3/6.3/6.4 | Leaf Rain 1.02 hits |
| Elder Treant | 231/329/428 | 8.4/8.5/8.6 | 23/36/47 | 7.1/6.3/6.4 | Leaf Rain 1.11 hits |
| Wisenkin | 225/330/436 | 8.2/8.6/8.8 | 23/36/47 | 7.1/6.3/6.4 | Pickaxe 0.95 hits |
| Minotaur | 233/329/424 | 8.5/8.5/8.5 | 23/36/47 | 7.1/6.3/6.4 | Breathe Fire 1.67 hits |
| Sekhret | 233/329/424 | 8.5/8.5/8.5 | 23/36/51 | 7.1/6.3/5.9 | Breathe Fire 1.67 hits |
| Malboro | 229/329/429 | 8.3/8.5/8.6 | 26/36/51 | 6.3/6.3/5.9 | Pummel 1.42 hits |
| Ochu | 224/330/437 | 8.1/8.6/8.8 | 23/36/47 | 7.1/6.3/6.4 | Tentacles 0.95 hits |
| Greater Malboro | 233/329/424 | 8.5/8.5/8.5 | 23/36/47 | 7.1/6.3/6.4 | Tentacles 0.95 hits |
| Behemoth | 227/329/430 | 8.3/8.5/8.7 | 23/36/47 | 7.1/6.3/6.4 | Gigaflare 1.67 hits |
| Behemoth King | 231/329/428 | 8.4/8.5/8.6 | 23/36/47 | 7.1/6.3/6.4 | Heave 1.22 hits |
| Dark Behemoth | 233/329/424 | 8.5/8.5/8.5 | 23/36/47 | 7.1/6.3/6.4 | Heave 1.22 hits |
| Dragon | 224/330/437 | 8.1/8.6/8.8 | 23/36/47 | 7.1/6.3/6.4 | Tail Sweep 1.42 hits |
| Blue Dragon | 224/330/437 | 8.1/8.6/8.8 | 23/36/47 | 7.1/6.3/6.4 | Ice Breath 1.67 hits |
| Red Dragon | 229/329/429 | 8.3/8.5/8.6 | 23/36/47 | 7.1/6.3/6.4 | Fire Breath 1.67 hits |
| Hydra | 213/332/451 | 7.7/8.6/9.1 | 23/36/47 | 7.1/6.3/6.4 | Tri-Attack 0.95 hits |
| Greater Hydra | 221/331/442 | 8.0/8.6/8.9 | 23/36/47 | 7.1/6.3/6.4 | Bahamut 1.96 hits |
| Tiamat | 225/330/436 | 8.2/8.6/8.8 | 23/36/47 | 7.1/6.3/6.4 | Tri-Thunder 1.67 hits |

- **The 105-120% band:** after Regabond's follow-up, every family's PA and MA sits within 105-120% of a same-level
  human's (whole-number rounding leaves 1.06-1.22).
  - **Intended exception (Regabond):** the Pig line keeps its feel. Its PA is left out of the band (x1.335 only):
    - Pig PA 93: about 8.5-8.9 attacks to KO a Squire.
    - Swine PA 107: about 7.
    - Wild Boar PA 152: about 4.9.
  - Every other monster's attack takes about 5.5-7 hits.
  - Shared skills now land as they would from a human caster with that MA.
- **Bahamut on the Greater Hydra is still about 2 hits.** Its MA is already in the band; that is Bahamut's own power
  (Y 27), the same a human summoner of that MA gets. Tri-Thunder on Tiamat came down to 1.67 hits (Tiamat's MA x131 ->
  x112).
- **Next test:** log a few monster hits. If play runs about 30% above the model, as in play-test 1, lower the
  natural power to about 4.5 (one constant, WeaponHooks.MonsterFistPower10).

---
## The analysis before the build (kept for reference)


Regabond: check every monster family's stats and skills against the new pacing (a monster's normal attack about 6 hits
on a same-level geared human, its skills at set multiples like the human ones, its HP about 6 player hits).

**Sources** (all read-only)
- The game exe: job table, monster skillsets, action records, spawn start rows. The layouts come from skeewirt's
  fft-tic-reference (CC BY 4.0).
- Our tables: JobData, MonsterJobCommandData, SpawnData, and the action / ability / job nxd.

**Tool:** `tools/monster_pass.py` writes `balance/monster_pass.csv` and `.json`. Monster rows were added to
`tools/formula_curves.py`, so the dashboard (balance/formula_curves.html) shows them.

**Model** (the same as formula_curves)
- Stats: stat = the game's growth rule with each job's own C and M%.
- Monster spawn raw values: HP 121.5 (our 120 + 0..3), PA and MA 5.5, Speed 5. Brave 60, Faith 60.
- Target: a same-level Squire with clothes and a hat. HP 165 / 231 / 298 at Lv10 / 30 / 50.
- **One hit** = the target's HP / 6: 27.5 / 38.5 / 49.7.
- Monster Attack goes through the damage core's bare-hand rule: PA x (Brave + 130) / 200 x 3 x 0.65.

## What the numbers say

**1. Monster attacks are far too weak: 13-22 attacks to KO a Squire (target 6).**
- At Lv30 a monster Attack does 11-18, against a Squire hit of 29 and a Knight hit of 50.
- Why:
  - In 2.4.x the monster PA multipliers were cut (x0.7, then x0.85 per family; vanilla 85-200%, now 75-114%). At that
    time monster attacks were PA x PA (quadratic), and the cut was sized for that.
  - The damage core then made bare hands linear (PA x 3 at Brave 60, the fist rule). The two together leave monsters
    at about 0.4 of a hit.
- The play-test model ran about 30% low before (play-test 1). Even with that, it's 10+ hits.
- **The next test should log a few monster hits to confirm** (the battle log shows each hit).

**2. Monster HP is high: 7-10 player hits for small monsters, 10-12.7 for big ones (target about 6).**
- Monster base HP went 35 -> 120 with slower growth (2.10), and the big families' HP multipliers went up (Minotaur 234,
  Sekhret 229, Dark Behemoth 229).

**3. Skills follow the weak stats.** Most monster skills are 0.3-0.9 of a hit:
- the Animas, Leaf Rain, Featherbomb, Spark and Bomblet;
- Cat Scratch and Spin Punch.
- The exceptions:

| Skill | Hits | Note |
|---|---|---|
| Grenade's Fira | 2.6 | a bug, fixed below (M3) |
| Behemoth's Gigaflare | 2.0 | |
| Greater Hydra's Bahamut | 1.8 | |
| Tiamat's Tri-Flame | 1.8 | |
| The dragons' breaths | 1.5 | |

- Together with weak attacks, monster fights are long and not dangerous: the opposite of the 2.4+ goal.

**4. Speed:** 6-9 at Lv30, against 7-8 for humans. Fine, no change.

## Per monster (Lv10 / 30 / 50)

| Monster | HP | Player hits to kill | Attack | Attacks to KO a Squire | Strongest skill at Lv30 |
|---|---|---|---|---|---|
| Chocobo | 185/293/402 | 6.7/7.6/8.1 | 9/15/20 | 17.8/15.6/14.6 | Choco Beak 1.0x Attack |
| Black Chocobo | 174/282/391 | 6.3/7.3/7.9 | 11/17/22 | 14.8/13.9/13.4 | Choco Meteor 1.87x |
| Red Chocobo | 198/314/431 | 7.2/8.2/8.7 | 11/15/20 | 14.8/15.6/14.6 | Choco Meteor 1.93x |
| Goblin | 216/330/444 | 7.9/8.6/8.9 | 11/15/20 | 14.8/15.6/14.6 | Tackle 1.0x |
| Black Goblin | 198/314/431 | 7.2/8.2/8.7 | 11/17/22 | 14.8/13.9/13.4 | Spin Punch 1.58x |
| Gobbledygook | 229/353/477 | 8.3/9.2/9.6 | 11/17/20 | 14.8/13.9/14.6 | (Goblin Punch, by HP lost) |
| Bomb | 170/277/384 | 6.2/7.2/7.7 | 11/17/22 | 14.8/13.9/13.4 | Bomblet 1.4x |
| Grenade | 180/293/406 | 6.5/7.6/8.2 | 11/17/20 | 14.8/13.9/14.6 | Fira 5.95x (before M3) |
| Exploder | 241/365/489 | 8.8/9.5/9.8 | 11/15/20 | 14.8/15.6/14.6 | Bomblet 1.4x |
| Red Panther | 180/293/406 | 6.5/7.6/8.2 | 9/15/18 | 17.8/15.6/16.1 | Cat Scratch 1.58x |
| Coeurl | 227/347/467 | 8.3/9.0/9.4 | 11/17/20 | 14.8/13.9/14.6 | Cat Scratch 1.58x |
| Vampire Cat | 246/372/499 | 8.9/9.7/10.0 | 11/15/20 | 14.8/15.6/14.6 | Cat Scratch 1.58x |
| Piscodaemon | 202/315/427 | 7.3/8.2/8.6 | 11/15/20 | 14.8/15.6/14.6 | Tentacles 1.0x |
| Squidraken | 227/347/467 | 8.3/9.0/9.4 | 11/15/20 | 14.8/15.6/14.6 | Tentacles 1.0x |
| Mindflayer | 215/335/454 | 7.8/8.7/9.1 | 11/17/20 | 14.8/13.9/14.6 | Tentacles 1.0x |
| Skeleton | 216/330/444 | 7.9/8.6/8.9 | 11/17/20 | 14.8/13.9/14.6 | Chop 1.0x |
| Bonesnatch | 185/302/418 | 6.7/7.8/8.4 | 11/17/20 | 14.8/13.9/14.6 | Chop 1.0x |
| Skeletal Fiend | 219/344/469 | 8.0/8.9/9.4 | 9/15/20 | 17.8/15.6/14.6 | Wind Anima 1.18x |
| Ghoul | 174/282/391 | 6.3/7.3/7.9 | 11/17/20 | 14.8/13.9/14.6 | Ectoplasm 1.0x |
| Ghast | 185/302/418 | 6.7/7.8/8.4 | 11/17/22 | 14.8/13.9/13.4 | Ectoplasm 1.0x |
| Revenant | 215/335/454 | 7.8/8.7/9.1 | 9/15/20 | 17.8/15.6/14.6 | Ectoplasm 1.0x |
| Floating Eye | 180/293/406 | 6.5/7.6/8.2 | 11/15/20 | 14.8/15.6/14.6 | Wing Buffet 1.0x |
| Ahriman | 178/292/407 | 6.5/7.6/8.2 | 11/17/22 | 14.8/13.9/13.4 | Nether Ashura 1.82x |
| Plague Horror | 192/313/433 | 7.0/8.1/8.7 | 11/15/20 | 14.8/15.6/14.6 | Wing Buffet 1.0x |
| Jura Aevis | 174/282/391 | 6.3/7.3/7.9 | 11/15/20 | 14.8/15.6/14.6 | Torrent 2.28x |
| Steelhawk | 185/302/418 | 6.7/7.8/8.4 | 11/15/20 | 14.8/15.6/14.6 | Talon Dive 1.0x |
| Cockatrice | 219/344/469 | 8.0/8.9/9.4 | 11/15/20 | 14.8/15.6/14.6 | Talon Dive 1.0x |
| Pig | 164/274/384 | 6.0/7.1/7.7 | 7/11/15 | 22.3/20.8/20.1 | Reckless Charge 1.0x |
| Swine | 190/301/413 | 6.9/7.8/8.3 | 9/13/17 | 17.8/17.8/17.9 | Reckless Charge 1.0x |
| Wild Boar | 198/314/431 | 7.2/8.2/8.7 | 13/18/24 | 12.7/12.5/12.4 | Reckless Charge 1.0x |
| Dryad | 268/391/513 | 9.7/10.2/10.3 | 13/17/22 | 12.7/13.9/13.4 | Tanglevine 2.53x |
| Treant | 250/372/495 | 9.1/9.7/10.0 | 11/15/20 | 14.8/15.6/14.6 | Leaf Rain 1.32x |
| Elder Treant | 312/445/578 | 11.3/11.6/11.6 | 9/15/18 | 17.8/15.6/16.1 | Leaf Rain 1.45x |
| Wisenkin | 284/416/548 | 10.3/10.8/11.0 | 9/15/18 | 17.8/15.6/16.1 | Pickaxe 1.0x |
| Minotaur | 348/490/632 | 12.7/12.7/12.7 | 9/15/20 | 17.8/15.6/14.6 | Titan 2.63x |
| Sekhret | 340/479/619 | 12.4/12.4/12.5 | 9/15/20 | 17.8/15.6/14.6 | Breathe Fire 1.93x |
| Malboro | 282/405/528 | 10.3/10.5/10.6 | 11/15/20 | 14.8/15.6/14.6 | Pummel 1.5x |
| Ochu | 262/388/513 | 9.5/10.1/10.3 | 9/15/18 | 17.8/15.6/16.1 | Tentacles 1.0x |
| Greater Malboro | 322/454/586 | 11.7/11.8/11.8 | 9/13/18 | 17.8/17.8/16.1 | Tentacles 1.0x |
| Behemoth | 294/425/556 | 10.7/11.0/11.2 | 9/13/18 | 17.8/17.8/16.1 | Gigaflare 6.07x |
| Behemoth King | 324/462/600 | 11.8/12.0/12.1 | 9/13/18 | 17.8/17.8/16.1 | Heave 1.58x |
| Dark Behemoth | 340/479/619 | 12.4/12.4/12.5 | 9/13/18 | 17.8/17.8/16.1 | Heave 1.58x |
| Dragon | 275/406/537 | 10.0/10.5/10.8 | 9/15/20 | 17.8/15.6/14.6 | Tail Sweep 2.81x |
| Blue Dragon | 275/406/537 | 10.0/10.5/10.8 | 9/15/18 | 17.8/15.6/16.1 | Ice Breath 3.86x |
| Red Dragon | 303/435/567 | 11.0/11.3/11.4 | 9/15/18 | 17.8/15.6/16.1 | Fire Breath 3.86x |
| Hydra | 243/378/513 | 8.8/9.8/10.3 | 9/13/17 | 17.8/17.8/17.9 | (Tri-Breath, % of HP) |
| Greater Hydra | 279/418/558 | 10.1/10.9/11.2 | 9/13/17 | 17.8/17.8/17.9 | Bahamut 5.28x |
| Tiamat | 296/434/572 | 10.8/11.3/11.5 | 9/15/18 | 17.8/15.6/16.1 | Tri-Flame 4.74x |

## Proposals (for Regabond; only M3 is applied)

**M1. Monster natural attack: fist power 3 -> 7.5 for monsters (recommended).**
- How: one line in WeaponHooks.CoreXa. When the attacker is a monster (unit byte +6 bit 0x20), the bare-hand power
  is 7.5 instead of 3.
- Effect:
  - Monster Attack becomes 23-32 / 32-46 / 42-60 at Lv10 / 30 / 50: **5.5-7 attacks to KO a Squire**, close to the
    target for every family.
  - Their formula-1 skills follow it (Choco Beak, Tackle, Claw, Talon Dive, Tentacles, Charge ...).
  - Humans' fists and the Monk are untouched.
- Why not raise PA instead: the PA x (PA + Y) skills (Spin Punch, Heave, Bomblet, Choco Pellets) would grow
  quadratically.
- Option **M1b**: big monsters (behemoths, dragons, Minotaur line, malboros) 8.5, so they hit a bit harder than
  goblins (about 5 attacks).

**M2. Monster HP toward the 6-hit rule: small monsters 6.5 hits, big ones 8.**
- How: HP multipliers only, so growth curves keep their shape (Lv30 shown).

| Monster | HP x | Hits now -> after |
|---|---|---|
| Chocobo | 112 -> 96 | 7.6 -> 6.5 |
| Black Chocobo | 103 -> 92 | 7.3 -> 6.5 |
| Red Chocobo | 120 -> 95 | 8.2 -> 6.5 |
| Goblin | 136 -> 103 | 8.6 -> 6.5 |
| Black Goblin | 120 -> 95 | 8.2 -> 6.5 |
| Gobbledygook | 143 -> 101 | 9.2 -> 6.5 |
| Bomb | 101 -> 91 | 7.2 -> 6.5 |
| Grenade | 107 -> 92 | 7.6 -> 6.5 |
| Exploder | 153 -> 105 | 9.5 -> 6.5 |
| Red Panther | 107 -> 92 | 7.6 -> 6.5 |
| Coeurl | 143 -> 103 | 9.0 -> 6.5 |
| Vampire Cat | 156 -> 105 | 9.7 -> 6.5 |
| Piscodaemon | 125 -> 99 | 8.2 -> 6.5 |
| Squidraken | 143 -> 103 | 9.0 -> 6.5 |
| Mindflayer | 133 -> 99 | 8.7 -> 6.5 |
| Skeleton | 136 -> 103 | 8.6 -> 6.5 |
| Bonesnatch | 110 -> 92 | 7.8 -> 6.5 |
| Skeletal Fiend | 134 -> 98 | 8.9 -> 6.5 |
| Ghoul | 103 -> 92 | 7.3 -> 6.5 |
| Ghast | 110 -> 92 | 7.8 -> 6.5 |
| Revenant | 133 -> 99 | 8.7 -> 6.5 |
| Floating Eye | 107 -> 92 | 7.6 -> 6.5 |
| Ahriman | 104 -> 89 | 7.6 -> 6.5 |
| Plague Horror | 114 -> 91 | 8.1 -> 6.5 |
| Jura Aevis | 103 -> 92 | 7.3 -> 6.5 |
| Steelhawk | 110 -> 92 | 7.8 -> 6.5 |
| Cockatrice | 134 -> 98 | 8.9 -> 6.5 |
| Pig | 95 -> 87 | 7.1 -> 6.5 |
| Swine | 115 -> 96 | 7.8 -> 6.5 |
| Wild Boar | 120 -> 95 | 8.2 -> 6.5 |
| Dryad | 176 -> 138 | 10.2 -> 8.0 |
| Treant | 161 -> 133 | 9.7 -> 8.0 |
| Elder Treant | 208 -> 143 | 11.6 -> 8.0 |
| Wisenkin | 185 -> 137 | 10.8 -> 8.0 |
| Minotaur | 234 -> 147 | 12.7 -> 8.0 |
| Sekhret | 229 -> 148 | 12.4 -> 8.0 |
| Malboro | 187 -> 142 | 10.5 -> 8.0 |
| Ochu | 170 -> 135 | 10.1 -> 8.0 |
| Greater Malboro | 217 -> 147 | 11.8 -> 8.0 |
| Behemoth | 194 -> 141 | 11.0 -> 8.0 |
| Behemoth King | 216 -> 144 | 12.0 -> 8.0 |
| Dark Behemoth | 229 -> 148 | 12.4 -> 8.0 |
| Dragon | 178 -> 136 | 10.5 -> 8.0 |
| Blue Dragon | 178 -> 136 | 10.5 -> 8.0 |
| Red Dragon | 201 -> 142 | 11.3 -> 8.0 |
| Hydra | 150 -> 122 | 9.8 -> 8.0 |
| Greater Hydra | 178 -> 131 | 10.9 -> 8.0 |
| Tiamat | 193 -> 137 | 11.3 -> 8.0 |

- Play-test 1 asked for early monsters to be about 10% tougher. That's already covered: at Lv10 every monster is at
  6.0-12.7 hits.

**M3. Grenade MA growth: applied (a clear bug).**
- Every monster's MA growth C was raised from the game's 7 to 25-37, except the Grenade's.
- So its MA was 23 at Lv30 (others about 10), and its Fira did 2.6 hits.
- Now C = 37, like the Bomb: Fira is about 1 hit.

**M4. Monster skill powers to set multiples (only if M1 goes in; without M1 they'd outdamage the Attack).**
- Targets in hits:
  - a normal attack 1.0;
  - a physical special 1.3;
  - a ranged or area MA skill 1.0;
  - signature breaths and big spells 1.5.
- Values are at Lv30, with each user's stats.
- **Not changed:** skills a player job shares (Fira, Titan, Bahamut, Nether Ashura, Throw Stone, Pummel), and the
  percentage, fixed and status skills.

| Skill | Users | Now | Hits now | Proposed |
|---|---|---|---|---|
| Choco Pellets | Black / Red Chocobo | PA x (PA + 0) / 2 | 0.68 | Y 8 |
| Spin Punch | Black Goblin | PA x (PA + 0) / 2 | 0.68 | Y 8 |
| Feral Spin | Minotaur | PA x (PA + 1) / 2 | 0.61 | Y 11 |
| Heave | the behemoths | PA x (PA + 2) / 2 | 0.53 | Y 15 |
| Cat Scratch | the cats | PA x 1..8 | 0.61 | 1..18 |
| Tail Sweep | Dragon | PA x 1..15 | 1.08 | 1..21 |
| Choco Meteor | Black / Red Chocobo | MA x 4 | 0.81 | 7 |
| Bomblet (MA) | Bomb | MA x 4 | 0.61 | 7 |
| Flame Attack | Bomb | MA x 3 | 0.46 | 7 |
| Spark | Exploder | MA x 2 | 0.30 | 7 |
| Thunder / Water Anima | Skeleton line | MA x 2 | 0.34 | 6 |
| Ice Anima | Skeleton line | MA x 2 | 0.41 | 5 |
| Wind Anima | Skeletal Fiend | MA x 3 | 0.46 | 7 |
| Featherbomb | birds | MA x 2 | 0.27 | 7 |
| Leaf Rain | trees | MA x 3 | 0.56 | 5 |
| Earthsplitter | Sekhret | MA x 3 | 0.56 | 5 |
| Breathe Fire | Minotaur line | MA x 4 | 0.74 | 8 |
| Gigaflare | Behemoth | MA x 11 | 2.04 | 8 |
| Tri-Thunder | hydras | MA x 6 | 1.01 | 9 |
| Ice / Thunder / Fire Breath, Tri-Flame | dragons, hydras | MA x 8-9 | 1.5 | keep |
| Torrent, Wind Blast, Tanglevine | birds, Dryad | Geomancy rule | 0.9-1.1 | keep |

- The PA x (PA + Y) skills grow with PA squared, so a Y set at Lv30 is a bit high at Lv50. A cleaner fix is to move
  them onto the monster Attack (a MonkArts-style hook: x1.3 of the monster's own hit). **Option M4b.**

**M5. Leave alone:** Speed and Move (Pig line Move 4 is ours), elements, the Self-Destruct / Goblin Punch / drain /
percentage skills.

## Open
- Which of M1 (or M1b), M2, M4 (or M4b) to build.
- The test should log real monster hits first. If play is about 30% above the model as before, M1 can be 6
  instead of 7.5.
