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
- **Check (launch 1):** a new game plus a test battle at Lv 10/25/50. Read max HP and PA/MA from the log and the status screen, and compare them with the Proposed jobs tab.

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

## Estimate

- **Launches:** 3–4. Steps 1–2 can share a session, run by me while Regabond is away. The step 4 play check is Regabond's.
- **Save:** a new game is needed after step 1.
- **Performance:** the core runs once per resolved action, like today's hooks. Time one AI turn before and after.
- **Risk:** low-to-medium. Every formula keeps the game's own routine. The finish-step scale must skip the formulas listed above, which is the main thing to test.
