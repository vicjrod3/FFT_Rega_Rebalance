# N1: adding real items (research, 2026-12-30)

Goal: the Brave/Faith items I1-I4 (Lion's Heart +6 Brave, Saint's Candle +6 Faith, Hare's Foot -6 Brave, Ash of Doubt
-6 Faith; battle-only) and the Oil Bomb (thrown by Chemists and Ninjas, inflicts Oil).

Sources: skeewirt's fft-tic-reference (CC BY 4.0): ItemIdSpace, ItemCommandRelation, Item_GetWeaponRecord,
Unit_ListThrowableItems, Action_BuildCurrentAction. Also the exe's static weapon records, read-only, and the public
headers of WotL Restoration's reference tables (its TableData comments, by Dana Crysalis). No modloader source was read.

## What the game allows

**Item ids**
- The stock item functions serve ids 0..0x104 (260).
- About 39 code sites stop at 0x105. The inventory, Poachers' Den and item-order lists have exactly 261 entries.
- The free WotL ids 283-315 exist only because WotL Restoration (a third-party mod) extends the tables.
  - Its WotLItemData.xml takes ids 261-315, so a common record for a free id may be accepted.
  - Its weapon, shield, armour and accessory sub-tables only take the existing WotL items (weapons 261-282).
  - It has no consumable rows.

**Consumables (Item command)**
- An Item-command item needs three rows at once:
  - an item record with category 0x22;
  - a 3-byte chemist row (formula, amount, status);
  - a paired ability.
- Pairing:
  - The list builder only accepts abilities 368..381, i.e. items 240..253 (14 rows, all used).
  - At use, ability = item + 0x80. The animation and effect come from that ability.
- Items 254/255 have chemist rows but no list row. Their use path would build abilities 382/383, which are Throw
  abilities.
- The undo path refuses ids of 261 and up.
- So a consumable in 283-315 would need:
  - list-builder and undo patches;
  - chemist rows past the end of the table;
  - abilities 411+ with their own animation and effect.
  - **Not feasible** without large exe patches on top of another author's mod.

**Throwables (Throw / Throw Bombs)**
- Unit_ListThrowableItems only scans ids 0..255. An item must be a weapon-slot item whose category is one of the 12
  throw categories (bomb = 0x21).
- Weapon sub-records exist only for ids 0x00..0x7F and 0x100/0x101. A free id has no weapon row.
- A thrown bomb resolves through the fixed throw ability 393 (0x189).
- **An Oil Bomb can't be a new id.** It has to take an existing weapon id from 1..127, and 106 (the second Javelin) is
  ruled out.

**Exe static records (8 bytes: range, flags, formula, -, power, evade, element, status)**
- Bombs 125-127: formula 1, power 8 in the exe, element 0x80 / 0x04 / 0x40. The mod sets power to 6.
- Status byte 0, so no on-hit row.
- Whether Throw (ability 393) runs the weapon's on-hit status is **not known**.

## How an item is put together (the how-to, for whichever slots Regabond frees)

**Item record (ItemData.xml, modloader; ids 0-260)**
- Category (bomb 0x21, consumable 0x22, ...), type flags (weapon slot, rare), AdditionalDataId (the sub-table row),
  EquipBonusId, Price, ShopAvailability.
- WotL Restoration's WotLItemData.xml does the same for 261-315 (its ItemCategory adds FellSword 35).

**Sub-record by kind**
- Weapon or throwable: ItemWeaponData (8 bytes: range, flags, formula, power, evade, element, on-hit options row).
  - The on-hit row points at ItemOptionsData (which statuses, all/random/separate/cancel).
  - The chance is fixed in code (19%), except where our proc hook sets it.
- Consumable: its 3-byte chemist row (formula id, amount, inflicted status).
  - Its animation and effect come from the paired Item ability (368 + n for item 240 + n), so a retheme also renames
    that ability.
- Shield, armour, accessory: their own sub-tables (evade, HP/MP bonus).

**Text**
- item.en.nxd (all 6 copies, as with abilities): Name, NameSingular, NamePlural, Description, UiItemCategoryId,
  SortOrder.
- A retheme of a consumable also needs the paired ability's row in ability.en.nxd (name, description).

**Shops**
- ItemShopsData.xml: Shops is the list of towns.
- ItemData ShopAvailability: the chapter or story point.
- teststock (test 4) showed both can be "set" and the item still hidden. Defender stayed out of Gariland, so a third
  gate exists (likely a rare flag or the item-order lists, which are filled for ids 1..260 only). Check it before
  relying on shops for a new item.

**Item command and Throw**
- The Item command lists only items 240-253 that the unit carries (inventory count).
- Throw and Throw Bombs list weapon-slot items 0-255 of the throw categories. Enemies skip the count check.

## Options

**I1-I4 (Brave/Faith items)**

| # | Plan | Effort | Risk |
|---|---|---|---|
| I-A | Retheme 4 of the 14 consumables whose job Remedy already does: Antidote, Eye Drops, Echo Herbs, Maiden's Kiss. Change their chemist row (a Brave/Faith formula, amount 6), names, texts and the paired ability names. Tables + text only. | low | needs a test: does a chemist row accept a Brave/Faith formula id, and is the change battle-only (BraveStacks rule)? Losing cheap single cures. |
| I-B | Items 254/255 as 2 new consumables. A hook adds them to the Item list, and a hook supplies an ability for their animation (382/383 are Throw). | high | unchecked table reads past row 14 (base - 0x170 with no range check); only 2 items |
| I-C | Free WotL ids | very high | not feasible (see above) |

**My pick: I-A**, once Regabond picks the four items.
- With fewer than four, pair them: one item gives +6 Brave or +6 Faith on an ally and -6 on an enemy. That would need a
  small hook on the item's resolve: allies vs enemies.

**Oil Bomb**

| # | Plan | Effort | Risk |
|---|---|---|---|
| O-A | Retheme one existing bomb as the Oil Bomb: no element, on-hit Oil (ItemOptionsData row 101). Snowmelt is the natural one: Water/Ice overlaps Ice spells. Shops already sell it. | low | needs a test: does a thrown bomb apply its on-hit status? If not, a small hook on ability 393 applies Oil when the thrown item is the Oil Bomb. |
| O-B | A new id | - | not possible (no weapon row above 0x7F, Throw scans 0..255 only) |
| O-C | Another weak weapon id | low | Regabond ruled out 106; every other id is a real item |

Chemists already have Throw Bombs (393, Items slot 15, 2.39.1), and Ninjas have it in Throw.

## Built (removable test switch, off unless the file exists; it claims no item id)
- **Tests\oilbomb.txt:** Snowmelt Bomb (126) gets Elements None and OptionsAbilityId 101 (Oil).
  - The name and text stay Snowmelt's for the test.
  - The test: throw it at an enemy. Watch for Oil on the target and for a proc line in the battle log.
  - The result decides between data-only (O-A as is) and O-A plus the small ability-393 hook.

## Needs from Regabond
(Regabond is choosing which items to scavenge or merge to free slots, 2026-12-30. Nothing is claimed or built until then.)
1. Which slots I1-I4 take (the I-A list above is only a suggestion), or the paired two-item version.
2. O-A: Snowmelt (or Flameburst / Spark) becomes the Oil Bomb?
3. Test: `oilbomb.txt` in the next batched run.
