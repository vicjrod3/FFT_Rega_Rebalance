# Item review (2026-12-21)

Every item compared with vanilla (WotL Restoration's tables) and Regabond's v2.3, with how it plays with job and ability
combos. **A write-up for Regabond to review: nothing here is built yet.** The 2.4.6 builds made while writing it (axes,
Scorpion Tail, Mythril Shield, the evasion hook) are already in the "Now" column.

**How to read the tables:**
- "Now" is the shipped 2.4.6 data. "=" means unchanged from the column before.
- Weapons list WP, Ev (parry evasion), procs and elements. Armor lists HP/MP. Shields and mantles list evasion.
- An unnamed status in a weapon cell is its on-hit proc: 19% normally, 50% for axes and flails.
- **Tags:**
  - [degenerate]: a combo that breaks the ~6-hit target.
  - [dead]: an item with no reason to equip.
  - [identity]: a chance for a fun unique hook.
  - [check]: needs a test or a model before deciding.
- Job equip lists are from vanilla/WotL. Generic innates and "Equip X" supports widen them.

## The top findings

1. **Speed stacking [degenerate].** Speed is the strongest stat (turn order), and many items give it:
   - Dagger +1, Akademy Blade +1, Hardscale Bag +1 (weapons).
   - Green Beret +1, Lambent Hat +1, Thief's Cap +2 (hats); Ninja Gear +2 (clothing); Hermes Shoes +1.
   - If both weapons' bonuses count under Dual Wield (to check in game), a Ninja with two Daggers, Thief's Cap and
     Hermes Shoes gets Speed +5.
   - Proposal: Thief's Cap and Ninja Gear to +1, and Dagger without Speed. Speed +1 stays on a few mid/late items.
2. **Monk PA stacking [degenerate].**
   - Bare hands deal PA × PA × Brave/100, so PA counts twice. Martial Arts ×1.5 on top, and Monks have the 130 PA
     multiplier.
   - Headband +2, Power Garb +2 and Bracers +2 make PA +6: about 2.5× damage at PA 10.
   - Proposal: Headband and Power Garb to PA +1, or give them a different stat (HP, evasion).
3. **The "mage axe" [degenerate, check].**
   - Ashura procs deal MA × 8 to every adjacent foe on 50% of hits.
   - A Black Mage or Summoner with Equip Axes, MA gear (+6–8) and Magick Boost gets ~100–150 procs, with no MP spent.
   - Fix if needed: point axes at a copy of Ashura in a free ability slot (research/free_slots.md) that scales with PA
     instead. The Samurai's Ashura stays as it is.
4. **Evasion stacking [degenerate].**
   - Evasion layers multiply: class × shield × mantle × weapon with Parry (the Knight's innate here).
   - Escutcheon II (65/50), Featherweave Cloak (40/30) and Defender (Ev 60) together leave about 8% of front attacks
     hitting.
   - Proposal: Escutcheon II to about 45/35. Keep the new armor evasion small (below).
5. **Chaos Blade WP 27 [degenerate].**
   - Ragnarok is 16. Holy Sword skills scale with WP, so Chaos Blade one-shots.
   - Proposal: WP 20.
6. **Spell-casting weapons on low-MA jobs.**
   - Coral Sword (Thunder), Icebrand (Blizzard), Ice/Lightning Bow, Holy Lance (Holy) and the elemental rods cast with
     the wielder's MA.
   - Knights, Archers and Dragoons have little MA, so those procs are weak where the weapons are normally used.
   - Options:
     - (a) keep them as rewards for cross-class mages;
     - (b) switch them to status procs of their element (Lightning → Disable/Slow?, Ice → Slow/Stop, Holy → Undead
       cure?);
     - (c) free-slot copies of the spells that scale with PA.
   - I'd pick (a) for rods and staves (mages use them) and (b) or (c) for swords, bows and spears.
7. **Duplicate effects that don't stack.** Protect doesn't stack and halving doesn't double.
   - Protect is on the Diamond Helm, Diamond Armor, Diamond Shield and Crystal Mail.
   - Halve Dark is on the Golden Shield, Golden Helm and Golden Armor.
   - Oil is on two crossbows; Poison on two knives.
   - Proposal: give each piece of a set a different effect in the same theme. The Golden set as "anti-dark":
     - Shield: Halve Dark;
     - Helm: immune to Doom;
     - Armor: immune to Undead/Vampire.
8. **Dead or confusing items.**
   - Cursed Ring: v2.3 removed its stats, leaving only the curse. Proposal: vanilla's PA/MA/Speed +1 back, as risk/reward.
   - Platinum Sword: Lv28, 11000 gil, WP 8, below the cheaper Lv26 Diamond Sword (WP 9).
   - Protect Ring: gives no Protect, while the Jade Armlet does. Proposal: swap them.
   - Nearly every ninja blade is plain.
9. **Bags are still 1..PA random** (average ~55% of PA), unlike axes (75–100%) and flails (50–100%).
   - Proposal: give bags the flail roll, a one-line hook change.
10. **To model or test:**
    - Magic guns (Glacial/Blaze/Blaster, formula 4, WP 15) aren't hooked and may out-damage everything at range 6.
    - Stoneshooter's table row says the *wearer* starts battle with Stone: probably a mislabeled field.
    - Whether Dual Wield applies both weapons' equip bonuses.
11. **WP-dependent abilities shifted with v2.3's lower WP:**
    - Knight Rend skills hit (PA + WP + X)%, so about 3–6 points lower.
    - Throw (Speed × WP): axes at WP 3–8 are now poor throws.
    - Jump, Charge and swordskills scale with WP, which is intended.

## New lever: evasion on any item (hook built 2.4.6, all 0 now)

- ItemEvasion.txt gives any item physical/magical evasion, added to the mantle slot (same facing and status rules,
  capped at 80%).
- Proposal: use it to separate the body-armor types, which now differ mostly in HP:

| Type | Lever | Proposed values (physical / magical) |
|---|---|---|
| Heavy armor, helmets | HP (as now) | 0 / 0. Exceptions: Genji Helm/Armor 5/5 (rare set) |
| Clothing (Monk, Thief, Ninja, Dancer…) | dodge | 5 early (Clothing → Brigandine), 10 mid (Jujitsu Gi → Gaia Gear), 15 Black Garb/Ninja Gear |
| Robes | magic dodge | 0 / 5 early (Hempen, Silken), 0 / 10 mid (Wizard's → Black Robe), 0 / 15 Luminous/Lordly |
| Hats | small dodge | 0 / 0, except Thief's Cap 10 / 0 (instead of its second Speed point) and Black Cowl 0 / 5 |

- This gives light-armor jobs a defensive identity without more HP.
- It stays small enough that clothing + a top mantle (40/30) + class evasion still lets most hits land.
- The mantle-slot cap (80) keeps stacking sane.

## Combos by build (what each system does with items)

- **Dual Wield:**
  - Two proc rolls per turn: axes/flails at 50%, so about one Ashura/Poison per attack.
  - Two drains (Blood Sword).
  - Stat bonuses may double (Speed, MA from Runeblades, Move from Iga Blades): see finding 1.
- **Doublehand:** doubles the weapon hit, not the proc. Proc weapons prefer Dual Wield; plain high-WP weapons prefer
  Doublehand. That's a nice built-in choice, worth keeping.
- **Equip X supports:**
  - Equip Axes on mages: finding 3.
  - Equip Guns on anyone: guns ignore stats, so the best user is the one with the worst PA.
  - Equip Heavy Armor on mages: Platinum Armor (Shell, 144 HP) and Mythril Armor (MP +10) beat most robes. Fine if
    robes get magical evasion.
  - Equip Shields: evasion stacking (finding 4).
- **Throw:** Speed × WP. Shuriken, bombs and ninja blades throw well; axes and flails don't anymore.
- **Jump:** scales with polearm WP. The WotL Javelin (WP 16) is the top Jump weapon.
- **Charge / Aim:** adds to the weapon's own formula. Bows use (PA + Speed)/2, so fast Archers benefit.
- **Swordskills, Holy Sword:** scale with WP. Chaos Blade (finding 5), Excalibur (Holy element + Strengthen Holy).
- **Draw Out:** can break katanas.
- **Magick Boost / Attack Boost:**
  - Attack Boost (×4/3) helps every PA weapon.
  - Magick Boost helps spell procs (rods, staves, books, axes' Ashura).
- **Brave/Faith:**
  - Katanas and knight swords scale with Brave.
  - Our target-Brave rule makes Sleep (Sleep Blade, Zwill) and Charm weaker against brave units, and Confuse
    (Muramasa, Lamia's Harp) and Doom (Assassin's Dagger) stronger.
  - Rod of Faith gives Faith (doubles magic both ways). Ivory Pole gives Atheist (no magic either way).
- **Reactions:** Parry (Knight innate here) uses weapon Ev: Defender 60, Main Gauche 40, cloths 50. Counter procs
  the weapon's on-hit too.
- **Element gear:**
  - Strengthen + element weapon: Air Knife, Icebrand, elemental rods, Kaiser Shield, Black Robe, Japa Mala.
  - Oil + Fire: Platinum Dagger, Musk Pole, Damask Cloth, Crossbow, then any Fire hit. Proposal: Flail of Flame procs
    Oil itself.
- **Monk fists:** finding 2.
- **Support weapons (hit an ally):**
  - Healing Staff and Faerie Harp heal.
  - White Staff cures Doom.
  - Eight-fluted Pole cures 9 ailments.
  - Worth keeping: they're the most unusual items in the game.

### Knives

Thief, Chemist, Orator, Ninja, Dancer, Squire. Damage (PA + Speed)/2 × WP. Identity: cheap status procs, high evasion (15).

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 1 Dagger (1) | WP 3, Ev 5 | WP 2, Ev 15 | WP 3, Ev 15, Speed +1 | Dual Wield: two Daggers = Speed +2 for 200 gil, if both bonuses apply | [degenerate][check] Drop Speed +1 (Akademy Blade keeps the 'fast knife' niche), or keep it and accept |
| 2 Mythril Knife (3) | WP 4, Ev 5 | WP 2, Ev 15, Poison | WP 3, Ev 15, Poison | Same Poison proc as Main Gauche | Keep: the early Poison knife |
| 3 Blind Knife (7) | WP 4, Ev 5, Blind | WP 3, Ev 15, Blind | WP 4, Ev 15, Blind | Blind lowers the target's hit rate; good on a Thief who gets hit back | Keep |
| 4 Mage Masher (11) | WP 4, Ev 5, Silence | WP 4, Ev 15, drain MP | = | Absorbs MP (formula 47): anti-mage knife for Thief/Orator | Keep: clear identity |
| 5 Platinum Dagger (14) | WP 5, Ev 10 | WP 4, Ev 15, Oil | WP 5, Ev 15, Oil | Oil + any Fire attack = double damage (Flail of Flame, Fire spells, Flameburst Bomb) | Keep: a setup knife |
| 6 Main Gauche (21) | WP 6, Ev 40 | WP 4, Ev 40, Poison | WP 5, Ev 40, Poison | Ev 40 parry knife; Poison is a duplicate of the Mythril Knife | [identity] Swap Poison for Disable (a parrying dagger that disarms) |
| 7 Orichalcum Dirk (25) | WP 7, Ev 5 | WP 6, Ev 15, Immobilize | = | Immobilize: pins melee enemies, protects mages | Keep |
| 8 Assassin's Dagger (29) | WP 7, Ev 5, Doom | WP 6, Ev 15, Doom | = | Doom rises with the target's Brave (our Brave rule): best against reckless units | Keep; it's one of the strongest procs at 19% |
| 9 Air Knife (33) | WP 10, Ev 5, Wind | WP 8, Ev 15, Slow, Wind, strengthen Wind | WP 6, Ev 15, Slow, Wind, strengthen Wind | Strengthen Wind boosts its own Wind hits; Slow proc | Keep |
| 10 Zwill Straightblade (50) | WP 12, Ev 10, Sleep | WP 8, Ev 15, Sleep | WP 7, Ev 15, Sleep | Sleep falls with Brave: weak against brave bosses | Keep (Lv50 rare) |

### Ninja blades

Ninja. (PA + Speed)/2 × WP. The dual-wield family, but almost all plain: the biggest identity gap among weapons.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 11 Ninja Blade (10) | WP 8, Ev 5 | WP 6, Ev 5 | = | Ninja Dual Wield: the base dual-wield blade | Keep plain (baseline) |
| 12 Kunai (13) | WP 9, Ev 5 | WP 6, Ev 10 | = | — | [identity] Immobilize proc (a pinning throwing knife) |
| 13 Kodachi (15) | WP 10, Ev 5 | WP 7, Ev 5 | = | — | [identity] Ev 20: the light, parrying ninja blade |
| 14 Ninja Longblade (22) | WP 12, Ev 5 | WP 8, Ev 10 | = | — | [identity] Blind proc |
| 15 Spellbinder (27) | WP 13, Ev 5, Disable | WP 8, Ev 5, Silence | = | Silence: shuts down casters | Keep |
| 16 Sasuke's Blade (50) | WP 14, Ev 15 | WP 9, Ev 15 | = | Lv50 rare, plain | [identity] Starts battle with Haste (rare reward) |
| 17 Iga Blade (50) | WP 15, Ev 10 | WP 10, Ev 10, Move +1 | = | Dual Wield two Iga Blades = Move +2 | Keep; Move stacking is less dangerous than Speed |
| 18 Koga Blade (50) | WP 15, Ev 5 | WP 10, Ev 5, Undead | = | Undead proc: the target is healed by Phoenix Down… and hurt by Cure | Keep (fun with a White Mage partner) |

### Swords

Squire, Knight, Geomancer, Dark Knight. PA × WP. Swordskills (Holy Sword etc.) and Rend accuracy also use WP.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 19 Broadsword (1) | WP 4, Ev 5 | WP 3, Ev 15 | = | — | Keep plain (baseline) |
| 20 Longsword (4) | WP 5, Ev 10 | WP 4, Ev 15 | = | — | Keep plain |
| 21 Iron Sword (7) | WP 6, Ev 5 | WP 5, Ev 15 | = | Rend skills: hit chance includes WP, so low WP lowers Rend success | Keep plain |
| 22 Mythril Sword (9) | WP 7, Ev 8 | WP 4, Ev 15, MA +1 | = | MA +1: Knight/Geomancer secondary magic; Dual Wield = MA +2 | Keep (Regabond's Dec-20 call) |
| 23 Blood Sword (12) | WP 8, Ev 5, drain HP | WP 6, Ev 15, drain HP | = | Absorbs HP; Dual Wield = 2 drains | Keep |
| 24 Coral Sword (15) | WP 8, Ev 5, Lightning | WP 6, Ev 15, casts Thunder, Lightning | = | Casts Thunder from a Knight/Squire with low MA: weak proc | [identity] Either keep (cross-class mages with Equip Swords) or swap for a Lightning-themed status |
| 25 Ancient Sword (21) | WP 9, Ev 5, Immobilize | WP 7, Ev 15, Immobilize | = | Immobilize | Keep |
| 26 Sleep Blade (23) | WP 9, Ev 5, Sleep | WP 7, Ev 15, Sleep, immune Sleep | = | Sleep falls with Brave; also immune to Sleep | Keep |
| 27 Platinum Sword (28) | WP 12, Ev 10 | WP 8, Ev 15 | = | Lv28, 11000g, WP 8: Diamond Sword (Lv26, 8000g) has WP 9 | [dead] Give it an identity (e.g. Halve Holy/Dark or MP +10), or swap the two swords' WP |
| 28 Diamond Sword (26) | WP 10, Ev 10 | WP 9, Ev 15 | = | Better and cheaper than the later Platinum Sword | See Platinum Sword |
| 29 Icebrand (34) | WP 13, Ev 10, casts Blizzara, Ice | WP 9, Ev 15, casts Blizzard, Ice, strengthen Ice | = | Casts Blizzard (low-MA users); Strengthen Ice | Same choice as Coral Sword |
| 30 Runeblade (37) | WP 14, Ev 15, MA +2 | WP 9, Ev 15, MA +2 | = | MA +2; Dual Wield two Runeblades = MA +4 | [check] Fine for a spellblade; watch Dual Wield |
| 31 Nagnarok (50) | WP 1, Ev 50, Toad | WP 4, Ev 50, Toad | = | WP 4, Ev 50, Toad proc: a joke weapon | Keep (it's meant to be silly) |
| 32 Materia Blade (50) | WP 10, Ev 10 | WP 8, Ev 30 | = | Cloud's Limit needs it | Keep |
| 256 Materia Blade+ (50) | MA +4 | MA +3 | = | MA +3 | Keep |
| 257 Akademy Blade (8) | Speed +1 | = | = | Speed +1 | Keep |

### Knight's swords

Knight, Dark Knight, holy-sword specialists. PA × Brave/100 × WP. All Lv50 rares.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 33 Defender (50) | WP 16, Ev 60 | WP 11, Ev 60, innate Regen | = | Ev 60 + Parry (Knight innate) + Regen: very safe tank | Keep |
| 34 Save the Queen (50) | WP 18, Ev 30, innate Protect | WP 12, Ev 30, innate Protect | = | Protect innate | Keep |
| 35 Excalibur (50) | WP 21, Ev 35, innate Haste, absorb Holy, strengthen Holy | WP 14, Ev 35, Holy, innate Haste, absorb Holy, strengthen Holy | = | Haste innate + Holy: Agrias/Orlandeau with Holy Sword | Keep (rare) |
| 36 Ragnarok (50) | WP 24, Ev 20, innate Shell | WP 16, Ev 20, innate Shell | = | Shell innate | Keep |
| 37 Chaos Blade (50) | WP 40, Ev 20, Stone, innate Regen | WP 27, Ev 20, Stone, absorb Dark | = | WP 27 vs Ragnarok 16. Holy Sword skills scale with WP: likely one-shots | [degenerate] WP 20, keep Stone proc and Absorb Dark |

### Katanas

Samurai. PA × Brave/100 × WP. Draw Out can break them. WP is back near vanilla since Brave already scales it.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 38 Ashura (9) | WP 7, Ev 15 | WP 6, Ev 5 | WP 8, Ev 5 | Katana damage = PA × Brave × WP; Draw Out can break it | Keep |
| 39 Kotetsu (12) | WP 8, Ev 15 | WP 6, Ev 5, Blind, Dark | WP 8, Ev 5, Blind, Dark | Blind + Dark | Keep |
| 40 Bizen Osafune (15) | WP 9, Ev 15 | WP 7, Ev 5, casts Empowerment | WP 9, Ev 5, casts Empowerment | Casts Empowerment (MP damage) from a Samurai: decent MA | Keep |
| 41 Murasame (21) | WP 10, Ev 15 | WP 8, Ev 5, drain HP | WP 11, Ev 5, drain HP | Absorbs HP | Keep |
| 42 Ame-no-Murakumo (24) | WP 11, Ev 15 | WP 8, Ev 5, Slow | WP 11, Ev 5, Slow | Slow | Keep |
| 43 Kiyomori (27) | WP 12, Ev 15 | WP 9, Ev 5 | WP 12, Ev 5 | Plain | [identity] Starts battle with Protect (its Draw Out is Protect/Shell) |
| 44 Muramasa (30) | WP 14, Ev 15 | WP 10, Ev 5, Confuse | WP 14, Ev 5, Confuse | Confuse rises with Brave | Keep |
| 45 Kiku-ichimonji (33) | WP 15, Ev 15 | WP 11, Ev 5 | WP 15, Ev 5 | Plain | [identity] Strengthen Wind or Critical-ish? Keep plain if you like a clean top katana |
| 46 Masamune (50) | WP 18, Ev 15 | WP 13, Ev 5 | WP 18, Ev 5 | Plain; its Draw Out gives Regen/Haste | [identity] Innate Regen (rare) |
| 47 Chirijiraden (50) | WP 25, Ev 15 | WP 16, Ev 5, casts Fira, Fire | WP 22, Ev 5, casts Fira, Fire | Casts Fira; strongest katana | Keep |

### Axes

Squire, Geomancer (+ Equip Axes). 75–100% of PA × WP (hook), Ashura on 50% of hits (MA × 8, every adjacent foe).

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 48 Battle Axe (4) | WP 9 | WP 8, casts Ashura, PA +1 | WP 3, casts Ashura | 50% Ashura (MA × 8, every adjacent foe). Dual Wield = 2 rolls; Doublehand doubles the hit, not the proc; Magick Boost and MA gear raise the proc | [degenerate][check] 'Mage axe': a Black Mage/Summoner with Equip Axes, MA gear and Magick Boost gets ~100–150 Ashura procs on half its hits. If that's too much: point the axes at a copy of Ashura in a free ability slot that scales with PA (free slots exist) |
| 49 Giant's Axe (12) | WP 12 | WP 9, casts Ashura, PA +2 | WP 6, casts Ashura | As Battle Axe | As Battle Axe |
| 50 Slasher (31) | WP 16, Slow | WP 12, casts Ashura, PA +2 | WP 8, casts Ashura | Vanilla had a Slow proc | As Battle Axe |

### Rods

Black Mage, Summoner, Mystic. PA × WP (weak hits). Identity: element Strengthen + Halve, tier-1 spell procs.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 51 Rod (1) | WP 3, Ev 20 | WP 2, Ev 5 | = | — | Keep plain |
| 52 Thunder Rod (5) | WP 3, Ev 20, casts Thunder, Lightning, strengthen Lightning | WP 2, Ev 5, casts Thundara, Lightning, halve Lightning, strengthen Lightning | WP 2, Ev 5, casts Thunder, Lightning, halve Lightning, strengthen Lightning | Strengthen + Halve Lightning; casts Thunder: Black Mage element build | Keep |
| 53 Flame Rod (5) | WP 3, Ev 20, casts Fire, Fire, strengthen Fire | WP 2, Ev 5, casts Fira, Fire, halve Fire, strengthen Fire | WP 2, Ev 5, casts Fire, Fire, halve Fire, strengthen Fire | As Thunder Rod | Keep |
| 54 Ice Rod (5) | WP 3, Ev 20, casts Blizzard, Ice, strengthen Ice | WP 2, Ev 5, casts Blizzara, Ice, halve Ice, strengthen Ice | WP 2, Ev 5, casts Blizzard, Ice, halve Ice, strengthen Ice | As Thunder Rod | Keep |
| 55 Poison Rod (12) | WP 3, Ev 20, Poison | WP 3, Ev 5, casts Poison, immune Poison | = | Casts Poison; immune to Poison | Keep |
| 56 Wizard's Rod (23) | WP 4, Ev 20, MA +2 | WP 2, Ev 5, MA +2 | = | MA +2 | Keep |
| 57 Dragon Rod (50) | WP 5, Ev 20 | WP 4, Ev 5, innate Regen, starts Reraise | = | Regen + starts with Reraise (rare) | Keep |
| 58 Rod of Faith (50) | WP 5, Ev 20, Faith, innate Faith | WP 4, Ev 5, Faith, innate Faith | = | Faith innate: doubles magic both ways | Keep |

### Staves

White/Time Mage, Summoner, Mystic. MA × WP. Identity: support procs (heal, cure Doom), MA bonuses, Holy.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 59 Oak Staff (1) | WP 3, Ev 15 | WP 2, Ev 20 | = | — | Keep plain |
| 60 White Staff (5) | WP 3, Ev 15, cures Doom | WP 2, Ev 20, cures Doom, immune Doom/Sleep | = | Cancels Doom on hit (hit an ally to cure Doom); immune Doom/Sleep | Keep: a support staff |
| 61 Healing Staff (9) | WP 4, Ev 15, heals | WP 4, Ev 20, heals, innate Regen | = | Heals on hit (formula 7) + Regen: a free, MP-less heal that grows with MA gear | [check] Watch MA stacking (Celebrant's Miter, Magepower Gloves) |
| 62 Serpent Staff (12) | WP 5, Ev 15 | WP 4, Ev 20, Poison, immune Poison | = | Poison | Keep |
| 63 Mage's Staff (15) | WP 4, Ev 15, MA +1 | WP 3, Ev 20, MA +2 | = | MA +2 | Keep |
| 64 Golden Staff (24) | WP 6, Ev 15 | WP 4, Ev 20, casts Holy, Holy, halve Holy, strengthen Holy | = | Casts Holy (big MA × Faith spell) on 19% of hits + Strengthen Holy | [check] Strong proc for a Lv24 staff; fine at 19% |
| 65 Zeus Mace (50) | WP 6, Ev 15, PA +2, MA +1 | WP 4, Ev 15, casts Thundara, Lightning, PA +2, halve Lightning, strengthen Lightning | = | PA +2 + Thundara: battle-mage staff | Keep |
| 66 Staff of the Magi (50) | WP 7, Ev 15 | WP 4, Ev 15, MA +3 | = | MA +3 | Keep |

### Flails

Squire, Ninja. 50–100% of PA × WP (hook), procs on 50% of hits.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 67 Iron Flail (10) | WP 9 | WP 8, casts Rush | WP 7, casts Rush | 50% Rush | Keep |
| 68 Flail of Flame (20) | WP 11, casts Fira, Fire | WP 8, casts Rush, Fire | WP 9, casts Rush, Fire | Fire element; 50% Rush | [identity] Proc Oil instead of Rush: its next Fire hit doubles (a built-in combo) |
| 69 Morning Star (32) | WP 16 | WP 12, casts Rush | WP 10, casts Rush | 50% Rush | Keep Rush |
| 70 Scorpion Tail (50) | WP 23 | WP 8, casts Rush | WP 10, Poison | Poison on 50% of hits (2.4.6); vanilla had no proc (WP 23) | Done |

### Guns

Chemist, Orator (+ Equip Guns). WP × (3 + level/5): ignores stats, so best for low-PA units. Magic guns (formula 4) are not hooked.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 71 Romandan Pistol (11) | WP 6, Ev 5, gun, rng 8 | WP 5, Ev 5, gun, rng 6 | = | Guns ignore stats: WP × (3 + level/5) | Keep |
| 72 Mythril Gun (15) | WP 8, Ev 5, gun, rng 8 | WP 5, Ev 5, gun, rng 6, MA +1 | WP 6, Ev 5, gun, rng 6, MA +1 | MA +1 | Keep |
| 73 Stoneshooter (50) | WP 16, Ev 5, gun, rng 8, starts Stone | WP 12, Ev 5, gun, Earth, rng 6, starts Stone | WP 7, Ev 5, gun, Earth, rng 6, starts Stone | Table says the wearer 'starts battle with Stone' | [check] Likely a mislabeled field; test before changing |
| 74 Glacial Gun (50) | WP 20, Ev 5, magic gun, Ice, rng 8 | WP 15, Ev 5, magic gun, Ice, rng 6 | = | Magic gun (formula 4, not hooked): WP 15 | [check] Model its damage; may out-damage the hooked guns |
| 75 Blaze Gun (50) | WP 21, Ev 5, magic gun, Fire, rng 8 | WP 15, Ev 5, magic gun, Fire, rng 6 | = | As Glacial Gun | [check] As Glacial Gun |
| 76 Blaster (50) | WP 22, Ev 5, magic gun, Lightning, rng 8 | WP 15, Ev 5, magic gun, Lightning, rng 6 | = | As Glacial Gun | [check] As Glacial Gun |

### Crossbows

Archer (+ Equip Crossbows). PA × WP, range 4.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 77 Bowgun (1) | WP 3, Ev 5, rng 4 | WP 2, Ev 5, rng 4 | WP 3, Ev 5, rng 4 | — | Keep plain |
| 78 Knightslayer (5) | WP 3, Ev 5, Blind, rng 4 | = | WP 5, Ev 5, Blind, rng 4 | Blind | Keep |
| 79 Crossbow (11) | WP 4, Ev 5, rng 4 | WP 4, Ev 5, Oil, rng 4 | WP 6, Ev 5, Oil, rng 4 | Oil (duplicate of Hunting Crossbow) | Keep Oil here |
| 80 Poison Crossbow (14) | WP 4, Ev 5, Poison, rng 4 | = | WP 6, Ev 5, Poison, rng 4 | Poison | Keep |
| 81 Hunting Crossbow (24) | WP 6, Ev 5, rng 4 | WP 5, Ev 5, Oil, rng 4 | WP 7, Ev 5, Oil, rng 4 | Oil again | [identity] Swap for Immobilize or Slow (a hunter's crossbow) |
| 82 Gastrophetes (33) | WP 10, Ev 5, rng 4 | WP 7, Ev 5, rng 4 | WP 9, Ev 5, rng 4 | Plain top crossbow | Keep |

### Bows

Archer. (PA + Speed)/2 × WP, range 5; Charge/Aim add to it.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 83 Longbow (2) | WP 4, rng 5 | WP 3, rng 5 | = | Charge/Aim add to (PA+Speed)/2 | Keep plain |
| 84 Silver Bow (6) | WP 5, rng 5 | WP 4, rng 5 | = | — | Keep plain |
| 85 Ice Bow (11) | WP 5, Ice, rng 5 | WP 4, casts Blizzara, Ice, rng 5 | WP 5, casts Blizzard, Ice, rng 5 | Casts Blizzard from a low-MA Archer | Same choice as Coral Sword |
| 86 Lightning Bow (15) | WP 6, casts Thundara, Lightning, rng 5 | WP 4, casts Thundara, Lightning, rng 5 | WP 5, casts Thunder, Lightning, rng 5 | Casts Thunder from a low-MA Archer | Same choice as Coral Sword |
| 87 Windslash Bow (27) | WP 8, Wind, rng 5 | WP 6, Wind, rng 5 | WP 7, Wind, rng 5 | Wind element | Keep |
| 88 Mythril Bow (20) | WP 7, rng 5 | WP 6, rng 5, MA +1 | = | MA +1 | Keep (Regabond's call) |
| 89 Artemis Bow (37) | WP 10, rng 5 | WP 7, rng 5 | WP 8, rng 5 | Plain | Keep |
| 90 Yoichi Bow (50) | WP 12, rng 5 | WP 8, Immobilize, rng 6 | = | Immobilize; range 6 | Keep |
| 91 Perseus Bow (50) | WP 16, rng 5 | WP 11, rng 6 | = | Plain; range 6 | Keep |

### Instruments

Bard. (PA + MA)/2 × WP, range 3.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 92 Lamia's Harp (13) | WP 10, Ev 10, Confuse, rng 3 | WP 7, Ev 10, Confuse, Wind, rng 3, immune Confuse | = | Confuse rises with Brave; immune Confuse | Keep |
| 93 Bloodstring Harp (25) | WP 13, Ev 10, drain HP, rng 3 | WP 8, Ev 10, drain HP, rng 3 | = | Absorbs HP at range 3 | Keep |
| 94 Faerie Harp (36) | WP 15, Ev 10, Charm, rng 3 | WP 7, Ev 10, heals, rng 3 | = | Heals on hit at range 3: a Bard healer | Keep: unique |

### Books

Mystic, Arithmetician. (PA + MA)/2 × WP, range 3. Book users have good MA, so spell procs work.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 95 Battle Folio (13) | WP 7, Ev 15, rng 3 | WP 5, Ev 15, casts Trepidation, rng 3 | = | Casts Trepidation; Mystics have good MA, so book procs work | Keep |
| 96 Bestiary (23) | WP 8, Ev 15, rng 3 | WP 5, Ev 15, casts Fervor, rng 3 | = | Casts Fervor | Keep |
| 97 Papyrus Codex (34) | WP 9, Ev 15, rng 3 | WP 6, Ev 15, casts Induration, rng 3 | = | Casts Induration (Stone) at range 3 | [check] Strong at 19%; fine |
| 98 Omnilex (50) | WP 11, Ev 15, rng 3 | WP 8, Ev 15, casts Harmony, rng 3 | = | Casts Harmony | Keep |

### Polearms

Dragoon (+ Equip Polearms). PA × WP, range 2. Jump scales with WP.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 99 Javelin (12) | WP 8, Ev 10, rng 2 | WP 6, Ev 10, rng 2 | = | Jump scales with WP | Keep plain |
| 100 Spear (16) | WP 9, Ev 10, rng 2 | WP 6, Ev 10, rng 2 | = | — | Keep plain |
| 101 Mythril Spear (21) | WP 10, Ev 10, rng 2 | WP 7, Ev 10, rng 2, MA +1 | WP 7, Ev 10, rng 2 | Lost MA +1 (Dec-20 trim) | Optional: Immune to Silence like the Mythril Shield |
| 102 Partisan (25) | WP 11, Ev 10, rng 2 | WP 8, Ev 10, rng 2 | = | — | [identity] Immobilize proc (DESIGN already plans this) |
| 103 Obelisk (29) | WP 12, Ev 10, rng 2 | WP 8, Ev 10, rng 2 | = | — | [identity] Immobilize proc (as Partisan) or Slow |
| 104 Holy Lance (50) | WP 14, Ev 10, casts Holy, Holy, rng 2 | WP 9, Ev 10, casts Holy, Holy, rng 2 | = | Casts Holy from a low-MA Dragoon | Same choice as Coral Sword |
| 105 Dragon Whisker (50) | WP 17, Ev 10, rng 2 | WP 12, Ev 10, rng 2 | = | Plain | Keep |
| 106 Javelin (50) | WP 30, Ev 10, rng 2 | WP 16, Ev 10, rng 2 | = | Second 'Javelin', WP 16 (top polearm) | Keep; maybe rename in text to avoid confusion |

### Poles

Mystic, Arithmetician. MA × WP, range 2, Ev 20.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 107 Cypress Pole (9) | WP 6, Ev 20, rng 2 | WP 4, Ev 20, rng 2 | = | Poles: MA × WP, range 2 | Keep plain |
| 108 Battle Bamboo (13) | WP 7, Ev 20, rng 2 | WP 4, Ev 20, casts Intimidate, rng 2 | = | Casts Intimidate | Keep |
| 109 Musk Pole (21) | WP 8, Ev 20, rng 2 | WP 6, Ev 20, Oil, rng 2 | = | Oil | Keep |
| 110 Iron Fan (24) | WP 9, Ev 20, rng 2 | WP 6, Ev 20, casts Wind Slash, Wind, rng 2 | = | Casts Wind Slash | Keep |
| 111 Gokuu's Pole (27) | WP 10, Ev 20, Atheist, rng 2 | WP 7, Ev 20, rng 3 | = | Range 3 | Keep |
| 112 Ivory Pole (50) | WP 11, Ev 20, rng 2 | WP 8, Ev 20, Atheist, rng 2, innate Atheist | = | Atheist innate (no magic either way, heals included) | Keep |
| 113 Eight-fluted Pole (40) | WP 12, Ev 20, cures Disable,Immobilize,Stop,Slow,Poison,Toad,Oil,Silence,Blind, rng 2 | WP 8, Ev 20, cures Disable,Immobilize,Stop,Slow,Poison,Toad,Oil,Silence,Blind, rng 2 | = | Cancels 9 ailments on hit: hit an ally to cleanse | Keep: unique support |
| 114 Whale Whisker (50) | WP 16, Ev 20, rng 2 | WP 12, Ev 20, rng 2 | = | Plain | Keep |

### Bags

Women only. Random 1..PA × WP (not hooked: average ~55% of PA). All Lv50.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 115 Catskin Bag (50) | WP 10, MA +1 | WP 7, Earth, MA +1 | = | Bags still roll 1..PA (avg ~55%); MA +1 | [identity] Hook bags to the flail 50–100% roll (one-line change) |
| 116 Fallingstar Bag (50) | WP 20 | WP 14, Earth | = | As Catskin Bag | As Catskin Bag |
| 117 Proudhide Bag (50) | WP 12, innate Regen | WP 8, Earth, innate Regen | = | Regen | As Catskin Bag |
| 118 Hardscale Bag (50) | WP 14, Speed +1 | WP 9, Earth, Speed +1 | = | Speed +1 | As Catskin Bag |

### Cloths

Dancer. (PA + MA)/2 × WP, range 2, Ev 50.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 119 Damask Cloth (24) | WP 8, Ev 50, rng 2 | WP 6, Ev 50, Oil, rng 2 | = | Oil; Ev 50 | Keep |
| 120 Cashmere (29) | WP 10, Ev 50, rng 2 | WP 7, Ev 50, rng 2 | = | Plain | [identity] Charm proc (falls with Brave) |
| 121 Wyrmweave Silk (50) | WP 15, Ev 50, rng 2 | WP 10, Ev 50, rng 2 | = | Plain | Keep |

### Throwing

Ninja Throw. Speed × WP.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 122 Shuriken (1) | WP 4 | = | = | Throw: Speed × WP | Keep |
| 123 Fuma Shuriken (18) | WP 7 | WP 6 | = | — | Keep |
| 124 Yagyu Darkrood (33) | WP 10 | WP 8, Dark | = | Dark | Keep |

### Bombs

Ninja Throw. Speed × WP, element.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 125 Flameburst Bomb (1) | WP 8, Fire | WP 6, Fire | = | Fire: doubles on an Oiled target | Keep |
| 126 Snowmelt Bomb (18) | WP 8, Water | WP 6, Water | = | Water | Keep |
| 127 Spark Bomb (29) | WP 8, Lightning | WP 6, Lightning | = | Lightning | Keep |

### Shields

Knight, Archer, Geomancer, Dragoon, Dark Knight (+ Equip Shields). Front/side evasion. Stacks multiplicatively with mantles, class evasion and Parry.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 128 Escutcheon (1) | PEv 10, MEv 3 | PEv 10, MEv 5 | = | — | Keep |
| 129 Buckler (3) | PEv 13, MEv 3 | PEv 15 | = | — | Keep |
| 130 Bronze Shield (6) | PEv 16 | PEv 15, MEv 5 | = | — | Keep |
| 131 Round Shield (9) | PEv 19 | PEv 20 | = | — | Keep |
| 132 Mythril Shield (12) | PEv 22, MEv 5 | PEv 15, MEv 15, MA +1 | PEv 15, MEv 15, immune Silence | Immune to Silence (2.4.6); shields have no MP field | Done (MP would need a hook) |
| 133 Golden Shield (15) | PEv 25 | PEv 20, MEv 5, halve Holy | PEv 20, MEv 5, halve Dark | Halve Dark — same as Golden Helm and Golden Armor; halving doesn't stack | [identity] Vary the Golden set (e.g. Helm immune Doom, Armor immune Undead) |
| 134 Ice Shield (22) | PEv 28, absorb Ice, halve Fire, weak Lightning | PEv 30, absorb Ice, weak Earth/Lightning | = | Absorb Ice, weak to Earth and Lightning | Keep |
| 135 Flame Shield (22) | PEv 31, absorb Fire, halve Ice, weak Water | PEv 30, absorb Fire, weak Ice/Water | = | Absorb Fire, weak to Ice and Water | Keep |
| 136 Aegis Shield (22) | PEv 10, MEv 50, MA +1 | PEv 10, MEv 50, innate Shell | = | Shell innate, MEv 50 | Keep |
| 137 Diamond Shield (25) | PEv 34, MEv 15 | PEv 35, MEv 15, innate Protect | PEv 30, MEv 15, innate Protect | Protect — the 4th Diamond/Crystal Protect item | [identity] Protect is on too many pieces (see Armor) |
| 138 Platinum Shield (29) | PEv 37, MEv 10 | PEv 40, MEv 10 | PEv 35, MEv 10 | Plain | Keep |
| 139 Crystal Shield (36) | PEv 40, MEv 15 | = | PEv 35, MEv 15 | Plain | Keep |
| 140 Genji Shield (50) | PEv 43 | PEv 45, MEv 10 | PEv 35, MEv 10 | Plain, Lv50 | Keep |
| 141 Kaiser Shield (39) | PEv 46, MEv 20, strengthen Ice/Lightning/Fire | PEv 45, MEv 20, strengthen Fire/Ice/Lightning | PEv 35, MEv 20, strengthen Fire/Ice/Lightning | Strengthen Fire/Ice/Lightning: Knight-mage | Keep |
| 142 Venetian Shield (40) | PEv 50, MEv 25, halve Ice/Lightning/Fire | PEv 50, MEv 25, halve Fire/Ice/Lightning | PEv 40, MEv 25, halve Fire/Ice/Lightning | Halve Fire/Ice/Lightning | Keep |
| 143 Escutcheon (50) | PEv 75, MEv 50 | = | PEv 65, MEv 50 | PEv 65 / MEv 50 + a mantle + Parry | [degenerate] Down to about 45/35 |

### Helmets

Knight, Dragoon, Samurai, Dark Knight. HP only, plus a few bonuses. **New lever: evasion.**

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 144 Leather Helm (1) | HP 10 | HP 8 | = | — | Keep plain |
| 145 Bronze Helm (4) | HP 20 | HP 16 | = | — | Keep plain |
| 146 Iron Helm (7) | HP 30 | HP 24 | = | — | Keep plain |
| 147 Barbut (9) | HP 40 | HP 32 | = | — | Keep plain |
| 148 Mythril Helm (12) | HP 50 | HP 32, MP 10, MA +1 | HP 32, MP 10 | MP +10 | Keep |
| 149 Golden Helm (15) | HP 60 | HP 40 | HP 40, halve Dark | Halve Dark (Golden set) | See Golden Shield |
| 150 Close Helmet (17) | HP 70 | HP 48 | = | — | [identity] Immune to Blind (closed visor) |
| 151 Diamond Helm (25) | HP 80 | HP 48, innate Protect | = | Protect | See Diamond Shield |
| 152 Platinum Helm (25) | HP 90 | HP 64 | = | — | Keep plain |
| 153 Circlet (29) | HP 100 | HP 64, PA +1 | = | PA +1 | Keep |
| 154 Crystal Helm (27) | HP 120 | HP 80, immune Stone | = | Immune to Stone | Keep |
| 155 Genji Helm (50) | HP 130 | HP 80 | = | Plain, Lv50 | Keep |
| 156 Grand Helm (40) | HP 150, immune Sleep/Blind | HP 100, MP 20, immune Blind/Sleep | = | MP +20; immune Blind/Sleep | Keep |

### Hats

Most other jobs. Small HP plus a bonus (immunities, stats).

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 157 Leather Cap (1) | HP 8 | HP 5 | = | — | Keep |
| 158 Plumed Hat (4) | HP 16, MP 5 | HP 10, immune Charm | = | Immune to Charm | Keep |
| 159 Red Hood (7) | HP 24, MP 8 | HP 15, immune Vampire | = | Immune to Vampire | Keep |
| 160 Headgear (10) | HP 32, PA +1 | HP 20, PA +1 | = | PA +1 | Keep |
| 161 Wizard's Hat (13) | HP 40, MP 12, MA +1 | HP 20, MA +1 | = | MA +1 | Keep |
| 162 Green Beret (16) | HP 48, Speed +1 | HP 25, Speed +1 | = | Speed +1 | [check] Part of the Speed stack |
| 163 Headband (21) | HP 56, PA +2 | HP 30, PA +2 | = | PA +2: Monk stack (see Power Garb) | [degenerate] See Power Garb |
| 164 Celebrant's Miter (24) | HP 64, MP 20, MA +1 | HP 30, MA +2 | = | MA +2 | Keep |
| 165 Black Cowl (27) | HP 72 | HP 40, immune Doom | = | Immune to Doom | Keep |
| 166 Gold Hairpin (32) | HP 80, MP 50, immune Silence | HP 40, immune Silence | = | Immune to Silence | Keep |
| 167 Lambent Hat (38) | HP 88, MP 15, MA +1, Speed +1 | HP 50, MP 10, Speed +1 | = | Speed +1, MP +10 | [check] Part of the Speed stack |
| 168 Thief's Cap (46) | HP 100, Speed +2, immune Disable/Immobilize | HP 50, Speed +2, immune Disable/Immobilize | = | Speed +2 + Hermes Shoes + Dual Wield Daggers = Speed +5 | [degenerate] Speed +1 |
| 258 Akademy Beret (5) | HP 32, immune Charm | HP 20, immune Charm | = | Immune Charm | Keep |

### Hair adornments

Women only. Immunity sets.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 169 Hairband (50) | HP 20, immune Doom/Disable/Immobilize/Slow/Poison/Toad/Silence/Blind/Undead | HP 20, immune Doom/Undead/Blind/Silence/Toad/Poison/Slow/Immobilize/Disable | = | 9 immunities | Keep |
| 170 Barrette (50) | HP 20, immune Sleep/Charm/Stop/Berserk/Vampire/Confuse/Traitor/Stone/KO | HP 20, immune KO/Stone/Traitor/Confuse/Vampire/Berserk/Stop/Charm/Sleep | HP 20, immune Sleep/Charm/Stop/Berserk/Vampire/Confuse/Traitor/Stone/KO | 9 immunities | Keep |
| 171 Ribbon (50) | HP 10, immune Doom/Disable/Immobilize/Sleep/Charm/Stop/Slow/Poison/Toad/Berserk/Vampire/Silence/Confuse/Blind/Traitor/Stone/Undead/KO | HP 20, immune KO/Undead/Stone/Traitor/Blind/Confuse/Silence/Vampire/Berserk/Toad/Poison/Slow/Stop/Charm/Sleep/Immobilize/Doom/Disable | = | All immunities | Keep |

### Armor

Knight, Dragoon, Samurai, Dark Knight (+ Equip Heavy Armor). Big HP. Several duplicate Protects.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 172 Leather Armor (1) | HP 10 | HP 16 | = | — | Keep plain |
| 173 Linen Cuirass (4) | HP 20 | HP 32 | = | — | Keep plain |
| 174 Bronze Armor (6) | HP 30 | HP 48 | = | — | Keep plain |
| 175 Chainmail (8) | HP 40 | HP 64 | = | — | Keep plain |
| 176 Mythril Armor (11) | HP 50 | HP 80, MP 10, MA +1 | HP 80, MP 10 | MP +10: Equip Heavy Armor mages | Keep |
| 177 Plate Mail (14) | HP 60 | HP 96 | = | — | Keep plain |
| 178 Golden Armor (17) | HP 70 | HP 112 | HP 112, halve Dark | Halve Dark (Golden set) | See Golden Shield |
| 179 Diamond Armor (22) | HP 80 | HP 128, innate Protect | = | Protect | [identity] Keep Protect here (the Diamond piece) |
| 180 Platinum Armor (26) | HP 90 | HP 144 | HP 144, innate Shell | Shell, 144 HP: Equip Heavy Armor mage beats most robes | [check] Watch mages in heavy armour |
| 181 Carabineer Mail (30) | HP 100 | HP 160 | = | Plain | [identity] Immune to Immobilize or Slow |
| 182 Crystal Mail (37) | HP 110 | HP 176 | HP 176, innate Protect | Protect again | [identity] Swap Protect for Halve Holy/Dark or Immune Stone |
| 183 Genji Armor (50) | HP 150 | HP 200, MP 20 | = | MP +20 | Keep |
| 184 Mirror Mail (39) | HP 130, innate Reflect | HP 176, innate Reflect | = | Reflect innate: also bounces your own healers | Keep (a trade-off) |
| 185 Maximillian (45) | HP 200 | HP 220, MP 30 | = | MP +30 | Keep |

### Clothing

Most jobs. Medium HP plus a bonus.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 186 Clothing (1) | HP 5 | HP 10 | = | — | Keep |
| 187 Leather Clothing (3) | HP 10 | HP 20 | = | — | Keep |
| 188 Leather Plate (5) | HP 18 | HP 30 | = | — | Keep |
| 189 Ringmail (7) | HP 24 | HP 40, immune Oil | = | Immune to Oil | Keep |
| 190 Mythril Vest (10) | HP 30 | HP 50, MP 10, MA +1 | = | MA +1, MP +10 | Keep |
| 191 Adamant Vest (12) | HP 36 | HP 60 | = | Plain | [identity] Immune to Poison |
| 192 Wizard Clothing (14) | HP 42, MP 15 | HP 70, MP 20, MA +1 | = | MA +1, MP +20 | Keep |
| 193 Brigandine (17) | HP 50 | HP 80, immune Disable | = | Immune to Disable | Keep |
| 194 Jujitsu Gi (21) | HP 60, PA +1, immune KO | HP 90, PA +1 | = | PA +1 (lost vanilla's KO immunity) | Keep |
| 195 Power Garb (25) | HP 70, PA +2 | HP 100, PA +2 | = | PA +2. Monk unarmed = PA × PA × Brave: Headband + Power Garb + Bracers = PA +6, ~2.5× damage | [degenerate] Power Garb and Headband PA +1, or give Monks another stat |
| 196 Gaia Gear (29) | HP 85, MP 10, absorb Earth, strengthen Earth | HP 110, MP 10, absorb Earth, strengthen Earth | = | Absorb + Strengthen Earth: Geomancer | Keep |
| 197 Ninja Gear (35) | HP 20, Speed +2, starts Invisible | = | = | Speed +2 + Invisible | [check] Part of the Speed stack |
| 198 Black Garb (37) | HP 100, immune Stop | HP 120, immune Stop | = | Immune to Stop | Keep |
| 199 Rubber Suit (50) | HP 150, MP 30, null Lightning | HP 130, MP 30, null Lightning | = | Null Lightning, MP +30 | Keep |
| 259 Akademy Tunic (6) | HP 40, innate Shell | HP 64, innate Shell | = | Shell | Keep |

### Robes

Mages, Knight, Samurai. HP + MP + magic bonuses.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 200 Hempen Robe (3) | HP 10, MP 10 | HP 8, MP 12, MA +1 | = | MA +1 | Keep |
| 201 Silken Robe (5) | HP 20, MP 16 | HP 16, MP 24, MA +1 | = | MA +1 | Keep |
| 202 Wizard's Robe (11) | HP 30, MP 22, MA +2 | HP 24, MP 36, MA +2 | = | MA +2 | Keep |
| 203 Chameleon Robe (16) | HP 40, MP 28, immune KO, absorb Holy | HP 32, MP 48, starts Invisible | = | Starts Invisible | Keep |
| 204 White Robe (26) | HP 50, MP 34, halve Ice/Lightning/Fire | HP 40, MP 60, MA +1, halve Fire/Ice/Lightning | = | Halve 3 elements, MA +1 | Keep |
| 205 Black Robe (31) | HP 60, MP 30, strengthen Ice/Lightning/Fire | HP 48, MP 60, MA +1, strengthen Fire/Ice/Lightning | = | Strengthen 3 elements, MA +1 | Keep |
| 206 Luminous Robe (38) | HP 75, MP 50 | HP 56, MP 72, MA +1 | = | MA +1 | Keep |
| 207 Lordly Robe (45) | HP 100, MP 80, PA +2, MA +1, innate Shell/Protect | HP 64, MP 84, PA +2, MA +1, innate Protect/Shell | = | PA +2, MA +1, Protect + Shell | Keep (rare) |

### Shoes

Everyone. Move/Jump/Speed, Float.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 208 Battle Boots (10) | Move +1 | = | = | Move +1 | Keep |
| 209 Spiked Boots (20) | Jump +1 | Jump +2 | = | Jump +2 | Keep |
| 210 Germinas Boots (30) | Move +1, Jump +1 | = | = | Move +1, Jump +1 | Keep |
| 211 Rubber Boots (5) | immune Immobilize, null Lightning | PEv 5, MEv 5, immune Immobilize, null Lightning | = | Immune Immobilize, Null Lightning | Keep |
| 212 Winged Boots (50) | innate Float | PEv 10, MEv 5, innate Float | = | Float; Lv50 but 2500g in Chapter 3 | [check] Level 50 vs price/shop |
| 213 Hermes Shoes (30) | Speed +1 | PEv 5, MEv 5, Speed +1, immune Slow | = | Speed +1, immune Slow | [check] Part of the Speed stack |
| 214 Red Shoes (40) | MA +1, Move +1 | = | = | MA +1, Move +1 | Keep |

### Armguards

Everyone. PA/MA.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 215 Power Gauntlets (20) | PA +1 | = | = | PA +1 | Keep |
| 216 Genji Gloves (50) | PA +2, MA +2 | = | = | PA +2, MA +2 | Keep |
| 217 Magepower Gloves (35) | MA +2 | = | = | MA +2 | Keep |
| 218 Bracers (50) | PA +3 | PA +2 | = | PA +2 | See Power Garb |

### Rings

Everyone. Statuses.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 219 Reflect Ring (30) | innate Reflect | = | = | Reflect | Keep |
| 220 Protect Ring (25) | immune Doom/Sleep | PEv 15, immune Sleep/Doom | = | Named 'Protect' but gives immune Sleep/Doom + PEv 15; Jade Armlet gives Protect | [identity] Swap: Protect Ring gets innate Protect; Jade Armlet keeps immunities + PEv |
| 221 Magick Ring (25) | immune Berserk/Silence | MEv 15, innate Shell, immune Silence/Berserk | = | Shell + immune Silence/Berserk + MEv 15 | Keep |
| 222 Cursed Ring (5) | PA +1, MA +1, Speed +1, innate Undead, immune Traitor | innate Undead, immune Traitor | = | Only Undead + immune Traitor: no upside left | [dead] Give back vanilla's PA/MA/Speed +1 (a risk/reward ring) |
| 223 Angel Ring (25) | immune Blind/KO, starts Reraise | = | = | Reraise, immune Blind/KO | Keep |
| 260 Ring of Aptitude (50) | JP boost | = | = | JP boost | Keep |

### Armlets

Everyone. Immunities, elements.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 224 Diamond Bracelet (26) | PA +1, MA +1, immune Slow | PA +1, MA +1 | = | PA +1, MA +1 | Keep |
| 225 Jade Armlet (25) | immune Stop/Stone | PEv 10, innate Protect, immune Stone/Stop | = | Protect + immune Stone/Stop + PEv 10 | See Protect Ring |
| 226 Japa Mala (25) | immune Poison/Toad/Vampire/Undead, strengthen Dark/Holy/Water/Earth/Wind/Ice/Lightning/Fire | immune Undead/Vampire/Toad/Poison, strengthen Dark/Holy/Water/Earth/Wind/Ice/Lightning/Fire | = | Strengthen all elements: Black Mage, Geomancer | Keep |
| 227 Nu Khai Armband (25) | immune Charm/Confuse, halve Dark | immune Confuse/Charm, halve Dark/Holy | = | Halve Dark/Holy; immune Charm/Confuse | Keep |
| 228 Guardian Bracelet (25) | immune Disable/Immobilize | = | = | Immune Disable/Immobilize | Keep |

### Cloaks

Everyone. Evasion from all directions but the back.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 229 Shoulder Cape (10) | PEv 10, MEv 10 | = | = | PEv/MEv 10 | Keep |
| 230 Leather Cloak (20) | PEv 15, MEv 15 | = | = | 15/15 | Keep |
| 231 Mage's Cloak (30) | PEv 18, MEv 18, MA +1 | PEv 15, MEv 15, MA +1 | = | 15/15, MA +1 | Keep |
| 232 Elven Cloak (40) | PEv 25, MEv 25 | = | = | 25/25 | Keep |
| 233 Vampire Cape (49) | PEv 28, MEv 28 | PEv 30, MEv 30, immune Vampire | = | 30/30, immune Vampire | Keep |
| 234 Featherweave Cloak (50) | PEv 40, MEv 30 | = | = | 40/30 + shield + Parry | [check] Part of the evasion stack |
| 235 Invisibility Cloak (5) | PEv 35, starts Invisible | PEv 35, MEv 10, starts Invisible | = | Starts Invisible | Keep |

### Perfumes

Women only. Strong statuses.

| Item (Lv) | Vanilla | v2.3 | Now | Combos / notes | Proposal |
|---|---|---|---|---|---|
| 236 Chantage (5) | innate Regen/Reraise | innate Regen, starts Reraise | = | Regen + Reraise | Keep |
| 237 Envoûtement (5) | innate Reflect/Float | innate Float/Reflect | = | Reflect + Float | Keep |
| 238 Septième Sens (5) | MA +1, innate Haste, starts Invisible | = | = | MA +1, Haste, Invisible | Keep |
| 239 Sortilège (5) | innate Shell/Protect | innate Protect/Shell | innate Shell/Protect | Protect + Shell | Keep |
