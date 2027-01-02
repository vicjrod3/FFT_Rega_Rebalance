# P14: armor pass (Regabond: "yes, we need to go over the armors", 2027-01-02) - proposal

## What's wrong now

1. **No HP progression.** Since armor HP became a percent, every piece of a category gives about the same percent
   (heavy armor 112-130), so Leather Armor gives as much HP as Crystal Mail; perks even cost HP, so higher tiers
   (more perks) give *less*. HP tiers are gone; only perks separate the pieces.
2. **Heavy armor has no Move cost** (Regabond: "heavies are missing movement penalties").
3. **Low tiers are interchangeable:** Leather Helm, Bronze Helm and Barbut are identical (56%, no perk); Leather Armor
   and Bronze Armor too (130%).

## Proposal

**A. HP tier ladder** (percent before the perk cost; the perk cost, x max(0.6, 1 - 0.08 x score), stays):

| Category | T1 (Ch1) | T2 (Ch2) | T3 (Ch3) | T4 (Ch4) | Legendary |
|---|---|---|---|---|---|
| Heavy armor | 110 | 125 | 140 | 155 | 165 |
| Helm | 46 | 52 | 58 | 64 | 68 |
| Clothing | 95 | 105 | 115 | 125 | 135 |
| Hat / hair | 34 | 38 | 42 | 46 | 50 |
| Robe | 70 | 78 | 86 | 94 | 100 |

Job HP multipliers would be re-set once more so a unit in its chapter's T-piece keeps today's total (Ch2 gear at Lv20,
Ch3 at Lv35). So early units in T1 are ~4% below today, late units in T4 ~5% above, and an old piece worn late
falls behind. Tiers by shop chapter: T1 Leather/Bronze/Linen, Leather Cap..Red Hood, Clothing..Leather Plate, Hempen;
T2 Iron Helm..Mythril, Chainmail..Plate Mail, Headgear..Green Beret, Ringmail..Brigandine, Silken/Wizard's Robe;
T3 Golden..Platinum, Golden..Platinum Armor, Headband..Black Cowl, Jujitsu Gi..Gaia Gear, Chameleon/White/Black Robe;
T4 the rest.

**B. Heavy armor Move** (pick one):
- **B1** -1 Move on the plate tier only: Plate Mail, Golden, Diamond, Platinum, Carabineer, Crystal, Maximillian
  (leather, linen, bronze, chain and mythril stay at 0). My pick: Knights (Move 3) keep Move 3 in light mail.
- **B2** -1 Move on every heavy body armor.
- **B3** none (the knight frame is the trade instead).

**C. Low tiers get a job each** (small, in their category's theme):

| Item | Now | Proposed |
|---|---|---|
| Leather Helm | 56%, nothing | T1 46% + immune Blind |
| Bronze Helm | 56%, nothing | T1 46%, cheapest plain helm (the HP one) |
| Barbut | 56%, nothing | T2 52% + Poison immunity |
| Leather Armor | 130%, nothing | T1 110% + 5% physical evasion (light armor) |
| Bronze Armor | 130%, nothing | T1 110%, the plain one |
| Linen Cuirass | 120%, perk | T1 110% with its perk |
| Leather Cap | 40%, nothing | T1 34%, plain |
| Red Hood | 38%, nothing | T1 34% + Silence immunity |
| Clothing | 110%, evasion | T1 95%, keeps its evasion |

**Needs Regabond's call:** the ladder (A), the Move rule (B1/B2/B3) and the low-tier traits (C). After that I'd
write the full 64-item table with the new values and rebuild the percents, job multipliers and texts.

Current values per item: tools/armor_hp_percent.py (PERKS) and the "Armor HP/MP is a percent" rows of
research/gear_rules.md.
