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
