# Gear stacking: PA, MA and Speed

*(tools/stacking_audit.py; rerun after every gear change)*

Regabond: "We don't want much stacking in PA, MA, or Speed." Stacking should make finding fun combinations
rewarding, but never be the best answer.

The figures are the most one unit can stack from gear: weapon, shield, head, body and accessory. Dual wield
swaps the shield for a second weapon. Support abilities and statuses (Haste) aren't counted.

"Base" is the game's own table from the v2.3 dump plus WotL Restoration's WotL items. It stands in for vanilla.

## Standing rule (Regabond 2026-12-31)

- **Soft caps for the best gear combination:** PA +5, MA +7, Speed +3.
- Every gear change reruns this script, and its maxima must stay at or under the caps.
- **Dual wield:** the MA +2 and +3 weapons (Runeblade, Wizard's Rod, Mage's Staff, Staff of the Magi, Nirvana,
  Dreamwaker, Stardust Rod, Crown Scepter) can't be dual-wielded. Their TwoSwords flag is off, so two of them
  can't stack.
- **Materia Blades** can't be dual-wielded either (H1), so MA +7 is the cap everywhere.
- **Knives** give Speed +1 once (code), even with two.

## Max from gear

| Stat | Base (≈ vanilla) | Ours before trims | Ours now |
|---|---|---|---|
| PA | +9 (dual +11) | +7 | +5 |
| MA | +13 (dual +16) | +11 (dual +15) | +7 |
| Speed | +6 | +5 | +3 |

## Relative size (Lv50)

- A typical Lv50 PA or MA is about 13 in ours (raw 6, growth C 40) and about 10.3 in vanilla (formula_map.md).
- So +1 is about 8% for us and 10% in vanilla: the two scales are close.
- Physical damage grows with PA, and magic with MA. Hits to KO therefore shrink by stat / (stat + bonus).
- A same-level KO takes 6 hits in our pacing.

| Stat | Set | Max | % of a Lv50 stat | Hits to KO (balanced 6) |
|---|---|---|---|---|
| PA | Base (≈ vanilla) | +11 | 107% | 2.9 |
| PA | Ours before trims | +7 | 54% | 3.9 |
| PA | Ours now | +5 | 38% | 4.3 |
| MA | Base (≈ vanilla) | +16 | 155% | 2.3 |
| MA | Ours before trims | +15 | 115% | 2.8 |
| MA | Ours now | +7 | 54% | 3.9 |

## Best piece per slot (ours now)

**PA:**

- weapon: Zeus Mace +1, Iron Sword +1, Giant's Axe +1
- head: Headgear +1, Headband +1, Genji Helm +1, Circlet +1
- body: Power Garb +2, Jujitsu Gi +1, Genji Armor +1
- accessory: Tynar Rouge +1, Power Gauntlets +1, Diamond Bracelet +1, Cursed Ring +1, Bracers +1

**MA:**

- weapon: Stardust Rod +3, Staff of the Magi +3, Nirvana +3, Materia Blade Plus +3, Dreamwaker +3, Crown Scepter +3
- head: Celebrant's Miter +2, Brass Coronet +2, Wizard's Hat +1, Mythril Helm +1, Genji Helm +1
- body: Wizard's Robe +1, White Robe +1, Mythril Vest +1, Lordly Robe +1, Genji Armor +1, Black Robe +1
- accessory: Tynar Rouge +1, Septième Sens +1, Red Shoes +1, Magepower Gloves +1, Mage's Cloak +1, Diamond Bracelet +1

**Speed:**

- weapon: any knife (+1 once) +1, Akademy Blade +1
- head: Thief's Cap +1, Lambent Hat +1, Green Beret +1, Acacia Hat +1
- accessory: Hermes Shoes +1, Cursed Ring +1

## Base (vanilla) best per slot

- **PA:** weapon Zeus Mace +2; head Headband +2; body Power Garb +2; accessory Tynar Rouge +3
- **MA:** weapon Dreamwaker +4; shield Mythril Shield +1; head Brass Coronet +3; body Wizard's Robe +2; accessory Tynar Rouge +3
- **Speed:** weapon Hardscale Bag +1; head Thief's Cap +2; body Ninja Gear +2; accessory Hermes Shoes +1
