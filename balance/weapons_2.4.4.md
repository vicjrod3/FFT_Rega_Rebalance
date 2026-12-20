# Weapons: axes, flails, guns and knives (proposal, 2026-12-20)

Nothing here is built yet. Numbers come from `tools/level_comparison.py` with 2.4.4 data:
- on-level gear;
- the average enemy of the same level has 120 HP at Lv10, 220 at Lv25 and 310 at Lv45, with 28% class evasion;
- target: about 6 normal hits to kill.

## Formulas a weapon can use

- **Each weapon has one `Formula` byte.**
  - Formula **1** (and 5) means "weapon damage by weapon type". That's where the type rules come from: axes, flails
    and bags use random 1..PA × WP; knives and bows (PA+Sp)/2 × WP; guns WP².
  - **Ability formulas work on weapons too, and replace the type rule.** Regabond already does this: the Mage Masher
    uses formula 47 (absorb MP, PA × WP) instead of the knife's (PA+Sp)/2.
- **Weapons have no X/Y values**, so formulas that use Y treat it as 0.
- Source for the list: FFTPatcher's ability formula list (GPL), as shipped in the Mod Studio's `data/FormulaNames.txt`.
  FFHacktics' formula page refuses automated reads.

**Formulas a weapon could use for physical damage:**

| Id | Math | Random? | Notes |
|---|---|---|---|
| 1 | by weapon type | axes, flails, bags: 1..PA | standard |
| 2 | by weapon type, plus a 19% chance to cast the OptionsAbilityId ability | as 1 | Regabond: axes cast Ashura, flails cast Rush |
| 3 | WP × WP | no | guns |
| 4 | casts Fire/Ice/Bolt 1-3 by element | spell | magic guns |
| 6 | absorb HP, by weapon type | as 1 | |
| 45 | PA × (WP + Y) → **PA × WP** | **no** | physical evasion applies |
| 46 | break equipment (PA × WP) | no | |
| 47 | absorb MP, PA × WP | no | Mage Masher (in use) |
| 48 | **absorb HP, PA × WP** | **no** | drain |
| 49 | (PA + Y)/2 × PA → PA²/2 | no | |
| 50 | 1..X × (3PA + Y)/2 | yes | no good for weapons (X = 0) |
| 55 | 1..Y × PA | yes | no good for weapons (Y = 0) |
| 99 | **Speed × WP** | no | |
| 100 | (PA × Brave/100) × MA | no | |

**None of them narrows the random range** (e.g. PA × 0.75–1.0 × WP). The choices are:
- **Deterministic:** 45 or 48.
- **A code hook:** replace the game's 1..PA roll for axes/flails with ¾PA..PA.
  - This needs reverse engineering of the damage routine in `fft_enhanced.exe` and a hook in our DLL.
  - I found no prior art in the installed mods' docs.
  - It's a battle-code hook like the ones behind today's crash hunt, so there's a real risk of mod conflicts.
  - **Not recommended now.**

## Axes and flails: recommendation

- They're used by the Squire and Geomancer (flails also Ninja): PA 4 / 5 / 6 at Lv10 / 25 / 45.
- Right now they average about 20 / 27 / 42 damage with a 1..PA spread, so 8–11 hits, and any single hit can be anywhere
  from tiny to full.

| | Formula | Lv10 | Lv25 | Lv45 | Identity |
|---|---|---|---|---|---|
| **Axes** | 45: PA × WP, no random | Battle Axe WP 8 → **7**: 28 (6.0 hits) | Giant's Axe 9: 45 (6.8) | Slasher 12: 72 (6.0) | Two-handed, throwable, hits like a sword without a shield |
| **Flails** | 48: drain HP, PA × WP | Iron Flail 8 → **6**: 24 (6.9) | Flail of Flame 10 → **8**: 40 (7.6) | Morning Star 14 → **11**: 66 (6.5) | Heals the user for the damage dealt |

**Trade-off:** one formula per weapon, so axes lose their 19% Ashura cast and flails their 19% Rush.

**Needs one in-game test first:** check that formulas 45/48 on a weapon show the normal attack animation and respect
evasion. The Mage Masher (47) suggests they do.

## Guns

- Guns use WP²: no stats, so damage is flat at every level.
- 2.4.2 cut the Romandan Pistol and Mythril Gun to WP 5, so both do **25 from Lv15 to Lv45** (9–17 hits).

| Level | Now (WP 5) | A: keep WP², retune tiers | B: formula 99, Speed × WP |
|---|---|---|---|
| 15 | 25 (8.6 hits) | Romandan WP **6**: 36 (6.0) | WP 5 × Sp 7 = 35 (6.1) |
| 25 | 25 (12.2) | Mythril Gun WP **7**: 49 (6.2) | WP 6 × Sp 8 = 48 (6.3) |
| 35 | 25 (14.8) | 49 (7.5) | 48 (7.7) |
| 45 | 25 (17.2) | Stoneshooter WP **9**, sold from Ch4: 81 (5.3) | WP 8 × Sp 9 = 72 (6.0) |

**Recommendation: A.**
- A Mediator's Speed only rises 7 → 9 from Lv15 to Lv45 while enemy HP nearly doubles. Formula 99 doesn't really scale
  with level either: scaling has to come from the next gun tier in both cases.
- A keeps the "guns ignore stats" identity (great for low-PA jobs) and needs no formula test.
- Concretely: Romandan Pistol 5 → 6, Mythril Gun 5 → 7, and Stoneshooter 12 → 9, put in Chapter 4 shops (it's
  currently never sold).
- The magic guns (formula 4) stay as they are.

## Knives

**Goal:** less damage than the main weapons, about 1–2 hits slower than a sword at the same level, with a utility on
every knife.

**Now, knives out-damage swords.**
- A Thief with a knife does (PA+Sp)/2 × WP, ×4/3 from the Thief's innate Attack Boost.
- At Lv25 that's 56 against the Knight's sword at 42. At Lv45 it's 85 against 72.

Comparison: best knife on a Thief vs best sword on a Knight, at the knife's RequiredLevel.

| Knife | Lv | WP now | Knife dmg now (hits) | Sword dmg (hits) | Proposed WP → dmg (hits) | Utility now |
|---|---|---|---|---|---|---|
| Dagger | 5 | 3 | 20 (5.4) | 16 (6.7) | **2** → 13 (8.0) | **none**: proposed **+1 Speed** (mundane) |
| Mythril Knife | 5 | 3 | 20 (5.4) | 16 (6.7) | **2** → 13 (8.0) | Poison |
| Blind Knife | 7 | 4 | 27 (5.1) | 25 (5.4) | **3** → 20 (6.8) | Blind |
| Mage Masher | 11 | 4 | 21 (8.1) | 25 (6.9) | 4 (keep) | drains MP (formula 47, PA × WP) |
| Platinum Dagger | 14 | 5 | 40 (5.2) | 30 (7.0) | **3** → 24 (8.7) | Oil (sets up fire) |
| Main Gauche | 21 | 5 | 40 (6.8) | 42 (6.5) | **4** → 32 (8.5) | 40 evasion (parrying dagger) |
| Orichalcum Dirk | 25 | 7 | 56 (5.4) | 42 (7.2) | **4** → 32 (9.5)* | Immobilize |
| Assassin's Dagger | 29 | 7 | 65 (5.3) | 63 (5.5) | **5** → 47 (7.4) | Doom |
| Air Knife | 33 | 8 | 75 (4.9) | 63 (5.8) | **5** → 47 (7.8) | Wind element, Slow, strengthens wind |
| Zwill Straightblade | 45 | 8 | 85 (5.0) | 72 (6.0) | **5** → 53 (8.0) | Sleep |

\* WP 5 gives 40 (7.6 hits), closer to the 1–2-hit gap; WP 4 is shown because the tool picked the nearest to +1.5 hits.
Either works.

**Notes:**
- Every knife also has 15 evasion (Main Gauche 40).
- Only the Dagger lacks a utility. **+1 Speed** (equip bonus) is mundane enough for Chapter 1.
- These are big cuts, mostly because of the Thief's Attack Boost innate (×4/3) and the Speed term. If you'd rather keep
  knife WP closer to today, the alternative is to give the Thief a different innate. Then knives need only about −1 WP.

## Not touched

- Katana / Doublehand trim: waiting on Regabond.
- Bows: Regabond says they feel right.
