# Bland items after gear normalization (2026-12-30, read-only; nothing built)

Regabond: now that weapon power and armour are flat, which items feel bland?

**What "flat" means now:**
- Every weapon of a type has the same WP. Swords 5, knight swords 7, katanas 4, knives 4, ninja blades 3, axes and
  flails 7, bows 4, spears 5, crossbows 6, guns 5.
- Every armour piece of a class has the same HP/MP. WotL Legendary weapons keep their own WP.
- So an item with no line under its description (no proc, element, stat, status, grant or range) is a copy of every
  other plain item of its type.

**What I checked:** the live item.en descriptions, which our text passes write from the real data, plus
ItemWeaponData and ItemArmorData.

**Tier column:** E = early (first shops, meant to be mundane), N = normal, L = Legendary (★). Early items may stay
plain; the problem is when two or three of them are identical.

**Item rules used for the proposals:**
- every item has a role;
- early gear is mundane;
- the feel is grounded and medieval;
- Legendary items are unique;
- the "Mythril = MA +1" rule that Mythril Sword and Mythril Vest already follow.

## Count per slot

| Slot | Items in a flagged row | Of which Legendary |
|---|---|---|
| Weapons | 44 | 13 |
| Shields | 9 | 1 |
| Helmets and hats | 18 | 2 |
| Body armour, clothes and robes | 18 | 1 |
| Accessories | 4 | 0 |
| **Total** | **93** | **17** |

These counts include the plain early items that sit next to a twin. Some of them can stay plain (marked "fine" or
"plain" in the proposal), so the number that really needs a change is about 70.

## Top 10 (my order: most visible or most wrong first)

1. **B1. Legendary weapons that are only a number.** Materia Blade (WP 5, the same as a Broadsword), Onion Sword,
   Francisca, Golden Axe, Orochi, Moonsilk Blade, Ras Algethi, Fomalhaut, Gae Bolg, Gungnir, Sagittarius Bow. They break
   the "Legendary is unique" rule.
2. **B2. Maximillian:** a Legendary heavy armour with nothing but Move -1.
3. **B3. Ribbon, Barrette and Hairband:** three identical "most status ailments" pieces.
4. **B4. Seven plain heavy armours** (Leather Armor .. Genji Armor): all identical, all Move -1.
5. **B5. Seven plain helmets** (Leather Helm .. Genji Helm).
6. **B6. Seven plain shields** (Escutcheon .. Genji Shield).
7. **B7. Axes:** Battle Axe, Giant's Axe and Slasher are identical.
8. **B8. Exact twins:**
   - PA +1: Headgear = Headband; Jujitsu Gi = Power Garb.
   - Speed +1: Green Beret = Lambent Hat.
   - MA +1 and Evasion +8%: Mythril Vest = Wizard Clothing.
   - Robes: Hempen Robe = Silken Robe.
   - Flails: Iron Flail = Morning Star.
   - Spears: Partisan = Obelisk (Immobilize).
9. **B9. Late plain weapons:** Diamond Sword, Ashura, Kiku-ichimonji, Gastrophetes, Artemis Bow, Dragon Whisker,
   Whale Whisker, Wyrmweave Silk. These are mid- or late-game buys with no reason to pick them.
10. **B10. The Genji set:** Genji Shield, Helm and Armor are plain. Only the Gloves do something.

## Proposals

### Weapons
| # | Item | Tier | Now | Proposal |
|---|---|---|---|---|
| B1a | Materia Blade | L | WP 5, nothing | Cloud's sword: WP 7 like a knight sword, and his Limits cost no Limit charge... or simply MA +2 and immune Stop (SOLDIER). My pick: MA +2, immune Stop |
| B1b | Onion Sword | L | WP only | the joke weapon: weak WP 3, but +1 to every stat while the whole Onion set is worn (needs a hook) - or plain "PA +1, MA +1, Speed +1" |
| B1c | Francisca | L | WP only | thrown axe: the cleave hits both side tiles at full damage (no half) |
| B1d | Golden Axe | L | WP only | Grants Reraise (battle start), "golden" |
| B1e | Orochi | L | WP only | Ninja: Water element, 19% Poison (the serpent) |
| B1f | Moonsilk Blade | L | WP only | Ninja: Evasion +15% (moonlight) |
| B1g | Ras Algethi | L | range 8 | gun: on hit 19% Slow (a heavy round) |
| B1h | Fomalhaut | L | range 8 | gun: Fire element, Faith/3% casts Firaga |
| B1i | Gae Bolg | L | range 2 | spear: Jump damage +50% while equipped |
| B1j | Gungnir | L | range 2 | spear: Holy element, Grants Protect |
| B1k | Sagittarius Bow | L | range 5 | bow: arrows pierce (strike the tile behind for half, like the axe cleave in a line) |
| B11 | Perseus Bow | L | range 6 only (Yoichi has range 6 + proc) | 19% Stone ("Medusa") |
| B12 | Vesper | L | Speed -1 only | flail: knockback 80% instead of 40% |
| B7 | Battle Axe / Giant's Axe / Slasher | E/N/N | identical | Battle Axe plain (early); Giant's Axe Speed -1 but PA +1 (heavy); Slasher 19% Disable (hamstring) |
| B13 | Iron Flail / Morning Star | E/N | identical | Iron Flail plain (early); Morning Star 19% Stun-like: Immobilize |
| B14 | Broadsword / Longsword / Iron Sword | E/E/E | identical | Broadsword plain; Longsword Evasion +5% (reach and parry); Iron Sword PA +1, Speed -1 (heavy) |
| B15 | Ninja Blade / Kodachi | N/N | plain | Ninja Blade Speed +1; Kodachi Evasion +10% (parry) |
| B16 | Mythril Knife / Main Gauche | E/N | copy Dagger (Poison) | Mythril Knife MA +1 instead of Poison (Mythril rule); Main Gauche Evasion +15% instead of Poison (parrying dagger) |
| B17 | Diamond Sword | N | plain | Halves Earth (stone-hard) |
| B18 | Platinum Sword | N | M-Ev +10% only | keep, add immune Silence (the white metal theme) |
| B19 | Ashura / Kiku-ichimonji | N/N | plain katanas | Ashura Fire element; Kiku-ichimonji Wind element + boosts Wind |
| B20 | Partisan / Obelisk | N/N | both Immobilize | Partisan keeps Immobilize; Obelisk 19% Stone (the stone pillar) |
| B21 | Javelin (99) / Spear / Dragon Whisker | E/N/N | plain | Javelin plain (early); Spear Evasion +5%; Dragon Whisker double damage to dragons and hydras (or 19% Disable) |
| B22 | Romandan Pistol / Bowgun | E/E | plain | fine as early plain; optional Romandan Pistol range 8 (the sniper) |
| B23 | Gastrophetes | N | plain late crossbow | range 5 (siege crossbow: the longest crossbow) |
| B24 | Longbow / Silver Bow / Artemis Bow | E/N/N | plain | Longbow plain; Silver Bow 2x damage to Undead; Artemis Bow Holy element |
| B25 | Cypress Pole / Whale Whisker | E/N | plain | Cypress Pole plain; Whale Whisker Water element, 19% casts Torrent |
| B26 | Wyrmweave Silk | N | plain | 19% Slow (binding silk) |
| B27 | Javelin (106) | - | duplicate name and stats of 99 | rename to "Pike" or drop from shops (it is the throwing-ammo javelin) |

### Shields (shields are flat; evade is the only stat)
| # | Item | Tier | Proposal |
|---|---|---|---|
| B6a | Escutcheon, Buckler | E | Escutcheon plain; Buckler Evasion +5% more (small and quick) |
| B6b | Bronze Shield, Round Shield | E/N | Bronze plain; Round Shield immune Immobilize |
| B6c | Platinum Shield | N | Halves Holy (white metal) |
| B6d | Crystal Shield | N | Grants Reflect-lite: immune Silence + MP +10 |
| B6e | Genji Shield | N | see B10 |
| B6f | Mythril Shield | N | has immune Silence; add MA +1 (Mythril rule) |
| B6g | Onion Shield | L | see B1b (set bonus) |

### Helmets and hats
| # | Item | Tier | Proposal |
|---|---|---|---|
| B5a | Leather Helm, Bronze Helm | E | plain is fine (two early tiers) |
| B5b | Iron Helm | E/N | immune Sleep (hard to knock out) |
| B5c | Barbut | N | immune Blind (closed face, like Close Helmet) - move Close Helmet to immune Confuse? Simpler: Barbut HP +10% |
| B5d | Mythril Helm | N | MA +1 (Mythril rule) |
| B5e | Platinum Helm | N | Halves Holy |
| B5f | Genji Helm | N | see B10 |
| B5g | Vanguard Helm, Onion Helm | L | Vanguard Helm: Grants Protect + immune Stop; Onion Helm: set bonus (B1b) |
| B8a | Headgear / Headband | N/N | Headgear PA +1; Headband PA +1 and immune Confuse (focus) |
| B8b | Green Beret / Lambent Hat | N/N | Green Beret Speed +1; Lambent Hat Speed +1 and immune Blind (light) |
| B3 | Hairband / Barrette / Ribbon | N/N/N | Hairband: immune the mind statuses (Confuse, Charm, Berserk, Sleep); Barrette: the body statuses (Poison, Blind, Silence, Toad, Stone); Ribbon keeps all (the top one) |
| B28 | Black Cowl / Golden Helm | N/N | both immune Doom; Black Cowl immune Doom + Undead (dark cloth) |

### Body armour, clothes and robes
| # | Item | Tier | Proposal |
|---|---|---|---|
| B4a | Leather Armor, Linen Cuirass, Bronze Armor | E | plain early; Linen Cuirass no Move -1 (light) |
| B4b | Chainmail | N | immune Immobilize? (taken by Carabineer) -> Evasion +5% (rings deflect) |
| B4c | Mythril Armor | N | MA +1 (Mythril rule) |
| B4d | Plate Mail | N | Halves Earth / physical knockback immune (heavy) |
| B4e | Genji Armor | N | see B10 |
| B2 | Maximillian | L | Grants Protect + immune Stop, Slow (the walking fortress) |
| B29 | Clothing / Leather Clothing / Leather Plate | E/E/E | Clothing plain; Leather Clothing Speed... no: Move +0, Jump +1; Leather Plate immune Poison |
| B8c | Jujitsu Gi / Power Garb | N/N | Jujitsu Gi PA +1, Evasion +10% (keep); Power Garb PA +2, no evasion (raw power) |
| B8d | Mythril Vest / Wizard Clothing | N/N | Mythril Vest MA +1 (Mythril rule, keep); Wizard Clothing MP +20 and immune Silence |
| B8e | Hempen Robe / Silken Robe | E/N | Hempen plain; Silken Robe immune Sleep |
| B30 | Luminous Robe | N | Halves Holy, Dark (light and shadow) |

### Accessories
| # | Item | Tier | Proposal |
|---|---|---|---|
| B31 | Shoulder Cape, Leather Cloak | E | plain early is fine (cloak evade) |
| B32 | Elven Cloak | N | immune Slow (light-footed) |
| B33 | Featherweave Cloak | N | Grants Float (feather) - Winged Boots also do; or Halves Wind |

### B10. The Genji set
Genji Shield, Helm and Armor are plain; the Gloves have PA +2, MA +2. Proposal: each Genji piece is a little better
than its class (HP or evade +10%) and the full set grants Haste... needs a set hook. Without a hook: Genji Shield
Evasion +5% more, Genji Helm immune Confuse, Genji Armor Grants Protect.

## Notes
- **Set bonuses** (Onion, Genji) need code: a check at battle start. No per-frame work.
- **Mythril rule:** Mythril Helm, Shield, Armor and Knife would join Mythril Sword and Mythril Vest at MA +1.
- **Not flagged:** items whose only feature is small but real. Rod and Oak Staff (MA +1), Leather Cap and the plain
  early pieces where there is only one of a kind, Gokuu's Pole (range 3).
- **WotL Legendary descriptions** use the game's old wording ("While equipped ..."). They were not rewritten in our
  label style. That's a separate text task.
