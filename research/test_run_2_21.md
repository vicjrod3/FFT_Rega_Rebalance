# 2.21.0 test run (2026-12-24, one launch, I drove; log research/logs/battle-20261224-1302.txt)

Test save geo-1223 (Ch3, 69,832 gil). Regabond's saves restored afterwards; hashes match. Test switches removed.

## Results
| Check | Result |
|---|---|
| Prices (2.21.0 curve) | Live. Dagger 50, Mythril Knife 150, Oak Staff 60, Potion 30, Hi-Potion 120, X-Potion 400, Ether 100, Phoenix Down 150, Remedy 200, Holy Water 600. |
| Guild can't-afford | **Not stopped.** 9,992 gil, 16,200 fee: the hire went through and gil hit 0. Cause below. |
| Returning unique | Offered on every list (uniquetest): Ramza's copy (unique 0x16), 3× fee (15,300 / 16,200 / 25,200), Brave 60 Faith 62, job Archer Lv1. Keeps a generic name ("candidate name field not recognized"). I hired one by accident while testing the afford check (test save only). |
| Poachers' Den | The TIC Den has no shop: only Process Carcasses (carcass → item for a fee) and Sell Carcasses. Probe on two processings: carcass counts at 0x11A7A27 and 0x11A7B5F went 1 → 0 (plus 4 bytes at 0x11A7A7B..0x11A7ADD, likely list order). |
| Area preview | 3 units in a Fire area while aiming (Jeanne at our own group), moved, moved back. The units' records (unit +0x1B8..) hold only the unit index and flags; **no damage or hit % is filled while aiming**. Two HUD dumps captured (the player's single-target box: UnitInfoLeft/Right pieces). |
| Battle (Siedge Weald, Black Goblins) | Stopped early: the goblins stayed below the hill and the fight would have taken 20+ minutes. Not covered: axe on two foes, Flame Rod Oil, steal/break, Charm, the gil battle-end line. |

## Guild flow (from "guild afford" lines)
0x14 list → 0x2B grid → 0x15 recruit page → 0x2C confirm box → **0x2E** (hire runs here: fee taken 170 ms after
the state changes) → 0x18 "Alliance Forged" → 0x14. My check waited for state 0x30, which this flow never uses.
Next build: act on 0x2C → 0x2E when gil < scaled fee (set the state back to 0x2C or 0x15 before the hire runs), or
better, find the game's own gil check for this step and feed it the scaled fee (the log's "menu gil check value
16200" shows the value is written, so the game's check may run on a different field).

## What the next build needs
1. Guild: the 0x2E fix above (still behind Tests\guildafford.txt), then one Guild check.
2. Den: Regabond's item 2 must change shape. Options: (a) lost gear goes back to the bag after a set number of battles
   ("the poachers found it"), (b) a fake carcass entry in Process Carcasses that yields the lost item for its
   price (needs the carcass list code), (c) lost gear sold at the Outfitter. My pick: (b) if the carcass list
   is a plain id/count array (looks like it: 0x11A7A27 / 0x11A7B5F), else (a).
3. Area preview: the records aren't filled while aiming, so the preview has to run the AI's whole-area forecast
   (0x28198C + 0x281CE8 with flag 0x186AF80 = 1) once per aim change.
4. Returning unique: the name field for the candidate isn't found ("Ramza II" not shown).
5. Battle checks still open: axe two foes, Oil, steal/break → Den list, Charm same gender, gil line. Best done in
   an easy random battle (Mandalia, Tests\testbattle.txt) on the next launch.
