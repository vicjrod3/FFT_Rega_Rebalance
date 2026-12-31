# Valmafra's job (job 33): proposal (2026-12-31, Regabond: "let's flesh that out into a real job")

Nothing is built yet. Regabond picks an option, and then I build it.

## What job 33 is today
- **Name and command:** the job's Name text is empty and its job command is 0, so she has no skillset.
- **Stats in our JobData:** HP ×158 (the Time Mage line), evasion 30, growths 30/40/40.
- **Lore** (LoreDictionary 2300): a young mage the Church sent to Delita's side as an assassin, ordered to kill him if
  he betrayed the Church. She came to admire him and couldn't raise her blade.
- **Where she appears:**
  - Battle 451: a scene actor beside Delita and Orlandeau, at level 1 on the player's side.
  - Battle 499: an enemy at a random level. 499 is a special battle with 16 named units from jobs 33–48 (Machinist,
    Divine Knights, Sorcerer, Skyseer, Clerics, Assassins). It's an extra or arena-style battle, not part of the main
    story; check its trigger before tuning it.
- **Is it safe to give job 33 a skillset?** Job 33 is used only by her (name id 33). The job command belongs to the
  job row, so a skillset changes nothing for other units.
  - At 451 she's a level-1 actor that the event moves. Giving her a skillset only matters if 451 hands her a turn
    (to check in the scene).
  - Only unique jobs from 0x21 up are involved, and the generic job tree is untouched.

## Design rules that apply
- **Gear rules:** flat gear (no new items needed), stacking caps (PA +5, MA +7, Speed +3) and the unique-character
  rule (she keeps a signature weapon class: knives).
- **Healing target:** she gets no heals beyond a small self-drain, which counts as about 0.5 hits undone.
- **Boss rule:** at 499 she should be about as hard as vanilla numbers make her. Her kit adds threat, not stats.
- **Ability ids:** only about 6 free action ids exist, so every option below reuses existing abilities in a new
  skillset slot (141 slots are free).

## V1: Sacred Blade (recommended)
- **What she is:** a Church assassin who hides her blade behind a mage's robe.
- **Skillset "Sacred Rites":**
  - Shadowstitch-style status: Doubt Faith and Hesitation from Mystic Arts, and Poison;
  - Death (Black Magicks), the assassin's spell;
  - Steal Heart (Charm), the betrayal theme;
  - Vanish (Ninja/Ghoul innate 425 as a self ability) if a free action id is spent on it; otherwise Shadowbind
    (Stop) from Mystic Arts.
  - All of these are existing rows put in a new command, so there's no new formula.
- **Reaction, support, movement:** Magick Counter, Swiftspell, Move +1.
- **Innate:** Vanish on her first turn's start (the Ghoul family's 425), so she opens hidden like an assassin.
- **Equipment:** Knife, Rod, Robe, Clothing, Hat, Hair Adornment, Perfume, Ring, Armlet, Cloak, Shoes, Unarmed. No
  shields or heavy armour.
- **Stats vs the Time Mage:** HP ×158 (=), MP ×120 (+), PA ×75, MA ×120 (the Black Mage's), Speed ×100, evasion 30.
  She sits between the Time Mage and the Black Mage, with assassin evasion.
- **At 499:** random level (party +2 on Hard). Gear: a Mythril Knife (Silence ward) and a Wizard's Hat.
  - The AI uses Death and Steal Heart well.
  - AI1 and AI2 value Doubt Faith on your casters.
  - About as hard as a vanilla story mage boss: no extra HP, threat from Death and Charm.
- **Text:** job name and description in job.en.nxd, the command name in jobcommand.en.nxd, and the skillset help in
  uijobabilityhelp.en.nxd.

## V2: Shadow Oracle (a caster)
- **What she is:** the Church's watcher. Her magic binds and silences rather than kills.
- **Skillset:** Shadowbind (Stop), Doubt Faith, Silence (Mystic Arts), Slow, Stop (Time Magicks), Death.
- **Reaction, support, movement:** Mana Shield, Arcane Strength, Teleport.
- **Equipment:** Rod, Staff, Knife, robes and clothes, hats, accessories.
- **Stats:** Time Mage values, MA ×115.
- **At 499:** a control boss. The AI values Stop and Slow highly (−90 / −39 on its targets).
- **Trade-off:** safer for the AI, but less "assassin".

## V3: Penitent Blade (physical)
- **What she is:** the Church's knife in the dark.
- **Skillset:** Throw (knives only), Steal Heart, Doubt Faith, and a Death-like strike (Death with a knife-range
  flag change). That needs one free action id.
- **Reaction, support, movement:** Reflexes, Dual Wield (knives only), Move +2.
- **Stats:** PA ×110, MA ×90, Speed ×110, evasion 40, Ninja-like.
- **Trade-off:** it clashes with her "young mage" lore, and Dual Wield needs a check against the caps.

## Recommendation
**V1.** It keeps her lore (a mage on the surface, an assassin underneath) and reuses existing abilities, so there's
no new formula. The AI handles it already (Death, Charm, AI2's Faith value). It needs only a new skillset slot, a
JobData row edit and text.

## Built 2026-12-31: V1 Sacred Blade (Regabond's pick; untested)
- **Skillset 142 "Sacred Rites"** (JobCommandData.xml; the row was empty in the exe and unused by any mod, command
  kind 0): Death 30, Steal Heart 109, Disbelief 50 (Doubt Faith), Hesitation 57, Poison 28. Reaction, support,
  movement: Magick Counter 435, Swiftspell 482, Movement +1 486.
- **"Starts hidden":** StartingStatus Invisible, the same as our Thief and Ninja. No action id is spent on Vanish.
- **Job 33** (JobData.xml and Options/Base): knives, rods, robes, clothes, hats, hair adornments, perfumes, rings,
  armlets, cloaks, shoes. MP ×120, PA ×75, MA ×120, Speed ×100, evasion 30; HP ×158 unchanged.
  - The skillset byte has no XML column, so ValmafraJob.cs writes 142 into job 33's row (image + 0x785E30 + 49 × 33)
    at load and at each battle load.
- **Text** (tools/valmafra_job.py): job 33 "Sacred Blade" and its description in every job.en.nxd copy;
  "Sacred Rites" in every jobcommand.en.nxd copy, with Black Magicks' icon.
- **Battle 499:** slot 0 gets Magick Counter, Swiftspell and Movement +1 (EnemyLevels.Fixed; they were random).
  Level and gear stay as the battle sets them (random), so her numbers stay vanilla.
- **Battle 451:** a level-1 scene actor. The skillset only matters if the scene gives her a turn. She may show
  see-through there (starts Invisible); check it in the test run.
