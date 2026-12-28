# Balance numbers 2.30: now vs a from-scratch proposal (2026-12-28, DRAFT, not built)

Sheet: `balance/numbers_2.30.xlsx` (`tools/numbers_sheet.py` + `tools/numbers_proposal.py`).

- The "Now -" tabs show 2.30.1 as installed.
- The "Proposal" / "Proposed" tabs show the draft.

## Goal (Regabond)

- Gear gives options, not progression.
- A typical attack against a same-level target KOs:
  - a Knight (heavy armor + helm + shield) in about 8 hits;
  - a Squire (clothes + hat) in about 6;
  - a Black Mage (robe + hat) in about 4;
  - at every level.

## Now (2.30.1)

- Most families kill these targets in 4–5 hits at their tier. Older models looked closer to 6 because they counted monsters.
- **Too strong:**
  - ninja blades 2.1;
  - elemental rods about 1.9 (their 100% spell cast);
  - katanas 3.0;
  - polearms 3.8;
  - Knight swords 3.9.
- **Too weak:** plain rods 16–18 hits; Battle Axe 14.

## Proposed

| Setting | Now | Proposed |
|---|---|---|
| Human spawn HP base | 30 | 100 |
| Human spawn PA / MA base | 4 / 3 | 6 / 6 |
| HP growth (all jobs) | 11 | 30 |
| PA / MA growth | 50 | 40 |
| Speed | — | unchanged |
| Knight / Squire / Black Mage HP multiplier | 94 / 80 / 64 | 205 / 158 / 102 |
| Reference attack | — | PA (multiplier 100) × WP 6 = 42 / 54 / 66 / 78 at Lv 10 / 25 / 40 / 50 |
| Armor HP (flat, every chapter) | — | heavy armor 55, helm 25, clothing 35, hat 15, robe 25; shields 0 (evasion) |
| Items | — | plain ×1.1, with an effect ×0.9, Legendary +0.1 (at most ×1.1) |

- **Other jobs' HP multipliers:** placed between those three by their current order. Monk 225, Dragoon 205, Geomancer 185, Samurai 175, Thief/Mystic 130, the 64-group 102.
- **Resulting hits** (Knight / Squire / Black Mage):
  - Lv1: 7.9 / 5.8 / 3.9
  - Lv10–40: 8.2 / 6.0–6.2 / 4.1
  - Lv50: 7.8 / 5.9 / 3.9
  - Lv99: 7.8 / 5.9 / 3.9
  - Knight Lv99 HP is 933 (under the 999 cap).

### Baseline WP per family

| Group (draft, Regabond to adjust) | Family | WP |
|---|---|---|
| Offensive (the targets) | Sword | 5 |
| | Knight sword | 7 |
| | Fell sword | 7 |
| | Katana | 5 |
| | Axe | 8 |
| | Spear | 5 |
| | Ninja blade | 3 |
| | Knife | 5 |
| | Flail | 9 |
| | Bow | 7 |
| | Crossbow | 5 |
| | Gun | 7 |
| | Fists | Brawler ×1.25 |
| Utility/defense (about 65% on purpose) | Rod | 6 |
| | Staff | 3 |
| | Pole | 4 |
| | Book | 4 |
| | Instrument | 4 |
| | Cloth | 4 |
| | Bag | 6 |

- **Offensive families** land at 90–117% of the reference attack.
- **Utility families** carry a benefit instead; each one's is in the Proposed families tab. Examples:
  - rods: MA +1 and a 25% tier-1 cast;
  - books: range 3 and magic evasion;
  - cloths: evasion +15–20.

### Formula changes the proposal needs

- **Guns:** WP × (5 + Lv/7). Now WP × (6 + Lv/20), which falls behind PA growth.
- **Brawler:** a flat ×1.25. Now it grows to ×2.5 and outgrows flat gear.
- **Rod casts:** 25% (now 100%).
- **Magic:** Black Mage spells with the new MA are about 2× a typical attack at the current Y. A tier-1 spell equal to one typical attack needs Y ≈ 9 (tier 2 ≈ 13, tier 3 ≈ 18).

### Where formulas fight flat gear

- Knives, bows and ninja blades ((PA+Speed)/2) drift −12 to −15% from Lv10 to Lv50, because Speed barely grows.
- Brave-based swords swing ±29% between Brave 50 and 90.
- WP 5–7 means ±10% rounds to ±1 WP (about ±17%).

## Open questions (draft defaults)

- **Early items:** same baseline (no weaker Ch1 gear).
- **Legendary:** a unique effect plus at most +10%.
- **Magic:** tier-1 spell = one typical attack.
- **Monsters:** a separate pass.
- **New game needed:** base stats and growth change.
