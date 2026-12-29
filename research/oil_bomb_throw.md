# Oil Bomb + bombs for Chemists and Ninjas (proposal, 2026-12-29)

## Facts
- Bombs are weapons 125–127 (Flameburst, Snowmelt, Spark), thrown with Throw Bombs (ability 393). Throw damage is
  Speed × WP, and the throw uses up the item.
- Item ids decide the kind (weapons 1–127). No weapon id is free: the 17 free ids are 254–255 and 283–315, outside the
  weapon range. An Oil Bomb has to take over a weak duplicate. Candidate: **106, the second Javelin** (99 is the same
  item, WP 5).
- The Oil status record is 101, which the Flail of Flame used until 2.37.0. It's free now.
- Skillsets have 16 action slots. Items (Chemist) uses 14, so 2 are open. Throw (Ninja) already has Throw Bombs.

## Proposal
1. Item 106 → **Oil Bomb**: category Bomb, WP 2, no element, on hit 100% Oil (record 101), price 300 like the others.
   Text: "Covers the target in oil; Fire damage doubles."
2. Add Throw Bombs (393) to the Chemist's Items list (slot 15). Chemists then throw all four bombs with the Ninja's
   formula. It uses no new ability id.
3. Shops sell the Oil Bomb wherever the other bombs are sold.

## Unknowns to test
- Whether a thrown weapon applies its on-hit status. Throw may skip the status step. If it does, our proc hook can
  apply record 101 when the thrown item is 106 (small code).
- Whether changing an item's category also changes its icon and throw animation. If it doesn't, use a bomb icon from
  127.
- Whether Throw Bombs in the Items list shows the bomb picker.
