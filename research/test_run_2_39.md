# Test run 2.39 (2026-12-28/29, Lenalian Plateau autosave, Jeanne as Performer)

Pass:
- Women see Performer (job 91) with the Dancer sprite; Dancer progress carries over (Lv/JP) on old saves.
- All songs/dances learnable; Encore Step (508) learnable and equippable.
- Mincing Minuet: radius 6, 10 damage per tick. Slow Dance: Slow/Stop/Sleep on 2 of 3 foes, CT -25.
- Witch Hunt: drains 12-13 MP per foe per tick.
- Battle Chant: all 5 allies +3 Brave or Faith (was 1 of 5 before X=100). Seraph Song HP +31.
- Finale: target's next attack is a sure critical (Agrias XA 7 -> 10, 70 damage).
- Song during a dance: song resolves on all targets, nothing from the dance leaks, the dance resumes on its next tick.
  Since 2.39.1 only when the unit's current job is Performer (91/92).
- Encore Step: allies within 2 healed 5% max HP after moving (needed the stop-tile flag hook, see below).
- Damage core: Fire 60 -> 37, sword 55 -> 34, flail 70 -> 60; forecasts match. Flail knockback roll ran.
  Geomancer innate cast tile Geomancy after a weapon hit. Brave/Faith stacks, Vigilance, Shirahadori, fog.

Fixed during the run:
- Performer showed "--" for women (carry-over hook; first version returned void -> all-Squire job list).
- Swift Feet 481 is Rampart's slot -> parked; Encore Step moved 510 -> 508 (510 never listed).
- Deleting text rows 481/510 crashed the modloader (Rampart edits 481) -> empty rows instead.
- Song during dance, 5 tries: the dance goes back only at the next dance tick (OnCharge 255 after the song landed)
  or at the next turn start; putting it back earlier made the song's later targets get the dance's formula.
- Encore Step never fired: the after-move step only runs when the stop-tile flags (0x271AC0) have bit 2, which the
  game sets only from the four after-move bits. MoveHooks now adds bit 2 when the movement ability is 508.

Known limits / open:
- Right after loading a save mid-turn, a song on that turn still ends the dance (the dance id isn't known yet).
- Turn list shows the song's name until the next dance tick; the "using another ability will cancel the
  performance" notice still shows. Encore Step heals without a number popup; Reset Move greys out after it.
- Finale forecast shows vanilla "CT = 100"; song forecasts show vanilla labels.
- GJP: learn rows don't refresh after a purchase until the screen is reopened.
- AbilityData JPCost edits didn't show in game (Encore Step 320 = vanilla A508).
- OptionFiles.Apply once failed: JobData.xml locked by the modloader.
- Untested: Last Waltz, Magick Melody, Nameless Song, Mage Masher/rods/axe, Protect/Shell, Guild recruits.
