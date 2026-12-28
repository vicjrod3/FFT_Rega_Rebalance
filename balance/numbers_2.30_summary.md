# Balance numbers 2.30: now vs a from-scratch proposal on custom formulas (2026-12-28, DRAFT, not built)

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

## Proposed (on custom formulas; see research/custom_formulas.md)

### Base stats

| Setting | Now | Proposed |
|---|---|---|
| Human spawn HP base | 30 | 65 |
| Human spawn PA / MA base | 4 / 3 | 6 / 6 |
| HP growth (all jobs) | 11 | 30 |
| PA / MA growth | 50 | 40 |
| Speed | — | unchanged |
| Knight / Squire / Black Mage HP multiplier | 94 / 80 / 64 | 205 / 158 / 102 |

- The other jobs keep their current order between those three: Monk 225, Dragoon 205, Geomancer 185, Samurai 175, Thief/Mystic 130, the 64-group 102.
- **Armor HP (flat, every chapter):** heavy armor 36, helm 16, clothing 23, hat 10, robe 16. Shields give evasion only.
- **Items:** plain ×1.1, with an effect ×0.9, Legendary +0.1 (at most ×1.1). WP counts in half steps, so ±10% is real.

### Targets

| Level | Knight HP | Squire HP | Black Mage HP | Typical attack |
|---|---|---|---|---|
| 10 | 223 | 165 | 111 | 27 |
| 25 | 288 | 215 | 143 | 35 |
| 50 | 395 | 298 | 197 | 51 |
| 99 | 606 | 460 | 301 | 78 |

- **Hits to KO:** 7.8–8.2 for the Knight, 5.8–6.2 for the Squire and 3.9–4.1 for the Black Mage, at every level.
- **Headroom:** about 400 HP under 999 for HP gear, Monks and bosses.

### Formulas (plain math, to tweak): one core

```
result = round(0.65 × Stat × Power × Spread)        every damage and every heal; clamp 999
```

**Spread**
- A random 90–110%. Flails and bags get 60–140% (a wider spread replaces their old roll). Axes have no roll: their niche is the cleave.
- It comes from the game's own random-number generator. While the game previews or the AI plans, that generator returns its midpoint (Battle_Rand15 = 16384 of 32768), so the preview and the AI see exactly the average (100%).
- The stock preview shows one number. Showing a range ("45–55") would need our own preview text: an optional later piece.

**Power**
- Weapons: WP, in half steps.
- Spells and heals: the ability's Y.
- Fists: 4.5.

**Stat (each family picks one)**

| Family | Stat |
|---|---|
| Swords, spears, crossbows, rods, axes, flails, bags | PA |
| Knight swords, katanas, fell swords, fists | PA × (Brave + 130) / 200 |
| Knives, bows, ninja blades | PA × (Speed + 24) / 32 |
| Staves, poles | MA |
| Books, instruments, cloths | (PA + MA) / 2 |
| Guns | 5 + 0.15 × Lv |
| Spells and heals | MA × CasterFaith/100 × TargetFaith/100 |

- Brave weapons: Brave 50 is −10%, Brave 70 is ×1, Brave 90 is +10%.
- Speed weapons: each Speed point is about +3%.

**Spell and heal Y by tier**
- Tier 1 = 9, tier 2 = 14, tier 3 = 18 (today 18 / 23 / 31).
- Cure is about 1.2 × the tier-1 Y.

**Rod cantrip** (Regabond 2026-12-28: the hit is a flat 1; every Attack always casts the lowest tier of the rod's element. With option A, the cantrip is Y 8, decided.)
- All of a rod's damage is the cantrip, with the normal spell rules: MA, both Faiths, Magick Boost and element boosts.
- **Cantrip Y 8 (decided with option A; Regabond 2026-12-28: "its an instant cast spell, but its melee range only, and its equipped by the default easiest to kill job"):** about one typical attack, 94–100% against a Faith 65 target and 116–123% against Faith 80.
  - Hits to KO: Knight 8.1–8.7, Squire 6.0–6.5, Black Mage 4.1–4.3.
  - Against Faith 80: Knight 6.7–7.1, Squire 4.9–5.3, Black Mage 3.3–3.5.
  - The real Fire (Y 9) stays a step stronger and hits an area, but costs MP and charge time.

**Evasion: attempts to KO** (Regabond 2026-12-28: Parry and evasion make the Knight's 8 landed hits about 10–12 swings, and that counterplay is good)
- **Rules from the game:**
  - class evasion counts from the front only;
  - shields count from the front and sides;
  - the accessory slot (mantles and our item evasion) counts from every side;
  - weapon parry counts from the front only, and only with Parry (Knights have it built in).
- **Our class evasion:** Knight 30, Squire 25, Black Mage 20.
- **Proposed on-level gear:** shield 25 physical / 5 magic, clothing 8 physical, robe 10 magic, a common knight sword's parry 10.
- **Assumed facing mix:** 50% front, 30% side, 20% back.

| Target | Hit chance front / side / back | Mix | Landed hits | Attempts (mix) | All from front |
|---|---|---|---|---|---|
| Knight | 47% / 75% / 100% | 66% | 8 | **12.1** | 16.9 |
| Squire | 69% / 92% / 92% | 80% | 6 | **7.5** | 8.7 |
| Black Mage | 80% / 100% / 100% | 90% | 4 | **4.4** | 5.0 |

**Spell options: casts to KO** (Regabond 2026-12-28: no scaling on the target's HP; the max-HP idea is dropped everywhere.)

**Option A: DECIDED** (Regabond 2026-12-28: "spells are bypassing the parry bonus and physical evasions that knights tend to have large amounts of"). A spell's edge over a Knight is skipping Parry and physical evasion. One Y per tier (9 / 14 / 18), the 8 : 6 : 4 ratio, and the rod cantrip is the same formula at Y 8 with a rod hit of 1.

The goal was about Knight 5, Squire 4, Black Mage 3 casts for a tier-1 single-target spell at average Faith. Physical attempts for comparison: Knight about 12, Squire 7.5, Black Mage 4.4.

| Option | Tier-1 Y | Knight / Squire / Black Mage casts | With Shell | Rod cantrip Y |
|---|---|---|---|---|
| **A:** one Y, the 8 : 6 : 4 ratio kept | 9 | 7.5–7.9 / 5.6–5.9 / 3.7–3.9 | 11.2–11.9 / 8.3–8.9 / 5.6–5.9 | 8 |
| **B:** Y 13 plus a job magic-damage multiplier (Knight ×1.06, Squire ×1.0, Black Mage ×0.88) | 13 | 4.9–5.2 / 3.9–4.1 / 2.9–3.1 | 7.3–7.8 / 5.8–6.2 / 4.4–4.7 | 12 |
| **C:** a higher Y so a Knight falls in 5 | 14 | 4.8–5.1 / 3.6–3.8 / 2.4–2.5 | 7.2–7.7 / 5.4–5.7 / 3.6–3.8 | 12 |

- **A:** the counterplay is that a Knight takes about 12 physical attempts but about 7.5 casts, since spells skip Parry and evasion.
- **B:** reaches 5 / 4 / 3 exactly, and the job multiplier it needs is small. Black Mages take 12% less from magic, Knights 6% more. It would sit in our core as a per-job value.
- **C:** is nearly B without the job values. The only difference is the Black Mage dying in 2.5 casts rather than 3.
- **B and C raise every spell by about 45%** against today's Y 9. Tiers 2 and 3 scale the same way (×1.5, ×2). The rod cantrip stays at 8/9 of tier 1.

**Heavy gear** (decided, Regabond 2026-12-28: "Armor -1 Move, flails -1 Speed")
- Body armor gives -1 Move. Flails give -1 Speed. Wearing both stacks the two different costs.
- Body armor HP stays 36. A small +4 is an option; details in research/heavy_gear_speed.md.

**Axe cleave** (decided, Regabond 2026-12-28: WP 7, full target, 50% sides)
- The main target takes 100%; each side tile takes 50%, allies included.
- One swing hitting 3 enemies does 200% of a sword swing; hitting 2 does 150%.

**Kept from the game**
- Doublehand ×1.5, Dual Wield (two hits), Attack Boost / Magick Boost ×4/3.
- Protect / Shell ×2/3, zodiac, criticals, elements.

**HP**
- `max HP = job HP (base 65, growth 30, job multiplier) + armor HP (flat)`.

### Weapon power per family (WP, half steps)

| Group (draft, Regabond to adjust) | Family | WP |
|---|---|---|
| Offensive | Sword | 5 |
| | Knight sword | 5 |
| | Fell sword | 5 |
| | Katana | 3.5 (Doublehand) |
| | Axe | 7 (a typical hit for the Geomancer, whose PA is lower; cleave side tiles 50%) |
| | Flail | 7 (spread 60–140%) |
| | Spear | 5 |
| | Crossbow | 5.5 |
| | Bow | 5.5 |
| | Knife | 4.5 (Thief Attack Boost) |
| | Ninja blade | 2.5 (two hits) |
| | Gun | 6 |
| | Fists | fist power 4.5 |
| Utility/defense (about 65% on purpose) | Rod | hit 1 + cantrip Y 8 (below) |
| | Staff | 3.5 |
| | Pole | 3.5 |
| | Book | 4 |
| | Instrument | 4 |
| | Cloth | 4 |
| | Bag | 4 (spread 60–140%) |

- **Offensive families** land at 92–106% of a typical attack at Lv 10/25/40/50. Level drift is within ±6%, except knives at +10%: the Thief's Speed grows.
- **Utility families** carry a benefit instead; each one's is in the Proposed families tab.

### What still wobbles

- Integer PA (a PA 7 → 8 step is +14%), so hits per level vary by about ±0.5.
- Thief Attack Boost is folded into the knife baseline, so a non-Thief with a knife does about 25% less.
- Faith stays vanilla.

## Open questions (draft defaults)

- **Early items:** decided (Regabond, 2026-12-28): the same baseline as later items, for now.
- **Legendary:** a unique effect plus at most +10% (decided, Regabond 2026-12-28).
- **Offensive vs utility grouping:** stays a draft; revisit later (Regabond 2026-12-28).
- **Magic:** tier-1 spell = one typical attack.
- **Monsters:** a separate pass.
- **New game needed:** base stats and growth change.
