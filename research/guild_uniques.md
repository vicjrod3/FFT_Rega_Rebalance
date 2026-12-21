# Dead unique characters returning through the Warriors' Guild (research, 2026-12-21)

**Regabond (4:31 PM):**
- dead uniques show up in the Guild's recruit list, so a player can leave them out;
- their price has a significant multiplier (coordinator suggests ×3);
- level and JP follow the top-5 party average;
- no gear, no pre-learned skills.

## What's known
- The Guild is a menu state machine, GuildFrame (0x2EEE30), which branches on the menu state at 0x1848BB0.
- A hire writes the fee (AddGil 0x284684) and the new roster record in the same frame (site 0x2EF5A8).
- The menu units live at 0x1800F50 (pointers), with the current unit index at 0x1811428.
- Roster: 0x11A7D10, 54 records of 0x258 bytes. Story uniques have their own character ids (byte +0 of the record).
- A unit's record is freed at battle end when it's a crystal or chest (0x2C60E4).

## Plan
1. **Remember the dead:** at the gear-return hook (FallenHooks.TurnCheck), when the fallen unit is a unique
   (character id outside the generic range), copy its roster record into a small Regabond file next to the save:
   `RegabondFallen.json`, keyed by save slot.
2. **Offer them in the Guild:** find the builder for the Guild's candidate list (the records it shows before a
   hire). With some chance per visit, swap one candidate for a remembered unique:
   - level from the top-5 party average;
   - per-job JP scaled the same way;
   - gear and learned abilities cleared.
3. **Price:** at the hire's AddGil, multiply the fee by 3 when the hired record is a returning unique.
4. **Recruit scaling** (already decided): the same builder and hire site handle cost, EXP and JP for every recruit.
   That's why the two are built together.

## Risks
- **Story flags:** some uniques are tied to events: Mustadio's and Agrias's story scenes, Rapha/Marach, Cloud,
  Beowulf/Reis.
  - A returning copy must not re-trigger or break those.
  - The safest version only returns uniques whose story is finished, or treats the return as a fresh unit with the
    unique's job and sprite. It needs a list of character ids and their flags.
- **Unknown builder:** I haven't found the candidate list yet. It needs more disassembly, or one in-game look at
  memory while the Guild is open.
- **Saves:** the remembered record lives outside the game's save. Loading an older save could offer someone who
  isn't dead in that save. Keying by save slot and checking the roster before offering avoids that.
- **Multiplayer:** the Guild runs on the host, and the swap must be deterministic. No random draw: use a hash of the
  day/visit.

**Effort:** high. It's the last Fallen-units piece, after the help-text work.
