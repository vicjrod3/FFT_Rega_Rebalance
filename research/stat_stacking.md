# Gear stacking: PA, MA and Speed (tools/stacking_audit.py, 2026-12-30)

Regabond: "We don't want much stacking in PA, MA, or Speed."

The best piece per slot, and the most one unit can stack (dual wield = two weapons; a two-hander or a shield
replaces the second weapon). Gear only: support abilities and statuses (Haste) are not counted.

## PA

| Slot | Best | Others with it |
|---|---|---|
| weapon | Zeus Mace +2 |  |
| head | Headgear +1 | Headband +1, Circlet +1 |
| body | Lordly Robe +2 | Power Garb +1, Jujitsu Gi +1 |
| accessory | Genji Gloves +2 | Bracers +2, Tynar Rouge +1, Power Gauntlets +1, Diamond Bracelet +1, Cursed Ring +1 |

**Most stacked:** weapon + shield + head + body + accessory = **+7**; dual wield instead of a shield: +7

## MA

| Slot | Best | Others with it |
|---|---|---|
| weapon | Dreamwaker +4 | Crown Scepter +4, Stardust Rod +3, Staff of the Magi +3, Nirvana +3, Materia Blade Plus +3, Wizard's Rod +2, Runeblade +2, Mage's Staff +2, Rod +1, Oak Staff +1, Mythril Sword -- +1, Mythril Gun +1, Mythril Bow +1, Catskin Bag +1 |
| head | Brass Coronet +3 | Celebrant's Miter +2, Wizard's Hat +1 |
| body | Wizard's Robe +2 | Wizard Clothing +1, White Robe +1, Silken Robe +1, Mythril Vest +1, Luminous Robe +1, Black Robe +1 |
| accessory | Magepower Gloves +2 | Genji Gloves +2, Tynar Rouge +1, Septième Sens +1, Red Shoes +1, Mage's Cloak +1, Cursed Ring +1 |
| ? | Mythril Sword +1 |  |

**Most stacked:** weapon + shield + head + body + accessory = **+12**; dual wield instead of a shield: +16

## Speed

| Slot | Best | Others with it |
|---|---|---|
| weapon | any knife (code: +1 once, even with two) +1 | Hardscale Bag +1 |
| head | Acacia Hat +2 | Thief's Cap +1, Lambent Hat +1, Green Beret +1 |
| body | Ninja Gear +1 | Mirage Vest +1 |
| accessory | Hermes Shoes +1 | Cursed Ring +1, Akademy Blade +1 |

**Most stacked:** weapon + shield + head + body + accessory = **+5**; dual wield instead of a shield: +6


## Who can reach these totals
- **Onion Knights** equip every item type, so for them the totals above are the real maximum.
- **Anyone else** can reach most of them with the Equip support abilities (Swords, Shields, Armor and so on) and Dual
  Wield (Ninja innate).
- **Signature weapons** only add the unique's own weapon type: Mustadio's guns, Cloud's swords and so on. Those types
  carry at most MA +1 (Mythril Gun) or +3 (Materia Blade Plus).
- So I treat the table as the maximum for any build, rather than splitting it by job.

## Proposal: a cap rule
1. **Hard cap in code (recommended).**
   - The game sums the stat bonuses of all equipped items in one place (Unit_ApplyEquipment, work +0x3B..0x3D:
     PA, MA, Speed from gear).
   - A hook right after it would clamp the sums to **PA +3, MA +3, Speed +2** and recompute the totals.
   - It works for any build, Onion Knights included, and runs only when a unit is built (no per-frame work).
   - No item loses its number. Stacking just stops paying past the cap.
   - The Status screen would show the capped total.
2. **Trims to go with it** (or instead of it), for the pieces that break a clean "one slot per stat" rule:
   - **PA:**
     - Lordly Robe +2 -> 0 (it already has Protect and Shell).
     - Zeus Mace +2 -> +1.
     - Genji Gloves PA/MA +2 -> +1.
   - **MA:**
     - Brass Coronet +3 -> +2.
     - Dual-wield rods: Dreamwaker and Crown Scepter +4 -> +3, so two rods give at most +6.
   - **Speed:**
     - Acacia Hat +2 -> +1.
     - Hardscale Bag: drop it, or let it not stack with a knife.
3. **Every future gear change** reruns `tools/stacking_audit.py` and quotes the max table.

**Bland-list proposals that would add to these:**
- Materia Blade MA +2 (weapon; under the Plus's +3, so no new max).
- Mythril Helm MA +1 (head; under the Coronet).
- Ninja Blade Speed +1 (weapon; same as a knife).
- None of them raises a maximum.
