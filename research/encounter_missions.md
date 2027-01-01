# Missions for random battles: secondary objectives and other win conditions (2026-12-31, research only)

Regabond: "figure out if we can set up secondary or different primary missions for random encounters."
Sources:
- skeewirt's fft-tic-reference (CC BY 4.0): Battle_CheckOutcome, BattleMsg_Dispatch kind 8, the trigger-condition
  opcodes, ScenarioSetup_ApplyRecord, Unit_ApplySpawnRecord.
- The vanilla ENTD data (research/data/encounters.tsv).
- Our own hooks.

Ids are R1…, so they can't be confused with the earlier M1–M4. Nothing is built.

## How a battle is won or lost today
- **After every action**, the game's battle check (BattleMsg_Dispatch kind 8) runs once. It's event-driven, not
  per frame.
  - **Defeat (event 400):** Battle_CheckOutcome() < 0, or Ramza/the story party members crystallised or gone.
  - **Story battles** have *trigger rows* (the EnhancedBattleEvent table, applied through the scene's scenario
    record). Their own condition words decide the end:
    - "unit HP ≤ N%", "unit on tile", "acting unit is", "character on field", "a situation flag", or the stock
      side test (opcode 22).
    - When a row fires, its event runs (victory, cutscene, defeat). That's how "Defeat Wiegraf" or "Protect Agrias"
      work.
  - **Random battles** have no scenario record, so no rows. They use the stock rule only: Battle_CheckOutcome() == 0
    starts event 402, the victory.
- **Battle_CheckOutcome** walks the 21 units twice:
  1. **Key units first.** A key unit is one whose unit byte +0x1EE has both low bits set (&3 == 3). If a key
     player-side unit is down, the battle is lost. If a key enemy is down, it's won.
  2. **Then sides.** No player unit left in the fight means a loss. No enemy left means a win.
- **Unit byte +0x1EE (and +0x05) is copied whole from ENTD byte 24** (Unit_ApplySpawnRecord):
  - bits 0xC0 are presence and 0x30 the team;
  - 0x08 is "control" (player-controlled) and 0x04 "immortal";
  - **0x03 = key unit.** No stock ENTD unit sets 0x03, so story bosses use trigger rows instead. Ramza gets 0x0B
    from his save record.

**So two "different primary" missions are pure data in random battles:**
- An enemy with byte 24 |= 0x03 is a **leader**: beat it and the battle is won, even with others standing.
- A guest-team unit (team 2) with |= 0x03 is a **VIP**: if it falls, the battle is lost.

The game's own check does the rest. That still has to be confirmed in play (probe P1).

## Limits that shape the missions
- **Look budget:** a random battle holds 4 distinct sprites and 11 units. A VIP or a special leader spends one look,
  so a mission formation has room for 2–3 other enemy looks.
- **No text box yet.** We can't put a mission line on screen. Options, from cheapest:
  1. the battle log (logging on only);
  2. the unit's name: a leader generic gets a fixed name byte from the existing name list, such as "Captain";
  3. a real message (BattleDialog_SetTextWithArgs exists in the reference, but its caller contract isn't known);
  4. **the game's own objective line:** the BattleObjective table (69 rows: "Defeat all enemies!", "Defeat
     Wiegraf!", "Protect Agrias!", with an IsProtectionMission column) holds the line the game shows for a battle.
     New rows ("Defeat the captain!", "Protect the merchant!") plus finding where a battle picks its row could give
     random battles a real mission line. That's the first thing to research for R7–R12.
  A mission the player can't see is fine for "leader" (it just ends early), but secondary objectives need a way to
  show them.
- **Random battles can't use trigger rows** without giving them a scenario record. That's a deep change, so it's not
  proposed.

## Primary missions (R1–R6)
| Id | Mission | How | Data / code |
|---|---|---|---|
| R1 | **Defeat the leader**: a named or strongest enemy; beating it wins | ENTD byte 24 \|= 0x03 on one always-present enemy (level party+2, better gear, a trophy). The others may flee or keep fighting, but the battle ends when the leader falls. | **Data** (probe P1) |
| R2 | **Protect the VIP**: a guest (merchant, chocobo, injured knight) must survive | A guest-team unit (team 2, AI "defensive" 0x08) with \|= 0x03. Losing it loses the battle. It needs one look. Regabond 2026-12-31: no "focus unit" or low-HP bait; the VIP ranks lower in the AI's threat evaluation instead (a target-score penalty, e.g. x0.5, through the AI2 target-score hook), so enemies hit it when it's exposed or low but prefer fighters. | **Data**, with AI risk (P2) |
| R3 | **Survive N turns**: a strong formation that you hold off for N rounds | Hook Battle_CheckOutcome: after N of Ramza's turns, return 0 (win). Turns come from TurnCheck, which we already hook. | **Code** (small) |
| R4 | **Reach the tile / escape**: get any unit to a marked tile | Hook Battle_CheckOutcome: win when a party unit stands on (x, y). Marking the tile needs the area preview (AreaPreview.cs) or a trap tile. | **Code** + UI |
| R5 | **Treasure hunt**: open N chests or Move-Find tiles before the enemies do | Count Move-Find pickups (TrapHooks) and win at N. | **Code** |
| R6 | **Rout**: enemies flee at 50% losses | Hook Battle_CheckOutcome: win when ≥ half the enemies are down and the leader (R1) is down. Shortens grinding fights (fights are 2–3× longer now). | **Code** (small) |

## R13: reinforcements mid-battle (Regabond, 2026-12-31)
**How the game does it** (skeewirt's reference: BattleUnitsAreFixedAtLoadAndRevealedLater,
BattleUnit_RevealOnField; seen live):
- Every unit of a battle is built at load. Nothing adds a battle record later.
- Reinforcements are units that are built but kept off the field, then revealed by an event. That happens even in a
  vanilla random battle: Siedge Weald entry 25 has a parked unit (event unit 200) that an event brings in during the
  enemies' opening turns. It took a turn and the AI moved it.
- **Presence bits (ENTD byte 24 & 0xC0):**
  - 0x80 placed; 0x40 coin flip;
  - **0x00 parked:** built, no look loaded, counted by neither budget;
  - **0xC0 hidden:** built and its look loaded, but not placed and not counted as a unit.
- **To reveal one:** event opcode 0x45 (ScenePreview_ShowEntry), then 0x44 (ScenePreview_ClaimForUnit), which draws
  it. Both end in BattleUnit_RevealOnField, which sets the unit on the field with CT 0.

**For our random battles:**
- **Data alone isn't enough.** The ENTD part is data (a parked or hidden entry on an edge tile), but the trigger is
  an event script, and our random formations don't have one to edit.
- **Small hook (code):** on a condition, call the game's own reveal for a reserved entry. Conditions could be Ramza's
  Nth turn (TurnCheck, which we hook already), the Xth enemy KO, or the leader at 50% HP. The steps are the ones the
  event uses: ShowEntry, then ClaimForUnit. It's one call per reinforcement, nothing per frame.
- **Looks:** use **0xC0 hidden** entries. Their look loads at battle start and counts against the 4-look budget, so
  they draw correctly in HD when revealed. A 0x00 parked entry with a new look would take a slot past the 10th and
  draw scrambled, unless E14 is in.
- **Unit cap:** a formation holds 16 entries, and placed units are limited to 11 in random battles (16 − 5). Hidden
  units aren't counted, so 2–3 reinforcements fit on top of 6–8 starters.
- **Missions it enables:** "hold out until help arrives" (R3 with an enemy wave at turn N); "the leader calls
  guards" at 50% HP (R1 plus a wave); ambush formations.
- **Risks:**
  - The reveal tile must be free (Unit_CheckSpawnTile refuses an occupied tile), so reserve 2 edge tiles per
    reinforcement.
  - Dropped or crystallised units keep their records, so a reveal must check the entry's on-field byte is 0.
- **Feasibility:** good. The engine path is vanilla and was seen working in a random battle. It needs the hook, a
  probe (P4: reveal one 0xC0 entry on turn 3 in a test formation) and a field in the formation generator.

## Secondary objectives (R7–R12): a bonus on top of a normal win
Each is checked at battle end through the hooks we have, and rewarded through the victory list (ExtraSpoils) or gil.
| Id | Objective | Check | Reward |
|---|---|---|---|
| R7 | No ally KO'd | at battle end, no party unit has had KO this battle (already tracked for Fallen units) | +25% battle gil |
| R8 | Win within N turns (N from the enemy count) | turn count (TurnCheck) | +JP to deployed units (the GJP pool) |
| R9 | Leader first | the R1 leader falls before any other enemy (battle log order) | one roll from E1's loot at 100% (the leader's gear) |
| R10 | Spare them | humans left asleep, stopped or charmed at the end instead of KO'd | a recruit offer of one of them (needs the Guild recruit path) |
| R11 | Thief's work | steal or poach ≥ 2 items this battle | an extra E1 roll |
| R12 | Untouched | the leader (R1) is never hit by a spell | a trophy upgrade |
Picked per battle at random (one at most), and only in random battles at first. They need a visible line (the text
problem above). Until that's solved, R7 and R8 work silently and show up in the victory list.

## How a random battle would get a mission
- **Data path (R1, R2):** the formation generator (N6 E8) writes one or two of each place's 8 formations as mission
  formations: a leader slot with 0x03, or a VIP guest. The world map then rolls them like any other formation, at
  roughly 1 in 4 battles.
- **Code path (R3–R6, R7–R12):** a small Missions class picks one when a random battle loads (scene variable 39 is 0;
  battle load is already hooked) and keeps it for that battle only. It acts in one Battle_CheckOutcome hook plus the
  battle-end hook. Nothing runs per frame.
- **WotL Rendezvous battles** have their own rows and rewards, so missions skip them (they come from the add-on ENTD
  file, 512+).

## Probes for the next test run (read-only, logging on)
- **P1:** turn on one test formation where an enemy's byte 24 has 0x03, beat that unit, and see whether the battle
  ends.
- **P2:** a guest with 0x03 in a test formation: does its KO end in defeat, and do the enemies go for it?
- **P3:** log Battle_CheckOutcome's result after each action (one line per action, logging on only) to confirm
  the key-unit walk.

## Risks
- Key units are a stock rule that no stock random battle uses, so P1 must confirm it.
- An R1 leader that flees (AI) could drag a fight out. R6 is the fallback.
- R2 VIPs: the AI may ignore the VIP, which makes the mission free, or rush it, which makes it unfair. Tune the
  target-score penalty (x0.5 to start) and the AI flags (byte 35) after P2.
- Another mod's ENTD files override formation missions (same exposure as N6).

## For Regabond's picks
1. R1 and R2 as data, in about 1 of 4 random battles? (Needs P1 and P2 first.)
2. Which of R3–R6 to build first? I'd suggest R6 (rout), then R3 (survive).
3. Secondary objectives: R7 and R8 first, silent until a text box exists?
4. Should I research the text box (a mission line at battle start) next? It unlocks the rest.

## Built 2026-12-31 (untested): the mission line, R1, R2, R3, R6, R13 (src/RegabondMod/Missions.cs)
**Q4, the on-screen mission line (answered).** A battle's objective banner is event opcode 0x78 with mode 8 + row:
EventMode_Dispatch starts BattleStart_ObjectiveTask, which reads the row from the task block (`mov edi,[rax+rdx*8];
sub edi,8` at 0x2CA3E9), stores it in g_BattleObjective (0xD3AD54) and shows BattleObjective_GetText(row) (0xFB5B0;
table 47: Name +0x4, boss_banner +0x8, show_targets +0xC). Random battles show row 0, "Defeat all enemies!". The other
callers of GetText are the banner fill and the pause menu, so it isn't called per frame.
- A 6-byte stub at 0x2CA3E9 swaps row 0 for the mission's row (only while a mission is on), and a hook on GetText
  returns the mission's own line for that row. No table file is shipped: WotL Restoration ships its own
  battleobjective.en.nxd (rows 36-57, 67-70), and stock rows 58-66 are empty in both.
- R2 uses row 6 (a stock "Protect ..." row with show_targets on), so the game's rescue marker shows on the VIP.

**Markers.** Battle unit dword +504 (UnitEventFlagBit) is set after Battle_PlaceEntryUnits (0x27128C, hooked once
per battle): bit 4 target_boss on the R1 leader (marker 'TargetBoss', opening camera tour, turn panel tag); bit 2
target_rescue on the R2 VIP (needs the row's show_targets).

**Which battles.** When a random battle loads (after the squad redraw, the story loadouts and Hard's edits), 1 in 3 (Regabond 2026-12-31: "1 in 3 random battles getting a mission are better odds"; was 1 in 4) gets
one mission, picked at random among those that fit the formation. Story battles and Rendezvous never do.
| Id | Built as |
|---|---|
| R1 Defeat the leader! | the highest-level present enemy (3+ enemies): entry byte 24 = present + key bits, level +2 (relative levels), boss marker |
| R2 Protect the VIP! | a support-job enemy (Chemist, White Mage, Orator, Squire; else any human; 4+ enemies) becomes an AI-run ally with the key bits (byte 24 = 0x83), no spoils; the AI2 cave halves its worth to the AI (Tests\novipai.txt) |
| R3 Survive 6 turns! | enemies +2 levels (relative levels); won when the party's first unit to act has had 6 turns (the next party unit counts on if it falls) |
| R6 Defeat half of the enemies! | won when at most half of the enemies placed at the start still have HP (4+ enemies) |
| R13 reinforcements | with R1 and R3, up to 2 of the formation's last enemies (3+ others stay) are built hidden (0xC0) and revealed through ScenePreview_ClaimForUnit (0x2731E8, opcode 0x44's body; the scene object is found by its battle record at node +0x148): R1 when the leader drops to half HP, R3 at the party's 3rd turn. A taken tile waits for a later turn. Tests\noreinforcements.txt |
Switches: Tests\nomissions.txt (all), Tests\nomission_r1.txt / r2 / r3 / r6, Tests\missionsalways.txt (every random
battle gets a mission; for the probes). Logged lines start with "mission:" (Logs\enable.txt).
Limits: a battle resumed from a mid-battle save keeps its key units and hidden entries, but the banner line and the
R3/R6/R13 counters start over (stock line, no win rule until the next battle). R4, R5 and R7-R10 are next.

## Built 2027-01-01 (untested): bonuses R7, R8, R9; R5 waits
A random battle rolls a bonus on its own (1 in 3, with or without a primary mission), picked among those that fit.
The banner and pause menu read the line plus "Bonus: ..." ("Defeat all enemies! Bonus: nobody falls" when there is no
primary mission). Rewards go through the victory list (ExtraSpoils: BattleSpoils_Collect runs only for a won battle),
so a retreat gets nothing.
| Id | Line | Check | Reward |
|---|---|---|---|
| R7 | Bonus: nobody falls | after each action (the outcome check) and at the victory list, no player-controlled unit is down (HP 0, crystal, chest) | the battle's gil +25% (at least 100), on the victory page |
| R8 | Bonus: win fast | party turns (counted as in R3) <= enemies placed + 2 (at least 4), logged at the battle start | 100 GJP to each party unit still standing (only while the JP pool is on) |
| R9 | Bonus: leader falls first | only with R1 and a human leader; the first enemy down is the leader | one piece of the leader's gear (not Rare) on the victory list |
Switches: Tests\nobonus.txt, nobonus_r7 / r8 / r9, bonusalways.txt. Log lines start with "mission bonus:".
**R5 (treasure hunt) waits:** it needs a hook on the Move-Find pickup and each map's count of treasure tiles. Neither is in
tonight's logs (no Move-Find pickup happened), and TrapHooks only sees traps. Next step: find the pickup routine next to
MoveFind_ApplyTrap and count tiles per map from the map data.

## R5 treasure hunt: research 2027-01-01 (not built)
What the game does (skeewirt/fft-tic-reference, CC BY 4.0, plus the exe read-only):
- **Hidden tiles per map:** table MoveFindItems (exe 0x783840, 128 rows x 24 bytes, keyed by map id), 4 tiles a map,
  each with x/y, a trap kind and a common and a rare item. Of the random battlegrounds (maps 71-90) the 19 used
  ones (71-72, 74-90; 73 isn't a battleground) all have **4 item tiles**; 71, 72 and 75 also have 4 traps, 74 one, 76 three.
- **Pickup:** MoveFind_TakeItem (exe 0x271CA8) gives the item and sets the tile's taken bit. It runs only when the
  unit that stopped there has **Move-Find Item** (battle unit +158 bit 0), or is a Chemist type while one mode gate is
  set (sub_140271AC0 builds that tile event).
- **Taken bits are per save and forever:** 4 bits a map at 0x11A7680, indexed by the current map. Once the party has
  taken a map's items, that map has none left for later battles.

Why it isn't built yet:
1. Most parties don't carry Move-Find Item, so "find 2 treasures" would often be impossible. The mission would have to
   give every party unit the pickup for that battle (setting +158 bit 0 on the battle records; those are rebuilt each
   battle, but it's untested which other code reads that bit).
2. The mission must only roll when at least 2 of the map's item tiles are still untaken, and the map id has to be
   known at battle load (g_LoadedMapId / the working row: the order against our battle-load hook isn't checked).
3. "Before the enemies do": the enemy AI never walks to hidden tiles, so that half needs its own AI nudge or goes.

Proposal (for Regabond's pick): R5 = "Find 2 hidden treasures!"; rolls only on maps with 2+ untaken item tiles; every
party unit can pick up during that battle; win at 2 pickups (defeating all enemies still wins); a hook on
MoveFind_TakeItem counts pickups. Needs one live check of the +158 bit first.

## R5 treasure hunt: built 2027-01-01 as chests (untested win)
Regabond: "lets not make it a hidden item" and "lets have it be a chest on the field. and/or specific enemies have it".
The Move-Find version was built, then taken out before it shipped.
- **What the player sees:** the banner "Open 2 chests!" (with "N foe(s) carry one." when some do). Each battle has 2 or 3
  treasures: 1 or 2 chests on the field from the first turn, and the rest carried by marked enemies. A carrier drops its
  chest the moment it falls.
- **How:** a field chest is an enemy (its spot always filled) that gets the game's own Chest status plus KO at the first turn
  start. This goes through Battle_StatusResolve(slot, 1), the same path as the event status command. Chest alone on a
  standing unit hung the battle at its turn, so KO goes with it. A carrier gets Chest when it is KO'd. A chest holds one
  of the unit's equipment items, or a random potion-type item for a monster (ChestItemWhenNothingIsHeld,
  skeewirt/fft-tic-reference).
- **Opening:** stepping on a chest is the game's own pickup. When the chest unit leaves the field, the unit standing on its
  tile opened it. The party's count goes toward the win (2 wins the battle). An enemy that gets there first takes that
  chest, and it is lost. Once too few chests are left, the battle is "defeat all" as usual.
- **Seen in game (Mandalia):** two chests made at the first turn. The battle ran on (after the KO fix). **Not yet seen:**
  a party unit opening one, and the win at 2. The chests started 10 tiles from the party. Tests\missionkind.txt
  ("Treasure") plus missionsalways.txt force it.

### R5 revised 2027-01-01 (Regabond): 3 field chests, no carriers, loot under the party's level
- Always 3 chests on the field from the first turn; no enemy carries one. Open 2 to win. Banner: "Open 2 of 3 chests!".
- Each chest holds one item picked when it is made: level (party level - 10) to (party level - 3), not Rare (flag 0x02)
  and sold somewhere (shop step under 16); any kind, gear or item. The window widens downward when nothing fits. The
  item is written into all 7 equipment words of the chest unit, so the game's own chest roll takes it.
- Needs 5 or more enemy spots (3 chests + 2 foes).
- Seen in game (Mandalia, party level 47): 3 chests made with items 0xE8, 0xD6, 0xA7. The Units list showed only the 2
  standing foes. Objective page: "Open 2 of 3 chests!" / "Bonus: nobody falls" on two lines.

### Objective text on separate lines (Regabond 2027-01-01: the one-line banner was unreadable)
The objective text takes a line break. The mission, the bonus and the weather now each get their own line.
- Before: "Defeat all enemies! Bonus: win fast Winter. Fog: attacks from 3+ tiles miss 20% more."
- After: "Defeat all enemies!" / "Bonus: win fast" / "Winter. Fog: attacks from 3+ tiles miss +20%."

### R5 chests as extra, slain units (Regabond 2027-01-01)
Regabond: "treasure hunt shouldn't reduce the number of enemies on the field" and "have the chest be enemies who are slain
and crystallized into chests before showing visually".
- **Extra units:** the 3 chests come from 3 empty formation entries (each a copy of an enemy entry, on a free standable
  tile 2-6 tiles from the nearest enemy, 3+ tiles apart). The enemy count is kept. Needs 3 empty entries and at most 11
  placed entries in all.
- **Slain before the map shows:** as the formation is built (no sprites yet), each treasure unit gets HP 0, KO and its KO
  countdown at 0, and its 7 equipment words hold the loot. The opening shows only the game's skull markers.
- **The game makes the chest:** at each one's first turn the game's own KO-countdown step turns it into a chest, with its
  own animation and message ("... disappeared forever, leaving behind a treasure chest."). The mod changes a queued
  Crystal, or an Undead unit getting up, into a Chest right after that step (BTurn_OnTurnStartStatus, result block +29
  / +30 / +34). Seen: all 3 chests within the first round (Mandalia, 2027-01-01).
- **Tried and dropped (2027-01-01 runs):** putting Chest on with the status routine (with or without KO, modes 1 and 0,
  with the chest look set by hand) or with the action-result routine: the unit stayed drawn as itself or as a chest, but a
  foe stepping on it hung the battle (3 runs). Calling the status routines while the formation is built crashed the game.
- **Not yet seen:** a unit opening one of these chests, and the win at 2.

### Win fast: the turn limit (Regabond: "also define Win Fast")
The bonus line names the limit: "Bonus: win within N turns", where N = the enemies on the field + 2, at least 4 (chests
and reinforcements not counted). A turn = one turn of the first unit you control.

### Objective banner (Regabond 2027-01-01)
- Stays 4 seconds (was 1): BattleStart_ObjectiveTask waits 60 frames (mov ebx, 3Ch at 0x2CA58B); now 240.
  Tests\nobannerwait.txt leaves it at 60.
- A blank line above and below the text; the weather line sits below the frame after blank lines, with as many blank
  lines above so the mission and bonus stay centred.
- The battle menu's Objective box fits 2 lines: once turns begin it shows the mission, then the bonus and the weather's
  short name ("Bonus: nobody falls · Winter storm"). Seen in game.

## R4 reach the chest and R10 spare a foe: built 2027-01-01 (untested)
Regabond: "then you'll start on the other missions".
- **R4 "Reach the chest behind the enemy lines!"** (primary mission): the marked tile is one chest, made exactly as the
  treasure hunt's are (an extra slain unit the game turns into a chest at its first turn; holds an item 3-10 levels under
  the party). Its tile is one of the 3 free tiles 2-6 from the enemies that lie furthest behind them, seen from the
  map's middle (the party starts on the other side). The party opening it wins; a foe that takes it first puts the battle
  back to "defeat all". Switch: Tests\nomission_r4.txt; missionkind.txt "Reach" forces it.
- **R10 "Bonus: spare a foe"**: rolls only with a mission that can end with foes still up (leader, survive, rout, treasure,
  reach) and a human foe (character byte 0x80/0x81) in the formation. At the victory list, the highest-level human foe
  that is asleep, stopped, charmed or petrified (status +0x65 0x10 / +0x64 0x02 / +0x65 0x20 / +0x62 0x80) and not down
  gets bit 0x10 of battle unit +6, the stock "offered" bit: the game's own after-battle pass lists it on the 'New Party
  Member' screen (Recruit / Refuse) (skeewirt/fft-tic-reference CC BY 4.0: AfterBattleUnitsJoinOrStayAsGuestsByTheirFlags).
  Switch: Tests\nobonus_r10.txt. Open: what the screen does when the roster is full.
- **Open bug (seen 2027-01-01):** a battle continued from a mid-battle save rolled a treasure hunt again at load (entries
  10-12 were made chests and slain). Whether the resume then overwrote those units isn't known; resumed battles should
  skip missions. Needs a way to tell a resume from a fresh battle load.

### R5 revised again 2027-01-01 (Regabond, after the first win at 2 chests)
- **Open all 3** (was 2). A chest a foe takes makes 3 impossible: the battle is "defeat all" again. Banner "Open all 3
  treasure chests!".
- **Bodies:** each treasure unit is a human of a random generic job (Squire..Dancer, Bard male, Dancer female), a new look
  only while the formation has fewer than 4 (gender + job, as RandomSquads counts them), else a human look already there;
  with neither, no treasure hunt (another mission rolls). The loot is gear that job can wear (job row class bytes +9,
  item category +5) and is simply worn in its slot, every other slot empty, so the chest gives that item.
- **Placement:** at or behind the enemies' line seen from the map's middle, 9+ tiles from the party's side (the point
  opposite the enemies) and 4+ apart; each limit eased step by step on small maps.
- **Revive:** the treasure units get CT 100 and Speed 50 at formation build, so their turns (which make the chests) come
  before anyone acts. Backstop: after each action a treasure unit brought back lies slain again (countdown done), so its
  next turn still makes the chest.
- R4's chest is made the same way (one body, one worn item).
- Banner with weather: 4 blank lines above the mission (was 5); Regabond saw the 2 lines reach past the frame.

### R4 is a bonus (Regabond 2027-01-01: "yes R4 should be a bonus")
"Bonus: open the chest behind their lines": rolls in the bonus pool with R7-R10 (equal share), never with the treasure hunt.
One chest, made as the treasure hunt's (a slain human of a random job wearing the item, at or behind the enemies' line,
9+ tiles from the party's side). The battle's goal is unchanged; the reward is the chest's gear, party level -3..0 (the
treasure hunt's is -10..-3), not Rare. No room for the chest (entries, tiles, looks): no bonus that battle.
Switch: Tests\nobonus_r4.txt. The "R4 reach the chest" mission above is replaced by this.

## R14 hold the outlined tile: built 2027-01-01 (untested)
Regabond: "Holding a tile for 4 turns could be a good objective".
- "Hold the outlined tile for 4 turns!" (primary mission; pairs with bonuses). The tile: free standable ground (the chests'
  filter), 2+ from any enemy spot, one of the 5 nearest to a point a quarter of the way from the map's middle toward the
  enemies.
- Marker: the game's own tile mark kind 9 (a yellow-green outline, seen in game 2027-01-01; kind 10, a full orange tile, came first; re-set after the game clears it; TileMarks_ToOverlayIds, fft-tic-reference),
  set by ZodiacMarks at each of its refreshes (turn starts and the game's own mark clears). Needs ZodiacMarks on; without
  it the mission doesn't roll.
- Count: at each turn of the party's lead unit (the R3 count), a standing party unit on the tile adds one; nobody there
  resets it to 0. 4 wins; defeat-all still wins. The battle menu's Objective line reads "Hold the outlined tile: N/4" (plus
  the bonus line).
- Switches: Tests\nomission_r14.txt; missionkind.txt "Hold".

