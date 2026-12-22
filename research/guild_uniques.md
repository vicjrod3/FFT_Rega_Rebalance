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


## Found (2026-12-21, read-only disassembly)

- **Candidate list:** 0x2EFBE0 rolls 15 candidates into 0x8E6CB0 (0x234 bytes each). It runs once per list (flag at
  0x2FEC54A); for each candidate it calls the record roller 0x275310 (gender 0/1, at most 8 of each), then
  0x28B7D0 (record, index), which builds the candidate's menu unit (0x37415A0 + index × 0x280, pointer in 0x1800F50).
  The Guild menu rebuilds those menu units from the records each time the list opens (0x2EF3FC).
- **Vanilla recruits:** level 1, EXP 0 (record +0x1D / +0x1C), Brave and Faith 40–70, rolled raw stats, job Squire
  (0x4A), every job's JP 100–199 (current at +0x80, total at +0xAE, one word per job), job levels 1, no abilities.
- **Hire:** 0x2EF5A8 charges `0x2EEC2C(index)` = 1,000 + the prices of the candidate's five equipped items
  (AddGil 0x284684), then copies the 0x234-byte candidate record into the roster slot (0x11A7D10 + slot × 0x258).
  That price routine has only the two hire callers: the price the menu shows comes from somewhere else.
- **Record layout** (roster and candidate): +0 character id (0x80 male, 0x81 female, 0x82 monster generic), +1 roster
  slot (0xFF = empty), +2 job, +4 gender flags, +0x0E equipment (7 words), +0x1C EXP, +0x1D level, +0x1E Brave,
  +0x1F Faith, +0x20 raw HP / MP / Speed / PA / MA (3 bytes each), +0x32 learned abilities, +0x74 job levels,
  +0x80 JP, +0xAE total JP.
- **Level-up rule:** 0x278C1C grows each raw stat by raw / (growth + level); the growth values sit on a unit at +0x8A.

## Built in 2.7.0 (first part)

- **Recruits scale (GuildHooks):** after the candidate roll, each fresh candidate goes to the top-5 average level,
  its stats grown level by level with the game's rule, and +20 Squire JP per level gained (unspent). The menu unit is
  rebuilt with the game's routine.
- **Fee:** unchanged. The menu draws its price elsewhere, so a raised fee wouldn't match what the player sees. It
  waits for the same UI research as live description numbers.

## Plan for returning uniques (not built)

1. **Remember:** in FallenHooks.TurnCheck (where the gear goes back), when the fallen unit's roster record has a
   unique character id (not 0x80–0x82), copy the 0x258-byte record into `Regabond\fallen-<save slot>.json` next to the
   mod's config, with the date.
2. **Offer:** in GuildHooks.OnBuild, with a chance per new list (deterministic: hash of the roster), overwrite one
   candidate record with a remembered unique: keep id, job, gender, Brave/Faith and raw stats at level 1 growth,
   clear gear (+0x0E), abilities (+0x32..+0x73) and JP, then raise it like any recruit and rebuild its menu unit.
3. **Price ×3:** needs the menu's own price display found first (see Fee above), or the player would be charged more
   than shown. Until then: no price change.
4. **Story safety:** only uniques whose story is done (a list of character ids with the story flag that ends their
   part), and never one already in the loaded roster.

## Open risks
- The save slot isn't known to the mod yet (needed so another save's dead don't appear).
- Unique ids and story flags still need listing (Mustadio, Agrias, Rapha, Marach, Cloud, Beowulf, Reis, Meliadoul,
  Orlandeau, Worker 8, Construct 8, Balthier, Luso).
- The menu price for uniques (×3) depends on finding the price display.

## 2.9.0 (2026-12-21)
- **Price display search (read-only):** the fee routine 0x2EEC2C (1,000 + the five equipped items' prices, item
  price at item data +8 via 0x2B8C44) has no other caller, and no other function pairs the 1,000 constant with a
  five-item price sum. The new UI must draw the price its own way, so 2.9.0 dumps the Guild screen's number texts
  once (UiTextProbe.RequestDump, triggered by the Guild's menu-unit builder 0x28B7D0, whose only callers are the
  Guild's). Next: rewrite that text piece and the fee together.
- **Remembered:** FallenHooks.RememberUnique appends a fallen story character's roster record to
  Fallen/uniques.jsonl in the mod folder. Nothing reads it yet.

## Story-safety list (2026-12-22, draft for Regabond)

Character ids are from the Mod Studio's SpriteSetNames.txt (sprite id = record +0 character id for story units;
unverified for every one). One unit can have several ids by chapter.

| Unit | Ids | Return? | Why |
|---|---|---|---|
| Ramza | 1-3 | Never | His death is a game over. |
| Delita, Ovelia, Alma, Gaffgarion (guest) | 4-6, 12, 20/44/48, 17/23 | Never | Guests or story-only units. |
| Mustadio | 22, 34 | After Chapter 3 | Goug and Bart scenes need him alive. |
| Agrias | 30, 52 | After joining (Ch2 end) | No later story scene needs her that I know of; WotL birthday side event to check. |
| Rapha, Marach | 25/41, 18/26 | After Chapter 4 Riovanes and Nelveska | Their family story runs into Chapter 4. |
| Orlandeau, Meliadoul | 13, 42/47 | Yes | Join late; no later scene known. Meliadoul's join battle to check. |
| Beowulf, Reis | 31, 15/72 | After the side quest ends | Reis's dragon form and the quest flags. |
| Cloud | 50 | Yes, after his side quest | His join chain; check for later flags. |
| Worker 8, Byblos, Luso, Balthier | to find | Probably yes | Side joins; ids not in the sprite list. |

The question for Regabond: safe version first (A), or both?
- **A. Safest (proposal):** a returning unique comes back as a fresh copy that the game treats as a generic, with
  the unique's job and sprite but a generic character id. No story flags can fire. It needs proof that a unique job
  and sprite work on a generic id; Onion Knight and Dark Knight show unique-type jobs can be generic.
- **B. True return:** keep the character id, only for the "Yes" rows after their story point (checked against story
  progress). This keeps names and quotes, but needs each story flag found.

Blocked on that choice before building. The candidate swap and the ×3 price at the hire are ready to build once it's made.

## Built (2.9.15): option A
Regabond chose the generic copy. UniqueReturn.cs: 1 in 3 fresh Guild lists swaps one same-gender candidate for a
remembered fallen unique that isn't alive in the roster and wasn't hired back before (Fallen/returned.txt). It stays
a generic id, takes the closest generic job (story job -> generic map in UniqueReturn.JobFor; unmapped jobs aren't
offered), the unique's Brave and Faith, no gear, no learned abilities (job levels for the job are earned), and costs 3x.
The unique's sprite and name don't come along: for story units the sprite follows the character id.
