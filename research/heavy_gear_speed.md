# Heavy gear and -1 Speed (2026-12-28, research only)

Regabond's idea: heavy armor and heavy weapons give -1 Speed.

## Can an item carry a negative stat?

No, not through the tables.
- The equip-bonus record stores PA, MA and Speed as unsigned bytes (`uint8[3]`).
- The game's routine that applies equipment (Unit_ApplyEquipment, 0x2779EC) adds each item's three bytes into the unit's bonus bytes (+0x3B..+0x3D), **capped at 255**. It then sets each total as base + bonus, capped at 99 for PA and MA and at 50 for Speed.
- So a byte of 255 doesn't count as -1. It saturates, and the unit's Speed would jump to the cap of 50.
- Source: skeewirt's fft-tic-reference (CC BY 4.0), ItemAttributeRow and Unit_ApplyEquipment. Credit if published.

## How our code could do it

The mod has no equipment-stat trim today, so this would be new code.
- **Where:** one hook on Unit_ApplyEquipment, which the game already runs whenever stats are rebuilt (equip change, battle load, menus). That fits the no-per-frame rule.
- **What:** after the game's routine, if any equipped item is on a "heavy" list (Heavy.txt), lower the Speed **base** (+0x3A) by 1, minimum 1, and rebuild the total (+0x40).
  - Lowering the base rather than the total keeps the -1 through in-battle Speed changes (Unit_ChangeBattleStat moves the base and recomputes the total).
  - The base is rebuilt from the raw stats on each reload, so nothing builds up over time, and the save keeps raw stats only.
- **Shown in:** the status and equip screens, because they read the totals. The equip preview should show the -1 if it goes through the same routine; that needs checking.
- **Rule:** -1 once in total, not per item. Heavy armor plus a heavy weapon is still -1. This keeps it a trade-off and not a pile-up.

## The effect

Turns come from Speed (CT +Speed per tick), so -1 Speed is a loss of 1/Speed of your turns.

| Level | Knight Speed | Turns lost |
|---|---|---|
| 10 | 6 → 5 | 17% |
| 25 | 7 → 6 | 14% |
| 50 | 8 → 7 | 12.5% |
| 99 | 11 → 10 | 9% |

- **Early levels:** it bites hardest early (17%), then fades as Speed grows.
- **A full-size penalty:** roughly one turn in six to eight. That is about as big as the whole HP edge heavy armor gives over clothing (36 vs 23 HP, plus a helm 16 vs a hat 10).
- **If heavy armor keeps -1 Speed, its HP should rise to stay an even option.**
  - A Knight who acts 14% less over a fight needs about 14% more total HP to trade evenly.
  - At Lv25 that's about 288 → 330 HP. Done by raising the armor and helm pieces: body armor 36 → about 58, or helm 16 → 30, or the two split.
  - Without that, heavy armor is strictly worse for anyone who can wear clothing.

## Which items count as heavy (suggestion)

| Item | Heavy? | Why |
|---|---|---|
| Body armor (Armor) | Yes | Full plate is the "heavy armor" idea. |
| Helmets | No | Stacked with armor it would mean -1 twice. A helm without armor stays light. |
| Shields | No | Shields already trade for evasion. |
| Axes | Maybe | They already have the cleave as their niche, and -1 Speed would double-tax them. |
| Flails | Yes | Heavy two-handed swings with knockback; fits. |
| Knight swords | No | The Knight's main weapon. With armor it would stack the theme on one job. |
| Fell swords / Dark Knight gear | Maybe, later | Thematic, but out of the core set. |

**Simplest version:** body armor and flails are heavy, -1 Speed at most, and body armor HP up about 60%.

## Decided (Regabond, 2026-12-28)

"body armor and flails are good heavy options": the heavy items are body armor and flails, at -1 at most in total.

## -1 Move instead (Regabond 2026-12-28: "-1 Move is also a good option")

- **How:** the same hook, lowering Move (unit +0x42, which the game caps at 253) in place of Speed. The tables can't do it either, since the Move byte is also unsigned.
- **Effect:** a Knight's Move 3 drops to 2, a third of its reach. That's a big hit on a 3-Move job, but turns and damage are untouched, so armor HP needn't rise.
- **Feel:** -1 Move slows the approach. -1 Speed costs actions over the whole fight. Move suits plodding armor; Speed suits a slow swing.
- **A possible split:** body armor -1 Move, flails -1 Speed, each once.

## Open for Regabond

2. Raise the HP to compensate (my suggestion), or accept heavy armor as the slower, tankier pick as it stands?
3. Does a Speed loss belong on the Knight at all, when Parry and HP are already its identity? An alternative is -1 Move.
