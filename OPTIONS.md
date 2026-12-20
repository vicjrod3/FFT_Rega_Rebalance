# Configure Mod options

Open Reloaded-II, select **FFT RegaBalance**, click **Configure Mod**. Saving writes the matching files into the
mod's folder; the game picks them up at its next start (the console shows `[Regabond] <version> OK - …`).
The defaults are the mod as designed, and they leave the shipped files untouched (byte for byte).

Unless a line says otherwise, **every option applies to enemies as well as your party**.

"Vanilla" below means the game's own value (with WotL Restoration's changes, where it makes any).

## Options in 2.4.1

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

### HP scale (Battle pacing)
- **Times1_0** (default), **Times1_3**, **Times1_5** or **Times2_0**.
- Table: `SpawnData`, the HP field of rows 0–3.
- It multiplies the starting HP every unit is created with. HP growth is proportional, so HP at every level scales
  by the same factor, for every job.

| Setting | Human base HP | Monster base HP | Lv20 Knight | Lv45 Knight | Lv20 Black Mage | Lv45 Monk |
|---|---|---|---|---|---|---|
| Times1_0 | 30 | 35 | 85 | 154 | 62 | 175 |
| Times1_3 | 39 | 46 | 110 | 200 | 80 | 227 |
| Times1_5 | 45 | 53 | 127 | 231 | 93 | 262 |
| Times2_0 | 60 | 70 | 170 | 308 | 124 | 350 |

**Caveat:** enemies are created fresh for every battle, so they scale at once. Units already in your party keep the HP
they were created with, as do units you recruited earlier. Set this before starting a new game, or treat it as an
"enemies are tougher" setting mid-game.

(Scaling the jobs' HP multipliers instead would not work. That field tops out at 255, and several monsters are
already at 170–190.)

### Spell power (Magic)
- **Times1_3** (default) or **Times1_0**.
- Table: `overrideabilityactiondata`.
- Only spell power changes. Regabond's MP costs, ranges and charge times are the same in both.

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

### Squire Reequip (Jobs and items)
- **On** (default): Squire, plus Ramza's Squire/Gallant Knight jobs and Delita's and Argath's Squire jobs (`JobData`
  rows 1, 2, 3, 4, 7 and 74), have Reequip built in.
- **Off**: no built-in ability (vanilla).

### Mythril magic bonus (Jobs and items)
- **On** (default): Mythril Sword, Mythril Gun, Mythril Bow and Mythril Vest give **+1 MA**. This is the early
  Mage Knight path.
- **Off**: no bonus (vanilla; no Mythril item has a bonus there).
- Table: `ItemData` (EquipBonusId of items 22, 72, 88, 190).

### Evasive Stance / Aim +20 JP cost (Compatibility)

| Setting | Evasive Stance | Aim +20 |
|---|---|---|
| Regabond (default) | 20 JP | 480 JP |
| Vanilla | 50 JP | 1,200 JP |

- **OtherMods**: Regabond leaves both costs alone, so the game decides, or a mod that replaces those abilities does
  (Overwatch sets Aim +20's replacement to 900). This also silences the loader's conflict warnings.
- Table: `AbilityData` (rows 413, 479).

### Ability, item and command text (Compatibility)
- **Regabond** (default): English names and descriptions match this mod.
- **Vanilla**: Regabond's text files are left out, so the game's (or WotL Restoration's) text shows. Descriptions may
  then not match the numbers.
- Files: `ability.en`, `item.en`, `jobcommand.en`.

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
real difference, but it overlaps HP scale and changes the physical-vs-magic balance, so it is not offered until you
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
| WotL legendary items in shops | item-tier pass | never / late game / always |
| Recruit starting JP and level | code | vanilla / scaled by chapter |
| Crystal reward | code | vanilla / bulk JP to the job pool |
| Fallen units | code | permadeath / revive after battle / leave a bonus to the next recruit |
| XP / JP rate | code, or recommend XP Multiplier | ×0.5 – ×2 |

## Not offered (decided)

- Knight innate swap: Knight keeps Parry.
- Katana buff toggle: Katana Reforged only adds rebuying broken katanas.
- Monk PA toggle.
