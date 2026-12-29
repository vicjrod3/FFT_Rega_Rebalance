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
- ~~D. A random-battle weather loot bonus~~ (dropped: Regabond, 2026-12-28).
- **E. Weather and Geomancy.** e.g. rain turns some grounds into Torrent. My default is still no (too swingy).

Questions:
1. Which of A-D do you want? [A + B, then D; C with the boss work]
2. For B, how strong? [the example numbers above: noticeable, not dominant]
3. E: weather changes Geomancy? [no]

**Regabond's answers (2026-12-28):**
1. Strength: 25% is enough. New effects use the game's own x5/4 and x3/4.
2. Add effects that fit the theme, e.g. Fire -25% in snow, range cut in fog.
3. Weather rolls per battle, with each location more prone to certain weather.
4. Asked whether weather can change mid-fight in random battles.
5. No Geomancy change unless the weather actually changes tiles (e.g. tiles turning into their snow variant).
6. New idea: custom weather events such as a firestorm, especially for lava maps.
7. No weather loot bonus (option D dropped).

**Feasibility (static research, fft-tic-reference; nothing built):**

| # | Idea | What the game does today | How we'd do it | Effort | Risk |
|---|---|---|---|---|---|
| a | Per-battle roll from a per-location table | Random battles (19 battlegrounds, maps 71-90) use the world map's weather level as it stands; story battles fix theirs. The look follows the level: each random map has 6 lighting texture sets (_ra.._rf = day/night x clear/light/heavy), picked at map load. Snow is a map property: only story maps 27-30 and 49 snow. **So vanilla random battles never snow**, which is why Regabond has never seen one. | When a random battle starts (variable 51 = its map), roll the level from a table per map and write variable 35 before the map loads. The textures, rain and sound, bow rule, swamp cost and element rule all follow by themselves. Snow: also set the snow bit (0x140D3A830 bit 0) on the maps we choose; the snow drops and the Ice rule read it. | Small (one hook, one table file) | Low. One live run to find the exact hook point (before the map load task reads variable 35) and check the snow drops on a random map. |
| b | Snow also Fire -25% | The element rule (Formula_SceneVarElemMod) gives snow only Ice +25%. | Hook that routine: in snow levels add Fire x3/4. | Tiny | Low |
| c | Fog: range -1 for bows/guns/ranged | The game has **no fog**: no level, no drawing. | Effect: a "fog" flag per battle; the weapon-reach routine (BattleRange_MarkWeaponReach) gives ranged weapons 1 less range. Look: no fog drawing exists; the reference found the depth tint (PostEffectDepthLUT) tints the far part of the picture and can be changed live, a possible fake fog. | Effect: small. Look: medium. | Look unproven; needs a test. Without it, fog would be invisible (say it in the battle-start log/message). |
| d | Mid-fight change (random battles) | All weather effects read variable 35 at the moment they're used. The texture set is picked once, at map load. The rain/snow drops are started by an event-script command (EventCmd_Weather) at the end of the map load. | Change variable 35 at a turn start: the effects switch at once. The colour tint can change live (the reference changed it live). The textures can't change mid-battle. Restarting the drops from our code is unknown. | Effects: small. Drops: medium, unknown. | Medium: calling the event command outside an event might not work. A mid-fight change without drops would look odd, so test first. |
| e | Tiles turn into their snow variant | A tile's terrain type is one byte in the tile data (it also drives Geomancy and move cost). The textures are image files per map and lighting set; random maps have no snow textures. | Terrain type only: rewrite the surface byte of grass/soil tiles to the snow surface when it snows (Geomancy becomes Snowstorm, move costs follow). The look stays green. A snowy look would need new texture art for that map's heavy-weather set: art, not code. | Type only: small. Textures: large (art). | Type-only is low risk but looks wrong (Regabond's rule: only if the tiles really change). Recommend: skip, or do it only together with art. |
| f | Firestorm on lava maps (**decided 2026-12-29: Fire +25%, Ice -25%**; building waits on the ember-coloured particle research) | No fire weather. Bervenia Volcano is a random battleground with lava. | Mechanics: Fire +25%, Ice -25% through the same element hook; optional chip damage each turn (5% max HP) to units not immune to Fire, or one Magma Surge on a random tile per round using the game's own spell animation (the same route as Nature's Wrath). Look: an orange tint through the colour post-effect (PostEffectLUT, live-changeable); no ember drops exist (rain drops recoloured: unknown). Skip Berserk (too swingy). | Mechanics: small. Tint: medium. Magma Surge strikes: medium. | Medium (tint and strikes need tests) |

Suggested order: (a)+(b) first (small, one live run), then (c) effects, (f) mechanics + tint, then (d) with a drops test.
(e) waits until there's art.

**Build status (2026-12-28, parked by Regabond; resume when he's away):**
- Built, compiles, **not installed, not tested**: src/RegabondMod/Weather.cs.
  - Per-battle rolls from Weather.txt (draft at research/weather_table.txt; the feature is off unless that file is
    copied into the mod folder as Weather.txt).
  - Snow bit on chosen maps; snow Fire x3/4.
  - Fog = level 1 + a light colour tint + ranged reach -1.
  - Test switches: Tests\weather.txt (force a kind, e.g. "snow"); Tests\weatherprobe.txt (logs the depth-tint values; at the
    3rd real turn start switches to a storm, calls the weather command 0x8B mid-battle and tints orange).
- Next run checks:
  - the level is set before the map loads (lighting variant follows);
  - snow drops draw on a random map (e.g. force snow at Mandalia);
  - the Fire cut line in the log;
  - fog reach lines and whether the tint reads as fog;
  - the probe: does rain start mid-battle, does the orange tint show.
- Firestorm visuals (Regabond: recoloured snow as embers): the rain/snow particles aren't documented in the reference
  (EventCmd_Weather's codes are, the drawing isn't), so the particle colour needs its own look (palette, texture or
  shader constant). Snow on Bervenia Volcano would come from the same snow bit as any random map.
- Snow-covered random maps (Regabond: reuse the snow tiles of the snowy story maps): random maps load their textures by
  lighting kind (files ..._map_lighting_ra.._rf.tga, one per day/night x clear/light/heavy). Tiles can't be copied
  across maps at runtime (each map's texture layout is its own), so a snow look means a snow texture per map: either
  hand-edited from the story maps' snow tiles or whitened by a script, then loaded instead of the heavy-weather set when
  it snows (a hook on the texture-name builder, or file replacement if snow takes over a lighting set). Effort:
  medium-large per map (art), small code.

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
