# Regabond's Rebalance (FFT: The Ivalice Chronicles)

A rebalance / total-conversion mod for **FINAL FANTASY TACTICS - The Ivalice Chronicles** (Steam, Enhanced),
built on Reloaded-II and Nenkai's FFTIVC mod loader, on top of **WotL Restoration**.

Goals: fights that last 2-3x longer with small numbers, magic that hits hard but is limited by MP, buffs that
wear off and need re-applying, and many viable gear combinations rather than one optimal build.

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
| Text | Regabond (default) / Vanilla | `Options/Text/Regabond/.../*.en.nxd` (Vanilla removes them) |

Adding an option:
- **Whole-file swap:** put the alternative file(s) under `Options/<Setting>/<Choice>/FFTIVC/...`.
- **Table option:** edit rows of the table's copy in `Options/Base/FFTIVC/tables/enhanced/` through `PatchTable` in
  `OptionFiles.cs`. Several options can share one table, and with all of them at their defaults the base file is copied
  unchanged.
- **Important:** when you edit a table that has a base copy, edit `Options/Base/...` and copy it to `FFTIVC/...`.
  Otherwise the DLL puts the old one back.

Then add a property to `Config.cs`, and build with `dotnet build src/RegabondMod -c Release`, which outputs into the
mod folder.
