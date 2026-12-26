# Test run 2.23.1 (Regabond ran it, 2026-12-26; log research/logs/battle-20261225-2149.txt)

| Check | Result |
|---|---|
| Repair rows (Dagger 35%, Mythril Knife 100%) | Prices, buying and row removal work. **Bug:** the first draw showed full price; the price was set after the widget had drawn the row. Fixed in 2.23.2 (the price is set before the row push 0x199BC8). |
| Guild can't-afford | Hire refused, no gil taken. **Bug:** blank recruit page afterwards and no message. 2.23.2 sends the refusal to the game's message state 0x18 (the "Alliance Forged" step, which returns to the list) with message 0xB811. Needs a look. |
| Returning unique | Offered (unique 0x16 Mustadio as candidate 4, Arnott, 3x fee 16,800) but as a generic copy with its generic name; the name isn't in the candidate record in any text encoding the search knows (likely a name index). Still open. |
| Grid gJP text | The number drew over the "gJP" label (right-aligned width estimate ran short). 2.23.2 lays it out from a fixed label place, number after it. Banner-style pieces still aren't found when the grid is built (no "banner JP label" line), so the label is the grey grid text. |
| Normal hire (Aubrey) | Fine. |
| Area preview forecast | Ran on each aim change, no freeze; the forecast fills the records at +0x1B8 (e.g. 0x27 next to the hit). Display not built yet. |
| Flame Rod Oil | The 19% extra status roll ran on all 3 hits (all missed). Works. |
| Gil line, battle end probe | "gil: battle end, total 25045"; probe: roster update returned 0, party standing, 0 foes standing, 5 game vars changed (0x1A, 0x1B, 0x1C, 0x21, 0x27). One win only, no retreat to compare. |
| Not covered | Axe cleave, Charm on the same gender, steal/destroy, retreat. |

## 2.23.3 run (Regabond, 2026-12-26; log research/logs/battle-20261226-0100.txt)
| Check | Result |
|---|---|
| Repair rows | Rows missing on the first open; they showed after a tab change or a purchase, at the right prices, and went away when bought. Cause: the first open (0x36A9D8) calls the list builder 0x288E54 itself, not the tab routine we hooked. 2.23.4 hooks 0x288E54 (Buy lists only: caller -1, mode 0). |
| Unique name | "Agrias II" shows on the grid and the recruit page (passed), fee x3 = 15,300. Regabond wants her real portrait, sprite and scaled stats. |
| Can't afford | Hire refused, no gil taken, but the box was blank (Continue returned to the list). Cause: 0x2D541C is the command menu's box (UI 0x148), not drawn on the recruit screens. 2.23.4 opens the recruit box (0x2C40BC, "Alliance Forged" id 0xF821) with the 0xB811 text swapped in. |
| Grid text | gJP grey good; "gil" should be grey too; values a bit smaller, labels a size smaller; the number still overlapped "gJP". 2.23.4: values 25/32, labels 5/8 and grey, "gil" its own piece, room for "gJP" 50 px. |
| Axe | Hit 2 foes (passed); the box showed only the selected one. Nature's Wrath answered only the first: the innate took one victim per swing. 2.23.4 queues a cast per unit hit. |
| Area preview | Forecast logged for every unit in the area (damage +0x1C4, hit +0x1EA); HUD dump taken. Display: Regabond wants base damage on each unit, no hit %. |

## 2.24.0 run (Regabond, 2026-12-26; log research/logs/battle-20261226-1222.txt)
| Check | Result |
|---|---|
| Repair rows | Passed: rows on the first open (log "list kind 5: 2 row(s)"), both bought at 35% / 100%, rows gone. |
| Unique | Agrias sprite on the grid, Holy Knight, Lv43, scaled stats (passed). Name "Agrias" with no "II": a story name id ignores the name text. Portrait wrong: Dycedarg's face. Dycedarg is sprite 9 = job 30 x 2 - 0x33, the generic female face formula, so the recruit page reads its face as a generic (char id 0x81) somewhere. 2.24.1 keeps the candidate's generic name id (text shows) and logs the record and menu unit bytes (face probe). |
| Grid text | Labels lower but not smaller: the inline scale codes don't size these pieces. Grey only after a recruit page (the grey was measured from the unit card). Regabond: "gil" before its value; gJP position good. 2.24.1 sets the pieces' size fields (+0x48/+0x4C), grey known up front, "gil 5,370". |
| Can't afford | Refused, no gil taken; no box; Continue went to the Guild menu. Cause: the state word was written directly; the game changes state through 0x2C4880, which also tells the Guild UI. 2.24.1: 0x2C4880(grid) then 0x2C40BC(0xF821, grid), as the 0xF82B/0xF826 boxes do. |
| Area preview | Forecast box listed each unit's damage ("194, 238, 26") with the cursor on a unit; empty squares show no box at all. Shelved by Regabond (switch off). |
| Nature's Wrath | Swing hit 2 foes, both queued; one cast ran. The re-queued reaction word was cleared by the game after the first cast. 2.24.1 re-queues on the runner's next call. |
