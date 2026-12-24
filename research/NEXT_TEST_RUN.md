# Next test run: one launch, one script (2.22.0, 2026-12-24)

One game launch, one short battle; the logs do the checking, so each step is "do it and move on".
Last run: research/test_run_2_21.md.

## Before the launch
1. Logs\enable.txt present (battle log). Store Regabond's saves (save_swap.ps1 use geo-1223; restore after).
2. Test switches in Tests\: guildafford.txt, uniquetest.txt, areapreview.txt, testbattle.txt (fixed Mandalia foes);
   procstack.txt is already there.
3. Party for the battle (deployment order in geo-1223): Jeanne (Black Mage, Flame Rod, Fire), Agrias (Geomancer, axe?
   check: the axe user is unit job 86 Br94 Fa7 in earlier logs), Zell, Swift, Ramza. Swap in an axe user and a
   Steal Heart / Charm user if quick (Equip/Abilities screen), else skip those steps.

## In town (Gariland: Outfitter + Guild, one stop)
1. **Outfitter:** spend down to ~10,000 gil (Fuma Shuriken 880 each), as last time.
2. **Guild, can't-afford:** pick the returning unique (3× fee, ~15,000+) and press Recruit, Recruit. Expect: no hire,
   gil unchanged, back on the recruit page, maybe the "not enough gil" message. Log: "guild afford: hire refused ...
   state 0x2E -> 0x15". If the menu sticks, press Escape and note it.
3. **Guild, returning unique name:** the list should show it as "<name> II" (log: "named ..." or "candidate name
   text found at +0x.."). Then hire an affordable recruit (~5,000): the fee shown is the one taken.
   (If the name only goes on after hiring, the log says "roster slot N renamed"; that needs the unique hired, so
   leave it unless gil allows.)

## One battle (Mandalia, Tests\testbattle.txt)
4. **Area preview:** aim Fire at 2+ units (our own group at the start is fine), hold 2 s, move one tile, hold, cancel.
   Log: "area preview: AI forecast ... list:" with each unit's record (damage / hit % bytes). If the game freezes
   or the aim cursor breaks, note it (the probe is the risky part of this build).
5. **Flame Rod + Oil:** Jeanne attacks with the Flame Rod a few times. Log: "extra status record 101 (19%) landed".
6. **Axe cleave:** if an axe user is in, one swing with two foes in the three tiles.
7. **Charm on the same gender:** if anyone has Charm / Steal Heart.
8. **Steal/break:** only if a foe does it. Log: "Den returns: ... lost, back in 3 battles".
9. Finish the battle (auto-battle where it doesn't ask for a target). Log: "gil: battle end, total ...".

## After
- Close the game and Reloaded-II, restore and verify Regabond's saves, remove the test switches (leave procstack.txt).
