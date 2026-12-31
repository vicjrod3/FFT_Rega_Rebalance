# Bland-list build (2026-12-31)

*(tools/bland_build.py plus code in GearEffects, WeaponHooks and DamageCore; untested)*

Regabond answered the bland list on 2026-12-31. A blank response means approved; his own answers are quoted.

Later rules win over the older B rows (research/gear_rules.md). Every conflict is listed below with the rule that
changed it.

## Conflicts resolved

| Ref | Original proposal | Regabond's response | Built | Rule that changed it |
|---|---|---|---|---|
| B1a | Materia Blade: MA +2 and immune Stop, or MA +3 | "MA +1 +30 MP" | MA +1 built; MP +30 not built yet (weapons have no MP field; needs code, see Pending) | none: technical |
| B1c | Francisca: cleave hits both side tiles at full damage | "How is thrown handled? No cleave if thrown." | Full damage on the side tiles of its melee Attack. Throw is an ability, not the weapon Attack, so it never cleaves (the cleave hooks only take class 8, the weapon Attack). | none |
| B1d | Golden Axe: Reraise at battle start | "You had mentioned using Holy damage for this instead?" | Already Holy attacks (Gold family); Reraise dropped | Gold family |
| B1e | Orochi: Water, 19% Poison | approved | Water element, 19% Poison; formula set to 1 (it was WotL's formula 6 with Dark) | none |
| B5d | Mythril Helm MA +1 | approved | MA +1 | Mythril family keeps MA +1 here |
| B4c | Mythril Armor MA +1 | approved | Magic evasion +8% instead | Mythril family: not all MA +1 |
| B6b | Mythril Shield add MA +1 | approved | Unchanged (immune Silence) | Mythril family + the shield value budget |
| B16 | Mythril Knife MA +1 instead of Poison | approved | 19% Silence instead of Poison | Mythril family: magick, not MA +1 |
| B28 | Black Cowl / Golden Helm both immune Doom; Black Cowl Doom + Undead | approved | Black Cowl immune Doom and Undead; Golden Helm keeps Faith at battle start | Gold family |
| B6a / B10 / B5f / B4e | Genji set: set bonus needs a hook; no-hook version: Genji Shield halves Dark, Helm immune Confuse, Armor grants Protect | approved | Genji Helm immune Confuse. Genji Shield keeps halves Earth. Genji Armor not built. | Gold family owns Dark resist; Diamond owns Protect (Pending) |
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

## Pending (not built)

| Ref | Item | What | Why not yet |
|---|---|---|---|
| B1a-MP | Materia Blade | MP +30 | Weapons have no MP field. Needs a hook where max MP is built from equipment; the offsets aren't confirmed. |
| B1k | Sagittarius Bow | arrows pierce: the tile behind takes half | Needs a new area hook (like the axe cleave, in a line). Sizeable. |
| B4e | Genji Armor | "grants Protect" | Protect is the Diamond family's. Needs another Genji trait, or the set bonus hook (B10). |
| B10 | Genji set | full set grants Haste | Needs a battle-start set check (code). |
| M-Spear | Mythril Spear | halves Lightning (Mythril plan) | Not in the approved list. |
| M-Gun | Mythril Gun | halves Ice (Mythril plan) | Not in the approved list. |
| B22-opt | Romandan Pistol | range 8 | Optional in the proposal. |
