# Next test run: one launch, one script (2.23.1, 2026-12-26)

One game launch, one short battle; the logs do the checking, so each step is "do it and move on".
Last run: research/test_run_2_21.md.

## Before the launch
1. Logs\enable.txt present (battle log). Store Regabond's saves (save_swap.ps1 use geo-1223; restore after).
2. Test switches in Tests\: guildafford.txt, uniquetest.txt, areapreview.txt, repairtest.txt, testbattle.txt (fixed Mandalia foes);
   Fallen\repair.txt absent (so repairtest.txt seeds it);
   procstack.txt is already there.
3. Party for the battle (deployment order in geo-1223): Jeanne (Black Mage, Flame Rod, Fire), Agrias (Geomancer, axe?
   check: the axe user is unit job 86 Br94 Fa7 in earlier logs), Zell, Swift, Ramza. Swap in an axe user and a
   Steal Heart / Charm user if quick (Equip/Abilities screen), else skip those steps.

## In town (Gariland: Outfitter + Guild, one stop)
1. **Outfitter, Repair rows (2.23.0):** Buy > weapons tab. Expect two extra rows marked new: Dagger at 35% of its price
   (~17) and Mythril Knife at its full price. Log: "repair: tab N: 2 row(s) added" and "repair: row ..: item 0x1 priced".
   Buy each once: the row goes away; log "repair: bought item 0x1 x1". If a row shows a wrong name, icon or price, or
   the list breaks, note it and move on. Check another tab shows no repair rows.
1b. **Outfitter:** spend down to ~10,000 gil (Fuma Shuriken 880 each), as last time.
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
8. **Steal/break:** only if a foe does it. Log: "steal: unit N loses item 0x.." then at battle end "Lost gear: unit N:
   stolen 0x.. -> recovered (battle won)" or "destroyed 0x.. -> Repair at 35%".
   Victory screen probe for later (stolen items on the rewards list): not built yet; nothing to do.
9. Finish the battle (auto-battle where it doesn't ask for a target). Log: "gil: battle end, total ..." and
   "battle end probe: roster update returned R; party standing ..; foes standing ..; game vars changed ...".
10. **Retreat probe (2.23.1, optional, only if the game offers a way out of a battle):** in the battle menu look for a
   retreat / escape / return-to-world-map option. If there is one, start a second random battle and use it at once.
   The "battle end probe" line of the retreat is compared with the win's: a game variable or return value that differs
   tells a retreat apart (Regabond: a retreat counts as a loss for stolen items). If no such option exists, note it.

## After
- Close the game and Reloaded-II, restore and verify Regabond's saves, remove the test switches (leave procstack.txt) and
  Fallen\repair.txt if the test rows are still on it.
