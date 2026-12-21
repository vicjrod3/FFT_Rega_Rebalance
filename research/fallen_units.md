# Fallen units: Regabond's design (research, 2026-12-21)

**Regabond's design:**
- the crystal lasts 4 turns;
- equipment is never lost (back to inventory, or the Poachers' Den);
- the crystal grants a couple of the dead unit's skills plus bulk JP (most of the JP it earned);
- dead named characters later reappear as recruits, with no equipment, scaled to the party.

**Sources:**
- my own disassembly (capstone);
- the FFT Multiplayer mod (MIT-0): `FallenRules.cs`, `Native/FallenHooks.cs`, HOW-IT-WORKS.

## What each piece needs

| Piece | How | Effort | Risk | Status |
|---|---|---|---|---|
| **4-turn crystal** | One byte: KO sets the death counter with `mov byte [rcx+7], 3` at 0x278D04. Units flagged at +5/+6 get 0xFF (no countdown). | tiny | very low | **built** (CrystalTimer.cs, under Battle code changes) |
| **Gear back to inventory** | When TurnCheck turns a *party* unit into a crystal or chest, call the game's AddItem (0x2847F8) for each equipped item. Equipment is in the battle unit at +0x1A..+0x26 (u16 item ids: head, body, accessory, right hand/shield, left hand/shield). Then clear the slots so the roster update can't double-count. | small–medium | low–medium: the slot offsets need a check in game (the weapon routine confirms +0x1E..+0x26) | next |
| Poachers' Den fallback | Not needed if AddItem works. The Den is a separate list, harder to reach. | — | — | skip |
| **Crystal: 2 skills + bulk JP** | Hook the crystal-choice routine 0x2722D8(picker, choice). For "inherit" (bit 1) it ORs a prepared ability buffer (0x11A6AC8: 19 jobs × 3 bytes of learned-ability bits) into the picker's learned bits (+0xA2). The hook keeps 2 of the buffer's bits (picked from the game's random draw), then adds JP to the picker's current job: e.g. 60% of the dead unit's total JP (battle unit JP/total JP at +0xF0..+0x14B), capped at 9,999 per job. | medium | medium: we need to find which unit the crystal came from (the buffer is built when the crystal is made; that builder is the place to note the dead unit's index) | after gear |
| **Uniques return as recruits** | Keep a copy of a dead unique's roster record (in a small Regabond save file next to the game's save). Later (random chance after each battle, say), write it back into a free roster slot: equipment cleared, level and JP set from the top-5 party average (the same rule as recruits). Showing it *in the Guild's list* would need the Guild menu code; adding it directly with a "returned" message is much simpler. | high | medium–high: roster writes, story flags of uniques (e.g. Agrias, Mustadio) and save sync | last |

## Order to build

1. 4-turn crystal (done).
2. Gear back to inventory.
3. Crystal skills + JP.
4. Recruit level/JP rule (already decided) and uniques returning, together: both need the roster-record writer.

**Conflicts:**
- The Multiplayer mod also hooks TurnCheck.
- Our hooks chain with it, but its "revive after battle" rule would make our gear step pointless for revived units. We
  only act on units that will really be lost (presence 0x80/0xFF).

## Built (2026-12-21, untested in game)

All under "Battle code changes" (FallenHooks.cs):
- **Gear:** when a fallen party member becomes a crystal or chest, its 7 equipment slots (+0x1A..+0x26) go back
  to the bag via AddItem (0x2847F8). Skipped: empty ids, stacks already at 99, and ids above 0x104 (WotL items:
  the base bag holds ids 1..0x104 only).
- **2 skills:** a hook after the crystal builder (0x271EFC) trims the rolled ability list (0x11A6AC8, 19 jobs x 3
  bytes) to 2, and clears the trimmed abilities from the two display bitmaps (0x11A6B0E, 0x11A6B61 + row x 0x40).
  The two kept are picked from the units' bytes, not the RNG. Only for crystals of fallen party members; enemy
  crystals stay vanilla (Regabond, 8:56 PM).
- **JP:** on "acquire abilities" from a fallen *party member's* crystal (unit index at 0x11A6B0A), 60% of each job's
  total JP (+0x11E) goes to the picker's same job through the game's AddJp (0x283664: caps 9,999, updates job level
  and unlocks). JP for locked jobs, and past the cap, goes to the picker's current job. There is no "generic" JP
  pool in the game; Regabond's Shared JP mod isn't read (no API), so the current job is the fallback.
- Regabond (4:31 PM): JP per matching job, overflow to "generic" JP; uniques return through the Guild list with a
  big price multiplier.
