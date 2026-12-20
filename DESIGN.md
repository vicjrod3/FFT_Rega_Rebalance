# Regabond's Rebalance — design goals (v2.4+)

Written down from Regabond's description on 2026-12-19, so every later change can be checked against it.

## Pillars

1. **Scaling story and random battles.** Story missions and random encounters scale with the party. They should also have
   more variety: more unique jobs and more unique enemies. Either pair with Harder Story Battles or build our own.
2. **Playable on Normal and Hard.** Normal is harder than vanilla. Hard (Tactician) is a real option too. Neither should
   break the feel of the game through runaway stats.
3. **Fights last 2–3× as long as vanilla.** Duration spells (Protect, Shell, Haste, Regen…) and attrition tactics should
   matter. Keep the numbers **small for longer**: the game caps HP and damage at 999, and Hard multiplies enemy stats.
   So growth comes from low base stats and slow growth, not from inflating HP.
4. **Permadeath shouldn't end a run.** Some mechanic should keep play going after a character is lost for good. Today
   the setback is too big to feel reasonable.
5. **Item overhaul.** Weapons have roles. Every item is useful, and niche items get more uses. Consumables are worth
   spending an action on. Prices form a progression, but older items stay relevant. Everything fits the game's roughly
   medieval fantasy setting.
   - **Early gear**: deliberately worse than everything else. It only gets you through the early game.
   - **Normal gear**: the bulk of all gear. "Earlier" and "later" normal gear are fairly interchangeable, so each piece
     needs a role or unique feature that makes it the right pick for some situation.
   - **Legendary gear**: allowed to be strictly better, with extremely unique features.
6. **Bosses scale too, and their fights are engaging in new, unique ways.**
7. **Monsters feel fresh.** They get new abilities that use the game's unique systems (already started in v2).

## Already in v2.3 (summary)

- All humans start equal; growth is the same for every human job (HP 11, MP 12, PA/MA 60); each job has its own multipliers,
  an innate ability and more gear choices.
- Evasion +15–25 on every job; armor HP ×1.6 (heavy) / ×1.25 (light).
- Each element plays differently; spell ranges are shorter, and higher tiers cost more MP and cast more slowly.
- JP costs −60%, but JP Boost costs 4× and Accrue JP 2×; Tame, Poach, JP Boost and EXP Boost are 5% to learn by being hit.
- Monsters: each family resists an element, has its own reaction instead of Counter, gets extra skills, and more HP/PA.
- Difficulty table (`difficultylevel.nxd`) already tuned: easy 110/70/110/70, Tactician 90/110/80/100
  (vanilla 110/50/110/50 and 70/120/35/120).

## Known issues to fix

- **SpawnData shipped wrong in v2.3**: the patch notes say HP 25 / MP 16 / PA 3 / MA 3 for male, female and Ramza, and
  monsters HP 32 / MP 25. The file has 30/16/4/3 and 35/20.
- The patch notes stopped being kept up to date near the end of v2.

## Pending ideas (from Pending Changes.docx)

- Reduce base PA and MA on all humans/monsters; slightly reduce all HP.
- Tier 2+ spells: higher costs and cast times.
- Ice: AoE 1 with high vertical. Fire: vertical 1 with high AoE. Slightly shorter Thunder range.
- Normalize all character stat growth. Reduce weapon Power.
- Geomancer: add Rods; more vertical on its spells or random hits; slightly higher PA/MA multipliers.
- Item overhaul.

## To-do

- **Test: can item/spell descriptions show formulas and numbers?** (asked 2026-12-20)
  - Example: "Damage: PA × WP (3)" for Broadsword; "MA × 23 × Faith, 16 MP, range 2, charge 5" for Fira.
  - Step 1: write one weapon and one spell description by hand in item.en / ability.en and check in-game how much
    text fits before the box cuts it off.
  - Step 2: check whether the text format supports any variable/placeholder codes that the game fills in. If not,
    use fixed numbers.
  - Step 3: generate all descriptions from the tables. Ship one text set per spell power × combat pacing combination
    (4 sets); the DLL picks the matching one, like the spell files.
  - Not feasible: numbers computed for the selected unit (would need menu-code hooks). The game already shows predicted
    damage and hit % when targeting.

## Tools available

- **Mod Studio 0.13.1** (`E:\Dev\FFT\Tools`): every table, Encounters (enemy levels can be "Party level + N"), Poaching,
  Abilities, Items, Jobs, maps, events.
- **Mod Studio Framework** (Reloaded-II helper): items up to 381, several new jobs with their own job-tree boxes, units
  overridden in any of a battle's 16 slots, custom battles, random battles on roads, side quests, dungeons.

## Recommended load order and companion mods (decided 2026-12-20)

1. fftivc.utility.modloader
2. Sortie+ (optional; only once story scaling accounts for 9-unit deployment)
3. WotL Restoration
4. (Mod Studio Framework, if new jobs)
5. **Regabond**
6. Shared JP
7. Rampart
8. ~~Pincer Attack~~ (on hold: not compatible with WotL Restoration as of Pincer 1.0.0)
9. Overwatch
10. Monster Equipment
11. QoL: Treasure Master, Reset Any Move, Katana Reforged, Generics Chant Again

- **WotL Restoration** is the base (items 261–315 as the Legendary tier, restored jobs and events).
  Regabond's ability/item/jobcommand text NXDs are rebuilt on WotL's copies.
- **Shared JP**: the "general JP" pool; recruits' starting JP becomes their pool.
- **Rampart**: Knight zone of control. It writes Knight's InnateAbilityId1 (481), so Regabond keeps Knight's Parry in
  InnateAbilityId2 and leaves slot 1 unset. Load below Regabond.
- **Pincer Attack** (on hold): tested 2026-12-20, it works alone but logs "DISABLED (code mismatch)" when a mod loading
  before it patches the battle code - confirmed to be WotL Restoration 3.1.0 (modloader + WotL + Pincer test). While disabled it still
  renames Evasive Stance, so leave it unticked. If its author adds WotL support: it writes Squire's InnateAbilityId1 (479),
  so Regabond keeps Squire's Reequip in InnateAbilityId2.
- **Overwatch**: replaces Aim +20 (413) with a readied attack; its JP cost 900 overrides Regabond's 480 when loaded below.
- **Monster Equipment**: built to load after Regabond (lists it as an optional dependency). With WotL Restoration its
  steal/break part is skipped (WotL's item expansion changes that code), so monster equipment can't be stolen or broken;
  the rest works.
- **Later / reference only:** Harder Story Battles (numbers for our own scaling table), XP Multiplier (level cap),
  Enhanced Encounters Ch4 (boss/elite builds), Multiplayer source (revive-after-battle blueprint).
- **Don't combine with:** the separate DK&OK mod (same job slots as WotL), Ivalice ReMixed (clashes with WotL),
  Multiple Abilities (breaks balance), Combined Arms (for now: raises damage), full rebalance mods (Antidote, Medicine's, Difficulty Enhanced).

## v2.4 working-copy changes so far (2026-12-20)

- Status durations (StatusEffectData Counter): Poison 63, Regen 32, Haste 28, Slow 36, Sleep 48, Immobilize 32,
  Disable 32, Reflect 24, Doom 4.
- HP and starting stats unchanged (SpawnData stays 30/16/4/3; healing unchanged).
- Spells ×1.3 (damage spells' Y in OverrideAbilityActionData; Regabond's MP/CT kept).
- Monk PA multiplier 130. Knight innate: Parry in slot 2 (was Defense Boost). Squire Reequip moved to slot 2.
- Weapons: knives +1 (Dagger, Mythril Knife, Blind Knife, Platinum Dagger, Main Gauche, Orichalcum Dirk, Assassin's
  Dagger), flails, crossbows and four bows +1/+2, katanas ×1.35. Rods and Ice/Lightning Bow cast tier-1 spells.
- Late shields −5/−10 physical evasion. Mythril MA+1 kept only on Sword, Vest, Bow. Diamond Helm 5000 / Lv 25.
  Golden Shield, Helm and Armor halve Dark (row 72).
- Backups of every step: backup-nxd-2026-12-20, backup-tables-2026-12-20, -20b, -20c, -20d, -20e.
