# Formula curves: assumptions (2026-12-30)

`balance/formula_curves.csv` is written by `tools/formula_curves.py`. It has one row per ability and level (1, 5, 10 ..
95, 99). "Old" is the mod before the 2026-12-30 formula pass; "new" is after it. These are model numbers, not
measured: check them against the battle log.

## Stats

- **Raw PA and MA before the job multiplier:** 6 + 0.142 × (level − 1), which is 10 at Lv30 and 13 at Lv50. This is
  the mod's base 6 with growth C = 40.
- **Raw HP:** 65 + 2.07 × (level − 1).
- **Target HP, a same-level Squire:** raw HP × 1.58 plus armour of 1.1 × level. That's about 231 at Lv30 and 298 at
  Lv50.
- **Weapon WP for the level:** 4 + 0.2 × level, which is 10 at Lv30 and 14 at Lv50.
- **Brave and Faith:** Brave 70; Faith 65 for both caster and target. That gives a Faith factor of 0.42.
- **The core:** ×0.65. The 90–110% spread averages out to 1.
- **A punch:** XA = PA × (Brave + 130) × 3/400, × 1.5 for Brawler; YA = 2.

### Job multipliers

PA / MA for each user:

| User | PA | MA |
|---|---|---|
| Squire | 1.0 | 1.0 |
| Knight | 1.15 | 0.75 |
| Monk | 1.3 | 1.0 |
| Samurai | 1.1 | 0.9 |
| Geomancer | 0.85 | 0.85 |
| Black Mage | 0.7 | 1.25 |
| White Mage | 0.8 | 1.2 |
| Summoner | 0.8 | 1.2 |
| Bard | 0.95 | 0.95 |
| Dragoon | 1.2 | 0.75 |
| Agrias | 1.2 | 1.1 |
| Meliadoul | 1.3 | 1.0 |
| Dark Knight (HP ×1.86) | 1.2 | 1.0 |
| Cloud | 1.15 | 1.15 |
| Reis | 1.4 | 1.4 |
| Heaven / Nether users | 1.1 | 1.1 |
| Constructs | 1.3 | 0.8 |
| Other monsters | 1.0 | 1.0 |
| The Hydra line | 1.0 | 1.3 |

Where a job's real multiplier isn't in our tables (Samurai MA, Dragoon PA, the uniques), these are estimates.

## Columns

- **old_hits / new_hits:**
  - Damage: hits to KO the target, which is target HP / damage.
  - Heals: hits undone, which is heal / (target HP / 6).
- **ratio_vs_attack:** the number / a same-level Squire's sword attack (PA × WP × 0.65).
- **Kind:** damage or heal.
- **Random abilities:** where an ability rolls a random number of hits, its average is used.
