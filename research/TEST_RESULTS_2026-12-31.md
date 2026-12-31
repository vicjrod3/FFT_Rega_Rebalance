# Test results 2026-12-31 (overnight run, unattended)

Builds: 29bf3a4 (launch 3), then 6740235 (crash fix), installed. Nothing was saved in the game. The game's own
mid-battle suspend was used once, and I left every battle with "Return to World Map", so nothing was gained or kept.

## Crash found and fixed

- **Opening the party menu from the world map crashed every time** (crash at 0x277F0E, the end of UnitWork_SetNameKey,
  with a smashed return address).
  - Cause: the signature-weapons hook (SignatureGear, on the leaf routine Unit_ApplyEquipAbilities 0x27788C). Two
    callers (0x275C4B, 0x2760B6) pass rcx straight on to the next call without reloading it. The managed hook
    clobbered rcx, so the unit build ran on a stack address and wrote over the stack.
  - Found by bisecting with the new switch `Tests\skip.txt` (one piece name per line; those pieces don't install).
    Runs: half off = no crash, 6 off = no crash, 3 off = crash, leaving SignatureGear / PerformerHooks / LimitBlades.
  - Fix (6740235): the hook goes through RegSave's stub, which keeps rcx and r8–r11. RegSave now also takes rcx/rdx.
  - Verified: with everything on, the party menu opens.

## Checks

| # | Check | Result |
|---|---|---|
| 17 | Job Tree panels (Dark Knight, Onion Knight) | **Pass.** Both panels sit in the top corners. Up from Black Mage reaches Dark Knight; Left from Squire reaches Onion Knight. Confirm on either returns to the job screen without a crash. The other 20 panels look as before. |
| 17 | Panel label | **Bug (cosmetic).** On a unit with Dark Knight unlocked (Jeanne), hovering the panel shows "Lv. Lv. --" instead of a level. The job's level is 0 (unlocked, never used). To do: look at the copied box's level text. |
| 18 | Requirement arrows | **Pass.** Mime shows Squire 5, Chemist 5, Geomancer 4, Orator 4, Summoner 4, Dragoon 4 (our table row 18). Samurai shows its Lv. 2 arrows. There are no Dragoon→Samurai or Summoner→Performer arrows. |
| 19 | Dark Knight / Onion Knight unlock | **Pass (tree).** Jeanne (Knight 6, Black Mage 8) has the Dark Knight panel in colour. Ramza (Knight 8, Black Mage 5) has it dimmed. No unit has Squire 6 + Chemist 6, so Onion Knight is locked for everyone (correct). **Gap:** the job screen still lists only 20 jobs, so an unlocked Dark Knight can't be picked yet. That is B2, the job screen's second page. |
| 20 | Dark Knight spells | **Partial.** In memory, skillset 224 holds Blind, Silence, Sleep, Break, Dispel and Zombie after its five, with the right flag bits. Nobody is a Dark Knight, so the ability list and use in battle are untested (blocked by B2). |
| — | Battle load (Mandalia, test enemies) | **Pass.** Level scale: party level 46 (5 highest 49 48 47 45 43). Hard champion: Dragon Lv 51 = party + 5. The enemy turns ran without a crash. |
| — | Battle load (Mandalia, normal) | **Pass.** A monster squad (chocobos, coeurls, a goblin) with a champion chocobo at Lv 51. Random squads redrew 0 units, as expected for a monster battle. |
| E14 | HD looks | **Loads ON; not exercised.** The Mandalia battles have at most 5 distinct looks. They need a human random battle with 11+ looks (Ch3–4 towns or plains). |

## Notes

- Test switches left as they were: testbattle.txt (I moved it aside for one run and put it back), weather.txt
  (always Firestorm), hurtallies.txt and the others. `Tests\hdlooks.txt` stays on, as the test-switch rule asks.
- `Tests\skip.txt` isn't present, so everything installs.

## Afternoon run (builds 01b0b68 .. 5e4ac4e, played by Claude with Regabond at the PC)

Tests\prestigelist.txt was on for this run only. Nothing was saved by hand. The game made its own battle autosave
when the Mandalia battle started, and I closed the game from that battle's System Menu.

### Crash found and fixed

- **Changing a unit to a prestige job crashed every time** (Jeanne → Sacred Blade; twice, plus once with
  Tests\noprestigelooks.txt, so not the look swap).
  - Where: in a worker thread, at the release of a refcounted resource (0x3AD5C takes the lock at 0x1D8BCD8).
  - Cause: PartyUnit_FaceIndexForJob (0x2897B4) gives a job below 0xA0 the face record 2 × job − 124. For jobs
    142–148 that's 160–172, past the face records, so a garbage face texture was loaded and then freed. Dark Knight
    (160) takes the 2 × job − 236 branch, which gives 84, a valid record.
  - Fix (5e4ac4e): a stub at 0x2897CD swaps a prestige job for its parent before that sum.
  - Verified: the change goes through. The Status header reads "Sacred Blade Lv. 5, Next 399, JP 491" (Thief's).

### Checks

| # | Check | Result |
|---|---|---|
| 21 | Page two | **Pass.** Down from the bottom row shows page two: Dragoon / Samurai / Ninja on top, then Dark Knight (Lv. 1, 0 JP), Onion Knight as a silhouette, Sacred Blade. Up goes back. |
| 21 | "Lv. Lv. --" | **Fixed.** The Job Tree panel shows "Lv 1 Dark Knight". |
| 21 | Onion Knight popup | **Pass.** Requirements: Squire 6 / Chemist 6, Chemist shown in red at Lv. 4. |
| 21 | Change to Dark Knight | **Pass.** The job changes and the figure becomes the Dark Knight's. |
| 21 | Header level of an unplayed Dark Knight | **Bug (cosmetic).** The Status header shows "Lv. -- Next -- JP --" because the job's stored level is 0 (only the job screen cell is forced to 1). Fix idea: set the level to 1 when Dark Knight / Onion Knight unlocks, as the game does for other jobs. That changes save data, so it waits for Regabond's OK. |
| 21 | Job Tree from page two | **Pass.** No crash. Closing it returns to page one. |
| 21 | Cursor after a page-two job change | **Minor.** Reopening the list puts the cursor on page one (Black Mage), not on the current job. |
| 20 | Dark Knight spells | **Pass (list).** Blind 20, Silence 40, Sleep 70, Break 120, Dispel 120, Zombie 60 after its five. Learning and using them is untested (Jeanne has 0 Dark Knight JP). |
| 22 | Prestige listing | **Pass.** Jeanne (Black Mage 8, Thief 5) gets Sacred Blade. No other pair is met, so no other prestige job is listed. The name and description show. Learn Abilities lists its own skillset: Death, Steal Heart, Disbelief, Hesitation, Poison. |
| 22 | Prestige change and look | **Pass after the fix.** Thief figure in the cell, the header, the party grid, the formation screen and on the map. Her own face. The command shows as "Sacred Rites" with the Thief's job card. |
| 22 | Prestige in battle | **Pass (start).** The battle loads. Her panel says Sacred Blade Lv. 5 and her menu lists Sacred Rites. Choosing it says no usable abilities (none learned yet, as expected). |
| 22 | Minor | After the unit's job changed, a page-two cell figure can show the unit's current look (Sacred Blade's cell showed the Dark Knight figure). |
| E14 | HD looks | Not exercised (needs a human random battle in chapters 3–4). |

### Follow-up fixes (builds 7480824 .. 4821c55, verified in game the same afternoon)

| Issue | Fix | Result |
|---|---|---|
| Unplayed Dark Knight header "Lv. -- Next -- JP --" | The game packs job levels from total JP for job indices 0..19 only, so 20 / 21 stay 0. When the job list opens, an unlocked Dark Knight / Onion Knight at level 0 gets level 1, in both the party record and the save record (the party record is refilled from it). Tests\nohiddenlevel.txt turns it off. | **Pass.** Header: "Dark Knight Lv. 1, Next 6, JP 0". |
| Cursor on page one after a page-two job change | When the unit's job is on page two, the list opens there with the cursor on that job. | **Pass.** Moving from there still works. One intermediate build hid the figures from the tenth cell on (page reset flag); fixed in 438dcbb. |
| Prestige cell showing the unit's current look | For a job outside the generic range, the cell (0x3689B3) asked the shape function for the unit's own job byte, not the cell's. A prestige cell now takes the game's generic-cell path with its parent job. | **Pass.** With Jeanne as a Dark Knight, the Sacred Blade cell shows the Thief figure. |
