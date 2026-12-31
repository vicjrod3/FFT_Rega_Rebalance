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
- **1H or 2H, dual wield:** Broadsword, Longsword, Iron Sword, Mythril Sword, Blood Sword, Coral Sword, Ancient Sword, Sleep Blade, Platinum Sword, Diamond Sword, Icebrand, Nagnarok, Akademy Blade, Moonblade
- **1H or 2H, no dual wield:** Runeblade, Materia Blade, Materia Blade+
- **1H only, no dual wield:** Onion Sword

## KnightSword
- **1H or 2H, no dual wield:** Defender, Save the Queen, Excalibur, Ragnarok, Chaos Blade, Durandal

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
- **2H only:** Iron Flail, Flail of Flame, Morning Star, Scorpion Tail, Vesper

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


## Built (Regabond 2026-12-31, "H1, H2, and H3")
- **H1:** Materia Blade and Materia Blade+ lose dual wield and keep Doublehand. MA +7 is now the cap everywhere.
- **H2:** knight swords (Defender, Save the Queen, Excalibur, Ragnarok, Chaos Blade, Durandal) lose dual wield and
  keep Doublehand and a shield.
- **H3:** flails (Iron Flail, Flail of Flame, Morning Star, Scorpion Tail, Vesper) become two-handed only.
- **To check in the next test:**
  - Doublehand on a two-handed-only flail (the code says yes, see below; confirm in game).
  - Enemies placed with a flail and a shield.

## Doublehand and two-handed-only weapons (skeewirt/fft-tic-reference, CC BY 4.0)
- **The weapon record's byte +1 holds three grip flags:**
  - 0x01 two-handed only (ForcedTwoHands).
  - 0x04 may be held in both hands (TwoHands).
  - 0x08 dual wield (TwoSwords).
- **Doublehand (Battle_ResolveAction)** needs three things: flag 0x04, the unit's Doublehand bit and an empty hand. It
  doesn't look at 0x01.
- **Two-handed-only weapons that keep TwoHands get the bonus:** flails (H3), axes, bows and fell swords. Our hook makes
  it x1.5. Knight swords (H2) keep TwoHands too.
- So H1-H3 change no single-weapon damage. Knight swords stay about 4.5 hits and Iron Flail about 5.3 to KO a
  same-level Squire; with Doublehand both are x1.5 as before. Only the dual-wield pairs are gone.
