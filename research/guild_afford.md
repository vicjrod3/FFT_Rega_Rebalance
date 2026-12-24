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

## 2026-12-24: static follow-up (no build)
- 0x2EDCC0's check (0x2EDEB5) is the **Recruit command's entry gate**: first a free roster slot (0x2EE37C over 0x32
  slots, else message 0xB822), then gil (var 0x2C) >= 0xD49460, else message 0xB811 via 0x2D541C(msg, -1), menu
  step [rbx+0xC] = 3. Vanilla has no per-recruit check because every recruit cost the same.
- The other gil readers (0x2D04B8, 0x345FE4, 0x370EDC, AddGil 0x284684) aren't in the hire flow; the confirm
  window doesn't check gil either.
- The hire runs from GuildFrame's result dispatch: 0x2EF390 `sub ecx, 0x18; je 0x2EF5A8` (fee 0x2EEC2C, AddGil,
  then 0x2C4880 adds the unit), and a second path at 0x2EF28B.
- A real fix means a mid-function patch on that dispatch: if gil < the selected recruit's fee, show 0xB811 the way
  the entry gate does and take GuildFrame's cancel path instead of 0x2EF5A8. The cancel path's state values aren't
  known without a live look, so it is not built blind.

## 2.21.0 (2026-12-24): built behind Tests\guildafford.txt
- GuildFrame is 0x2EEE30 and switches on the menu state word 0x1848BB0. State 0x30 jumps straight to the hire
  (result code 0x18 → 0x2EF5A8: fee, AddGil, sound 0x2C4880, 0x2C40BC, roster copy). States 0x18/0x1D, 0x31, 0x32,
  0x35 have their own branches; 0x14 is the recruit list (the hire paths test for it).
- The hook runs at GuildFrame's entry: when the state is 0x30 and gil < the selected recruit's scaled fee, it puts
  the state back before the hire code runs. First refusal: the state seen just before 0x30; later ones: 0x14. Every
  Guild state change is logged ("guild afford: state A -> B") so one run shows which return works.
- Not done: the "not enough gil" message (0xB811 through 0x2D541C(msg, -1), as the entry gate shows it). It needs the
  frame's message step, which the state log will show. The fee board already shows the scaled fee.
- If the confirm window stays up or the menu stops answering after a refusal, that's the wrong return state: back
  out with Cancel, and the log says which state it was.
