# Item tier markers (proposal, 2026-12-22; nothing applied)

**Names picked by Regabond (2026-12-22): Common / Masterwork / Legendary.** Marker still pending the font test.

Regabond: mark Early / Standard / Legendary on items; suggest better names for the first two (Common for Early?);
maybe one letter or symbol at the start of the name.

## Facts
- Item names (item.en Name) run up to 19 characters (Zwill Straightblade); 17 names are 14, 16 are 15. The only
  symbol any name uses today is "+". A one-character prefix plus a space adds 2.
- Which glyphs the game font draws beyond letters, digits and common punctuation is unknown; it needs one in-game
  look (a test item renamed with a few candidates: ★ ◆ ◇ • † ✦ I II III).
- The descriptions have room for one more line ("Tier: Masterwork"), as the Scaling/Status lines already do.

## Names
| Tier | Suggestions (first = my pick) |
|---|---|
| Early | **Common**, Crude, Plain, Common |
| Standard | **Masterwork**, Tempered, Crafted, Quality |
| Legendary | Legendary (keep) |

## Markers
- A: letter prefix: "M Broadsword", "F Mythril Sword", "L Excalibur". Safe glyphs, but reads oddly.
- B: symbol prefix for the two ends only: Common "·", Masterwork no mark (the bulk), Legendary "★". Least clutter.
- C: a "Tier: X" line at the end of every description, no name change. Always safe.
- My pick: C for all three, plus B's "★" on Legendary names if the glyph renders.

## Still needed
- Regabond's pick of names and marker.
- The item list per tier: Legendary = items 261-315 (WotL). Early vs Standard isn't written down yet; I can draft it
  from price and shop availability (the first shop tier = Common) for Regabond to adjust.


## Font test result (Regabond, 2026-12-23)
Rendered in item descriptions: ★ ☆ • †. Black boxes: ◆ ◇ ♦ ✦ ※. The test line is removed from Potion (all four item.en copies).
Proposed: ★ before Legendary names, ☆ before Masterwork names, Common unmarked, plus a "Tier:" description line
(waiting on Regabond's choice). Names may use another font than descriptions, so mark one item per tier first and check in a shop.
Length: today's longest name is 19 characters (Zwill Straightblade); with a prefix it becomes 20, the only name over the
longest the game shows today. If 19 turns out to be a hard limit, shorten it (e.g. "Zwill Blade"). Every other name fits.

## Applied (2.10.3, 2026-12-23)
Regabond approved the look; a space follows the star ("☆ Mythril Vest", "★ Onion Sword"). tools/item_tiers.py marks
all four item.en copies (idempotent; rerun it after any item text pass): 47 Common, 171 Masterwork, 60 Legendary,
consumables none. Unsold uniques proposed as Legendary are in its LEGENDARY_UNSOLD set.
Names over 19 characters with the marker: Zwill Straightblade (21), Featherweave Cloak (20), Invisibility Cloak (20).

## Labels dropped except Legendary (Regabond, 2026-12-26; 2.24.2)
"Let's drop the stars on masterwork gear and actually drop that naming entirely. The only unique items will be called
Legendary and have a star next to them." tools/item_tiers.py now marks Legendary only (★ and a "Tier: Legendary"
line); the other gear has no star and no Tier line. tools/apply_item_tiers.py runs it on all four item.en copies.
The squash numbers (tools/masterwork_squash.py, 2.17.0) are unchanged; "Masterwork" stays only as an internal name
in old research notes and tools.
Counts: 60 Legendary marked, 0 other labels.
