Test switches - all off by default. Each is a file in this folder; restart the game after adding or removing one.

hpcap.txt (copy hpcap.off.txt to hpcap.txt) - HP cap test (the 9999 cap itself is on by default since 2027-01-01, Configure Mod "HP cap 9999"; this file only adds the boost):
 - Max HP/MP can go up to 9,999 instead of 999, and (2.10.6) the damage/healing cap per hit is 9,999 too.
 - The number inside hpcap.txt (default 1500; 0 = only lift the cap) is given as max HP to the first unit in the battle
   table when a battle loads, so you can see a 4-digit HP on the HUD, status screen and heal popups.
   Put 0 in the file to skip that.
 - While it's on, the battle log lists where any shown "999" or "1500" text comes from (status-screen probe).
 - Reloaded's console and the battle log show "HP cap TEST ON" while it's active.
 - To turn it off: delete hpcap.txt and restart. Saves are not affected either way.

uigate-off.txt (2.10.7) - for comparing timings only:
 - The mod's screen text work then runs every frame, as before 2.10.7, instead of only after an input or a menu change.
 - With Logs\enable.txt present, the battle log gets a "ui timing" line every 5 s on busy screens either way.

menuprobe.txt (2.10.8) - recruit-inspect research, read-only, needs Logs\enable.txt:
  each time a screen settles after a button press, logs which bytes of the game's menu data changed
  ("menu probe N:" lines). Make this file, then open Units > a unit > Jobs > a job card > Learn Abilities,
  pausing a second on each, and back out the same way. Delete the file afterwards.
  2.12.6: each settle also logs the screens that are up ("menu probe N screens:" - shown UIs and their widgets).

secondreaction.txt (2.11.0) - reaction fall-through test, needs Logs\enable.txt:
  your units (battle slots 16-20) also hold Counter whenever they're hit, so a unit with one equipped after-hit
  reaction (Vanish, Shirahadori, Magick Counter...) has two. When the equipped one fails its roll, Counter should
  roll next; the log shows "reaction test:", both rolls, and "triggered after 1 earlier reaction(s)".
  First Strike doesn't count: it acts before the attack, not after the hit. Delete the file afterwards.

testbattle.txt (2.11.1) - fixed test enemies in every Mandalia Plains random battle:
  Red Dragon and Dragon (Dragonheart), Knight with First Strike, Archer with Archer's Bane, White Mage with
  Mana Shield, Chemist with Auto-Potion, Monk with Cup of Life, Knight with Soulbind, two Lv1 Goblins (crystals).
  Each battle's always-present slots get them first, the rest appear by chance as usual. Levels follow your party
  (the Goblins are Lv1). Create the file, start the game once and restart it (the table is put in place at start),
  then walk around Mandalia Plains until a battle starts. Delete the file and restart to get normal battles back.

hudwatch.txt      - logs the battle HUD layout (research only; costs up to 16 ms per look while on).
naturewrath.txt   - Nature's Wrath also answers weapon hits (probe for the Geomancer innate; off = vanilla).



procstack.txt (2.18.0) - spell + status on one weapon (Regabond's P8 question), needs Logs\enable.txt:
  the Flame Rod still casts Fire on every hit, and now also has a 19% chance (scaled by the target's Brave rules) to
  inflict Oil, using the Flail of Flame's status record. Check that Oil lands on some hits, that Fire is still cast,
  that the damage number is unchanged and the hit isn't counted twice. The battle log shows "extra status record
  101 (19%) landed/missed" after each Flame Rod hit. The item text doesn't mention Oil yet. Delete the file to go back.

areapreview.txt (2.20.0) - area-damage preview research, read-only, needs Logs\enable.txt:
  logs what the game has ready while you aim an area attack, so the preview can reuse the game's own forecast box.
  In a battle: aim an area spell (Fire, Cure...) so 2 or more units are inside the area, hold the cursor 2 seconds,
  move it one tile, hold again. Do the same with an axe Attack with foes beside the target. Then back out.
  2.22.0: on each aim change it also runs the game's AI forecast for the whole area once ("AI forecast" lines).
  The log gets "area preview:" lines (the units in the area and their forecast data) and up to two
  "ui text (area target ...)" dumps of the numbers on screen. Delete the file afterwards.
  2.24.0 (TEST): also the display. With 2+ units in the aimed area, the forecast box's damage number lists every
  unit's forecast damage ("37, 61, 50"), no hit chance. Works without Logs\enable.txt (that only adds the log lines).

guildafford.txt (2.22.0) - Guild can't-afford check (TEST), works best with Logs\enable.txt:
  a hire whose scaled fee is above your gil is refused before any gil is taken (2.23.2: the game's own message step
  shows "not enough gil", then the recruit list). 2.23.4: shown in the recruit screens' own message box.
  Try one recruit you can't afford, then one you can. The log lists every Guild menu state change.
  If the confirm box stays up or the menu stops answering after a refusal, press Cancel; the log tells me why.

uniquetest.txt (2.21.0) - returning-unique test: every Guild list offers one story character from your roster
  as a returning copy ("Agrias II" etc., 3x fee, the unique's Brave/Faith), with nobody lost. Look, don't hire it.
  2.24.0: the copy is the character itself (portrait, sprite, own job, own stats scaled to the party's level), so
  hiring it in this test would put the same character in the roster twice: keep your gil below its fee.

denprobe.txt (2.21.0) - Poachers' Den research, read-only, needs Logs\enable.txt: at every shop or Guild payment
  the log lists which save bytes changed. Buy two items at the Poachers' Den, then delete the file.


repairtest.txt (2.23.0) - shop Repair rows (TEST), works best with Logs\enable.txt: when the repair list
  (Fallen\repair.txt) is empty, it puts one Dagger (35%) and one Mythril Knife (100%) on it at launch.
  Open an Outfitter's Buy > weapons tab: both should show as extra rows marked new, the Dagger at 35% of its price
  and the Mythril Knife at its full price. Buy each once: the rows should go away and the log says "repair: bought".
  Delete the file afterwards (and Fallen\repair.txt if anything is left on it).

dialogprobe.txt (2.40.x) - research, needs Logs\enable.txt: logs which battle message routine opens the generic message
  window ("dialog probe:" lines). Changes nothing.

hurtallies.txt (2.40.x) - test setup: a player unit that starts its turn at full HP drops to 70% (battle only, not saved),
  so Encore Step and other heals have someone to heal. The log shows "test: unit N HP set to ...". Delete to go back.

teststock.txt (2.41.x) - Defender (knight sword) priced 100 and listed from Chapter 1 in every shop. Did not make it
  appear in test 4 (something else hides it); kept for a later look.

encoreapply.txt (2.40.x) - Encore Step's heal is applied through the game's own result routine (logged).

freejp.txt (2.41.x) - Guardian, Stand Fast, Inner Calm, Kotetsu and Murasame cost 1 JP so a test run can learn them
  without a save edit (Options/FormulaText/Abilities/TestFreeJp, made by tools/test_free_jp.py). Restart the game after
  creating or deleting it.

oilbomb.txt (2.41.x, obsolete: Regabond picked the Oil Flask item) - the Snowmelt Bomb stands in for the Oil Bomb (no element, on-hit Oil, options row 101); its name
  stays Snowmelt. Tells whether a thrown bomb applies its weapon's on-hit status (research/new_items.md).

nozodiacmarks.txt - turns OFF the zodiac compatibility tiles (whole-tile colours since 2027-01-01: green best, blue good, white neutral, red bad) (on by default since 2026-12-30). With the file
  present and the game restarted, no colours are drawn. During a unit's turn, every other unit's tile
  shows green (150%), blue (125%), white (neutral) or red (75%) for its compatibility with the active unit.

nooilarea.txt - the Oil Flask (item 248, was Echo Herbs) hits its target only, without the radius-1 area. For a
  crash or a wrong area in the Oil Flask test.

hdlooks.txt (N6 E14, 2026-12-31, research build, untested) - full HD look fix:
  look pool records 10..14 (the 11th to 15th distinct look in a battle) draw from their own HD sheets and show their
  own portraits instead of a scrambled copy of the 10th look's sheet; random battles allow 9 enemy looks instead of 4
  (unit count unchanged, 11); story battles keep 9. Every patched spot is checked against the stock code first: if
  anything differs (another mod, a game update) it stays off and says so in Reloaded's console.
  Known gap: after a mid-battle resume, looks 11..15 may show a wrong portrait.

Missions for random battles (2026-12-31, untested; research/encounter_missions.md):
 - on by default: about 1 random battle in 3 gets a mission (Defeat the leader / Protect the VIP / Survive 6 turns /
   Defeat half of the enemies), shown on the opening banner; Leader and Survive can bring 1-2 hidden reinforcements.
 - nomissions.txt - no missions. nomission_r1.txt / nomission_r2.txt / nomission_r3.txt / nomission_r5.txt / nomission_r6.txt / nomission_r14.txt - drop one (r14 = hold the outlined tile).
 - ramzahp.txt - test only: Ramza gets max HP x5 (up to 9999 while the HP cap is lifted, else 999) and full HP at the first turn of every battle. Battle only, nothing saved. Delete the file to turn it off.
 - nobannerwait.txt - the objective banner at the start of a battle stays 1 second, as in the stock game (the mod keeps it 4 seconds).
 - nobravestacks.txt - Brave/Faith stacks off (they are on by default since 2027-01-01; Configure Mod "Brave/Faith stacks" is the player switch). The old bravestacks.txt no longer does anything.
 - noprestigelist.txt - prestige jobs are not listed on the job screen (on by default since 2027-01-01; Configure Mod "Prestige jobs" turns the whole feature off). noprestige.txt / noprestigelooks.txt / noownsprites.txt / noprestigefaces.txt - the job data / the figures / their own sprites / their faces off. The old prestigelist.txt no longer does anything.
 - missionsalways.txt - every random battle gets a mission (for testing). missionkind.txt holding a kind (Hold, Leader, Vip, Survive, Rout, Treasure) - every mission is that kind. noreinforcements.txt - no reinforcements.
 - enemies1hp.txt - TEST ONLY: every enemy drops to 1 HP at the start of each turn, to reach a battle's end fast.
 - novipai.txt - the enemy AI values the VIP like any other unit (normally half).
nostoryloadouts.txt - the Ch1-4 story battles keep the vanilla enemy loadouts (research/battle_audit.md).
noribbonaward.txt Turns off the Ribbon award (a win at Riovanes Castle Roof, battle 433, lists the Ribbon once per save).
nobonus.txt       Turns off the mission bonuses (R7 nobody falls, R8 win fast, R9 leader first, R10 spare a foe, R4 the chest behind their lines); nobonus_r4/r7/r8/r9/r10.txt one each.
bonusalways.txt   Every random battle gets a bonus (for testing; normally 1 in 3).

weather.txt       (test) force every random battle to one weather kind (e.g. "fog"); weather itself is on by default now (Configure Mod > Weather).
nosnowground.txt  turn off the snow-covered ground on Snow rolls.
fogreach.txt      (test) fog cuts ranged reach by 1 again (the pre-2027-01-01 rule) on top of the miss chance.

2027-01-02 batch (all on by default; each file turns one piece off):
 - skip.txt         one class name per line (# comments): those pieces don't install (e.g. BombLookup, AutoProceed,
                    GilEconomy.Start, GilEconomy.Battle). For finding which piece breaks something.
 - noarmorhp.txt    armor HP back to flat amounts (the percent hook off). noarmormp.txt - only the MP percent off.
 - noknightframe.txt heavy armor and helms count from the unit's own HP, not the knight frame.
 - nodkfaith.txt    the Dark Knight command's spells use normal Faith.
 - nojobmev.txt     no job magick evasion.
 - nop4.txt         Concentration and Archer's Bane as before P4 (Concentration ignores all evasion; the Bane blocks
                    arrows and bolts only).
 - nostorychoice.txt no story-choice rewards. nostoryenemies.txt - Mandalia's enemy list stays the same on both answers.
 - araguayclones.txt TEST ONLY (off by default): Araguay Woods adds two Goblins and a Red Panther on the hard answer.
                    They don't appear yet (the game builds no unit from an entry added at load).
 - noshoutai.txt    monsters with Shout don't favour it.
 - noheaveknockback.txt Heave without the sure knockback.
 - nomonstertwins.txt the duplicate monster jobs 169-173 keep their own stats.
 - nooptimize.txt   Optimize picks gear in the game's order.
 - nops5b.txt       enemies keep the game's gear roll.
 - storychoiceprobe.txt TEST ONLY: Dorter Slums adds a hidden unit that comes in on the first turn (the enemy-list path).
