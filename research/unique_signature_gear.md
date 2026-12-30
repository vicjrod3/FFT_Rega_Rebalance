# Unique characters keep their signature weapons (built 2026-12-30, untested)

Regabond: each unique character keeps their signature weapon type in any job.

## Already there?
No.
- Regabond had nothing like it. Our special jobs only set what the special job itself can equip.
- In Regabond's mod list:
  - WotLCharacters adds Balthier and Luso and their events, but has no equip rule.
  - fftivc.equipment.monsterequip is for party monsters' accessories.
  - Nothing else touches equipment rules.

## How
- **Hook:** src/RegabondMod/SignatureGear.cs hooks the game's Unit_ApplyEquipAbilities at 0x27788C (skeewirt's
  fft-tic-reference, CC BY 4.0).
  - This is where the Equip support abilities (Equip Swords, Guns ...) add item classes to the unit's equipable-class
    mask.
  - The hook adds the unit's signature classes after the game's own, chosen by the character id (unit marker, work +0).
- **Where it applies:** every unit build runs it.
  - The party menus copy the mask to the party record, which the Equip list and the shops test. So the weapon is
    equippable outside battle too.
  - It also runs for the battle build, the equip preview and job changes.
- **Cost:** no per-frame work. It runs only when a unit is built.
- **Mods that hook the same function:** fftivc.equipment.monsterequip may hook nearby code. Reloaded chains hooks, so
  both should work.

## Mapping
| Character (ids) | Keeps | Why |
|---|---|---|
| Ramza (1, 2, 3) | Swords | His Squire / Gallant Knight line is a sword user |
| Mustadio (22, 34) | Guns | Machinist: the gun is his whole kit (Aim / Leg / Arm Shot) |
| Agrias (30, 52) | Swords, Knight Swords | Holy Knight: her Holy Sword skills need a sword |
| Meliadoul (42, 47) | Swords, Knight Swords | Divine Knight: her Rend skills need a sword |
| Orlandeau (13) | Swords, Knight Swords | Sword Saint: his Sword skills need a sword |
| Beowulf (31) | Swords | Templar: the spellsword |
| Rapha (25, 41) | Rods | Skyseer: the sky mage's rod |
| Marach (18, 26) | Poles | Netherseer. The siblings share Rod and Pole; I split them so each has their own |
| Cloud (50) | Swords, Knight Swords, Katanas, Ninja Blades | Every blade his Soldier job uses (Regabond 2026-12-30); his Limits need the Materia Blade |
| Balthier (162) | Guns | The sky pirate's gun (FFXII) |
| Luso (163) | Swords | The Game Hunter's blade |

**Left out:**
- Reis (her Dragonkin job only has bags).
- Construct 8 (a machine).
- Guests and story-only characters (Delita, Ovelia, Alma and the others).
- Generic units: their ids are 0x80 / 0x81.

## Enemy copies
- The hook goes by character id, so an enemy copy (for example Meliadoul before she joins) gets the same mask.
- That changes nothing in practice: enemy gear comes from the battle entry. Only an entry asking for automatic gear
  (0xFE) could now pick a sword for them, which they could already use in their own job.
- Returned uniques from the Warriors' Guild are generic ids (0x80 / 0x81), so they don't get it.

## Text
- No job or character description has a place for it, so no text changed.
- The Equip list simply shows the weapons.
