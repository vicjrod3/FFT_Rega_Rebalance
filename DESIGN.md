# Regabond's Rebalance — design goals (v2.4+)

Written down from Regabond's description on 2026-12-19, so every later change can be checked against it.

## Versions

- **2.5.0** is the current build: the first battle-code hooks, the item review and the labeled descriptions.
- Each big feature batch raises the minor number: 2.6 story/encounter scaling, 2.7 recruits and fallen uniques,
  2.8 live description numbers. Fixes and tuning raise the patch number (2.5.1, 2.5.2, ...).
- **3.0.0** is the full release, after the final options pass and a complete play-through test.
- No GitHub release or pre-release until Regabond asks.

## Test log

While `Logs/enable.txt` exists in the mod folder, each session writes `Logs/battle-YYYYMMDD-HHMM.txt`: one line per
weapon hit, proc roll, target-Brave or Talk chance, evasion bonus, crystal and returned gear (about 5 MB at most).
Delete `enable.txt` to turn it off.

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

## 2027-01-02 batch: playtest P1-P19, armor percent, monster review (what changed, what to look for)
Player-facing summary: `FFT.Regabonds.Rebalance/Patch Notes - Other.docx`, its 2027-01-02 section. Notes and picks:
[research/playtest_2027-01-01.md](research/playtest_2027-01-01.md), [research/monster_review.md](research/monster_review.md),
[research/armor_pass.md](research/armor_pass.md), [research/story_choices.md](research/story_choices.md).
- **Armor HP/MP percent** (`ArmorHp.cs`): pre-gear HP x (1 + sum of percents); heavy armor and helms count from the knight
  frame (KnightMult 88, 75% of the way up), so a mage in plate keeps about 80% of a Knight, as vanilla. Job HP multipliers
  re-based (Squire 74, growth 42). The id limit check accepts WotL Restoration's raised limit (0x13C). Look for: status
  and equip-preview HP/MP; Lv1 Squire in Leather Cap + Clothing about 105-120.
- **P1** max HP -15% humans / -20% monsters. **P6/P7** potions. **P15** gil 2,500 start, victory x50% through ExtraSpoils'
  gil hook (`GilEconomy.cs`; look for "battle gil x50%" in the log).
- **Job magick evasion** (`JobMagickEvasion.txt`, EvasionHooks), **P4** Concentration/Archer's Bane, **Dark Knight low
  Faith** (`DarkFaith.cs`), **P9** +1 unlock level, **P10** recruit tiers, **P16** Ramza Move 3, **P17** Mettle Equip Axes.
- **Armor pass P14**: Chapter 1 starters x0.8 no perks; body armor band 150% with Move -1; perks by name and look.
- **Monster review MR1-MR14**: signature x1.35, bird evasion 35%, Behemoth weak Lightning, Bomb weak Ice/Water, Dragon
  halves Earth and uses Shout (`ShoutAi.cs`), Heave knockback, Tri-Breath 40%, Choco Meteor range 4, twins 169-173 use
  the main rows (`MonsterTwins.cs`), texts match areas.
- **P5 story choices** (`StoryChoices.cs`): merciful-answer rewards on the victory page (3 battles); Mandalia's Squire and
  Red Panther built hidden and revealed on the first turn on the merciful answer. Araguay Woods' hard-answer Goblins x2
  and Red Panther are entries 9-11 of the battle entries the mod writes at start (EnemyLevels.Added; entries filled at load never
  get a unit record), built hidden the same way (not run in game: no save before that battle). Zaland: on the hard
  answer the first turn takes Knight entry 4 off the field with event opcode 0x3E's steps (Missions.TakeOff; seen
  working 2027-01-02: 5 foes, battle won, no pistol on the victory page).
- **Invisible targeting**: player single-target actions can't pick an invisible enemy; areas still hit. The full sprite
  hide was dropped (Regabond's call, 2027-01-02).
- **Fixes**: P19 Dorter post-battle crash (Prestige looks palette copy into a freed buffer), Throw Bombs battle-load
  crash (BombLookup v2), gil and armor HP % switched off under WotL Restoration.
- Tutorial pages (tools/guide_text.py): Raising Maximum HP / MP, Physical and Magick Evasion, Healing Items, Story
  Choices (Enemy Encounters page 5), An Introduction to Jobs (unlock levels).

## Equipment rules (Regabond, 2026-12-24)

- **Everything an item does counts.** Auto-statuses, immunities, elements, procs, range and hand flags are part of its
  value. An item may sit off the stat curve when a redeeming or damning feature explains it (audit column "Redeeming /
  damning", tools/equipment_abilities.py).
- **Family roles.** Armor: HP, MP and defensive traits. Weapons: damage, statuses, spells. Legendary items may break
  their family's role: raw stats near late shop gear, their power is a new mechanic or combination.
- **Shop-gear squash.** Narrow the stat gap between early and late shop gear so older gear stays a real pick.
  Damage type, range, statuses and abilities tell pieces apart, not raw numbers.
- **Labels (Regabond, 2026-12-26).** Only Legendary items are labelled: a star before the name and a "Tier: Legendary"
  line. Other gear has no tier label; it is plain that some early pieces are meant to be left behind.
- **HP from gear.** (Since 2027-01-02 armor HP and MP are a percent of the unit's own, heavy armor on a knight frame;
  see [research/gear_rules.md](research/gear_rules.md) "Armor HP is a percent".) Gear is a hefty chunk of a unit's HP, generally at least 60%. Heavy armor gives the largest share,
  clothing low-to-middle, robes the least. Evasion and HP are compared together as effective HP
  (EHP = HP x Protect/Shell / product of (1 - each evasion layer that applies)).
- **MP.** Robes and a very few other items grant MP. Base MP was raised so many abilities can cost a little MP without
  robes. If nearly every ability gets an MP cost, raise base MP and lower item MP to match.
- **Evasion.** Front evasion is the highest (easiest to get around); reaching the back takes positioning. Several attack
  types bypass evasion (abilities without the Evadeable flag).
- **Shields** are physical, magic or split. Every item is tagged with its chapter.
- **Rods and staves** always cast their spell on hit (2.14.0).
- **Axes** are area melee weapons (front and both sides) rather than proc weapons; since 2.25.9 they hit allies in the arc too (Regabond: other weapons don't care about friendlies). No gear-break
  procs on axes: Knights already break gear.

## Already in v2.3 (summary)

- All humans start equal; growth is the same for every human job (HP 11, MP 12, PA/MA 60); each job has its own multipliers,
  an innate ability and more gear choices.
- Evasion +15–25 on every job; armor HP ×1.6 (heavy) / ×1.25 (light).
- Each element plays differently; spell ranges are shorter, and higher tiers cost more MP and cast more slowly.
- JP costs −60%, but JP Boost costs 4× and Accrue JP 2×; Tame, Poach, JP Boost and EXP Boost are 5% to learn by being hit.
- Monsters: each family resists an element, has its own reaction instead of Counter, gets extra skills, and more HP/PA.
- Difficulty table (`difficultylevel.nxd`) already tuned: easy 110/70/110/70, Tactician 100/100/100/100 (since 2026-12-31; Hard's challenge is units)
  (vanilla 110/50/110/50 and 70/120/35/120).

## Known issues to fix

- ~~SpawnData shipped wrong in v2.3~~ **Decided 2026-12-20: keep 30/16/4/3 (monsters 35/20).** The patch notes said
  25/16/3/3. Measured: 25/3/3 would mean 17% less HP and about 25% less physical damage for the whole game, with magic
  unchanged (growth is proportional, so the gap never closes). It isn't a Configure Mod option.
- The patch notes stopped being kept up to date near the end of v2.

## Pending ideas (from Pending Changes.docx)

- Reduce base PA and MA on all humans/monsters; slightly reduce all HP.
- Tier 2+ spells: higher costs and cast times.
- Ice: AoE 1 with high vertical. Fire: vertical 1 with high AoE. Slightly shorter Thunder range.
- Normalize all character stat growth. Reduce weapon Power.
- Geomancer: add Rods; more vertical on its spells or random hits; slightly higher PA/MA multipliers.
- Item overhaul.

## To-do

- **Investigate adding Defend as an action for all jobs** (Regabond, 2026-12-29; not started).
- **Remove all gender locks** (Regabond, 2026-12-22; not started). Quick inventory from the tables, read-only (easy = table
  only, code = a hook, art = no sprite exists):
  - **Bard (male) / Dancer (female) jobs:** the job tables (JobData, JobNeedLevelData) have no gender field, so the lock
    is in code (job unlock / job list). **Code**, plus **art**: there's no female Bard or male Dancer sprite set; the
    fix would reuse the other gender's sheet or show the unit's normal sprite.
  - **Female-only gear (Ribbon, perfumes, hair adornments):** every job lists Perfume and HairAdornment as equippable,
    and the items have no gender flag (ItemData TypeFlags only say Headgear/Accessory/Rare). So the female-only rule
    is a gender check in code. **Code.**
  - **Opposite-sex abilities** (Charm-type Speechcraft, Plunder Heart; descriptions say "Only works on the opposite
    sex"): **code** (a target check), plus a text update.
  - **Songs and dances** follow the Bard/Dancer job lock.
  - **Performer mod** (fftivc.jobs.performer 1.0.0 by anshela, in _survey; Regabond wants to adopt it):
    - Data only (no DLL). It renames Bard (91) and Dancer (92) to "Performer" and gives both jobs both skillsets
      (JobCommandData), with text in job/jobcommand/uijobabilityhelp nxd. Its JobNeedLevelData sets one combined
      unlock (Squire 2, Chemist 2, Knight 3, Monk 4, White Mage 3, Orator 5, Mystic 3, Geomancer 5), and it changes
      generaljob.nxd.
    - Both IDs still exist: males get Performer as job 91, females as job 92, each with its own gendered sprite. So it
      removes the gameplay lock (both genders get the same job and abilities), but it doesn't free a job slot by
      itself. Hiding one of the two from the job list is how a slot would be freed; to check in its generaljob.nxd.
    - No readme and no licence in the archive, so the credit rule applies: fine to use privately, credit anshela if
      published.
    - Compatibility: it touches JobData, JobCommandData and JobNeedLevelData for 91/92 and the skillsets. Our tables
      don't edit those entries; WotL Restoration's Bard/Dancer edits would need a load-order check. Careers read the
      unlock table at build time, so they'd follow it once it's merged.
  - **Stats:** already equal in Regabond (same base stats for both genders; OPTIONS.md). Done.
  - **Recruits:** the Guild roller caps at most 8 of each gender per list. **Code**, and harmless.
  - **Careers (2.9.11):** they respect the locks the game enforces now, checked in one place
    (GuildHooks.GenderAllows), so the check can go when the locks do.
  - **Nothing here is table-only**, so I'm not proposing any table edit.

- **Free the Performer slot** (later, code): put both genders on one job id with the sprite picked by gender, so 91 or 92 can become a new job. 2.9.11 keeps both ids (male 91, female 92), same skillset and unlock.
- **Enhanced encounters** (Regabond, 2026-12-22; not started). Battles with secondary objectives and dynamic loot
  tables based on the enemies fought.

- **Full game currency balance** (Regabond, 2026-12-22; not started). Gil coming in (battle rewards, treasure,
  poaching, selling) against gil going out (shop prices, recruit fees incl. the 2.9.1 level scaling, other costs).

- **Test: can item/spell descriptions show formulas and numbers?** (asked 2026-12-20) **Built in 2.4.5; the in-game box-fit check is still open.**
  - **Found:** the game text has no placeholders (only `<br>`, `<color=151>`, line breaks) and never uses "×".
  - **Built:** `tools/gen_formula_text.py`, used by the Text option RegabondPlusScaling (formula lines replaced by stat names in 2.4.6, at Regabond's request), with 2 weapon sets and 4 spell sets.
  - Example: "Damage: PA × WP (3)" for Broadsword; "MA × 23 × Faith, 16 MP, range 2, charge 5" for Fira.
  - Step 1: write one weapon and one spell description by hand in item.en / ability.en and check in-game how much
    text fits before the box cuts it off.
  - Step 2: check whether the text format supports any variable/placeholder codes that the game fills in. If not,
    use fixed numbers.
  - Step 3: generate all descriptions from the tables. Ship one text set per spell power × combat pacing combination
    (4 sets); the DLL picks the matching one, like the spell files.
  - Not feasible: numbers computed for the selected unit (would need menu-code hooks). The game already shows predicted
    damage and hit % when targeting.

- **Investigate: can the % chance of procs and hits be changed?** (asked 2026-12-20) **Done:** research/proc_chances.md.
  - Ability status chances can be changed (X in overrideabilityactiondata).
  - Weapon procs (19%) and reactions (Brave %) are fixed in code.
  - Weapon on-hit statuses (e.g. Orichalcum Dirk's Immobilize) and weapons/rods that cast a spell on hit (Flame Rod
    etc.; roughly 19-25% in classic FFT, likely fixed in game code). Check the table fields we have (ItemWeaponData,
    ItemOptions) for any chance column.
  - Status abilities' hit % comes from each ability's formula X/Y in overrideabilityactiondata, so it is already
    editable; list which abilities use it.
  - Reaction abilities trigger on Brave %; a flat chance would need code.
  - Look at other mods' docs for prior art (not source code that carries a no-AI notice).
  - Outcome: a list of what is table-editable now vs what needs a code hook, then decide which chances to tune (ties
    in with the spear Immobilize question).

- **Description pass: keep in-game text updated, concise and clear** (Regabond, 2026-12-20)
  - **Innates are visible in game:** the unit status screen's right-hand column lists innate abilities and statuses
    for humans and monsters (Regabond confirmed Squire Reequip and Knight Parry, 2026-12-20).
  - **Done in 2.4.2:** job descriptions are generated by `tools/gen_job_text.py` from WotL Restoration's job.en.
    - Generic jobs end with "Innate: …"; it helps when choosing a job before switching.
    - Geomancer and monster families with changed elements get a corrected element sentence.
    - There are 4 variants (Generic innates × Monster toughness), and the DLL picks one.
    - Every line is at most 220 characters; the longest vanilla line is 261.
    - Rerun the script whenever innates or elements change.
  - **Items done (2.4.5):** `tools/audit_item_text.py` lists every item whose equip bonus differs from vanilla. I fixed
    15 descriptions that no longer matched, e.g.:
    - Iga Blade: Move +1;
    - Golden Shield, Helm and Armor: resist Dark;
    - Diamond Helm and Armor: Protect;
    - Mythril Vest: MA +1;
    - Jujitsu Gi: no longer KO immunity;
    - Cursed Ring: no stat bonuses;
    - Lambent Hat: Speed only.
    - With Mythril bonus = Off, the four mythril items still say "raises magick attack power" (minor).
  - **Abilities:** Regabond's range and area changes are shown by the targeting display, and the flavour text still fits.
    Not yet described in the text: Shiva, Bomblet and Reckless Charge got an added status (InflictStatus 18 / 101 / 23).
  - Job text means shipping a job.en built on WotL Restoration's copy, like our other text files. Text that depends on
    options needs variants.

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
- **Future option (Regabond 2026-12-31):** fully separate new jobs through Mod Studio Framework (loaded as a mod;
  GJP moves off slot 22). See research/new_player_jobs.md.
- **Far future:** Visible gear on unit sprites (investigate much later; look at the Sprite Porter mod).
- **Don't combine with:** the separate DK&OK mod (same job slots as WotL), Ivalice ReMixed (clashes with WotL),
  Multiple Abilities (breaks balance), Combined Arms (for now: raises damage), full rebalance mods (Antidote, Medicine's, Difficulty Enhanced).

## 2.10 pacing batch (2026-12-23)

- **Monster HP:** SpawnData row 3 base HP 120 (was 35); each monster family's HPMultiplier/HPGrowth refitted
  (balance/pacing.py, balance/pacing_monsters.csv) so nothing reaches 999 before Lv99 (worst Lv99 max: 988,
  Automaton). Human-type jobs 160-168 unchanged. Vanilla monsters (option) also drops the 120 base.
- **Reis:** HPGrowth 8 (was 5) on jobs 15 and 72.
- **Weapons:** Icebrand WP 10 (was 12), Runeblade 10 (was 9).
- **Brawler** (Monk innate, the source of the bare-hand x1.5): grows to x(1.5 + level/100), about x2.5 at Lv99.
  **Doublehand** x1.5 (was x2). Both in a hook on the damage boost step (WeaponHooks.OnBoost); descriptions updated.
- **AoE:** 48 damaging/debuffing area abilities no longer hit the caster; heals and buffs still do
  (research/aoe_caster.md).
- **HP scale option removed** (old Config.json values are ignored).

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
  (Mythril Gun also has MA+1, bonus row 1.)
- Backups of every step: backup-nxd-2026-12-20, backup-tables-2026-12-20, -20b … -20f.

## Decisions log (2026-12-20)

- Starting stats stay 30/4/3; knight swords can be Doublehanded; healing unchanged; Mage Masher, magic guns as late picks
  and the pricier Diamond Helm all stay.
- Parry stays a normal reaction (all jobs already have extra evasion); jobs get it innately only where it suits them.
  **Knight: Parry instead of Defense Boost** (tanky but killable; Parry ≈ 9 hits to kill vs 12 with Defense Boost).
- Early spears stay plain; later spears (Partisan, Obelisk) may get on-hit Immobilize. **Not applied yet.**
- Platinum Armor with Shell and Crystal Mail with Protect are approved in principle. **Applied in 2.4.5:** equip bonus rows 77 and 78 (unused in vanilla), plus the item text.
- **Play-test 1 (2.4.3):** crossbows +1 WP (Knightslayer 12 → 15 damage for a Lv11 Mediator). Bows, human HP and
  monster HP unchanged (with on-level gear, humans already take 5–9 hits). Monster job PA multipliers retuned so a
  monster's normal attack needs about 6 hits to KO an on-level geared unit (`tools/tune_monster_pa.py`,
  balance/playtest_1.md). Monster MA left alone (Bomb fire skill hit about 18, which is fine).
- **2.4.4:** early and mid monster families (first two members of chocobo, goblin, bomb, panther, piscodaemon,
  skeleton, ghoul, floating eye, jura aevis and dryad families, plus the story copies) PA multipliers +5%: early
  monsters had swung to 7–9 hits to KO a geared, evasive unit. Only +5%, not +10%: the unarmed formula moves in big
  steps at low PA (a Lv11 Bomb hits 22 or 35, nothing between), and +10% put early Bombs back near the 30–40 that
  play-test 1 found too hard.
- **2.4.6 knives** (Regabond: keep the Thief's Attack Boost; a Thief with a knife kills in 6–7 hits, others 1–2 hits
  behind the main weapons):
  - Orichalcum Dirk and Assassin's Dagger 7 → 6, Air Knife 8 → 6, Zwill 8 → 7. The rest are unchanged; Regabond's numbers
    were close.
  - Modelled Lv10–45: a Thief takes 5.4–6.7 hits (6.3–7.9 with a Platinum Dagger at 4, so it stays at 5). Without
    Attack Boost it's 7.1–8.9, against a sword's 5.6–7.2.
  - Dagger: +1 Speed (equip bonus row 79), and its text no longer claims Poison.
- **2.4.6 weapon hooks** (Regabond): guns deal WP × (3 + level/5); axes roll 75–100% of PA, flails 50–100%. One Configure Mod switch,
  "Battle code changes", on by default; Regabond wants toggles only for significant choices, not each change. New WP: axes 6/8/11, flails 9/11/15, guns 5/6/7. Code and addresses are in
  research/damage_code.md. **Untested in game.**
- **2.4.6 Geomancy procs** (Regabond): instead of multi-hits, the proc chance is min(80%, X + 5 × PA) (hook).
  - X 40 for the 8 milder statuses: 60–70% for a Geomancer.
  - X 12 for Stop, Stone, Doom and KO: 32–42%.
- **2.4.6 descriptions** (Regabond):
  - Missing statuses added: Shiva, Crushing Blow, Bomblet, Reckless Charge, Unholy Sacrifice, Plunder Heart.
  - Every ability that reads a target stat says so in one line ("Uses the caster's and target's Faith.", "Less/More
    likely to land on brave targets.", "Based on the target's max HP.", ...).
  - Generated by tools/ability_text_pass.py (136 abilities). Dragon's Charm was too long and is unchanged.
- **2.4.6 descriptions, round 2** (Regabond, 9:53 PM): item text rebuilt from the tables by tools/item_text_pass.py
  (174 items: real equip bonuses incl. MP, on-hit procs with their %, elements); every action ability has a
  Scaling/Hit line (366 of 366; the other 137 are support/reaction/movement). Mythril: MA +1 only on Sword, Gun,
  Bow, Vest (Regabond's 2026-12-20 trim); Mythril Helm/Armor/Vest MP +10; Shield and Spear have no bonus.
- **Description standard** (Regabond, 2026-12-21): lore first, then `<color=151>Label:</color> value` lines (like the
  potions' "HP: 30"), packed two or three to a line. Items: On hit, Element, Equipped, Grants (with "(battle start)"),
  Immune, Absorbs/Nullifies/Halves/Weak/Boosts, Cures, Scaling, Range. Abilities: Scaling, Hit, Status, Inflicts,
  Target, Caster, Damage, Cures. Vocabulary lives in tools/item_text_pass.py (LABELS) and tools/gen_formula_text.py
  (SENTENCE_LABELS); both passes are idempotent.
- **Fists** (Regabond, 2026-12-21): bare hands hit PA x (Brave + 40) / 30 (XA = PA x (Brave+40)/60, YA = 2), not PA x PA x Brave/100. Average Lv50 Monk with Martial Arts: 5-6 hits.
  PA 13 Brave 95: 58, with Martial Arts 86 (was 78/114). Brawler text says so.
- **Menu evasion**: the stat routine that stores a unit's evasion (+0x48 accessory physical, +0x4C magical) is hooked
  too, so the equip/status menus show the ItemEvasion.txt bonuses. Battle rolls read item records (the gather hook).
- **Live-number probe, step 2**: Cure and Fire show "~###"; TextProbe logs every copy of it for 15 minutes.
- **Guns rework** (Regabond, 2026-12-21): WP does the heavy lifting: WP x (6 + level/20) (was 3 + level/5).
  WP: Romandan 4, Mythril 5, Stoneshooter 6. Magic guns (Glacial/Blaze/Blaster): weapon formula 2 with the same gun
  multiplier (XA hook, gun type 10), WP 6, cast Blizzara/Fira/Thundara on hit at Faith/3 %. They are evadable now
  (formula 2 runs the evasion check). Battle code off or vanilla pacing: back to formula 4.
- **Text lookup probe** (step 3): hooks the text row lookup (table, row) and logs tables and rows with colored lines.
- **Skillset flag fix**: JobCommandData's ExtendAbilityIdFlagBits now follow the real ability ids (v2.3 flagged every
  slot, turning Mettle into Vertical Jump/Aim and crashing).
- **2.4.6 item review, round 2** (Regabond, 11:21 PM; research/item_review_round2.md):
  - Spellblades: Coral Sword (WP 8) and Icebrand (WP 12) hit with (PA + MA) / 2 x WP (battle-code hook), no cast.
    Ice/Lightning Bow: element only. Holy Lance: element + Boosts Holy, no cast.
  - Cursed Ring PA/MA/Speed +1 back; Platinum Sword WP 9 + magic evasion 10%; Protect Ring innate Protect + immune
    Sleep (no evasion); Jade Armlet immune Stone/Stop + physical evasion 10.
  - Ninja blades: Kunai Immobilize, Kodachi Ev 20, Ninja Longblade Dark + Blind, Sasuke's Blade starts with Haste.
  - Small ones: Flail of Flame Oil (50%), Hunting Crossbow Slow, Kiyomori starts with Protect, Masamune Regen,
    Partisan/Obelisk Immobilize, Mythril Spear immune Silence, Close Helmet immune Blind, Carabineer Mail immune
    Immobilize, Adamant Vest immune Poison, Cashmere Charm.
  - Diamond Armor starts with Protect (was innate); Diamond Helm immune Confuse.
  - Stoneshooter: starts with Immobilize (no self-petrify); Stone on 19% of hits through a new gun proc step
    (guns have no proc step in the game; the hook runs formula 1's element/proc tail for it). WP 7.
- **2.4.6 item review, round 1** (Regabond, 10:51 PM; research/item_review.md):
  - Dagger: Poison proc instead of Speed +1. Thief's Cap and Ninja Gear Speed +1 (was +2).
  - Headband and Power Garb PA +1 (Monk bare hands count PA twice).
  - Ashura (everyone, Samurai included): formula 49, ((PA + 2) / 2) x PA, physical (can be evaded), was MA x 8.
    Same numbers as before for a Knight/Samurai (Lv25: 24, Lv45: 40); MA no longer helps (the "mage axe").
  - Escutcheon II 50/40 (was 65/50; next best shield Venetian 40/25). Chaos Blade WP 20 (was 27).
  - Set pieces: Golden Shield Halve Dark, Golden Helm immune Doom, Golden Armor Boosts Holy; Diamond Armor Protect,
    Diamond Helm starts with Protect, Diamond Shield Halves Earth, Crystal Mail starts with Shell.
  - Bags roll 50-100% of PA like flails.
  - Item evasion (ItemEvasion.txt): clothing +5/8/12% physical, robes +5/8/12% magical by tier, Thief's Cap +10%;
    clothing HP -4/6/10% and robe HP -2/4/6% to match.
- **2.4.6 axes/flails 50% procs** (Regabond): WP 3/6/8 and 7/9/10/10; axes lost their v2.3 PA +1/+2 (Regabond: an early uniqueness attempt). Mythril Shield: immune to Silence (bonus row 59), its magick touch (model in DESIGN/balance notes).
- **2.4.6 crystals form after 4 turns** (Regabond; one-byte code patch under Battle code changes; the option's text
  will mention it in the final options pass).
- **Fallen units, planning UI:** plans in research/fallen_units.md and research/planning_ui.md.
- **2.4.6 Geomancy exempt** from the target-Brave multiplier; **Scorpion Tail** WP 8 → 7 (Regabond).
- **Options:** no Configure Mod option changes until the final pass (Regabond, 2026-12-21).
- **2.4.6 status stats** (Regabond):
  - Doom Fist and the monster bite/claw status attacks (Venom Fang, Eye Gouge, Beak, Sleep/Zombie/Oily Touch, Ink)
    moved from MA (formula 80) to PA (51).
    - 51 can't be evaded, so X dropped by 15: Venom Fang 25, Eye Gouge 30, Beak 22, Sleep Touch 25, Zombie Touch
      30, Oily Touch 35, Ink 35.
    - Doom Fist X 30.
  - Insult and Condemn hit on the caster's Brave, Entice on low Brave (hook).
- **2.4.6 low Brave** (Regabond):
  - Berserk, Doom and Confuse land less on low-Brave targets.
  - Charm, Traitor and Sleep land less on high-Brave ones.
  - Regabond: ×80% at Brave 70, ×60%/×100% at Brave 0 and 100, linear on each side (Berserk/Doom/Confuse up with Brave, Charm/Traitor/Sleep down).
  - Numbers are in OPTIONS.md (Battle code changes).
  - Not built: defensive reactions on low Brave, dirty fighting.
- **Next for Regabond:** the status-scaling draft (balance/status_scaling_draft.md) and the low-Brave ideas
  (research/low_brave.md).
- **Testing:** Regabond tests in big batches; it's fine to stack many changes before a test.
- **2.4.6 Ashura area 2 → 1** (Regabond): it now hits the 4 tiles around the user, like a spin. This applies to the axe
  proc and the Samurai's Draw Out alike. Regabond wants spare ability slots kept for new things.
- **Save-friendly variant dropped** (analysis in balance/save_friendly.md). Saves store each unit's base stats and
  past growth, so old units drift no matter what. Regabond targets new games, and **base stats and growth must be
  settled as early as possible**: every change after release leaves earlier saves out of step.
- Rampart adopted. Pincer Attack on hold (incompatible with WotL Restoration; see above).
- Configure Mod options (below): rejected toggles are Knight innate swap, katana buff (Katana Reforged only re-sells
  broken katanas) and Monk PA.

## 2027-01-01 batch: encounters, weather, rewards (what changed, what to look for)
Player-facing summary: `FFT.Regabonds.Rebalance/Patch Notes - Other.docx`, its 2027-01-01 section. In game: Chronicle > Stratagems
for Battle (Tutorial lessons, written by `tools/guide_text.py`).
- **Missions** (1 random battle in 3): leader, VIP, survive 6 turns, defeat half, hold the outlined tile for 4 turns (R14), treasure hunt (3 chests on top of the
  usual foes, behind the enemy lines and scattered; open all 3). The chest units are slain humans of random generic jobs
  wearing the loot (gear that job can wear, 3-10 levels under the party, never Rare); they act first, so the game's own
  KO-countdown step turns each into a real chest before anyone moves (always a chest, never a crystal; a revive is undone).
  Reinforcements (2) with leader and survive. Details: [research/encounter_missions.md](research/encounter_missions.md).
- **Bonus goals** (1 in 3): nobody falls +25% gil, win fast (within the enemy count + 2 of your turns, at least 4; the
  line names the number) +100 GJP each, leader first = a piece of its gear, open the chest behind their lines (R4: one more chest behind the enemies, gear at party level -3..0),
  spare a foe (R10: a human foe asleep,
  stopped, charmed or petrified when a mission wins asks to join on the game's own New Party Member screen).
- **Objective text**: the start banner stays 4 s (was 1 s), mission and bonus centred in the frame, the weather line below
  it; the battle menu's Objective box shows 2 lines (mission; bonus and the weather's short name).
- **Weather** (Configure Mod, on): area odds from `Weather.txt`, storm/snow/fog/firestorm effects, monthly seasons,
  snowy ground on the 16 green battlegrounds, never 3 in a row, set weather in 5 story battles, 1-in-4 winter snow in
  outdoor story battles. Details: [research/weather_plan.md](research/weather_plan.md).
- **Game files** (2027-01-01, "Build them on first launch"): `src/RegabondMod/GameFiles.cs` makes the 16 snowy ground
  textures and the 50 prestige face part lists from the player's own game files when missing: at the first world-map
  encounter or battle load it reads them through the game's pack-first file read (fft-tic-reference sub_14006C6F4,
  path key built as its callers build it; about 60-160 ms on the game thread), then filters and writes in the
  background (byte-identical to tools/snow_textures.py and tools/install_sprites.py). The file layer only serves files
  present at startup (a map asking for a newer _snow file drew black), so they are used from the next launch; prestige
  looks keep the parent's face until their part list exists. `Tests\nogamefiles.txt` turns it off.
- **Items / jobs / rewards**: Lion's Heart, Saint's Candle, Hare's Foot, Ash of Doubt, Oil Flask; Dark Knight and Onion
  Knight by job levels on job-screen page two; Ribbon won at Riovanes Castle Roof; Rare pass.
- **HP cap 9999** (Configure Mod, on since 2027-01-01): `src/RegabondMod/HpCapTest.cs`: max HP/MP and damage caps
  999 -> 9999; the status page shows the full number (seen: 1113/1590). `Tests\hpcap.txt` with a number still boosts the first player unit for a screen check. Research: [research/hp_cap.md](research/hp_cap.md).
  `Tests\ramzahp.txt` (Ramza max HP x5 for test runs) uses 9999 while it is on, else 999. A random battle continued
  from a mid-battle save gets no mission (no new world-map encounter since the last one).
- **Zodiac compatibility tiles**: whole-tile colours (green 150%, blue 125%, white neutral, red 75%) instead of the
  small squares; green and blue step aside for a target range. The R14 hold tile has a yellow-green outline (kind 9). See [research/zodiac_indicator.md](research/zodiac_indicator.md).
- **Genji Helm (G1)**: immune Confuse and Berserk (was Blind and Sleep); PA +1, MA +1 kept.
- **Brave/Faith stacks** (Configure Mod, on since 2027-01-01): Valor/Shaken/Devotion/Doubt ±3, drift 2 a turn, KO locks,
  ±12 at most, gear +3 / +1 a turn, nothing kept. See [OPTIONS.md](OPTIONS.md).
- **Prestige jobs** (Configure Mod, on since 2027-01-01): Holy Knight, Divine Knight, Machinist, Sacred Blade, Seer on
  job-screen page two once two job levels are met. See [OPTIONS.md](OPTIONS.md).

## Configure Mod options (2.4.1)

The mod ships a small DLL (`src/RegabondMod`). Saving on Reloaded-II's Configure Mod page writes the matching files into
the mod's own FFTIVC folder; the game reads them at its next start, and the DLL re-checks them at game start (console:
`[Regabond] <version> OK - …`). Defaults reproduce the mod as designed, byte for byte.

- **Whole-file swaps:** status durations, difficulty levels, monster skills, text, WotL shop file, and the spell table
  (4 prepared variants: spell power x1.3/x1.0 × spell economy Regabond/vanilla).
- **Row patches:** JobData, ItemData, ItemWeaponData, AbilityData and SpawnData are generated from `Options/Base/`
  copies, so several options can share one table.
  - **When editing those tables, edit `Options/Base/…` and copy the file to `FFTIVC/…`.** Otherwise the DLL restores
    the old base.

| Option | Choices (default first) |
|---|---|
| Status durations | Regabond / Vanilla |
| Combat pacing | Regabond / Vanilla: human job HP multiplier, HP growth, evasion; weapon power and evasion |
| Monster toughness | Regabond / Vanilla: monster job rows, monster skills, monster MP base |
| Difficulty levels | Regabond / Vanilla |
| Spell power | x1.3 / x1.0 |
| Spell economy | Regabond / Vanilla: MP, range, area, vertical, charge time |
| Ability JP costs | Regabond / Vanilla |
| Generic job innates | On / Off |
| Squire Reequip | On / Off |
| Mythril magic bonus | On / Off |
| WotL legendary items in shops | Never / LateGame / Always. Experimental; prices are a proposal (1.5× dearest item of the kind, Onion 2×) |
| Evasive Stance / Aim +20 JP cost | Regabond / OtherMods |
| Text | Regabond / Vanilla |

- Exact numbers for every option: OPTIONS.md.
- Already true in Regabond, so not offered as options: equal stats for both genders, and no stat variance.

- **2026-12-20 autonomous pass (Regabond away), all pushed, defaults unchanged:**
  - balance/weapons_2.4.4.md: axe/flail/gun formula options, knife WP and utilities (proposal).
  - research/proc_chances.md, research/encounters.md, research/code_features.md.
  - 2.4.5 candidate (option tests pass; nothing changes at defaults):
    - the Text option gets RegabondPlusScaling;
    - new options Story / Random enemy level (Vanilla/Plus2/4/6) and Boss level bonus (Plus0/3/6).
  - proposals/wotl_legendary/: WotL items at Legendary tier (not installed).

## Free slots (for new content)

Counts are in research/free_slots.md:
- abilities: 6;
- items: 17;
- skillsets: 141;
- equip-bonus rows: 2;
- inflict-status rows: 9 (+13 reusable);
- statuses: 0 (fixed by the game; a new one needs code);
- jobs: about 31 blank rows, mostly story variants.

## Waiting on Regabond

- **Early monster PA:** 2.4.4 used +5%, not the +10% that was agreed. A Lv11 Bomb's hit jumps 22 → 35, so +10% put
  early Bombs back at 30–40. Play it and say whether to go further.
- **Axes/flails:** switch to formula 45 (PA × WP, no random) and 48 (drain), losing the Ashura/Rush procs? WP numbers
  are in balance/weapons_2.4.4.md.
- **Guns:** keep WP² and retune Romandan 6 / Mythril 7 / Stoneshooter 9 (sold in Ch4)?
- **Status hit chances:** tune any ability's X, behind an option?
- **Scaling text:** check that the lines read well in game (Text = RegabondPlusScaling).
- **Enemy level options:**
  - test one random battle on Plus2, to confirm 254 = party level;
  - accept that fixed-level story enemies get +N rather than tracking the party;
  - accept that they override other mods' ENTD changes.
- **Fallen units:** which choices (Permanent / Revive after battle / Legacy, and its penalty).
- **Recruits (decided 2026-12-20):** cost, EXP and JP scale with the average level of the party's top 5 units; no
  pre-learned abilities. Hooks are approved; the disassembler is installed (capstone in E:\Dev\FFT\.re-venv).
- **Status scaling per ability, and low-Brave rewards:** ideas in research/brave_and_status_scaling.md.
- **WotL Legendary numbers and effect trims** (proposals/wotl_legendary/README.md).
- **Katana/Doublehand trim:** still open.

## Release status

- 2.4.0 and 2.4.1 are GitHub pre-releases (untested test builds).
- 2.4.2, 2.4.3, 2.4.4 and the 2.4.5 candidate are pushed to main but **not published**.
- The 2.4.5 candidate is installed in Reloaded-II. Backups of the earlier installs are in
  E:\Dev\FFT\backup-installed-2.4.2-2026-12-20, -2.4.3- and -2.4.4-.
- In-game checks still open:
  - Fire damage with spell power x1.3 vs x1.0.
  - A WotL item in a shop (WotL shop option on Always).
  - Haste/Poison durations.
  - Knight with Parry and Rampart; Squire Reequip.

## Open questions for Regabond

- Partisan / Obelisk (and the rare Javelin) on-hit Immobilize?
- WotL shop prices: keep the proposed list or set others?
- Keep the four extra options (Squire Reequip, Mythril bonus, JP-cost owner, text)?

## Credits owed if published
- **Performer** (anshela, fftivc.jobs.performer): the Bard/Dancer merge into one Performer job, folded into our tables and text in 2.9.11 (skillsets 22/23, its job help text, its job and skillset wording).
- **WotL Restoration** (Dana Crysalis): our ui.en.nxd (2.10.2) is its UI text table with one row changed (2018, the Guild title without the fee). Rebuild from its current file if it updates.
- Multiple Abilities (masklovesmirror): inspiration for letting more than one reaction or movement ability work (our own hooks, none of its code).

- **FFT Multiplayer** (FFT Multiplayer contributors, MIT-0): the UI node layout, UI registry signature and text-setter approach used for menu text (UiTextProbe.cs, research/menu_text.md). Credit it in README and here if a published build uses this approach.

- **2.25.6 returning uniques off** (Regabond): the Guild preview draws any unique with young Ramza's face (it builds faces from job/sex/variant, not the character) and that code was not found, so fallen uniques no longer return as recruits. The code is dormant (Tests\uniquetest.txt still offers one); generic recruit scaling and fees stay.

- **2.26.0 Geomancer PA/MA 115 -> 85** (Regabond): its hits are weaker because every landed Attack also casts the tile's Geomancy (~158 vs a Knight's ~151 at Lv40). A direct cast will give the caster a terrain buff (being designed: research/geomancy_two_modes.md).

- **2.27.0 Geomancy direct-cast bonus** (Regabond): a Geomancer casting Geomancy itself also gets a bonus by the spell (common ground: instant or until its next turn; rarer: normal duration). Tanglevine Potion, Sinkhole Ether, Contortion cures Poison/Blind/Silence (Antidote/Eye Drops/Echo Herbs as needed), Tremor Protect till next turn, Wind Slash Shell till next turn, Torrent +25 CT (2.27.3) (2.27.1: HP and MP on the two most common grounds), Wind Blast Float, Sandstorm Reflect, Will-o'-the-Wisp Regen, Quicksand Remedy, Snowstorm Potion + Ether (both together), Magma Surge Berserk. The game's own actions on the caster (animation, numbers, no item used; Potion/Ether are our hybrid %). Not for the on-hit cast, Nature's Wrath or other jobs. Generic innates On only. In-game description lines pending (the text generator needs files we don't read); the wiki has them.

- **2.28.0 Guild recruits** (Regabond): levels centred 10% (at least 3) below the party's top-5 average, spread 10%, never above it (Lv40: 32-40, 40 about 1 in 9; Lv20: 15-19). Target jobs weighted toward cheap unlock chains for the level and away from deep ones (weight 1000 / (100 + 3 x cost / career share), x0.8 per prerequisite job); was the reverse (deepest likeliest).

- **2.28.2 Guild refusal** (Regabond: passed): an unaffordable hire is stopped at the confirm box (as "No"), staying on the recruit page, with the Guild menu's own Ivalice message (0x21D) and buzzer. Guild work done; returning uniques stay off.
- **2.29.0 Geomancer on-hit cast needs the spell learned** (Regabond, "Require it learned"): a landed Attack casts the tile's Geomancy only if the Geomancer has learned that Geomancy (learned bits unit +0xA2, slot 12, bit = id - 126). PA/MA stays 85.
- **2.29.0 Geomancy bonus**: the runner skips the unit in the counter-target index, so the self bonus runs with the hit unit as a stand-in there and the builder aims it at the caster. If it still doesn't run, the effect is set directly (HP/MP/cures; statuses as before), with no animation or number.
- **2.29.0 Flame Rod** (Regabond): Oil removed (the procstack test switch is off; Fire still cast on every hit). The spell + status pairing code stays for later use.
- **2.29.2-2.29.3 Repair labels** (Regabond): shop repair rows read "<name> (Repair)" (destroyed gear) or "(Recovered)" (rare gear lost on a defeat), written to the row's NameEquip text; matched by price digits, item name and rank. Self-tested at the Eagrose Outfitter.
- **2.29.4** Geomancy bonus skips a Potion/Ether when that bar is already full (Snowstorm gives only the half that isn't full; Contortion/Quicksand already skip with nothing to cure). In-game Geomancy descriptions now carry a "Geomancer bonus:" line in all six ability text copies (edited through FF16Tools sqlite, only rows 126-137 changed). Repair test rows turned off (moved to Tests/_off-20261227 in the install).
