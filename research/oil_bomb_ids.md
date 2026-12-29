# Oil Bomb: which item id (2.39.1 check, nothing built)

Regabond: Oil Bomb yes, but not on item 106 (the rare Javelin). Checked the WotL range for a free id instead.

## Free WotL ids
No name, no description in item.en.nxd: **283-287, 290-291, 296-299, 306-307, 314-315** (16 ids).
- 283-287 sit after the fell swords (weapons), 290-291 after the shields, 296-299 after the hats, 306-307 after the
  robes, 314-315 at the end (accessories). The bombs (125-127) are item type 0x21 in the item table (shuriken 0x20).

## What blocks building it today
- Our ItemData.xml covers ids 0-256 only; the WotL items (>= 256) live in a second table in the exe with a different
  row layout (base 0x80F910), and Item_FindCategoryIndex (skeewirt) treats only 256-260 as part of the normal ranges.
- To make a free id a throwable bomb it needs a type (0x21), WP, element, price, shop rows and its text. Whether the
  mod loader's tables can define a new WotL row is the open question; I can't read its source (no-AI notice), so it
  needs its public docs, or a probe in game (give id 283 a Price/type through the table file, see if a shop shows it).
- Throw Bombs (393) throws any item of the bomb type the unit has, so once the item exists, Chemists and Ninjas can
  throw it with no other change.

## Built now
- Chemists' Items skillset (6) gets Throw Bombs (393) in its free slot 15, so they throw the existing bombs.

## Suggestion
Probe 283 as the Oil Bomb in one short test (a table entry + text only, reverted after). If the loader won't define
it, the fallback is to retheme one of the three existing bombs (e.g. Snowmelt Bomb, Water) as the Oil Bomb.
