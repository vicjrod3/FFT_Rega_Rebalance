# Proposals for review (2026-12-27): nothing here is built

Each section ends with the questions to settle; my default is in brackets. Background docs are linked rather than repeated.

## 1. Encounters, bosses and weather
Full plan: [encounters_plan.md](encounters_plan.md) (story scaling, boss toolkit, random-encounter tables, rewards).
Its §7 questions are still open; my defaults stand.

**Weather (rewritten 2026-12-28 from fft-tic-reference: MapWeatherKind, ScenarioWeatherLevelAndNightFlag,
Formula_SceneVarElemMod, WorldWeather_Update, WeatherBySeason).** The game already has a full weather system;
my 2026-12-27 guesses (fog, per-map rolls) were wrong.

How it works now (vanilla):
- **One weather level, 0..4** (scene variable 35), plus a night flag (variable 36).
  - Story battles: their setup record fixes both. Of the stock battles, 594 are clear (0), 47 are level 1, 33 level 2,
    25 level 3 and 14 level 4; 112 are at night.
  - Random battles: use the world map's current level. It drifts as the calendar advances (WorldWeather_Update: the
    old level + a random step from a per-season table of ten, clamped to 0..4).
- **Rain vs snow** comes from the map: 5 maps (27-30, 49) snow, 45 maps (halls, caves, Deep Dungeon) have no weather,
  the rest rain.
- **Effects:**
  - Rain level 3-4: Lightning x5/4, Fire x3/4.
  - Snow level 2-4: Ice x5/4.
  - Marsh, swamp, poisonous fen, salt flat and reeds cost 2 moves at level 3, 3 at level 4.
  - Bows and crossbows hit x3/4 at level 3-4, and x3/4 at night (x9/16 with both).
  - Levels 1-2 do nothing but look.
- Each effect has one code site the reference names, so changing them is a small hook or a data edit, not new state.

Options (nothing built):
- **A. More weather in random battles (data only).** Retune the WeatherBySeason table so rain/storms/snow come more
  often and follow the seasons more clearly. No code, just exe data, and it is reversible.
- **B. Make weather matter more (one hook on Formula_SceneVarElemMod, plus the bow site).** For example:
  - level 1-2 rain: Lightning x1.1, Fire x0.9 (today: nothing);
  - storms: Lightning x1.5 (today: x1.25);
  - rain/snow also cut gun accuracy like bows (guns are untouched today);
  - snow: Fire x3/4 as well as Ice x5/4;
  - Water-element boost in rain.
- **C. Story and boss weather.** Keep each story battle's own weather; a boss could start rain/a storm at a phase
  change (needs the boss phase hook from the encounters plan, so later).
- **D. A random-battle weather bonus.** A storm/blizzard battle (level 4) gives the "enhanced encounter" loot bonus.
- **E. Weather and Geomancy.** e.g. rain turns some grounds into Torrent. My default is still no (too swingy).

Questions:
1. Which of A-D do you want? [A + B, then D; C with the boss work]
2. For B, how strong? [the example numbers above: noticeable, not dominant]
3. E: weather changes Geomancy? [no]

## 2. Performer slot (free job 91 or 92)
Plan and code sites: [gender_locks.md](gender_locks.md) ("Plan: Performer on one job id").
- Unlock masks (0x34875B..0x348771) and the AddJp gender exits (0x2836AD..0x2836CC) are small patches.
- The risk is the sprite: women on job 91 need the Dancer sprite, and how the game picks a sprite from the job and
  gender isn't known yet. If no per-gender sprite switch can be found, the fallback keeps both ids and frees nothing.
- What the free id could become: a new support job (e.g. "Alchemist": item/potion specialist using our hybrid
  potions), or a home for the WotL jobs if they ever move off their own ids.

Questions:
1. Is freeing a slot worth a live sprite investigation now? [later, after encounters]
2. If a slot is freed, which job should go there? [your call; I'd propose 2-3 concepts first]

## 3. Weapon second effects
What exists: a weapon can add a second status roll (2.18.0, `ExtraStatus` in WeaponHooks: weapon id → status
record + chance; the Flame Rod's Oil used it and was removed as too strong). Rods always cast their spell on hit
(2.14.0), and guns can roll a status (Stoneshooter).

The proposal is a small, readable set of second effects: one family theme each, low chance, no stacking with Brave.
| Family | Second effect (on a landed hit) | Chance |
|---|---|---|
| Knives | Poison on the late knives that have none | 19% |
| Ninja blades | Slow (the target loses tempo) | 15% |
| Axes | already cleave (hit the area): none | – |
| Flails | Confuse on the late flails | 15% |
| Spears (Partisan, Obelisk, Javelin) | Immobilize (open question in DESIGN.md) | 19% |
| Bows | Blind on the late bows | 15% |
| Crossbows | Slow | 15% |
| Katanas | none (Draw Out is their thing) | – |
| Knight swords | none (already strong) | – |
| Rods / staves | spell only: no status on top (the Flame Rod lesson) | – |
| Books | Silence on the late books | 15% |
| Instruments / cloths | none | – |

Rules: only items in chapter 3+ shops or rarer; no second effect on a weapon whose first effect is already a status;
nothing that kills (no Doom/Death); evadable like every proc; listed in the item text "On hit:" line (the same
route as today's text).

Questions:
1. Is this set OK, or should some weapons get damage-type effects instead (e.g. +element)? [statuses as listed]
2. Should Partisan/Obelisk/Javelin get Immobilize? [yes, 19%]
3. Should a weapon's second effect show in its name (a "+")? [no: text only, like the Legendary star rule]
