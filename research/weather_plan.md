# Weather plan (Regabond 2027-01-01: "let's be smart about the weather")

Weather is a normal feature now, on by default: Configure Mod > **Weather** (On/Off), table in
`FFT.Regabonds.Rebalance/Weather.txt`. Effects per kind are in [OPTIONS.md](../OPTIONS.md) (Weather).

## Regabond's picks and what's built (in game: not yet seen)
| # | Pick | Built |
|---|---|---|
| W1 | No chapter scaling: by area only | Weights as written in every chapter. Firestorm: Mount Bervenia 25, Zeklaus Desert 5, Beddha Sandwaste 5 ("firestorms only on lava or desert wasteland maps", "keep the chance lower on deserts"); 0 elsewhere. |
| W2 | No squad changes; the enemy AI reacts to the weather in the fight | **Already the case, no new code.** The AI scores each action by simulating it (Battle_AITurnRun) through the real damage formulas, so the weather element rule and our firestorm/snow hook apply in its trials: the 2026-12-31 15:00 log shows "firestorm boosts Fire 80 -> 100" inside an enemy's trial burst (several "action:" lines in the same millisecond) before it cast. Fog's -1 reach is in the reach routine the AI uses to list targets. Zero extra cost. |
| W3 | Twice in a row is fine, never 3 times | The last two rolls per battleground are kept (for the session, not in the save); if both were the same weather (other than clear), that weather can't roll a third time. |
| W4 | Banner / pause line | The objective line adds "Rain.", "Storm: Lightning +25%, Fire -25%, marsh slow.", "Snow: Ice +25%, Fire -25%.", "Fog: bows and guns -1 range." or "Firestorm: Fire +25%, Ice -25%." after any mission or bonus text. |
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
