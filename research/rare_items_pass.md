# Rare and level pass: items whose RequiredLevel or Rare flag differ from vanilla (2026-12-31; applied 2027-01-01)

Regabond: the Masamune and Chirijiraden were set to level 50 and not Rare only because rewards could not be granted
before; the same was done to other high-level vanilla items, so they get a pass.

## Applied 2027-01-01 (Regabond: "yes to your item recommendations")
- Rows 1-33: vanilla RequiredLevel restored in ItemData.xml and Options/Base (Rare stays on). Lv 50+ enemy Ninjas can no
  longer throw the restored blades, swords, knives, flails, books, polearms and poles.
- Row 52 Materia Blade+ (256): Lv 97, treated as Legendary. Source today: none we place; the source list's only entries
  are a Ch1 shop row and move-find rows, which look like a data quirk of the extended table (shop step 1 in the exe's
  extended record, but it isn't in any shop list we've seen). Worth a look in game.
- Row 51 Ribbon (171): no longer sold (the Ch4 shop entry is gone, so the vanilla "never sold" applies); Rare stays.
  It can still be poached (rare poach, Wild Boar). Earned source, for Regabond to pick:
  1. **Limberry Castle Gate (ENTD 454, Ch4):** beating Celia and Lettie lists the Ribbon on the victory page, once per
     save. Built as a stub: `Tests\ribbonaward.txt` (off by default; the file can hold another battle key).
  2. **Riovanes Castle Roof (ENTD 433, Ch3):** the same award after the assassins' rooftop fight: earlier, so the
     strongest status guard comes a chapter sooner.
  3. Poach only (vanilla-like, rare and slow).
- Rows 49-50 Hairband and Barrette stay sold from Ch4; row 53 Ring of Aptitude unchanged. Groups C and D otherwise as
  listed.

**Compared:** our `FFTIVC/tables/enhanced/ItemData.xml`, its `Options/Base` copy (identical), and `WotLItemData.xml` (only
equip bonuses on 277 Gungnir and 292 Vanguard Helm: no level or Rare change). Vanilla = the game exe's item records
(read-only; 12 bytes each: level +2, flags +3 with 0x02 = Rare, shop step +10, where 16 and up = never sold).
Sources = research/item_sources.tsv (2026-12-26: shop, poach, story/random enemies, trophies, Move-Find).
Consumables 241-249 (the N1 rework) are left out: their flag bit means something else there.

**What level and Rare do (skeewirt/fft-tic-reference, CC BY 4.0, and our checks):**
- **Rare** (flag 0x02): enemies' automatic gear (UnitWork_PickStartingItem) skips the item. Without it, any enemy of
  the item's level or higher may wear it, so it can also be stolen again and again.
- **Level** gates enemy automatic gear (non-Rare items only) and **what enemy Ninjas can Throw**: an enemy throws any
  throwable item up to its own level without owning one (Unit_ListThrowableItems), Rare or not. So a Rare knife,
  sword, katana, ninja blade, flail, book, polearm or pole at level 50 can be thrown by Lv 50+ enemy Ninjas (the
  Masamune case). For other Rare items the level has no known effect.
- **Legendary rule** (research/gear_rules.md, tools/item_tiers.py): Legendary items are not sold, they are earned,
  and enemies should not carry them automatically.

| # | Id | Item | Type | Vanilla Lv / Rare | Ours Lv / Rare | Sold today | Other sources | Proposal |
|---|---|---|---|---|---|---|---|---|
| | | **A. Restore: Legendary items at level 50 (unsold, earned)** | | | | | | |
| 1 | 16 | Sasuke's Blade | NinjaBlade | 95 / Rare | 50 / Rare | never sold | unplaced enemy x3; move-find rare x1 | restore Lv 95. throwable Legendary: Lv 50+ enemy Ninjas can throw it today |
| 2 | 17 | Iga Blade | NinjaBlade | 96 / Rare | 50 / Rare | never sold | move-find rare x1 | restore Lv 96. throwable Legendary: Lv 50+ enemy Ninjas can throw it today |
| 3 | 18 | Koga Blade | NinjaBlade | 96 / Rare | 50 / Rare | never sold | move-find rare x1 | restore Lv 96. throwable Legendary: Lv 50+ enemy Ninjas can throw it today |
| 4 | 32 | Materia Blade | Sword | 96 / Rare | 50 / Rare | never sold | unplaced enemy x3 | restore Lv 96. throwable Legendary (Cloud's sword) |
| 5 | 34 | Save the Queen | KnightSword | 95 / Rare | 50 / Rare | never sold | unplaced enemy x39; story enemy x2; story team0 x1; move-find rare x1 | restore Lv 95. throwable Legendary |
| 6 | 35 | Excalibur | KnightSword | 96 / Rare | 50 / Rare | never sold | unplaced enemy x8; move-find rare x1 | restore Lv 96. throwable Legendary |
| 7 | 36 | Ragnarok | KnightSword | 97 / Rare | 50 / Rare | never sold | story trophy x1; unplaced enemy x16; move-find rare x1 | restore Lv 97. throwable Legendary |
| 8 | 37 | Chaos Blade | KnightSword | 98 / Rare | 50 / Rare | never sold | unplaced enemy x1; move-find rare x1 | restore Lv 98. throwable Legendary |
| 9 | 65 | Zeus Mace | Staff | 95 / Rare | 50 / Rare | never sold | story enemy x1; unplaced enemy x4; unplaced trophy x1; move-find rare x1 | restore Lv 95. not throwable: no gameplay change, matches the Legendary rule |
| 10 | 66 | Staff of the Magi | Staff | 96 / Rare | 50 / Rare | never sold | move-find rare x1 | restore Lv 96. not throwable: no gameplay change |
| 11 | 90 | Yoichi Bow | Bow | 52 / Rare | 50 / Rare | never sold | random enemy x1; story enemy x1; unplaced enemy x3; move-find rare x1 | restore Lv 52. not throwable: 52 vs 50, no gameplay change |
| 12 | 91 | Perseus Bow | Bow | 53 / Rare | 50 / Rare | never sold | unplaced enemy x4; move-find rare x1 | restore Lv 53. not throwable: 53 vs 50, no gameplay change |
| 13 | 140 | Genji Shield | Shield | 36 / Rare | 50 / Rare | Unknown20 | shop Chapter4_KillElmdor x1; story enemy x1; unplaced enemy x2 | restore Lv 36. Elmdor award; not throwable: no gameplay change |
| 14 | 155 | Genji Helm | Helmet | 36 / Rare | 50 / Rare | Unknown20 | shop Chapter4_KillElmdor x1; story enemy x1; unplaced enemy x155 | restore Lv 36. Elmdor award; no gameplay change |
| 15 | 183 | Genji Armor | Armor | 37 / Rare | 50 / Rare | Unknown20 | shop Chapter4_KillElmdor x1; story enemy x1; unplaced enemy x155; unplaced trophy x1 | restore Lv 37. Elmdor award; no gameplay change |
| | | **B. Restore: other unsold Rare weapons and cloth at level 50** | | | | | | |
| 16 | 10 | Zwill Straightblade | Knife | 95 / Rare | 50 / Rare | never sold | poach rare plague horror x1; unplaced enemy x2 | restore Lv 95. throwable: Lv 50+ enemy Ninjas can throw it today |
| 17 | 31 | Nagnarok | Sword | 95 / Rare | 50 / Rare | never sold | poach rare swine x1; unplaced enemy x2; move-find rare x1 | restore Lv 95. throwable |
| 18 | 33 | Defender | KnightSword | 92 / Rare | 50 / Rare | never sold | poach rare elder treant x1; story enemy x3; unplaced enemy x4 | restore Lv 92. throwable |
| 19 | 57 | Dragon Rod | Rod | 95 / Rare | 50 / Rare | never sold | poach rare blue dragon x1; story enemy x2; unplaced enemy x3; unplaced trophy x1 | restore Lv 95. not throwable: no gameplay change |
| 20 | 58 | Rod of Faith | Rod | 96 / Rare | 50 / Rare | never sold | unplaced enemy x2; move-find rare x1 | restore Lv 96. Unique; not throwable: no change |
| 21 | 70 | Scorpion Tail | Flail | 90 / Rare | 50 / Rare | never sold | poach rare hydra x1 | restore Lv 90. throwable |
| 22 | 73 | Stoneshooter | Gun | 95 / Rare | 50 / Rare | never sold | poach rare dark behemoth x1; random enemy x1; unplaced enemy x2 | restore Lv 95. not throwable: no change |
| 23 | 74 | Glacial Gun | Gun | 91 / Rare | 50 / Rare | never sold | random enemy x1; story enemy x2; unplaced enemy x5; move-find rare x1 | restore Lv 91. not throwable: no change |
| 24 | 75 | Blaze Gun | Gun | 92 / Rare | 50 / Rare | never sold | random enemy x1; unplaced enemy x8; story enemy x1; move-find rare x1 | restore Lv 92. not throwable: no change |
| 25 | 76 | Blaster | Gun | 93 / Rare | 50 / Rare | never sold | random enemy x1; story enemy x1; unplaced enemy x5; move-find rare x1 | restore Lv 93. not throwable: no change |
| 26 | 98 | Omnilex | Book | 95 / Rare | 50 / Rare | never sold | poach rare greater malboro x1; unplaced enemy x1 | restore Lv 95. throwable |
| 27 | 104 | Holy Lance | Polearm | 95 / Rare | 50 / Rare | never sold | poach sekhret x1; unplaced enemy x3 | restore Lv 95. throwable |
| 28 | 105 | Dragon Whisker | Polearm | 96 / Rare | 50 / Rare | never sold | poach rare red dragon x1; unplaced enemy x4 | restore Lv 96. throwable |
| 29 | 106 | Javelin | Polearm | 97 / Rare | 50 / Rare | never sold | unplaced enemy x3; move-find rare x1 | restore Lv 97. throwable (Unique) |
| 30 | 112 | Ivory Pole | Pole | 95 / Rare | 50 / Rare | never sold | poach rare sekhret x1; unplaced enemy x3 | restore Lv 95. throwable |
| 31 | 114 | Whale Whisker | Pole | 96 / Rare | 50 / Rare | never sold | poach rare tiamat x1 | restore Lv 96. throwable |
| 32 | 116 | Fallingstar Bag | Bag | 81 / Rare | 50 / Rare | never sold | poach rare wild boar x1 | restore Lv 81. not throwable: no change |
| 33 | 121 | Wyrmweave Silk | Cloth | 95 / Rare | 50 / Rare | never sold | poach tiamat x1; unplaced enemy x4 | restore Lv 95. not throwable: no change |
| | | **C. Keep: sold items that lost Rare or got a lower level (normal shop gear)** | | | | | | |
| 34 | 61 | Healing Staff | Staff | 9 / Rare | 9 / - | shop step 4 (vanilla) | shop Chapter1_KillMiluda x1; poach rare dryad x1; story team0 x3; unplaced enemy x2; move-find rare x1 | keep. sold Ch1; not Rare, so enemies of Lv 9+ may wear it |
| 35 | 71 | Romandan Pistol | Gun | 11 / Rare | 11 / - | shop step 7 (vanilla) | shop Chapter2_MeetDraclau x1; random enemy x3; story team0 x1; move-find rare x1 | keep. sold Ch2; enemy auto-gear from Lv 11 |
| 36 | 72 | Mythril Gun | Gun | 15 / Rare | 15 / - | shop step 10 (vanilla) | shop Chapter3_Zalmo x1; poach rare revenant x1; random enemy x3; story enemy x13; story trophy x1; unplaced enemy x13; move-find rare x3 | keep. sold Ch3; enemy auto-gear from Lv 15 |
| 37 | 78 | Knightslayer | Crossbow | 5 / Rare | 5 / - | shop step 4 (vanilla) | shop Chapter1_KillMiluda x1; story enemy x1; unplaced enemy x2; move-find rare x1 | keep. sold Ch1; enemy auto-gear from Lv 5 |
| 38 | 82 | Gastrophetes | Crossbow | 33 / Rare | 33 / - | shop step 14 (vanilla) | shop Chapter4_Bethla x1; random enemy x1; unplaced enemy x5; move-find rare x1 | keep. sold Ch4; enemy auto-gear from Lv 33 |
| 39 | 212 | Winged Boots | Shoes | 50 / Rare | 50 / - | shop step 9 (vanilla) | shop Chapter3_Start x1; unplaced enemy x8; story enemy x1; story trophy x1; move-find rare x1 | keep. sold Ch3; enemy auto-gear from Lv 50 |
| 40 | 213 | Hermes Shoes | Shoes | 30 / Rare | 30 / - | shop step 12 (vanilla) | shop Chapter3_SaveRafa x1; story team0 x2; story enemy x1; unplaced enemy x2; unplaced trophy x1; move-find rare x1 | keep. sold Ch3; enemy auto-gear from Lv 30 |
| 41 | 214 | Red Shoes | Shoes | 40 / Rare | 40 / - | shop step 14 (vanilla) | shop Chapter4_Bethla x1; story team0 x1; unplaced enemy x2; move-find rare x1 | keep. sold Ch4; enemy auto-gear from Lv 40 |
| 42 | 218 | Bracers | Armguard | 60 / - | 50 / - | shop step 12 (vanilla) | shop Chapter3_SaveRafa x1; story team0 x1; unplaced enemy x4; move-find rare x1 | keep. never Rare; enemy auto-gear from Lv 50 instead of 60 |
| 43 | 219 | Reflect Ring | Ring | 50 / Rare | 30 / - | shop step 9 (vanilla) | shop Chapter3_Start x1; unplaced enemy x1; move-find rare x2 | keep. sold Ch3; level 50 -> 30 and not Rare: enemy auto-gear from Lv 30 |
| 44 | 223 | Angel Ring | Ring | 25 / Rare | 25 / - | shop step 13 (vanilla) | shop Chapter4_Start x1; story trophy x1; unplaced enemy x2; move-find rare x2 | keep. sold Ch4; enemy auto-gear from Lv 25 |
| 45 | 115 | Catskin Bag | Bag | 80 / Rare | 50 / Rare | shop step 9 (vanilla) | shop Chapter3_Start x1; poach rare vampire cat x1; unplaced enemy x1; move-find rare x1 | keep. sold Ch3, Rare: level has no effect |
| 46 | 117 | Proudhide Bag | Bag | 82 / Rare | 50 / Rare | shop step 11 (vanilla) | shop Chapter3_MeetVelius x1; poach rare behemoth x1; move-find rare x1 | keep. sold Ch3, Rare: level has no effect |
| 47 | 118 | Hardscale Bag | Bag | 83 / Rare | 50 / Rare | shop step 14 (vanilla) | shop Chapter4_Bethla x1; poach rare dragon x1; unplaced enemy x1; unplaced trophy x1; move-find rare x1 | keep. sold Ch4, Rare: level has no effect |
| 48 | 151 | Diamond Helm | Helmet | 22 / - | 25 / - | shop step 10 (vanilla) | shop Chapter3_Zalmo x1; story enemy x1; unplaced enemy x1; move-find rare x1 | keep. our own 2.x change (22 -> 25), sold Ch3 |
| | | **D. Needs Regabond** | | | | | | |
| 49 | 169 | Hairband | HairAdornment | 50 / Rare | 50 / Rare | Chapter4_KillElmdor | shop Chapter4_KillElmdor x1; poach rare pig x1; story enemy x1; unplaced trophy x1; unplaced enemy x5 | keep sold, or make it an earned item (Legendary rule)?. vanilla never sold; ours sold from Ch4 (after Elmdor), Rare kept |
| 50 | 170 | Barrette | HairAdornment | 51 / Rare | 50 / Rare | Chapter4_KillElmdor | shop Chapter4_KillElmdor x1; poach rare red chocobo x1; story team0 x1; story enemy x1; unplaced enemy x4 | keep sold, or earned?. vanilla never sold; ours sold from Ch4, Rare kept |
| 51 | 171 | Ribbon | HairAdornment | 52 / Rare | 50 / Rare | Chapter4_KillElmdor | shop Chapter4_KillElmdor x1; poach wild boar x1; story team0 x2; unplaced enemy x20 | keep sold, or earned? Ribbon is the strongest status guard. Ribbon: vanilla never sold; ours sold from Ch4, Rare kept |
| 52 | 256 | Materia Blade+ | Sword | 97 / Rare | 50 / Rare | shop step 1 (vanilla) | shop Chapter1_Start x1; move-find rare x1; move-find common x1 | restore 97 and treat as Legendary, or keep?. extended table: Cloud-only sword; level 97 -> 50; where it comes from in our mod is unclear (the source list shows a Ch1 shop entry, which looks like a data quirk) |
| 53 | 260 | Ring of Aptitude | Ring | 51 / Rare | 50 / Rare | shop step 1 (vanilla) | shop Chapter1_Start x1 | keep (51 vs 50 is no change)?. extended table: Ring of Aptitude, level 51 -> 50 (no real change); same unclear shop entry |

## Notes
- **Other differences, not about level or Rare:** 139 Crystal Shield sold from Chapter 3 (Rafa) and 198 Black Garb from
  Chapter 3 start, earlier than vanilla (shop step 14). Left as they are.
- Masamune (46) and Chirijiraden (47) are already back to 95/96 and Rare (2026-12-31); Genji Gloves (216) is vanilla
  level 50 already.
- "Unplaced enemy" in the sources means a battle-file unit the game never places; "story team0" is a guest's gear.
- Applying groups A and B is a level-only change in ItemData.xml and Options/Base (then tools/check_option_bases.py).
