# Proposals for review (2026-12-27): nothing here is built

Each section ends with the questions to settle; my default is in brackets. Background docs are linked rather than repeated.

## 1. Encounters, bosses and weather
Full plan: [encounters_plan.md](encounters_plan.md) (story scaling, boss toolkit, random-encounter tables, rewards).
Its §7 questions are still open; my defaults stand.

**Weather (new).** Classic FFT weather: rain and thunderstorms raise Lightning damage and lower Fire damage; snow
lowers Fire; fog and darkness shorten bow and gun range. The weather is part of each map's battle setup, with no
separate roll.
- **Step 1 (research, needs one live run):** read the battle's weather byte at battle start (log it for a few maps) and find
  where element damage reads it. That's a logger, with no change to the game.
- **Step 2, story battles:** keep the fixed weather each map already has. Bosses could get a scripted change
  (e.g. rain starts at phase 2), using the boss toolkit's phase hook.
- **Step 3, random encounters:** roll the weather at battle start from a per-map table (e.g. Zeklaus: dry 80% / sandstorm 20%;
  Fovoham: wind; Dorvauldar: snow). It changes element damage and the range of bows and guns, so it rewards bringing
  other jobs. If the hook is cheap, it could also change the Geomancy floor on "flooded" maps.
- **Rewards tie-in:** a rare weather battle (thunderstorm on the plains) gives the "enhanced encounter" loot bonus.

Questions:
1. Should random encounters roll weather? [yes, a per-map table, mostly clear]
2. Do story battles keep their own weather? [yes, plus scripted weather changes for bosses only]
3. Should weather also change Geomancy (e.g. rain turns grass into Torrent)? [no: too swingy]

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
