# Squire role: Q5 (change an adjacent ally's gear) and an aura Safeguard

Research only, nothing built. Regabond (2026-12-30): "Q5 and an aura Safeguard would give them a strong role."
Sources: the game exe, read-only (capstone), plus our own tables. No modloader source.

## What the game has

- **Reequip** is support ability 480 ("allows the unit to use its turn to change equipment during battle"). Squires already have it built in (our SquireReequip option, OptionFiles.cs, jobs 1, 2, 3, 4, 7 and 74).
- It opens the full equip menu, and that menu always works on the acting unit. I found no target step: the menu takes the unit whose turn it is.
- **Safeguard** is support ability 475. In battle it is bit 0x04 of unit byte +0x9A, in the same support bytes the mod already reads (+0x96 to +0x9A).
- The Safeguard check is one small routine at **0x30647C**:
  - It reads the target unit from 0x186AF68 and the result record from 0x186AF70.
  - It tests the target's +0x9A & 0x04.
  - When the bit is set and the record's effect word (+4) is one of four codes (0x101 to 0x104), it clears the record and sets the reason byte to 7, so the break or steal is refused.
  - It is called from three places in action resolution (0x307F8D, 0x308062, 0x3085C6). It runs only when an action resolves, never per frame.
  - Not confirmed: that 0x101 to 0x104 are the break and steal effects. A test should check this.
- **Free ability ids:** 483 (support, "A483"), 443 (reaction, "None") and 440 (reaction, "MARKED FOR DELETION"). 481 and 510 stay empty (yuz's Rampart).
- No free action-command slot is known yet. A new Squire command ability would need one more search.

## Aura Safeguard: options

| # | What | Effort | Risk |
|---|------|--------|------|
| A1 | **Hook 0x30647C.** If the target lacks Safeguard, check whether any living ally within 1 tile is a Squire (job 1, or Ramza, Delita or Argath as a Squire), then treat the target as safeguarded. The work is one hook, a unit loop and a tile compare, and the mod already has unit positions (+0x4F/+0x50/+0x51). Cost is zero except when a break or steal resolves. | Small | Low |
| A2 | Same as A1, but the aura comes from equipping support 483 ("Guardian"), not from being a Squire. Needs a new ability row and text, plus JP cost and learn data. | Medium | Low to medium (new text rows) |
| A3 | Same as A1, but the aura covers the Squire itself and allies within 2 tiles. | Small | Low, though it may be too strong |

I'd go with **A1** (innate to the Squire job, range 1). It fits "copy vanilla mechanics", because it feeds Safeguard's own check, and it needs no new ability rows.

## Q5: change an adjacent ally's equipment

| # | What | Effort | Risk |
|---|------|--------|------|
| Q5a | **Point Reequip's menu at an adjacent ally.** You'd pick an ally, the equip menu opens for that ally, and the Squire's turn is spent. This needs a hook in the menu's unit pick (not yet found), a target step the menu doesn't have, and AI handling. | Large | High: menu and UI work, possible save or inventory side effects |
| Q5b | **"Hand Over":** a Squire action aimed at an adjacent ally (range 1) that swaps the Squire's weapon or shield with that ally's. It's done in the action hook: swap the two item ids, then let the game rebuild stats with its own equip routine (0x2779EC). There's no menu, and the AI can use it like any targeted ability. | Medium | Medium: needs a free action ability id, plus checks that the ally can equip the item |
| Q5c | **"Rearm":** an adjacent ally whose gear was broken or stolen gets the best same-slot item from the party inventory, picked automatically. Pairs well with the Safeguard aura: guard first, repair if it happens anyway. | Medium | Medium: needs a free action id; inventory writes need care |
| Q5d | Keep Reequip on the Squire, and also have its menu offer equipment *to the Squire* from an adjacent ally (the reverse direction). | Large | High, same menu work as Q5a |

I'd go with **Q5b or Q5c** before Q5a. Both give the "carries the knight's gear" feel without changing a menu. Q5a is possible in principle, but it's the riskiest piece of UI work we'd have taken on.

## Open questions for Regabond
1. Aura Safeguard: A1 (Squire job, range 1)? A2 (an equippable support)? Or A3 (range 2)?
2. Q5: Hand Over (swap weapons or shields), Rearm (refit broken or stolen gear from the inventory), or should I spend the time to try the real menu (Q5a)?
3. Q5b and Q5c need a free action ability id. OK to search the ability tables for an unused action row?
