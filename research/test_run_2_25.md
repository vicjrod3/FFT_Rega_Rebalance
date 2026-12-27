# 2.25.0 test run (2026-12-27, driven by Claude)

| Check | Result |
|---|---|
| Recruit grid | "gil 5,370 / gJP 1,238", label first, labels grey from the first look, numbers a bit smaller than the name. Passed. |
| Unique name | "Rapha II" (then "Agrias II" after a reload) on the grid and the recruit page. Passed. |
| Real hire | Agrias II joined for 15,600 gil; Units roster portrait correct. Passed. |
| Shop | Ordinary gear has no star or Tier line. No Legendary item on sale to check. |
| Guild-page portrait | Wrong: Rapha II showed young Ramza, Agrias II Dycedarg. The face probe ran (mod log), see DECISIONS 16. |
| Refusal | Ran (log: hire refused, 0xB811 text looked up) but the grid came back empty, no box; the next confirm went to the recruit page; no gil taken. |
| Job box JP | New finding: on the recruit and Status pages the gJP number is drawn over the JP number ("JP 8803", "373"), "gJP" has no number. |
| Axe cleave | Not run: Agrias held a Platinum Sword and Gariland sells no axes. |

Note: autosaves rotate, so the original 12/25 14:19 autosave was gone after the first battle; the second half ran from
a later Gariland autosave (dirks sold back).
