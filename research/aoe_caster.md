# AoE spells and the caster (2.10)

The ability action table has a "can't hit caster" flag: Flags2 bit 0x01 (FFTPatcher's
Flags II, lowest bit). Vanilla already sets it on the -ja spells, Bio line, Geomancy, breaths,
Monk skills, steals and most monster skills. The override table takes `Flags12 = [-1, value]`
(-1 keeps Flags1), the same pattern the game's own rows use for Flags34.

## Changed: damaging / debuffing AoE now skip the caster (48)
Fire, Fira, Firaga, Thunder, Thundara, Thundaga, Blizzard, Blizzara, Blizzaga, Poison,
Slow, Slowja, Stop, Immobilize, Gravity, Graviga, Meteor, Umbra, Quiescence, Hesitation,
Repose, Mimic Darlavon, Ultima (154 and 229), Divine Ultima, Disempower,
Heaven's Wrath, Ashura (170), Adamantine Blade, Maelstrom, Celestial Void, Divinity,
Hell's Wrath, Nether Ashura, Nether Blade, Nether Maelstrom, Corporeal Void, Impiety,
Meltdown, Tornado, Quake, Spark, Dischord, Twister, Almagest, Gigaflare, Midgardsormr, Nanoflare.

Already excluded the caster (unchanged): Firaja/Thundaja/Blizzaja, Bio line, Geomancy,
breaths, Aphony-Ague, the saps, Grand Cross; "enemies only" abilities (attack summons,
Draw Out attacks, dances, Toadja-Sleepja, Dispelja, Return, Celestial Stasis).

Left alone on purpose: Self-Destruct (the caster is meant to blow up).

## Healing / buff AoE still include the caster (by design)
Cure-Curaja, Regen, Protect/Protectja, Shell/Shellja, Esuna, Haste/Hasteja, Float,
Purification, Chakra, Choco Esuna, Choco Cure, Moogle, Carbuncle, Faerie, the songs,
Murasame, Kiyomori, Masamune.
