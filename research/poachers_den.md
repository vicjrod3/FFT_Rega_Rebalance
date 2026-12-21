# Re-buying stolen or broken gear at the Poachers' Den (research, 2026-12-21)

**Regabond:** all stolen or broken equipment should be re-purchasable at the Poachers' Den.

**What's known so far:**
- The Den is a shop facility like the Outfitter: ShopFrame code, with the Den's own copy near 0x2D6F10 (from the
  Multiplayer notes). Its list builder is around 0x2D6914, which calls the item lookup and a stock routine (0x2D7584).
- The game's bag is 0x11A7C00 (one byte per item id 1..0x104), changed through AddItem (0x2847F8).
- Steal and Rend run in battle. A broken or stolen item is just cleared from the unit's slot (+0x1A..+0x26).

**Plan:**
1. Find where the Den keeps its stock: the list it builds from (likely a per-item count or flag array in the save
   block). Fastest way: one look at memory while the Den is open, before and after selling it an item.
2. Hook the break and steal results (the result record marks a removed item), or compare each party unit's
   equipment slots before and after every action. For each item lost from a party member, add 1 to the Den's
   stock.
3. Same hook, for free: the fallen-units gear return could fall back to the Den when the bag stack is full (99) or
   the item is a WotL one (ids > 0x104).

**Effort:** medium. Step 1 is the unknown and needs either more disassembly or a short in-game memory check.
**Risk:** low once the stock array is known, since it's a plain counter.
