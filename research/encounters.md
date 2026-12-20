# Enemy levels in story and random battles (research, 2026-12-20)

## Where the levels live

| Source | Covers | Usable for a level option? |
|---|---|---|
| `nxd/overrideentrydata` | 516 unit rows in 95 encounters (83–500), which TIC itself patches | **No.** Every mod I surveyed (Harder Story Battles, Difficulty Enhanced, Enhanced Encounters Ch4, Ivalice ReMixed) keeps exactly those 516 rows, so the table can only change units that already have a row. |
| `fftpack/battle_entd1-4_ent.bin` | Encounters 0–511, 16 units × 40 bytes each | **Yes.** Ivalice ReMixed and Antidote replace these files whole. |
| `fftpack/event_btlevt_bin_entrydata_add_ent.bin` | WotL's added battles, 512–588 | **Yes**, same format. So WotL battles *can* be changed. |

**Unit fields used:**
- byte 0: sprite set (0 = empty slot);
- byte 2: name (0xFE/0xFF = generic);
- byte 3: level (1–99 fixed, 100+N = party level + N, 254 = party level);
- byte 24: flags, where team bits `0x30` = `0x10` mean an enemy.

**Encounter ids** (FFTPatcher's ENTD names, via the Mod Studio's `data/EncounterNames.txt`):
- 1–252: random battles and Deep Dungeon floors;
- 253–499: story and side battles;
- 500–511: test entries;
- 512–588: WotL battles, including the Rendezvous missions (550–566).

## What vanilla does

**Random battles:**
- 2,547 enemy units are at "party level" (254).
- About 500 are at party +1 to +30, mostly the Deep Dungeon and later maps.

**Story enemies are mostly fixed levels:**
- 711 generic units are fixed and 332 follow the party.
- Named units: 176 fixed and 121 following the party.
- Examples: Lenalian Plateau 5–8, Zeirchele Falls 8–11, Fort Besselat Sluice 35–39.
- So a "party + N" setting alone would miss most story fights.

## What I built (2.4.5 candidate, all defaults off)

There are three Configure Mod options under "Encounters":
- **Story enemy level:** Vanilla / Plus2 / Plus4 / Plus6. Every enemy unit in encounters 253+ (WotL's included) gains
  N levels.
  - A fixed level gets +N (max 99).
  - 254 becomes party + N.
  - Party + K becomes party + K + N.
- **Random battle enemy level:** the same choices, for encounters 1–252.
- **Boss level bonus:** Plus0 / Plus3 / Plus6, extra levels for named enemies.

**Safety:**
- Only units with the enemy team bits change. Guests (Delita, Ovelia, Agrias and so on) and your own units never change.
- Gear and abilities are untouched. Generic gear is already "254 = level-appropriate" in vanilla.
- With every option at its default, the files are deleted, which gives the exact vanilla behaviour. Tested: zero files
  change at defaults, the round trip is byte-identical, and only level bytes differ.
- The mod ships vanilla copies of the five ENTD files under `Options/Encounters/Vanilla`, taken from the game's own
  unpack. The DLL writes the edited copies at start-up.

## Risks and open questions (need an in-game test)

1. **Conflicts:**
   - Any mod that replaces the same ENTD files (Ivalice ReMixed, Antidote) conflicts with these options, whichever loads
     last.
   - Regabond's current list has no such mod.
   - With the options at Vanilla, Regabond ships no ENTD files at all.
2. **Level 254:** I assumed it means "party level" and that 100 + N is "party level + N" (FFTPatcher's convention).
   One random battle at Plus2 will confirm it.
3. **Event-only units:** a few named enemy units appear only in cutscenes. Raising their level should be harmless.
4. **Loader:** I'm assuming the loader picks up fftpack files the DLL writes at start-up. It does so for nxd and
   tables, and Ivalice ReMixed ships fftpack files the same way.
