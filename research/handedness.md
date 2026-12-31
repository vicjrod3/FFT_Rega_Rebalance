# Weapon grips (as loaded)

*(tools/hand_audit.py)*

- **2H only:** both hands, no shield.
- **1H or 2H:** can be held in two hands (Doublehand / Two-hand support).
- **Dual wield:** a Dual Wield unit can carry two.

## Knife
- **1H only, dual wield:** Dagger, Mythril Knife, Blind Knife, Mage Masher, Platinum Dagger, Main Gauche, Orichalcum Dirk, Assassin's Dagger, Air Knife, Zwill Straightblade

## NinjaBlade
- **1H or 2H, dual wield:** Ninja Blade, Kunai, Kodachi, Ninja Longblade, Spellbinder, Sasuke's Blade, Iga Blade, Koga Blade, Orochi, Moonsilk Blade

## Sword
- **1H or 2H, dual wield:** Broadsword, Longsword, Iron Sword, Mythril Sword, Blood Sword, Coral Sword, Ancient Sword, Sleep Blade, Platinum Sword, Diamond Sword, Icebrand, Nagnarok, Materia Blade, Materia Blade+, Akademy Blade, Moonblade
- **1H or 2H, no dual wield:** Runeblade
- **1H only, no dual wield:** Onion Sword

## KnightSword
- **1H or 2H, dual wield:** Defender, Save the Queen, Excalibur, Ragnarok, Chaos Blade, Durandal

## Katana
- **1H or 2H, dual wield:** Ashura, Kotetsu, Bizen Osafune, Murasame, Ame-no-Murakumo, Kiyomori, Muramasa, Kiku-ichimonji, Masamune, Chirijiraden

## Axe
- **2H only:** Battle Axe, Giant's Axe, Slasher, Francisca, Golden Axe

## Rod
- **1H or 2H, dual wield:** Rod, Thunder Rod, Flame Rod, Ice Rod, Poison Rod, Dragon Rod, Rod of Faith
- **1H or 2H, no dual wield:** Wizard's Rod, Stardust Rod, Crown Scepter

## Staff
- **1H or 2H, dual wield:** Oak Staff, White Staff, Healing Staff, Serpent Staff, Golden Staff, Zeus Mace
- **1H or 2H, no dual wield:** Mage's Staff, Staff of the Magi, Nirvana, Dreamwaker

## Flail
- **1H or 2H, dual wield:** Iron Flail, Flail of Flame, Morning Star, Scorpion Tail, Vesper

## Gun
- **1H only, no dual wield:** Romandan Pistol, Mythril Gun, Stoneshooter, Glacial Gun, Blaze Gun, Blaster, Ras Algethi, Fomalhaut

## Crossbow
- **1H only, no dual wield:** Bowgun, Knightslayer, Crossbow, Poison Crossbow, Hunting Crossbow, Gastrophetes

## Bow
- **2H only:** Longbow, Silver Bow, Ice Bow, Lightning Bow, Windslash Bow, Mythril Bow, Artemis Bow, Yoichi Bow, Perseus Bow, Sagittarius Bow

## Instrument
- **1H only, no dual wield:** Lamia's Harp, Bloodstring Harp, Faerie Harp

## Book
- **1H only, no dual wield:** Battle Folio, Bestiary, Papyrus Codex, Omnilex

## Polearm
- **1H or 2H, no dual wield:** Javelin, Spear, Mythril Spear, Partisan, Obelisk, Holy Lance, Dragon Whisker, Javelin, Gae Bolg, Gungnir

## Pole
- **1H or 2H, no dual wield:** Cypress Pole, Battle Bamboo, Musk Pole, Iron Fan, Gokuu's Pole, Ivory Pole, Eight-fluted Pole, Whale Whisker

## Bag
- **1H only, no dual wield:** Catskin Bag, Fallingstar Bag, Proudhide Bag, Hardscale Bag

## Cloth
- **1H only, no dual wield:** Damask Cloth, Cashmere, Wyrmweave Silk

## Throw
- **1H only, no dual wield:** Shuriken, Fuma Shuriken, Yagyu Darkrood, Flameburst Bomb, Snowmelt Bomb, Spark Bomb

## FellSword
- **2H only:** Chaosbringer, Deathbringer, Arondight, Balmung, Valhalla

## Sources
- Vanilla weapons: the v2.3 full ItemWeaponData dump.
- WotL weapons: WotL Restoration's table.
- Our overrides are applied on top.
- Only our a843bd8 change (the MA +2/+3 weapons lose dual wield) differs from vanilla or WotL. Every other flag is the
  game's or WotL Restoration's own.

## Anomalies
1. **Materia Blade and Materia Blade+** (one shared weapon row): 1H or 2H, dual wield. They aren't two-handed only.
   This is the only route past the MA cap: Materia Blade+ (MA +3) plus an MA +1 sword gives MA +8.
2. **Knight swords:** 1H or 2H, dual wield (vanilla). There's no recorded decision that they are two-handed. But the
   WP 8 -> 7 decision priced them "just under the Dual Wield / Doublehand builds". A Dual Wield unit carrying two WP 7
   knight swords would be well over that.
3. **Runeblade, Wizard's Rod, Mage's Staff, Staff of the Magi, Nirvana, Dreamwaker, Stardust Rod, Crown Scepter:**
   no dual wield, unlike the rest of their types. This is our a843bd8 change for the MA cap.
4. **Onion Sword:** 1H only, no dual wield. This is WotL Restoration's own data, Onion Knight only.
5. **Flails:** 1H or 2H, dual wield (vanilla). Our notes call them heavy two-handed swings; they already carry
   Speed -1.
6. **Everything else matches its type and vanilla:**
   - Axes, bows and fell swords: 2H only.
   - Guns, crossbows, harps, books, bags, cloths and throwing items: 1H only.
   - Polearms and poles: 1H or 2H, no dual wield.
   - Knives: 1H, dual wield.
   - Ninja blades, swords, katanas, rods and staves: 1H or 2H, dual wield.

## Proposed fixes (not built)
- **H1:** Materia Blade and Materia Blade+ lose dual wield. MA +7 is then the cap everywhere. Cloud keeps Doublehand
  with them.
- **H2:** knight swords lose dual wield (they keep Doublehand). They stay the "one big weapon" choice, as the WP 7
  pricing assumed.
- **H3 (optional):** flails become 2H only, to match "heavy two-handed swings". This removes Dual Wield flails.
- **H4:** keep the MA weapon change (anomaly 3) and the Onion Sword (anomaly 4) as they are.
