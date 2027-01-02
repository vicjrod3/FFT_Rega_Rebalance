# Regabond's Rebalance (FFT: The Ivalice Chronicles)

A rebalance / total-conversion mod for **FINAL FANTASY TACTICS - The Ivalice Chronicles** (Steam, Enhanced),
built on Reloaded-II and Nenkai's FFTIVC mod loader, on top of **WotL Restoration**.

Goals: fights that last 2-3x longer with small numbers, magic that hits hard but is limited by MP, buffs that
wear off and need re-applying, and many viable gear combinations rather than one optimal build.

## Versions

- **2.5.0** is the current build: the first battle-code hooks, the item review and the labeled descriptions.
- Each big feature batch raises the minor number: 2.6 story/encounter scaling, 2.7 recruits and fallen uniques,
  2.8 live description numbers. Fixes and tuning raise the patch number (2.5.1, 2.5.2, ...).
- **3.0.0** is the full release, after the final options pass and a complete play-through test.
- No GitHub release or pre-release until Regabond asks.

## What changed lately

The 2027-01-01 batch (missions and bonus goals in random battles, weather and seasons, Brave/Faith items and stacks,
hidden and prestige jobs, the Ribbon reward, treasure hunts with 3 chests, the Hold mission, the chest and Spare bonuses,
zodiac tile colours, the 9999 HP cap, snowy ground and prestige faces made from your own game files) is summed up in `FFT.Regabonds.Rebalance/Patch Notes - Other.docx` (its 2027-01-01 section) and in
[DESIGN.md](DESIGN.md). In game, the Tutorial lessons (Chronicle > Stratagems for Battle) explain them.

The 2027-01-02 batch (armor HP and MP as a share of the unit's own, job magick evasion, one more level for every job
unlock, starting gil 2,500 and victory gil x50%, new potion values, the monster review, armor perks, story-choice
rewards, and fixes for two crashes) is the section after it in the same file. Tutorial pages updated: Raising Maximum
HP / MP, Physical and Magick Evasion, Story Choices, An Introduction to Jobs, Healing Items.

For a test playthrough, [research/PLAYTHROUGH_WATCH.md](research/PLAYTHROUGH_WATCH.md) lists what to watch and the log lines that help.

## Test log

While `Logs/enable.txt` exists in the mod folder, each session writes `Logs/battle-YYYYMMDD-HHMM.txt`: one line per
weapon hit, proc roll, target-Brave or Talk chance, evasion bonus, crystal and returned gear (about 5 MB at most).
Delete `enable.txt` to turn it off.

## Repository layout

- `FFT.Regabonds.Rebalance/` - the Reloaded-II mod itself (copy this folder into `Reloaded-II/Mods`).
  Table XMLs in `FFTIVC/tables/enhanced/` hold only the fields that differ from vanilla, so other mods merge cleanly.
- `DESIGN.md` - design goals, decisions and the list of v2.4 changes.
- `MODPACK.md` - recommended companion mods and load order.
- `tools/` - helper scripts (`trim_tables.py`, `verify_trim.py`).

## Install

1. Install Reloaded-II and the FFTIVC mod loader.
2. Install WotL Restoration, then this mod, then the companions listed in `MODPACK.md`, in that order.
3. Once releases are published here, Reloaded-II can update the mod automatically (GitHub release source).
4. The snowy ground textures and the prestige jobs' face part lists are made from your own game files, not shipped: the
   mod makes them at your first world-map encounter or battle (about half a second, logged as `[Regabond] game files:
   made ...`) and uses them from the next launch. Until then snow falls on plain ground and prestige jobs show their
   parent job's face.

A download zip is built with `python tools/package.py` (DLL build + tracked mod files; no logs, settings or test switches).

## Options (Reloaded-II > right-click the mod > Configure Mod)

The mod ships a small DLL (`src/RegabondMod`). When you save settings on the Configure Mod page, it copies the files
for your choices from `FFT.Regabonds.Rebalance/Options/` into the mod's own `FFTIVC` folder (or removes them), so the
FFTIVC mod loader reads them like any other mod file. At game start it checks the files again (an update can reset
them) and logs `[Regabond] ... OK`. The `FFTIVC` folder ships with the defaults, so the mod works as designed without the DLL.

What each option changes, with the exact numbers, is in [OPTIONS.md](OPTIONS.md).

| Setting | Choices | Files |
|---|---|---|
| Status durations | Regabond (default) / Vanilla | `Options/StatusDurations/Regabond/.../StatusEffectData.xml` (Vanilla removes it) |
| HP scale | Times1_0 (default) / 1_3 / 1_5 / 2_0 | `SpawnData.xml`, patched from `Options/Base` |
| Combat pacing | Regabond (default) / Vanilla | `JobData.xml`, `ItemWeaponData.xml`, patched from `Options/Base` |
| Monster toughness | Regabond (default) / Vanilla | `JobData.xml`, `SpawnData.xml` patched; `Options/Monsters/Regabond/.../MonsterJobCommandData.xml` |
| Difficulty levels | Regabond (default) / Vanilla | `Options/Difficulty/Regabond/.../difficultylevel.nxd` (Vanilla removes it) |
| Spell power + Spell economy | Times1_3 / Times1_0, Regabond / Vanilla | `Options/Spells/<power>_<economy>/.../overrideabilityactiondata.nxd` |
| Ability JP costs | Regabond (default) / Vanilla | `AbilityData.xml`, patched from `Options/Base` |
| Generic job innates | On (default) / Off | `JobData.xml`, patched from `Options/Base` |
| WotL items in shops | Never (default) / LateGame / Always | `Options/WotLShops/<choice>/.../WotLItemData.xml` (Never removes it) |
| Squire Reequip | On (default) / Off | `JobData.xml`, patched from `Options/Base` |
| Mythril magic bonus | On (default) / Off | `ItemData.xml`, patched from `Options/Base` |
| Evasive Stance / Aim +20 JP cost | Regabond (default) / OtherMods | `AbilityData.xml`, patched from `Options/Base` |
| Text | Regabond (default) / Vanilla | `Options/Text/Regabond/.../*.en.nxd` and `Options/JobText/<innates>_<monsters>/.../job.en.nxd`, generated by `tools/gen_job_text.py` (Vanilla removes them) |

Adding an option:
- **Whole-file swap:** put the alternative file(s) under `Options/<Setting>/<Choice>/FFTIVC/...`.
- **Table option:** edit rows of the table's copy in `Options/Base/FFTIVC/tables/enhanced/` through `PatchTable` in
  `OptionFiles.cs`. Several options can share one table, and with all of them at their defaults the base file is copied
  unchanged.
- **Important:** when you edit a table that has a base copy, edit `Options/Base/...` and copy it to `FFTIVC/...`.
  Otherwise the DLL puts the old one back.

Then add a property to `Config.cs`, and build with `dotnet build src/RegabondMod -c Release`, which outputs into the
mod folder.

## Credits
- **Performer** by anshela (fftivc.jobs.performer): the Bard and Dancer merge into one Performer job, folded into Regabond's tables and text.
- **FFT: The Ivalice Chronicles — Reference** by skeewirt ([fft-tic-reference](https://github.com/skeewirt/fft-tic-reference), CC BY 4.0): the reverse-engineering notes behind the Geomancy bonus's caster-result path and its turn-start expiry (Battle_ApplyCasterResult, BTurn_OnTurnStartStatus, the ActionResult layout).
- **Prestige job sprites and portraits** from the FFHacktics sprite repository ([ffhacktics.com](https://ffhacktics.com)), used with credit to their creators ([art/CREDITS.md](art/CREDITS.md)):
  - Holy Knight (Paladin): sprites and palettes **Lijj**; male portrait **Lijj**, female portrait **Twinees**.
  - Divine Knight (Guardian): sprites **Kagebunji**; male portrait and palettes **Mav**; female portrait **Twinees**, female palettes **Kagebunji**.
  - Machinist (Gambler): male sprite **MiKeMiTchi, Mando**, portrait **MiKeMiTchi**; female sprite **R999**, portrait **Mav, Mando**.
  - Sacred Blade (Rogue): sprites **R999**; portraits and palettes **Lijj**.
  - Seer (Enchanter): sprites **R999**; portraits **Celdia, RavenOfRazgriz, Square-Enix**; palettes **Celdia, RavenOfRazgriz**.
