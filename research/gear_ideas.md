# Gear ideas from other mods, for "options, not progression" (2026-12-28, research only)

## Sources

I diffed each mod's item tables (ItemData, ItemWeaponData, ItemArmorData, ItemEquipBonusData, ItemOptionsData, ItemShieldData, ItemAccessoryData) field by field against vanilla. The diff script is my own; I ran no mod executable.

Mods with item changes:

| Short name | Mod | Author |
|---|---|---|
| **AN** | Antidote | wakkoswami |
| **DE** | Difficulty Enhanced, Original Edition | ninjere |
| **XII** | FFTIVC XII | Nyoki |
| **IR** | Ivalice ReMixed | port, unofficial |
| **MG** | Medicine's Gameplay Balance | Medicine |
| **MI** | Medicine's Item Balance | Medicine |

- MI carries the same item changes as MG, so the tables cite MG only.
- Antidote's "AI" mentions are about enemy AI; none of these mods has a no-AI notice. The Nenkai modloader stays excluded.
- The other archives (Harder Story Battles, Enhanced Encounters, Combined Arms, Monster Equipment, WotL Restoration, etc.) change no item stats, or only TypeFlags, levels and shops.
- If any of this is published, credit the authors above.

## How to read the "fits?" column

The rules it checks against:
- equipment gives options rather than progression;
- early items sit on the same baseline;
- utility items trade offense for other benefits;
- the decided family rules:
  - knives: +1 Speed / Poison;
  - flails: knockback 40%;
  - rods: the cantrip;
  - axes: the cleave;
  - no family effect for ninja blades, spears, bows, crossbows or books (single items may have one).

Values in that column:
- **Yes:** fits as is.
- **Adapt:** fits with a change.
- **No:** clashes with a rule, with the reason.

**Table limits:**
- The equip-bonus table is full (85 rows, ids ≤ 84). New passives must reuse a row that has the same bonus, or replace one.
- On-hit effects use the weapon's option slot: formula 2 casts an ability, any other formula inflicts a status.

## Weapons

### Knife (family: +1 Speed, Poison where none)

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| +1 Speed on every knife | DE | Yes. It is our family rule. | all knives |
| Higher evasion (W-Ev 10–20) for the light weapon | AN, MG | Yes, a defensive option for low damage. | Dagger, Mythril Knife, Orichalcum Dirk |
| Statuses that roll separately (each status checked on its own) | IR | Adapt. Fine for knives that list two or more statuses. | Blind Knife, Mage Masher, Zwill |
| One element per knife (Water, Earth, Dark, Holy, Fire) | DE | Yes, an element option at the same power. | Mythril Knife Water, Assassin's Dagger Fire |
| Dispel on hit (Main Gauche cancels buffs) | DE | Yes, a utility knife. | Main Gauche |
| Slow on hit for a late knife | AN | Adapt. Use Slow in place of Poison, not as well. | Orichalcum Dirk |
| Wind Slash cast | DE, MG | Yes, it is already ours (Air Knife). | Air Knife |
| KO / Doom chance | MG | No. Too swingy for an options set; keep Doom. | — |

### Ninja blade (no family effect)

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| +1 PA and +1 Speed on all | DE | No as a family effect. Adapt as one item. | Ninja Longblade |
| Elements (Wind, Water, Earth, Fire) | DE, IR | Yes, per item. | Kodachi Water, Koga Fire |
| Element boost of the *opposite* element (Iga Earth-strong while it hits Water) | IR | Yes, a hybrid for Ninja casters. | Iga, Koga |
| Dispel on hit | MG | Yes, one item. | Kunai |
| Blind on hit | DE | Yes, one item. | Kunai (if not Dispel) |

### Sword / Knight sword

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Element per sword plus one status | DE | Yes, a set of equal swords with different riders. | Mythril Sword Water, Coral Sword Silence, Platinum Sword Holy |
| Immune to Slow on the Mythril Sword | DE | Yes, a defensive option. | Mythril Sword |
| A sword that casts a tier-1 or tier-2 spell (Iron Sword Fira, Coral Sword Thundaga) | MG | Adapt. Tier 1 only, at a low rate (spellblade-like), or it overlaps the rods. | Coral Sword |
| Gravity on hit | MG | Adapt. Percent damage; utility, at the utility share. | Platinum Sword |
| Defender: Defending (Guard) or Regen as its passive | DE, MG | Yes, defense in exchange for offense. | Defender |
| Save the Queen: Protect + Shell | XII | Yes, at utility power. | Save the Queen |
| Excalibur Haste as a *starting* status rather than permanent | DE | Yes. It softens a permanent buff into an opener. | Excalibur |
| Ragnarok: null to Undead/Vampire/Toad + all-element boost | XII | Yes, a Legendary. | Ragnarok |
| Chaos Blade: Regen at start only, absorbs Dark | DE | Yes, a Legendary. | Chaos Blade |
| Sleep Blade with many statuses rolled separately | IR | No. Too much in one item. | — |

### Katana

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Each katana casts a geomancy-style ability (Contortion, Tanglevine, Sinkhole, Torrent, Sandstorm, Tremor) | XII | Yes, the strongest "options" idea. Equal power, a different cast and element each. Pairs with Draw Out. | the 8 common katanas |
| Each katana gets an element and +1 MA | DE | Adapt. Elements yes; +1 MA only on one item. | — |
| Masamune: Stone or Will-o'-the-Wisp | DE, XII | Adapt. A Legendary effect. | Masamune |
| Muramasa: Dark, null Undead, Doom on hit | XII, MG | Yes, a cursed-blade item. | Muramasa |

### Axe (family: cleave 100/50)

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Rend Helm / Armor / Weapon on hit | AN, MG | No. Regabond already rejected it (P10, research/equipment_audit.md: axes are area melee instead). | — |
| Immobilize / Doom on hit | DE | Adapt. Immobilize yes, Doom no. | Giant's Axe |

### Rod (family: cantrip)

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Elemental boost on the rod (the vanilla model) | DE | Yes. It makes the cantrip stronger, as the boost is the rod's point. | Flame / Ice / Thunder Rod |
| Dragon Rod: all three elements boosted, or halved/absorbed | AN, IR | Yes, a defense-or-offense pick. | Dragon Rod |
| Rods with range 3–4 (magic bolt) | MG | No. The rod's trade-off is melee range (Regabond). | — |
| Poison / Faith statuses rolled separately | IR | Yes. | Poison Rod, Rod of Faith |

### Staff

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Staves deal MA-based damage (formula 7) | XII | Adapt. Our core can use MA as the stat for staves. | all staves |
| Cures on hit (Serpent Staff cures Poison; White Staff cures many statuses) | XII, MG | Yes, a healer's utility staff. | White Staff, Serpent Staff |
| Healing Staff: Regen | XII | Yes. | Healing Staff |
| Zeus Mace: Lightning, halves Lightning | XII, IR | Yes, a Legendary. | Zeus Mace |
| Staff of the Magi: Holy/Dark with halved Holy/Dark | XII | Yes, a Legendary. | Staff of the Magi |
| Golden Staff: Holy absorb, weak to Dark, Reraise | MG | Adapt. Too much; pick one. | Golden Staff |

### Flail (family: knockback 40%)

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| An element per flail with a matching cast (Torrent, Magma Surge, Contortion, Unholy Darkness) | AN | Adapt. The element yes; the cast would replace knockback, so no. | Iron Flail Water, Morning Star Earth |
| Blind / Silence / Poison / Stone on hit | DE, MG | Adapt. A status rider at a low rate with knockback; one per item. | Scorpion Tail Poison |
| Morning Star +1 Speed | XII, MG | Yes, one item. | Morning Star |
| Powersap on hit | MG | Yes, the "heavy weapon tires the target" idea. | Iron Flail |

### Guns, crossbows, bows

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Guns: range 8 → 6–7, evasion 10 | AN, MG | Yes. It trades reach for safety and evens guns with bows. | all guns |
| Element boost on the magic guns (Glacial Gun boosts Ice) | XII | Yes. | Glacial / Blaze Gun, Blaster |
| Guns dual-wieldable | MG, Dual Wield Guns mod | Adapt. Dual Wield doubles the bonuses; check the numbers. | — |
| Crossbow and bow statuses (Slow, Charm, Silence, Poison) | DE, MG | Yes, per item (no family effect). | Silver Bow Silence, Crossbow Slow |
| Range +1 on a heavy crossbow or Perseus | XII | Yes, a range option against power. | Perseus Bow |
| +1 Move / Jump on bows | DE, XII | No as a family effect; yes on one item. | Artemis Bow |
| A bow that casts a spell (Ice Bow Blizzard, Yoichi Firaga) | DE, XII, MG | Adapt. Tier 1 at most; a Legendary can do more. | Ice Bow |
| Yoichi: starts Invisible | MG | Yes, a Legendary. | Yoichi Bow |

### Books, polearms, poles, instruments, cloths, bags

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Books inflict a strong status (Berserk, Toad, Stop, Traitor) | AN | Yes, per item: a status-caster utility weapon. | Battle Folio Berserk, Bestiary Toad |
| Books with Shell / Regen / all-element boost | MG | Adapt. One effect per book. | Omnilex Regen |
| Spear statuses (Blind, Silence, Poison, Slow) | DE | Yes, per item. | Partisan Poison, Obelisk Slow |
| Mythril Spear: null KO, starting Reraise | MG | Adapt. Reraise as the spear's defensive option. | Mythril Spear |
| Holy Lance strong Holy / weak Dark; Dragon Whisker the opposite | MG | Yes. A trade, not progression. | Holy Lance, Dragon Whisker |
| Poles: Immobilize / Disable / Confuse on hit | DE | Yes, per item: a control utility. | Musk Pole, Iron Fan, Whale Whisker |
| Ivory Pole: Protect + Shell | XII | Yes, a defensive pole. | Ivory Pole |
| Eight-fluted Pole: many immunities | XII | Yes, a defensive pole. | Eight-fluted Pole |
| Faerie Harp: Regen | XII | Yes. | Faerie Harp |
| Instruments: W-Ev 30 | MG | Yes, a defensive instrument. | Faerie Harp |
| Cloths: Confuse / Charm on hit, Float, or a status-immune silk | DE, XII | Yes, per item. | Cashmere Float |
| Bags: reach 2 (lunging), Haste / Protect / Shell / Regen | MG | Adapt. Reach 2 is a real option; one status per bag. | Catskin Bag reach 2, Proudhide Bag Regen |

## Armor

### Heavy armor (Knight HP sink)

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Each mid armor gets one immunity (Slow; Sleep + Blind; Stop; Immobilize; Doom + Sleep) | DE | Yes, the best fit for "options": the same HP, a different immunity. | Leather, Linen, Platinum, Crystal, Diamond |
| A stat trade (+1 PA, +1 MA or +1 Speed) instead of an immunity | DE, MG | Yes, the same HP with a stat option. | Chainmail PA, Mythril MA, Plate Speed |
| Fire absorb, Ice halved, weak to Water | MG | Yes, an elemental armor with a weakness. | Golden Armor |
| Fire / Ice / Lightning halved | MG | Yes. | Crystal Mail |
| Protect permanently on the heavy plate | MG | Adapt. At a lower HP. | Plate Mail |
| Maximillian: Regen + starting Reraise | MG | Yes, a Legendary. | Maximillian |
| Genji: +1 MA + immune Toad | AN | Yes, a Legendary set piece. | Genji Armor |

### Helmets / hats / hair

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Helmets each with one immunity (Sleep + Blind; Silence; Slow + Stop; Charm; Confuse) | DE, MG | Yes. | Iron Helm, Barbut, Mythril Helm, Diamond Helm, Crystal Helm |
| Move / Jump +1 on a light helm | DE | Yes. | Bronze Helm, Close Helmet |
| Hats with +1 Speed, +1 MA or Jump +1 | DE | Yes. | Plumed Hat Speed, Red Hood MA, Leather Cap Jump |
| Black Cowl: Move + Jump | MG | Yes. | Black Cowl |
| Ribbon / Barrette / Hairband as stat items rather than immunity items | MG | No. It removes the Ribbon's identity; keep vanilla. | — |

### Clothing / robes

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| One immunity or Move / Jump per clothing | DE | Yes. | Clothing Move, Leather Plate Jump + Poison |
| Mythril Vest Shell, Adamant Vest Speed | MG | Yes. | — |
| Wizard Clothing: Fire / Ice / Lightning halved | MG | Yes. | Wizard Clothing |
| Robes: Slow / Stop immunity | DE | Yes. | Hempen, Silken |
| White Robe Shell; Black Robe boosts all elements | MG | Yes. | White Robe, Black Robe |
| Luminous Robe: Regen, or Reflect + MA | DE, MG | Adapt. One effect. | Luminous Robe |

### Shields

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| One status immunity or stat per shield (Slow, Poison, Silence, Stop, Disable) | DE | Yes. | Buckler, Round, Diamond, Crystal, Platinum |
| An element absorb with a weakness (Water absorb, weak to Lightning) | MG | Yes, the same pattern as Ice and Flame Shield. | Buckler, Golden Shield |
| Shell / Protect / Regen / Reflect passive | MG | Adapt. One per shield, at lower evasion. | Mythril Shield Shell, Crystal Shield Reflect |
| Genji Shield: all elements halved | IR | Yes, a Legendary. | Genji Shield |

## Accessories

| Idea | Source | Fits? | Suggested items |
|---|---|---|---|
| Rings with a passive Protect / Shell | XII, AN | Yes. | Protect Ring, Magick Ring |
| Reraise as a *starting* status rather than permanent | AN, MG | Yes. It stops a permanent Reraise loop. | Chantage, Angel Ring |
| Guardian Bracelet: starting Protect + Shell | XII | Yes. | Guardian Bracelet |
| Armlets: one more immunity (Charm, Poison) | AN, XII | Yes. | Jade Armlet |
| Element halves on Nu Khai / Guardian (Ice / Fire) | MG | Yes. | Nu Khai, Guardian |
| Cloaks: +1 PA, Silence immunity, Shell, Water null, Move + Jump | DE, MG | Yes, cloaks are good stat-trade slots. | Leather Cloak, Vampire Cape, Featherweave |
| Boots: Hermes immune Slow / Stop; Spiked +1 PA; Winged Float + Regen | MG | Adapt. One effect each. | Hermes Shoes |
| Cursed Ring: bigger stats for Undead | AN, MG | Yes. A real trade (permanent Undead). | Cursed Ring |
| Septième Sens: Haste only (drop Invisible) | MG | Yes. | Septième Sens |

## Cross-cutting ideas

| Idea | Source | Fits? |
|---|---|---|
| Starting status in place of a permanent one (Haste, Regen, Reraise, Protect and Shell at battle start only) | DE, AN, MG, XII | Yes. The best general tool for strong items without progression. |
| Statuses rolled separately in place of all-or-nothing | IR | Yes, for items that list two or more statuses. |
| Element-absorb-with-weakness pattern on armor and shields | MG, vanilla | Yes. An option that always has a downside. |
| Every common item gets one small page-2 effect (immunity, stat or element) | DE | Yes, the core of "options". The full bonus table is the limit: many items can share a row (for example every "+1 Speed" item uses one row). |
| Set bonuses (Genji) | none found | Not in any mod. It would need a DLL check across the slots; possible later. |
| Gear break (Rend) on axes | AN, MG | No. Rejected earlier by Regabond (P10); axes are area melee. |
| Geomancy-style casts on katanas | XII | Yes. |
