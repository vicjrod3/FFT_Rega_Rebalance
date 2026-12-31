# Gear stacking: PA, MA and Speed

*(tools/stacking_audit.py; rerun after every gear change)*

Regabond: "We don't want much stacking in PA, MA, or Speed." Stacking should make finding fun combinations
rewarding, but never be the best answer.

The figures are the most one unit can stack from gear: weapon, shield, head, body and accessory. Dual wield
swaps the shield for a second weapon. Support abilities and statuses (Haste) aren't counted.

"Base" is the game's own table from the v2.3 dump plus WotL Restoration's WotL items. It stands in for vanilla.

## Max from gear

| Stat | Base (≈ vanilla) | Ours before trims | Ours now |
|---|---|---|---|
| PA | +9 (dual +11) | +7 | +5 |
| MA | +13 (dual +16) | +11 (dual +15) | +9 (dual +12) |
| Speed | +6 | +5 | +4 |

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
| MA | Ours now | +12 | 92% | 3.1 |

## Best piece per slot (ours now)

**PA:**

- weapon: Zeus Mace +1
- head: Headgear +1, Headband +1, Circlet +1
- body: Power Garb +1, Jujitsu Gi +1
- accessory: Bracers +2, Tynar Rouge +1, Power Gauntlets +1, Genji Gloves +1, Diamond Bracelet +1, Cursed Ring +1

**MA:**

- weapon: Stardust Rod +3, Staff of the Magi +3, Nirvana +3, Materia Blade Plus +3, Dreamwaker +3, Crown Scepter +3
- head: Celebrant's Miter +2, Brass Coronet +2, Wizard's Hat +1
- body: Wizard's Robe +2, Wizard Clothing +1, White Robe +1, Silken Robe +1, Mythril Vest +1, Luminous Robe +1
- accessory: Magepower Gloves +2, Tynar Rouge +1, Septième Sens +1, Red Shoes +1, Mage's Cloak +1, Genji Gloves +1

**Speed:**

- weapon: any knife (+1 once) +1, Akademy Blade +1
- head: Thief's Cap +1, Lambent Hat +1, Green Beret +1, Acacia Hat +1
- body: Ninja Gear +1, Mirage Vest +1
- accessory: Hermes Shoes +1, Cursed Ring +1

## Base (vanilla) best per slot

- **PA:** weapon Zeus Mace +2; head Headband +2; body Power Garb +2; accessory Tynar Rouge +3
- **MA:** weapon Dreamwaker +4; shield Mythril Shield +1; head Brass Coronet +3; body Wizard's Robe +2; accessory Tynar Rouge +3
- **Speed:** weapon Hardscale Bag +1; head Thief's Cap +2; body Ninja Gear +2; accessory Hermes Shoes +1

## What a full stack gives up (ours now)
- **PA +5** (Zeus Mace, Headgear, Power Garb, Bracers):
  - a staff for a weapon instead of a real one;
  - no helmet or armour HP (hat and clothes);
  - no Ribbon, Hairband or immunities in the head slot;
  - no evasion or shield;
  - no accessory status ward.
- **MA +9** (a +3 rod, Miter or Coronet, Wizard's Robe, Magepower Gloves):
  - robes and hats only;
  - no Ribbon;
  - no cloak evasion;
  - no Shell or Reflect gear.
- **Speed +4** (knife, hat, Ninja Gear, Hermes Shoes):
  - weak weapon (knives WP 3), clothes, no shield;
  - no stat or immunity accessory.

## Target band (proposal)
- **Goal:** a full stack should save about 1 hit per KO against a balanced build (6 -> about 5), not 2 or 3.
  - That needs about +20% damage: PA +3 or MA +3 to +4.
- **Speed weighs more than PA or MA:**
  - Speed is about 8 to 10, so +1 is about 10 to 12% more turns.
  - +4 Speed is about +45% turns, worth more than any PA stack.
  - Target: Speed at most +2 from gear.

| Stat | Now | Target | Hits to KO at the target |
|---|---|---|---|
| PA | +5 (4.3 hits) | +3 | about 4.9 |
| MA | +9, dual +12 (about 3.9 for a mage, MA 16) | +5, dual +7 | about 4.6 |
| Speed | +4 | +2 | (turns: about +20%) |

## Next trims to hit the band (proposal, not built)
- **PA:**
  - Zeus Mace PA +1 -> 0. It's a caster staff that casts Thundara; PA doesn't fit it.
  - Bracers +2 -> +1.
  - Result: head + body + accessory = +3.
- **MA:**
  - +3 weapons -> +2: Stardust Rod, Staff of the Magi, Nirvana, Materia Blade Plus, Dreamwaker, Crown Scepter.
  - Celebrant's Miter and Brass Coronet -> +1.
  - Wizard's Robe -> +1.
  - Magepower Gloves -> +1.
  - Result: 2 + 1 + 1 + 1 = +5 (dual-wield rods +7).
- **Speed:** keep it on two slots only, a knife (code) and the accessory (Hermes Shoes, Cursed Ring). Head and body
  lose it:
  - Thief's Cap, Lambent Hat, Green Beret and Acacia Hat each get another trait.
  - Ninja Gear and Mirage Vest lose Speed. Ninja Gear goes back up the evasion budget, to 9.
  - Result: +2.
- Every trimmed piece keeps or gains a trait, so the "fun combinations" stay: the choice becomes which ward or
  element to give up, not how many +1s fit.
