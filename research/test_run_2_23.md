# Test run 2.23.1 (Regabond ran it, 2026-12-26; log research/logs/battle-20261225-2149.txt)

| Check | Result |
|---|---|
| Repair rows (Dagger 35%, Mythril Knife 100%) | Prices, buying and row removal work. **Bug:** the first draw showed full price; the price was set after the widget had drawn the row. Fixed in 2.23.2 (the price is set before the row push 0x199BC8). |
| Guild can't-afford | Hire refused, no gil taken. **Bug:** blank recruit page afterwards and no message. 2.23.2 sends the refusal to the game's message state 0x18 (the "Alliance Forged" step, which returns to the list) with message 0xB811. Needs a look. |
| Returning unique | Offered (unique 0x16 Mustadio as candidate 4, Arnott, 3x fee 16,800) but as a generic copy with its generic name; the name isn't in the candidate record in any text encoding the search knows (likely a name index). Still open. |
| Grid gJP text | The number drew over the "gJP" label (right-aligned width estimate ran short). 2.23.2 lays it out from a fixed label place, number after it. Banner-style pieces still aren't found when the grid is built (no "banner JP label" line), so the label is the grey grid text. |
| Normal hire (Aubrey) | Fine. |
| Area preview forecast | Ran on each aim change, no freeze; the forecast fills the records at +0x1B8 (e.g. 0x27 next to the hit). Display not built yet. |
| Flame Rod Oil | The 19% extra status roll ran on all 3 hits (all missed). Works. |
| Gil line, battle end probe | "gil: battle end, total 25045"; probe: roster update returned 0, party standing, 0 foes standing, 5 game vars changed (0x1A, 0x1B, 0x1C, 0x21, 0x27). One win only, no retreat to compare. |
| Not covered | Axe cleave, Charm on the same gender, steal/destroy, retreat. |
