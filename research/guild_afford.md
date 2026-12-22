# Guild: can-afford check for the scaled fee (research, 2026-12-22)

The problem: 2.9.1 scales the hire fee (vanilla 1,000 + gear, plus 100 per level), but the menu's affordability check
uses the game's own price. With gil between the two, the hire goes through. AddGil (0x284684) clamps at 0, so the
player pays everything they have and still gets the recruit.

Found so far (read-only):
- The two hire sites (0x2EF292, 0x2EF5AF) call the fee routine 0x2EEC2C, negate it and call AddGil. They don't check gil.
- The gil variable is game var 0x2C, read through GetVar 0x2E9898. Only five functions read it.
- One of them, 0x2EDCC0 (Guild menu step, no direct callers, so it's called through a table), compares gil with one
  global at 0xD49460, at 0x2EDEB5. If gil is lower, it shows message 0xB811 (likely "not enough gil"). If not, it goes on
  to 0x36CB1C. That single value looks like the gate for opening the recruit list (the cheapest price?), not each
  recruit's own fee.
- So the per-recruit check, if there is one, uses the price the menu itself shows, which isn't drawn from 0x2EEC2C.

Fix options:
1. Raise the 0xD49460 value to the scaled fee of the selected recruit while the list is open. That needs proof that
   it's per recruit. Next step: log its value while browsing (read-only), in the next test session.
2. In the hire path, when gil is below the scaled fee, cancel the hire. That needs a hook just before the hire site
   that can skip it; the hire site is mid-function (0x2EF5A8), so this means a mid-function hook. That's riskier, so
   not built without a test.
3. Simplest stopgap: none in code; the fee board already shows the scaled fee (UiTextProbe), so players see the real price.

2.9.13 logs the value at each hire (`guild: hire fee ...; menu gil check value N`). Blocked on that test.
