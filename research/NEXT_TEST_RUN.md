# Next test run: one launch, one script (overnight build, 2026-12-24)

Regabond: in-game testing is slow, so everything waiting for a check is in this one ordered script. One game launch,
as few battles as possible; the logs do the checking, so each step is "do it and move on".

## Before the launch
1. Logs\enable.txt present (battle log).
2. Test switches to create in Tests\: areapreview.txt, denprobe.txt, procstack.txt (already there), and
   guildafford.txt (the can't-afford check, if it's still behind a switch when the build is done).
3. A save with: enough gil for one Den purchase but NOT enough for a high-level recruit, a unit with an axe, a
   caster with an area spell (Fire/Cure), a Flame Rod user, and a foe with Steal or Rend (or Mandalia random battle
   with Tests\testbattle.txt for fixed foes).

## In town (no battle)
1. **Poachers' Den:** buy one item, then buy a second one. (den probe: two AddGil diffs; one shows the stock count.)
2. **Warriors' Guild, can't-afford check:** open the recruit list, pick a recruit whose fee is above your gil and
   try to hire. Expect the game's own "not enough gil" message and no hire; gil unchanged. Then hire one you can
   afford: the fee shown is the one taken.
3. **Guild, returning uniques:** if a remembered fallen unique is in Fallen/uniques.jsonl, look for "<name> II" in
   the list (1 in 3 rolls); the fee is 3×.
4. Outfitter: glance at a few prices (2.21.0 curve: Ch1 weapons ~50-400, Potion 30, Phoenix Down 150).

## One battle
5. **Axe cleave:** one swing with two foes in the three tiles. Log: "axe cleave (hit): ... 2 foe(s) in the area".
6. **Area preview probe:** aim an area spell at 2+ units, hold 2 s, move one tile, hold 2 s; same with the axe
   Attack. Log: "area preview:" lines and "ui text (area target" dumps.
7. **Flame Rod + Oil (procstack):** a few Flame Rod hits. Log: "extra status record 101 (19%) landed".
8. **Steal/break:** let a foe steal or break a piece if one can (otherwise skip). At battle end the log says
   "Den returns: N broken or stolen item(s) kept" and Fallen/den.txt lists them.
9. **Gil log:** at the battle's end, "gil: battle end, total ...". After the battle, back in town, nothing to do.

## After
- Delete Tests\areapreview.txt and denprobe.txt; rename hpcap.txt to hpcap.off.txt.
- Send me the newest Logs\battle-*.txt (or just tell me; I read it from the mod folder).
