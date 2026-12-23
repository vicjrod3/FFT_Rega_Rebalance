# What the mod changes on screen for gJP and the Guild fee (2.12.4)

Every gJP piece is a **copy of one of the game's own on-screen pieces** (same font, size, colour and style). The mod
only gives the copy a position and its text. Original pieces are never rewritten, except the two noted below.

## 1. Status header (recruit page in the Guild, party Status page, Jobs screen)
All three screens use the same header block (UnitInfoLeft). The row "Knight  Lv. 8  Next --  |JP 668" is built from:
the green bar (JobJp / NineGrid00), the label "JP" (TextBoardJp's Title), the number (TextJobJp), and the dark strip
behind the row (a NineGrid00 background).

The gJP row is a copy of those four pieces, 34 px lower:

| Piece | Copy of | Position | Text |
|---|---|---|---|
| Green bar | the JP row's bar | 67 px left of the original bar, so it sits in front of "gJP" (it was behind the P in 2.12.2) | - |
| Label | the "JP" label | at the JP label's x (2.12.1-2.12.2 moved it 42 px left; that was wrong and is undone) | "gJP" |
| Number | the JP number | JP number's x, plus 15 px for the extra letter in "gJP", plus 17 px per digit beyond the JP number's digit count | the pool |
| Dark strip | the row's background strip | one row down; **widened by the same 15 px + 17 px per extra digit**, so it can stick out to the right past the JP strip | - |

## 2. Job card popup (Jobs screen > pick a job, the "|JP 122  |gJP166" card)
This is the layout Regabond said looks right. Copies of: the JP row's label (placed under "To Next Level"), the card's
green bar (NineGrid04), and the "To Next Level" number (NumLvUp/TextNum, right-aligned).
- 2.12.4: the game's own "To Next Level" number is **moved 17 px right** (one digit), and the gJP number moves with it,
  so a 4-digit gJP fits. It can overlap the job art a little. This is one of the two originals the mod moves.

## 3. Recruit grid (Guild list, one card per recruit)
Two copies of the card's level text (TextLv), 30 px below it, drawn at 7/8 size:
- the fee line ("5,250 Gil"), left-aligned where the card's text starts;
- the gJP line ("1,540 gJP"), right-aligned with its right edge 265 px from where the card's text starts (300 before
  2.12.2), so it stays inside the card.

## 4. Hire confirmation fee
Since 2.12.3 there's no text change: the game builds the box from a fixed 1500 in its window setup code
(ComfirmWindowEmploy, routine 0x29E86C). The mod puts the selected recruit's fee into that constant before the box is
built. Regabond's 1-2 s delay was on 2.12.2, which still rewrote the text after the box drew; 2.12.3 has not been tested
yet. If the window isn't built at that moment, the old text fix runs as a fallback, and the log says which one ran.

## 2.12.5 additions
- Recruit grid: a copy of the game's gil coin (the image beside the Guild's gil total, found by its value) goes first
  on the fee line, then the amount (no "gil"). If the coin isn't in the grid's own UI, the line keeps "gil" (logged).
  gJP line: a grey "gJP" label (copy of the card's level text, coloured with the banner labels' grey, found by
  comparing the banner's "Next" label with its white JP number), then the amount, right edge unchanged.
- Units > Status > Equipment job box ("Geomancer Lv. 5 Next 479 |JP371"): copies of that JP's own bar, "JP" label and
  number, inside the same board, placed after the JP number (digits x 19 px + 16 px gap), label "gJP", number = pool.
