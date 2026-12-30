# N2: Aim/Charge and Throw vs the damage plan (2026-12-30, untested)

Same stat model as tools/formula_curves.py:
- PA base 6, growth C 40. Archer and Ninja are both PA 110 here.
- Core x0.65.
- Target: a same-level Squire (165 / 231 / 298 HP at Lv10 / 30 / 50).
- Plan: a normal attack takes about 6 hits.

## How each one works (fft-tic-reference)
**Aim / Charge (406-413)**
- Before: the game adds +K to A after the weapon's stat, so damage = (stat + K) x WP x 0.65.
- K is 1, 2, 3, 4, 5, 7, 10 or 20 (formulas 1-7; g_FormulaBlock +0x17).
- Charge is the Attack with a bigger A. Because K is flat, it is huge early and fades late.

**Throw (formula 99)**
- Vanilla is Speed x WP. Our ThrowAim already makes it PA x WP inside the core.
- WP is the thrown item's: shuriken 6, Yagyu Darkrood 8, bombs 6, knives 4, ninja blades 3.
- The catch reaction works as in vanilla.

**Chemist**
- Throw Bombs (393) is in the Chemist's Items command since 2.39.1, on the same formula 99 (PA x WP).
- The potions are heals on their own formulas, already covered by the healing pass.

## Numbers (hits to KO the Squire)

| | Lv10 | Lv30 | Lv50 |
|---|---|---|---|
| Archer bow attack (WP 4) | 21 dmg, 7.9 hits | 29, 8.1 | 36, 8.2 |
| Charge +10, before (flat) | 47, 3.5 | 55, 4.2 | 62, 4.8 |
| Charge +10, now (+100%) | 42, 4.0 | 57, 4.0 | 73, 4.1 |
| Ninja attack, two blades (WP 3 x2) | 31, 5.3 | 43, 5.4 | 55, 5.5 |
| Throw shuriken (WP 6) / bomb (WP 6) | 31, 5.3 | 43, 5.4 | 55, 5.5 |
| Throw Yagyu Darkrood (WP 8) | 42, 4.0 | 57, 4.0 | 73, 4.1 |
| Chemist Throw Bombs (PA 70, WP 6) | 20, 8.5 | 27, 8.5 | 35, 8.5 |
| Throw knife (WP 4) | 21, 7.9 | 29, 8.1 | 36, 8.2 |
| Throw ninja blade (WP 3) | 16, 10.6 | 21, 10.8 | 27, 10.9 |

## Overwatch (yuz's mod, in Regabond's load list)
- It replaces Aim +20 (ability 413) with Overwatch, whose attack is a normal Attack.
- The top Charge is now **+10 (412) = 2x an attack** at every level.
- +20 can only come from 413, so the hook leaves any bonus of 20 or more exactly as the game and Overwatch have it.
  Overwatch's damage and behaviour are unchanged.

## Applied
- **Charge +K now counts as +10% per point** (WeaponHooks.ChargedStat; guns too).
  - Charge +10 = 2x an attack at every level, like Jump's fixed ratio.
  - Before, the same +10 was 2.2x at Lv10 and 1.7x at Lv50 (bow).
  - Bonus 20 (413 = Overwatch) is skipped.
  - The weapon routine sets XA so that the game's own "+K" lands on the charged value. No new hook, no per-frame work.
  - A "charge:" line goes in the battle log.

## Left as is
- **Throw:** shuriken and bombs = one dual-wield attack; Yagyu = 1.4 attacks. That fits the plan (a ranged single hit
  paid for with the item).
  - Thrown knives and blades are weak on purpose: they're melee weapons.

## Options (design calls for Regabond)
- **AT3:** a Chemist's bomb takes 8.5 hits (PA 70), against 5.4 for a Ninja's. It is a ranged utility hit, so I left it.
  - a) Keep it.
  - b) Bombs use (PA + MA)/2 for the stat (Chemist MA is higher). That needs a hook on 393 only.
- **AT1:** the bow attack takes about 8 hits, slower than the plan's 6.
  - a) Keep it; range is the price.
  - b) Bow WP 4 -> 5 (6.5 hits).
  - c) Bow XA = (PA + Speed)/2 as in vanilla.
- **AT2:** Charge's CT (3-13) is unchanged.
  - a) Keep it.
  - b) Shorter CT at +7 and +10, since the burst no longer grows late.

## Regabond's calls (2026-12-30)
- **AT1 a):** bows stay at about 8 hits.
- **AT2:** Charge CT left as is for now.
- **AT3, built (untested):** a thrown bomb scales on the thrower's level only, never PA or MA.
  - Applies to Throw Bombs (393) and a Ninja's Throw of a bomb: any item of type 33 (Flameburst, Snowmelt, Spark).
  - Bomb stat = the PA of a unit with PA multiplier 95% at that level (base 6, growth C 40: our stat curve):
    Lv1 5, Lv10 6, Lv30 9, Lv50 12, Lv99 19.
  - Damage = bomb stat x WP 6 x 0.65, through the core. Element and procs are the bomb's own.
  - **Result: 6.2-7.1 hits on a same-level Squire at every level, for any thrower** (Lv30 35 damage, Lv50 47).
  - I picked 95%, the middle of 6-7 hits. 90% gave 6.6-7.6 and 100% under 6.2.
  - Code:
    - ThrowAim.ThrowStat / BombStat (formula 99; the item word is g_FormulaBlock +0x0A);
    - WeaponHooks.CoreXa type 33, in case a bomb ever resolves on a weapon formula.
  - Text (tools/bomb_level.py): items 125-127 say "Scaling: Level"; Throw Bombs gets "Scaling: Level".
  - Curves: tools/formula_curves.py now has the bow, Charge +10, shuriken and bomb rows. balance/formula_curves.csv and
    .html are regenerated.

## Charge list as installed (checked 2026-12-30)
- The Archer's Aim command (JobCommandData 8, ours) lists +2 (407), +4 (409), +7 (411), +10 (412) and Overwatch (413).
- Our AbilityChargeAimData sets their waits: 3, 5, 6, 8 and 10 ticks.
- The bonuses come from the exe's own byte (2, 4, 7, 10), which our table doesn't change. So the damage is x1.2, x1.4,
  x1.7 and x2.0.
- Other enabled mods:
  - Overwatch only adds 413 to the undead Archer's Aim (command 156).
  - Rampart only touches the Knight. WotL Restoration (mod id WotLCharacters) is enabled but has no Aim or Charge table. Antidote is not enabled.
- The vanilla waits (3, 4, 5, 6, 7, 8, 10, 13) and +1/+3/+5 in my first table were wrong for this install.
