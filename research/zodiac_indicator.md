# N7: zodiac compatibility at a glance (research, 2026-12-30; nothing built)

Regabond: during a unit's turn, show how zodiac-compatible every other unit is with the active unit. Ideally an icon
next to each unit, or a coloured or shaped ring around its base.

Sources:
- skeewirt's fft-tic-reference (CC BY 4.0): Formula_Zodiac, Zodiac_PairClass, BattleUI_SetZodiacPercent,
  TileOverlay_*, TileMarks_ToOverlayIds, BattleTileMarkLooks, SceneUnit_CycleStatusIcon,
  SceneUnit_BuildStatusIconPieces, CharaRender_UnitFlash.
- The text-lookup routine 0x3DBD60 is not involved in any option below.

## How the game computes it
- **Sign:** the top nibble of the u16 at unit +8. 12 means no sign: the percent stays 100.
- **Class:** byte table 0x682F20 indexed by |sign a - sign b|. For distances 0..11 it is
  0, 0, 0, 1, 2, 0, 3, 0, 2, 1, 0, 0.
  - Opposite signs (class 3) become 5, or 1 when either unit is a monster (+6 bit 0x20).
- **Percent:** 0 = 100, 1 = 75, 2 = 125, 3 = 100, 5 = 150.
  - Class 4 (50%) can't happen: no distance gives it.
- **Gender:** TIC's rule ignores it. Opposite signs between two humans are always 150.
- **So there are only four levels:**
  - best 150 (opposite signs, both human);
  - good 125;
  - neutral 100;
  - bad 75 (includes the opposite-sign monster pair).
  - There is no "worst" in this version of the game, so a five-step scale would leave one colour unused.
- **Code:** Zodiac_PairClass (0x305264) does exactly this for the preview, so the mod can do the same math with no
  hook: a few byte reads per unit.

## What the game can draw that we could reuse

**Tile marks (the coloured panels)**
- Each tile has a 96-bit mark word, set with TileOverlay_SetMarkBit(overlay, kind, on, tile) (0x0D9C44).
- A changed flag makes TileOverlay_RefreshMarks redraw once. That is event-driven, not per frame.
- Looks seen live:
  - kind 2 blue (move range), 3 red, 4 yellow (target range);
  - 6 / 7 / 8 small blue / red / yellow squares, drawn inside another range colour as a mixed look;
  - 11 bright blue, 12 green, 14 faint white.
- **Catch:**
  - TileOverlay_Update clears kinds 2, 3, 4, 6, 7, 8, 9 and 10 on every battle state change.
  - Kinds 11 and 12 replace the earlier range looks on the same tile, so on a unit's tile they would hide the yellow
    target colour.
  - A tile in another map group never shows marks (TileOverlay_RefreshMarks only walks group 0).

**Overhead status icon**
- One icon slot per unit (scene unit +881, indexes 0..21) cycles every 16 frames through the unit's real statuses.
- Index 21 is the active unit's marker.
- Using it would fight the real status icons and needs a new icon in the sprite sheet.

**Unit flash**
- CharaRender_UnitFlash pulses a unit in an orange-ish highlight (kinds 1..3). That is two shades, not four, and it is
  used for selection.

**Forecast panel**
- The game already shows the pair's percent (node Textmatch) when an action is aimed at a unit.

## Options

| # | What the player sees | How | Effort | Risk |
|---|---|---|---|---|
| Z1 | A small coloured square on each unit's tile: blue = best, yellow = good, red = bad, none = neutral. It shows inside the move or target colour without hiding it. | At turn start and after each state-change clear, set kinds 6/7/8 on the other units' tiles (hook the clear step in TileOverlay_Update; one pass over 21 units). Cleared at turn end. | medium | low-medium: the square may sit under the sprite. Units on a non-group-0 tile show nothing. |
| Z2 | A full panel under each unit: green = best, bright blue = good, faint white = bad. | Kinds 12 / 11 / 14. The game doesn't clear them, so they're set at turn start and cleared at turn end. Removed while a target range is open so they don't hide its yellow. | medium | medium: the extra hide/show step while targeting. Panels look like range tiles. |
| Z3 | Z1 or Z2, but only while the player holds a key or has the tile cursor on the active unit | Same marks, shown on demand. | medium | low: no clutter. |
| Z4 | An icon above each unit (heart / circle / cross) | A new overhead icon kind in the status cycle plus a sprite-sheet addition. | high | high: fights the real status icons, art needed. |
| Z5 | The percent in the unit panel when the cursor is on a unit (already in the attack preview) | Add the pair percent to the hover panel. | medium | medium: UI node work |

**My pick:** Z1, with the colours above (Z3 if the squares turn out to be clutter). Per-frame cost: none.
- It runs on turn start and on the game's own state-change clear.
- No per-frame or per-tile hooks.
- Needs a test of how the small squares read under unit sprites.

## Questions for Regabond
1. Four levels (best / good / neutral / bad) are all this game has. Is that fine?
2. Z1 colours: blue best, yellow good, red bad? Or Z2's full panels?
3. Show for enemies too, or only allies? (The compatibility affects both: heals on allies, damage on enemies.)

## Built: Z1 (2026-12-30, untested) - src/RegabondMod/ZodiacMarks.cs
- Regabond approved Z1 for allies and enemies: blue = 150, yellow = 125, red = 75, nothing = neutral.
- Kinds 6 (small blue), 8 (small yellow) and 7 (small red) go on the other units' tiles.
- Refreshed at turn start (the Performer turn hook; skipped in AI practice runs) and right after the game's own
  ClearKind(8). No per-frame work.
- Only bits this code set are cleared. A bit the game had already set on that tile is left alone and never taken
  back.
- **Treasure Master (prawl):**
  - Its data file and log show that it lights treasure tiles by writing map-mesh face bytes (address lists per map in
    its treasure.json), not the tile-panel mark word.
  - So neither touches the other's data. A unit on a treasure tile shows both looks.
  - I read only its config, log, data file and description. I didn't open its code.
- **To check in the next test:**
  - the squares appear and read well under sprites;
  - they refresh on each turn;
  - no stale squares after a unit moves on its own turn (they refresh at the next turn start or state reset);
  - the look over move/target ranges.
- Off with Tests\nozodiacmarks.txt.

## Z2 built 2027-01-01 (Regabond: squares "hard to see", picked "Full coloured tiles")
- Whole-tile colours, the game's own marks: kind 11 bright blue = best (150%), 14 faint white = good (125%), 3 red =
  bad (75%); neutral nothing. Green (12) is left to the R14 mission tile.
- Kind 11 is tested after the target yellow (4) and would hide it, so a hook on TileOverlay_SetMarkBit (the call inside
  the clear routine) takes our bright blue off a tile when the yellow goes on it; it comes back at the next re-mark.
  That hook runs only when the game sets or clears marks (state changes, range draws), not per frame.
- The game clears 2-4 and 6-10 itself; 11, 12 and 14 are taken back by us at each refresh.
- To check in game: the three colours read well; red (3) vs the game's own red ranges; the yellow target range shows on a
  bright-blue unit's tile.
- Revised the same day (Regabond: "Green, Blue, White, Red is probably the better order of colors"): 12 green = best,
  11 bright blue = good, 14 faint white = neutral, 3 red = bad. Green and blue step aside for the target yellow. The R14
  hold tile moved to kind 10 (orange; the game clears it on state changes, so it is set again right after), then to kind 9 (a yellow-green outline, seen in game; it stays through the move range).

