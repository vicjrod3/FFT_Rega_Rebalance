# Free slots for new content (2026-12-20)

**How I checked:**
- "Free" means the slot has no name in the English text that Regabond ships (built on WotL Restoration's).
- For data rows, it means no item or ability points at the slot, and the row sets nothing.
- WotL Restoration's own items, jobs and abilities count as taken.
- Script: `tools/free_slots.py`.

| Category | Size | Free | Ids |
|---|---|---|---|
| Abilities | 512 | **6** | 0, 40, 443, 481, 510–511 |
| Items | 316 (0–255 game + TIC/WotL 256–315) | **17** | 254–255, 283–287, 290–291, 296–299, 306–307, 314–315 |
| Jobs | 174 | **31** (see note) | 0, 6, 10–11, 14, 19, 24, 28–29, 33, 35, 49, 53–59, 142–143, 146–149, 152, 155–159 |
| Skillsets (job command lists) | 227 | **141** | 0, 4, 30, 35, 73, 77–154, 161–169, 173, 176–223 |
| Equip-bonus rows (stats/statuses an item grants) | 85 | **2** | 83–84 (77–79 now used by Platinum Armor, Crystal Mail and Dagger; 80 is set by Regabond) |
| Inflict-status rows (on-hit and ability statuses) | 128 | **9 empty + 13 filled but unused** | empty 29–31, 122–127; unused 1–8, 13, 19, 24, 27, 64 |
| Statuses | 40 bits | **0** | Fixed by the game: a new status needs code. Crystal, Chest and Critical are flagged as obsolete in TIC, and reusing their bits would need code too. |
| Encounters (ENTD) | 589 | **12** | 500–511 are test entries |

## Notes

- **Abilities are the tight one: only 6 slots.**
  - For each new ability, either reuse one of these, or replace one that's dead in Regabond.
  - Candidates for replacing: duplicate monster or story-only abilities, e.g. the second Ashura (170), the four Biora
    copies (205–208) and the duplicate Petrify (187). Each one needs checking that no unit uses it.
- **Items:**
  - 17 free ids, but the item kind is set by the id range (weapons 1–127, shields 128–143, armour 144–207, accessories
    208–253). The free ones are at 254–255 and in WotL's 283–315 range, which WotL Restoration handles itself.
  - A new weapon most likely means repurposing a weak duplicate, e.g. one of the two Javelins or an unused bag.
- **Jobs:**
  - Most of the 31 blank job rows are story-character variants that are deliberately unnamed, not truly free.
  - Truly usable new generic jobs would need checking row by row (sprites, job tree). WotL already used the obvious
    slots for Dark Knight and Onion Knight.
- **Skillsets:** plenty of room (141).
- **Equip-bonus rows:** only 2 left. New item effects should share rows where they can (one row can serve several
  items).
- **Inflict-status rows:** 22 usable if the 13 filled-but-unused rows are taken over.
