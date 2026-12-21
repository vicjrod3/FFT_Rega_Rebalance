# Planning help in the UI: base damage and matchups (research, 2026-12-21)

## 1. A base-damage number on spells and weapons

**Goal:** a number for planning ahead, not the unit-vs-unit preview.

**Can description text change at runtime?**
- The help text comes from the nxd tables (ability.en, item.en), loaded when the game starts. Regabond can rewrite
  those files at start (it already does for options), but not per unit.
- Per-unit numbers ("this Black Mage's Fire: 64") need a hook on the code that fetches the help string. That's
  findable: it reads from the nxd string table by ability id. The hook would format a string from the selected
  unit's stats.
- Effort: medium–high. Risk: medium, because text-drawing code runs every frame and a wrong pointer crashes.

**Recommendation: two steps.**
- **Now: static typical numbers.** `tools/level_comparison.py` already models typical units at each level, so the
  description generator can add "≈ 40 at Lv20, ≈ 75 at Lv40" from a typical caster or wielder. Short enough for the
  box (the scaling line is under 200 characters today).
- **Later, optional: the runtime hook.** The same line then shows the selected unit's real number.

## 2. Matchup highlighting

**Goal:** when a friendly unit is selected, mark the enemies it's strong or weak against, and the ones strong
against it.

**What the game already shows:**
- the zodiac compatibility marker when targeting;
- elemental affinities on the status screen.

There's no per-tile marker we can reuse yet.

**Options:**

| Way | What | Effort |
|---|---|---|
| A | Tint enemy units (or their tiles) on selection: hook the tile-highlight / unit-colour code used during target selection (battle state 0x17 per the Multiplayer mod) | high: unknown rendering code, every frame |
| B | Put the matchup in text: on the target preview, add a word like "Weak: Fire" or "Strong vs you" to the hit/damage box | medium: needs the preview's text code |
| C | Static: monster descriptions list weaknesses and strengths ("Weak: Fire, Holy") | small: table text, like the description pass |

**Recommendation:**
- Start with **C**: cheap and helps planning now.
- Look at **B** once the help-text hook from section 1 exists: same kind of code, same risk.
- **A** is last: a big unknown for a cosmetic gain.
