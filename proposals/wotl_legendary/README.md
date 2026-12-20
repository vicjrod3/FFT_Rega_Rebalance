# WotL items as Regabond Legendary tier (proposal, 2026-12-20, not installed)

**Problem:** WotL Restoration's 40 items keep vanilla-scale numbers (Onion Sword WP 50, Onion Armor +250 HP, Valhalla
40). Regabond's own best items are about 30% lower, so they'd break the 6-hit pacing.

**Rule I used:**
- **Strictly better** than Regabond's best item of the same kind, by a small, grounded step: +1 WP, or about +10% HP.
- Onion gear is a bit more, since only the Onion Knight can use it.
- **The unique effect stays** wherever it isn't a pile of stacked buffs.

The XMLs here set only numbers (WP, HP/MP, shield evasion). WotL Restoration reads them from a mod's
`FFTIVC/tables/enhanced/`. The effect changes below would go in `WotLItemEquipBonusData.xml` once Regabond agrees.

## Weapons (WP: WotL → proposed)

| Item | WotL | Proposed | Compared with | Effect |
|---|---|---|---|---|
| Moonblade | 20 | 10 | Diamond Sword 9 | Haste while equipped (keep: the item's identity) |
| Onion Sword | 50 | 30 | Chaos Blade 27 | Onion Knight only |
| Ras Algethi / Fomalhaut | 12 / 18 | 10 / 11 | proposed Stoneshooter 9 (WP²: 100 / 121) | range 8 |
| Francisca / Golden Axe | 24 / 30 | 13 / 14 | Slasher 12 | |
| Orochi / Moonsilk Blade | 20 / 26 | 10 / 11 | Iga Blade 10 | Orochi absorbs HP, Dark |
| Nirvana / Dreamwaker | 5 / 5 | 5 / 5 | Healing Staff 4 | MA +3 / +4 → **+2 / +3** |
| Stardust Rod / Crown Scepter | 5 / 5 | 5 / 5 | Dragon Rod 4 | MA +3 / +4 → **+2 / +3** |
| Vesper | 36 | 15 | Morning Star 14 | |
| Sagittarius Bow | 24 | 12 | Perseus Bow 11 | |
| Durandal | 26 | 28 | Chaos Blade 27 | Holy, 40 evasion; Protect + Shell → **Protect only** |
| Gae Bolg / Gungnir | 24 / 29 | 17 / 18 | best polearm 16 | Gungnir Lightning |
| Chaosbringer … Valhalla (Dark Knight) | 16 / 20 / 24 / 32 / 40 | 11 / 14 / 16 / 22 / 27 | vanilla × 0.68 (Regabond's knight-sword ratio) | Dark, procs kept |

## Armour and shields

| Item | WotL HP/MP | Proposed | Compared with | Effect |
|---|---|---|---|---|
| Vanguard Helm | 150/20 | 110/20 | Grand Helm 100/20 | |
| Onion Helm | 200/0 | 120/0 | | Onion only |
| Acacia Hat | 120/20 | 60/15 | Lambent Hat 50/10 | Speed +2 → **+1**; immune to Charm, Berserk, Confuse (keep) |
| Brass Coronet | 60/100 | 40/60 | | MA +3 → **+2**; immune to Silence |
| Grand Armor | 170/0 | 240/0 | Maximillian 220/30 | Regen + Reraise → **Regen only** |
| Onion Armor | 250/0 | 260/0 | | Protect, Shell, Regen, Reraise → **Protect + Shell** |
| Minerva Bustier | 120/0 | 140/20 | Rubber Suit 130/30 | element nullify/halve (keep) |
| Mirage Vest | 120/0 | 140/0 | | Speed +1, immunities (keep) |
| Brave Suit | 160/40 | 150/30 | | Regen + Reraise → **Reraise only** |
| Sage's Robe | 120/100 | 75/95 | Lordly Robe 64/84 | halves all elements (keep) |
| Onion Shield | 80/75 evasion | 70/55 | Regabond best 65/50 | |
| Reverie Shield | 50/25 | 45/35 | | halves all elements |

## Accessories (effects only)

- **Gaius Caligae:** Move +2 (keep; the legendary boot).
- **Brigand's Gloves:** Speed +1 + Haste → **Speed +1 + steal-related bonus** (or keep only Speed +1).
- **Onion Gloves:** status immunities (keep; Onion only).
- **Empyreal Armband:** Speed +1, immune to Immobilize/Stop/Slow (keep).
- **Tynar Rouge:** PA +3, MA +3, Haste, Shell, Protect → **PA +1, MA +1, Protect**.
- **Sage's Ring:** absorb all elements → **halve all elements + strengthen all**. Absorbing all of them removes elemental
  threat entirely.

**Waiting on Regabond:** the numbers, the effect trims, and whether to ship this as part of the "WotL legendary items"
option (with prices from 2.4.x).
