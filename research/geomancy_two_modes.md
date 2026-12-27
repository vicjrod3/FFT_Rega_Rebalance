# Geomancy's two routes: on-hit cast vs the ability (design, 2026-12-27; nothing built)

Regabond: make the Geomancer's on-hit cast and casting Geomancy different and meaningful. The Nature's Wrath reaction
stays as it is; ranged attacks keep triggering the on-hit cast.

## Today
- The ability (vanilla): no MP, no charge time, range 5, small area around the target. Damage (PA + 2) / 2 x MA.
  Status chance (ours, since 2.4.6): min(80%, X + 5 x PA). Exempt from the target-Brave multiplier.
- The on-hit cast (GeomancerInnate.cs, 2.12.0): after any plain Attack that lands (melee or ranged) by a unit whose
  current job is Geomancer, the tile's Geomancy is cast at each unit hit (each axe-arc target gets its own). It is
  the full ability: same damage, area and status chance. So the attack route is strictly better (weapon hit + the
  whole spell, every turn), and casting Geomancy directly has no reason to exist.

## Options (pick levers; each is a moderate build in the cast or damage hooks)
1. Bonus hit vs spell: the on-hit cast hits only the struck unit (no area), does no status and 50% damage. The
   ability keeps area, full damage and its status chance. Swing for steady extra damage; cast for area and status.
2. Stat split: the on-hit cast scales on PA only ((PA + 2) / 2 x PA), single target, no status; the ability scales
   on MA only ((MA + 2) / 2 x MA) and keeps area and status. A physical Geomancer swings, a magic one casts.
3. Status vs damage: the on-hit cast does no damage, only the tile's status at a lower chance (min(40%, X + 3 x PA));
   the ability does damage with its status chance as now. The swing sets up, the spell kills.

## Recommendation
Option 1, with option 2's stat split for the bonus hit's damage if Regabond wants physical and magic builds apart.
It keeps both routes useful every battle: the swing is reliable single-target damage, the spell is the area and
status tool. It changes one routine's settings (no new mechanics), so it is the safest to build and tune.

## Regabond's direction (2026-12-27 07:30)
Lower the Geomancer job's PA/MA so its hits are weaker than other jobs' (the on-hit cast makes up for it); casting
directly gets a bonus that is not area or damage.

Proposal sent:
- Job multipliers (vanilla Geomancer PA 110 / MA 105): PA 90, MA 90 to start. Both the weapon hit and the on-hit
  Geomancy use them, so the pair lands near a normal job's single hit.
- Direct-cast bonus, options: (a) status only from a direct cast (the on-hit cast never inflicts status), chance
  raised to min(90%, X + 6 x PA); (b) an aura for the caster: casting grants a tile buff for a turn (e.g. Protect on
  grass/stone, Shell on water, Haste on sand, Regen on forest); (c) the target becomes weak to the tile's element
  until hit by it (the on-hit casts then exploit it). Recommended (a): uses the existing proc hook, clear rule.
