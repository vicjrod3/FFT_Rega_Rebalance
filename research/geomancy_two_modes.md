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

## Numbers (our JobData: Geomancer PA 115 / MA 115; Knight PA 115; Monk PA 130)
Rough Lv40 male, Brave/Faith ignored: raw PA ~11, MA ~9.5 at multiplier 100; sword WP 12.
- Knight swing: PA 12.6 x 12 = ~151.
- Geomancer today: swing 151 + on-hit Geomancy (PA + 2) / 2 x MA = 7.3 x 10.9 = ~80 -> ~231 (+53%).
- At PA/MA 90: 119 + 51 = ~170 (+13%). At 85/85: 112 + 46 = ~158 (+5%). Proposed: 85 / 85.
- Side effect: the Geomancer's direct cast then does ~46 (it uses the same PA and MA). That fits "the cast is for
  its bonus"; other jobs using Geomancy as a secondary keep their own stats.

## Direct-cast bonus feasibility (status slots are full, so existing statuses / hooks only)
- (a) Double status chance on a direct cast (min(80%, 2 x (X + 5 x PA))), the on-hit cast keeps the base chance:
  easy; the proc hook already runs, and the on-hit cast runs inside the reaction runner (the in-reaction flag).
- (b) Terrain buff for the caster after a direct cast (e.g. grass Regen, stone Protect, water Shell, sand Haste):
  medium; uses existing statuses, but needs the game's add-status call and a terrain -> status table.
- (c) Target weak to the tile's element for a few turns: medium-high; no free status, so it needs our own per-unit
  timer and an element step in the damage hook.
- (d) Can't be evaded/reflected, no MP: weak (Geomancy already costs no MP and can't be reflected).
- (e) Other idea: the direct cast uses the target's tile instead of the caster's, so you choose the element and
  status by where the foe stands: medium (the runner reads the reactor's tile; the cast path needs a tile swap).
Recommendation: 85/85 multipliers + (a); (b) as a follow-up if the cast still feels flat.

## 2.26.0 built: Geomancer PA/MA 85/85. Direct-cast self-buff approved (mapping being chosen)

### The 12 Geomancy abilities (ids 126-137; our data changes only JP 60 and the status chance)
Terrain lists are vanilla's, from memory (approximate); status per HANDOFF #20.
| Ability | Terrain (approx.) | Status it inflicts |
|---|---|---|
| Sinkhole | natural surface, road, wasteland | Immobilize |
| Torrent | river, lake, canal, waterway | Toad |
| Tanglevine | grassland, underbrush, vines | Stop |
| Contortion | stone floor, brick, stairs | Petrify |
| Tremor | gravel, rock, rocky cliff | Confuse |
| Wind Slash | wood floor, tree, book, furniture | Disable |
| Will-o'-the-Wisp | carpet, darkness, coffin | Sleep |
| Quicksand | swamp, marsh, fen | Doom |
| Sandstorm | sand, salt flat | Blind |
| Snowstorm | snow, ice | Silence |
| Wind Blast | roof, deck, sky, chimney | Slow |
| Magma Surge | lava, machinery | KO |

### Buffs a hook can give the caster (one add-status call for any of them; stat bumps are direct writes)
Timed (our counters; vanilla 32 unless noted): Regen 32, Haste 28, Protect 32, Shell 32, Float 32, Faith 32,
Reflect 24. Until used: Reraise (until KO), Invisible (until the unit acts). Direct: +1 PA/MA/Speed/Brave/Faith for
the battle, or CT.

### Brainstorm (themed; Haste and Reraise strongest, so on rarer terrain)
| Ability (terrain) | Buff idea | Why |
|---|---|---|
| Sinkhole (road/earth) | Protect | solid ground |
| Torrent (water) | Regen | flowing water heals |
| Tanglevine (grass) | Regen or +1 Speed... | growth |
| Contortion (stone floor) | Protect / Shell | carved stone wards |
| Tremor (rock) | +1 PA | earth's strength |
| Wind Slash (wood/tree) | Haste | wind |
| Will-o'-the-Wisp (dark) | Invisible | hides in shadow |
| Quicksand (swamp) | Float | rise above the mire |
| Sandstorm (sand) | Invisible / Blink-like evade | sand veil |
| Snowstorm (snow/ice) | Shell | cold calm vs magick |
| Wind Blast (roof/sky) | Haste or Float | gusts |
| Magma Surge (lava) | Reraise or +1 MA | fire's rebirth |
