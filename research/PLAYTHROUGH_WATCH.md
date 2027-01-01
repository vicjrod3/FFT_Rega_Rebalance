# First playthrough: what to watch (2027-01-01)

A new game with every default on and the test switches off (moved to `Tests\_off-20270101-playthrough`). Two things
stay on: the battle log (`Logs\enable.txt`) and the HD looks fix (`Tests\hdlooks.txt`, Regabond's call: "Keep it on").

**What helps when something looks wrong:** a screenshot, and the time or battle. The log is in the mod folder under
`Logs\battle-<date>-<time>.txt` (one file per game session). The Reloaded-II console log is
`%APPDATA%\Reloaded-Mod-Loader-II\Logs\` (the newest file). Lines quoted below are what to search for.

## First launch

| Watch | Where | Log line |
|---|---|---|
| The mod loads with no red lines | Reloaded-II console | `[Regabond] ... OK`, `HP cap on: max HP/MP cap 9999`, `zodiac marks: compatibility tiles` |
| Files made from your game at the first world-map encounter or battle (once; used from the next launch) | Reloaded console | `game files: made 16 snowy ground textures ... and 50 prestige face part lists` |
| Until the next launch: snow falls on plain ground, and prestige jobs show their parent job's face | battles, party menu | after the restart, `weather: snowy ground on a Snow roll for maps 71, 72, ...` |
| HD looks fix is on | Reloaded console | `HD looks (test): ON - look pool records 10..14 ...` |

## Random battles (1 in 3 with a mission, 1 in 3 with a bonus)

| Watch | What right looks like | Log line |
|---|---|---|
| Start banner | Stays about 4 seconds; the mission and bonus sit inside the frame, the weather line below it | `mission: banner weather line` |
| Battle menu Objective box | 2 lines: mission (or count), then bonus + weather short name | - |
| Treasure hunt | 3 fallen human soldiers (a monster in an all-monster fight) far behind the enemy lines, out of reach of your first 2 moves; they act first and turn into chests; all 3 opened = win; an enemy taking one = back to defeat all | `treasure hunt - chests in entries`, `turns into a chest`, `opened by the party (n/3)`, `chests opened - won` |
| Raising a soldier before it turns | It falls again | `was brought back - it lies slain again` |
| Hold the outlined tile | A yellow-green outline near the middle, a little toward the enemies; the count goes up only when one of your units is on it at your turns, 4 in a row wins | `hold the tile at (x,y)`, `hold - a party unit is on the tile (n/4)`, `held the tile 4 turns - won` |
| Leader / VIP / Survive / Rout | Leader calls 2 foes at half HP; 2 foes arrive on your 3rd turn in Survive | `leader at ... calls reinforcements`, `reinforcement entry ... on the field` |
| Bonus: chest behind their lines | One more soldier past the enemies, gear near your level | `reach - chests in entries` |
| Bonus: spare a foe | Win with a human foe asleep/stopped/charmed/petrified: it asks to join on the New Party Member screen | `was spared - it asks to join` |
| Bonus: nobody falls / win fast / leader first | +25% gil / 100 GJP each / the leader's gear on the victory list | `nobody fell - battle gil`, `won in n of m party turns`, `leader's item` |
| Continue from a mid-battle save | The resumed battle has no mission and no bodies slain | `continued from a save - no mission` |

## Every battle

| Watch | What right looks like |
|---|---|
| Zodiac tiles | At a unit's turn, other units' tiles: green best, blue good, white neutral, red bad; green/blue step aside under a yellow target range |
| HP cap 9999 | Max HP/MP and damage above 999 where the numbers allow (late game, buffs); the status page shows the full number |
| Weather and seasons | The banner names season and weather; snow: Ice +25% Fire -25%; storm: Lightning +25% Fire -25%; fog: far ranged attacks miss more |
| Brave/Faith stacks | Brave/Faith move by 3 in battle and return afterwards (status page) |
| HD looks (E14) | Enemy squads with more distinct looks; watch for a wrong or invisible sprite, a wrong palette, or a crash at battle load |

## Menus and jobs

| Watch | Where |
|---|---|
| Prestige jobs on job-screen page two (Holy Knight, Divine Knight, Machinist, Sacred Blade, Seer) | Party > Job |
| Prestige sprites (Scale2xSFX) and their own faces (after the restart) | job screen, party list, battle |
| Hidden jobs (Dark Knight, Onion Knight) by job levels | job-screen page two |
| Tutorial pages match what you see (Missions, Bonus Goals, Zodiac, Bravery/Faith, Winter and Summer, Weather). Check that the Missions page text fits its box | Tutorial > Lessons / Chronicle |

## Known limits

- Snowy ground and prestige faces need one restart after the first encounter (the file layer only serves files present at startup).
