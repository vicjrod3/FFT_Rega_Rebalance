# Lost gear: shop Repair list and stolen items in the victory rewards (static research, 2026-12-26)

**Regabond (2026-12-26):** destroyed items show up in a shop "Repair" list at a percentage of the item's price; stolen
items come back with the victory rewards when the battle is won. This replaces the 2.22.0 "poachers found it after 3
battles" fallback once built. Until then the fallback stays.

## 1. Repair: put repair entries in the shop's own Buy list (feasible, found statically)

The shop's Buy/Sell lists are one widget (the remastered UI object at `[[0x3CD9DA8]+0x10]+0x140`, list at `+0x70`).
The list is built by one routine, and the Poachers' Den's processing list uses the same routine (caller 0x2D76E1).

- **Builder 0x36B18C** (callers 0x2D76E1 Den, 0x36AA5C, 0x36B5BD, 0x36B820, 0x36BB7E, 0x36C500):
  - gets the item ids into the word list at **0x1811470** (0xFFFF-terminated; bit 0x4000 = a flag the entry keeps at
    +0x22). 0x286228 filters that list by shop availability (0x2B8EBC) and sorts it; it returns the count;
  - clears the widget's entry vector (`+0xB00` begin, `+0xB08` end);
  - calls **0x36B2D0(entry, index, mode)** for each index. That fills one entry from list[index] and pushes it with
    0x199BC8.
- **Entry layout (0x24 bytes):**

  | Offset | Holds |
  |---|---|
  | +0x00 | item id |
  | +0x0C, +0x10 | owned counts, used for the quantity cap |
  | +0x18 | unit price |
  | +0x1C | number equipped |
  | +0x21 | "new" flag (from 0x11A7810) |
  | +0x22 | the list bit 0x4000 |
  | +0x23 | "equipped on this unit" mark |

  In buy mode the price comes from the item data (0x2B8C44(id)+8); sell mode uses 0x2874A8.
- **Buying 0x36B71C:**
  - 0x19A0B0 reads the selected entry: item, quantity, and quantity × price from +0x18;
  - AddGil(−total) is called at 0x36B9DA;
  - AddItem(item, quantity) is called at 0x36B9F1.

  So a price written into the entry is what the player pays, through the game's own path.
- **Quantity cap:** 0x19A6D0 computes min(gil / price, 99 − owned) from +0x10 / +0x18.

**Build plan (2.23.0):**
1. Hook 0x36B18C, or hook the count step right after 0x286228 returns. Only in Buy mode, on the matching tab:
   - append the destroyed items' ids to 0x1811470 and add them to the count;
   - mark each appended id with a spare high bit, so a repair copy stays apart from the same item in normal stock.

   The tab match uses the item type (weapon/shield/head/body/accessory/item) from the item data.
2. Hook 0x199BC8 (entry push). For a marked entry:
   - set +0x18 to the repair price (Regabond's %, default **35%** of the item price, at least 1);
   - set +0x21 = 1, so it shows as new.
3. Hook the buy at 0x36B71C (state 0x3A/0x40). If the selected index is one of the appended rows:
   - take that many copies off the repair list (Fallen/den.txt becomes a repair list);
   - cap the quantity to the copies on the list, by writing +0x10 so 99 − owned = copies.
4. Masterwork and WotL items (ids above 0x104) can't go through AddItem's bag. They stay on the list with a log line
   until the bag question is solved.

**Risks:**
- The extra rows must use the same widget path. 0x36B2D0 also reads list[index] for +0x22, so the appended ids must
  sit in 0x1811470 itself, which has room up to 0x92 words (the sort loop's limit).
- A row that doesn't match the tab's type would look odd. The type filter handles it.
- **One in-game look is needed** to confirm the tab id that 0x19879C returns and that an appended row draws its name,
  icon and price.

**A real "Repair" tab** would mean a new menu command in the shop's state machine (0x36B71C switches on menu state
and 0x199680 on widget state). That is a new screen, not a copy. Not recommended.

## 2. Stolen items in the victory rewards (spoils list not found yet)

- **Not found statically:** where the victory screen's item list (war trophies) is built. Ruled out:
  - the equipment screen (0x336664, 0x3332F7);
  - the shop (0x36B71C);
  - the equip-change routines (0x28916C, 0x396D08).
- **Candidate:** 0x3931F0 reads a word list at **0x1D32F00** (item id with a 0x4000 flag) and a count table at
  0x3C52740, then asks AddItem for the current count. That looks like a results-screen row; it has no direct callers
  (it is called through a table).
- **Probe for the next run:** on the victory screen, log 0x1D32F00..+0x40 and the count bytes. If it's the list, the
  plan is: at battle end (DenReturns' hook, before the roster update), append the stolen ids to that list. The game
  then shows them and adds them as trophies.
- **Fallback that needs no new reverse engineering:** on a win, give stolen items straight back through AddItem at
  the same battle-end hook, with a log line ("Recovered from the thief: …"). The item is back right away, but there is
  no line on the victory screen.

**Telling stolen from destroyed:** today DenReturns only sees "slot went empty". To split them:
- note the action ability id when a party unit's slot empties during an action. The Steal abilities are one known id
  range; Break, Rend and monster attacks are the other;
- the action record at unit+0x1A0 holds the id;
- reuse the existing action hook, so there is no per-frame work.

## 3. Order
1. 2.23.0: the stolen/destroyed split; stolen items back on a win (AddItem fallback); the Buy-list Repair rows. Keep
   the 3-battle return only for items that can't be listed.
2. The next launch checks the Repair rows in the Gariland Outfitter (needs one item destroyed: Rend in the Mandalia
   battle or a test switch) and probes 0x1D32F00 on the victory screen.
3. After that run: move stolen items onto the victory list if the probe confirms it.
