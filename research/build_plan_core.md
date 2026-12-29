# Build plan: the new balance core (2026-12-28, plan only, not started)

What it builds: the proposal in balance/numbers_2.30_summary.md. The pieces are:
- the one-formula core with a random spread;
- base stats and growth;
- job HP multipliers;
- flat armor HP;
- family WPs (draft grouping);
- the rod cantrip;
- the axe cleave at 100% on the main target and 50% on the side tiles.

The order keeps each step testable on its own, and it batches the launches.

## Step 1: stats (data only)

- **SpawnData:** humans HP 65, PA 6, MA 6 (Speed unchanged).
- **JobData:** generic jobs get HP growth 30 and PA/MA growth 40, plus the proposed HP multipliers (Knight 205, Squire 158, Black Mage 102, and the rest per the Proposed jobs tab).
- **ItemArmorData:** flat HP, baseline × role factor (heavy 36, helm 16, clothing 23, hat 10, robe 16).
- **Check (launch 1), no new game (Regabond's idea):** a test switch, Tests\recruitstats.txt, makes the Guild offer fresh Knight, Squire and Black Mage recruits at Lv 10, 25 and 50 (one of each per level, 9 in all). The log prints each one's raw and shown HP/MP/PA/MA/Speed next to the Proposed jobs tab.
  - How recruits are made today (GuildHooks.OnBuild): the game rolls each candidate at Lv 1 with its own generator (0x2EFBE0), which reads SpawnData, the same table a new game's random units use. The mod then raises it level by level with the game's growth rule, raw += raw / (job growth + level), taking the growth from the game's job table.
  - Two differences from a unit that levels in play, which the switch handles:
    1. The mod grows the stats in the job the candidate was rolled as (Squire or Chemist), and the career changes the job afterwards. The switch sets the job (Knight, Squire, Black Mage) before the levelling, so the growth is that job's, as if the unit had levelled in it.
    2. The level normally comes from the party (top-5 average, minus about 10%, with a spread). The switch sets 10 / 25 / 50 exactly.
  - The job HP and MP multipliers are applied by the game when it shows the stats (raw × multiplier), and armor HP is added by the equipment. So the recruit's status page shows the real values once the step 1 tables are in.
  - Still to confirm in the same run: the mod's levelling loop is a copy of the game's rule, not a call to it. Letting one recruit level up once in a battle and comparing the gain with the formula confirms they match.
  - The switch changes only the Guild list while the file is there. Hiring isn't needed: the recruit page and the log are enough.

## Step 2: the core formula (DLL)

- **New module `DamageCore.cs`:**
  - It uses the existing weapon XA hook. Each family picks its Stat: PA, MA, (PA+MA)/2, PA × (Brave+130)/200, PA × (Speed+24)/32, or 5 + 0.15 × Lv for guns.
  - The Stat is passed as XA with YA = WP, so the game's later steps still run: Doublehand, Attack Boost, Protect, zodiac, critical, element.
- **Finish step** (sub_14030A11C, before the 999 clamp): result × 0.65 × spread.
  - The spread comes from the game's Battle_Rand15: 90–110%, or 60–140% for flails and bags.
  - It applies only to the damage and heal classes (weapon, MA×Y magic, the hybrids, heals). Percentage, fixed and status formulas are left alone.
- **WP in half steps:** a Weapons.txt in the mod folder holds the exact power; the table keeps a rounded WP for the menus.
- **Spell Y per tier** (data): tier 1 = 9, tier 2 = 14, tier 3 = 18; heals about 1.2 × that.
- **Retired** (folded into the core): the gun formula, the fist PA × (Brave+40)/30, Brawler's level growth, the axe/flail/bag narrowing rolls.
  - Kept: Doublehand ×1.5, Spellblades, Geomancy procs, the Brave rule for statuses.
- **Check (launch 2, can share a session with launch 1):**
  - the forecast number equals the average;
  - real hits spread 90–110% in the log;
  - one attack per family against a Knight, Squire and Black Mage;
  - a spell and a heal.

## Step 3: rod cantrip and axe cleave (DLL)

- **Rods:**
  - the hit is a flat 1;
  - the cast stays at 100%, the element's tier-1 spell, at the cantrip Y Regabond picks (8 or 5; 8 in the draft).
- **Axes:**
  - no roll (standard spread), WP 7;
  - AxeCleave scales the side targets to 50% (allies too).
- **Check (launch 3):** a Flame Rod hit plus its cast, and an axe swing on three units. Both get log lines.

## Step 4: weapon WPs and text

- **ItemWeaponData:** WP = family baseline × role factor, early items on the same baseline. Legendary items per Regabond's answer (draft: +0.1, at most ×1.1).
- **Item text:** hand-written, reviewed edits only. The text tools tools/gen_formula_text.py, item_text_pass.py and audit_item_text.py are not run (the earlier rule).
- **Check (launch 4):** battles at Lv 10, 25 and 40, counting hits to KO from the log against Knight 8 / Squire 6 / Black Mage 4.

**Who runs what (Regabond, 2026-12-28: "once we're most of the way settled on EVERYTHING, I'll do that run through myself"):**
- **The full playthrough:** Regabond's, on a new game, once things are mostly settled.
- **The recruit-stats check:** I'd run it myself during development, while Regabond is away. That reading came through the project assistant, so I'm asking Regabond to confirm; until then I don't launch it.

## Proposal: the 2.31 gear effects join the core build (2026-12-29, not decided)

The gear effects still sit behind Tests\geareffects.txt. Proposal: they stop being a test switch and ship with the core, at step 4 (same launch as the WP check):
- knives +1 Speed; flails -1 Speed and a 40% knockback instead of Rush; body armor -1 Move; Wizard's Rod casts tier 1 (tested 2.31.0, pass);
- axe side tiles: already part of step 3 (cleave at 50%), so the gear-effects copy of it goes away.
- **Text at the same time:** Morning Star still reads "On hit: 50% casts Rush" (and every flail lacks "-1 Speed"). That text is right for today's default, where the switch is off and Rush still casts, so it changes in the same commit that makes the knockback the default, in all four item.en.nxd copies (Text/Regabond, FormulaText Regabond/Vanilla, base). Draft: "On hit: 40% knockback" plus a "-1 Speed" line on each flail; knives "+1 Speed"; body armor "-1 Move".

## Status (2026-12-29)
- Step 1: built, 2.33.0. Step 2: built, 2.34.0 (DamageCore.cs). Step 3: built, 2.35.0. Step 4: built, 2.36.0
  (WPs, ranges, gear effects and Dual Wield x0.8 on by default, text). All untested in game: one launch covers them.

## Proposal: Speed-free Ninja Throw and Aimed Shot (not built; Regabond decides)
- **Throw (formula 99, Speed x WP of the thrown item):** PA x WP through the core (x0.65 x spread), like the thrown
  weapon's own family. Shuriken/bomb WPs would then sit with knives (4); thrown weapons keep their family WP. Ninjas'
  high Speed still buys more turns, as for knives.
- **Aimed Shot (formula 63, Leg Shot / Arm Shot, hit (Speed + X)%):** hit (PA + X)% with X raised to keep today's
  chance at an average Archer (about +4), or level-based like the bows' new stat ((5 + 0.15 x level) + X).
- Both are formula changes in the DLL (one handler each), with text updates. No change until Regabond picks.

## Estimate

- **Launches:** 3–4. Steps 1–2 can share a session, run by me while Regabond is away. The step 4 play check is Regabond's.
- **Save:** no new game needed for the checks (the recruit switch). Existing units keep their old raw stats, so a fresh game is still the real play test later.
- **Performance:** the core runs once per resolved action, like today's hooks. Time one AI turn before and after.
- **Risk:** low-to-medium. Every formula keeps the game's own routine. The finish-step scale must skip the formulas listed above, which is the main thing to test.
