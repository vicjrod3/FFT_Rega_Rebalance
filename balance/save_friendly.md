# Save-friendly variant: analysis (2026-12-20)

**Question:** can Regabond keep its ratios and combat scaling when added to an existing save?

Model: `tools/save_friendly_model.py`. It uses the real JobData (vanilla and Regabond) and FFT's stat formula, and
compares hits-to-kill for a Knight with a typical sword. Nothing in the mod has been changed.

## What a save keeps and what updates live

| Stored in the save (doesn't change with the mod) | Read live from the mod's tables (applies to old saves at once) |
|---|---|
| Each unit's raw stats: base stats from when it was created, plus every past level-up's growth | Job multipliers (HP/MP/PA/MA/Speed), evasion, Move/Jump, innates |
| Level, EXP, Brave, Faith | Weapon/armor/accessory stats, item prices, shop lists |
| Learned abilities, JP banked; JP already spent stays spent (new costs apply to future purchases) | Ability JP costs (future learning), spell power/MP/range, status durations |
| Unlocked job levels (new unlock requirements apply to future unlocks) | Difficulty table, monster stats and skills for monsters created from now on |
| Party monsters' raw stats | Enemies: created fresh every battle, so they always follow the mod |

The problem in one line: enemies follow Regabond's low bases and slow growth, but an old party keeps vanilla raw stats.

## Current 2.4.1 on an old save

An old male Knight vs one made fresh in a new game:

| Level | Fresh unit, hits to kill an enemy Knight | Old male unit | Old female unit |
|---|---|---|---|
| 10 | 2.9 | 2.0 | 2.9 |
| 25 | 2.8 | 1.8 | 2.4 |
| 45 | 2.1 | 1.6 | 1.9 |

- **Physical:** old male units hit about **35–50% harder** than intended.
- **Magic:** worse. An old Black Mage's MA is 5–9 (male) and 7–11 (female) vs 4–6 for a fresh one, about **+50–80%**.
- **HP:** within about 5%.

## Save-friendly variant (modelled)

- Spawn stats go back to vanilla: male 30/14/5/4, female 28/15/4/5.
- Every job's multipliers are scaled by Regabond base ÷ the average vanilla base: **PA ×0.889, MA ×0.667, HP ×1.034,
  MP ×1.103**. They are rounded, and none comes near the 255 cap because they mostly go down.

| Level | Fresh male | Fresh female | Old male | Old female |
|---|---|---|---|---|
| 10 | 3.0 | 3.7 | 2.5 | 3.7 |
| 25 | 2.4 | 3.4 | 2.1 | 2.8 |
| 45 | 2.0 | 2.5 | 1.8 | 2.2 |

Hits for a Knight to kill an enemy Knight; the 2.4.1 target is 2.9 / 2.8 / 2.1.

- **Old saves:** the physical gap shrinks from 35–50% to about 10–20%, and old Black Mages' MA matches fresh ones (6/7
  at Lv45 vs 6).
- **Lost: equal genders.** Multipliers are per job, not per gender, so vanilla's gender split comes back. Female
  physical damage is about 25–30% lower than male; female MA is about 25% higher.
- **Left over:** old units' past vanilla growth can't be undone without editing the save. That's the remaining
  10–20% for old male physical attackers.
- **Unverified:** the table's notes say spawned PA/MA are "base − 1". If that's right, the true ratios are a bit
  larger (PA ×0.75–1.0, MA ×0.5–0.67). That needs one in-game check of a fresh recruit's PA/MA.

## HP scale on existing saves

HP scale currently raises spawn HP, so old party members don't get it. For humans it could raise job HP multipliers
instead, which applies to everyone immediately:

| Setting | Human job rows over the 255 cap |
|---|---|
| x1.3 | 1 (row 40) |
| x1.5 | 5 (rows 27, 40, 164, 165, 167) |
| x2.0 | 31 |

- The highest human multiplier is 200.
- x1.3 and x1.5 work with those few rows clamped at 255. x2.0 doesn't.
- Monsters keep the spawn-HP approach (several are at 170–190). Enemies are created fresh anyway, so it doesn't matter
  for them.

## Recommendation

1. **HP scale for humans → job HP multipliers** for x1.3 and x1.5 (clamp at 255; x2.0 stays spawn-based). Cheap, and
   old saves get it at once.
2. **Add a "Stat base" option:**
   - **Regabond:** equal genders, exact design; best for new games. Keep it as the default.
   - **Save-friendly:** vanilla spawn stats plus rescaled multipliers.

   It's one table pair (SpawnData plus JobData multipliers) and fits the existing option system.
3. **Tell players** in the README: for an existing save, pick Save-friendly. Old units stay somewhat stronger (about
   10–20% physical), and genders differ as in vanilla.
4. **Before building:** check the "base − 1" note in-game (one fresh recruit's PA/MA), so the scale factors are exact.
