# Bland-list build (2026-12-31)

*(tools/bland_build.py plus code in GearEffects, WeaponHooks and DamageCore; untested)*

Regabond answered the bland list on 2026-12-31. A blank response means approved; his own answers are quoted.

Later rules win over the older B rows (research/gear_rules.md). Every conflict is listed below with the rule that
changed it.

## Conflicts resolved

| Ref | Original proposal | Regabond's response | Built | Rule that changed it |
|---|---|---|---|---|
| B1a | Materia Blade: MA +2 and immune Stop, or MA +3 | "MA +1 +30 MP" | MA +1 (table) and max MP +30 (code, GearEffects; a unit at full MP stays full) | none |
| B1c | Francisca: cleave hits both side tiles at full damage | "How is thrown handled? No cleave if thrown." | Full damage on the side tiles of its melee Attack. Throw is an ability, not the weapon Attack, so it never cleaves (the cleave hooks only take class 8, the weapon Attack). | none |
| B1d | Golden Axe: Reraise at battle start | "You had mentioned using Holy damage for this instead?" | Already Holy attacks (Gold family); Reraise dropped | Gold family |
| B1e | Orochi: Water, 19% Poison | approved | Water element, 19% Poison; formula set to 1 (it was WotL's formula 6 with Dark) | none |
| B5d | Mythril Helm MA +1 | approved | MA +1 | Mythril family keeps MA +1 here |
| B4c | Mythril Armor MA +1 | approved | Magic evasion +8% instead | Mythril family: not all MA +1 |
| B6b | Mythril Shield add MA +1 | approved | Unchanged (immune Silence) | Mythril family + the shield value budget |
| B16 | Mythril Knife MA +1 instead of Poison | approved | 19% Silence instead of Poison | Mythril family: magick, not MA +1 |
| B28 | Black Cowl / Golden Helm both immune Doom; Black Cowl Doom + Undead | approved | Black Cowl immune Doom and Undead; Golden Helm keeps Faith at battle start | Gold family |
| B6a / B10 / B5f / B4e | Genji set: set bonus needs a hook; no-hook version: Genji Shield halves Dark, Helm immune Confuse, Armor grants Protect | "a themed bonus for each piece, but not a set bonus" | Theme Elmdor, the undying vampire lord: Shield immune Vampire, Helm immune Blind and Sleep, Armor Regen at battle start and immune Doom, Gloves keep PA +1 MA +1 | Gold owns Dark resist, Diamond owns Protect |
| B29 | Clothing plain, Leather Clothing Jump +1, Leather Plate immune Poison | approved | Leather Clothing Jump +1, evasion 16 -> 13 (budget). Leather Plate was already built. | Value budget |
| B8c | Power Garb PA +2, no evasion | approved | PA +2, evasion 4/0 (the budget leaves 4). The Bracers go from PA +2 to +1 so the best PA stack stays at +5. | Value budget, PA cap |
| B8d | Wizard Clothing MP +20 and immune Silence | approved | Immune Silence; it already had MP +20; MA +1 dropped; evasion 3/10 (budget) | Value budget |
| B8e | Silken Robe immune Sleep | approved | Immune Sleep, MA +1 dropped, evasion 4/9 (budget) | Value budget |
| B30 | Luminous Robe halves Holy and Dark | approved | Halves Holy and Dark, MA +1 dropped, evasion 0/10 (budget) | Value budget |
| B14 | Iron Sword PA +1, Speed -1 | approved | PA +1, Speed -1 (code), and no dual wield: two would give PA +6 | PA cap |
| B13 | Morning Star 19% Immobilize | approved | Immobilize at the flail roll (50%, like the Scorpion Tail's Poison), plus the flail knockback | Flail code |
| B15 | Ninja Blade Speed +1 | approved | Speed +1 counted once with knives (code), so two blades stay at +1 | Speed cap |
| B22 | Romandan Pistol / Bowgun: plain; optional Romandan Pistol range 8 | approved | Plain; the optional range 8 isn't built | none (optional) |
| B23 | Gastrophetes range 5 | asked about range 6, then approved range 5 (relayed) | Range 5 | none |
| B21 | Dragon Whisker: double damage to dragons and hydras (or 19% Disable) | approved | Double damage to dragons and hydras (jobs 136-141) | none |

## Built without a conflict
- **Weapons:**
  - Moonsilk Blade: Evasion +15%.
  - Ras Algethi: 19% Slow.
  - Fomalhaut: Fire, Faith/3% casts Firaga.
  - Gae Bolg: Jump damage x1.5.
  - Gungnir: Holy, grants Protect.
  - Perseus Bow: 19% Stone.
  - Vesper: knockback 80%.
  - Giant's Axe: PA +1, Speed -1.
  - Slasher: 19% Disable (inflict row 13).
  - Longsword: Evasion +5%.
  - Diamond Sword: halves Earth.
  - Platinum Sword: immune Silence.
  - Ashura: Fire.
  - Kiku-ichimonji: Wind and boosts Wind.
  - Obelisk: 19% Stone.
  - Spear: Evasion +5%.
  - Silver Bow: double damage to undead.
  - Artemis Bow: Holy.
  - Whale Whisker: Water, 19% casts Torrent.
  - Wyrmweave Silk: 19% Slow.
  - Javelin (106) renamed Pike.
- **Head:**
  - Iron Helm: immune Sleep.
  - Barbut: HP +10% (16 -> 18).
  - Platinum Helm: halves Holy.
  - Vanguard Helm: grants Protect, immune Stop.
  - Headband: PA +1, immune Confuse.
  - Lambent Hat: Speed +1, immune Blind.
  - Hairband: immune Confuse, Charm, Berserk, Sleep.
  - Barrette: immune Poison, Blind, Silence, Toad, Stone.
- **Body:**
  - Linen Cuirass: no Move -1.
  - Chainmail: Evasion +5%.
  - Plate Mail: halves Earth.
  - Maximillian: grants Protect, immune Stop, Slow.
- **Plain by design:** Battle Axe, Iron Flail, Broadsword, Javelin (99), Longbow, Cypress Pole, Leather and Bronze
  Helm, Leather Armor, Bronze Armor, Clothing, Hempen Robe.

## Fixed along the way
- **Rows 54 and 70 weren't free.** The White Staff (immune Doom, Sleep) and the Barrette pointed at them; their values
  came from the game's table.
  - The Gold build had overwritten them. Both are restored.
  - The Golden Helm and Golden Armor moved to WotL Restoration's free rows 106 and 107.
  - New rule: every row's users are read from the full item table (game + WotL + ours) before a row is reused. Row
    comments now list every user.

## Built later the same day (Regabond's answers)
- **Sagittarius Bow (B1k):** its Attack also hits a unit on the tile right behind the target, in line from the archer, for half damage; allies too, any height. Same area hooks as the axe cleave (AxeCleave), so no per-frame work. Aim/Charge abilities aren't the weapon Attack, so they don't pierce.
- **Materia Blade MP +30:** added to max MP after the game rebuilds the unit's stats (Unit_ApplyEquipment, the same hook as the Speed rules). The status and equip screens read that field, so they should show it (untested).
- **Genji pieces (B10, no set bonus):** see the conflicts table. The set is sold after Kill Elmdor (chapter 4) in this build, not steal-only, so it stays a normal late item; none of the pieces changes the stacking caps.

## Genji Gloves: Dual Wield (Regabond 2026-12-31, built, untested)
- **Gloves:** grant Dual Wield while worn, set in the equipment rebuild (GearEffects), like an innate ability; no table bonus. With the Dual Wield support or a Ninja's innate one they add nothing.
- **The +2 PA / +2 MA moved:** Helm PA +1 MA +1 (with immune Blind, Sleep) and Armor PA +1 MA +1 (with Regen at battle start, immune Doom).
- **Shield:** no stats. PA or MA on a shield would raise the best stack past the caps; it keeps immune Vampire.
- **Caps after the change:** PA +5, MA +7, Speed +3. Dual wielding still needs weapons that allow it; the MA weapons, Materia Blades and Iron Sword don't.
- **Watch in testing:**
  - the equip menu should offer a second weapon once the Gloves are on;
  - what happens to the second weapon when the Gloves come off;
  - enemies that the game equips at random don't choose a second weapon (the picker runs before the Gloves count), but set equipment works.

## Genji set: Legendary, won from Elmdor (Regabond 2026-12-31, built, untested)
- **Not sold any more:** ShopAvailability is Unknown20 (the game's "not sold") and the Rare flag is on. The names get the ★ and the text a Legendary tier line.
- **Where it comes from:** Elmdor wears the full set (and the Masamune) in one battle only, Limberry Castle Keep (ENTD 456, level 41). His other appearances (341, 433, 457 and the event slots) don't wear it.
- **Award (on the victory screen since the ExtraSpoils hook):** when that battle ends with Elmdor on the enemy side wearing the Genji Helm or Armor and beaten (KO, crystal, chest or HP at 20% or less), all four pieces are added to the game's spoils list, so they show under Spoils of War and the game adds them (ExtraSpoils, a hook after BattleSpoils_Collect). If that hook is missing or the list is full, the battle-end hook gives the rest directly (DenReturns.GenjiAward).
- **Once per save:** a story battle is won once per playthrough. Reloading an earlier save reloads the inventory too, and leaving the battle through the menu leaves him standing, so there's no award then. One line goes to the battle log when it's awarded (Logs switch only).
- **Can't be stolen:** his support is Safeguard (475) instead of Brawler (472), set in the ENTD file (EnemyLevels.Fixed). The patched battle_entd4 ships in the mod and is rebuilt the same way when the enemy level options are on.
- **Legendary budget:**
  - Shield: 60 (was 50); immune Vampire costs 1 point, so evasion is 46/8 (was 38/6).
  - Helm: HP 16 → 20.
  - Armor: HP 36 → 44, the same step as the Onion set.
  - Caps unchanged: PA +5, MA +7, Speed +3.

## Genji blend: vampire lord + samurai (G1 built 2027-01-01; the rest proposals)

Regabond (2026-12-31): Elmdor is a samurai type too, so samurai theming fits. Built now: Shield immune Vampire, Helm
immune Confuse and Berserk (G1, Regabond 2027-01-01; was Blind and Sleep), Armor Regen at battle start and immune Doom, Gloves PA +1 MA +1. Every option below was
checked against research/gear_rules.md: no Protect (Diamond), Shell (Platinum) or Dark resistance (Gold); the shield
keeps its budget; chapter 4 timing; the caps PA +5, MA +7 and Speed +3 hold. G1 and G2 are the ones already sent.

**Recommended set:** Shield vampire, Armor vampire, Helm samurai (G1), Gloves samurai (G2).

| Ref | Piece | Proposal | Theme | Kind | Rule check |
|---|---|---|---|---|---|
| G1 | Genji Helm | immune Confuse and Berserk (instead of Blind and Sleep): **built 2027-01-01** | samurai focus | table | 2 minor immunities, like before |
| G2 | Genji Gloves | (superseded: the Gloves grant Dual Wield now) | | | |
| G3 | Genji Helm (alt) | Brave +5 at battle start | samurai resolve | code (battle-start hook, like the starting statuses) | Brave feeds the katana core damage: watch it with knight swords |
| G4 | Genji Gloves (alt) | Draw Out never breaks the katana while worn | samurai, Iaido | code (needs the break roll found first) | no stats |
| G5 | Genji Gloves (alt) | katana Attack +10% while worn | samurai blade | code (DamageCore, like the Gae Bolg rule) | small; katanas only |
| G6 | Genji Armor (alt) | immune Doom and Stop (instead of Regen at battle start) | samurai stand-fast | table | 2 immunities; Maximillian has Stop too |
| G7 | Genji Armor (alt) | keep Regen at battle start and immune Doom | vampire (built now) | table | as built |
| G8 | Genji Shield | keep immune Vampire | vampire (built now) | table | as built |

## Shop audit batch (Regabond 2027-01-01: "All"; built, untested)
research/shop_audit.md B31-B38, each on its own row (120-126) except the Diamond Bracelet (row 82, the Diamond family):
- Bracers PA +1, immune Disable; Circlet MA +1, immune Charm (was PA +1); Wizard's Hat MA +1, immune Toad.
- Wizard's Robe MA +1, immune Berserk, evasion 1/9 -> 1/6 (robe budget, 3 points); Magepower Gloves MA +1, immune Silence.
- Celebrant's Miter MA +2, immune Undead; Diamond Bracelet Protect at battle start (drops PA +1, MA +1).
- Carabineer Mail: can't be knocked back (code, StandFast's knockback step).
- S2 Red Hood halves Fire (own row 121; was immune Vampire on the Vampire Cape's row 67).
- Stacking maxima unchanged (tools/stacking_audit.py).

## Pending (not built)

| Ref | Item | What | Why not yet |
|---|---|---|---|
| M-Spear | Mythril Spear | halves Lightning (Mythril plan) | Not in the approved list. |
| M-Gun | Mythril Gun | halves Ice (Mythril plan) | Not in the approved list. |
| B22-opt | Romandan Pistol | range 8 | Optional in the proposal. |

## Less Protect/Shell batch (Regabond 2027-01-01; built, untested)
See research/enemy_gear_audit.md section 6. Diamond Bracelet halves Earth (PS1, undoes B37's Protect); Diamond Helm immune
Confuse, Diamond Shield halves Earth (PS2); Kiyomori no bonus (PS3); Protect Ring, Aegis Shield, Platinum Armor at battle
start (PS4); Magick Ring no Shell (PS7); Diamond Armor boosts Earth, Diamond Sword Earth element instead of halves Earth (PS8).
