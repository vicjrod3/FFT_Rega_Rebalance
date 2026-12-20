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
