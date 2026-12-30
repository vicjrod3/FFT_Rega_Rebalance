# Healing and MP audit (2026-12-30)

Regabond: "All healing and MP will need a pass to make sure they're giving a balanced amount." This is read-only:
nothing changed. Proposals are numbered H1 and on.

## How the numbers are figured

- **The yardstick:** one hit is about 38 at Lv30 and 50 at Lv50. That's a normal attack, which takes about 6 to KO a
  same-level Squire (231 / 298 HP).
  - "Hits undone" = heal / one hit.
  - For %-based heals, a Squire's max HP is used.
- **Stats:** raw PA and MA are about 10 / 13 at Lv30 / Lv50, times the job multiplier:
  - White Mage MA ×1.2: 12 / 15.6.
  - Monk PA ×1.3: 13 / 17.
  - Samurai MA about ×0.9: 9 / 11.7.
  - Bard and Summoner MA about 9.5–12 / 12.4–15.6.
- **Faith:** at 65 / 65, the caster × target Faith factor is 0.42.
- **MP:** I didn't read max MP from a battle. A Lv30 mage is assumed to have about 100 MP. Check this against the test
  log.

## Healing: hits undone

### White Magic (formula 12; in the core: MA × Y × Faith × 0.65 × spread)

| Spell | Y | Area | MP | Lv30 | Lv50 | Hits undone |
|---|---|---|---|---|---|---|
| Cure | 11 | single | 6 | 36 | 47 | 0.95 |
| Cura | 17 | 1 | 10 | 56 | 73 | 1.5 |
| Curaga | 22 | 2 | 24 | 72 | 94 | 1.9 |
| Curaja | 29 | 1 | 24 | 95 | 124 | 2.5 |
| Moogle (Summoner) | 8 | 3 | 35 | 26 | 34 | 0.7 |

- **Verdict:** fine, and they keep pace across levels.
- Low-Faith units heal less, on both the caster side and the target side.

### Revives

| Ability | Effect | Lv30 Squire | Lv50 Squire | Hits undone | Verdict |
|---|---|---|---|---|---|
| Raise | 50% of max HP | 115 | 149 | 3 | fine; it's a revive |
| Arise | 100%, area | full | full | 6 | strong, MP 50 |
| Phoenix Down | the game's own HP roll | | | | read it in the test |

### Items (fixed + % of max HP, Faith-free)

| Item | Heal | Lv30 Squire | Lv50 Squire | Hits undone |
|---|---|---|---|---|
| Potion | 20 + 10% | 43 | 50 | 1.1 / 1.0 |
| High Potion | 40 + 20% | 86 | 100 | 2.3 / 2.0 |
| X-Potion | 80 + 30% | 149 | 169 | 3.9 / 3.4 |
| Elixir | full HP and MP | | | 6 |

- **Verdict:** they track max HP, so they stay even across levels.
- An X-Potion is a big swing for one action, but it's a bought, finite item.

### Monk

**Chakra** (formula 52) = PA × 5 HP to the Monk and the units next to it, plus half that as MP. It costs no MP, and
the Brawler ×1.5 applies.

| | Lv30 | Lv50 |
|---|---|---|
| HP to each unit | 97 | 127 |
| Hits undone | 2.6 | 2.5 |

- **Verdict:** strong. That's a Curaja's worth to each neighbour, for free, plus MP.

### Samurai

**Murasame** (formula 35) = MA × 12 to the Samurai and the allies around it. It ignores Faith, costs no MP and isn't
in the core.

| | Lv30 | Lv50 |
|---|---|---|
| HP to each ally | 108 | 140 |
| Hits undone | 2.8 | 2.8 |

- **Verdict:** too strong, for the same reason Draw Out was.

### Performer

| Ability | Effect | Lv30 | Lv50 | Hits undone |
|---|---|---|---|---|
| Seraph Song (P1) | MA + 20, HP or MP at random, allies within 4 | about 30 | about 33 | 0.8 |
| Life's Anthem | MA + 10 each turn performing, all allies | about 20 / turn | about 23 / turn | 0.5 / turn |
| Encore Step | 5% max HP to allies within 2, each move | 12 | 15 | 0.3 |

- **Verdict:** fine. Seraph Song and Life's Anthem barely scale with level (the flat Y), so they fade late.

### Other heals

| Ability | Effect | Lv30 | Hits undone | Verdict |
|---|---|---|---|---|
| Chant | caster pays max HP / 5, target heals 2× that | 92 for a Squire-sized caster (pays 46) | 2.4 | fine; it has a cost |
| Regen (status) | the game's per-turn tick (32 ticks in our status data) | | | fine; it scales with max HP |
| Geomancer bonuses | Potion or Ether for itself | | | fine; small |
| Lifefont | after each move | | | not read here; check the test log |

### Drains (heal the caster)

| Ability | Effect | Lv30 | Hits undone |
|---|---|---|---|
| Drain, Invigoration | 25% of the target's max HP | 58 off a Squire | 1.5 dealt + 1.5 healed |
| Shadowblade (unique) | PA × WP dealt, and healed | 120 | 3.2 dealt + 3.2 healed |
| Sanguine Sword | see the audit, item 4 | | |

- Shadowblade is part of audit item 3 (Holy and Dark Sword). Its heal follows its damage.

## MP restore vs spell costs

**Spell costs:**

| Tier | Cost |
|---|---|
| Tier 1 | 4–8 |
| Tier 2 | 10–16 |
| Tier 3 | 20–32 |
| Tier 4 | 40–54 |
| Summons | 35–80 (Bahamut 80) |

**MP restores:**

| Source | Restore | Lv30 (about 100 MP) | Worth |
|---|---|---|---|
| Ether | 10 + 10% | 20 | 2–3 tier-1 casts or 1 tier-2 |
| High Ether | 25 + 20% | 45 | 1 tier-3 cast |
| Elixir | full | | |
| Chakra | half its HP heal (about 48), to every neighbour | 48 each | a tier-3 cast each, free |
| Empowerment | 33% of the target's max MP | | |
| Syphon | 25% of the target's max MP | | |
| Seraph Song (MP roll) | (MA + 20) / 2, about 15 | 15 | |
| Bizen Osafune (MP damage, formula 33) | MA × 4 | about 36 | strips a tier-3 cast's worth from each foe, free |
| Manafont, Mana Shield, Absorb MP | | | not read here |

## Proposals

- **H1. Murasame:** put it in the core as healing, at about Cura level. Use MA × 5 × 0.65 (ignores Faith, as Draw Out
  does). That's about 29 / 38 a unit (0.8 hits), over an area, for free.
- **H2. Chakra:** lower it to PA × 3, which is about 58 / 76 (1.5 hits), and keep the Brawler. Give MP at a quarter of
  the HP instead of a half, so it's not a free High Ether to every neighbour.
- **H3. Seraph Song and Life's Anthem:** make the flat part scale with MA. Seraph Song would be MA × 3 (about 30 at
  Lv30, 40 at Lv50), so it keeps pace with HP. Life's Anthem would be MA × 2 a turn.
- **H4. Bizen Osafune:** put it in the core, at MA × 2 MP (about 18), so it's an MP drain, not a full MP wipe.
- **H5. Drain and Invigoration:** leave them at 25%. Watch them: a drain undoes 1.5 hits and deals 1.5.
- **H6. Raise:** leave it at 50%. Arise: leave it at 100%; its 50 MP and area are its cost.
- **H7. Items:** no change. They already follow max HP.
- **H8. Cure line:** no change; it's on target. If healers feel weak in the test, raise Cure to Y12. That's 1 hit.
- **H9. Check in the test:** Phoenix Down's HP roll, Lifefont's heal and the real max MP. I couldn't read those here.

Pick by number. None of these is built.

## Revision: Regabond's target (2026-12-30)

Regabond: a heal should feel meaningful but not overly strong, about 1.5–2.0 hits for one action. One hit is about 38 at
Lv30 and 50 at Lv50.

The goals:
- A single-target heal is about 1.75 hits.
- An area or free heal is about 1.5.
- A costly top-tier heal is about 2.0.
- Revives, Chant (it has an HP cost), the per-turn ticks (Regen, Life's Anthem, Encore Step) and the drains are left
  out.

| # | Heal | Now (hits) | New | Lv30 | Lv50 | Hits |
|---|---|---|---|---|---|---|
| H1 | Murasame (area, free) | MA × 12, outside the core (2.8) | MA × 10 in the core (no Faith) | 58 | 76 | 1.5 |
| H2 | Chakra (Monk and neighbours, free) | PA × 5 (2.6), MP half | PA × 3.5 (Brawler kept), MP a quarter | 68 | 89 | 1.8 |
| H3 | Seraph Song (allies within 4, free) | MA + 20 (0.8) | MA × 6 | 60 | 78 | 1.6 |
| H3b | Life's Anthem (each turn performing) | MA + 10 | MA × 2 | 20 | 26 | 0.5 a turn |
| H8 | Cure (single, 6 MP) | Y11 (0.95) | Y19 | 62 | 81 | 1.6 |
| H8b | Cura (area 1, 10 MP) | Y17 (1.5) | no change | 56 | 73 | 1.5 |
| H8c | Curaga (area 2, 24 MP) | Y22 (1.9) | Y20 | 66 | 86 | 1.7 |
| H8d | Curaja (area 1, 24 MP) | Y29 (2.5) | Y23 | 75 | 98 | 2.0 |
| H8e | Moogle (area 3, 35 MP) | Y8 (0.7) | Y15 | 49 | 64 | 1.3 |
| H7 | Potion | 20 + 10% (1.1) | 25 + 15% | 60 | 70 | 1.6 / 1.4 |
| H7b | High Potion | 40 + 20% (2.3) | 30 + 20% | 76 | 90 | 2.0 / 1.8 |
| H7c | X-Potion | 80 + 30% (3.9) | 40 + 25% | 98 | 115 | 2.6 / 2.3, the premium item |
| H4 | Bizen Osafune (MP damage) | MA × 4 | MA × 2 in the core | 18 MP | 23 MP | |

The spell heals keep Faith, so low-Faith casters and targets heal less. Raise, Arise, Chant, Regen, Encore Step and
the drains stay as they are.
