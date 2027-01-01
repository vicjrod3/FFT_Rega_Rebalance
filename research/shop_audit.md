# Shop audit and the last plain gear (2027-01-01)

Regabond: "how are the items looking for where/when they show up in shops? Should any be moved around?" and "we
didn't leave any boring armors did we?"

**Read from:** our `FFTIVC/tables/enhanced/ItemData.xml` (identical to `Options/Base`), `ItemShopsData.xml`,
`ItemEquipBonusData.xml`, `ItemArmorData.xml`, the game exe's item records (read-only: shop step at +10, 16 and up =
never sold) and research/item_sources.tsv. Checked against research/gear_rules.md and the threat table in
research/shields_cloaks.md. Proposals S1.. (shops) and B31.. (plain gear; the bland list ended at B30).

**Built 2027-01-01 (Regabond: "All"):** S2-S9 and B31-B38, commit 2550d13 (tools/bland_build.py: ROWS, SHOP, TEXT;
B38 in StandFast.cs). S1 withdrawn. Untested in game. Enemy-side effects: research/enemy_gear_audit.md.

## 1. What opens when

Count of new items per family at each shop step (Ch1: 1 Start, 2 Igros, 3 Save Elmdor, 4 Kill Miluda; Ch2: 5 Start,
6 Save Ovelia, 7 Meet Draclau, 8 Save Agrias; Ch3: 9 Start, 10 Zalmo, 11 Meet Velius, 12 Save Rafa; Ch4: 13 Start,
14 Bethla, 15 Kill Elmdor).

| Family | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Knife | 1 | 1 | 1 | 1 | . | 1 | . | . | . | 1 | 1 | 1 | . | 1 | . |
| Ninja Blade | . | . | . | . | . | . | . | . | 1 | 1 | 1 | 1 | 1 | . | . |
| Sword | 1 | 1 | 1 | 1 | 1 | 1 | . | . | 1 | 1 | 1 | 1 | 1 | 1 | . |
| Katana | . | . | . | . | . | . | 2 | 1 | 1 | 1 | . | 1 | 1 | 1 | . |
| Axe | . | . | . | 1 | . | . | 1 | . | . | 1 | . | . | . | . | . |
| Rod | 1 | . | 3 | . | . | 1 | . | . | . | . | 1 | . | . | . | . |
| Staff | 1 | . | 1 | 1 | . | 1 | . | 1 | . | . | 1 | . | . | . | . |
| Flail | . | . | . | . | . | . | . | 1 | . | 1 | . | 1 | . | . | . |
| Gun | . | . | . | . | . | . | 1 | . | . | 1 | . | . | . | . | . |
| Crossbow | 1 | . | . | 1 | . | . | 1 | . | 1 | . | 1 | . | . | 1 | . |
| Bow | . | . | 1 | 1 | 1 | . | 1 | . | 1 | . | 1 | . | . | 1 | . |
| Instrument | . | . | . | . | . | . | 1 | . | . | . | 1 | . | . | . | . |
| Book | . | . | . | . | . | . | 1 | . | . | 1 | 1 | . | . | . | . |
| Polearm | . | . | . | . | 1 | . | 1 | . | 1 | . | 1 | . | . | 1 | . |
| Pole | . | . | . | . | . | 1 | 1 | . | 1 | 1 | 1 | . | . | 1 | . |
| Bag | . | . | . | . | . | . | . | . | 1 | . | 1 | . | . | 1 | . |
| Cloth | . | . | . | . | . | . | . | . | . | 1 | . | 1 | . | . | . |
| Shield | 1 | . | 1 | 1 | 1 | 1 | 1 | . | 2 | 1 | 1 | 1 | 1 | . | . |
| Helmet | 1 | 1 | 1 | . | 1 | 1 | 1 | 1 | . | 1 | . | 2 | . | 1 | . |
| Hat | 1 | 1 | 1 | . | 1 | 1 | 1 | . | 1 | 1 | 1 | 1 | . | 1 | 1 |
| Hair adornment | . | . | . | . | . | . | . | . | . | . | . | . | . | . | 2 |
| Armour | 1 | 1 | 1 | 1 | 1 | 1 | 1 | . | . | 1 | . | 1 | 1 | 2 | . |
| Clothing | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | . | 1 | . | . |
| Robe | . | . | 1 | 1 | . | . | 1 | . | . | 1 | 1 | 1 | . | 1 | . |
| Shoes | . | 1 | . | . | 1 | . | 1 | . | 1 | 1 | . | 1 | . | 1 | . |
| Armguard | . | . | . | . | . | 1 | . | . | 1 | . | . | 1 | . | . | . |
| Ring | . | . | . | . | . | . | 1 | . | 1 | . | 1 | . | 1 | . | . |
| Armlet | . | . | . | . | . | . | 1 | 1 | 1 | 1 | 1 | . | . | . | . |
| Cloak | . | . | 1 | . | 1 | . | 1 | . | . | 1 | . | 1 | . | 1 | . |

Consumables: Potion, Ether, Antidote, Oil Flask, Phoenix Down at Ch1 Start; Gold Needle at Igros; High Potion, Lion's
Heart, Saint's Candle, Ash of Doubt, Hare's Foot, Holy Water at Ch2 Start; Remedy at Draclau; High Ether at Velius.
Bombs all at Draclau; Shuriken Ch2 Start, Fuma Zalmo, Yagyu Ch4 Start.

**What's fine:**
- Legendary items are all unsold: the Genji set (won from Elmdor), the Ribbon (Riovanes Castle Roof), Masamune,
  Chirijiraden, the knight swords, Zeus Mace, Staff of the Magi, Yoichi and Perseus Bow, Kaiser and Venetian Shield,
  Grand Helm, Maximillian, Lordly Robe, Invisibility Cloak, Escutcheon II. Every unsold item has a placed source
  (poach, story enemy, trophy, random enemy or Move-Find). The Materia Blade comes with Cloud.
- Flat gear holds: all helmets are HP 16 (Barbut 18), armour 36, clothing 23, robes 16, hats 10 (Genji and Onion are
  the Legendary steps). A later shop item is a different item, not a stronger one.
- Sword, knife, katana, crossbow, bow, pole and polearm users get something new in each chapter.

## 2. Flags

### Defensive traits that come before their threat (rule: chapters introduce mechanics)
Charm is a Ch1 threat, not Ch3 as in the shields_cloaks.md table: Thieves' Steal Heart inflicts it.
| Item | Sold from | Trait | Threat first seen |
|---|---|---|---|
| Red Hood | Ch1 Save Elmdor | immune Vampire (same row as the Vampire Cape, Ch3 Save Rafa) | Ch3 |
| Protect Ring | Ch2 Draclau | always Protect, immune Sleep | beats the Diamond family (Protect at battle start, Ch3 Zalmo/Velius) a chapter early |
| Iron Helm, Silken Robe | Ch1 | immune Sleep | Ch2 (Oracles). Approved 2026-12-31 (B8e and the Iron Helm); listed only |

### Same trait, a chapter apart
- Crystal Helm (Ch4 Bethla) and Crystal Shield (Ch3 Save Rafa) share row 63, immune Stone. Petrify is a Ch2 threat.

### Gaps (a weapon type with nothing new for a long stretch)
- **Guns:** Romandan Pistol (Ch2 Draclau) and Mythril Gun (Ch3 Zalmo), then nothing for 5 steps. Glacial Gun, Blaze Gun
  and Blaster are never sold (Rare; a random-enemy steal and one Move-Find each). They aren't Legendary in tools/item_tiers.py.
- **Axes:** 3 sold, the last at Ch3 Zalmo. The only other axes are WotL (Golden Axe, Francisca): not sold with the
  WotL shop option on Never.
- **Instruments:** 2 sold (Draclau, Velius). The Faerie Harp (Lv 36, Rare) is a rare poach from a Treant only.
- **Rods and staves:** nothing new after Ch3 Velius. Dragon Rod is a rare Blue Dragon poach; Rod of Faith and Staff of
  the Magi are Unique.
- **Ninja Blade:** first at Ch3 Start. A Ninja can be unlocked in Ch2 and uses knives until then.
- **Hair adornments:** only the Hairband and Barrette at Ch4 Kill Elmdor (women's headgear; hats cover the rest).

### Leftovers and notes (no gameplay effect)
- `ItemShopsData.xml` still lists Masamune and Chirijiraden in SalGhidos, Warjilis and Dorter (the katana towns). They
  are never sold (shop step 20), so the rows do nothing.
- Healing Staff is sold in 8 towns from Ch1 Kill Miluda at 930 gil; Elixir in 15 towns. Both on purpose.
- The **WotL shops option** (default Never) sells all 40 WotL items at Ch4 Start when set to Late game. Those are
  Legendary (id 261+), so that option breaks the "Legendary not sold" rule by design. With Never, WotL gear only comes
  from the 9 routed Move-Find tiles and Tynar Rouge in a first run: Rendezvous spoils need a cleared game.
- Catskin, Proudhide and Hardscale Bag and the Blood Sword are Rare and sold. Rare only stops enemies from wearing them.

## 3. Shop proposals

| # | Item | From | To | Why |
|---|---|---|---|---|
| S1 | Plumed Hat | immune Charm | **withdrawn** (Regabond 2027-01-01: "Steal Heart counts as Charm, right?") | Steal Heart inflicts Charm, and enemy Thieves have it from Ch1 (GenderLocks makes it work on either gender). So Charm is a Ch1 threat and the hat's timing is right |
| S2 | Red Hood | immune Vampire (row 67, shared with the Vampire Cape) | halves Fire (own row) | Vampire is a Ch3 threat; Black Mages cast Fire from Ch1. A red hood against fire; no other Ch1 item halves an element |
| S3 | Protect Ring | Chapter2_MeetDraclau | Chapter3_SaveRafa | Permanent Protect comes after the Diamond pieces (battle-start Protect) |
| S4 | Crystal Helm | Chapter4_Bethla | Chapter3_SaveRafa | Same time as the Crystal Shield; Stone is a Ch2 threat |
| S5 | Glacial Gun, Blaze Gun, Blaster | never sold | Ch3 Save Rafa, Ch4 Start, Ch4 Bethla | Guns go 5 steps without a new item. They stay Rare and keep their level; Lv 91-93 only matters to enemy gear |
| S6 | Faerie Harp | never sold | Chapter4_Bethla | A third instrument for Bards; not Legendary |
| S7 | Ninja Blade | Chapter3_Start | Chapter2_SaveAgrias | A Ninja unlocked in Ch2 gets a blade the same chapter |
| S8 | Masamune, Chirijiraden | 3 towns in ItemShopsData.xml | rows removed | Cleanup only |
| S9 | Dragon Rod | never sold | Chapter4_Bethla | Optional: mages get a Ch4 item. Rare Blue Dragon poach today |

## 4. Plain and stat-only gear ("boring armours")

Checked every shield, helmet, hat, armour, clothing, robe and accessory: its bonus row (table) and the code traits
(GearEffects: Linen Cuirass no Move -1; item evasion on Chainmail +5% and Mythril Armor magic +8%; Materia Blade MP;
Genji Gloves Dual Wield). Evasion and HP alone don't count as a trait.

### Plain by design (approved, nothing to do)
Escutcheon, Bronze Shield, Leather Helm, Bronze Helm, Leather Cap, Leather Armor, Bronze Armor, Clothing, Hempen Robe,
Shoulder Cape, Leather Cloak: early, one of a kind, higher evasion under the value budget. Escutcheon II (50/0, the
pure blocking shield) is unsold. Barbut (HP 18) and Headgear (PA +1), Green Beret (Speed +1), Jujitsu Gi (PA +1) and
Power Garb (PA +2) were approved as they are (B5c, B8a, B8b, B8c). Boots giving only Move or Jump (Battle, Spiked,
Germinas, Red Shoes) count as a mechanic.

### Still stat-only and never reviewed
| Item | Slot, shop | Today | Problem |
|---|---|---|---|
| Bracers | armguard, Ch3 Save Rafa | PA +1 (row 9) | Same as the Power Gauntlets since B8c cut it from PA +2 |
| Power Gauntlets | armguard, Ch2 Save Ovelia | PA +1 (row 9) | The plain PA accessory: keep as is |
| Circlet | helmet, Ch3 Save Rafa | PA +1 (row 9) | Fourth PA +1-only piece (with Headgear, Jujitsu Gi, the gauntlets) |
| Wizard's Hat | hat, Ch2 Save Ovelia | MA +1 (row 1) | MA only; the Mythril pieces have MA +1 by family rule, this one has no family |
| Wizard's Robe | robe, Ch2 Draclau | MA +1 (row 1) | Only robe without a trait |
| Magepower Gloves | armguard, Ch3 Start | MA +1 (row 1) | MA only |
| Mage's Cloak | cloak, Ch2 Draclau | MA +1 (row 1) | The plain MA cloak: keep as is (the cloak budget pays for the MA) |
| Celebrant's Miter | hat, Ch3 Zalmo | MA +2 (row 14) | MA only |
| Diamond Bracelet | armlet, Ch2 Save Agrias | PA +1, MA +1 (row 10) | Stats only, and outside the Diamond family (Diamond = Protect) |
| Carabineer Mail | armour, Ch4 Start | immune Immobilize (row 78) | Same as the Adamant Vest (Ch2), same body slot |

### Proposals (continuing the bland list)
Every trait below is checked against research/gear_rules.md: the threat is out by the item's chapter; no Protect
outside Diamond, no Shell outside Platinum, no Dark resist or Faith outside Gold; each item gets its own bonus row
(rows 106-254 are free; a shared row is never edited for one item). Dropping PA or MA from a piece can only lower the
best stacks (caps PA +5, MA +7, Speed +3); no proposal adds PA, MA or Speed.

| # | Item | From | To | Kind | Rule check |
|---|---|---|---|---|---|
| B31 | Bracers | PA +1 | PA +1, immune Disable | table | Disable is a Ch2 threat (arm guard); PA unchanged |
| B32 | Circlet | PA +1 | MA +1, immune Charm | table | Charm is out from Ch1 (Steal Heart), so a Ch3 helm is in time. Helm MA +1 matches the Mythril Helm, so the best MA stack stays +7; PA stack can only drop |
| B33 | Wizard's Hat | MA +1 | MA +1, immune Toad | table | Toad is a Black Magick spell (Ch2). MA unchanged |
| B34 | Wizard's Robe | MA +1 | MA +1, immune Berserk | table | Berserk takes a mage's turns away; Ch2. Robe budget: evasion may drop a point |
| B35 | Magepower Gloves | MA +1 | MA +1, immune Silence | table | Silence is Ch2 (Oracles). Other Silence pieces are shields and clothes, not accessories |
| B36 | Celebrant's Miter | MA +2 | MA +2, immune Undead | table | A priest's miter; Undead comes with the Ch3 undead and Lucavi. MA unchanged |
| B37 | Diamond Bracelet | PA +1, MA +1 | Protect at battle start | table | Joins the Diamond family (Protect). Removes PA/MA: stacks can only drop |
| B38 | Carabineer Mail | immune Immobilize | immune Immobilize, can't be knocked back | code (StandFast, the same check as Rush's knockback) | A rider's heavy mail; no stats. The Adamant Vest keeps plain Immobilize |

Kept plain on purpose: Power Gauntlets (PA), Mage's Cloak (MA), Green Beret (Speed), so each stat still has one
simple piece.

### Twins that remain (same trait in different slots; listed, no proposal)
Sleep: Iron Helm, Silken Robe, Elven Cloak (row 61). Blind: Buckler, Close Helmet (row 76). Float: Winged Boots,
Featherweave Cloak (row 74). Silence: Mythril Shield, Wizard Clothing (row 59). Crystal (Stone) and Diamond (Protect)
pieces share rows by family rule.

Prices (2027-01-01, after "prices and descriptions have been updated?"): Glacial Gun 9000, Blaze Gun 11500, Blaster 14000 (were the unsold placeholder 10); Featherweave Cloak 9800 -> 1500 and Magick Ring 3800 -> 2600 (Optimize sorts accessories by price). tools/bland_build.py PRICE.
Invisibility Cloak 10 -> 3000 (2027-01-01) so Optimize can pick it; Cursed Ring stays 10.
