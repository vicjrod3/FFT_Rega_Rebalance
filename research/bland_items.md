# Bland items after gear normalization (2026-12-30, read-only; nothing built)

Regabond: now that weapon power and armour are flat, which items feel bland?

**What "flat" means now:**
- Every weapon of a type has the same WP. Swords 5, knight swords 7, katanas 4, knives 4, ninja blades 3, axes and
  flails 7, bows 4, spears 5, crossbows 6, guns 5.
- Every armour piece of a class has the same HP/MP. The WotL weapons are flattened too (WotLItemWeaponData:
  swords 5, knight swords and axes 7, ninja blades 3, spears 5).
- **Still different between items (checked 2026-12-30 after Regabond's Materia Blade question):**
  - **Weapon evade (W-Ev).** It only counts with Parry: Main Gauche 40, Kodachi 20, Nagnarok 50, Defender 45,
    Materia Blade 30, Save the Queen 30, Excalibur 35, Ragnarok and Chaos Blade 20, cloths 50, staves and poles 20,
    most others 5-15.
  - **Range.** Guns 7, bows 5 (Yoichi and Perseus 6), harps and books 3, spears and poles 2 (Gokuu's Pole 3).
  - **Shield evade.** Shields are NOT flat: each has its own physical / magic evade, from Escutcheon 0/5 up to
    Escutcheon II 45/35, so they have a progression.
  - **Cloak evade.** Cloaks are not flat either: Leather Cloak 18/8, Mage's Cloak 8/20, Elven Cloak 28/12,
    Vampire Cape 15/35, Featherweave Cloak 40/15.
  - **Item evasion (ItemEvasion.txt, our battle code):**
    - Clothes: physical 5 / 8 / 10 / 12 / 15.
    - Robes: magic 5 / 8 / 10 / 12 / 15.
    - Thief's Cap: physical 10.
    - Platinum Sword: magic 10.
    - Helmets, hats and heavy armour: 0.
    - It's shown in the descriptions ("Evasion +5%").
  - **When W-Ev matters:** only with a Parry reaction. The Knight has Parry built in (EvasionHooks, with the Generic
    innates option), so knight swords and swords on a Knight parry with their W-Ev. Everyone else needs Parry
    equipped.
  - The WotL Legendaries' W-Ev wasn't read (their base table is the game's); their descriptions show no
    evade line.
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
| Weapons | 40 | 11 |
| Shields | 2 | 0 |
| Helmets and hats | 17 | 1 |
| Body armour, clothes and robes | 18 | 1 |
| Accessories | 0 | 0 |
| **Total** | **77** | **13** |

**Corrected 2026-12-30 (evasion counted):**
- Shields and cloaks have evade progressions.
- Items whose evasion differs from their neighbours are not counted as bland. The Main Gauche, Kodachi and Materia
  Blade are off the list (see "Evasion is the only identity" below).
- Same-type items with the same evasion are still twins: the swords at 15, the clothes trio at 5, Hempen / Silken
  Robe at 5.

These counts include the plain early items that sit next to a twin. Some of them can stay plain (marked "fine" or
"plain" in the proposal), so the number that really needs a change is about 58.

## Top 10 (my order: most visible or most wrong first)

1. **B1. Legendary weapons that are only a number.**
   Francisca, Golden Axe, Orochi, Moonsilk Blade, Ras Algethi, Fomalhaut, Gae Bolg, Gungnir, Sagittarius Bow. They break
   the "Legendary is unique" rule. The Materia Blade has W-Ev 30, but Cloud has no Parry of his own: see below.
2. **B2. Maximillian:** a Legendary heavy armour with nothing but Move -1.
3. **B3. Ribbon, Barrette and Hairband:** three identical "most status ailments" pieces.
4. **B4. Seven plain heavy armours** (Leather Armor .. Genji Armor): all identical, all Move -1.
5. **B5. Seven plain helmets** (Leather Helm .. Genji Helm).
6. **B6. Shields:** Genji Shield (40/5) nearly copies the Platinum Shield (38/5); the Mythril Shield misses the
   Mythril rule. The rest have an evade progression.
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

## Evasion is the only identity (not counted as bland)
| Item | Evasion | Meaningful? | Optional |
|---|---|---|---|
| Materia Blade (L) | W-Ev 30 (swords 15) | Only with Parry equipped; Cloud has none built in. The bonus Materia Blade+ (256) has MA +3 (bonus row 21, shared with the Staff of the Magi) | B1a: MA +2 and immune Stop (SOLDIER), or MA +3 like the Plus |
| Main Gauche | W-Ev 40 (knives 15) | Only with Parry; knife users (Thief, Chemist, Ninja) have none built in | swap its Poison for "Evasion +5%" so it shows without Parry |
| Kodachi | W-Ev 20 (ninja blades 5-10) | Only with Parry | none needed |
| Defender, Save the Queen, Excalibur | W-Ev 45 / 30 / 35 | Yes: knight swords on a Knight, who parries built in | they have grants too |
| Platinum Sword | magic evasion 10 | Yes, always (ItemEvasion) | B18 adds immune Silence |
| Shields, cloaks | their own physical / magic evade | Yes, always | none |

## Proposals

### Weapons
| # | Item | Tier | Now | Proposal |
|---|---|---|---|---|
| B1a | Materia Blade | L | evasion-only (W-Ev 30), see the table above | MA +2 and immune Stop, just under the Plus; or MA +3 like the Plus |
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
| B14 | Broadsword / Longsword / Iron Sword | E/E/E | identical, all W-Ev 15 (the Knight parries with it) | Broadsword plain; Longsword Evasion +5% (reach and parry); Iron Sword PA +1, Speed -1 (heavy) |
| B15 | Ninja Blade | N | plain, W-Ev 5 (Kunai 10, Kodachi 20) | Speed +1. (The Kodachi is off the list: W-Ev 20) |
| B16 | Mythril Knife | E | copies the Dagger (Poison) | MA +1 instead of Poison (Mythril rule). The Main Gauche is fine: W-Ev 40, the parrying dagger |
| B17 | Diamond Sword | N | plain, W-Ev 15 like every sword | Halves Earth (stone-hard) |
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

### Shields (each has its own physical / magic evade: not flat)
| # | Item | Tier | Proposal |
|---|---|---|---|
| B6a | Genji Shield | N | 40/5, nearly the Platinum Shield (38/5): see B10 |
| B6b | Mythril Shield | N | has immune Silence; add MA +1 (Mythril rule) |

### Helmets and hats
| # | Item | Tier | Proposal |
|---|---|---|---|
| B5a | Leather Helm, Bronze Helm | E | plain is fine (two early tiers) |
| B5b | Iron Helm | E/N | immune Sleep (hard to knock out) |
| B5c | Barbut | N | immune Blind (closed face, like Close Helmet) - move Close Helmet to immune Confuse? Simpler: Barbut HP +10% |
| B5d | Mythril Helm | N | MA +1 (Mythril rule) |
| B5e | Platinum Helm | N | Halves Holy |
| B5f | Genji Helm | N | see B10 |
| B5g | Vanguard Helm | L | Grants Protect + immune Stop |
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
None flagged. The cloaks have an evade progression (Leather 18/8, Mage's 8/20, Elven 28/12, Vampire 15/35,
Featherweave 40/15), and the other accessories each carry a stat, status or grant.

### B10. The Genji set
Genji Shield, Helm and Armor are plain; the Gloves have PA +2, MA +2. Proposal: each Genji piece is a little better
than its class (HP or evade +10%) and the full set grants Haste... needs a set hook. Without a hook: Genji Shield
Halves Dark (it nearly copies the Platinum Shield's 38/5 today), Genji Helm immune Confuse, Genji Armor Grants Protect.

## Notes
- **Set bonuses** (Genji) need code: a check at battle start. No per-frame work.
- **The Onion set is already unique** and is off this list.
  - The game's equip check locks items 262, 288, 293, 301 and 310 (Onion Sword, Shield, Helm, Armor, Gloves) to the
    Onion Knight's job rows 161 and 164.
  - The Onion Gloves (WotL bonus row 102) carry a long immunity list.
  - In WotL Restoration's own data the set is the end-game set: Onion Sword WP 50, Onion Shield 80/75, Helm HP 200,
    Armor HP 250.
  - Regabond 2026-12-30: Legendary tier, a bit above flat. It's now WP 7, 40/40, Helm HP 20 and Armor HP 44.
- **Material families (Regabond 2026-12-30). Replaces the old blanket "Mythril = MA +1" rule.** Proposals only, not built:
  - **Mythril = magick, each piece its own way:**
    | Item | Now | Proposal |
    |---|---|---|
    | Mythril Knife | 19% Poison, Speed +1 | 19% Silence on hit instead of Poison (stops spells) |
    | Mythril Sword | MA +1 | keep MA +1 |
    | Mythril Spear | immune Silence | Halves Lightning (the dragoon's thunder) |
    | Mythril Gun | MA +1 (guns scale by level, so it does little) | Halves Ice |
    | Mythril Bow | MA +1 | keep MA +1 |
    | Mythril Shield | immune Silence | keep (built) |
    | Mythril Helm | nothing | MA +1 |
    | Mythril Armor | Move -1 | Magic evasion +8% (ItemEvasion) |
    | Mythril Vest | MA +1 | keep (built) |
    So MA +1 stays on 4 pieces. The others get Silence, element halves or magic evasion.
  - **Gold = Faith up, Dark resist, Holy boost:**
    | Item | Now | Proposal |
    |---|---|---|
    | Golden Shield | halves Dark | keep (built) |
    | Golden Armor | boosts Holy | keep |
    | Golden Staff | halves and boosts Holy, casts Holy | keep |
    | Golden Helm | immune Doom | halves Dark instead (shares the Golden Shield's row 72) |
    | Gold Hairpin | immune Silence | Faith at battle start (a starting-status row; needs a free row: 54 or 70) |
    | Golden Axe (L) | WP only | boosts Holy and halves Dark (a new row) |
  - **Flagged by the families:** Crystal Mail (starting Shell: Crystal should be Stone) and Diamond Helm (immune Confuse:
    Diamond should be Protect).
- **Not flagged:** items whose only feature is small but real. Rod and Oak Staff (MA +1), Leather Cap and the plain
  early pieces where there is only one of a kind, Gokuu's Pole (range 3).
- **WotL Legendary descriptions** use the game's old wording ("While equipped ..."). They were not rewritten in our
  label style. That's a separate text task.
