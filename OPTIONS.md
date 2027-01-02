# Configure Mod options

Open Reloaded-II, select **FFT RegaBalance**, click **Configure Mod**. Saving writes the matching files into the
mod's folder; the game picks them up at its next start (the console shows `[Regabond] <version> OK - …`).
The defaults are the mod as designed, and they leave the shipped files untouched (byte for byte).

Unless a line says otherwise, **every option applies to enemies as well as your party**.

"Vanilla" below means the game's own value (with WotL Restoration's changes, where it makes any).

## Options in 2.4.1

At a glance (default first):

| Option | Choices | What it touches |
|---|---|---|
| Status durations | Regabond / Vanilla | StatusEffectData |
| Combat pacing | Regabond / Vanilla | JobData (human jobs: HP multiplier, HP growth, evasion), ItemWeaponData (power, evasion) |
| Monster toughness | Regabond / Vanilla | JobData (monster rows), MonsterJobCommandData, SpawnData row 3 HP and MP |
| Difficulty levels | Regabond / Vanilla | difficultylevel |
| Spell power | x1.3 / x1.0 | overrideabilityactiondata (power) |
| Spell economy | Regabond / Vanilla | overrideabilityactiondata (MP, range, area, vertical, charge time) |
| Ability JP costs | Regabond / Vanilla | AbilityData (JPCost) |
| Generic job innate abilities | On / Off | JobData rows 74-93 |
| Squire Reequip | On / Off | JobData |
| Mythril magic bonus | On / Off | ItemData |
| WotL legendary items in shops (experimental) | Never / LateGame / Always | WotLItemData (read by WotL Restoration) |
| Evasive Stance / Aim +20 JP cost | Regabond / OtherMods | AbilityData |
| Weather (2.5, on by default) | On / Off | DLL hooks: random-battle weather rolls from Weather.txt (see below) |
| Battle code changes | On / Off | DLL hooks (guns, axes/flails, Geomancy procs); Off also restores the 2.4.5 gun/axe/flail WP |
| Text | Regabond / Vanilla / RegabondPlusScaling | ability.en, item.en, jobcommand.en, job.en |
| Brave/Faith stacks (on by default since 2027-01-01) | On / Off | DLL hooks: Brave and Faith shift in battle, nothing kept (see below) |
| Prestige jobs (on by default since 2027-01-01) | On / Off | DLL hooks: 5 prestige jobs for generics on the job screen's page two (see below) |
| HP cap 9999 (on by default since 2027-01-01) | On / Off | DLL patches: max HP/MP and one hit's damage capped at 9999 (vanilla 999) |

**How options overlap:**
- **Ability JP costs = Vanilla** includes Evasive Stance and Aim +20, so the separate JP-cost setting then makes no
  difference.
- **Generic innates = Off** includes the Squire's Reequip. The Squire Reequip setting still controls Ramza's, Delita's
  and Argath's Squire jobs.
- **Spell power and Spell economy are independent.** All four combinations ship as prepared files.

### Status durations (Battle pacing)
- **Regabond** (default) or **Vanilla**.
- Table: `StatusEffectData`. With Vanilla, Regabond's file is simply left out.

The values are status clock counts: higher lasts longer.

| Status | Regabond | Vanilla |
|---|---|---|
| Poison | 63 | 36 |
| Regen | 32 | 36 |
| Haste | 28 | 32 |
| Slow | 36 | 24 |
| Sleep | 48 | 60 |
| Immobilize | 32 | 24 |
| Disable | 32 | 24 |
| Reflect | 24 | 32 |
| Doom | 4 | 3 |

### HP scale (removed in 2.10)
Removed: HP now comes from the pacing tables (human jobs, and monster base HP 120 with slower monster growth), built so
that nothing reaches 999 HP before Lv99. An old Config.json that still holds an HP scale value loads without errors;
the value is ignored. A damage-based "combat pacing" slider is proposed for the final options pass instead.

### Combat pacing (Battle pacing)
- **Regabond** (default) or **Vanilla**.
- Tables: `JobData` (HPMultiplier, HPGrowth and CharacterEvasion of every non-monster job) and `ItemWeaponData`
  (Power and Evasion of every weapon).
- With Vanilla those fields are dropped, so the game's (or WotL Restoration's) values apply. Every other Regabond job
  change stays: PA/MA/MP multipliers and growth, equipment, elements.

Summary:
- **Evasion:** every generic job +15 to +20 (Squire 25 (5), Knight 30 (10), Thief 45 (25), Ninja 50 (30), mages 20 (5)).
- **HP:** frail jobs get more HP (Samurai 100 (75), Summoner 100 (70), Bard and Dancer 80 (55/60)); bruisers slightly
  less (Knight 110 (120), Monk 125 (135), Dragoon 110 (120)). HP growth is evened to 11 for most jobs.
- **Weapons:** power is lowered on 103 of the 109 changed weapons, typically to about 70% (Broadsword 3 (4),
  Mythril Sword 4 (7)), and weapon evasion is raised (Broadsword 15 (5)).

<details><summary>All job changes: Regabond (vanilla)</summary>

| Job | HP multiplier | HP growth (lower = faster) | Evasion |
|---|---|---|---|
| 1 Squire Ramza | — | — | 25 (10) |
| 2 Squire Ramza | — | — | 25 (10) |
| 3 Gallant Knight Ramza | — | — | 30 (10) |
| 4 Squire Delita | — | 11 (10) | 25 (5) |
| 5 Holy Knight Delita | — | 11 (10) | 30 (10) |
| 6 unnamed | — | — | 35 (15) |
| 7 Squire Argath | — | 11 (10) | 25 (15) |
| 8 Ark Knight | 170 (168) | — | 40 (10) |
| 9 Rune Knight | — | — | 30 (10) |
| 10 unnamed | — | — | 30 (10) |
| 11 unnamed | — | — | 30 (10) |
| 13 Sword Saint | — | 11 (10) | 35 (20) |
| 14 unnamed | — | — | 30 (10) |
| 15 Dragonkin | — | — | 25 (7) |
| 16 Celebrant | — | — | 30 (9) |
| 17 Fell Knight | — | — | 35 (15) |
| 18 Netherseer | — | — | 30 (8) |
| 19 unnamed | — | — | 30 (10) |
| 20 Cleric | — | — | 45 (24) |
| 21 Astrologer | 110 (108) | — | 35 (15) |
| 22 Machinist | — | — | 35 (18) |
| 23 Fell Knight | — | — | 35 (15) |
| 24 unnamed | — | — | 30 (10) |
| 25 Skyseer | — | — | 20 (10) |
| 26 Netherseer | — | 11 (10) | 20 (8) |
| 27 Ark Knight | — | — | 40 (16) |
| 29 unnamed | — | — | 30 (10) |
| 30 Holy Knight | — | 11 (10) | 35 (25) |
| 31 Templar | 120 (122) | 11 (10) | 25 (14) |
| 32 White Knight | — | — | 20 (10) |
| 33 unnamed | — | — | 30 (10) |
| 34 Machinist | — | — | 35 (18) |
| 35 unnamed | — | — | 30 (10) |
| 36 Divine Knight | — | — | 45 (25) |
| 37 Divine Knight | — | — | 40 (21) |
| 38 Nightblade | — | — | 30 (10) |
| 39 Sorcerer | — | — | 35 (14) |
| 40 White Knight | — | — | 35 (15) |
| 41 Skyseer | — | — | 30 (10) |
| 42 Divine Knight | — | 11 (10) | 30 (12) |
| 43 Machinist | — | — | 35 (18) |
| 44 Cleric | — | — | 35 (18) |
| 45 Assassin | — | — | 50 (30) |
| 46 Assassin | — | — | 45 (28) |
| 47 Divine Knight | — | — | 30 (12) |
| 48 Cleric | — | — | 35 (18) |
| 49 unnamed | — | — | 30 (10) |
| 50 Solider | 120 (125) | — | 40 (20) |
| 51 Ark Knight | — | 11 (8) | 40 (22) |
| 52 Holy Knight | — | — | 45 (25) |
| 53 unnamed | 85 (75) | — | — |
| 54 unnamed | 90 (80) | — | — |
| 55 unnamed | 85 (75) | — | — |
| 56 unnamed | 85 (75) | — | — |
| 58 unnamed | — | — | 30 (10) |
| 59 unnamed | — | — | 30 (10) |
| 60 Gigas | — | — | 35 (18) |
| 61 Knight | — | — | 30 (10) |
| 62 Death Seraph | 90 (85) | — | 45 (24) |
| 63 Archer | — | — | 30 (10) |
| 64 Bringer of Order | 90 (83) | — | 30 (12) |
| 65 High Seraph | 80 (70) | — | 30 (11) |
| 66 Black Mage | 110 (100) | — | 20 (5) |
| 67 The Impure | 80 (65) | — | 30 (12) |
| 68 Time Mage | — | — | 20 (5) |
| 69 The Wroth | — | — | 35 (19) |
| 70 Mystic | — | — | 20 (5) |
| 71 Summoner | 90 (85) | — | 20 (5) |
| 72 Holy Dragon | 150 (130) | 5 (6) | 20 (5) |
| 73 Arch Seraph | — | — | 30 (10) |
| 74 Squire | — | — | 25 (5) |
| 75 Chemist | — | 11 (12) | 20 (5) |
| 76 Knight | 110 (120) | 11 (10) | 30 (10) |
| 77 Archer | — | — | 30 (10) |
| 78 Monk | 125 (135) | 11 (9) | 40 (20) |
| 79 White Mage | 85 (80) | 11 (10) | 20 (5) |
| 80 Black Mage | 80 (75) | 11 (12) | 20 (5) |
| 81 Time Mage | 80 (75) | 11 (12) | 20 (5) |
| 82 Summoner | 100 (70) | 11 (13) | 20 (5) |
| 83 Thief | — | — | 45 (25) |
| 84 Orator | — | — | 25 (5) |
| 85 Mystic | 90 (75) | 11 (12) | 25 (5) |
| 86 Geomancer | — | 11 (10) | 30 (10) |
| 87 Dragoon | 110 (120) | 11 (10) | 35 (15) |
| 88 Samurai | 100 (75) | 11 (12) | 40 (20) |
| 89 Ninja | 80 (70) | 11 (12) | 50 (30) |
| 90 Arithmetician | 80 (65) | 11 (14) | 20 (5) |
| 91 Bard | 80 (55) | 11 (20) | 20 (5) |
| 92 Dancer | 80 (60) | 11 (20) | 20 (5) |
| 93 Mime | — | 8 (6) | 20 (5) |
| 160 unnamed | 110 (80) | — | — |
| 161 unnamed | 80 (50) | — | — |
| 162 unnamed | 140 (110) | — | — |
| 163 unnamed | 150 (120) | — | — |
| 164 unnamed | 180 (150) | — | — |
| 165 unnamed | 180 (150) | — | — |
| 166 unnamed | 150 (122) | — | — |
| 167 unnamed | 190 (160) | — | — |
| 168 unnamed | 160 (130) | — | — |

</details>

<details><summary>All weapon changes: Regabond (vanilla)</summary>

| Weapon | Power | Evasion |
|---|---|---|
| Dagger | — | 15 (5) |
| Mythril Knife | 3 (4) | 15 (5) |
| Blind Knife | — | 15 (5) |
| Mage Masher | — | 15 (5) |
| Platinum Dagger | — | 15 (10) |
| Main Gauche | 5 (6) | — |
| Orichalcum Dirk | 6 (7) | 15 (5) |
| Assassin's Dagger | 6 (7) | 15 (5) |
| Air Knife | 6 (10) | 15 (5) |
| Zwill Straightblade | 7 (12) | 15 (10) |
| Ninja Blade | 6 (8) | — |
| Kunai | 6 (9) | 10 (5) |
| Kodachi | 7 (10) | — |
| Ninja Longblade | 8 (12) | 10 (5) |
| Spellbinder | 8 (13) | — |
| Sasuke's Blade | 9 (14) | — |
| Iga Blade | 10 (15) | — |
| Koga Blade | 10 (15) | — |
| Broadsword | 3 (4) | 15 (5) |
| Longsword | 4 (5) | 15 (10) |
| Iron Sword | 5 (6) | 15 (5) |
| Mythril Sword | 4 (7) | 15 (8) |
| Blood Sword | 6 (8) | 15 (5) |
| Coral Sword | 6 (8) | 15 (5) |
| Ancient Sword | 7 (9) | 15 (5) |
| Sleep Blade | 7 (9) | 15 (5) |
| Platinum Sword | 8 (12) | 15 (10) |
| Diamond Sword | 9 (10) | 15 (10) |
| Icebrand | 9 (13) | 15 (10) |
| Runeblade | 9 (14) | — |
| Nagnarok | 4 (1) | — |
| Materia Blade | 8 (10) | 30 (10) |
| Defender | 11 (16) | — |
| Save the Queen | 12 (18) | — |
| Excalibur | 14 (21) | — |
| Ragnarok | 16 (24) | — |
| Chaos Blade | 27 (40) | — |
| Ashura | 8 (7) | 5 (15) |
| Kotetsu | — | 5 (15) |
| Bizen Osafune | — | 5 (15) |
| Murasame | 11 (10) | 5 (15) |
| Ame-no-Murakumo | — | 5 (15) |
| Kiyomori | — | 5 (15) |
| Muramasa | — | 5 (15) |
| Kiku-ichimonji | — | 5 (15) |
| Masamune | — | 5 (15) |
| Chirijiraden | 22 (25) | 5 (15) |
| Battle Axe | 3 (9) | — |
| Giant's Axe | 6 (12) | — |
| Slasher | 8 (16) | — |
| Rod | 2 (3) | 5 (20) |
| Thunder Rod | 2 (3) | 5 (20) |
| Flame Rod | 2 (3) | 5 (20) |
| Ice Rod | 2 (3) | 5 (20) |
| Poison Rod | — | 5 (20) |
| Wizard's Rod | 2 (4) | 5 (20) |
| Dragon Rod | 4 (5) | 5 (20) |
| Rod of Faith | 4 (5) | 5 (20) |
| Oak Staff | 2 (3) | 20 (15) |
| White Staff | 2 (3) | 20 (15) |
| Healing Staff | — | 20 (15) |
| Serpent Staff | 4 (5) | 20 (15) |
| Mage's Staff | 3 (4) | 20 (15) |
| Golden Staff | 4 (6) | 20 (15) |
| Zeus Mace | 4 (6) | — |
| Staff of the Magi | 4 (7) | — |
| Iron Flail | 7 (9) | — |
| Flail of Flame | 9 (11) | — |
| Morning Star | 10 (16) | — |
| Scorpion Tail | 10 (23) | — |
| Romandan Pistol | 5 (6) | — |
| Mythril Gun | 6 (8) | — |
| Stoneshooter | 7 (16) | — |
| Glacial Gun | 15 (20) | — |
| Blaze Gun | 15 (21) | — |
| Blaster | 15 (22) | — |
| Bowgun | 3 (3) | — |
| Knightslayer | 5 (3) | — |
| Crossbow | 6 (4) | — |
| Poison Crossbow | 6 (4) | — |
| Hunting Crossbow | 7 (6) | — |
| Gastrophetes | 9 (10) | — |
| Longbow | 3 (4) | — |
| Silver Bow | 4 (5) | — |
| Lightning Bow | 5 (6) | — |
| Windslash Bow | 7 (8) | — |
| Mythril Bow | 6 (7) | — |
| Artemis Bow | 8 (10) | — |
| Yoichi Bow | 8 (12) | — |
| Perseus Bow | 11 (16) | — |
| Lamia's Harp | 7 (10) | — |
| Bloodstring Harp | 8 (13) | — |
| Faerie Harp | 7 (15) | — |
| Battle Folio | 5 (7) | — |
| Bestiary | 5 (8) | — |
| Papyrus Codex | 6 (9) | — |
| Omnilex | 8 (11) | — |
| Javelin | 6 (8) | — |
| Spear | 6 (9) | — |
| Mythril Spear | 7 (10) | — |
| Partisan | 8 (11) | — |
| Obelisk | 8 (12) | — |
| Holy Lance | 9 (14) | — |
| Dragon Whisker | 12 (17) | — |
| Javelin | 16 (30) | — |
| Cypress Pole | 4 (6) | — |
| Battle Bamboo | 4 (7) | — |
| Musk Pole | 6 (8) | — |
| Iron Fan | 6 (9) | — |
| Gokuu's Pole | 7 (10) | — |
| Ivory Pole | 8 (11) | — |
| Eight-fluted Pole | 8 (12) | — |
| Whale Whisker | 12 (16) | — |
| Catskin Bag | 7 (10) | — |
| Fallingstar Bag | 14 (20) | — |
| Proudhide Bag | 8 (12) | — |
| Hardscale Bag | 9 (14) | — |
| Damask Cloth | 6 (8) | — |
| Cashmere | 7 (10) | — |
| Wyrmweave Silk | 10 (15) | — |
| Fuma Shuriken | 6 (7) | — |
| Yagyu Darkrood | 8 (10) | — |
| Flameburst Bomb | 6 (8) | — |
| Snowmelt Bomb | 6 (8) | — |
| Spark Bomb | 6 (8) | — |

</details>

### Monster toughness (Battle pacing)
- **Regabond** (default) or **Vanilla**.
- Tables: `JobData` rows 94-159 and 169-173 (every field), `MonsterJobCommandData` (removed with Vanilla), and
  `SpawnData` row 3 MP (monster starting MP base 20, vanilla 8).
- Regabond changes:
  - HP multiplier typically +5 to +25 (Behemoth 155 (140), Automaton 190 (115)).
  - MP multipliers of 100+ (vanilla as low as 1).
  - Reworked PA/MA growth.
  - PA multipliers tuned so a monster's normal attack needs about 6 hits to KO an on-level geared party unit (2.4.3,
    from play-testing; early families +5% in 2.4.4; e.g. Bomb 99 (100), Skeleton 92 (108), Behemoth 79 (134), Tiamat 81 (175)). Tool:
    `tools/tune_monster_pa.py`.
  - An element each family resists.
  - A family reaction in place of Counter (innate slot 3).
  - Extra skills.

<details><summary>All monster changes: Regabond (vanilla)</summary>

| Monster | HP mult | MP mult | PA mult | MA mult | other changes |
|---|---|---|---|---|---|
| Chocobo | 110 (108) | — | 86 (98) | — | MPGrowth, SpeedMultiplier, MAGrowth, CharacterEvasion, HalveElements |
| Black Chocobo | 95 (80) | — | 101 (150) | — | MPGrowth, SpeedMultiplier, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Red Chocobo | 100 (91) | 100 (90) | 90 (130) | — | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Goblin | 120 (117) | 100 (40) | 92 (98) | — | InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Black Goblin | 100 (86) | 100 (35) | 98 (103) | — | InnateAbilityId1, InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Gobbledyguck | 110 (98) | 100 (75) | 93 (115) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Bomb | 100 (85) | 100 (20) | 99 (100) | — | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Grenade | 100 (87) | 100 (30) | 94 (85) | — | MPGrowth, PAGrowth, CharacterEvasion |
| Exploder | 130 (124) | 100 (40) | 89 (116) | — | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Red Panther | 100 (116) | 100 (50) | 89 (98) | — | InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Coeurl | 120 (91) | 100 (60) | 96 (116) | — | InnateAbilityId3, MPGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Vampire Cat | 120 (99) | 100 (70) | 94 (132) | — | InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Piscodaemon | 110 (108) | — | — | — | InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Squidraken | 120 (115) | — | 92 (101) | — | InnateAbilityId1, InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Mindflayer | 100 (92) | — | 93 (127) | — | InnateAbilityId1, InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Skeleton | 120 (115) | 100 (5) | 92 (108) | 90 (85) | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Bonesnatch | 95 (90) | 100 (4) | 93 (123) | 110 (87) | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Skeletal Fiend | 105 (101) | 100 (3) | 87 (125) | 100 (88) | MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Ghoul | 95 (83) | — | 94 (90) | — | InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, WeakElements |
| Ghast | 95 (82) | 100 (96) | 97 (93) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, WeakElements |
| Revenant | 100 (93) | 100 (64) | 88 (97) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, WeakElements |
| Floating Eye | 100 (80) | 100 (80) | 93 (90) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Ahriman | 90 (75) | 100 (95) | 103 (140) | — | InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Plague Horror | 90 (77) | — | 89 (127) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Jura Aevis | 95 (90) | 100 (40) | 91 (105) | — | InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Steelhawk | 95 (85) | 100 (60) | 91 (108) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Cockatrice | 105 (101) | 100 (10) | 91 (152) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Pig | 90 (69) | 100 (1) | None (70) | — | InnateAbilityId2, InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth, Move |
| Swine | 105 (83) | 100 (1) | None (80) | — | InnateAbilityId2, InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth, Move |
| Wild Boar | 100 (77) | 100 (1) | 114 (160) | — | InnateAbilityId2, InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth, Move |
| Dryad | 160 (150) | — | 104 (102) | — | InnateAbilityId3, MPGrowth, PAGrowth, MAGrowth |
| Treant | 135 (130) | — | — | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth |
| Elder Treant | 170 (175) | — | 87 (97) | — | InnateAbilityId2, InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth |
| Wisenkin | 150 (135) | 100 (5) | 81 (120) | — | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Minotaur | 185 (160) | 130 (8) | 85 (152) | — | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Sekhret | 175 (151) | 100 (10) | 87 (173) | — | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion, HalveElements |
| Malboro | — | 100 (15) | 92 (105) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth |
| Ochu | — | 100 (15) | 87 (110) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth |
| Greater Malboro | — | 100 (10) | 80 (98) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth |
| Behemoth | 155 (140) | — | 79 (134) | — | MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Behemoth King | 165 (150) | — | 80 (149) | — | InnateAbilityId2, HPGrowth, MPGrowth, MAGrowth, CharacterEvasion |
| Dark Behemoth | 175 (161) | — | 80 (200) | 90 (95) | HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Dragon | 145 (133) | 100 (75) | 86 (136) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Blue Dragon | 145 (135) | — | 81 (130) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Red Dragon | 165 (157) | — | 82 (147) | — | InnateAbilityId3, HPGrowth, MPGrowth, PAGrowth, MAGrowth, CharacterEvasion |
| Hydra | 90 (80) | 100 (50) | 75 (133) | — | InnateAbilityId3, MPGrowth, PAGrowth, InnateStatus |
| Greater Hydra | 110 (100) | — | 77 (151) | — | InnateAbilityId3, MPGrowth, PAGrowth, InnateStatus |
| Tiamat | 120 (112) | 120 (90) | 81 (175) | — | InnateAbilityId3, MPGrowth, InnateStatus |
| Byblos | — | — | — | — | HPGrowth |
| Automaton | 190 (115) | — | 145 (142) | — | HPGrowth, NullifyElements, HalveElements |
| Reaver | — | — | — | — | HPGrowth, PAGrowth, CharacterEvasion, HalveElements, WeakElements |
| Keeper of Darkness | 110 (100) | — | — | — | InnateAbilityId4, HPGrowth, CharacterEvasion |
| Archaeodaemon | 145 (140) | — | 135 (130) | 150 (145) | InnateAbilityId4, HPGrowth, PAGrowth, MAGrowth, CharacterEvasion, WeakElements |
| Ultima Demon | — | — | 140 (135) | 133 (128) | HPGrowth, PAGrowth, CharacterEvasion |
| Red Panther | 120 (116) | 100 (50) | 89 (98) | — | InnateAbilityId3, MPGrowth, MAGrowth |
| Goblin | 120 (117) | 100 (40) | 92 (98) | — | InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth |
| Black Goblin | 100 (86) | 100 (35) | 98 (103) | — | InnateAbilityId3, MPGrowth, MAGrowth |
| Bomb | 100 (85) | 100 (20) | 99 (100) | — | InnateAbilityId3, MPGrowth, MAGrowth |
| Chocobo | 120 (108) | — | 86 (98) | — | InnateAbilityId3, HPGrowth, MPGrowth, MAGrowth |

</details>

### Difficulty levels (Battle pacing)
- **Regabond** (default) or **Vanilla**.
- File: `difficultylevel`.
- Each level has four damage modifiers: damage to enemies, damage to the party, and the same two for command 21.
  Normal is 100/100/100/100 in both.

| Level | Regabond | Vanilla |
|---|---|---|
| Easy | 110 / 70 / 110 / 70 | 110 / 50 / 110 / 50 |
| Tactician | 100 / 100 / 100 / 100 (like Normal) | 70 / 120 / 35 / 120 |

- **Tactician (Hard), with either choice** ([research/hard_mode.md](research/hard_mode.md)); `Tests\nohard.txt`
  turns these off:
  - no Tactician-only Speed bonuses for Ch3-4 story enemies (vanilla gives 56 of them +10 to +40);
  - enemy levels 2 higher (fixed-level bosses and named units too, so they keep their gap);
  - random battles: +1 champion (the battle's top job, party level +5, gear by level, a synergy secondary) and one
    upgraded loadout.

### Spell power (Magic)
- **Times1_3** (default) or **Times1_0**.
- Table: `overrideabilityactiondata`.
- Only power changes here; MP costs, ranges and charge times are set by Spell economy.

| Spell | Times1_3 | Times1_0 (vanilla power) |
|---|---|---|
| Fire / Thunder / Blizzard | 18 | 14 |
| Fira / Thundara / Blizzara | 23 | 18 |
| Firaga / Thundaga / Blizzaga | 31 | 24 |
| Firaja / Thundaja / Blizzaja | 42 | 32 |
| Holy | 65 | 50 |
| Flare | 60 | 46 |
| Meteor | 52 | 40 |
| Shiva / Ramuh / Ifrit | 26 | 20 |
| Titan | 29 | 22 |
| Leviathan / Salamander | 44 | 34 |
| Odin | 47 | 36 |
| Bahamut | 55 | 42 |
| Cyclops | 57 | 44 |
| Zodiark | 117 | 90 |

Damage is roughly power × MA, so Times1_3 is about +30% magic damage.

### Spell economy (Magic)
- **Regabond** (default) or **Vanilla**.
- Table: `overrideabilityactiondata` (MPCost, Range, EffectArea, Vertical, CT).
- Regabond reworks 115 abilities:
  - Mostly shorter range (Cura, Curaga and Arise 3 (4); summons 2 (4)).
  - More MP for big spells (Curaga 24 (16), Arise 50 (20)).
  - Summons cost much more MP (Shiva, Ramuh and Ifrit 60 (24); Bahamut 80 (60)).
  - Cure becomes single-target (area 0 (1)) but faster (charge time 3 (4)).
- Vanilla keeps only Regabond's spell power (and 3 added status effects).

<details><summary>All spell economy changes: Regabond (vanilla)</summary>

| Ability | MP | Range | Area | Vertical | Charge time |
|---|---|---|---|---|---|
| Cure | — | — | 0 (1) | 0 (1) | 3 (4) |
| Cura | — | 3 (4) | — | — | — |
| Curaga | 24 (16) | 3 (4) | 2 (1) | — | — |
| Curaja | 24 (20) | 3 (4) | — | — | 7 (10) |
| Raise | — | 3 (4) | — | — | — |
| Arise | 50 (20) | 3 (4) | 2 (0) | 2 (0) | — |
| Reraise | — | — | — | — | 3 (7) |
| Regen | 12 (8) | — | 2 (1) | — | 2 (4) |
| Protect | — | — | — | 1 (0) | 3 (4) |
| Protectja | 20 (24) | — | 2 (1) | — | 5 (7) |
| Shell | — | — | — | 1 (0) | 3 (4) |
| Shellja | — | — | 2 (1) | — | 5 (7) |
| Wall | 18 (24) | — | — | — | 3 (4) |
| Holy | 60 (56) | 4 (5) | — | — | 7 (6) |
| Fire | 8 (6) | 2 (4) | — | — | — |
| Fira | 16 (12) | 2 (4) | 2 (1) | 1 (2) | — |
| Firaga | 32 (24) | 2 (4) | 2 (1) | 1 (3) | — |
| Firaja | 54 (48) | 2 (4) | 3 (2) | 2 (3) | — |
| Thunder | — | 3 (4) | 0 (1) | 0 (1) | 3 (4) |
| Thundara | 12 (10) | — | 0 (1) | 0 (2) | 4 (5) |
| Thundaga | — | 5 (4) | 0 (1) | 0 (3) | 5 (7) |
| Thundaja | — | — | 1 (2) | 2 (3) | 7 (10) |
| Blizzard | 5 (6) | 3 (4) | 0 (1) | 0 (1) | 3 (4) |
| Blizzara | 10 (12) | 2 (4) | — | — | — |
| Blizzaga | 20 (24) | 3 (4) | — | — | — |
| Blizzaja | 40 (48) | 3 (4) | — | 4 (3) | — |
| Poison | — | — | — | — | 2 (3) |
| Death | 32 (24) | 3 (4) | — | — | — |
| Flare | — | 4 (5) | — | — | — |
| Haste | — | — | — | 1 (0) | — |
| Hasteja | 25 (30) | — | 2 (1) | — | — |
| Slow | — | — | — | 1 (0) | — |
| Slowja | 25 (30) | — | 2 (1) | — | — |
| Reflect | — | 3 (4) | — | — | — |
| Quick | — | 3 (4) | — | — | 2 (4) |
| Gravity | — | 3 (4) | 2 (1) | — | — |
| Invigoration | — | 3 (4) | — | — | — |
| Belief | — | 3 (4) | — | — | — |
| Disbelief | — | 3 (4) | — | — | — |
| Corruption | — | 3 (4) | — | — | — |
| Quiescence | — | 3 (4) | — | — | — |
| Fervor | — | 3 (4) | — | — | — |
| Trepidation | — | 3 (4) | — | — | — |
| Harmony | — | 3 (4) | — | — | — |
| Hesitation | — | 3 (4) | — | — | — |
| Repose | — | 3 (4) | — | — | — |
| Induration | — | 3 (4) | — | — | — |
| Moogle | 35 (8) | 2 (4) | 3 (2) | — | — |
| Shiva | 60 (24) | 2 (4) | 1 (2) | 4 (2) | 5 (7) |
| Ramuh | 60 (24) | 6 (4) | 1 (2) | 3 (2) | 5 (7) |
| Ifrit | 60 (24) | 2 (4) | 3 (2) | — | 5 (7) |
| Titan | 70 (30) | 2 (4) | — | 6 (2) | 5 (10) |
| Golem | 55 (40) | — | — | — | — |
| Carbuncle | 55 (30) | 2 (4) | 3 (2) | 3 (2) | 4 (5) |
| Bahamut | 80 (60) | 2 (4) | 4 (3) | — | 10 (15) |
| Odin | 70 (50) | 3 (4) | 1 (3) | — | 2 (13) |
| Leviathan | 70 (48) | 2 (4) | — | — | 8 (13) |
| Salamander | 70 (48) | 2 (4) | 5 (2) | — | 8 (13) |
| Sylph | 50 (26) | 2 (4) | 3 (2) | 3 (2) | 5 (7) |
| Faerie | 50 (28) | 2 (4) | 3 (2) | 3 (2) | 5 (7) |
| Lich | 70 (40) | 2 (4) | 3 (2) | 3 (2) | — |
| Cyclops | 80 (62) | 2 (4) | 3 (2) | — | — |
| Zodiark | — | 2 (4) | 4 (3) | 4 (3) | 12 (17) |
| Doom Fist | — | 2 (1) | — | 1 (0) | — |
| Steal Heart | — | 1 (3) | — | — | — |
| Steal EXP | — | 2 (1) | — | — | — |
| Sinkhole | — | — | — | 1 (0) | — |
| Torrent | — | — | — | 1 (0) | — |
| Tanglevine | — | — | — | 1 (0) | — |
| Contortion | — | — | — | 1 (0) | — |
| Tremor | — | — | — | 1 (0) | — |
| Wind Slash | — | — | — | 1 (0) | — |
| Will-o'-the-Wisp | — | — | — | 1 (0) | — |
| Quicksand | — | — | — | 1 (0) | — |
| Sandstorm | — | — | — | 1 (0) | — |
| Snowstorm | — | — | — | 1 (0) | — |
| Wind Blast | — | — | — | 1 (0) | — |
| Magma Surge | — | — | — | 1 (0) | — |
| Throw Stone | — | 2 (4) | — | — | — |
| Tailwind | 2 (0) | 2 (3) | — | — | — |
| Shout | 2 (0) | — | — | — | — |
| Judgment Blade | 5 (0) | — | — | — | — |
| Cleansing Strike | 5 (0) | — | — | — | — |
| Northswain's Strike | 5 (0) | — | — | — | — |
| Hallowed Bolt | 5 (0) | — | — | — | — |
| Divine Ruination | 5 (0) | — | — | — | — |
| Crush Armor | 5 (0) | — | — | — | — |
| Crush Helm | 5 (0) | — | — | — | — |
| Crush Weapon | 5 (0) | — | — | — | — |
| Crush Accessory | 5 (0) | — | — | — | — |
| Duskblade | 5 (0) | — | — | — | — |
| Shadowblade | 5 (0) | — | — | — | — |
| Unholy Darkness | 60 (40) | — | — | — | — |
| Heaven's Wrath | 5 (0) | — | — | — | — |
| Ashura | 5 (0) | — | — | — | — |
| Adamantine Blade | 5 (0) | — | — | — | — |
| Maelstrom | 5 (0) | — | — | — | — |
| Celestial Void | 5 (0) | — | — | — | — |
| Divinity | 5 (0) | — | — | — | — |
| Hell's Wrath | 5 (0) | — | — | — | — |
| Nether Ashura | 5 (0) | — | — | — | — |
| Nether Blade | 5 (0) | — | — | — | — |
| Nether Maelstrom | 5 (0) | — | — | — | — |
| Corporeal Void | 5 (0) | — | — | — | — |
| Impiety | 5 (0) | — | — | — | — |
| Braver | 5 (0) | — | — | — | 2 (3) |
| Cross Slash | 5 (0) | — | — | — | 3 (4) |
| Blade Burst | 5 (0) | — | — | — | 4 (5) |
| Ascension | 5 (0) | — | — | — | 5 (7) |
| Meteorain | 10 (0) | — | — | — | 6 (10) |
| Finishing Touch | 10 (0) | — | — | — | 4 (5) |
| Omnislash | 10 (0) | — | — | — | 7 (15) |
| Cherry Blossom | 10 (0) | — | — | — | 10 (20) |
| Choco Pellets | — | 3 (4) | — | — | — |
| Tail Sweep | — | 2 (1) | — | — | — |

</details>

### Ability JP costs (Jobs and items)
- **Regabond** (default) or **Vanilla**.
- Table: `AbilityData` (JPCost).
- 356 of 361 abilities are cheaper, typically 40% of vanilla (Cure 20 (50), Curaga 180 (450), Bahamut 640 (1,600)).
  5 cost more (JP Boost 1,000 (250)).

<details><summary>All JP costs: Regabond / vanilla</summary>

| Ability | Regabond JP | Vanilla JP |
|---|---|---|
| Cure | 20 | 50 |
| Cura | 80 | 180 |
| Curaga | 180 | 450 |
| Curaja | 320 | 800 |
| Raise | 80 | 200 |
| Arise | 240 | 600 |
| Reraise | 400 | 1000 |
| Regen | 140 | 350 |
| Protect | 30 | 70 |
| Protectja | 240 | 600 |
| Shell | 30 | 70 |
| Shellja | 240 | 600 |
| Wall | 160 | 400 |
| Esuna | 120 | 300 |
| Holy | 240 | 600 |
| Fire | 20 | 50 |
| Fira | 80 | 200 |
| Firaga | 200 | 500 |
| Firaja | 360 | 900 |
| Thunder | 20 | 50 |
| Thundara | 80 | 200 |
| Thundaga | 200 | 500 |
| Thundaja | 360 | 900 |
| Blizzard | 20 | 50 |
| Blizzara | 80 | 200 |
| Blizzaga | 200 | 500 |
| Blizzaja | 360 | 900 |
| Poison | 60 | 150 |
| Toad | 200 | 500 |
| Death | 240 | 600 |
| Flare | 400 | 1000 |
| Haste | 40 | 100 |
| Hasteja | 240 | 600 |
| Slow | 40 | 80 |
| Slowja | 240 | 600 |
| Stop | 140 | 350 |
| Immobilize | 40 | 100 |
| Float | 80 | 200 |
| Reflect | 120 | 300 |
| Quick | 360 | 900 |
| Gravity | 100 | 250 |
| Graviga | 220 | 550 |
| Meteor | 600 | 1500 |
| Umbra | 40 | 100 |
| Empowerment | 80 | 200 |
| Invigoration | 140 | 350 |
| Belief | 160 | 400 |
| Disbelief | 160 | 400 |
| Corruption | 120 | 300 |
| Quiescence | 70 | 170 |
| Fervor | 160 | 400 |
| Trepidation | 80 | 200 |
| Delirium | 160 | 400 |
| Harmony | 320 | 800 |
| Hesitation | 40 | 100 |
| Repose | 140 | 350 |
| Induration | 240 | 600 |
| Moogle | 50 | 110 |
| Shiva | 80 | 200 |
| Ramuh | 80 | 200 |
| Ifrit | 80 | 200 |
| Titan | 90 | 220 |
| Golem | 200 | 500 |
| Carbuncle | 140 | 350 |
| Bahamut | 640 | 1600 |
| Odin | 360 | 900 |
| Leviathan | 350 | 860 |
| Salamander | 350 | 860 |
| Sylph | 160 | 400 |
| Faerie | 160 | 400 |
| Lich | 240 | 600 |
| Cyclops | 400 | 1000 |
| Zodiark | 400 | 9999 |
| Ashura | 40 | 100 |
| Kotetsu | 80 | 200 |
| Bizen Osafune | 120 | 300 |
| Murasame | 160 | 400 |
| Ame-no-Murakumo | 200 | 500 |
| Kiyomori | 240 | 600 |
| Muramasa | 280 | 700 |
| Kiku-ichimonji | 320 | 800 |
| Masamune | 360 | 900 |
| Chirijiraden | 400 | 1000 |
| Seraph Song | 40 | 100 |
| Life's Anthem | 40 | 100 |
| Rousing Melody | 40 | 100 |
| Battle Chant | 40 | 100 |
| Magickal Refrain | 40 | 100 |
| Nameless Song | 40 | 100 |
| Finale | 40 | 100 |
| Witch Hunt | 40 | 100 |
| Mincing Minuet | 40 | 100 |
| Slow Dance | 40 | 100 |
| Polka | 40 | 100 |
| Heathen Frolic | 40 | 100 |
| Forbidden Dance | 40 | 100 |
| Last Waltz | 40 | 100 |
| Cyclone | 60 | 150 |
| Pummel | 120 | 300 |
| Aurablast | 120 | 300 |
| Shockwave | 240 | 600 |
| Doom Fist | 120 | 300 |
| Purification | 80 | 200 |
| Chakra | 140 | 350 |
| Revive | 200 | 500 |
| Steal Heart | 60 | 150 |
| Steal Helm | 140 | 350 |
| Steal Armor | 180 | 450 |
| Steal Shield | 140 | 350 |
| Steal Weapon | 240 | 600 |
| Steal Accessory | 200 | 500 |
| Steal EXP | 100 | 250 |
| Entice | 40 | 100 |
| Stall | 40 | 100 |
| Praise | 80 | 200 |
| Intimidate | 80 | 200 |
| Preach | 80 | 200 |
| Enlighten | 80 | 200 |
| Condemn | 200 | 500 |
| Defraud | 40 | 100 |
| Insult | 120 | 300 |
| Mimic Darlavon | 120 | 300 |
| Sinkhole | 60 | 150 |
| Torrent | 60 | 150 |
| Tanglevine | 60 | 150 |
| Contortion | 60 | 150 |
| Tremor | 60 | 150 |
| Wind Slash | 60 | 150 |
| Will-o'-the-Wisp | 60 | 150 |
| Quicksand | 60 | 150 |
| Sandstorm | 60 | 150 |
| Snowstorm | 60 | 150 |
| Wind Blast | 60 | 150 |
| Magma Surge | 60 | 150 |
| Rend Helm | 120 | 300 |
| Rend Armor | 160 | 400 |
| Rend Shield | 120 | 300 |
| Rend Weapon | 160 | 400 |
| Rend MP | 100 | 250 |
| Rend Speed | 100 | 250 |
| Rend Power | 100 | 250 |
| Rend Magick | 100 | 250 |
| Focus | 120 | 300 |
| Rush | 40 | 80 |
| Throw Stone | 40 | 90 |
| Salve | 60 | 150 |
| Tailwind | 80 | 200 |
| Steel | 80 | 200 |
| Chant | 80 | 0 |
| Shout | 200 | 500 |
| Ultima | 4000 | 9999 |
| Judgment Blade | 40 | 100 |
| Cleansing Strike | 160 | 400 |
| Northswain's Strike | 200 | 500 |
| Hallowed Bolt | 280 | 700 |
| Divine Ruination | 320 | 800 |
| Crush Armor | 80 | 200 |
| Crush Helm | 160 | 400 |
| Crush Weapon | 200 | 500 |
| Crush Accessory | 320 | 800 |
| Duskblade | 200 | 500 |
| Shadowblade | 40 | 100 |
| Unholy Darkness | 240 | 0 |
| Ashura | 80 | 200 |
| Adamantine Blade | 120 | 300 |
| Maelstrom | 160 | 400 |
| Celestial Void | 200 | 500 |
| Divinity | 240 | 600 |
| Nether Ashura | 80 | 200 |
| Nether Blade | 120 | 300 |
| Nether Maelstrom | 160 | 400 |
| Corporeal Void | 200 | 500 |
| Impiety | 240 | 600 |
| 184 | 200 | 500 |
| Leg Shot | 80 | 200 |
| Arm Shot | 120 | 300 |
| Seal Evil | 80 | 200 |
| Meltdown | 4000 | 9999 |
| Tornado | 4000 | 9999 |
| Quake | 4000 | 9999 |
| 219 | 120 | 300 |
| 220 | 400 | 1000 |
| Blind | 20 | 50 |
| Syphon | 40 | 100 |
| Drain | 80 | 180 |
| Faith | 80 | 200 |
| Doubt | 80 | 200 |
| Zombie | 60 | 150 |
| Silence | 40 | 90 |
| Berserk | 80 | 200 |
| Chicken | 200 | 500 |
| Confuse | 80 | 200 |
| Dispel | 120 | 300 |
| Disable | 20 | 50 |
| Sleep | 70 | 170 |
| Break | 120 | 300 |
| Dragon's Charm | 120 | 300 |
| Dragon's Gift | 120 | 300 |
| Dragon's Might | 160 | 400 |
| Dragon's Speed | 160 | 400 |
| Holy Breath | 360 | 900 |
| Vengeance | 240 | 600 |
| Braver | 60 | 150 |
| Cross Slash | 80 | 200 |
| Blade Burst | 100 | 250 |
| Ascension | 200 | 500 |
| Meteorain | 240 | 600 |
| Finishing Touch | 280 | 700 |
| Omnislash | 480 | 1200 |
| Cherry Blossom | 1000 | 2500 |
| Oily Touch | 40 | 0 |
| 357 | 480 | 1200 |
| 358 | 480 | 1200 |
| 360 | 100 | 250 |
| 361 | 180 | 450 |
| 362 | 220 | 550 |
| 363 | 180 | 450 |
| 364 | 300 | 750 |
| 365 | 240 | 600 |
| 366 | 140 | 350 |
| Potion | 20 | 30 |
| High Potion | 80 | 200 |
| X-Potion | 120 | 300 |
| Ether | 120 | 300 |
| High Ether | 160 | 400 |
| Elixir | 360 | 900 |
| Antidote | 30 | 70 |
| Eye Drops | 40 | 80 |
| Echo Herbs | 50 | 120 |
| Maiden's Kiss | 80 | 200 |
| Gold Needle | 100 | 250 |
| Holy Water | 160 | 400 |
| Remedy | 280 | 700 |
| Phoenix Down | 40 | 90 |
| Throw Shuriken | 20 | 50 |
| Throw Daggers | 40 | 100 |
| Throw Swords | 40 | 100 |
| Throw Flails | 40 | 100 |
| Throw Katana | 40 | 100 |
| Throw Ninja Blades | 40 | 100 |
| Throw Axes | 50 | 120 |
| Throw Polearms | 40 | 100 |
| Throw Poles | 40 | 100 |
| Throw Knight's Swords | 40 | 100 |
| Throw Books | 40 | 100 |
| Throw Bombs | 30 | 70 |
| Horizontal Jump +1 | 60 | 150 |
| Horizontal Jump +2 | 140 | 350 |
| Horizontal Jump +3 | 220 | 550 |
| Horizontal Jump +4 | 320 | 800 |
| Horizontal Jump +7 | 440 | 1100 |
| Vertical Jump ±2 | 40 | 100 |
| Vertical Jump ±3 | 100 | 250 |
| Vertical Jump ±4 | 160 | 400 |
| Vertical Jump ±5 | 220 | 550 |
| Vertical Jump ±6 | 280 | 700 |
| Vertical Jump ±7 | 400 | 1000 |
| Vertical Jump ±8 | 600 | 1500 |
| Aim +1 | 40 | 100 |
| Aim +2 | 60 | 150 |
| Aim +3 | 80 | 200 |
| Aim +4 | 100 | 250 |
| Aim +5 | 120 | 300 |
| Aim +7 | 160 | 400 |
| Aim +10 | 280 | 700 |
| Aim +20 | 480 | 1200 |
| Target CT | 100 | 250 |
| Target Level | 140 | 350 |
| Target EXP | 80 | 200 |
| Target Elevation | 100 | 250 |
| Prime | 120 | 300 |
| Multiple of 5 | 80 | 200 |
| Multiple of 4 | 160 | 400 |
| Multiple of 3 | 240 | 600 |
| Strength Surge | 240 | 600 |
| Magick Surge | 200 | 500 |
| Speed Surge | 360 | 900 |
| Vanish | 400 | 1000 |
| Vigilance | 80 | 200 |
| Dragonheart | 240 | 600 |
| Regenerate | 160 | 400 |
| Bravery Surge | 280 | 700 |
| Faith Surge | 280 | 700 |
| Critical: Recover HP | 200 | 500 |
| Critical: Recover MP | 160 | 400 |
| Critical: Quick | 320 | 800 |
| Bonecrusher | 80 | 200 |
| Magick Counter | 320 | 800 |
| Counter Tackle | 80 | 180 |
| Nature's Wrath | 120 | 300 |
| Absorb MP | 100 | 250 |
| Gil Snapper | 80 | 200 |
| MARKED FOR DELETION - REPORT IF DISPLAYED Reflect | 80 | 200 |
| Auto-Potion | 160 | 400 |
| Counter | 120 | 300 |
| 443 | 80 | 200 |
| Cup of Life | 80 | 200 |
| Mana Shield | 160 | 400 |
| Soulbind | 120 | 300 |
| Parry | 80 | 200 |
| Earplugs | 120 | 300 |
| Reflexes | 160 | 400 |
| Sticky Fingers | 80 | 200 |
| Shirahadori | 280 | 700 |
| Archer's Bane | 180 | 450 |
| First Strike | 520 | 1300 |
| Equip Heavy Armor | 200 | 500 |
| Equip Shields | 100 | 250 |
| Equip Swords | 160 | 400 |
| Equip Katana | 160 | 400 |
| Equip Crossbows | 140 | 350 |
| Equip Polearms | 160 | 400 |
| Equip Axes | 70 | 170 |
| Equip Guns | 320 | 800 |
| Halve MP | 400 | 1000 |
| JP Boost | 1000 | 250 |
| EXP Boost | 140 | 350 |
| Attack Boost | 160 | 400 |
| Defense Boost | 160 | 400 |
| Magick Boost | 160 | 400 |
| Magick Defense Boost | 160 | 400 |
| Concentration | 160 | 400 |
| Tame | 200 | 500 |
| Poach | 80 | 200 |
| Brawler | 80 | 200 |
| Beast Tongue | 40 | 100 |
| Throw Items | 140 | 350 |
| Safeguard | 100 | 250 |
| Doublehand | 360 | 900 |
| Dual Wield | 400 | 1000 |
| Beastmaster | 80 | 200 |
| Evasive Stance | 20 | 50 |
| Swiftspell | 400 | 1000 |
| A483 | 1200 | 3000 |
| 484 | 800 | 2000 |
| 485 | 160 | 400 |
| Movement +1 | 80 | 200 |
| Movement +2 | 230 | 560 |
| Movement +3 | 400 | 1000 |
| Jump +1 | 80 | 200 |
| Jump +2 | 200 | 500 |
| Jump +3 | 400 | 1000 |
| Ignore Elevation | 280 | 700 |
| Lifefont | 120 | 300 |
| Manafont | 140 | 350 |
| Accrue EXP | 160 | 400 |
| Accrue JP | 800 | 400 |
| Cannot Enter Water | 80 | 200 |
| Teleport | 260 | 650 |
| Ignore Weather | 80 | 200 |
| Ignore Terrain | 90 | 220 |
| Waterwalking | 170 | 420 |
| Swim | 120 | 300 |
| Lavawalking | 60 | 150 |
| Waterbreathing | 80 | 200 |
| Levitate | 220 | 540 |
| Fly | 2000 | 5000 |
| A508 | 320 | 800 |
| Treasure Hunter | 40 | 100 |
| 510 | 80 | 200 |
| 511 | 80 | 200 | costs (Jobs and items)

</details>

### Generic job innate abilities (Jobs and items)
- **On** (default) or **Off** (vanilla: none).
- Table: `JobData` rows 74-93.

| Job | Innate with On |
|---|---|
| Squire | Reequip |
| Chemist | Throw Items, Poach |
| Knight | Parry |
| Archer | Concentration |
| Monk | Brawler |
| White Mage | Magick Defense Boost |
| Black Mage | Magick Boost |
| Time Mage | Swiftspell |
| Summoner | Halve MP |
| Thief | Attack Boost, Safeguard |
| Orator | Beast Tongue, Tame |
| Mystic | Beastmaster |
| Geomancer | Ignore Terrain |
| Dragoon | Ignore Elevation |
| Samurai | Doublehand |
| Ninja | Dual Wield |
| Arithmetician | JP Boost |
| Bard | Magick Defense Boost |
| Dancer | Defense Boost |

### Squire Reequip (Jobs and items)
- **On** (default): Squire, plus Ramza's Squire/Gallant Knight jobs and Delita's and Argath's Squire jobs (`JobData`
  rows 1, 2, 3, 4, 7 and 74), have Reequip built in.
- **Off**: no built-in ability (vanilla).

### Mythril magic bonus (Jobs and items)
- **On** (default): Mythril Sword, Mythril Gun, Mythril Bow and Mythril Vest give **+1 MA**. This is the early
  Mage Knight path.
- **Off**: no bonus (vanilla; no Mythril item has a bonus there).
- Table: `ItemData` (EquipBonusId of items 22, 72, 88, 190).

### WotL legendary items in shops (Jobs and items, experimental)
- **Never** (default): WotL Restoration's 40 items stay out of shops, as WotL ships them.
- **LateGame**: sold from Chapter 4 (`Chapter4_Start`).
- **Always**: sold from the first shop stage that sells that kind of item (the last column).
- File: `WotLItemData.xml`. WotL Restoration reads this patch file from other mods; without WotL Restoration it does
  nothing.
- **Untested:** the console prints a yellow reminder while this is on. Check in-game whether a shop lists one of these
  items. If none appear, the game can't sell items above id 260; set this back to Never.

**Prices: PROPOSED, not decided.**
- The rule: 1.5× the most expensive item of the same kind that shops sell with Regabond; Onion gear 2×.
- Rounded to the nearest 500, and capped at 65,000 (the price field's limit is 65,535).
- Knight swords, fell swords and perfume aren't sold in shops, so they use swords (Runeblade) and rings (Angel Ring).
- WotL's own prices are shown for comparison; most are a placeholder of 10.

<details><summary>All 40 proposed prices</summary>

| Item | Kind | Priced from | Factor | Proposed price | WotL's price | "Always" from |
|---|---|---|---|---|---|---|
| Moonblade | Sword | Runeblade 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Onion Sword | Sword | Runeblade 20,000 | ×2 | **40,000** | 10 | Chapter1_Start |
| Ras Algethi | Gun | Mythril Gun 15,000 | ×1.5 | **22,500** | 28,000 | Chapter2_MeetDraclau |
| Fomalhaut | Gun | Mythril Gun 15,000 | ×1.5 | **22,500** | 10 | Chapter2_MeetDraclau |
| Francisca | Axe | Slasher 12,000 | ×1.5 | **18,000** | 10 | Chapter1_KillMiluda |
| Golden Axe | Axe | Slasher 12,000 | ×1.5 | **18,000** | 50,000 | Chapter1_KillMiluda |
| Orochi | NinjaBlade | Spellbinder 16,000 | ×1.5 | **24,000** | 10 | Chapter3_Start |
| Moonsilk Blade | NinjaBlade | Spellbinder 16,000 | ×1.5 | **24,000** | 10 | Chapter3_Start |
| Nirvana | Staff | Golden Staff 7,000 | ×1.5 | **10,500** | 10 | Chapter1_Start |
| Dreamwaker | Staff | Golden Staff 7,000 | ×1.5 | **10,500** | 10 | Chapter1_Start |
| Stardust Rod | Rod | Wizard's Rod 8,000 | ×1.5 | **12,000** | 10 | Chapter1_Start |
| Crown Scepter | Rod | Wizard's Rod 8,000 | ×1.5 | **12,000** | 10 | Chapter1_Start |
| Vesper | Flail | Morning Star 9,000 | ×1.5 | **13,500** | 10 | Chapter2_SaveAgrias |
| Sagittarius Bow | Bow | Artemis Bow 22,000 | ×1.5 | **33,000** | 10 | Chapter1_SaveElmdor |
| Durandal | KnightSword | Runeblade 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Gae Bolg | Polearm | Obelisk 10,000 | ×1.5 | **15,000** | 10 | Chapter2_Start |
| Gungnir | Polearm | Obelisk 10,000 | ×1.5 | **15,000** | 10 | Chapter2_Start |
| Chaosbringer | FellSword | Runeblade 20,000 | ×1.5 | **30,000** | 15,000 | Chapter1_Start |
| Deathbringer | FellSword | Runeblade 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Arondight | FellSword | Runeblade 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Balmung | FellSword | Runeblade 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Valhalla | FellSword | Runeblade 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Onion Shield | Shield | Genji Shield 60,000 | ×2 | **65,000** (capped) | 10 | Chapter1_Start |
| Reverie Shield | Shield | Genji Shield 60,000 | ×1.5 | **65,000** (capped) | 60,000 | Chapter1_Start |
| Vanguard Helm | Helmet | Genji Helm 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Onion Helm | Helmet | Genji Helm 20,000 | ×2 | **40,000** | 10 | Chapter1_Start |
| Acacia Hat | Hat | Thief's Cap 12,000 | ×1.5 | **18,000** | 10 | Chapter1_Start |
| Brass Coronet | Hat | Thief's Cap 12,000 | ×1.5 | **18,000** | 10 | Chapter1_Start |
| Grand Armor | Armor | Genji Armor 40,000 | ×1.5 | **60,000** | 10 | Chapter1_Start |
| Onion Armor | Armor | Genji Armor 40,000 | ×2 | **65,000** (capped) | 10 | Chapter1_Start |
| Minerva Bustier | Clothing | Black Garb 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Mirage Vest | Clothing | Black Garb 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Brave Suit | Clothing | Black Garb 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Sage's Robe | Robe | Luminous Robe 30,000 | ×1.5 | **45,000** | 10 | Chapter1_SaveElmdor |
| Gaius Caligae | Shoes | Red Shoes 10,000 | ×1.5 | **15,000** | 10 | Chapter1_EnterIgros |
| Brigand's Gloves | Armguard | Genji Gloves 60,000 | ×1.5 | **65,000** (capped) | 30,000 | Chapter2_SaveOvelia |
| Onion Gloves | Armguard | Genji Gloves 60,000 | ×2 | **65,000** (capped) | 10 | Chapter2_SaveOvelia |
| Empyreal Armband | Armlet | Japa Mala 15,000 | ×1.5 | **22,500** | 10 | Chapter2_MeetDraclau |
| Tynar Rouge | Perfume | Angel Ring 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |
| Sage's Ring | Ring | Angel Ring 20,000 | ×1.5 | **30,000** | 10 | Chapter1_Start |

</details>

### Evasive Stance / Aim +20 JP cost (Compatibility)

| Setting | Evasive Stance | Aim +20 |
|---|---|---|
| Regabond (default) | 20 JP | 480 JP |
| Vanilla | 50 JP | 1,200 JP |

- **OtherMods**: Regabond leaves both costs alone, so the game decides, or a mod that replaces those abilities does
  (Overwatch sets Aim +20's replacement to 900). This also silences the loader's conflict warnings.
- Table: `AbilityData` (rows 413, 479).

### Ability, item and command text (Compatibility)
- **Regabond** (default): English names and descriptions match this mod, with a Scaling/Hit line on every weapon and
  action ability (2.4.6; RegabondPlusScaling is now the same and goes in the final options pass).
- **Vanilla**: Regabond's text files are left out, so the game's (or WotL Restoration's) text shows. Descriptions may
  then not match the numbers.
- **Battle code changes** (2.4.6, on by default): one switch for every change Regabond makes in the game's code
  instead of a table. It's there for troubleshooting, not for picking pieces (Regabond: individual changes don't need
  toggles; they're balanced as a set). Details are in research/damage_code.md.
  - Guns deal WP × (3 + level/5): Romandan Pistol 5, Mythril Gun 6, Stoneshooter 7, about 6 hits at every level.
  - Axes roll 75–100% of PA, flails 50–100%.
  - Axes cast Ashura and flails cast Rush on **50%** of hits (vanilla 19%; Regabond, 2026-12-21). WP retuned for that,
    about 6 hits counting half a proc per swing: axes 3/6/8 (no PA bonus since 2.4.6), flails 7/9/10, Scorpion Tail 10. Scorpion Tail poisons on 50% of hits instead of casting Rush (Regabond).
  - Item evasion: ItemEvasion.txt (mod folder) can give any item physical/magical evasion (armor and helms have no
    evasion field in the tables). All 0 for now; research/evasion_code.md.
  - Fallen units: gear back to the inventory. Crystals are vanilla (3 turns, every rolled ability offered); abilities
    of the crystal the picker already knows become JP in that job (cost x the crystal's learn chance). 2.9.19.
  - Geomancy status chance = min(80%, X + 5 × PA).
    - X = 40 for Sinkhole, Torrent, Tremor, Wind Slash, Will-o'-the-Wisp, Sandstorm, Snowstorm and Wind Blast:
      60/65/70% at PA 4/5/6 (a Geomancer at level 10/25/45).
    - X = 12 for Tanglevine (Stop), Contortion (Stone), Quicksand (Doom) and Magma Surge (KO): 32/37/42%.
    - Vanilla: 19% for all.
  - Talk skills: Insult and Condemn hit (Brave / 5 + X)%, Entice ((100 − Brave) / 5 + X)%, using the caster's Brave.
    Vanilla: MA + X. X is now Insult 33 (was 40), Condemn 23 (30), Entice 20.
  - The target's Brave (Regabond): ×80% at Brave 70, ×60% and ×100% at Brave 0 and 100, linear on each side of 70.
    - Berserk, Doom and Confuse rise with Brave: reckless units walk into them.
    - Charm, Traitor and Sleep fall with Brave: brave units shrug them off.
    - Abilities mixing the two groups (Nightmare, Toot) are unchanged. Geomancy procs are exempt (Regabond).

      | Brave | Charm/Traitor/Sleep | Berserk/Doom/Confuse |
      |---|---|---|
      | 0 | ×100% | ×60% |
      | 10 | ×98% | ×62% |
      | 30 | ×92% | ×68% |
      | 50 | ×86% | ×74% |
      | 70 | ×80% | ×80% |
      | 80 | ×74% | ×86% |
      | 90 | ×67% | ×93% |
      | 97 | ×62% | ×98% |
      | 100 | ×60% | ×100% |
    - Capped at 100%.
    - Applies to every single-status ability of those kinds (Fervor, Steal Heart, Entice, Insult, Charm, Berserk, ...;
      Delirium, Repose, Confuse, Sleep, Doom, Condemn, Doom Fist, Tremor, ...) and to their procs. Mixed-status
      abilities are unchanged.
  - Off: the game's rules, with the 2.4.5 WP (the table changes below stay) (guns 5/5/12, axes 8/9/12, flails 8/10/14).
  - Needs Reloaded's hooks and sigscan libraries (listed as dependencies).
  - With Combat pacing = Vanilla, guns get vanilla WP (6/8/16) under the level formula, so they're strong.
- **RegabondPlusScaling** (2.4.6, test): Regabond's text, plus a line on every weapon (items 1–127) and every ability
  with a stat-based formula. The line names the stats that matter, not the formula:
  - weapons: "Scaling: PA and Speed  On hit: 19% Blind  Range: 4", "Scaling: weapon only (no stats)" for guns;
  - abilities: "Scaling: MA and Faith", "Hit: Speed".
  - Regabond's call: formulas with numbers were too long for the help box.
  - The stats come from FFTPatcher's formula names (the Mod Studio's `FormulaNames.txt`). Generated by
    `tools/gen_formula_text.py`.
- Job descriptions add a short "Innate: …" sentence to each generic job, and correct the element sentence for the
  Geomancer and the monster families Regabond changed. They follow the Generic innates and Monster toughness settings.
- Files: `ability.en`, `item.en`, `jobcommand.en`, `job.en`.

### Weather (Encounters, on by default since 2027-01-01)
- **On:** each random battle rolls its weather from the battleground's row in `Weather.txt` (in the mod folder).
  - Rain: looks only. Storm: Lightning +25%, Fire -25%, marsh/swamp tiles cost more to cross (the game's own rules).
  - Snow: Ice +25%, Fire -25%. On every green battleground (all but Mount Bervenia and the two deserts) the ground turns
    snow-covered too (a snowy copy of the map's ground texture, made by tools/snow_textures.py from the game's own).
  - Fog: physical attacks from 3+ tiles away (bows, guns, throws) miss 20% more often (+20 in the evasion slot that
    counts from every side); melee and spells are unaffected; grey light. (Until 2027-01-01 fog cut ranged reach by 1.)
  - Firestorm: Fire +25%, Ice -25%, embers and orange light. Only Mount Bervenia (weight 25) and the deserts Zeklaus
    and Beddha (weight 5).
  - By area only, the same odds in every chapter, plus seasons: the season flips every in-game month. Odd months
    (January, March, ...) are winter: a battleground's rain chance becomes snow. Even months are summer: its snow
    chance becomes rain. Storm, fog and firestorm don't change. The objective line starts with "Winter." or "Summer.".
  - The same weather (other than clear) never comes 3 times in a row on one battleground.
  - The enemy AI counts the weather: its trial runs use the same damage and reach rules, so it prefers Fire in a
    firestorm and sees the fog miss chance in its trials.
  - The objective line (opening banner, pause menu) adds the weather and its effect, e.g. "Fog: attacks from 3+ tiles miss 20% more."
  - Story battles: set weather at Riovanes Castle Roof (storm), Golgollada Gallows (fog), Fort Besselat (storm), Lake
    Poescas (fog) and Finnath Creek (rain). In winter months any other outdoor story battle has a 1-in-4 chance of snow
    (with snowy ground on the battleground maps); otherwise it keeps the game's own weather.
  - Enemies are affected the same way.
- **Off:** the game's own weather. Also off when Battle code changes is Off.

### Brave/Faith stacks (Battle pacing, on by default since 2027-01-01)
- **On:** Brave and Faith shift during a battle by 3 per event, each event at most once per unit per turn; nothing is kept
  after the battle (the game's own after-battle carry-over then moves nothing).
  - Valor +3 Brave: hitting a foe from the front or side, surviving a critical, landing a KO.
  - Shaken -3 Brave: hit from behind, an ally KO'd nearby, ending a turn with no foe within 5 tiles (not on its first turn).
  - Devotion +3 Faith: casting a spell, healed or buffed by a spell, ending a turn next to an ally.
  - Doubt -3 Faith: a spell on it or by it missing, its spell nullified or absorbed, losing buffs, ending a turn with no
    ally near and a foe within 3 tiles.
  - At the end of each of its turns a unit drifts 2 back toward its own value. Each KO it lands locks +3 Brave for the
    battle (up to 4 locks), which moves the drift target. Events move a stat at most 12 from the drift target; Brave never
    goes below 10 from them.
  - Gear: helmets +3 Brave, hats and robes +3 Faith while worn; Bracers +1 Brave, Japa Mala +1 Faith, Cursed Ring -1 Faith
    at the end of each of the unit's turns, up to 6 for the battle. Gear moves the drift target too.
  - Applies to enemies too.
- **Off:** the game's own Brave and Faith. Tests\nobravestacks.txt also turns it off.

### Prestige jobs (Jobs and items, on by default since 2027-01-01)
- **On:** generic units can take 5 prestige jobs. Each is listed on page two of the job screen (after the hidden jobs)
  once both job levels are met:

  | Prestige job | Needs | Shares the level and JP of | Gear of |
  |---|---|---|---|
  | Holy Knight | Knight 6 + White Mage 6 | Knight | Agrias |
  | Divine Knight | Monk 6 + Knight 6 | Monk | Meliadoul |
  | Machinist | Archer 6 + Chemist 6 | Archer | Mustadio |
  | Sacred Blade | Black Mage 5 + Thief 4 | Thief | Valmafra |
  | Seer | Arithmetician 4 + Mystic 4 | Arithmetician | Arithmetician |

  Each learns abilities of its own (in skillset positions its base job leaves empty). The unit shows its own figure where
  the prestige sprite is installed, else its base job's.
- **Off:** the game's jobs only. Tests\noprestigelist.txt hides the jobs from the list; noprestige.txt, noprestigelooks.txt
  turn off the data and the figures.

### Enemy levels (Encounters, 2.4.5, experimental)
- **Story enemy level**: Vanilla (default) / Plus2 / Plus4 / Plus6. Every enemy unit in story, side and WotL battles
  (encounters 253 and up) gains N levels.
  - Fixed levels +N, max 99; for example, Lenalian Plateau 5–8 → 9–12 at Plus4.
  - Party-relative levels become party + N.
- **Random battle enemy level**: Vanilla (party level) / Plus2 / Plus4 / Plus6 (party + N), for encounters 1–252,
  including Deep Dungeon floors.
- **Boss level bonus**: Plus0 (default) / Plus3 / Plus6, extra levels for named enemies.
- Guests and your own units never change; gear and abilities are untouched.
- Files: `fftpack/battle_entd1-4_ent.bin` and `event_btlevt_bin_entrydata_add_ent.bin`, written at start-up from the
  vanilla copies in `Options/Encounters/Vanilla`. At Vanilla they're removed.
- Fixed-level story enemies get +N on their fixed level, so they still don't track the party. Only the
  party-relative ones follow your level.
- **Conflicts:**
  - When any of these options is on, Regabond writes the five encounter files whole, from vanilla copies. That
    **overrides other mods' encounter changes** (Ivalice ReMixed and Antidote replace these files).
  - WotL Restoration 3.1.0 doesn't ship them, so it isn't affected.
  - Regenerating from whatever other mods load would need the DLL to read their files in load order. Possible later,
    but not built.
- Not yet tested in game. Details: `research/encounters.md`.

## 2027-01-02 batch: always on, no option yet

These are on for everyone until the final options pass; each has a test switch in
[Tests/README.txt](FFT.Regabonds.Rebalance/Tests/README.txt) and is described in the Patch Notes (Other, 2027-01-02 section).

- Armor HP and MP as a percent of the unit's own (heavy armor on a knight frame). Known gap for the options pass: the
  vanilla-pacing choices still treat the armor HP bytes as percents.
- Job magick evasion, P4 Concentration / Archer's Bane, Dark Knight low Faith.
- P9 job unlocks +1 level, P10 recruit jobs by level, P16 Ramza Move 3, P17 Mettle Equip Axes.
- P15 starting gil 2,500 and victory gil x50%; P6/P7 potions.
- P5 story-choice rewards and the Mandalia enemy list; the monster review (MR1-MR14).
- Candidates for a toggle in the final pass: victory gil (x50% / x100%) and armor HP (percent / flat).

## Already the case, so no option

- **Equalized genders**: Regabond already gives men and women the same base stats.
  - Regabond: HP 30, MP 16, PA 4, MA 3 for everyone.
  - Vanilla male: HP 30, MP 14, PA 5, MA 4.
  - Vanilla female: HP 28, MP 15, PA 4, MA 5.
- **Stat variance**: Regabond already removes it. The table's HP value is an exclusive upper bound, and Regabond sets
  it to 1, so units get +0 random HP; vanilla's 2 gives +0 or +1.

## Starting stats: measured, not an option (yet)

Regabond's base stats (30 HP / 4 PA / 3 MA) compared with the 25 / 3 / 3 from the old patch notes, and with vanilla male
(30 / 5 / 4). Growth is proportional, so a lower start stays lower forever; the gap never closes.

| Unit | Stat | Regabond 30/4/3 (Lv1 / 20 / 45) | Patch notes 25/3/3 (Lv1 / 20 / 45) | Vanilla male 30/5/4 (Lv1 / 20 / 45) |
|---|---|---|---|---|
| Knight | HP | 33 / 85 / 154 | 27 / 71 / 128 | 36 / 98 / 179 |
| Knight | PA | 4 / 6 / 8 | 3 / 4 / 6 | 6 / 8 / 12 |
| Black Mage | HP | 24 / 62 / 112 | 20 / 51 / 93 | 22 / 55 / 98 |
| Black Mage | MA | 3 / 5 / 6 | 3 / 5 / 6 | 6 / 8 / 11 |

So 25/3/3 means **17% less HP and about 25% less physical damage for the whole game**, with the same magic. That is a
real difference, but it changes the physical-vs-magic balance, so it is not offered until you
decide you want it.

Vanilla numbers here use vanilla job multipliers; the other two columns use Regabond's.

## Planned (approved, not built yet)

| Option | Needs | Rough shape |
|---|---|---|
| Difficulty preset | story scaling | Normal / Hard: enemy level offset + gear/skill tier |
| Enemy level | story scaling (code) | vanilla / party level + N (0–10) |
| Boss level bonus | story scaling (code) | +0 to +15 |
| Enemy skills and gear | encounter work | vanilla / random level-appropriate / hand-built elites |
| Random encounter variety | encounter work | vanilla / wider job pool |
| Item tiers | item-tier pass | Regabond Early / Normal / Legendary pricing / vanilla shop timing |
| Recruit starting JP and level | code | vanilla / scaled by chapter |
| Crystal reward | code | vanilla / bulk JP to the job pool |
| Fallen units | code | permadeath / revive after battle / leave a bonus to the next recruit |
| XP / JP rate | code, or recommend XP Multiplier | ×0.5 – ×2 |

## Not offered (decided)

- Knight innate swap: Knight keeps Parry.
- Katana buff toggle: Katana Reforged only adds rebuying broken katanas.
- Monk PA toggle.
