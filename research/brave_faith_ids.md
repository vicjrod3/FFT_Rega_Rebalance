# Brave/Faith items and job abilities: free ids (2.39.1 check)

## Job abilities (Steel retune, Stand Fast, Inner Calm, Prayer)
- Action abilities are ids 1-367. Only **id 40** has no name (0 is "none"). So one new ability fits without
  replacing anything; the other two need an existing ability slot repurposed.
- Steel (151) exists: the retune (self Brave +5 -> one ally in range 2) needs no new id.
- Options for the other two: retheme a weak or unused ability of the same job (e.g. a Knight Rend that overlaps another,
  a Monk ability), or put them on reaction/support ids (ability 482-485 range used by WotL Dark Knight) - Regabond picks.

## Battle items I1-I4
- The Item command's abilities are 368-381 (14 items), and the Items skillset (6) has 16 slots: 15 now holds Throw
  Bombs (2.39.1), 16 is free.
- New consumables need item ids (same open question as the Oil Bomb: whether the loader can define WotL rows
  283-315) and Item-command ability ids (none free after 381; 382-393 are Throw). Likely route: one hook on the Item
  command that reads the item used, with the four items sharing one existing ability row, or repurposing items.
