# Next test run (2.31.0, installed 2026-12-28; all test switches on in the installed copy)

Switches in the installed mod folder:
- Weather.txt: weather is on.
- Tests\weather.txt: forces a weather kind; it holds "snow" and is re-read at each encounter.
- Tests\weatherprobe-later.txt: installs the probe hook. Creating Tests\weatherprobe.txt between battles turns the probe on.
- Tests\geareffects.txt, ninjadw.txt, dwpenalty.txt: the gear tests below.

Any save; never save. Logs: Logs\battle-*.txt.

1. **Snow (random battle):**
   - snowflakes draw on a random map;
   - the lighting looks snowy;
   - a Fire spell logs the snow cut (x3/4).
2. **Fog:** write "fog" to Tests\weather.txt and fight another random battle.
   - Bows and guns have 1 less range ("fog reach" lines in the log).
   - Does the tint read as fog?
3. **Probe:** create Tests\weatherprobe.txt, then fight a battle.
   - At the 3rd turn: does rain start mid-battle, and does the orange tint show?
4. **Protect/Shell fix (2.30.1):** a Geomancer casts Tremor on rock (Protect) or uses wood (Shell).
   - The status ends at the caster's next turn start.
5. **Knives:** a unit with a knife shows +1 Speed, a flail -1 Speed, Armor -1 Move (the status screen and the move range).
6. **Flail hits:** about 40% knock the target back. No Rush cast. Log line "flail knockback".
7. **Axe cleave:** units on the side tiles take about half (log "axe side tile").
8. **Wizard's Rod:** casts Fire, Thunder or Blizzard only.
9. **Ninja:**
   - On the equip screen, a Ninja without Dual Wield can put a ninja blade in each hand. The off-hand list may still offer only shields; if so, the list builder needs the bit too.
   - In battle: two strikes per Attack (log "ninja dual wield").
   - Each strike logs "dual wield: XA a -> b (80%)".
   - Also check: does the Doublehand bonus apply to a two-handed-only weapon?

# Next test run (2.28.0)

Test save: say "set up" (geo-1223), or your own save with a Geomancer.
1. Geomancer casts Geomancy directly (Tanglevine on grass is fine): the Potion number on the Geomancer.
   Try 2-3 different spells (Tremor Protect, Wind Slash Shell, Torrent CT).
2. Guild, vanilla refusal: with gil under 1,500, pick Recruit on the Guild menu (the vanilla message).
3. Guild, ours: with more than 1,500 gil, try to hire a recruit you can't afford.
4. Guild: recruits' levels mostly a few below your party's; jobs mostly basic/mid ones.

## For Regabond's next run (after 2.29.4, 2026-12-27)
1. Hurt Geomancer on grass casts Tanglevine: Potion heal number shows (I couldn't get Agrias hurt; at full HP the bonus is now skipped silently - verified).
2. Geomancer attacks from a tile whose Geomancy it hasn't learned: no cast (log: "hasn't learned its tile's Geomancy").
3. Snowstorm / Sinkhole bonus if you reach snow or wasteland.
4. Same-gender Charm / Steal Heart lands.
5. Rare gear stolen or broken in a real battle -> shows in a shop as "(Repair)" / "(Recovered)"; stolen items on the victory screen.
Repair test rows are off; restore by moving Tests/_off-20261227/repairtest.txt back to Tests/ and repair-testrows.txt to Fallen/repair.txt.
