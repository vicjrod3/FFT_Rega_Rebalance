# Dark Knight vs low Brave (2.40.x, Regabond 2026-12-30)

The five Dark Knight abilities (45 Sanguine Sword, 184 Infernal Strike, 219 Crushing Blow, 220 Abyssal Blade,
357 Unholy Sacrifice) deal more damage the lower the target's battle Brave.

**Formula:** HP and MP damage x clamp(1 + (70 - target Brave) / 100, 0.8, 1.4), rounded, at least 1.

| Target Brave | x damage |
|---|---|
| 30 or less | 1.40 |
| 40 | 1.30 |
| 50 | 1.20 |
| 60 | 1.10 |
| 70 | 1.00 |
| 80 | 0.90 |
| 90 or more | 0.80 |

Brave 70 is the pivot because generic units start around 60-75, so an average target takes about normal damage.

**Hits to KO** (a hit that takes 25% of the target's HP at x1.0):

| Target Brave | share of HP per hit | hits to KO |
|---|---|---|
| 30 | 35% | 3 |
| 50 | 30% | 4 |
| 70 | 25% | 4 |
| 90 | 20% | 5 |

With the Brave stacks test on (Shaken -3 per event, down to 12 below the drift target), a Dark Knight that shakes a
target (Dread March: -3 Brave to foes within 2 after moving) gains about +3% damage per Shaken event, up to +12%.

**Where:** DamageCore's finish step (before the game's 999 clamp). The forecast runs the same step, so the preview
shows the scaled number. Drains (Sanguine Sword HP, Infernal Strike MP) are scaled once, so the caster gets what the
target lost. Not in the AI-practice battle. Log line: "dark knight: ability N vs Brave B xP%".

**Text:** each ability gets the line "Brave: more damage the lower the target's Brave (x1.4 at 30, x0.8 at 90)"
(tools/dark_knight_text.py).
