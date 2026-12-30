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

---

# Freeing slots: reference check and mapping (2026-12-30, read-only, nothing changed)

Regabond's five candidate slots:
- Maiden's Kiss, X-Potion and Elixir.
- Antidote + Eye Drops merged into one item.
- Echo Herbs + Gold Needle merged into one item.

That gives exactly I1-I4 plus the Oil Bomb.

Sources:
- The game exe, read-only:
  - chemist rows 0x80FB70;
  - inflict rows 0x80FBA0;
  - item-ability map 0x785E18;
  - Auto-Potion table 0x7154B8;
  - Move-Find table 0x783840;
  - action records 0x789620.
- Our tables and the vanilla ENTD copies in Options/Encounters/Vanilla.
- Our hooks.
- fft-tic-reference for the layouts.

## What each item is today

| Item (id) | Item ability (id), JP | Chemist row (formula, amount, inflict row) | Inflict row = cures | Price |
|---|---|---|---|---|
| X-Potion (242) | 370, 120 | 72 (HP), 15, - | - | 400 |
| Elixir (245) | 373, 360 | 74 (full HP+MP), -, - | - | 2500 (ch.4) |
| Antidote (246) | 374, 30 | 56 (status), -, 1 | 1 = Poison | 20 |
| Eye Drops (247) | 375, 40 (learn 50%) | 56, -, 2 | 2 = Blind | 20 |
| Echo Herbs (248) | 376, 50 (learn 50%) | 56, -, 3 | 3 = Silence | 30 |
| Maiden's Kiss (249) | 377, 80 (learn 50%) | 56, -, 4 | 4 = Toad | 30 |
| Gold Needle (250) | 378, 100 (learn 50%) | 56, -, 5 | 5 = Stone | 60 |
| Remedy (252) | 380, 280 | 56, -, 7 | 7 = Stone, Blind, Confuse, Silence, Oil, **Toad**, Poison, Sleep | 200 |

**Remedy cures Toad in this build: confirmed.** Inflict row 7 (flag 0x10 = remove) holds the Toad bit, and our mod
doesn't touch chemist or inflict rows. So with Maiden's Kiss gone, Remedy is the only Toad cure (Esuna and its kin
aside).

## Every place that names these items

**Item command, Throw Items and enemy use**
- The ability-to-item map 0x785E18 is 368+n -> 240+n, fixed. A freed item keeps its ability id: 370, 373, 375, 376
  or 377.
- That ability is the Chemist's learnable entry (JP, chance to learn in AbilityData.xml), plus its name and
  description in ability.en.nxd.
- Enemies skip the item count, so an enemy Chemist who "knows" one of these abilities uses the new item.

**Auto-Potion**
- Our PotionHooks.Pick loops over 240-242 (X-Potion is the third).
- If 242 becomes something else, Pick must stop at 241, or Auto-Potion would "drink" the new item.
- The game's own table 0x7154B8 is (240, 241, 242), but our hook replaces that loop.
- Elixir and the cures are never used by Auto-Potion.

**Hybrid potions**
- PotionHooks.Hp has an X-Potion entry (40 + 22%). It's only reached through formula 72, so it goes dead once 242's row
  changes. Remove it for tidiness.

**Move-Find tiles (exe table, 128 maps x 4 tiles)**

| Item | Brave-roll slot | Other slot |
|---|---|---|
| Elixir | 46 tiles | 22 tiles |
| X-Potion | - | 12 |
| Antidote | - | 7 |
| Eye Drops | - | 7 |
| Echo Herbs | - | 13 |
| Maiden's Kiss | - | 6 |
| Gold Needle | - | 19 |

- **Elixir is one of the most common finds (68 tiles).** Untouched, all those tiles would hand out whatever Elixir's slot
  becomes.
- The table is static exe data that the game copies when a map loads. One write at startup can remap ids, with no
  per-frame cost.

**Battle spoils (ENTD unit byte +30, vanilla files)**
- 65 units in all carry a spoils item. Of ours: X-Potion 2, Elixir 1, Echo Herbs 2. The others: 0.
- Our ENTD is only used when the encounter-level option is on.
- The same startup remap, or a patch to those few bytes, covers them.

**Not affected**
- Steal takes equipped gear only (formula 38), never consumables.
- Errand treasures and bonus-item contents (systembonusitemcontents) name none of these ids.
- Deep Dungeon is not in this version.
- The Geomancer innate "Remedy" effect is its own code (GeomancerInnate.cs); it doesn't use item 252.

**Not checked**
- Poach rows (PoachItem table): I have no vanilla copy I'm allowed to read.
- The base game's shop lists for consumables. Our ItemShopsData only lists weapons; ItemData sets prices, and Elixir's
  ShopAvailability is Chapter4_Start.
- I'll check both when building: dump the game's own PoachItem nxd with FF16Tools, and read the shop flags in memory.

**Inflict rows**
- Rows 1-8 are used only by the chemist rows: no ability in the exe action table points at them.
- So adding Blind to row 1 (Antidote) and Silence to row 5 (Gold Needle) can't change any ability.
- Rows 29-31 and 122-127 are empty and unused, if a new row is wanted (for example, Oil for the Oil Bomb).

**Other mods**
- The disabled Antidote mod also uses ability 115. Not ours and not one of these slots; it's only a clash to keep in
  mind if it's ever turned on.

## Big flags
1. **Regabond's save carries over by id.**
   - Every X-Potion, Elixir, Eye Drops, Echo Herbs or Maiden's Kiss in stock becomes the new item, in the same count.
   - Chemists who learned 370, 373, 375, 376 or 377 now know the new item's ability.
   - No save edit is allowed, so this has to be accepted, or the new items made battle-only with ShopAvailability
     None and the stock left as found.
2. **The Oil Bomb in a consumable slot is a Chemist item, not a Ninja one.**
   - Throw lists only weapon-slot items (0-255 with a throw category), and 240-253 aren't.
   - So: either the Oil Bomb = Echo Herbs' slot, used by Items / Throw Items (range 4 with the innate Throw Items,
     area 1 via overrideabilityactiondata);
   - or keep plan O-A (Snowmelt becomes the Oil Bomb, thrown by both), which leaves the fifth slot for something
     else.
3. **Brave/Faith items need a small hook.**
   - The chemist formulas heal, restore or cure. None raises Brave or Faith.
   - Plan: the row keeps formula 56 with an empty inflict row, and a hook on the item resolve adds ±6 Brave or Faith for
     these four ids. It runs once per use, no per-frame work.
   - The forecast shows "hit" only. Enemy AI sees no effect and won't use them (safe).
4. **Exe-held data needs startup writes.**
   - Chemist rows, inflict rows, Move-Find, and the Auto-Potion loop have no modloader table that I can use.
   - These are one-time memory writes at load, like our other table patches.

## Proposed mapping (needs Regabond's yes before anything is built)

| Freed slot | Becomes | Item ability | Price | Why this slot |
|---|---|---|---|---|
| X-Potion 242 | **I1 Lion's Heart** (+6 Brave) | 370 | 800 | a good item for a mid-tier potion slot |
| Elixir 245 | **I2 Saint's Candle** (+6 Faith) | 373 | 800 | |
| Maiden's Kiss 249 | **I3 Hare's Foot** (-6 Brave) | 377 | 300 | |
| Eye Drops 247 | **I4 Ash of Doubt** (-6 Faith) | 375 | 300 | |
| Echo Herbs 248 | **Oil Bomb** (Oil, area 1, no damage) | 376 | 150 | Chemist only (flag 2) |

**Merged items**
- **Antidote (246)**, name kept: "Cures Poison and Blind." 30 gil.
  - Row 1 gains the Blind bit. Ability 374 is unchanged; its text is updated.
- **Gold Needle (250)**, name kept: "Cures Stone and Silence." 80 gil.
  - Row 5 gains the Silence bit. Ability 378's text is updated.

**Move-Find and spoils remap** (my pick, so finds stay ordinary):
- X-Potion -> Hi-Potion
- Elixir -> Phoenix Down, or keep a few as Saint's Candle
- Maiden's Kiss -> Remedy
- Eye Drops -> Antidote
- Echo Herbs -> Gold Needle

**Every edit per freed slot**
- Its chemist row (formula, amount, inflict).
- ItemData: price, ShopAvailability, and category 0x22 kept.
- item.en.nxd: name, singular, plural, description.
- ability.en.nxd: name and description of its Item ability.
- AbilityData: JP and chance to learn.
- The Move-Find and spoils remap.
- Plus: Auto-Potion Pick to 240-241; the hybrid-potion table without X-Potion; the Brave/Faith hook; the Oil Bomb's
  overrideabilityactiondata row (area 1); the Throw Items text.
- All behind one removable switch until tested.

## I1-I4 rules (Regabond, 2026-12-30)
- **Battle-only.** The change lasts the whole battle and is not carried over.
  - The game's 1/4 permanent carry-over of in-battle Brave and Faith changes must not apply to these items.
  - Plan: keep a per-unit record of the item deltas and take them back out before the end-of-battle carry-over
    step, or apply them to the battle copy only.
- **One use per item type per unit per battle.**
  - A second Lion's Heart on the same unit does nothing.
  - Plan: the target list skips that unit, or the use shows "no effect". It's tracked by a 21 x 4 bit table that is
    cleared at battle start.
- **Usable on any unit, enemies included** (Regabond, after a correction). For example, Hare's Foot on an enemy lowers its Brave.
- **Opposites cancel** (confirmed by Regabond): Lion's Heart + Hare's Foot on one unit = net 0, and each still counts as used.
  Same for Saint's Candle + Ash of Doubt.
- **They stack with abilities** (confirmed by Regabond): Stand Fast, Inner Calm, Dread March, Steel/Scream and the rest work as
  usual on top of the item's ±6. The game's 0..100 clamp still applies.

## Built (2026-12-30, untested; Regabond confirmed the plan, Oil Flask for Chemists only)
- **Code (BattleItems.cs):** chemist rows (242/245/247/249 formula 58 amount 6; 248 formula 56, inflict row 127 = add
  Oil), inflict rows 1 (+Blind) and 5 (+Silence), the Move-Find remap, the formula-58 wrap (Brave/Faith items), the
  rules (Battle_ApplyActionResult / Battle_Init / after-battle hooks), the Oil Flask area (BattleAction_GetRangeInfo and
  BattleRange_ApplyShape wrapped for item 248: BattleRange_MarkArea with a lent action record, radius 1, height 2,
  user's tile out). PotionHooks: Auto-Potion picks Potion / Hi-Potion only; X-Potion's hybrid entry removed.
- **Data (tools/items_n1.py):** names and texts in every item / ability / jobcommand copy, poachitem.en.nxd, ENTD
  spoils, ItemData prices and chapters, AbilityData JP, ItemNames.txt; ItemOptionsData.xml row 127.
- **Test list:** use each item from the Items menu and with Throw Items; a second Lion's Heart on the same unit (no
  effect); Lion's Heart then Hare's Foot (back to the start); Brave/Faith after the battle (unchanged); Oil Flask on a
  group (area drawn, Oil on each, not on the user); Antidote on Blind, Gold Needle on Silence; Auto-Potion; the log
  lines "items diag" (which ability/item words formula 58 sees) and "items:".
