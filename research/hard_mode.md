# Hard mode (Tactician): research and proposal (2026-12-31, nothing built)

Regabond: Hard should keep roughly the same stats but have more units, or better units, placed in chosen fights.
Sources: skeewirt/fft-tic-reference (CC BY 4.0); the stock tables read through Mod Studio's fft_data.sqlite.

## 1. How the mod can tell the difficulty at battle load
- **Where the play mode lives:** byte +196 of the config record (g_ConfigData, a pointer at image+0xC69690).
  - It's the key of the DifficultyLevel table (NXD 111).
  - Battle_ScaleByDifficulty, the play-mode growth bonuses (sub_1401EA910) and the save summary (+283) all read it.
- **Values:** 0 = Knight (normal), 1 = Squire, 2 = Tactician.
  - Row 1 = Squire was seen live (skeewirt).
  - 0 and 2 follow from the row values below: 100/100 is the neutral row.
- **Where we'd read it:** our battle-load call (PartyScale.BattleLoad, inside Battle_PlaceEntryUnits) already runs once
  per battle with the 16 entries in hand. It can read that byte for free. No new hook is needed.

## 2. What Tactician does today
**Damage scaling** (DifficultyLevel rows, applied to every resolved action's HP and MP damage, capped at 999).
- **What our mod ships:** the Configure Mod option "Difficulty levels" (default Regabond, set to Regabond in Regabond's
  Config.json) replaces difficultylevel.nxd. The installed file was decoded and matches:

| Mode | Damage to enemies | Damage to party | Command 21 to enemies | Command 21 to party |
|---|---|---|---|---|
| 0 Knight | 100% | 100% | 100% | 100% |
| 1 Squire (ours) | 110% | 70% | 110% | 70% |
| 2 Tactician (ours) | **90%** | **110%** | **80%** | **100%** |
| 1 Squire (vanilla) | 110% | 50% | 110% | 50% |
| 2 Tactician (vanilla) | 70% | 120% | 35% | 120% |

**Story unit growth by mode** (OverrideEntryData, arrays indexed by play mode):
- **Speed multiplier:** 74 story units have a different value per mode.
  - Tactician-only bonuses on 56 of them: +20 on 27, +30 on 14, +10 on 13, +40 on 2.
  - From battle 402 on (Ch3 and Ch4: bosses, lieutenants and most named enemies).
  - A few are slower outside Tactician instead (−10 on 4, −30 in Squire on 3).
- **HP multiplier:** 9 units differ, all easier in Squire (−20 / −30), at 420 and 432.
- **HP growth constant:** 44 units have one, the same in every mode.

**Summary:** with our table, Tactician today means you deal 10% less damage and take 10% more (vanilla: 30% and 20%).
Many Ch3–4 story enemies also get up to +40% Speed (the Speed bonuses aren't changed by our mod). There are no extra
units and no different jobs or gear.

## 3. Recommendation: Hard = same numbers, better fights
**A. Take the stat scaling out (or nearly out) on Tactician.**
- **A1 (recommended): damage 100% / 100% on Tactician**, like Knight. It's a data change: a new Regabond
  difficultylevel.nxd row 2 (Options/Difficulty). Command 21 becomes 100 / 100 too.
- **A2: keep what we ship now, 90% / 110% (80 / 100 for command 21).** It keeps a small edge if Regabond wants Tactician
  to still feel harsher on every hit.
- **Speed bonuses: drop them.** Zero the Tactician-only Speed multiplier bonuses (the 56 units), so story enemies
  have the same Speed in every mode.
  - **How:** the growth-bonus routine (sub_1401EA910) adds element [mode] of each array. We'd read index 0's value
    instead when the mode is 2.
- Squire keeps its own values (easier stays easier).

**B. Hard-only extra or upgraded units, per battle.** These are applied by the battle-load call to the 16 entries in
memory before any unit is built, only when the mode is 2. Nothing changes on disk.
- **Extra units:**
  - fill an empty entry slot with a copy of one of the battle's own generics (same look, so no look cost);
  - or switch an entry that's already there but parked to placed.
  - Limit: party (5) + enemies ≤ 16 drawn, so at most 11 enemies on the field.
- **Upgraded units:** one generic moves up a tier inside the same look budget:
  - its job (Archer → Ninja in Ch3 and later), or
  - its gear (a shop-tier piece one step ahead), or
  - a stronger loadout (Swiftspell, First Strike, Doublehand).
- **Reinforcements** (optional, later): 1–3 parked entries brought on at a trigger (round N, or half the enemies
  down) with the game's own reveal call. It needs one live test first (research/encounters_n6.md notes).
- **Random battles on Hard:**
  - one "randomly present" entry becomes always present (+1 unit);
  - one unit gets an upgraded loadout;
  - squads still redraw by chapter.
- **Caps:** the 16 / 11 unit caps and the look budget always apply. With E14 confirmed, random battles have up to 9
  looks.

**C. Per-battle Hard picks.** Once A and B are agreed, I'd add a "Hard" column to research/battle_audit.md: 1–2 extra or
upgraded units per story battle, in the same team style as the loadouts. Examples:
- Zeirchele: a 6th Knight with Arts of War.
- Golgollada: a second Time Mage casting Haste.
- Riovanes Gate: a Ninja on the wall.
- Vaults 4th: a second Performer.

## 4. Build plan (after Regabond picks)
1. Read play-mode byte +196 in BattleLoad (log it).
2. A1: edit row 2 of Options/Difficulty/Regabond difficultylevel.nxd and the shipped copy (A2: no change). Zero the Tactician-only Speed bonuses (code at
   sub_1401EA910, using index 0 when the mode is 2).
3. B: a HardEdits table (battle, slot, field, value), applied to the entries in memory when the mode is 2, plus the
   random-battle +1 unit.
4. Tests\nohard.txt turns all of it off. No per-frame work.

## Built 2026-12-31 (Regabond picked "100/100, drop Speed bonus"; untested)
- **Damage:** row 2 (Tactician) of our difficultylevel.nxd is now 100/100/100/100, in the shipped copy and in
  Options/Difficulty/Regabond. The Vanilla option keeps vanilla's 70/120/35/120. The Configure Mod description and
  OPTIONS.md now say 100/100 and list the Hard unit changes (fixed 2026-12-31, Regabond's call).
- **Speed and HP growth bonuses:** HardMode.cs patches sub_1401EA910 (0x1EA93B), so play mode 2 reads element 0 (as
  Knight). The Tactician-only Speed bonuses are gone. Squire keeps its element.
- **Units:** HardMode.Apply runs from the battle-load call, after the squad redraw, on Tactician only.
  - Random battles: +1 unit and one upgraded loadout (research/battle_audit.md, "Hard picks").
  - Story picks: the StoryEdits table, empty until Regabond approves.
- **Switch:** Tests\nohard.txt turns the units and the Speed fix off. The damage table is data, so it follows the
  Difficulty option.
