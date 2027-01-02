# Which abilities magick evasion can stop (Regabond 2027-01-02)

Read from the exe's action table (0x789620, 368 rows) with our overrideabilityactiondata.nxd applied on top (byte +6 bit 0x02, "the evade bytes count", Formula_EvadeRoll). **E** = evadable: the target's evasion slots roll (for magick formulas: accessory, shields, items from ItemEvasion.txt and job magick evasion). **-** = never evaded. Physical abilities in the list roll physical evasion instead; the same flag gates both.

- Dark Knight's own command (Darkness): Sanguine Sword 45, Infernal Strike 184, Crushing Blow 219, Abyssal Blade 220, Unholy Sacrifice 357: all **-**.
- Arithmeticks: casts the chosen spell, so it follows that spell's flag.
- Rod cantrips (Fire, Thunder, Blizzard) and magic guns (Blaze Gun, Glacial Gun, Blaster: Fire/Blizzard/Thunder family) cast Black Magicks, which carry **E**; whether the weapon-cast path rolls it isn't checked in the game yet.
- Ids above 367 (e.g. Dread March 511) have no row in this table.

## White Magicks (1-15)
- **E:** none
- **-:** Cure 1, Cura 2, Curaga 3, Curaja 4, Raise 5, Arise 6, Reraise 7, Regen 8, Protect 9, Protectja 10, Shell 11, Shellja 12, Wall 13, Esuna 14, Holy 15

## Black Magicks (16-31)
- **E:** Fire 16, Fira 17, Firaga 18, Firaja 19, Thunder 20, Thundara 21, Thundaga 22, Thundaja 23, Blizzard 24, Blizzara 25, Blizzaga 26, Blizzaja 27, Poison 28, Toad 29, Death 30, Flare 31
- **-:** none

## Time Magicks (32-44)
- **E:** Slow 34, Slowja 35, Stop 36, Immobilize 37, Gravity 42, Graviga 43
- **-:** Haste 32, Hasteja 33, Float 38, Reflect 39, Prayer 40, Quick 41, Meteor 44

## Mystic Arts (46-59)
- **E:** Umbra 46, Corruption 51, Quiescence 52, Fervor 53, Trepidation 54, Delirium 55, Hesitation 57, Repose 58, Induration 59
- **-:** Empowerment 47, Invigoration 48, Belief 49, Disbelief 50, Harmony 56

## Summon (60-75)
- **E:** none
- **-:** Moogle 60, Shiva 61, Ramuh 62, Ifrit 63, Titan 64, Golem 65, Carbuncle 66, Bahamut 67, Odin 68, Leviathan 69, Salamander 70, Sylph 71, Faerie 72, Lich 73, Cyclops 74, Zodiark 75

## Iaido (76-85)
- **E:** none
- **-:** Ashura 76, Kotetsu 77, Bizen Osafune 78, Murasame 79, Ame-no-Murakumo 80, Kiyomori 81, Muramasa 82, Kiku-ichimonji 83, Masamune 84, Chirijiraden 85

## Songs (86-92)
- **E:** none
- **-:** Seraph Song 86, Life's Anthem 87, Rousing Melody 88, Battle Chant 89, Magickal Refrain 90, Nameless Song 91, Finale 92

## Dances (93-99)
- **E:** none
- **-:** Witch Hunt 93, Mincing Minuet 94, Slow Dance 95, Magick Melody 96, Heathen Frolic 97, Distracting Dance 98, Last Waltz 99

## Martial Arts (Monk) (100-107)
- **E:** Cyclone 100, Pummel 101, Aurablast 102
- **-:** Shockwave 103, Doom Fist 104, Purification 105, Chakra 106, Revive 107

## Steal (108-114)
- **E:** Steal Gil 108, Steal Helm 110, Steal Armor 111, Steal Shield 112, Steal Weapon 113, Steal Accessory 114
- **-:** Steal Heart 109

## Speechcraft (115-125)
- **E:** none
- **-:** Inner Calm 115, Entice 116, Stall 117, Praise 118, Intimidate 119, Preach 120, Enlighten 121, Condemn 122, Defraud 123, Insult 124, Mimic Darlavon 125

## Geomancy (126-137)
- **E:** none
- **-:** Sinkhole 126, Torrent 127, Tanglevine 128, Contortion 129, Tremor 130, Wind Slash 131, Will-o'-the-Wisp 132, Quicksand 133, Sandstorm 134, Snowstorm 135, Wind Blast 136, Magma Surge 137

## Rend (Knight) (138-145)
- **E:** Rend Helm 138, Rend Armor 139, Rend Shield 140, Rend Weapon 141, Rend MP 142, Rend Speed 143, Rend Power 144, Rend Magick 145
- **-:** none

## Fundaments / Squire (146-153)
- **E:** Throw Stone 148
- **-:** Focus 146, Rush 147, Salve 149, Tailwind 150, Steel 151, Chant 152, Shout 153

## Holy Sword (Orlandeau) (155-159)
- **E:** none
- **-:** Judgment Blade 155, Cleansing Strike 156, Northswain's Strike 157, Hallowed Bolt 158, Divine Ruination 159

## Mighty Sword (Meliadoul) (160-163)
- **E:** none
- **-:** Crush Armor 160, Crush Helm 161, Crush Weapon 162, Crush Accessory 163

## Other story swords (164-168)
- **E:** none
- **-:** Duskblade 164, Shadowblade 165, Unholy Darkness 166, Dispelna 167, Celestial Stasis 168

## Sky / Nether Mantra (169-180)
- **E:** none
- **-:** Heaven's Wrath 169, Ashura 170, Adamantine Blade 171, Maelstrom 172, Celestial Void 173, Divinity 174, Hell's Wrath 175, Nether Ashura 176, Nether Blade 177, Nether Maelstrom 178, Corporeal Void 179, Impiety 180

## Story abilities (181-201)
- **E:** none
- **-:** Petrify 181, Shadowbind 182, Suffocate 183, Infernal Strike 184, Revengeance 185, Manaburn 186, Petrify 187, Fowlheart 188, Embrace 189, Darkness 190, Aphony 191, Befuddle 192, Bind 193, Nightmare 194, Ague 195, Magicksap 196, Speedsap 197, Powersap 198, Mindsap 199, Blood Drain 200, Charm 201

## Bio family (Celia/Lede etc.) (202-211)
- **E:** Bio 202, Bio 203, Bio 204, Biora 205, Biora 206, Biora 207, Biora 208, Bioga 209, Bioga 210, Bioga 211
- **-:** none

## Story abilities 2 (212-233)
- **E:** Bomblet 225
- **-:** Aegis 212, Leg Shot 213, Arm Shot 214, Seal Evil 215, Meltdown 216, Tornado 217, Quake 218, Crushing Blow 219, Abyssal Blade 220, Toadja 221, Gravija 222, Flareja 223, Blindja 224, Stand Fast 226, Confuseja 227, Sleepja 228, Ultima 229, Divine Ultima 230, Disempower 231, Dispelja 232, Return 233

## Spellblade (Dark Knight / Meliadoul) (234-247)
- **E:** Blind 234, Syphon 235, Drain 236, Faith 237, Doubt 238, Zombie 239, Silence 240, Berserk 241, Chicken 242, Confuse 243, Dispel 244, Disable 245, Sleep 246, Break 247
- **-:** none

## Dragon (Reis) (248-255)
- **E:** Ice Breath 248, Fire Breath 249, Thunder Breath 250
- **-:** Dragon's Charm 251, Dragon's Gift 252, Dragon's Might 253, Dragon's Speed 254, Holy Breath 255

## WotL specials (256-264)
- **E:** none
- **-:** Vengeance 256, Braver 257, Cross Slash 258, Blade Burst 259, Ascension 260, Meteorain 261, Finishing Touch 262, Omnislash 263, Cherry Blossom 264

## Monsters (265-354)
- **E:** Choco Beak 265, Choco Pellets 266, Tackle 270, Goblin Punch 271, Eye Gouge 273, Bloodfeast 274, Bite 275, Bomblet 276, Flame Attack 278, Claw 280, Cat Scratch 281, Blaster 282, Venom Fang 283, Blood Drain 284, Tentacles 285, Ink 286, Chop 290, Thunder Anima 291, Water Anima 292, Ice Anima 293, Wind Anima 294, Ectoplasm 295, Zombie Touch 296, Sleep Touch 297, Drain Touch 298, Oily Touch 299, Wing Buffet 300, Bewitching Gaze 301, Dread Gaze 302, Talon Dive 305, Beak 306, Glitterlust 307, Peck 309, Reckless Charge 310, Pickaxe 320, Breathe Fire 324, Tentacles 325, Goo 327, Malboro Spores 329, Gore 330, Heave 331, Charge 335, Tail Sweep 336, Ice Breath 337, Fire Breath 338, Thunder Breath 339, Tri-Attack 340, Tri-Breath 341, Snakecharm 345
- **-:** Choco Meteor 267, Choco Esuna 268, Choco Cure 269, Spin Punch 272, Self-Destruct 277, Spark 279, Dischord 287, Mind Blast 288, Level Drain 289, Beam 303, Doom 304, Featherbomb 308, Snort 311, Squeal 312, Toot 313, Bequeath Bacon 314, Leaf Rain 315, Guardian Nymph 316, Shell Nymph 317, Life Nymph 318, Magick Nymph 319, Feral Spin 321, Earthsplitter 322, Beef Up 323, Lick 326, Bad Breath 328, Twister 332, Almagest 333, Gigaflare 334, Tri-Thunder 342, Tri-Flame 343, Dark Whisper 344, Poisonous Frog 346, Midgardsormr 347, Karma 348, Nanoflare 349, Grand Cross 350, Destroy 351, Compress 352, Dispose 353, Pulverize 354

## Dark Knight (Darkness) / misc (355-358)
- **E:** none
- **-:** Energize 355, Parasite 356, Unholy Sacrifice 357, Barrage 358

## Plunder (359-366)
- **E:** Plunder Gil 359, Plunder Helm 361, Plunder Armor 362, Plunder Shield 363, Plunder Weapon 364, Plunder Accessory 365
- **-:** Plunder Heart 360, Plunder EXP 366
