HP cap test (2.10.1) - off by default.

To turn it on: copy hpcap.off.txt to hpcap.txt (same folder) and start the game.
 - Max HP/MP can go up to 9,999 instead of 999. The damage cap (999 per hit) is unchanged.
 - The number inside hpcap.txt (default 1500) is given as max HP to the first unit in the battle
   table when a battle loads, so you can see a 4-digit HP on the HUD, status screen and heal popups.
   Put 0 in the file to skip that.
 - Reloaded's console and the battle log show "HP cap TEST ON" while it's active.
To turn it off: delete hpcap.txt and restart. Saves are not affected either way.
