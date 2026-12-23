# Test saves and crash dumps (2026-12-23, Regabond approved both)

## Saves
- The game keeps ALL save slots in one file: %USERPROFILE%\OneDrive\Documents\My Games\FINAL FANTASY TACTICS - The
  Ivalice Chronicles\Steam\76561197972325582\autoenhanced.png (enhanced.png is older, from March), plus system.png
  (settings). Steam Cloud syncs the folder (steam_autocloud.vdf), and OneDrive does too. So "test slots" can't be
  separate files, and slots inside the container aren't edited (format not decoded).
- Full backup, verified by SHA-256: E:\Dev\FFT\save-backups\20261223-032149 (all four files).
- tools/save_swap.ps1: `store <name>` copies the current saves into E:\Dev\FFT\test-saves\<name>; `use <name>` puts
  your files in test-saves\_yours (once) and the test state in place; `restore` puts yours back; `status`. Refuses
  while the game or Reloaded-II runs; hash-checks every copy; never touches system.png.
- Steam Cloud: if Steam reports a conflict after a swap or restore, keep the files on this PC (Local).
- Stored states: baseline (Regabond's saves as of 2026-12-23 03:21). Wanted (make in game, then `store`): guild-gil,
  ramza-knight-fs, geomancer-natures-wrath, battle-autosave.

## Crash dumps
- E:\Dev\FFT\dumps\enable-crash-dumps.reg sets HKLM\...\Windows Error Reporting\LocalDumps\FFT_enhanced.exe
  (DumpFolder E:\Dev\FFT\dumps, DumpType 2 = full, DumpCount 5). Writing HKLM needs admin, which this session
  doesn't have: Regabond double-clicks the file once (UAC prompt). Undo: disable-crash-dumps.reg (deletes the key).
