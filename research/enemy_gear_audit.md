# Enemy gear audit and Optimize Equipment (2027-01-01)

Regabond: "there's story characters (and random encounter enemies) who wear these things and others we have changed.
... did you notice any item combinations and chapter timings being a potential problem?" and "how does the 'Optimize
Equipment' feature work? In vanilla it would always try to equip Float boots".

**Read from:** research/data/encounters.tsv (the ENTD dump: story units' fixed gear), src/RegabondMod/StoryLoadoutsData.cs
(our story loadouts), HardMode.cs (champions copy a battle's own job, no gear), our item tables after the shop_audit
build (commit 2550d13), and the game exe read-only with skeewirt/fft-tic-reference (CC BY 4.0): UnitWork_PickStartingItem,
Inventory_BuildEquipList, sub_1402875A4, sub_14028B180, sub_14028B354, Item_GetMenuField. **Nothing changed.**
Proposals are EG1.. (enemy gear) and OE1.. (Optimize).

## 1. How enemies get their gear

- **Story units** with a fixed item keep it (Elmdor's Genji set, Wiegraf's Diamond set and so on).
- **Every slot marked "auto"** (random battles, most story generics, Hard champions) uses UnitWork_PickStartingItem:
  - it scans the slot's item ids in order;
  - it skips Rare items, items above the unit's level and items the job can't wear;
  - the list restarts at each item whose level is higher than any seen so far, and the later items at or below that
    level are added after it;
  - one item from the list is picked at random.
- **Only the item level (RequiredLevel) matters, never the shop step.** So the shop moves in shop_audit.md don't change
  what enemies wear. Level and Rare do.
- **Enemy levels by story step** (from the battle tables): Ch1 1-9, Ch2 Start 10, Draclau 13, Agrias 16, Ch3 Start 20,
  Zalmo 23, Velius 26, Rafa 29, Ch4 Start 33, Bethla 35, Kill Elmdor 41.

### What auto-equipped enemies wear by level (simulated from our tables)
| Level | Armour (Knights etc.) | Shield | Helmet | Hat | Robe | Clothing | Accessory (random from) |
|---|---|---|---|---|---|---|---|
| 10-14 | Chainmail, Mythril Armor | Round Shield | Barbut | Headgear | Silken Robe | Mythril Vest | Battle Boots, Shoulder Cape |
| 15-21 | Plate Mail, Golden Armor | Golden Shield | Golden Helm, Close Helmet | Wizard's Hat, Green Beret | Wizard's Robe | Wizard Clothing, Brigandine | + Spiked Boots, Power Gauntlets, Leather Cloak (Lv 20) |
| 22-25 | **Diamond Armor** (Protect at start) | Aegis (always Shell), then **Diamond** | **Diamond / Platinum Helm** | Headband, Celebrant's Miter | Wizard's Robe | Power Garb | **Protect Ring, Magick Ring (Shell), Angel Ring (Reraise)**, Jade, Japa Mala, Nu Khai, Guardian, 2 cloaks |
| 26-29 | **Platinum Armor** (always Shell) | Diamond, then Platinum (Shell at start) | Crystal Helm, Circlet | Black Cowl | Wizard's Robe | Power Garb | the same, + Diamond Bracelet (Protect at start) at 26 |
| 30-39 | **Carabineer Mail** (no knockback) | Platinum Shield | Circlet, Crystal Helm | Black Cowl, Gold Hairpin | White Robe, Black Robe | Gaia Gear | + Germinas, Hermes, Reflect Ring, Mage's Cloak; Magepower Gloves at 35 |
| 40-49 | Crystal Mail (immune Stone, Doom) | Crystal Shield | Circlet, Crystal Helm | Lambent Hat | Luminous Robe | Black Garb (immune Stop) | + Red Shoes, Elven Cloak |
| 50+ | Crystal Mail | Crystal Shield | Circlet, Crystal Helm | Thief's Cap | Luminous Robe | Black Garb | + Winged Boots, Bracers, Vampire Cape, Featherweave Cloak (Float) |

Rare items never show up here: the Genji set, Masamune, the Legendary weapons, Stoneshooter, the elemental guns,
Rubber Boots, the perfumes, Ribbon, Hairband and Barrette.

### Timing against the shops
Measured in story steps (an item counts as "ahead" when enemies have it 2+ steps before players can buy it):
- **Angel Ring:** enemies from Lv 25 (Ch3 Velius); sold from Ch4 Start, 2 steps later.
- Weapons run 1-3 steps ahead, as in vanilla (Ninja Blade, Kunai, Kodachi, Ashura, Iron Flail, Shuriken and bombs 3-6).
  That's the game's way of previewing gear you can Steal.
- Everything else (armour, shields, helmets, hats, robes and the other accessories) reaches enemies at most one step
  before or after the shops.

## 2. Flags

### The Ch3 Protect/Shell wave on armoured generics
Our material families gave Diamond = Protect and Platinum = Shell, so auto gear now hands them out:
- Lv 22-25 Knights, Lancers and the like: Diamond Armor (Protect at battle start). From Lv 25 the Diamond Helm and
  Diamond Shield stack the same Protect.
- Lv 26-29: Platinum Armor (**always** Shell), plus the Diamond Shield (Protect at start).
- Lv 22-24 shield users may get the Aegis Shield (**always** Shell).
- Lv 25-29 accessories: about 1 in 3 of the picks is Protect Ring, Magick Ring (always Shell) or Angel Ring (Reraise).

So almost every armoured generic in Ch3 Velius-Rafa starts with Protect, many also with Shell. It fits the longer-fight
goal, but it's a jump in one chapter.

### Story units
| Battle | Unit | Gear | Effect now |
|---|---|---|---|
| 432 Riovanes (the 1-on-1 with Ramza) | Wiegraf, White Knight L28 | Diamond Helm, Armor, Bracelet, Shield, Diamond Sword | **Protect at battle start** (Diamond family; the Bracelet now adds the same). He lost PA +1, MA +1 from the Bracelet |
| 423 Vaults 3rd | Izlude L26 | Platinum Armor, Golden Shield, Platinum Sword | **always Shell** (Platinum family), halves Dark |
| 461 Mullonde | Divine Knight L45 | Platinum Helm, Platinum Armor, Diamond Bracelet, Platinum Shield | always Shell, Protect at start, halves Holy |
| 435, 443 | Meliadoul | Circlet (now immune Charm), Carabineer Mail (now no knockback), Aegis Shield / Platinum Shield, Chantage (Bervenia) | Shell; can't be knocked back; Regen and Reraise at Bervenia (vanilla) |
| 459 Eagrose | Dycedarg L43 | Circlet, Carabineer Mail, Power Gauntlets, Aegis Shield | always Shell, no knockback, immune Charm |
| 420 / 445 | Zalmo | Wizard's Hat (now immune Toad), White Robe, Elven Cloak; later Celebrant's Miter (now immune Undead) | small |
| 424, 428 | loadout mages | Magepower Gloves (now immune Silence), Wizard's Robe (now immune Berserk) | Silence and Berserk don't land on those units |
| 414 Golgollada | Gafgarion | trophy: Protect Ring | one early ring in Ch2 (the shop now opens in Ch3 Rafa; a Ch2 Elder Treant poach also gives it) |

### Status tricks lost on generics (from the B build)
- Wizard's Robe is the only robe from Lv 11 to 29, so every robed generic mage in Ch2-3 is now **immune Berserk**.
- Wizard's Hat is the only hat at Lv 13-15, so hat-wearing Ch2 generics are **immune Toad**.
- Circlet or Crystal Helm (50/50) on helmet generics from Lv 29: half of them are **immune Charm**.
- None of these cancels a trick our battle plans rely on (research/battle_audit.md has no Berserk, Toad or Charm lesson),
  but they make those spells weaker against generics.

### Checked, no problem
- **Dual Wield gloves:** the Genji Gloves are Rare; only Elmdor wears them (456).
- **Stoneshooter** (immobilize) and the elemental guns are Rare: fixed story gear only (Germinas random battle 106,
  Balk 439/447, 331, 464).
- **Stacking caps:** the fixed story loadouts read here have at most two stat pieces each (for example Kletian: Zeus Mace
  and Lambent Hat), well under PA +5, MA +7, Speed +3; auto gear can't combine more than one piece per slot either.
- **Legendary on bosses:** Folmarv's Save the Queen and Kaiser Shield, Kletian's Zeus Mace and Elmdor's Masamune are the
  intended steal or award sources (research/legendary_sources.md). Elmdor has Safeguard.
- **Item evasion** (ItemEvasion.txt: Chainmail +5%, Mythril Armor +8% magic, clothes and robes) applies to enemies the same
  way. It's small and doesn't stack past one body item.

## 3. Enemy gear proposals

| # | What | From | To | Why |
|---|---|---|---|---|
| EG1 | Platinum Armor and Aegis Shield (the "always Shell" pieces) | auto-equipped by generics at Lv 22-29 | Rare (story units keep theirs; still sold) | Keeps permanent Shell off every Ch3 knight; battle-start Protect/Shell from Diamond and the Platinum Shield stays |
| EG2 | Angel Ring | generics from Lv 25 (Ch3 Velius) | Rare | Reraise on random enemies 2 steps before players can buy it |
| EG3 | Wiegraf's duel (432) | Diamond Helm, Armor, Shield: Protect at start | **a:** keep (a harder duel); **b:** Bracelet → Power Gauntlets (back to PA +1 like before, Protect unchanged); **c:** Helm → Close Helmet, Armor → Plate Mail, Shield → Golden Shield (no Protect) | The solo fight is tuned around Ramza alone; Protect cuts his damage by a third |
| EG4 | Izlude (423) | Platinum Armor: always Shell | **a:** keep; **b:** Golden Armor (boosts Holy, no Shell) | Shell on a mid-Ch3 boss halves the party's magic |
| EG5 | Carabineer Mail | generics Lv 30-39 can't be knocked back | **a:** keep; **b:** Rare | Flails, Vesper and Rush knockback lose their target in that range |
| EG6 | Protect Ring | Gafgarion's trophy (Ch2) and a common Elder Treant poach | keep (one early reward; the poach needs a Ch3+ monster) | Listed so the S3 move isn't a surprise |

Rare only stops auto gear. Shops, trophies and fixed story gear are untouched.

## 4. How Optimize Equipment works

- **Same comparator everywhere:** Optimize, a job change and the Outfitter's Optimal Fitting all sort the candidates with
  sub_14028B180 and take the first item per slot.
- **Candidates:** items you own (inventory count) that the job may equip. Rare doesn't matter here.
- **Sort order (the field list at 0x140789278):** field 2, then field 0, then field 1, then the item id. Higher comes first.
  - **Field 2** is the number the item list shows (Item_GetMenuField):
    - weapons: WP;
    - shields: physical evasion;
    - helmets, hats, armour, clothes, robes: HP;
    - **accessories: the item's level**, because the list has no other number for them.
  - **Field 0** is the equip type byte. For accessories cloaks (30) beat armlets (29), rings (28), armguards (27) and
    shoes (26).
  - **Field 1** is the price.
- **Why Float boots win:**
  - Winged Boots are level 50, the top accessory level, yet sold from Ch3 Start for 800 gil.
  - From Ch3 Start until you own the Bracers (Ch3 Rafa, also level 50) or the Featherweave Cloak (Ch4, level 50, also
    Float), Optimize always puts on Float.
  - Nothing about what the item does counts.
- **What it ignores:** all traits (immunities, Protect, elements), our item evasion (ItemEvasion.txt), code traits such as
  Dual Wield or no knockback, and MA/PA/Speed.
- **Since gear is flat now,** helmets (HP 16), armour (36), clothes (23) and robes (16) all tie on field 2:
  - Optimize falls through to the type byte and then the **price**, so it puts on the most expensive item of the best type.
  - Shields go by physical evasion alone, so the Escutcheon II (50/0) or the Bronze Shield (40/10) beat the Aegis or the
    Crystal Shield.
- **Enemies don't use this.** Auto gear is the level-based random pick in section 1.

## 5. Optimize proposals

| # | What | How | Cost |
|---|---|---|---|
| OE1 | Score table for Optimize | Hook the sort-key helper (sub_14028B354) only for field 2 and return our own value per item from a small file (OptimizeScore.txt). The value starts from price and gets a bump for traits, a Regabond-reviewed list. It runs only when a menu sorts (Optimize, job change, Optimal Fitting, the equip list sort), so nothing runs per frame | code, one hook; also changes the equip list's own sort by that field |
| OE2 | Price as the accessory key (no table) | The same hook, but accessories use the price instead of the level; armour, helmets and shields keep the game's field | code, smaller; prices already scale with usefulness (Winged Boots 800 vs Angel Ring, Bracers 8,350) |
| OE3 | Re-level accessories (no code) | Winged Boots level 50 → 30, Featherweave Cloak 50 → 44 | Also changes enemy auto gear: Float shows up on generics from Lv 30. Not recommended |
| OE4 | Keep the current accessory on a tie | Part of OE1/OE2: an item already worn wins when its score ties | code, inside the same hook |

Recommendation: OE2 with OE4 now (small, predictable); OE1 if you want Optimize to know traits.

## 6. Less Protect and Shell (Regabond 2027-01-01: "We likely need less protect and shell available")

**Permanent vs battle start:** "always" (innate) Protect/Shell never ends and Dispel can't remove it. "At battle start"
is the normal status: it runs out on the game's timer and Dispel Magic (Mystic, Ch2) or the Dark Knight's Dispel removes
it, so it falls off mid-fight as the design goal wants.

### Every source today
| Source | Kind | Protect / Shell | When players get it | Auto-equipped by generics |
|---|---|---|---|---|
| Diamond Armor | body | Protect at start | Ch3 Zalmo | Lv 22-25 armour wearers |
| Diamond Helm | head | Protect at start | Ch3 Zalmo | Lv 25-26 helmets |
| Diamond Shield | shield | Protect at start | Ch3 Velius | Lv 25-28 shields |
| Diamond Bracelet (B37, today) | accessory | Protect at start | Ch2 Save Agrias | Lv 26+ accessory pool |
| Kiyomori | katana | Protect at start (shares the Diamond bonus row 82) | Ch3 Save Rafa | Lv 27+ Samurai |
| Protect Ring | accessory | **always Protect** | Ch3 Save Rafa (Gafgarion trophy Ch2) | Lv 25+ accessory pool |
| Aegis Shield | shield | **always Shell** | Ch3 Zalmo | Lv 22-24 shields |
| Platinum Armor | body | **always Shell** | Ch3 Save Rafa | Lv 26-29 armour wearers |
| Magick Ring | accessory | **always Shell** | Ch3 Velius | Lv 25+ accessory pool |
| Platinum Shield | shield | Shell at start | Ch4 Start | Lv 29-35 shields |
| Maximillian, Lordly Robe | body | always Protect (+ always Shell) | Legendary, not sold | no (Rare) |
| Vanguard Helm, Gungnir (WotL) | head, spear | always Protect | Legendary (WotL) | no |
| Tynar Rouge, perfumes | accessory | Tynar Rouge: Protect, Shell | Legendary / poach | no (Rare) |
| White Magicks Protect, Protectja, Shell, Shellja | spells | timed status (Faith-based hit) | White Mage, Ch1 | story and random White Mages |
| Kiyomori's Draw Out | Samurai skill | Protect + Shell on allies, timed | Samurai, Ch2+ | enemy Samurai |
| Geomancer innate (ours) | on rock / wood ground | Protect / Shell until its next turn | Geomancer | enemy Geomancers |

Counterplay: Dispel Magic (Mystic), the Dark Knight's Dispel (WotL), Break-type skills (Shell halves magic only; Protect
only physical).

### Proposals
| # | What | From | To | Effect |
|---|---|---|---|---|
| PS1 | Diamond Bracelet | Protect at start (B37, today) | halves Earth (the Diamond Sword's trait) | Undo today's extra source |
| PS2 | Diamond Helm, Diamond Shield | Protect at start | Helm immune Confuse (its vanilla trait), Shield halves Earth (its old trait); Protect stays on the Diamond Armor only | Narrows the "Diamond = Protect" rule to the armour |
| PS3 | Kiyomori | Protect at start (row 82 shared) | no equip bonus (own row 0) | Its Draw Out already gives Protect/Shell |
| PS4 | Protect Ring, Aegis Shield, Magick Ring, Platinum Armor | always | at battle start | Nothing permanent below Legendary; all of it runs out and can be dispelled |
| PS5 | Diamond Armor/Helm/Shield, Platinum Armor/Shield, Aegis Shield, Protect Ring, Magick Ring, Angel Ring | auto gear for generics | Rare (shops, trophies and story units unchanged) | Random enemies stop starting with Protect/Shell/Reraise; replaces EG1, EG2 |
| PS6 | Platinum Armor | Shell | magic evasion +10% (item evasion file) | Platinum stays anti-magic without a second Shell piece |
| PS7 | Magick Ring | always Shell, immune Silence, Berserk | immune Silence, Berserk, magic evasion 15 (keeps its evasion) | One Shell item per tier |

**Result with PS1-PS7:** the only Protect item is the Diamond Armor (Ch3 Zalmo) plus the Protect Ring (Ch3 Save Rafa),
both at battle start. The only Shell items are the Aegis Shield (Ch3 Zalmo) and the Platinum Shield (Ch4), both at battle
start. Legendary gear keeps permanent ones. Spells, Draw Out and the Geomancer ground stay as they are.

**Recommended:** PS1, PS3, PS4, PS5. Then PS2, PS6 and PS7 if the player side should also have fewer.

### Built 2027-01-01 (untested)
Regabond's picks: "OE2 and OE4", "Ps1, yes", "PS2, yes", "yes to ps3, ps4, and ps7", "PS8 should replace, make the sword
deal Earth damage instead", "EG4, give him different armor"; Platinum Armor keeps its battle-start Shell (PS6 not built).
- OE2/OE4: src/RegabondMod/OptimizeGear.cs (hooks the sort key sub_14028B354 and the party pick sub_1402875A4; only runs
  when a menu sorts). Accessories sort by price x 2, the worn one +1. The equip list's accessory order follows the same key.
  Off with Tests\nooptimize.txt.
- PS1, PS2, PS3, PS4, PS7, PS8: tools/bland_build.py (rows, Diamond Sword Earth element, text), tools/shields_cloaks.py
  (Diamond Shield 1 point, 32/6 -> 37/7; Aegis Shield 2 points, 4/28 -> 6/32). New rows 127 (boosts Earth), 128 (Protect at
  start, immune Sleep), 129 (immune Silence, Berserk). Row 82 (Protect at start) has no item left.
- EG4b: src/RegabondMod/EnemyLevels.cs Gear list: ENTD 423 slot 0 byte 19 (body) 180 -> 178 Golden Armor; trophy 178.
- Not built: PS5 (Regabond: random enemies should have these sometimes; a chance-based PS5b is being looked at), PS6,
  EG1-EG3, EG5, EG6.

Left after the batch: Protect items = Protect Ring (battle start) + Legendary; Shell items = Aegis Shield, Platinum Armor,
Platinum Shield (all battle start) + Legendary (Ragnarok, Akademy Tunic keep always Shell on row 46; Save the Queen keeps
always Protect).

## 7. PS5b: random enemies keep Protect/Shell gear only sometimes (built 2027-01-01, untested)
Regabond 2027-01-01: "PS5, we want random enemies to have these sometimes." So no Rare flag; a chance instead.

**What Rare does (TIC reference, UnitWork_PickStartingItem / UnitWork_ApplyStartingEquipment):** only the game's level
picker checks it. The picker runs for a slot whose battle-entry byte is 0xFE ("the game picks"): generic enemies in random
and story battles, story units that leave a slot open (Izlude's helmet), and the Tactician champion (its gear is set to
0xFE). A slot with a fixed item id (story bosses' gear, our EnemyLevels Gear and Trophy edits) is used as it is, Rare or
not. Monsters never pick. Optimize (sub_1402875A4) doesn't check Rare either, and the shops go by the shop step.

**Hook (battle setup only):**
- UnitWork_ApplyStartingEquipment 0x140277564 (args: work, battle entry): remember the entry while it runs, so the
  pick knows whether the unit is a generic (entry byte 2 = 0xFE/0xFF) and whether it is the champion (level byte =
  party + 3 before the shift).
- UnitWork_PickStartingItem 0x140277F10 (work, kind, weapon flags, category): call the original; when the answer is in the
  list (Protect Ring 220, Aegis Shield 136, Platinum Armor 180, Platinum Shield 138, Angel Ring 223) and the unit is a
  generic, keep it at the chance, else call the original again (up to 4 times) for an item not in the list; if every try
  gives a listed item, keep the last (no empty slot).
- Runs about 5 times per generic unit while a battle loads. No per-frame work, no text. Tests\nops5b.txt off.
- Effort: one new file (about 90 lines), like OptimizeGear.cs.

**Suggested chance:** 1 in 4 (25%) for generics, always for the champion. Effect at Lv 26-29 (armour wearers get
Platinum Armor almost every time today): about 1 armoured generic in 4 starts with Shell instead of nearly all; ring
Protect/Reraise drops from about 1 accessory in 3 to about 1 in 12. Named units keep their picks.

**Built** (Regabond: "1 in 4, champions always"; EG5 Carabineer Mail stays out): src/RegabondMod/EnemyGearChance.cs.
Instead of blind rerolls, a failed roll asks the game once more with the five items flagged Rare for that call (the
game's own skip flag, restored right after), so the unit gets exactly the next item the game would have given; if
nothing else fits, the first pick stays. Tests\nops5b.txt turns it off; with Logs\enable.txt each swap is logged.

Decided 2027-01-01 (Regabond: "keeping them as legendary perks is good"): the permanent Protect/Shell on Legendary and WotL gear (Save the Queen, Ragnarok, Akademy Tunic, Maximillian, Lordly Robe, Vanguard Helm, Gungnir) stays.
