# Formula curves: assumptions (2026-12-30, corrected model)

`balance/formula_curves.csv` is written by `tools/formula_curves.py`. It has one row per ability and level (1, 5, 10 ..
95, 99). "Old" is the mod before the 2026-12-30 formula pass; "new" is after it. These are model numbers, not
measured: check them against the battle log.

**Correction (2026-12-30).** The first version had two wrong assumptions:
- weapon power grew with level, as WP 4 + 0.2 × level;
- armour added 1.1 HP per level.

In the mod both are flat. With the error, a normal attack looked like it fell from 6 hits to 1.7 at high levels. It
doesn't: hits to KO stay flat from Lv1 to Lv99.

## Stats

- **Growth:** the game's rule, raw += raw // (C + level) at each level-up. A stat is raw × multiplier% >> 14, as a
  whole number.
- **PA and MA:** base 6, growth C 40.
- **HP:** base 65, growth C 30. Those are the spawn bases and growths from our tables.
- **Job multipliers:** our JobData over the game's own values. Uniques and monsters are estimates.

| User | PA % | MA % |
|---|---|---|
| Squire | 90 | 80 |
| Knight | 115 | 75 |
| Monk | 130 | 80 |
| Samurai | 110 | 90 |
| Geomancer | 85 | 85 |
| Black Mage | 70 | 125 |
| White Mage | 80 | 120 |
| Summoner | 80 | 120 |
| Bard | 95 | 95 |
| Dragoon | 120 | 75 |
| Agrias (estimate) | 120 | 110 |
| Meliadoul (estimate) | 130 | 100 |
| Dark Knight (estimate; HP 186) | 120 | 100 |
| Cloud (estimate) | 115 | 115 |
| Reis (estimate) | 140 | 140 |
| Heaven / Nether users (estimate) | 110 | 110 |
| Constructs (estimate) | 130 | 80 |
| Other monsters (estimate) | 100 | 100 |
| The Hydra line (estimate) | 100 | 130 |

- **Weapons, flat by family as in our tables:**
  - sword 5, knight sword 7 (8 until 2026-12-30), spear 5, fell sword 5;
  - the Squire holds a sword;
  - the Knight, Agrias and Meliadoul hold knight swords;
  - the Dark Knight holds a fell sword;
  - the Dragoon holds a spear.
- **Knight swords and fists:** use PA × (Brave + 130) / 200, which is × 1 at Brave 70.
- **Fists:** PA × 4.5.
- **Target:** a same-level Squire (HP 158%) with Clothing 23 and a hat 10. That's 231 HP at Lv30 and 298 at Lv50.
- **Brave and Faith:** Brave 70; Faith 65 on both sides, a factor of 0.42.
- **The core:** × 0.65. The 90–110% spread averages out to 1.

## Columns

- **old_hits / new_hits:**
  - Damage: hits to KO the target, which is target HP / damage.
  - Heals: hits undone, which is heal / (target HP / 6).
- **normal_attack and ratio_vs_attack:** a same-level Squire's sword attack, PA × 5 × 0.65, and the ability's number
  over it.
- **Random abilities:** where an ability rolls a random number of hits, its average is used.
- **Heaven's and Nether lines:** one strike. A unit takes 1.1 strikes on average.
