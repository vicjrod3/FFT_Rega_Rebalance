# Shields, cloaks, clothes and robes: no progression, a value budget

Built 2026-12-30 (tools/shields_cloaks.py). Untested.

## Regabond's rules
- Each item is its own combination of physical evasion, magic evasion and traits.
- Evasion goes down as an item's traits get stronger or more numerous. Items do not get better by chapter.
- "The 'progression' by chapter is only in the introduction of game mechanics and expected jobs being unlocked."
  - A later item isn't numerically better. It touches a mechanic the player has met by then.
  - Chapter 1 items are mundane (Blind, Disable, Immobilize, Oil).
  - Later items touch Stop, Stone, Holy and Dark, elements, Invisible, Float and Protect / Shell.
  - Shop chapters are unchanged.
- Clothes and robes are included (Regabond: clothes go flat; robes follow the same rule). Their old ladder of
  5 / 8 / 10 / 12 / 15 is gone.
- Armour HP stays flat per class, as before.

## First threat: when enemies start using each status or element
Regabond: a defensive trait shouldn't show up before enemies use that threat (for example, no KO protection early).

This table comes from my knowledge of the story's enemy line-ups, not from a scan of the encounter files. It should
be checked in N6 or in play.

| Threat | First seen | Who | Items that guard against it (shop chapter) |
|---|---|---|---|
| Fire, Ice, Lightning | Ch1 | Black Mages, Bombs | Flame/Ice Shield (Ch3), Venetian, White Robe (Ch3), Rubber Suit (poach) |
| Poison | Ch1 | Red Panthers, Black Mages | Leather Plate (Ch1) |
| Blind | Ch1 | Goblins | Buckler (Ch1), Close Helmet |
| Oil | Ch1 (our Oil Flask) | Chemists | Ringmail (Ch1) |
| Dark | Ch2 | Gafgarion's sword skills | Golden Shield (Ch2) |
| Silence, Sleep, Confuse, Disable, Stone (Petrify) | Ch2 | Oracles | Mythril Shield (Ch2), Round Shield (Ch2), Brigandine (Ch2), Elven Cloak (Ch3), Crystal Shield (Ch3) |
| Immobilize | Ch2 | Leg Shot (Mustadio's line), Time Mages | Adamant Vest (Ch2) |
| Stop, Slow | Ch2 | Time Mages | Black Garb (Ch3) |
| Earth | Ch2-3 | Geomancers | Diamond Shield (Ch3), Gaia Gear (Ch4) |
| Vampire, Charm | Ch3 | Vampire-type monsters, Mediators, Lucavi | Vampire Cape (Ch3) |
| Holy | Ch3-4 | Holy Swords, Holy | none on these items (Gold boosts Holy, it doesn't resist it) |
| Doom, KO | Ch3-4 | Death and Lucavi skills | none on these items |

**Changes from this table:**
- Buckler and Round Shield swapped traits. Chapter 1 has Blind; Disable only shows up in chapter 2.
- Leather Plate and Adamant Vest swapped traits. Poison is in chapter 1; Immobilize only shows up in chapter 2.
- The Black Garb (Stop) moved to chapter 3 and the Crystal Shield (Stone) moved to chapter 3. They were in chapter 4,
  well after Time Mages and Petrify appear.

## Budget
| Kind | Plain item (P + M) | Each trait point costs | Floor | Legendary |
|---|---|---|---|---|
| Shield | 50 | 6 | 14 | +10 |
| Cloak | 40 | 5 | 10 | +10 |
| Clothes / robe (ItemEvasion.txt) | 16 | 3 | 0 | +5 |

**Trait points:**
- **Elements:** halve 1 element = 1; absorb or nullify = 3; each weakness = -1; boost = 1 per element.
- **Immunities:** minor = 1; major (Stone, Stop, Doom, Confuse, Vampire) = 2.
- **Starting statuses:** Protect, Shell or Float = 2; Invisible = 3.
- **Innate statuses:** Protect, Shell, Regen or Reflect = 3 each; innate Float = 2.
- **Stats:** PA or MA = 2 per point; Speed +1 = 3; Move +1 = 2.

Clothes lean physical and robes lean magic, but each item can split its evasion either way.

## Final table (P / M, points, trait). "new" = trait added in this pass
### Shields
| Item | P/M | Pts | Traits |
|---|---|---|---|
| Escutcheon | 25/25 | 0 | none (plain, balanced) |
| Buckler | 32/12 | 1 | Immune Blind (new; Goblins' eye attacks, chapter 1) |
| Bronze Shield | 40/10 | 0 | none (plain, physical) |
| Round Shield | 20/24 | 1 | Immune Disable (new; Arm Shot and Oracles, chapter 2) |
| Mythril Shield | 14/30 | 1 | Immune Silence |
| Golden Shield | 26/18 | 1 | Halves Dark |
| Ice Shield | 10/34 | 1 | Absorbs Ice, weak Lightning and Earth |
| Flame Shield | 16/28 | 1 | Absorbs Fire, weak Ice and Water |
| Aegis Shield | 4/28 | 3 | Shell (always) |
| Diamond Shield | 32/6 | 2 | Protect at battle start (Diamond = Protect family; was Halves Earth) |
| Platinum Shield | 24/14 | 2 | Shell at battle start (Platinum = anti-magic family; first build had Halves Holy, which is Gold's) |
| Crystal Shield | 18/20 | 2 | Immune Stone (new; shares the Crystal Helm's row). Shop moved from chapter 4 (Bethla) to chapter 3 (Save Rafa) |
| Genji Shield | 38/6 | 1 | Halves Earth (took the Diamond Shield's row; Protect went to Diamond) |
| Escutcheon II | 50/0 | 0 | none ("unrivaled blocking": the pure physical shield) |
| ★ Kaiser Shield | 22/20 | 3 | Boosts Fire, Ice, Lightning |
| ★ Venetian Shield | 12/30 | 3 | Halves Fire, Ice, Lightning |
| ★ Onion Shield | 40/40 | 0 | Onion Knight only. Regabond 2026-12-30: the Onion set is Legendary tier, a bit above the flat gear (sword WP 7, helm HP 20, armour HP 44, the gloves keep their immunities) |
| ★ Reverie Shield | 12/12 | 8 | Halves all elements (floor 14 + 10) |

### Cloaks
| Item | P/M | Pts | Traits |
|---|---|---|---|
| Shoulder Cape | 20/20 | 0 | none |
| Leather Cloak | 30/10 | 0 | none |
| Mage's Cloak | 8/22 | 2 | MA +1 |
| Elven Cloak | 22/13 | 1 | Immune Sleep (new) |
| Vampire Cape | 10/20 | 2 | Immune Vampire |
| Featherweave Cloak | 20/10 | 2 | Float (always) (new) |
| ★ Invisibility Cloak | 20/15 | 3 | Invisible at battle start |

### Clothes
| Item | P/M | Pts | Traits |
|---|---|---|---|
| Clothing | 10/6 | 0 | none |
| Leather Clothing | 16/0 | 0 | none |
| Leather Plate | 13/0 | 1 | Immune Poison (new; Red Panthers, chapter 1) |
| Ringmail | 9/4 | 1 | Immune Oil |
| Mythril Vest | 4/6 | 2 | MA +1 |
| Adamant Vest | 11/2 | 1 | Immune Immobilize (was Poison; Leg Shot and Time Mages, chapter 2) |
| Wizard Clothing | 2/8 | 2 | MA +1 |
| Brigandine | 7/6 | 1 | Immune Disable |
| Jujitsu Gi | 10/0 | 2 | PA +1 |
| Power Garb | 6/4 | 2 | PA +1 |
| Gaia Gear | 4/0 | 4 | Absorbs and boosts Earth |
| Ninja Gear | 0/0 | 6 | Speed +1, Invisible at battle start |
| Black Garb | 8/2 | 2 | Immune Stop. Shop moved from chapter 4 (Bethla) to chapter 3 (start) |
| Rubber Suit | 7/0 | 3 | Nullifies Lightning |

### Robes
| Item | P/M | Pts | Traits |
|---|---|---|---|
| Hempen Robe | 0/16 | 0 | none (drops its MA +1: the simple robe) |
| Silken Robe | 3/7 | 2 | MA +1 |
| Wizard's Robe | 0/4 | 4 | MA +2 |
| Chameleon Robe | 2/5 | 3 | Invisible at battle start |
| White Robe | 0/1 | 5 | MA +1, halves Fire, Ice, Lightning |
| Black Robe | 1/0 | 5 | MA +1, boosts Fire, Ice, Lightning |
| Luminous Robe | 0/10 | 2 | MA +1 |
| ★ Lordly Robe | 0/5 | 10 | PA +2, MA +1, Protect and Shell (floor 0 + 5) |

## Notes and flags
- **Bonus rows:** no new row (54 was added and then dropped again). The other new traits share existing rows; their comments now list
  the extra item. The Hempen Robe left row 1. Free rows: 54 and 70.
- **Flags for Regabond:**
  - Ninja Gear ends at 0 evasion, because Speed +1 and Invisible are worth 6 points.
  - The Reverie Shield halves all elements, so it gets 12 / 12.
  - The Onion Shield is a plain 30 / 30.
- Shield and cloak evasion isn't printed in the descriptions; the game shows it.
- Clothes and robes print their evasion on the Equipped line.

## Material families (Regabond 2026-12-30)
- **Mythril:** related to magick somehow, but not all MA +1.
- **Gold:** boosted Faith, resistance to unholy (Dark), Holy boost.
- **Families I'd proposed earlier, still fitting:**
  - **Platinum = anti-magic:** Platinum Armor has Shell always; the Platinum Shield now has Shell at battle start.
  - **Crystal = Stone ward:** Crystal Helm and Crystal Shield are immune to Stone. The Crystal Mail's starting Shell
    doesn't fit: flagged in bland_items.
  - **Diamond = Protect:** Diamond Armor has Protect at battle start, and so does the Diamond Shield now. The Diamond
    Helm's Confuse immunity doesn't fit: flagged.
- **Checked against the families:** Mythril Shield (immune Silence) and Golden Shield (halves Dark) already fit.
