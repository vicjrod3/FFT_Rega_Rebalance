# Playtest 1: Siedge Weald, about Lv11 (2026-12-20)

> **Correction (same day):** the first two proposals below left out armor HP. With on-level helmet and armor, humans
> already have about 6–9 hits' worth of HP. **Raising human HP (base 50, or job HP ×1.6) is withdrawn.** The current
> recommendation is in [With gear](#with-gear-current-recommendation) at the end.

## What Regabond saw

- Mediator with Knightslayer: exactly **12** damage per hit on a Skeleton.
- Bomb and Skeletons: **30–40** per hit on the party. Too hard.
- **Target:** player normal attacks average **15–18**, so about **6 attacks** kill an enemy. Monster hits should come down to
  match.

Model: `tools/playtest_model.py`. It uses the real JobData and FFT's growth formula, Brave 70, and typical shop weapons
per stage. It reproduces the 12 exactly: Lv11 Mediator PA 3 × WP 4.

## Why it happens

1. **Monster hits:** monsters weren't scaled down with the rest of 2.4.
   - Their attack is the unarmed formula, PA × (PA × Brave/100). Damage grows with PA².
   - Monster spawn PA is still vanilla (5), with job PA multipliers of 110–120.
   - Lv11 Bomb: PA 7–8, so 28–40 per hit. Party HP is 42–57, so the party drops in 1.5–2 hits.
2. **Enemy HP too low for the damage:** humans have 30 base HP, so a Lv10 Knight has 57 HP.
   - Party damage at Lv10 is already about 20 on average (swords and fists 24–25, Mediator 12), so humans die in about 3
     hits and monsters in 3–4.
3. **Crossbows are the weak outlier:** Mediator/Thief PA is low and crossbows use PA × WP.

## Current 2.4.2

| Lv | Knight sword | Archer bow | Mediator crossbow | Monk fists | Average hit | Hits to kill: enemy Knight / Skeleton / Bomb | Skeleton / Bomb hit | Party HP: Knight / Mediator | Monster hits to KO: Knight / Mediator |
|---|---|---|---|---|---|---|---|---|---|
| 10 | 25 | 20 | 12 | 24 | 20 | 2.8 / 4.4 / 3.4 | 24 / 28 | 57 / 42 | 2.2 / 1.6 |
| 25 | 42 | 36 | 20 | 28 | 32 | 3.1 / 5.3 / 4.1 | 54 / 54 | 99 / 72 | 1.8 / 1.3 |
| 45 | 72 | 64 | 40 | 54 | 58 | 2.7 / 4.7 / 3.6 | 96 / 96 | 154 / 112 | 1.6 / 1.2 |

## Proposal

| Change | Where | Why |
|---|---|---|
| Human base HP 30 → **50** (male, female, other) | SpawnData rows 0–2 | Enemy humans take about 6 hits at 15–18 damage. Do it now, while base stats can still move. |
| Monster base HP 35 → **45** | SpawnData row 3 | Monsters take 5–6 hits. |
| Monster job PA multipliers **×0.7** (all monster rows) | JobData (live) | Monster hits become about 1/6 of party HP. Since damage goes with PA², ×0.7 PA ≈ ×0.5 damage. |
| Bows and crossbows **+1 WP** | ItemWeaponData (live) | Knightslayer 4 → 5 gives 15 for the Mediator. |

| Lv | Knight sword | Archer bow | Mediator crossbow | Monk fists | Average hit | Hits to kill: enemy Knight / Skeleton / Bomb | Skeleton / Bomb hit | Party HP: Knight / Mediator | Monster hits to KO: Knight / Mediator |
|---|---|---|---|---|---|---|---|---|---|
| 10 | 25 | 25 | 15 | 24 | 22 | 4.3 / 5.1 / 4.0 | 8 / 15 | 96 / 69 | 8.3 / 6.0 |
| 25 | 42 | 42 | 24 | 28 | 34 | 4.8 / 6.4 / 4.9 | 24 / 24 | 164 / 119 | 6.8 / 5.0 |
| 45 | 72 | 72 | 45 | 54 | 61 | 4.2 / 5.8 / 4.4 | 40 / 54 | 256 / 186 | 5.4 / 4.0 |

- **No late-game overshoot:** hits to kill stay at 4–6.5 from Lv10 to Lv45 on both sides.
- **Above the 15–18 target:** swords, bows and fists hit 24–25 at Lv10, so the average is 22. Weak attackers land in
  range; the Knight and Monk kill a bit faster (about 4 hits). To pull them in too, trim Knight and Monk PA multipliers
  by about 15%. That's a design choice, so it isn't in this proposal.
- **HP scale option:** its base values change from {30,30,30,35} to {50,50,50,45}, so ×1.3/×1.5/×2.0 apply on top.
- **Not modelled:** monster abilities (Bomb's fire skills, MA-based). If those are also too strong, monster MA multipliers
  get the same treatment.
- **Model vs play:** the model gives 24–28 per monster hit at Lv10, against 30–40 seen at Lv11. Level, Brave and
  variance account for the gap.

## Variant B: human job HP multipliers ×1.6 instead of base HP

- Base HP stays at 30. Every human/unique job's HP multiplier is ×1.6.
- It's live: one value per job row, and it works on existing units too.
- Monsters keep the base HP 35 → 45 change; several monster multipliers are already 170–190.

| Lv | Average hit | Hits to kill: enemy Knight / Skeleton / Bomb | Skeleton / Bomb hit | Party HP: Knight / Mediator | Monster hits to KO: Knight / Mediator |
|---|---|---|---|---|---|
| 10 | 22 | 4.1 / 5.1 / 4.0 | 8 / 15 | 92 / 67 | 8.0 / 5.8 |
| 25 | 34 | 4.6 / 6.4 / 4.9 | 24 / 24 | 158 / 115 | 6.6 / 4.8 |
| 45 | 61 | 4.0 / 5.8 / 4.4 | 40 / 54 | 246 / 179 | 5.2 / 3.8 |

This is within about 4% of the base-50 proposal at every level: ×1.6 vs ×1.67.

**255 cap:** 13 of 103 human/unique rows go over and would be clamped. All of them are story/boss jobs, and generic jobs
are unaffected.

| Row | Job | Multiplier now | At ×1.6 | Effective after the cap |
|---|---|---|---|---|
| 8, 9 | Ark Knight, Rune Knight | 170 | 272 | ×1.50 |
| 13 | Sword Saint (Orlandeau) | 160 | 256 | ×1.59 |
| 16 | Celebrant | 160 | 256 | ×1.59 |
| 27 | Ark Knight | 190 | 304 | ×1.34 |
| 36, 45, 51 | story jobs | 160–170 | 256–272 | ×1.50–1.59 |
| 40 | White Knight | 200 | 320 | ×1.27 |
| 164, 165, 167, 168 | unnamed human-type jobs | 160–190 | 256–304 | ×1.34–1.59 |

**Trade-offs vs base 50:**
- **Pro:** live; base stats untouched.
- **Con:** the boss knights above get relatively less HP than everyone else (×1.27–1.59). If that matters, their HP
  growth can be lowered to compensate (growth is also live).
- **HP scale option:** with variant B, it moves to the job multipliers for humans too. ×1.3 on top of ×1.6 = ×2.08,
  which clamps many more rows. Practical limit: offer ×1.0/×1.2/×1.3, or keep the option's extra on base HP.

## With gear (current recommendation)

- The model now adds the best helmet/hat and armor/clothing a unit can wear at its level.
- **Enemies** auto-equip by RequiredLevel.
- **The party** is limited to items sold in shops.
- Monsters wear no gear. That's the real asymmetry, together with their quadratic attack.

| Lv | Avg hit | Enemy Knight HP (job + helm + armor) | Enemy Mediator HP (job + hat + clothes) | Skeleton / Bomb HP | Hits to kill: Knight / Mediator / Skeleton / Bomb | Skeleton / Bomb hit | Party Knight / Mediator HP | Monster hits to KO: Knight / Mediator |
|---|---|---|---|---|---|---|---|---|
| **Current 2.4.2** | | | | | | | | |
| 10 | 20 | 153 (57+96) | 112 (42+70) | 89 / 69 | 7.6 / 5.5 / 4.4 / 3.4 | 24 / 28 | 153 / 112 | 5.9 / 4.3 |
| 25 | 32 | 291 (99+192) | 202 (72+130) | 168 / 128 | 9.2 / 6.4 / 5.3 / 4.1 | 54 / 54 | 291 / 202 | 5.4 / 3.7 |
| 45 | 58 | 474 (154+320) | 282 (112+170) | 273 / 206 | 8.2 / 4.9 / 4.7 / 3.6 | 96 / 96 | 410 / 282 | 4.3 / 2.9 |
| **Monster HP 35→45, bows/crossbows +1, monster PA ×0.9** | | | | | | | | |
| 10 | 22 | 153 | 112 | 114 / 90 | 6.9 / 5.0 / 5.1 / 4.0 | 24 / 24 | 153 / 112 | 6.4 / 4.7 |
| 25 | 34 | 291 | 202 | 216 / 165 | 8.6 / 5.9 / 6.4 / 4.9 | 40 / 40 | 291 / 202 | 7.3 / 5.0 |
| 45 | 61 | 474 | 282 | 351 / 265 | 7.8 / 4.6 / 5.8 / 4.4 | 70 / 77 | 410 / 282 | 5.6 / 3.8 |
| **Same, monster PA ×0.8** | | | | | | | | |
| 10 | 22 | 153 | 112 | 114 / 90 | 6.9 / 5.0 / 5.1 / 4.0 | 15 / 15 | 153 / 112 | 10.2 / 7.5 |
| 25 | 34 | 291 | 202 | 216 / 165 | 8.6 / 5.9 / 6.4 / 4.9 | 28 / 28 | 291 / 202 | 10.4 / 7.2 |
| 45 | 61 | 474 | 282 | 351 / 265 | 7.8 / 4.6 / 5.8 / 4.4 | 54 / 70 | 410 / 282 | 6.6 / 4.5 |

**Recommendation:**
- **Human HP:** leave it alone.
- **Monster base HP:** 35 → 45.
- **Bows and crossbows:** +1 WP.
- **Monster PA multipliers:** ×0.85 overall, between the two rows above.
  - In the model, ×0.9 gives about 6 hits for the party.
  - Play showed 30–40 per hit where the model says 24–28, so the model runs about 30% low. ×0.8 to ×0.85 lands nearer
    6 in practice.
- **Armor HP is now the dominant HP source for humans** (about 60% at Lv25+). That makes armor tiers a strong lever later:
  heavy armor makes a unit much tankier than clothes do.
