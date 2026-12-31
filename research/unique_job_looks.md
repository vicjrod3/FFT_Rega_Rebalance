# Story characters showing their current job's body (research, 2026-12-31; nothing built)

Regabond's question: can Ramza or other story characters keep their heads but wear the body of the job they're set to?

## How the game builds a unit's picture (TIC: ASpriteFrameIsPiecesOfOneSheetPage, HdSheetAndClassicPaletteLoading)
- **One sheet per sprite number.** A frame is up to 8 rectangles cut from **one** sheet page and drawn with **one**
  16-colour palette row. A frame can't mix pieces from two sheets, so a head from Ramza's sheet and a body from the
  Knight's can't be combined while the game runs.
- **Shared frame layout.** All type-1 sheets (standard body) share one frame file, and all type-2 (robed) sheets
  another. The same frame number cuts the same rectangles on every sheet of that type, which lines sheets up pose for
  pose.
- **Heads aren't separate pieces in most poses.** The full-body poses (top rows: walking, standing, kneeling) are one
  piece with the head drawn in. Only the attack frames (four pieces: arm, head, torso+legs, arm) and a column of
  spare heads on the right edge use a separate head piece.
- **Palette.** Head and body share the sheet's 16 colours. A story character's skin and hair colours and a generic
  job's armour colours have to fit one 16-colour row together.

## Options
**(a) Automatic compositing when the mod is built.** For each pose, cut the story character's head out of its sheet
(same rectangles, thanks to the shared frame layout) and paste it over the generic job sheet's head; then merge the
two palettes into 16 colours.
- Works cleanly for the separate head pieces.
- In the full-body poses the head has to be masked pixel by pixel. Head shapes, hair and hats overlap the shoulders
  differently on every sheet (e.g. Agrias's braid, Mustadio's goggles, Knight helmets, Monk/Thief hoods), so a fixed
  mask leaves visible seams.
- Merging palettes to 16 colours costs shades.
- **Verdict:** possible as a tool, but every result needs a person to check and touch it up. Not reliable enough to
  run blind.

**(b) Hand-made combo sheets** for chosen pairs, plus a hook that picks the sprite by unit and job. That's the same
system as the prestige sprites (B4).
- I don't know of a complete set of this kind; a web search (2026-12-31) found none, but I haven't
  searched the FFHacktics repository itself, which blocks automated reading. Regabond may find one there.
- Classic sheets convert to HD with Scale2x, like the Paladin.

## Costs either way
- **Combos:** one sheet pair per character × job × gender.
  - Ramza alone: about 20 jobs, plus Dark Knight and Onion Knight, times his chapter looks. Chapter 1 and the later
    chapters have different sheets, so 20–80 sheets.
  - All playable story characters would be hundreds.
- **Sprite numbers:** each combo needs its own. The list ends at 169 and is full (SpriteTablesEndAtSprite169). Growing
  it means changing about 10 tables and bounds. That's the same work B4 needs for the prestige jobs, just larger.
  The other way is to swap one character's table rows at runtime when its job changes, which needs one number per
  character, not per combo. That's worth designing in B4.
- **Battle limit:** about 10 distinct looks per battle (EntryUnitsShareADistinctLookBudget). A story character in a
  generic job is still one look, so this doesn't get worse.
- **HD vs classic:** HD needs the sheet pair plus the palette in a classic file. Classic mode needs the classic file
  itself. Both come from the same converted art.
- **Portraits:** the unit keeps its own face, which is what we want here, so there's no portrait work.

## Recommendation
- Finish the prestige jobs (B2–B6) first; B4 builds the sprite-picking system this needs.
- Then **Ramza only**, with hand-made or community sheets (b). Use the runtime row swap so it costs one sprite number
  per character, not one per combo. Credit authors.
- Other story characters: not worth the art cost, since most keep their unique jobs. Revisit only if a ready-made set
  turns up.
