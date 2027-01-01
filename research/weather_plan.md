# Weather plan (Regabond 2027-01-01: "let's be smart about the weather")

Weather is a normal feature now, on by default: Configure Mod > **Weather** (On/Off), table in
`FFT.Regabonds.Rebalance/Weather.txt`. Effects per kind are in [OPTIONS.md](../OPTIONS.md) (Weather).

## Regabond's picks and what's built (in game: not yet seen)
| # | Pick | Built |
|---|---|---|
| W1 | No chapter scaling: by area only | Weights as written in every chapter. Firestorm: Mount Bervenia 25, Zeklaus Desert 5, Beddha Sandwaste 5 ("firestorms only on lava or desert wasteland maps", "keep the chance lower on deserts"); 0 elsewhere. |
| W2 | No squad changes; the enemy AI reacts to the weather in the fight | **Already the case, no new code.** The AI scores each action by simulating it (Battle_AITurnRun) through the real damage formulas, so the weather element rule and our firestorm/snow hook apply in its trials: the 2026-12-31 15:00 log shows "firestorm boosts Fire 80 -> 100" inside an enemy's trial burst (several "action:" lines in the same millisecond) before it cast. Fog's miss chance is in the evasion gather the trials run. Zero extra cost. |
| W3 | Twice in a row is fine, never 3 times | The last two rolls per battleground are kept (for the session, not in the save); if both were the same weather (other than clear), that weather can't roll a third time. |
| W4 | Banner / pause line | The objective line adds "Rain.", "Storm: Lightning +25%, Fire -25%, marsh slow.", "Snow: Ice +25%, Fire -25%.", "Fog: attacks from 3+ tiles miss 20% more." or "Firestorm: Fire +25%, Ice -25%." after any mission or bonus text. |
| W5 | Story battles with set weather | Drafted below; built after the picks. |

Log lines: `weather: weights ...`, `weather: random battle at ... rolls K`, `mission: banner weather line "..."`.

## W5: story battles with set weather (pick by number)
A set weather would be written at that battle's load (the same level write the random roll uses, keyed by battle id),
plus the snow bit or tint where the kind needs it. First check for each that the game doesn't already set weather there.
1. **Riovanes Castle Roof (Ch3)**: storm, for the rooftop duel.
2. **Mount Bervenia story battle (Ch4)**: firestorm.
3. **Golgollada Gallows (Ch2)**: fog.
4. **Fort Besselat (Ch3)**: storm.
5. **Lake Poescas (Ch3/4)**: fog.
6. **Finnath Creek (story visit)**: rain.

## Built 2027-01-01 later: fog and snowy ground
- **Fog** (Regabond's pick "miss chance by distance"): a physical attack from 3+ tiles away (Manhattan distance)
  gets +20 in the defender's accessory evasion slot (EvasionHooks.Fog), the slot that counts from every side, so 20%
  more of those attacks miss. Melee and spells unaffected; both sides. The old -1 reach stays behind
  Tests\fogreach.txt. In game: not yet seen.
- **Snowy ground** ([snow_maps.md](snow_maps.md) route B): on a Snow roll, Mount Germinas, Dugeura Pass, Grogh Heights and
  Lenalian Plateau load a snow-covered copy of their ground texture. A hook on MapTextures_NameOfFrame (0xCAA54) swaps
  the colour name to `gt_0_mapNNN_map_color_snow.tga` in random-battle mode only. The copies are made locally by
  `tools/snow_textures.py` from the game's own textures (game art, not in the repo). **Seen in game 2027-01-01** (test
  with Snow forced at Mandalia Plain): white ground, rock stays grey, snow falling; banner "Snow: Ice +25%, Fire -25%.".
  Tests\nosnowground.txt turns it off.

## Seasons (Regabond 2027-01-01: "split the year into monthly seasons"; "each month it flips")
- The calendar month is event variable 46 (1..12; skeewirt/fft-tic-reference CC BY 4.0,
  TodaysCalendarDateIsHeldInEventVariables46And47), read through EventVar_Read (0x2E9898, stock bytes checked) at
  each encounter roll.
- **Odd months are winter, even months summer** (January winter, so the story's April start is summer). Winter: the
  map's rain weight moves to snow. Summer: its snow weight moves to rain. Storm, fog and firestorm keep their weights.
- The objective line starts with "Winter." or "Summer." when there is weather.
- Snowy ground now covers every map that can snow in winter: 71, 72, 74, 77-81, 83-90 (not Bervenia 75 or the deserts
  76, 82); the textures are made locally by tools/snow_textures.py.
- **Seen in game 2027-01-01:** month 1 -> "weather: month 1, winter", Mandalia's weights became 55 0 15 25 5 (rain 25
  moved to snow), the roll gave Storm and the banner read "Winter. Storm: Lightning +25%, Fire -25%, marsh slow.".

## W5 built 2027-01-01 (Regabond: "yes to 1-6"), plus winter snow in story battles
Set at the map load's last step of a story battle (battle key at +0x1856930, map id g_LoadedMapId), Weather.Story():
| # | Battle | Weather | Built |
|---|---|---|---|
| 1 | 433 Riovanes Castle Roof | storm | yes |
| 2 | "Mount Bervenia story battle" | firestorm | **dropped** (Regabond 2027-01-01: "Drop it"): there is no story battle on Mount Bervenia; 443 is Bervenia Free City, a town, which keeps its normal weather. |
| 3 | 414 Golgollada Gallows | fog | yes |
| 4 | 448 / 449 / 450 Fort Besselat (south wall, north wall, sluice) | storm | yes |
| 5 | 453 Lake Poescas | fog | yes |
| 6 | any story battle on Finnath Creek's map (88) | rain | yes (key not known, so by map) |

The log line `weather: story battle K (map M): level A -> B, Kind (set)` shows the game's own level (A) for each, which
answers whether vanilla already set weather there. Not seen in game yet (needs a story save at those battles).

**Winter snow in story battles** (Regabond: "the chance would be lower for story missions to look different than
random node battles get"): in a winter month, an outdoor story battle (not one of the picks above, not a storm, not
already snowy, not a "no weather" hall) turns to snow **1 time in 4** (rolled once per battle, month and map). With
snow, story battles fought on the 16 green battleground maps (71, 72, 74, 77-81, 83-90) also get the snowy ground;
other story maps (towns, castles) get the falling snow only. The game's own story weather is otherwise left alone.
