# WotL items: how each can be acquired (2026-12-26)

Regabond: "there's ways to get the wotl items other than using the shops though, right?" Then: find a source for every
WotL item, and propose routes for those with none. Nothing built yet.

## What WotL Restoration (Dana Crysalis, 3.1.0) gives
Read from its files only (data tables, ModConfig description, the DLL's own log strings and static data; no source
code). It has three ways to hand out WotL items:
1. **Tavern Rendezvous missions** (rumor list at a tavern; its log: "Tavern Rendezvous", "Rendezvous rewards ...
   mission, average level, tier"). Each mission pays spoils picked from 4-item pools by tier, so missions can be
   replayed for more. Some missions open with story progress; the post-game ones stay locked unless the system data
   says the game was cleared (its "UnlockAllRendezvous" option is off in Regabond's config). The pools sit in the DLL as
   static data (offsets 0x37638-0x37AC0). They hold 30 of the 40 WotL items, and also vanilla rares (see below).
   Which pool belongs to which mission, and which missions are post-game, I have not pinned down.
2. **Agrias's Birthday** event: Tynar Rouge, once.
3. **ItemPlacements.json** (item placements: treasure/units). Not shipped; the log says "no item placements".

Shops: off by default (WotLItemData ShopAvailability "Unknown20"); our WotL shops option can turn them on.
The Rendezvous battles (ENTD add-on battles 550-588) also have enemies wearing vanilla gear that Steal can take on
every replay. The WotL story battles it adds (512-534: Balthier, Luso, Bremondt...) are one-time.
ENTD gear fields are one byte, so no battle unit can carry a WotL item (ids 261+).

## Per item
| Item | Current sources | Repeatable? | Proposed route (no source / to keep it Unique) | Unique |
|---|---|---|---|---|
| Moonblade | Rendezvous spoils (3 pools) | yes | - | no |
| Onion Sword | Rendezvous spoils | yes | - | no |
| Ras Algethi | Rendezvous spoils (4) | yes | - | no |
| Francisca | Rendezvous spoils | yes | - | no |
| Golden Axe | Rendezvous spoils (5) | yes | - | no |
| Orochi | Rendezvous spoils | yes | - | no |
| Moonsilk Blade | Rendezvous spoils | yes | - | no |
| Nirvana | Rendezvous spoils | yes | - | no |
| Stardust Rod | Rendezvous spoils (3) | yes | - | no |
| Vesper | Rendezvous spoils | yes | - | no |
| Durandal | Rendezvous spoils (4) | yes | - | no |
| Gae Bolg | Rendezvous spoils | yes | - | no |
| Chaosbringer | Rendezvous spoils | yes | - | no |
| Deathbringer | Rendezvous spoils (2) | yes | - | no |
| Arondight | Rendezvous spoils | yes | - | no |
| Balmung | Rendezvous spoils | yes | - | no |
| Onion Shield | Rendezvous spoils (2) | yes | - | no |
| Reverie Shield | Rendezvous spoils | yes | - | no |
| Onion Helm | Rendezvous spoils (2) | yes | - | no |
| Acacia Hat | Rendezvous spoils | yes | - | no |
| Brass Coronet | Rendezvous spoils (3) | yes | - | no |
| Onion Armor | Rendezvous spoils (2) | yes | - | no |
| Minerva Bustier | Rendezvous spoils | yes | - | no |
| Mirage Vest | Rendezvous spoils (3) | yes | - | no |
| Brave Suit | Rendezvous spoils | yes | - | no |
| Sage's Robe | Rendezvous spoils | yes | - | no |
| Gaius Caligae | Rendezvous spoils (4) | yes | - | no |
| Brigand's Gloves | Rendezvous spoils (3) | yes | - | no |
| Onion Gloves | Rendezvous spoils | yes | - | no |
| Empyreal Armband | Rendezvous spoils | yes | - | no |
| Tynar Rouge | Agrias's Birthday | once | keep | yes |
| Fomalhaut | none | - | Balthier's own gear when he joins (his FFXII gun), or steal from him in his battle | yes |
| Sagittarius Bow | none | - | Luso's battle: war trophy | yes |
| Crown Scepter | none | - | Steal from Celebrant Bremondt (WotL event battle) | yes |
| Gungnir | none | - | Move-Find rare tile, Deep Dungeon END floor (alongside Chirijiraden/Chaos Blade) | yes |
| Valhalla | none | - | War trophy from Elidibus (Deep Dungeon boss) | yes |
| Dreamwaker | none | - | Move-Find rare tile, a Deep Dungeon floor without a rare yet | yes |
| Vanguard Helm | none | - | Move-Find rare tile on a late story map (chapter 4) | yes |
| Grand Armor | none | - | Move-Find rare tile on a late story map (chapter 4) | yes |
| Sage's Ring | none | - | Errand reward (a late errand) or Move-Find at Mullonde/Orbonne | yes |

Before building: check per route that the game reads that table's item field as 16 bits (ENTD gear and trophies
are one byte, so a WotL item can't sit there without a hook; Move-Find and errand tables to check).

## Knock-on effect on the vanilla Unique tags
If Rendezvous counts as repeatable, these vanilla items are farmable too (Rendezvous spoils or stealable from
Rendezvous enemies): Sasuke's Blade, Iga Blade, Materia Blade, Excalibur, Ragnarok, Chaos Blade, Masamune, Zeus
Mace, Perseus Bow, Kaiser Shield, Venetian Shield, Grand Helm, Maximillian, Ninja Gear, Lordly Robe, Invisibility
Cloak (and Save the Queen, Yoichi Bow, already not Unique). Unique would then stay only on: Koga Blade,
Chirijiraden, Staff of the Magi, Rod of Faith, Cursed Ring, Tynar Rouge, plus the 9 routed WotL items.

Open question for Regabond: count Rendezvous replays as repeatable (strict reading), or treat Rendezvous as optional
side content and keep the Unique tags as they are in 2.24.3? Tags unchanged until he answers.

## Decision and build (2.25.0)
Regabond: Rendezvous replays count as repeatable. Unique now only on Koga Blade, Chirijiraden, Rod of Faith, Staff of
the Magi, Cursed Ring, Tynar Rouge and the 9 routed WotL items (13 "Legendary, Unique", 2 "Unique"; Rod of Faith and
Cursed Ring are not Legendary). Routes, all as Move-Find tiles in FFTIVC/tables/enhanced/MapTrapFormationData.xml
(item fields are 16-bit: vanilla already uses id 256 there; WotL Restoration hooks the treasure bag add for its ids).
Rare and common set to the same item so the pick can't miss. Each replaces a consumable tile:
| Item | Map (tile) | Replaced |
|---|---|---|
| Crown Scepter | 3 Mullonde Cathedral Nave (4,0) | Elixir |
| Vanguard Helm | 50 Mullonde Cathedral (0,5) | Elixir |
| Sage's Ring | 61 Monastery Vaults 5th level (0,14) | Elixir |
| Grand Armor | 69 Necrohol of Mullonde (0,3) | Elixir |
| Fomalhaut | 75 Mount Bervenia (3,10) | Flameburst Bomb |
| Sagittarius Bow | 82 Beddha Sandwaste (3,7) | Yagyu Darkrood |
| Dreamwaker | 107 Deep Dungeon NOISSIM (0,6) | Elixir |
| Gungnir | 114 Deep Dungeon END (5,10) | Elixir |
| Valhalla | 114 Deep Dungeon END (7,12) | Elixir |
Changed from the proposal: Fomalhaut, Sagittarius Bow, Crown Scepter, Valhalla were to come from units (joining
gear, trophy, steal); ENTD gear and trophy fields are one byte and can't hold ids 261+, so they became Move-Find
tiles on fitting maps instead (no hook). Sage's Ring: Move-Find instead of an errand (errand reward tables not
researched).
