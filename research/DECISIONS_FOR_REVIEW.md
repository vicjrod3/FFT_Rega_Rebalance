# Decisions for review (overnight 2026-12-24)

Each entry: the question, what I chose, why. Everything here can be changed with a table edit or a constant.

## 1. Currency (2.21.0, tools/apply_2_21.py, balance/prices_2_21.md)
1. **Price curve.** Target tier price 100 at Lv1 rising to 15,000 at Lv48 (×150 over the game, smooth).
   - Party kit (5 units, newest piece per slot): Ch1 4,600 (was 20,700), Ch2 18,900 (63,100), Ch3 77,000 (193,000),
     Ch4 194,000 (391,000).
   - Why: "bring prices down and start low"; the curve keeps a clear step per chapter (progression) and every item
     keeps its place inside its tier, so premiums from the 2.17 squash stay.
2. **Per-item spread inside a tier** is kept but limited to 0.4×-2× the tier price. This is what trims Genji
   Shield/Gloves (60,000 → 30,000) and the bags (Proudhide 6,050, Hardscale 19,500).
3. **Price lever** (proposal 2): early weapons that hit like their line's top piece cost at least 35% of it, but at
   most 3× their own tier price. 10 items (Coral Sword 1,850, Javelin 1,350, Spear 1,700, Platinum Dagger 1,350...).
4. **Mythril Sword** now costs the same as Iron Sword (250): it's the weaker-but-MA+1 sword.
5. **Rare items** (not sold): 0.55× their old price, at most 20,000 (sell for at most 10,000). Masamune and Chantage
   20,000.
6. **Guild fee:** kept as is (vanilla 1,000 + gear + 100 per level). Cheaper gear already lowers the gear part.
   With Ch1 kits at ~900 per unit, a 1,000+ recruit is a real choice; late recruits (~5,000) are about one Ch4 piece.
   Open: a steeper late scale (10 × level²) if late gil piles up.
7. **Price limit:** the price field is 16-bit (max 65,535); the highest price is now 30,000.

## 6. Consumables (in the same pass)
- Potion 30, Hi-Potion 120, X-Potion 400, Ether 100, Hi-Ether 300, Elixir 2,500, Antidote/Eye Drops 20,
  Echo Herbs/Maiden's Kiss 30, Gold Needle 60, Holy Water 600, Remedy 200, Phoenix Down 150.
- Why: about 40-60% of vanilla, so a Potion is ~1/3 of a Ch1 weapon and a Phoenix Down about half a Ch1 armor piece:
  affordable, but a stack of 10 still costs a gear piece of the same chapter. Elixir stays the expensive choice.

## 2. Poachers' Den
- The Den's stock array isn't findable from the code alone, so 2.21.0 keeps broken/stolen items in Fallen/den.txt
  and the next run's den probe finds the stock; the next build feeds them in. Chosen: one shared list (not per
  save file), since the mod can't tell saves apart yet. Each item caps at 99.

## 3. Returning uniques
- Already built (2.9.15/2.9.16, option A: generic copy named "Mustadio II", 3× fee, 1 in 3 lists). Added a test
  switch so it can be checked without losing anyone. No change to the design.

## 4. Guild can't-afford
- Built behind a test switch (Tests\guildafford.txt): the hire is refused before any gil moves. No "not enough gil"
  message yet (needs the menu's message step from the test log). Turned on for everyone once the test passes.

## 5. Gender locks
- Charm-type abilities (Steal Heart, Charm, Snort, Plunder Heart) now work on either gender (one-byte code patch).
- Bard/Dancer: kept as the 2.9.11 Performer (one job for play, two ids so each gender keeps its own sprite). Freeing
  one id for a new job needs sprite work I can't do without a live session. Question for you: is "one job in play"
  enough, or do you want the freed slot?
- Female-only gear (hair adornments, perfumes, Minerva Bustier): the lock isn't findable from the code alone; it
  needs a live look. Left as is for now.
- The Guild still rolls at most 8 of each gender per list (harmless; kept).

## 7. Encounters plan
- research/encounters_plan.md, plan only. Its section 7 has 5 questions with my defaults: story floor rule
  max(fixed, party − 2); no above-party story enemies outside bosses; bosses halve disabling statuses instead of
  immunity; generic enemy jobs in story battles may change; pilot bosses Wiegraf (Ch1) and Gaffgarion.

## 8. Area-damage preview
- Found that the AI already forecasts every unit in an area with the game's own code; the preview will use that
  path. Display choice for you after the test run: one "Area: N targets, ~X damage" line in the box, or cycling the
  box through the units.

## 9. Poachers' Den (after the 2.21.0 run)
- This game's Den has no shop (only processing and buying carcasses). Decided (Regabond's overnight rule): lost gear
  comes back to the inventory 3 battles after it's broken or stolen ("the poachers found it"), built in 2.22.0.
  Later, once the carcass list is read, lost gear could instead be an extra Process Carcasses entry sold at its
  price (my first pick; it needs more reverse engineering).


## 10. Lost gear: Repair list and stolen-item recovery (Regabond, 2026-12-26; built in 2.23.0, not yet tested)
- Regabond's plan replaces section 9. Research: research/lost_gear_repair.md.
- Decided and built (ShopRepair.cs, DenReturns.cs):
  - repair rows go into the shop's own Buy list on the matching tab, at every shop (so nothing is stranded). No new tab;
  - destroyed gear: Repair at 35% of the item price (at least 1 gil), every item;
  - stolen gear on a win (any party unit still standing): straight back to the inventory at battle end. Moving it onto
    the victory screen's rewards list waits for the probe (candidate list 0x1D32F00);
  - stolen gear on a defeat or retreat (Regabond's final call, 2026-12-26): only rare items (no shop availability) get a
    Repair row at 100% of the item price; shop items get no listing (buy them normally);
  - stolen vs destroyed: the game's Steal-equipment formula marks a successful steal; any other emptied slot counts
    as destroyed;
  - items the Buy list can't show (ids 0x100 and up) keep the 3-battle return.
- Open:
  - whether a defeat even reaches the battle-end step (a game over reloads the save, which undoes the loss anyway);
  - retreat (Regabond, 2026-12-26): it must count as a loss for stolen items. Not found statically: the battle-end routine
    (0x2C60E4, called once from 0x2C8818) takes no result code, and its return value only picks a follow-up call
    (0x2F7EC8 when 0). 2.23.1 logs a "battle end probe" line (return value, party and foes still standing, game
    variables 0..0xFF changed since the first JP). The next run compares a win with a retreat (if the game offers one),
    then the rule switches from "anyone standing" to that signal.

## 11. Returning uniques and the recruit grid (2026-12-26, 2.23.3)
- Names: generic units carry a name id (+0x230) and an empty name text (+0xDC); the game shows the text instead of
  the table name when it isn't empty (name getter 0x1E8B7C). 2.23.3 writes "<Name> II" there as UTF-8, so it shows
  on the grid and goes into the roster with the hire.
- Portrait: kept generic. The portrait and sprite follow the character id / job, and a story character id is what
  lets story events fire (research/guild_uniques.md). Showing the unique's portrait alone would need a separate
  portrait override hook; not worth the risk now. Open for Regabond.
- Grid gJP style: the bottom-left unit banner is a separate UI from the grid, and copying pieces across UIs crashed
  the game in 2.12.6, so the grid can't use the banner's own label pieces. The grid keeps the banner's grey for the
  label and the number after it (2.23.2 layout, no overlap). Exact banner font sizes would need the banner's scale
  codes measured from a screenshot; Regabond's next screenshot decides.
- Area preview: the forecast values are decoded (HP damage at unit +0x1C4, hit % at +0x1EA); the display waits for
  the HUD dump of the cursor box (next run) and Regabond's pick (one "Area" line vs cycling the box).
- Regabond (2026-12-26 07:19): YES to the unique's own portrait (a portrait-only hook). Research a sprite-only override
  that keeps the generic character id, so story events stay safe.
- Regabond: area preview shows each unit's base forecast damage, with no hit chance, ideally all at once (for example
  through the game's own damage numbers over each unit). Cycling the box is the fallback (slow for big areas).

## 12. Returning uniques as themselves; area damage in the forecast box (2026-12-26, 2.24.0)
- Regabond: real portrait, sprite and scaled stats, no generic placeholder ("they only show up after the story points
  have been passed"). Built: the copy takes the unique's character id, gender, birthday bytes, name id, Brave/Faith,
  its own job (story job id = character id) and its raw stats from when it fell, grown or shrunk to the party level
  with that job's growth (the game's level-up rule). No gear, no learned abilities; generic job levels earned as before.
- Story safety, as built: offered only after the original fell (so after it joined the party), never while that id
  is in the roster, never Ramza/guests/Reis's dragon id. With the copy in the party the game sees the same thing as a
  vanilla game where that character never fell, so side quests that need the character (Mustadio and Worker 8, Beowulf
  and Reis, Rapha/Marach at Nelveska) work as in vanilla; their flags stop repeats.
- Risk to watch: a copy of a character whose story still adds them again later (none known among the offered ids:
  Rapha/Marach/Mustadio join once). If one shows up twice, the "Never" list gets that id.
- The name: story units' names come from the name table by id, so the copy may show "Agrias" rather than "Agrias II";
  the "II" text is still written. Generations still count in Fallen/returned.txt (a fallen copy now closes its
  generation through its unique id).
- Fallback: a job with no growth values keeps the 2.23 generic copy.
- Area preview display: with 2+ units in the aimed area, the game's forecast box (AttackInfo TextDamage) lists every
  unit's forecast HP damage ("37, 61, 50"), no hit chance. Numbers come from the game's own whole-area forecast (the
  AI's routine, auto flag on, state restored). Skipped while the AI scores (auto flag set). Text written only over the
  game's own number on the UI pass after input. Damage numbers over each unit's head (Regabond's "ideal") would need the
  battle's world-to-screen popups: not attempted; the box is the first step. Behind Tests\areapreview.txt for now.

## 13. 2.24.0 run follow-ups (2026-12-26, 2.24.1)
- Area preview shelved (Regabond: "take a lot more work and there's other things to work on"). The game shows no
  forecast box when the cursor is on an empty square, so a one-number display there would need the box opened by
  us: not easy. Code stays behind Tests\areapreview.txt (off).
- Returning unique's name: the copy now keeps the candidate's generic name id, so the name text "Agrias II" shows.
  The name id only picks the shown name; story checks use the character id (kept as the unique's).
- Portrait: not fixed yet. The recruit page drew Dycedarg (sprite 9), which is the generic female face formula for
  job 30. 2.24.1 logs the candidate record and its menu unit (0x37415A0 + i x 0x280) to find the field the page
  reads. Next test also hires her on a reloaded test save (restored afterwards) to see the roster's portrait.
- Grid font sizes: values 86% and labels 70% of the row's "Lv." text size, set in the pieces' size fields. Guess
  from the "Next" vs number comparison; the log prints the sizes used.

## 14. Unique tag (Regabond, 2026-12-26; built in 2.24.3 / 2.25.0, see section 15; Cursed Ring OK'd by Regabond 2027-01-01)
- Unique = can be had at most twice per playthrough (story steals, trophies, joining gear, Move-Find tiles), none
  repeatable (shop, Den products, random-battle steals). Independent of Legendary; an item can be both.
- Display: no marker for Unique (Regabond). The tier line reads "Tier: Unique" or "Tier: Legendary, Unique"; the star
  stays Legendary's alone.
- Lists in research/legendary_sources.md: 18 vanilla items both (+ the WotL items, which have no repeatable source
  unless the WotL shops option is on), Save the Queen and Yoichi Bow Legendary only, Rod of Faith, Ninja Gear and
  Cursed Ring Unique only. Built: tools/item_tiers.py UNIQUE; the Cursed Ring's text ends "Tier: Unique" in every
  item.en copy (checked 2027-01-01).

## 15. Unique retag and WotL routes (2.25.0)
- Regabond: Rendezvous replays are repeatable. Unique kept on 15 items (list in research/wotl_item_acquisition.md).
- The 9 sourceless WotL items placed as Move-Find tiles (rare = common). Unit routes (Balthier gear, Luso trophy,
  Bremondt steal, Elidibus trophy) swapped for Move-Find on fitting maps: unit gear is one byte. Map picks are mine
  (Mount Bervenia for Fomalhaut, Beddha for Sagittarius, Mullonde nave for Crown Scepter, END floor for Valhalla);
  review in game.

## 16. 2.25.0 run follow-ups (2.25.1, 2026-12-27)
- Results file: research/test_run_2_25.md.
- Refusal: it did run in 2.25.0 (the log has "hire refused" and the box's text lookup), but going to the grid (0x2B)
  from the hire state left an empty grid and no box. 2.25.1 goes back to the recruit page (0x15) through the game's
  state change and opens the box the way the game's own hire box opens ((0xF821, -1), read from GuildFrame).
  Continue should stay on the recruit page instead of the grid: my pick, since the page is still built under the
  confirm box. Regabond's earlier wording was "stays on the grid"; easy to revisit once a box shows at all.
- Job-box gJP number: it was drawn on top of the JP number. My read is that the TextBoard lays out its "Num" piece
  itself; 2.25.1 puts the copy in the first ancestor that isn't a TextBoard, at the same place on screen. Not confirmed
  in game.
- Portrait: not fixed. The game's face routines (0x2B5644 and 4 copies, static read) take a roster index and use the
  slot's char byte (<0x80 unique, 0x80/0x81 generic: job*2-0x34/-0x33), which explains Dycedarg for Agrias (job 30)
  but not where the page gets its generic byte. 2.25.1 adds a probe (Logs only): it logs the two small face routines'
  calls while the Guild is open, plus the roster slot at the menu unit's +0x2C (0x20 for every candidate).
- Performance note: the recruit and Status pages cost 4-8 ms of mod time per frame ("values" ~17 ms max) in the 2.25.0
  and 2.24.1 logs. That predates 2.25; on the list to look at.
- Axe test: Regabond tested the axe cleave on this save before, so an axe is in the inventory; next run equips it from
  the Equip menu instead of the shop.
- 2.25.2 performance (no-impact rule): the gJP values pass ran in full on every active frame and redid per-copy work
  (a VirtualQuery per pointer check after a cache reset, a walk of the parent's children, a 24-level visibility walk,
  the fee routine). Now that work is done once per pass, and the pass (and the fee-text pass) is skipped while the
  selection, menu state, pool and copies are unchanged, with a full pass at least every 12 frames so fades still
  follow. Cost: a value can lag a changed screen by up to ~0.2 s. The next run's "ui timing" lines measure it.

## 17. 2.25.2 run follow-ups (2.25.3, 2026-12-27; results in research/test_run_2_25_2.md)
- Axe: the chosen target's tile is always marked now. Tri-Attack's area has a height limit, so a target on another
  level got no mark and the swing hit nothing (log "0 foe(s)"). The side tiles keep that limit (my pick: like the
  Hydras' Tri-Attack); the log says when the target tile had to be added.
- Refusal: goes the way the game leaves a real hire, state 0x14 plus the "Alliance forged" box (id, -1), with the text
  swapped to "not enough gil". Open question for the next run: whether 0x14 rebuilds the candidate list (a reroll).
- Job box JP: the number copy leaves through the recorded chain of TextBoard reference nodes and goes in ButtonJob's
  layer, at the same screen place.
- Fee text: written only while the Guild's recruit screens are up (state word 0x10-0x3F) and forgotten otherwise
  (the "020,400" in the equip list).
- Frame cost: the pointer-check cache is kept between refresh passes (reset on a screen or selection change and every
  60 passes); the help-line check no longer wipes it each frame. The timing line now counts VirtualQuery calls, to
  confirm that was the 16 ms.
- Tests\hpcap.txt (the 2.18 HP test) moved to Tests\_off-20261227 (coordinator: it's our switch).

## 18. 2.25.3 run follow-ups (2.25.4, 2026-12-27; research/test_run_2_25_3.md)
- Refusal (Regabond: use vanilla's own "not enough"): vanilla's only gil check is the Recruit command's entry gate on
  the Guild menu (state 0x14), which shows 0xB811 through 0x2D541C(msg, -1). The refusal now goes to that menu and
  calls that same routine right after the frame. No text swap.
- Job box number: now a copy of the "gJP" label piece (the one piece that stays where it's put), sized like the JP
  number, in the same board.
- Grid: "gil" gets 10 px more room; values 78% and labels 62% of the row text (were 86% / 70%).
- Frame cost: the pointer-check cache survives selection changes; reset only on a new screen or every 60 passes.

## 19. 2.25.4 run follow-ups (2.25.5, 2026-12-27; research/test_run_2_25_4.md)
- Portrait experiment: a returning unique's Guild menu unit gets +0x73 = 0x80 (Mustadio's working value; his char id
  at +0x72 then gives his own face). If Rapha/Agrias still show wrong faces, the next try is reading what a roster
  unit of theirs has there; Regabond's fallback is dropping returning uniques.
- Refusal: the message is now shown from the Guild menu's own step routine (0x2EDCC0), replaying its Recruit gate
  exactly: 0x2D541C(0xB811, -1), menu step 3, buzzer 0x1D80A8(sound, 0xA, 5).
- Job box: the gJP number starts one character further right and is held at the JP number's size.
- Grid: values 72%, labels 56%.

## 20. 2.25.5 run follow-ups (2.25.6, 2026-12-27; research/test_run_2_25_5.md)
- Portrait tweak removed (it did nothing). Returning uniques switched off per Regabond's rule (code dormant, Tests\uniquetest.txt still offers one; Fallen/ records still kept).
- Refusal: the Guild menu object is kept when the Recruit command runs; a refusal replays vanilla's gate right away
  (message 0xB811, step 3, buzzer). Guild menu step calls are logged (80) to compare with vanilla's own refusal.
- Job box gJP number: left-aligned at its start (gap no longer grows with digits); the JP number's style block
  0x48..0x68 copied when both are text nodes; both nodes dumped once.
- Grid labels 50%.

## 21. 2.25.6 run follow-ups (2.25.7, 2026-12-27; research/test_run_2_25_6.md)
- Refusal: the Guild menu object is found on the game's menu stack (dispatcher 0x246608) and vanilla's gate is replayed
  on it; the stack is logged.
- Job box number: +0x74/+0x78 (text size, scale) copied from the JP number; the extra gap removed.
- Grid label "Gil".

## 22. Can't-afford check always on (2.25.8, 2026-12-27)
- Regabond's 23:03 run on his own save (switch off): a 5,470 fee hire went through with 4,332 gil; gil dropped to 0 and
  the game autosaved. The check (refuse a hire below the scaled fee; no gil taken) is now always on. Its message is
  still being fixed (2.25.7 looks the Guild menu up on the game's menu stack).

- Regabond (2.25.7 run on his own save): grid labels and the job box gJP number "all look good". Only the refusal message is left.

## 23. Geomancy direct-cast bonus (2.27.0, 2026-12-27; research/geomancy_two_modes.md)
- Keyed by the Geomancy spell cast (each spell is one terrain group). Bonus abilities are queued through the Nature's
  Wrath route: the action builder 0x283280 gets kind 0x11 + the bonus ability id (items as their ability ids 368+,
  so no inventory use) aimed at the caster. A status that didn't land is set directly afterwards (status bytes
  +0x61.., counters +0x66 + (id - 24)); Protect/Shell from common ground get counter = ticks to the next turn
  (ceil(100 / Speed)). Wind Slash adds 25 CT (+0x41) at once; whether the end-of-turn CT step keeps it is logged.
- Only with the bonus spell hitting at least one unit (the bonus runs from the landed-hit dispatch).
- In-game descriptions not updated: tools/gen_formula_text.py needs the vanilla TableData folder, which I don't read.

## 2026-12-27 (self-test, 2.29.3)
- **Protect/Shell "until next turn"**: kept as a tick count (ceil(100 / Speed)), not a turn-start hook. After a full turn (CT reset to 0) it ends right at the caster's next turn; if the caster only Waits, it can last a few ticks past it. I judged that close enough and not worth a new hook. Say if you want it exact.
- **Bonus at full HP/MP**: a Potion/Ether bonus on a full-health Geomancer shows the game's own "The ability had no effect!" (seen on Mandalia Plain). I left it as vanilla behaviour; it could be skipped when HP/MP is full if the message bothers you.
- **Repair labels**: rows are matched by price digits + item name + rank among same-item rows, so a 100% Recovered row next to the shop's own copy is labelled correctly; checked while scrolling.
- **2.29.4 (decided in the project thread)**: skip Potion/Ether at full HP/MP; Snowstorm applies only the half that isn't full; repairtest off (install: Tests/_off-20261227/repairtest.txt and repair-testrows.txt hold the test switch and its two rows - move back to restore); Speed-based until-next-turn kept for now.
- **Description wording**: formula-text copies get a coloured "Geomancer bonus:" line; the plain-text option gets the same line uncoloured. Wording is mine - adjust freely.

## 2026-12-27 — 2.29.6/2.29.7 Geomancy bonus Potion/Ether
- The item follow-up (run as a kind-0x11 ability) still showed "The ability had no effect!" even at half HP, after setting the used-item byte (2.29.6).
- 2.29.7: after the action, item follow-ups that didn't take effect are applied directly (Potion: +20 + 10% max HP; Ether: +10 + 10% max MP; cures clear the status). Verified in game: HP 141 -> 189.
- Known gap: the game still shows "no effect" and no floating heal number. A real fix needs the item formula's inputs for non-item actions found; left for review.
- Unlearned land on a basic attack: verified "hasn't learned its tile's Geomancy (Tanglevine) - no cast".

## 2026-12-28 — 2.30.0 Geomancy bonus via the caster result (community reference)
- Replaced the follow-up action with the game's caster result block (skeewirt's fft-tic-reference). Verified: green +48 heal number on the Geomancer, HP 141 -> 189, no "no effect".
- Amounts kept from 2.29.7: Potion 20 + 10% max HP, Ether 10 + 10% max MP. Water +25 CT now goes through the result's CT change.
- Protect/Shell end at the caster's next turn start (Defend's own mechanism) instead of a tick count; a Protect/Shell already on the unit is left alone. Not yet seen in game.
- Women-only gear: the equip code has no sex test; the live job masks already allow Hair Adornments and Perfume for everyone. Needs Regabond's look before any change.

## 2026-12-28 — 2.30.1 AI-trial fixes and cleanup (research/hook_audit.md)
- Fallen gear and the Protect/Shell turn-start expiry now skip the AI's trial runs (simulation flag 0x186AF80). The 3-second timer is gone: a fired entry is dropped at the next real turn start of another unit.
- Removed the old Geomancy follow-up/Potion fallback, PotionHooks.SetItem and the geohalf/geounlearned/genderdump test switches.
- Kept fallen-gear timing at the crystal/chest turn start. For review: AfterBattle_StoreUnits already returns a gone unit's gear at battle end unless +0x62 bit 0 is set; moving our return there could be simpler, but which units it skips needs a live check.
- Regabond's 04:05 test (log battle-20261228-0359): the entry fired at the caster's real turn start (no AI turn in between), yet Protect stayed. Cause: the game's Evading removal also sets the result's status kind bit (0x08, at 0x30FB6C); 2.30.0 set only the remove bits. Fixed in 2.30.1.

## 2026-12-28 afternoon (Regabond away)
- 2.31.0 gear effects are built behind a test switch (Tests\geareffects.txt), so the shipped behavior doesn't change. My choices:
  - Flail knockback uses the game's own knockback step (the one a critical hit runs), so it follows the game's landing rules. It rolls on the same proc draw as before and casts no Rush.
  - Knives give +1 Speed once, even with two knives.
  - Only "Armor" items lose Move; clothing and robes don't.
- Knife Poison: all knives except the Mage Masher already proc a status at 19%; the Dagger, Mythril Knife and Main Gauche proc Poison. I left the others' statuses as they are. Should every knife switch to Poison?
- Weather test switches (Tests\weather.txt, weatherprobe.txt) are now re-read at each encounter roll, so one session can test several kinds. Tests\weatherprobe-later.txt installs the probe's turn hook without turning the probe on.
- The test run is blocked on access to the game window (fft_enhanced.exe). The approval request timed out while Regabond was away.

## 2026-12-29 — core build step 1 (2.33.0), choices made while building
- **SpawnData PA/MA written as 7:** the table's own note says units get "PA - 1" and "MA - 1", so 7 gives the planned 6.
  HP has no such note: 65. The recruit-stats run logs each recruit's Lv1 raw stats, which settles it.
- **Growth for every human job,** not only the generic ones (HP 30, PA/MA 40). Story and special jobs left on the old fast
  growth with the new base 65 would have ended far above the generics.
- **Story/special job HP multipliers** take the Squire's step (x158/80 = x1.975), capped at 255 (the byte limit). Jobs
  that had 128+ all land at 253-255, so the big story bosses lose their HP differences until the separate boss/monster
  pass. Jobs with no multiplier in our table (10, 11, 15, 18, 19, 44, 59, 60, 69, 73, 93) keep the game's own.
- **Armor HP flat for every helmet, hat, hair adornment, armor, clothing and robe,** WotL items included. The two Akademy
  items (258, 259) aren't in either armor table we ship, so they keep the game's values.
- Existing saves: job multipliers apply at once (HP roughly doubles on current units); base stats only for new units.
  Regabond plans a new game for the real play test.

## 2026-12-29 — core build step 2 (2.34.0), choices made while building
- **Where the x0.65 x spread runs:** the result finish step (0x30A11C), before the game's difficulty scale and 999 clamp,
  on HP damage and HP healing. Spread drawn with the game's Battle_Rand15, which returns the middle during the forecast
  and the AI's practice turns, so both see the average.
- **Formulas scaled now:** weapon formulas 1, 2, 3, 5, 6, 7, damage magic (8) and healing magic (12). Everything else
  (Draw Out, Iaido, monk skills, Holy Sword, Geomancy, monster MA x Y skills, percentage/fixed ones) is unscaled: those
  powers were set for the old stats and need their own pass (item 5, later passes). The magic gun's own spell (formula 4)
  isn't scaled either.
- **Spell powers for the default option (x1.3):** tiers 9 / 14 / 18, and 24 for the -ja tier (same steps). Every other
  formula-8 spell is vanilla x 0.65 (Flare 30, Holy 32, summons 13-29, Zodiark 58, enemy spells too). Heals: Cure 11,
  Cura 17, Curaga 22, Curaja 29, Moogle 8, Faerie 16. The x1.0 option keeps meaning 1/1.3 of the default for damage
  spells (tier 1 = 7); heals were never in that option. The option itself is untouched (final options pass, #15).
- **Fists:** PA x (Brave+130)/200 x 3; the game's own Brawler x1.5 makes the Monk's 4.5. Brawler's level growth retired.
- **Guns and crossbows:** 5 + 0.15 x level in place of PA (crossbows were PA). Gun formula 3 keeps the mod's routine with
  that stat.
- **Retired with the core:** axe/flail/bag narrowing rolls (axes now plain PA, flails/bags PA with a 60-140% spread),
  Speed in knife/ninja/bow damage, the old fist and gun stats. Kept: Doublehand x1.5, spellblades (PA+MA)/2, procs,
  Brave status rule. The Dual Wield x0.8 test switch stays a switch until the step 4 WPs.
- **Drain results** (formula 6) are finished twice by the game; the drain's own call is scaled and the resolve's second
  call is skipped, so the caster gains what the target lost. Reaction results (Damage Split etc.) are never scaled.
- **Text:** item Scaling lines changed to match (PA and Speed -> PA; axes PA; flails/bags PA (60-140%); guns and
  crossbows Level). Spell text has no numbers, so it didn't change.
- **A/B switch:** Tests\oldcore.txt turns the whole core off (old formulas, old XA rules). The spell powers stay the new
  ones, so with the switch on spells are weak; it's only for comparing weapon numbers.

## 2026-12-29 — core build step 3 (2.35.0)
- **Rod cantrip only on rods with a damage spell** (Thunder, Flame, Ice, Wizard's Rod): their hit is a flat 1 and the
  cast uses power 8 (tier 1 is 9). The Rod, Poison Rod, Dragon Rod and Rod of Faith have no damage spell to cast, so a
  flat-1 hit would leave them with nothing; they keep the normal core hit for now. **Question for Regabond:** give them an
  element spell, or keep them as they are?
- **How the cast is recognised:** damage magic (formula 8) while the action's weapon word is one of those rods (a spell
  cast from the menu clears that word). The test run's log ("rod ... cantrip") confirms it or not.
- **Wizard's Rod** casts Fire / Thunder / Blizzard (tier 1) by default now, and its text says so.
- **Axe side tiles at 50%** (allies too) are on by default; the gear-effects switch no longer gates them. Axe WP 7 comes
  with the step 4 WP pass. Axe text corrected (it still said allies are spared, untrue since 2.25.9).

## 2026-12-29 — core build step 4 (2.36.0)
- **Weapon powers = the family baseline for every item** (knife 4, ninja blade 3, sword 5, knight sword 8, katana 4,
  axe 7, rod 2, staff 3, flail 7, gun 5, crossbow 6, bow 4, instrument/book/pole/bag/cloth 4, polearm 5, fell sword 5),
  WotL items too. Legendary +10% rounds away at these powers, so they differ only by their effects. Throwing stars and
  bombs untouched (Throw is a separate formula; see the Throw proposal in build_plan_core.md).
- **Ranges:** crossbows 3, guns 7 (WotL guns keep theirs: the WotL override file only carries power). Bows unchanged.
- **Gear effects and Dual Wield x0.8 are defaults now** (test files reversed: Tests\nogeareffects.txt,
  Tests\nodwpenalty.txt turn them off). Knockback only on flails without their own status: Flail of Flame (Oil) and
  Scorpion Tail (Poison) keep their status instead of losing it to the knockback.
- **Knife Poison:** the knives keep their own statuses; the Mage Masher (MP drain, no status) gets none. Question for
  Regabond: add Poison 19% to the Mage Masher?
- **Text:** flails "40% knockback" (Rush ones) and "Speed -1"; knives "Speed +1"; body armor "Move -1"; gun/crossbow
  ranges. Morning Star done with the rest.

## 2026-12-29 — 2.37.0 (Regabond's answers on rods, flails, Mage Masher)
- Poison Rod and Rod of Faith join the cantrip rods: 1 damage, always cast Poison / Faith (the Rod of Faith now casts
  Belief, ability 49, instead of its 19% Faith proc). Regabond was unsure about the Rod of Faith ("unless it casts Faith
  on hit"); the project assistant read that as yes. Easy to undo. Rod and Dragon Rod: no cantrip, normal hit.
- Flail of Flame: Fire damage + 40% knockback, its Oil removed. Scorpion Tail: 40% knockback and its Poison (50%, the
  flails' status chance) both roll.
- Mage Masher: keeps its MP drain (formula 47, which has no status step); a hook on that formula rolls Poison 19%
  (Brave-scaled like other procs) with the Dagger's Poison record. Untested: the status may not land if the game's
  apply step ignores statuses for that formula; the log line "Mage Masher Poison" shows the roll.

## 2026-12-29 — 2.38.0 Performer rework (research/performer_rework.md)
- Swift Feet and Encore Step use the free ability ids 481 and 510 (AbilityType Movement). Movement +3 / Jump +3 / Fly
  were not reused because the game gives them their effect by id.
- Seraph Song: HP MA+20 when hurt, else MP MA+10. Battle Chant / Heathen Frolic / Magick Melody: Brave/Faith ±3
  through the game's own result bytes (applied and shown by the game; with Brave stacks on they drift back like the rest).
- Finale: X 100, one ally within 4, instant; the ally's next critical roll (any weapon attack) lands, A x1.5.
- Witch Hunt: 15% of max MP (min 1), drained to the performer. Slow Dance: 1 in 4 CT -25, else Sleep/Stop/Slow.
- Encore Step heals allies within 2 by 5% of max HP after the Performer moves (HP set directly, no number shown).
- Innate Defense Boost (the project assistant's pick); Dancer gets Books too. Mincing Minuet unchanged.
- Kept the vanilla name "Heathen Frolic" (the sheet says Frolick).

## 2.39.1 (2026-12-29, Regabond watching the test)
- Performer innate: Defense Boost dropped (jobs 91/92 InnateAbilityId1 0). New innate in code: any instant action
  (no charge time: Attack, Items, Throw, Arithmeticks, songs, instant secondary abilities) keeps the dance going.
  Charged actions (spells with charge time, Jump, Aim) still end it. Only when the unit's current job is Performer
  (91/92); other jobs with Performance as a secondary sing OR dance. Job text says so.
- Swift Feet on 488 (was Movement +3): Regabond's pick of the freed slots. Its built-in +3 Move is held back by a hook on
  Unit_ApplyMoveJumpBonuses (bit 0x20 of +0x9C hidden while the bonus is added). Fly stays (11 flying monsters and
  Death Seraph have it innate). FOR REVIEW: the WotL Dark Knight's skillset (224, built into the exe) offers 488 to
  women and 491 (Jump +3) to men, so Dark Knight women now see Swift Feet. Regabond wants a Dark Knight movement
  ability of its own (options K1-K4 to propose); until then that's how it stands.
- Encore Step needed the stop-tile flag bit 2 (MoveHooks) to fire at all; now confirmed in game.
- Item 106 (rare Javelin, strongest polearm) is NOT to be reused; Oil Bomb waits for a free id (WotL range check).
- JP costs: the learn screens read the cost from ability.en.nxd (JpCost1 + 256*JpCost2), not AbilityData.xml.
  358 of 361 already matched; tools/sync_jp_costs.py now copies the XML costs into all 6 copies. Changed:
  Encore Step 320 -> 300, Teleport 1200 -> 260 (OPTIONS.md: Regabond 260), FOR REVIEW Zodiark 4000 -> 400
  (OPTIONS.md lists Regabond 400; until now the game showed 4000).
- OptionFiles: file reads/writes retry for up to ~2 s when another process holds the file (the JobData lock).
- GJP learn-row refresh: NOT fixed. The log shows the learn list is rebuilt right after each GJP purchase with the new
  pool, so the lists themselves are current; I couldn't pin which on-screen part stayed stale. Needs a screenshot
  next test (see NEXT_TEST_RUN).
- Firestorm built as weather kind 6 (optional 6th weight in Weather.txt; Mount Bervenia 25 in the draft table):
  snow drops + orange light, Fire x5/4, Ice net x3/4. The ember texture swap is the next step; weather as a whole
  stays parked/off until Regabond turns it on.
- Brave/Faith gear G1-G6 built inside the Brave/Faith stacks test (Tests\bravestacks.txt, so off by default like the
  rest of it): helmets (item type 20) +3 Brave, hats (21; hair adornments 22 not counted) and robes (25) +3 Faith,
  applied at the unit's first turn; Bracers (218) +1 Brave, Japa Mala (226) +1 Faith per turn, up to 6. G6 picked:
  Cursed Ring (222) -1 Faith per turn. Gear moves the drift target. Item descriptions not updated yet (after a test).
- I1-I4 battle items and the 4 new job abilities: not built yet - both need free ids (Item command abilities
  0x170-0x17D are all used; see research/brave_faith_ids.md once written).
- Option 6 built (ThrowAim.cs, on by default): Throw = PA x WP (was Speed x WP), now scaled by the damage core
  (x0.65 x spread) like weapons. Leg Shot / Arm Shot hit = the equipped weapon's family stat + X (Regabond's
  "whatever the weapon uses + the aim bonus"). Leg/Arm Shot text: "Hit: Weapon stat". Shuriken/bomb WPs unchanged;
  check Throw damage in the test (PA 10 x WP 4 x 0.65 = 26 vs vanilla Speed 8 x 4 = 32).
- Zodiark JP 400 confirmed (v2.3 value; coordinator 2026-12-29).
- Oil Bomb id-283 probe: approved in principle; folded into the next batched test run, no launch for it alone.
- Brave/Faith abilities: only action id 40 is free (research/brave_faith_ids.md); Regabond to pick which slots to
  repurpose for the other two.

## 2026-12-30 formula map (research/formula_map.md)

These are my calls, made under Regabond's "best call on ambiguous ones":
- **Monster formula 49 users (Bomblet, Choco Pellets, Spin Punch, Feral Spin, Heave, Snakecharm):** put in the core,
  but they keep the game's PA × (PA + Y) / 2. That's about 0.65× of what they did. They hit about like a monster's
  normal attack.
- **Formula 55 is now in the core.**
  - Rush goes from an average of 25 to 16 at Lv30. Fine: Regabond wanted Rush for its knockback.
  - Throw Stone goes from 15 to 10. It stays weak on purpose.
  - Cat Scratch is 30 and Tail Sweep 53.
- **Constructs (Destroy, Compress, Dispose, Pulverize):** put in the core with Y halved, at about 43–68 at Lv30. They
  were 132–210.
- **Jump:** put in the core. A spear Jump is 1.5× a normal attack (118 at Lv30), which is the vanilla ratio. It was
  2.3×.
- **Heaven's line (Celestial Void .. Divinity):** moved to formula 78 (MA × Y) on spell tiers 1–3. That's 29–65 at
  Lv30; it was 106–184.
- **Nether line:** put in the core, Y kept. Its inverse Faith already keeps it moderate against normal Faith.
- **Tri-Thunder, Tri-Flame and Nanoflare:** moved off the formula 30 re-dispatch to formula 78. Tri-Flame goes from
  244 to 77 at Lv30.
- **Left as they are:**
  - Missing-HP damage (Revengeance and others).
  - The percentage formulas.
  - The monster heals (MA × 1–3).
  - Zodiark (Y58, about 2× Bahamut). It's in the core already, and it's Regabond's number.
- **Heaven's line:** re-set to vanilla's ratio vs a normal attack, as Regabond asked. Y is 9 / 10 / 11 / 11 / 12 / 16.
  The Nether line and Impiety already match vanilla's ratio through the core, so I left them unchanged.
- **Traps:**
  - Death Trap, Sleeping Gas and Degenerator: reverted to always land (Regabond 2026-12-30, keep vanilla).
  - Steel Needle is unchanged at max HP / 5 (1.2 hits).
- **F1–F3, applied (Regabond 2026-12-30):**
  - Unholy Sacrifice: × 0.5 after the core (DamageCore).
  - Crushing Blow: power 2. Abyssal Blade: power 1.
  - Holy Sword: Cleansing Strike 3, Northswain's Strike 2.
- **Judgment Blade and the other area Holy Swords:** Regabond said Judgment Blade is much too hard as an area skill.
  The area ones are set at or near Agrias's own attack:
  - Judgment Blade 0, which is 1.0×;
  - Hallowed Bolt and Divine Ruination 1, which is 1.125×.
- **Knight swords WP 8 -> 7 and spells S2 (Regabond 2026-12-30, "I agree to your proposed sword and spell changes"):**
  - Knight swords: about 4.5 hits to KO a same-level Squire (was about 4.0), just under the Dual Wield / Doublehand
    builds that spend a support slot. Holy Sword scales with WP, so its skills drop by the same 1/8.
  - Spells: tiers 1-4 power 12 / 17 / 20 / 25 (was 9 / 14 / 18 / 24). I picked S2 over S1 because Regabond asked for more
    on the lower tiers; S1 would raise tiers 1 and 2 only. The x1.0 spell option keeps its 1/1.3 meaning (9 / 13 / 15 / 19).
    MP costs unchanged.

## 2026-12-30: Devotion "cast a spell" false trigger (test 3)
- Seen: Zell's Cyclone (Monk) gave "cast a spell (Devotion): Faith 9 -> 12".
- Cause: not Martial Arts. Their ability rows have no Silence bit (rec5 0x00 in the diag lines). Every action ends with an empty apply on the actor (no hit, no damage, no heal). Zell's Cyclone touched no one, so the formula block still held the last worked-out ability: Swift's charging Cure (ability 1). That empty apply was read as a cast.
- Fix (coordinator's call under the overnight rule): the spell checks skip that empty self-apply. Real casts, heals and misses on other units count as before.
- Not tested in game yet.

## 2026-12-30: Defend (D1 + E2), Guardian (A2), Q5 dropped
Regabond picked "D1 + E2", "A2", "Q5a or none". What I built and the calls I made (SquireGuard.cs, DamageCore.cs, tools/guardian.py):
- **D1:** every unit gets the Evasive Stance command. The bit (479, +0x9B 0x40) is lent only while the battle menu builds the command list, so the game's own stance runs. My call: **the AI is unchanged.** The game's AI decides on the stance from the equipped support word, not the bit (fft-tic-reference). Forcing that for every AI unit would make every enemy end every kept plan in the stance. So enemies and Auto-battle use it only with Evasive Stance equipped. The 479 text now says so.
- **E2:** a unit in the stance (Evading) takes 25% less HP damage. This applies to every formula, reactions included, after the core and before the 999 clamp. The forecast shows the cut number. MP damage isn't cut.
- **A2 Guardian (483):** "the unit and every living ally directly next to it (1 tile, any height) can't have equipment destroyed or stolen". It lends the game's Safeguard bit for the one check. JP 250. The Squire learns it in Fundaments' support slot that held Evasive Stance (which every unit now has), using the Safeguard icon.
- **Q5a dropped:** the equip menu always takes the acting unit and has no target step (research/squire_q5_safeguard.md). Redirecting it means new menu and UI hooks with possible inventory side effects, which is not safe enough. Per "Q5a or none": none.
- **Test switch Tests\teststock.txt:** Defender (knight sword) is sold at every Outfitter from chapter 1 for 100 gil. Remove the file and restart to undo.

## 2026-12-30: N2 Aim/Charge and Throw (research/aim_throw.md)
- **Overwatch (yuz) owns 413 (was Aim +20):** the hook skips a bonus of 20, so Overwatch is untouched. The top Charge
  is +10 = 2x an attack.
- **Charge +K = +10% per point of the weapon stat**, no longer flat +K. Charge +20 is 3x an attack at every level, the
  same fixed-ratio rule as Jump.
  - Before, it was 3.5x at Lv10 and 2.4x at Lv50.
  - Guns use the same rule (5 + 0.15 x level, then x(1 + K/10)).
  - Untested. Undo: ChargePercentPerPoint = 0 is not enough; remove the ChargeAsPercent() call and restore the gun line.
- **Throw unchanged:** a shuriken or bomb = one dual-wield Ninja attack (5.4 hits).
- **Open:** AT1 (bow attack about 8 hits) and AT2 (Charge CT).

## 2026-12-30: N4 gender locks (research/gender_locks.md)
- **Removed the Warriors' Guild 8/7 cap:** each recruit candidate is now a random sex. Untested.
- Everything else was already free:
  - gear is unisex in this version;
  - Charm-type abilities have hit any sex since 2.21.0, and their text never mentioned sex;
  - the Performer is one job.

## 2026-12-30: N7 Z1 built (ZodiacMarks.cs, untested)
- On by default (Regabond approved). File switch Tests\nozodiacmarks.txt turns it off. No Configure Mod option, per the
  "no option changes until the final pass" rule.
- Squares are refreshed at turn start and after the game's own clear. A unit that moves during the active unit's turn
  (knockback) keeps its old square until the next refresh. This is accepted to keep it off per-frame work.

## 2026-12-30: AT3 bombs on level (Regabond), untested
- Bomb stat = PA of a 95% unit at the thrower's level, for every thrower: 6.2-7.1 hits on a same-level Squire.
- I picked 95% as the middle of Regabond's 6-7. AT1 kept (bows about 8 hits). AT2 (Charge CT) unchanged for now.

## 2026-12-30: AT2 (Regabond)
- **Charge wait times stay** as they are: +2 3 ticks, +4 5, +7 6, +10 8, Overwatch 10.

## 2026-12-30: N1 items built (BattleItems.cs, tools/items_n1.py), untested
Regabond's plan, as given: the five slots, prices, Oil Flask for Chemists only, the Brave/Faith rules, the find/drop swaps.
My calls inside it:
- **How the Brave/Faith items work:** their chemist rows use Steel's formula 58 (always lands, the game shows and
  applies the change). The formula is wrapped so these four write +/-6 Brave or Faith; Steel and Stand Fast are
  untouched. A second use of the same item on a unit shows no effect. The opposite item gives back exactly what the
  first moved (98 Brave + Lion's Heart = 100, then Hare's Foot = 98).
- **Battle-only:** the items' own net change is taken off right before the game's 1/4 carry-over. With the Brave/Faith
  stacks test on, the item moves the drift target instead, so it doesn't drift away.
- **Oil Flask area:** radius 1 (the target and the 4 tiles next to it), height 2, and the **user's own tile is left
  out**. Without that, a Chemist using it on an adjacent enemy would always oil itself. Items have no area in the
  game, so the range code is wrapped for this one item. Tests\nooilarea.txt makes it single-target.
- **Inflict row 127** for the Oil (rows 29-31 are the Performer's, 122-126 are used by the disabled Antidote mod).
- **JP:** Lion's Heart / Saint's Candle 200, Hare's Foot / Ash of Doubt 150, Oil Flask 100 (were 120 / 360 / 80 /
  40 / 50). Antidote 30, Gold Needle 100 unchanged.
- **Shops:** Oil Flask from chapter 1; the four Brave/Faith items from chapter 2 (Saint's Candle was Elixir's chapter 4).
- **Poach table** (it was checked): 6 rows gave these items. Same swaps as Move-Find: Black Chocobo (Eye Drops ->
  Antidote), Black Chocobo rare (X-Potion -> Hi-Potion), Dryad (Eye Drops -> Antidote), Piscodaemon (Echo Herbs ->
  Gold Needle), Greater Malboro (Elixir -> Phoenix Down), Pig (Maiden's Kiss -> Remedy). Carcass prices follow the new
  item. Shipped as poachitem.en.nxd (English only, like our other text).
- **Battle spoils:** the 5 units in our ENTD copies are swapped. Battles that use the game's own ENTD files still drop
  the new item in those 5 spots (2 Lion's Heart, 1 Saint's Candle, 2 Oil Flask). I left that as a small bonus.
- **Shop lists checked:** consumables aren't in ItemShopsData; every shop sells them by ItemData's chapter.
- **Save carry-over:** stock and learned abilities move by id: X-Potions in stock become Lion's Hearts, and so on.
- The old Tests\oilbomb.txt (Snowmelt as the Oil Bomb) is obsolete; the file isn't present.

## 2026-12-30: N3 monster pass (research/monster_pass.md), model only
- **Applied M3 (a clear bug):** Grenade MA growth 7 -> 37 (like the Bomb). It was the only monster still on the game's
  7, which made its Fira 2.6 hits.
- **Everything else is proposed, not built:**
  - M1 monster fist power 3 -> 7.5: their attacks are now 13-22 hits to KO a Squire.
  - M2 HP multipliers to 6.5 (small) / 8 (big) hits.
  - M4 skill powers.
- The dashboard now has real monster rows; the old generic monster rows are labelled "Monster (rough)".

## 2026-12-30: N3 monster build (Regabond: M1 with PA/MA ~110% of humans, M2, M4, M4b)
- **This replaces the older rule** ("monster damage through the per-family PA multipliers, not base stats"). Monster PA
  and MA multipliers are now set so the stats sit at about 110% of a human's (PA x1.335, MA x1.092), and the damage
  level comes from the natural power (5.5).
- **My calls:**
  - Natural power 5.5, not 6, to keep the mean near 6 attacks (6.4 in the model). If play runs hot as in play-test 1,
    it can drop to 4.5 (one constant).
  - Changed multipliers only. Growth and spawn rows are not changed (save-compatible).
  - Big monsters = Dryad .. Tiamat (jobs 124-141), aimed at 8.5 hits. Small ones are aimed at 6.
  - Tail Sweep is 1.5 attacks, as a dragon's signature move. The other physical specials are 1.3.
  - "Signature" MA skills at 1.5: the breaths, Tri-Flame, Tri-Thunder, Gigaflare, Choco Meteor, Breathe Fire.
    Everything else is 1.0.
  - **Shared skills cast by a monster stay the shared spell** (Fira, Titan, Bahamut, Nether Ashura, Throw Stone,
    Pummel, the Geomancy ones, Bizen Osafune), for consistency. That leaves Bahamut on the Greater Hydra at about
    2 hits.
  - Cat Scratch and Tail Sweep moved to formula 49 (a fixed share of the attack), so they no longer vary.
- **Untested:** the Y address 0x7B079E used by DamageCore.MonsterSkill. The log line "monster skill <id>: MA x Y -> MA x
  5.5" will confirm it in the next test.

## 2026-12-30: monster PA / MA band (Regabond's follow-up)
- **Decided (Regabond):** skills shared by humans and monsters get no monster-only changes, because monster stats are
  balanced against humans.
- Every family's PA and MA multiplier is now pulled into 105-120% of a same-level human's (mean of Lv10/30/50).
  tools/monster_n3.py does it (LO/HI).
- **35 families changed.** The bigger moves:
  - Tiamat MA 131 -> 112.
  - Wild Boar PA 152 -> 131. Pig PA 93 -> 116.
  - The undead (Bonesnatch, Ghoul, Ghast, Revenant) MA about 115-120 -> 109.
  - Most low-MA families (cats, squids, birds, Floating Eye) MA about 95-105 -> 114.
  - The big monsters' PA (behemoths, dragons, hydras) 100-109 -> 111.
- **Side effects:**
  - The Pig line loses its "weak" identity and the Wild Boar its "strong" one.
  - Monster MA-based status chances rise slightly for the low-MA families.
- **Bahamut on the Greater Hydra stays about 2 hits.** Its MA is in the band; that's the summon's own power, the same for
  a human with that MA. If Regabond wants 1.5, Bahamut's Y is the lever (it affects players too).

## 2026-12-30: audit follow-up (Regabond: fix both)
- **Dark Whisper (Tiamat, 344):** formula 94 -> 78, Y 8, rescaled to MA x 5.5 x 1.5 (about 1.67 hits at Lv30).
  - It keeps its inflict row (instant KO / Sleep chance), since formula 78 applies statuses.
  - **Untested:** whether its random strikes in the area stay the same under formula 78. Tri-Flame does the same
    thing on formula 78, so they should.
- **Choco Cure (269), Life Nymph (318):** MA x 5.5 x 1.05, not in the core (no x0.65). About 1.47 / 1.75 / 1.86 hits
  at Lv10 / 30 / 50.
- **Magick Nymph (319):** MP = MA x 5.5 x 0.26, a quarter of the heal, like Chakra.
- Y is set to 6 / 6 / 1 in the data. DamageCore.MonsterHeal rescales the result for monster casters only. The log
  line "monster heal <id>: ..." will confirm it in the next test.
- **Pig line exception (Regabond):** keep the Pig line's feel. The Pig, Swine and Wild Boar PA multipliers are left out of
  the band (KEEP_PA in tools/monster_n3.py): Pig 93, Swine 107, Wild Boar 152. Their HP and MA follow the general rules.

## 2026-12-30: knives WP 4 -> 3 (Regabond: "they're partially utility-ish")
- Items 1-10 (Dagger .. Zwill Straightblade), in both ItemWeaponData copies.
- They keep Speed +1 and their 19% procs. Descriptions show no WP, so no text changed.
- **Knock-on:** a Ninja's Throw of a knife uses the same WP (Throw is PA x WP).
  - A Thief's knife attack goes from about 9 hits to KO a same-level Squire to about 12 (Lv10-50).
  - Knives have no WotL entries (the WotL weapons are swords, axes, ninja blades, spears and others).
  - Dashboard rows were added: Attack (knife) and Throw (knife).

## 2026-12-30: shields, cloaks, clothes and robes on a value budget (research/shields_cloaks.md)
- Regabond: unique combinations, no progression, less evasion for stronger traits; chapters only introduce mechanics.
- My calls:
  - The point values and budgets.
  - Robes are included with clothes.
  - The new traits: Buckler Disable, Round Shield Blind, Platinum Shield Halves Holy, Crystal Shield Stone, Genji
    Shield Protect at start, Elven Cloak Sleep, Featherweave Cloak Float, Leather Plate Immobilize.
  - The Hempen Robe drops MA +1.
  - The Onion Shield keeps its WotL row.
- **First-threat timing** (table in the doc; from game knowledge, needs checking):
  - Buckler and Round Shield swapped traits: Blind is chapter 1, Disable is chapter 2.
  - Leather Plate and Adamant Vest swapped traits: Poison is chapter 1, Immobilize is chapter 2.
  - The Black Garb shop moved to Chapter3_Start, and the Crystal Shield's to Chapter3_SaveRafa.

## 2026-12-30: signature weapons for unique characters (research/unique_signature_gear.md)
- Done in code at Unit_ApplyEquipAbilities, by character id.
- My calls:
  - Rapha gets Rods and Marach gets Poles (split, so each has their own).
  - Luso gets Swords and Balthier gets Guns.
  - Ramza, Beowulf and Cloud get Swords.
  - Agrias, Meliadoul and Orlandeau get Swords and Knight Swords.
  - Reis and Construct 8 get none.

## 2026-12-30: Onion set (needs Regabond)
- The Onion set is locked to the Onion Knight by the game's equip check.
- WotL Restoration makes it the end-game set: WP 50, shield 80/75, HP 200 / 250.
- Our flattening cut it to WP 5, 30/30 and HP 16 / 36.
- Left as is for now, and asked Regabond whether the Onion Knight's set should stay an exception to flat gear.
- **Decided** (Regabond's card): Legendary tier, a bit above flat.
  - Onion Sword WP 7 and Onion Shield 40/40.
  - Onion Helm HP 20 and Onion Armor HP 44.
  - The Onion Gloves keep their immunities.

## 2026-12-30: material families (Regabond: Mythril = magick, not all MA +1; Gold = Faith / Dark resist / Holy boost)
- **Built** (shields that were already in the value-budget build):
  - Platinum Shield: Shell at battle start, 24/14 (was Halves Holy, which belongs to Gold).
  - Diamond Shield: Protect at battle start, 32/6.
  - Genji Shield: Halves Earth, 38/6.
  - Row 54 is free again.
- **Proposals** for the other Mythril and Gold items are in bland_items.md (not built).

## 2026-12-31: stacking trims, the Gold family, Crystal Mail, Diamond Helm (tools/gear_families.py)
- **Trims** (Regabond's card, "Trims only"):
  - Lordly Robe PA 0.
  - Zeus Mace PA +1.
  - Genji Gloves +1/+1.
  - Brass Coronet MA +2.
  - Dreamwaker and Crown Scepter MA +3.
  - Acacia Hat Speed +1.
  - Hardscale Bag no Speed.
- **Gold:**
  - Golden Shield: halves Dark.
  - Golden Helm: Faith at battle start.
  - Gold Hairpin: boosts Holy.
  - Golden Armor: boosts Holy and halves Dark.
  - Golden Staff: halves and boosts Holy, casts Holy.
  - Golden Axe: Holy element.
- **Crystal Mail:** immune Stone and Doom (was Shell at start). My pick: crystal preserves.
- **Diamond Helm:** Protect at battle start (was immune Confuse).
- **Rows:**
  - 54 is now Golden Helm, 70 Golden Armor and 79 Crystal Mail.
  - Rod and Oak Staff moved from 79 to the identical row 1.
  - No free rows are left.

## 2026-12-31: gear stacking caps (Regabond): PA +5, MA +7, Speed +3
- **PA:** already +5, no change.
- **Speed (+4 -> +3):** Ninja Gear and Mirage Vest lose Speed +1. Ninja Gear keeps Invisible and goes back to 7/0
  evasion; Mirage Vest keeps its immunities.
- **MA (+9 -> +7, dual +12 -> +8):**
  - Wizard's Robe and Magepower Gloves go from +2 to +1. Wizard's Robe evasion goes from 0/4 to 1/9.
  - The MA +2/+3 weapons can't be dual-wielded any more (TwoSwords off): Runeblade, Wizard's Rod, Mage's Staff,
    Staff of the Magi, Nirvana, Dreamwaker, Stardust Rod, Crown Scepter.
  - Dual +8 only via the Materia Blade+ (a single bonus copy; flags not read, left alone).

## 2026-12-31: weapon grips H1-H3 (Regabond: "H1, H2, and H3"; research/handedness.md)
- **H1:** Materia Blades lose dual wield.
- **H2:** knight swords lose dual wield. They keep Doublehand and a shield, as I proposed H2. The coordinator's relay
  said "two-handed only", which wasn't the proposal; that would be a further step if Regabond wants it.
- **H3:** flails become two-handed only.
- **Hits to KO a same-level Squire are unchanged for a single weapon:** knight sword about 4.5, Iron Flail about 5.3.
  Removed: dual knight swords (about 2.3) and dual flails.

## 2026-12-31: Doublehand skips two-handed-only weapons (Regabond, relayed by the coordinator)
- **Done:** axes, bows, fell swords and flails drop the TwoHands flag (0x04), so Doublehand gives them no bonus.
  Equipping and grip come from ForcedTwoHands and are unchanged.
- **Hits:** a single weapon is unchanged (Iron Flail about 5.3 to KO a same-level Squire). Doublehand on a flail goes
  from about 3.5 to 5.3.
- **Knight swords two-handed only (H2 no-shield step):** done after Regabond allowed it directly. Note his Dec 28 intent, "same as 1-handed + Doublehand, slightly higher": a sword's WP 5 x1.5 = 7.5, but a
  knight sword is WP 7. WP 8 would match "slightly higher".

## 2026-12-31: knight swords WP 8 (Regabond, relayed by the coordinator)
- **Change:** knight swords are two-handed only and WP 8 (was 7). That's about 4.0 hits to KO a same-level Squire, just
  above a sword with Doublehand (7.5).
- **Knock-on:** Holy Sword skills are up 1/7.
- **Files:** tools/gear_families.py (KS_WP8), core_step4_weapons.py and formula_curves.py updated.

## 2026-12-31: bland-list build (Regabond approved the B list; untested)
- Built every approved B item with tools/bland_build.py plus code (GearEffects, WeaponHooks, DamageCore). The full list, every conflict with a later rule and how it was settled is in research/bland_build.md; the workbook has it on the "Conflicts resolved" sheet.
- **Bug fixed:** bonus rows 54 and 70 weren't free. The White Staff (immune Doom, Sleep) and Barrette pointed at them. Both are restored; the Golden Helm and Armor moved to WotL Restoration's free rows 106 and 107. New bonuses go to 108+.
- **Stacking caps hold** after the build: PA +5, MA +7, Speed +3. To get there:
  - The Bracers go from PA +2 to +1, because the Power Garb is now PA +2.
  - The Iron Sword (PA +1) can't be dual-wielded.
  - The Ninja Blade's Speed counts once with knives.
- **Not built, waiting on you:**
  - Materia Blade MP +30 (weapons have no MP field; needs code).
  - Sagittarius pierce (B1k; new area hook).
  - Genji Armor "grants Protect" (B4e; Protect belongs to the Diamond family).
  - The Genji set bonus (B10).
- Morning Star's Immobilize uses the flail roll (50%, like the Scorpion Tail's Poison) rather than the 19% weapon roll.
- Orochi's formula was moved from WotL's 6 to 1 so its 19% Poison proc can fire.
- The stacking audit and the workbook read WotL rows 85+ for any item now. Before, they missed bonuses that classic items took from WotL rows.

## 2026-12-31: weapon edits since a843bd8 were not reaching the game (fixed, untested)
- The mod rebuilds its option tables (Ability, Item, ItemShops, ItemWeapon, Job, Spawn) from Options/Base at every start (OptionFiles.PatchTable). Since a843bd8, the weapon edits had gone only to the live ItemWeaponData.xml, so each start overwrote them with the Base copy.
- Lost that way: no dual wield on the MA weapons, the H1-H3 grips, Doublehand skipping two-handed weapons, knight swords two-handed and WP 8, and the bland-list weapon fields.
- The Base copy now matches the live one again; bland_build.py keeps it synced.
- New check before each install: tools/check_option_bases.py (exit 1 if any rebuilt table differs from its Base).
- Installed ItemShopsData.xml: robocopy /XO can skip the live copy, but that's harmless. The repo's shop edits go through Options/Base, which the mod never writes at runtime, and the live file is rebuilt from it at start.

## 2026-12-31: Genji pieces, Sagittarius pierce, Materia Blade MP (Regabond's answers; untested)
- **Genji:** a themed bonus per piece, no set bonus. Theme: Elmdor, the undying vampire lord.
  - Shield: immune Vampire (replaces halves Earth; same budget, 38/6).
  - Helm: immune Blind and Sleep.
  - Armor: Regen at battle start and immune Doom.
  - Gloves: unchanged (PA +1, MA +1).
  - In this build the set is sold after Kill Elmdor, not steal-only, so I kept it at normal tier.
- **Sagittarius pierce:** the tile behind the target, in line from the archer, takes half; allies too, any height level. If the shot is off-axis, the tile behind is one step along the larger axis.
- **Materia Blade:** +30 max MP in the equipment hook; a unit at full MP stays full.
- bland_build's text helper had flipped trait order on every run; it's stable now.

## 2026-12-31: Genji Gloves grant Dual Wield (Regabond)
- The Gloves set the Dual Wield bit after each equipment rebuild. Their PA +2 / MA +2 is split over the Helm and the Armor, +1 each on both.
- Kept the Helm's built traits (immune Blind, Sleep). G1 (Confuse, Berserk) was Regabond's call: built 2027-01-01. The Shield gets no stats because of the caps.
- Caps still hold: PA +5, MA +7, Speed +3.

## 2026-12-31: Genji set Legendary, awarded for beating Elmdor (Regabond)
- The set is no longer sold. All four pieces are awarded at the end of Limberry Castle Keep (ENTD 456) when Elmdor, wearing the set, is beaten (KO, crystal, chest or critical HP). It's once per save by nature: a story battle is won once, and a reload resets the inventory.
- Elmdor's support there is Safeguard instead of Brawler, so the set can't be stolen or broken.
- Legendary budget: Shield 46/8, Helm HP 20, Armor HP 44. The caps hold.
- Risk: another mod that ships its own battle_entd4 (an encounter mod) would override the Safeguard edit, depending on load order. The award doesn't depend on that file.

## 2026-12-31: victory-screen spoils (ExtraSpoils)
- New hook right after the game builds the spoils list (BattleSpoils_Collect 0x2726CC, from skeewirt's reference): providers append items, up to the list cap (16 entries including the gil line). The victory page shows them and the game gives them.
- The Genji set goes first, then gear stolen from the party this battle. The old battle-end path gives directly only what wasn't listed: the hook missing, the list full, or no victory page. The log says which.
- The exe runs the victory page before AfterBattle_StoreUnits (where our battle-end hook sits), so nothing can be given twice.

## 2026-12-31 Random squads: place chapter, not current chapter (superseded)
- **Superseded:** Regabond said yes to updating older battlefields for later chapters (see below).
- **Decision:** a random place's roster follows the chapter the place opens in, so Mandalia stays a Ch1 job mix
  in Ch4.
- **Why:** the ENTD files are written once at load, and a per-battle redraw would mean another hook.
- **Also:** Arithmetician is left out (the AI aims Math Skill badly), and Mime only appears in formations with 3+
  human looks.
- **To change it:** a battle-load hook could redraw by current chapter if Regabond wants that.

## 2026-12-31 Random squads redrawn by the current chapter (Regabond said yes, 05:19 UTC)
- Random battles redraw their human jobs at battle load by the chapter you're in, so older battlefields update for
  later chapters (PartyScale.BattleLoad, RandomSquads.Remap).
- The shipped files keep the place-chapter squads as the fallback.
- Performer (91) is used for both genders. Dark Knight (160) joins Ch4 only with WotL Restoration loaded.
- Untested. The chapter marks are read from the Chapter table and logged once
  ("random squads: chapter progress marks …"). Check them on the first run.

## 2026-12-31 Death heals undead for 30% of max HP (for Yuguewood's undead coven)
- Death (ability 30, formula 14) heals an Undead target instead of killing it. Y = 30 sets the heal to 30% of max HP,
  about one Curaga, which keeps healing modest. On a living target the KO still lands, so it's unchanged for players.
- Set in every overrideabilityactiondata.nxd copy (tools/death_undead.py), including the Vanilla spell option, so
  the coven behaves the same whichever spell option is picked.
- AI check (AI4): does the AI cast Death on a hurt undead ally? The worth test handles the undead swap, so it should.

## 2026-12-31 Oil Flask learn chance 0 (Items secondaries never get it)
- Enemies with Items as a secondary roll each Items slot by its learn chance. Oil Flask's was 50%. It's now 0, so
  only Chemists (their own job, always fully learned) have it. Players buy it with JP as before.
- Still open, for Regabond: limiting Oil to the two Oil Chemists (research/battle_audit.md, "Oil Flask audit").

## 2026-12-31 Death reverted to vanilla on undead (Regabond: no cap)
- The 30% change is undone in every copy. The undead monsters absorb Dark (vanilla), but the coven has no Dark spell,
  so Death stays its sustain.

## 2026-12-31 Hard: +2 level shift, random-battle champion (Regabond's refinement), untested
- The party level used for relative and random enemy levels is +2 on Tactician. Bosses (fixed levels) are unchanged;
  bosses +2 is proposed.
- Champion rule: research/battle_audit.md, "Hard picks".

## New player jobs: plan (Regabond 2026-12-31)
- At minimum: the Job Tree working for Dark Knight and Onion Knight, and prestige jobs (J3,
  research/new_player_jobs.md).
- The tree is built from GenericJobs' tree patches (MIT) plus our own runtime copy of a job box in place of the
  missing layout file. That's Regabond's option A, done without copying the framework's GPL-3 code.
- **To-do, future option (B):** load Mod Studio Framework for fully separate new jobs; GJP would move off slot 22.

## Job Tree arrows and prestige jobs (Regabond, 2026-12-31)
- **Missing arrows:** the 8 missing Job Tree arrows get built (option 3a). They're made from the layout's line pieces
  with the panel-copy trick, **after fixes 1 and 2 pass testing** (NEXT_TEST_RUN checks 17 and 18).
- **Prestige jobs:** six. Skyseer/Netherseer, Templar, Machinist, Holy Knight, Divine Knight and Sacred Blade. Nothing
  is built until Regabond answers on:
  - the placements;
  - the seers (one combined job, or two jobs);
  - Sacred Blade's parent (Thief or Dragoon);
  - recoloured sprites.
- **Seer (Regabond 07:30):** one combined Seer prestige job on Arithmetician, with 4 Sky Mantra and 4 Nether Mantra
  abilities in positions 8–15. Picks and unlock are proposals in new_player_jobs.md.
- **Regabond 07:33:**
  - Holy Knight, Divine Knight and Machinist unlocks become 6 + 6 in their job pairs.
  - Templar is dropped; some Spellblade spells move onto an existing job. Which job and which spells are still open
    (proposal: Samurai).
- **Sacred Blade:** stays on Thief, with its 5 actions in positions 7 and 9–12 (Regabond, 2026-12-31).
- **Prestige sprites (Regabond 07:34):** yes to the recommendation. Each prestige job gets a recolour of its parent HD sheet on its own sprite pair, with a new palette file and team colours kept.
- **Spellblade (Regabond 07:49, "DK gets 6"):** Dark Knight gets Blind, Silence, Sleep, Break, Dispel and Zombie in
  positions 5–10 of skillset 224 (DarkKnightKit.cs). Samurai is unchanged.
- **Seer JP:** Heaven's Wrath and Hell's Wrath are priced at 80 JP (AbilityData; my proposal, approved through the
  coordinator).
- **Prestige faces (Regabond 08:49, "yes add that to the list"):** step B6, after the sprite step B4. Each prestige job gets its own HD face, made from its FFHacktics sheet portrait (Scale2x, or more if the face format allows more colours), with credits as in art/CREDITS.md. Plan: research/sprite_spec.md.
