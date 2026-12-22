# Enhanced encounters: secondary objectives and dynamic loot (design notes, 2026-12-22)

Regabond's to-do: battles get optional secondary objectives, and loot that follows the enemies actually fought.
Fits the pillars: fights 2-3× longer should feel worth it, and item tiers need a steady source besides shops.
Regabond's mod list has fftivc.gameplay.EnhancedEncountersCh4Preset (another author's); check for overlap before
building (and credit if any of its approach is used).

## Secondary objectives (one per battle, shown at the start)
Picked from a short list that the battle's data can check with hooks we already have (battle log, unit array):
| Objective | Check | Reward |
|---|---|---|
| No ally KO'd | no Dead status on allies at battle end | bonus gil (~25% of the battle's) |
| Finish within N turns | turn counter (N from enemy count) | bonus JP to all deployed |
| Defeat the leader first | the highest-level enemy (or the boss) falls first | one item from the leader's loot list |
| Spare them (no kills, only status) | humans left alive and asleep/stopped/charmed... | Guild recruit offer of one enemy |
| Steal or poach N items | AddItem calls during battle | rare item roll |
Shown as one line at battle start (a message box, or the battle log until a UI exists). Random battles only at
first; story battles later, once objectives are known not to clash with their win conditions.

## Dynamic loot (by enemies fought)
- At battle end, each defeated enemy adds entries to a loot pool: its equipped items (a chance to drop each,
  weighted by rarity), its job's typical gear tier, and for monsters their poach list.
- 1-2 rolls from the pool per battle (more with a met objective), so fighting knights gives a chance at knight
  gear, and fighting mages gives rods and robes.
- Ties into the currency plan: loot counts in the 20% "bonus" income share. Selling a drop is half its price, so
  drop rates set the gil it's worth.
- Rare items: a small chance at the next tier's item when the enemy's level is above the party's.

## Building blocks we have / need
- Have: battle log hooks, the unit array (0x1853CE0), roster access, AddGil (gil log), status bytes.
- Need: the battle-end hook (FallenHooks has the end-of-battle turn check), an AddItem routine (to find), and a way
  to show text at battle start (menu text research, UiTextProbe).
- First step: a read-only log of each battle's enemies, their gear and the battle result, so drop tables can be
  tuned on real data.
