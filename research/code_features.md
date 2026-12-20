# Code features: recruit starting JP and Fallen units (research, 2026-12-20)

**Sources:**
- The FFT Multiplayer mod's source (0.5.1, **MIT-0**, no no-AI notice; checked before reading): `FallenRules.cs`,
  `Native/FallenHooks.cs`, `HOW-IT-WORKS.md`, `Battle/Counters.cs`.
- MIT-0 allows copying with no attribution. We'd still credit it, as Config.cs already does.
- Addresses below are for the current Steam build (offsets from the exe base, as that mod logs them). We'd find them
  with signature scans, like that mod does, so a game patch doesn't break silently.

## 1. Fallen units (permanent / revive after battle / legacy)

**How the game does it** (from the Multiplayer mod's notes):
- A KO sets the unit's death counter (+0x07) to 3.
- Each time the KO'd unit's CT fills, `TurnCheck` takes one off instead of giving a turn.
- At 0, `TurnCheck` puts Crystal or Chest into the unit's result record (kind 8) and returns 1.
- At battle end, the roster update (`0x2C60E4`) frees the record of a crystal or chest unit, and of a unit off the
  field with presence `0x80`/`0xFF`. It writes everyone else back at full HP.

**Ready-made: "Revive after battle"**
- The Multiplayer mod already ships this rule. It's one hook on `TurnCheck`:
  - call the original;
  - if it just transformed a fallen *party member* (player team, roster record < 0x32, not Ramza), remove the crystal
    or chest from the result, set slot 0xFF and presence 0 ("off the field, kept"), and return "no turn";
  - fade the body out.
- The unit comes back after the battle.
- Ramza, guests and enemies are left alone.
- The rule logic is pure functions (`FallenRules`), so it's testable without the game.
- It turns itself off when Ivalice ReMixed is enabled, because ReMixed has its own setting.

**Options we could offer:**

| Choice | What happens | Effort |
|---|---|---|
| Permanent (vanilla) | Crystal or chest at 0; the unit is gone | none |
| Revive after battle | As above: leaves the field at 0 and comes back after the battle | **small**: port `FallenRules` + `FallenHooks` (about 300 lines MIT-0), 3 signature scans, 1 hook |
| Legacy (e.g. crystal still drops, unit returns with a penalty such as lower Brave or level) | Same hook, plus a roster edit after the battle | **medium**: also needs the roster record layout (Brave, level, job levels) and a battle-end hook. The Multiplayer mod reads those, so the offsets exist. |

**Conflict:** if Regabond also runs the Multiplayer mod, both would hook `TurnCheck`.
- Reloaded chains hooks, so both run.
- But two "leave the field" rules on the same unit would double-handle it.
- Simplest fix: turn ours off when `fftivc.online.multiplayer` is enabled, the same check it uses for ReMixed.

## 2. Recruit starting JP

**Facts:**
- A Warriors' Guild hire writes the fee (`AddGil`) and the new roster record in one frame, at `0x2EF5A8`.
- The record has job levels and JP for each job (in battle units: job levels +0xE4..+0xEF, JP and total JP
  +0xF0..+0x14B). The roster record layout is close to that, and the Multiplayer mod reads it in `game.Roster()`.
- The game's own 100–199 JP-per-job roll happens inside the record builder. I haven't located that function yet. It
  would need disassembly, not just reading the mod.

**Two ways:**

| Way | How | Effort / risk |
|---|---|---|
| A. Fix up after the hire (recommended) | Each frame while at the Guild (the Multiplayer mod's `GuildVisit` states), watch the roster. When a new record appears, overwrite its per-job JP with Regabond's rule (e.g. 0, or a fixed amount in the starting job). | **small–medium**. No hook on game code, only a memory write to the roster. Same idea for story recruits after battle (the "New Party Member" screen). |
| B. Hook the builder | Find the function that rolls 100–199, and replace the roll. | **medium–high**. Needs disassembly to find it, and it covers every source of new units in one place. |

## What Regabond needs to decide

1. **Fallen units:** which choices to offer (Permanent / Revive after battle / Legacy), and for Legacy, what the
   penalty is.
2. **Recruit JP:** what new recruits should start with: 0 JP, vanilla 100–199, or something else (e.g. a flat 150 in
   their starting job only). Also whether story recruits count, or only Guild hires.
3. Whether we take on our first code hooks on game functions at all. Today's DLL only copies files. Hooks are where
   crash risk comes from, as the Knightslayer crash hunt showed.
