# 2.25.2 test run (2026-12-27, driven by Claude; log battle-20261226-2030.txt)

| Check | Result |
|---|---|
| Recruit page portrait | Mustadio II (char 0x16, flags 0x90): correct. Rapha II (char 0x19, flags 0x41): young Ramza again. The two hooked face routines are not called by the recruit page at all (only by the list header with roster slot 0 and by battle placement), so the page uses another face path. Lead: both wrong ones (Rapha, earlier Agrias) are female (flag 0x40). |
| Job box JP | Still overdrawn on the recruit page ("JP 2092", "JP 3084") and Status ("JP 373"). The 2.25.1 move didn't happen: the number's layer is the TextBoardJp component's root (no parent pointer), so the climb stopped at once (no "goes in" log line). Next: go out through the component's reference node (recorded chain). |
| Refusal | Ran (hire refused, fee 15,300, gil 5,332; state 0x2E -> 0x15, box called) but still no box, and the recruit page lost its middle panel; Enter reopened the confirm; Cancel went back to the grid. No gil taken. Going to a state from the hire state doesn't rebuild that state's screen. Next idea: refuse earlier, at the confirm (0x2C) the way Cancel leaves it. |
| Axe cleave | Giant's Axe on Agrias, two swings at an adjacent Red Panther: "axe cleave ... 0 foe(s) in the area, 0 ally tile(s) left out" both times and no damage line for Agrias; the panther stayed at full HP after the first. The cleave's area marked no tiles here. Needs a look before the next run. |
| Timing | Average mod time per frame on the recruit/Status pages is now 0.05-0.9 ms (was 4-8 ms), but a full values pass still costs ~16 ms, now every 12th frame while the page is up. Still a hitch; next: find what in the pass costs 16 ms. |
| New | Equip list: Slasher's Equipped/Held column showed "020,400" (a number drawn over "0 / 2"); likely the fee-text pass writing into a reused piece. |

Gil was spent on dirks on the test save only (restored). Test switches guildafford/uniquetest removed; hpcap.txt (Dec 24) and procstack.txt were already there and are left as they were.
