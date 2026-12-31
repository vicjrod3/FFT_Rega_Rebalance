# Legendary and Unique items: where each comes from (2026-12-26)

Regabond: "Are any of the legendary items not unique, can be acquired multiple times?", then: add a **Unique** tag for
any item that can only be had once or twice per playthrough. Legendary and Unique are independent; an item can be
both. Only Legendary gets the star; Unique shows only in the description line ("Tier: Unique",
"Tier: Legendary, Unique"). Not built yet: this split is for Regabond to confirm.

Data: tools/legendary_sources.py (read-only; the Mod Studio's GPL-3 ENTD and battle-map readers, its map-item
table, the game's poach table poachitem.en.nxd). Full per-item table: research/item_sources.tsv.

## How sources were counted
- **Repeatable:** sold in a shop; made at the Poachers' Den from a poached carcass (any number of hunts); carried
  by an enemy in a **random** battle (Steal it again each time that battle comes up).
- **Once:** carried by an enemy in a story battle (one Steal per battle), a story war trophy, a joining character's
  gear, a Move-Find tile. Treasure Master reads the game's own per-tile "collected" flags and hides a tile for good
  once it pays out, so each tile counts once (to confirm in game: one pick per tile, rare or common by Brave).
- **Not counted:** battles 476-492 (test battles, player-side generics), the PSP add-on battles 0x200+ (Rendezvous
  missions: Orlandeau, Folmarv, Isilud, Wiegraf carrying Excalibur, Save the Queen, Ragnarok...), which the game has
  no way to start. Our Den returns and battle repairs give back the same copy, never a second one.
- Ninja blades (Sasuke's, Iga, Koga) are used up when thrown.

## Proposed split
### Legendary and Unique (star, "Tier: Legendary, Unique")
| Item | Copies | Sources |
|---|---|---|
| Sasuke's Blade | 1 | Move-Find (Nelveska Temple) |
| Iga Blade | 1 | Move-Find (Deep Dungeon) |
| Koga Blade | 1 | Move-Find (Deep Dungeon) |
| Materia Blade | 1 | Cloud's own gear when he joins |
| Excalibur | 1-2 | Orlandeau's gear; Move-Find (Deep Dungeon) |
| Ragnarok | 2 | Hashmal war trophy; Move-Find (Deep Dungeon) |
| Chaos Blade | 1 | Move-Find (Deep Dungeon) |
| Masamune | 1 | Steal from Elmdore |
| Chirijiraden | 1 | Move-Find (Deep Dungeon) |
| Zeus Mace | 2 | Steal from Cletienne; Move-Find (Deep Dungeon) |
| Staff of the Magi | 1 | Move-Find (Deep Dungeon) |
| Perseus Bow | 1 | Move-Find (Deep Dungeon) |
| Kaiser Shield | 2 | Steal from Folmarv; Move-Find (Deep Dungeon) |
| Venetian Shield | 1 | Move-Find (Deep Dungeon) |
| Grand Helm | 1 | Move-Find (Deep Dungeon) |
| Maximillian | 1 | Move-Find (Deep Dungeon) |
| Lordly Robe | 1 | Move-Find (Deep Dungeon) |
| Invisibility Cloak | 1 | Move-Find (Mount Germinas) |
| WotL items (40) | 0-1 | No source in the game's tables: WotL Restoration gives a few through its events (Tynar Rouge at Agrias's birthday, joining characters' gear). With our "WotL legendary items in shops" option on, they become buyable (then not Unique). |

### Legendary only (star, "Tier: Legendary")
| Item | Why not Unique |
|---|---|
| Save the Queen | Up to 4: Meliadoul's gear, Steal from Loffrey and Folmarv, Move-Find (Deep Dungeon). |
| Yoichi Bow | An archer in a random battle (map 89 and Deep Dungeon floor) carries it: stealable every time. Also a story archer. |

### Unique only (no star, "Tier: Unique")
| Item | Copies | Sources |
|---|---|---|
| Rod of Faith | 1 | Move-Find |
| Ninja Gear | 1 | Move-Find |
| Cursed Ring | 2 | War trophy; Move-Find |

Left out on purpose: the unsold second Javelin and Escutcheon (same item as the shop ones by name).
Everything else (214 items) is repeatable: shops, or Den products of poached carcasses.

## Applied (2.24.3)
tools/item_tiers.py (UNIQUE set; WotL items 261+ Unique) on all four item.en copies: 58 "Legendary, Unique",
2 "Legendary" (Save the Queen, Yoichi Bow), 3 "Unique" (Rod of Faith, Ninja Gear, Cursed Ring).
The "WotL legendary items in shops" option only changes WotLItemData (shop availability) and has no text copies of
its own, so with it on the WotL items still read "Unique" although they can be bought. Logged; fix if the option is
kept past testing (it would need its own item.en copies).

## Masamune and Chirijiraden back to Rare (2026-12-31, Regabond)
Since v2.4 both katanas had item level 50 and no Rare flag, so enemy auto-gear (which skips only Rare items) could put
them on a Lv 50+ Samurai, and the Ninja-throw route could open early. Now Rare again, at vanilla levels 95 / 96
(ItemData.xml and Options/Base). The Masamune comes from the Elmdor award at Limberry Castle Keep (Safeguard keeps it
from being stolen); Chirijiraden stays a Deep Dungeon Move-Find.
