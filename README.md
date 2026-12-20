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

The mod ships a small DLL (`src/RegabondMod`) that reads its settings at game start and registers the chosen
folders under `FFT.Regabonds.Rebalance/Options/` with the FFTIVC mod loader (`IFFTOModPackManager.RegisterModDirectory`).
The loader merges them like the mod's own `FFTIVC` folder. Defaults reproduce the mod as designed.

| Setting | Choices | Folder |
|---|---|---|
| Status durations | Regabond (default) / Vanilla | `Options/StatusDurations/Regabond` (Vanilla registers nothing) |
| Spell power | Times1_3 (default) / Times1_0 | `Options/SpellPower/x1.3` or `x1.0` |

Adding an option: put the changed table(s) in a new `Options/<Setting>/<Choice>/FFTIVC/...` folder, add a property to
`Config.cs` and register the folder in `Mod.cs`. Build with `dotnet build src/RegabondMod -c Release` (outputs into the mod folder).
