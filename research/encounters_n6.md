# N6: enhanced encounters (2026-12-31)

Regabond: start on N6, the enhanced encounters, before testing. Then missions for random battles
(research/encounter_missions.md), then a review of every battle (research/battle_audit.md).
Added later the same night:
- **Job diversity:** campaign and random battles should show the new features, not mostly Knights and Thieves.
- **Bosses:** boss fights should be about as hard as vanilla's, by the numbers, so they must not be over-scaled.

This builds on:
- research/enhanced_encounters.md (Regabond's to-do: objectives and loot that follows the enemies);
- research/encounters_plan.md (the 2026-12-24 plan, nothing built);
- research/encounters.md (the level options, built and off).

Data:
- tools/encounter_dump.py writes research/data/encounters.tsv: every ENTD unit, with job, level, gear, trophy, team
  and presence flags.
- Engine facts come from skeewirt's fft-tic-reference (CC BY 4.0).

## What the vanilla data shows
**Random battles (ENTD 1–252: 246 formations, 3,139 enemy slots):**
- 76% of the enemies are monsters, and 2,660 of the 3,139 are at party level.
- Each world-map place has 8 formations. Most slots are "randomly present": one coin flip each, and the slots often
  come in pairs on one tile, so only one of a pair can stand.
- No random-battle unit carries a war trophy (one High Potion in 3,139). Their gear is "auto" (level-based). The only
  reward is gil, so these battles pay no items at all.
- Humans in random battles (745): Archer 149, Black Mage 78, Knight 68, Summoner 51, Monk 47, Mystic 41, Ninja 38,
  Time Mage 34… Never: Mime, Bard, Dancer, Dark Knight, Onion Knight, our Performer.

**Story battles (ENTD 253–499: 1,042 enemy units, 830 generic):**
- The generics are mostly Squire 143, Knight 88, White Mage 70, Archer 43 and Thief 30. Geomancer, Mime, Dark Knight
  and Performer never appear; Dancer only appears in its fixed battles.

**Engine limits (the reference, all measured live):**
- *Look budget:* a random battle loads at most **4 distinct sprites and 11 units**; a story battle at most 9 sprites
  and 16 units.
  - Every generic job is its own sprite per gender, so a random battle with Knight (M), Archer (F), a Bomb and a
    Coeurl is already full.
  - Raising the budget to 14 works in memory, but HD drawing breaks past 10 distinct looks.
  - So job diversity has to come from *which* four looks a formation uses, not from more of them at once.
- *Party level* for "party level" enemies is the highest level among your saved units (capped at 99), not an average.
  Grinding one unit raises every random battle.
- *Spoils:* each unit's war trophy and gil come from its ENTD entry. Items listed on the victory page go to the
  inventory (the ExtraSpoils hook, built 2026-12-31, adds ours to that list).

## Proposals (E1…)
Each one says whether it's data (ENTD/table files, no hook) or code. "Built" means it's in this build, untested.

### Loot
- **E1 Loot from the enemies fought (built, code).** On a win, each defeated human enemy rolls once at 15%. A hit
  takes one of its equipped pieces at random.
  - Up to 2 drops per battle, listed on the victory screen after the Genji set and recovered stolen gear.
  - Rare items (not sold anywhere: Legendary, story gear, WotL items) never drop.
  - Random battles' "auto" gear follows the party's level, so drops are near the current shop tier.
  - Selling one pays half its price, so it feeds the currency plan's 20% bonus share without minting gil.
  - The log line is "enemy loot: unit k (job j): 0x…". Tuning: ChancePercent and MaxDrops in DynamicLoot.cs.
- **E2 Monster drops (code).** Monsters carry no gear. A defeated monster rolls 10% for its family's poach item
  (common one only), within E1's cap. This needs the poach table (in the exe, not found yet). Poaching itself stays
  the way to get the rare one.
- **E3 Trophies in story battles (data).** Give the named lieutenants of key story battles one war trophy from the
  next shop tier (byte 30). The game already shows and gives it. Picks go in the battle audit.
- **E4 Deep Dungeon loot (data/code).** Floors' enemies carry the 20,000-gil rares as trophies (data), or E1 rolls at
  25% there (code, a map check).

### Levels and scaling
- **E5 Story level floor (code).** Generic enemy level = max(its fixed level, party level − 2). This is the
  2026-12-24 plan's 2.1.
  - It needs a hook where the spawn record turns the level byte into a level (Unit_ApplySpawnRecord). One call per
    unit at battle load.
  - The party level would be the average of the five highest, as the Guild uses, instead of the game's highest-unit
    rule.
  - The open question from that plan stands: is −2 right?
- **E6 Bosses aren't over-scaled.** Named story enemies keep their fixed levels. E5 applies to generics only, and the
  "Boss level bonus" option stays at +0 by default.
  - The battle audit compares each boss with vanilla: hits to KO taken and dealt, given our HP/WP/spell changes.
  - Any correction is made per boss (gear, a mechanic, a few levels), never by a blanket level rule.
- **E7 Random-battle party level (code, small).** Use the same five-unit average as E5 for "party" and "party + N"
  enemies, so one grinding unit doesn't pull every random battle up. Same hook as E5.

### Job diversity (Regabond: "fight the new features")
- **E8 Regional squads for random battles (data).** Each place's 8 formations get rewritten by a generator
  (tools/gen_entd.py, the plan's 2.2). Every formation stays inside the 4-look budget.
  - Monster-heavy places keep two monster families and gain a two-job human squad in half of their formations.
  - Human-heavy places get squads built around one new feature each, for example:
    - Knight + Oil Flask Chemist (oil then fire);
    - Geomancer + Monk (terrain on-hit, new Monk arts);
    - Performer + Archer (songs while shooting);
    - Dark Knight + Squire (Brave and HP trades, new Squire abilities);
    - Time Mage + Ninja.
  - Which squads a place gets is weighted by chapter: places reached in Ch1–2 draw from basic jobs plus one new
    feature; Ch3–4 places draw from all.
  - Gear stays "auto" (level-based) and abilities follow our rules: one secondary skillset that shows the feature,
    plus a reaction and support from the job's own list.
  - Story-safe: random battles have no story units.
- **E9 Story generic swaps (data).** In story battles, swap some generic slots (never named units, guests or
  scripted ones) to the under-used jobs. A Knight + Squire squad becomes Knight + Oil Chemist + Geomancer, for
  example. Per-battle picks are BA-ids in the battle audit, each keeping that battle's 9-look budget and its boss
  numbers.
- **E10 Rare jobs as enemies (data).** One formation per chapter (random) or one story battle per chapter shows a
  job the player hasn't fought yet: Mime (copies the last action), Dark Knight, Onion Knight (WotL Restoration),
  Performer. Calculator stays out (see AI limits).
- **E11 Monster skills on show (data).** Formations with monster families whose new abilities (the monster pass) are
  the point are preferred in their regions' tables. Each family's fresh ability needs a matching enemy so the player
  meets it within a chapter of unlocking that region.

### Counts and difficulty
- **E12 Enemy count by difficulty (data first).** Vanilla random formations place 4–8 of their 11 possible units
  through coin flips. Fights are already 2–3× longer, so formations keep 4–6 likely units: one always-present leader
  plus paired coin-flip slots. Hard comes from the game's own multiplier, not from more units, to keep Normal and Hard
  both playable.

### The look limit (Regabond asked what stops random battles at 4 sprites)
Source: skeewirt's reference (EntryUnitsShareADistinctLookBudget, OnlyTenDistinctLooksDrawCorrectly,
AnEleventhLookDrawsInHdWithItsOwnSheetGroup), all measured live.
- **The limit is the HD renderer.** There are 15 look records, but only records 0–9 have HD sheets. Looks 11–15 draw
  scrambled, and a 16th crashes deployment.
- **Enemy looks = 9 − scene variable 57**, and variable 57 is the deployment count of the battle's first area:
  - random-battle areas (EntryArea rows 513–569) all hold 5, so enemies get 4 looks (11 units);
  - story battles set it to 0 through their scenario record, so they get 9 looks (16 units).
- **E13 Party-aware budget (code, small).** At battle load, count the distinct looks among the deployable party and
  allow 10 minus that for enemies, instead of the fixed 9 − 5. That gains 1–2 looks when the party repeats a job.
  It's one value at load.
- **E14 Full HD fix (code, large; research build).** Own HD sheet groups for looks 11–15, plus the look tables
  widened (about 40 instructions and the classic buffers). Every piece was proven in memory by the reference.
  Risk: WotL Restoration's six-unit deployment patches the same area.

## AI limits to respect (from play and the reference)
- **Calculator (Arithmetician):** the AI aims Math Skill poorly and often hits its own side, so it's a weak or
  annoying enemy. Keep it out of E8/E10 unless its skillset is limited to safe picks.
- **Mime:** works only next to an ally that acts first; it's useless alone. Pair it with a squad.
- **Performer / Dancer songs:** songs reach the whole field. The AI starts them early and keeps singing (fine).
  Performer's dance-while-singing (K1) needs testing with an AI unit.
- **Oil Flask then fire:** the AI doesn't plan combos across two units. It throws Oil when the target is in range.
  Pairing it with a fire user makes the combo happen by chance, so squads should give the fire user priority on
  positioning (aggressive AI flag, byte 35 0x10).
- **Geomancy on-hit (our innate):** it's passive, so the AI gets it for free. No limit.
- **Dark Knight:** the AI uses HP-cost abilities even at low HP. Give these units their natural Brave/HP, never an
  extra-low HP start.
- **Looks:** a formation using both genders of one job spends two looks. The generator should keep a squad to one
  gender per job.

## Risks
- **Other mods' ENTD files:**
  - E8/E9 rewrite battle_entd1–4. A mod that ships the same files (Ivalice ReMixed, Antidote) wins if it loads later.
  - Regabond's list has none today. The Ch4 preset mod (Serbagz) only ships overrideentrydata and is disabled in the
    current Reloaded profile.
  - The Genji Safeguard edit (battle_entd4) has the same exposure.
- **WotL Restoration:** its battles (512–588) live in its own add-on ENTD file, so E8/E9 leave them alone. E1 works
  in them, since the victory list is the game's.
- **Our hooks:** E1 reads the unit table once per won battle; nothing per frame. E5/E7 would add one call per unit at
  load.

## For Regabond's picks
1. E1 is built at 15%, max 2 drops. Keep those numbers, or change them after the test?
2. E5 floor at party − 2, and E7's five-unit average: build both?
3. E8 squads: OK to rewrite random formations (monsters stay the majority in monster regions)?
4. E10: which rare jobs should appear as enemies, and from which chapter?
5. E12: keep vanilla counts, or move to 4–6 likely units?

## E14 built (2026-12-31, research build, off unless Tests\hdlooks.txt; untested)
src/RegabondMod/LookPoolWide.cs follows the reference's tested recipe (skeewirt/fft-tic-reference, CC BY 4.0) for
look pool records 10..14:
- the HD sheet groups move to our memory (20 → 25);
- slot cap 378 → 458, and the mark loop skips the new slots;
- word 17's four range tests also accept 112..191;
- the draw case and the scene-unit build give records 10..14 their own group, draw ids and sheet entry;
- the face table goes to 15 entries, with its ten tests;
- random battles get a 9-look enemy budget (unit budget unchanged).
- **Safety:** every site is checked against the stock bytes first; on any mismatch nothing is patched.
- **Not done:** pool records past 15 (the pool, its GPU buffers and the snapshot would all have to move). The 15
  records already cover a full party plus 9 enemy looks.

## E2, E3, E4, E5, E7 built (2026-12-31, Regabond's picks; untested)
- **E2** (DynamicLoot.cs): a defeated monster rolls 10% for its job's common poach item.
  - The item is read from the Job row (+0x24), as Poach_GiveResult does, and added to the Poachers' Den through the
    game's PoachStock_Add.
  - It shares E1's cap of 2 per battle. Poach items aren't inventory items, so they don't show on the victory list.
    The battle log names them ("poach item N to the Poachers' Den").
- **E3** (EnemyLevels.cs, battle_entd4): 12 story lieutenants drop one of the pieces they wear as their war trophy,
  never a rare one. Rare items (Balk's guns) are skipped. The list is in research/battle_audit.md, "E3 trophies".
- **E4** (DynamicLoot.cs): in the Deep Dungeon's floors (ENTD 177–180, 201–204, 213–216, 225–252) E1 rolls 25%
  instead of 15%.
- **E7** (PartyScale.cs): the game's party level (the highest saved unit, written in Battle_PlaceEntryUnits) becomes
  the average of the five highest levels. It drives "party" and "party + N" enemies.
- **E5** (PartyScale.cs): in story battles (ENTD 383–499 and WotL's 512+), generic enemies with a fixed level get at
  least party level − 2. Named units keep theirs (E6). Exempt:
  - level 1–2 scene actors;
  - the deliberately weak units in research/battle_audit.md, "E5 exemptions".
- **Switches and checks:** Tests\nolevelscale.txt turns E5 and E7 off. Every patched spot is checked against the
  stock code first.

## Random squads built (2026-12-31, Regabond's pick; untested)
RandomSquads.cs runs inside the ENTD build, the same pass as EnemyLevels. It writes battle_entd1 and battle_entd2,
which now ship.
- **Where it applies:** only the named random places. Tutorials, the Deep Dungeon and unnamed entries stay vanilla.
- **Which jobs:** the chapter each place opens in sets the roster.
  - Ch1: Squire, Chemist, Knight, Archer, Monk, White Mage, Black Mage, Thief.
  - Ch2 adds Time Mage, Mystic, Orator, Geomancer, Dragoon and Summoner.
  - Ch3 adds Samurai and Ninja.
  - Ch4 adds Performer, Mime, and Dark Knight (job 160) when WotL Restoration is loaded.
- **Weights:** vanilla's over-used Archer, Black Mage and Summoner weigh 1; Knight, Time Mage, Orator and Ninja 2;
  the rest 3.
- **Look budget:** each distinct human look (job and gender) in a formation maps to one new job. A formation keeps
  exactly as many looks as vanilla gave it, so the random look budget holds without E14.
- **Rules:**
  - Our Performer (job 91) is drawn for either gender. The freed Dancer id (92) is never used.
  - Mime is picked only when the formation has at least three human looks.
  - Arithmetician isn't in the roster: the AI aims Math Skill badly. Vanilla's four Arithmetician formations are
    re-rolled.
- **Other details:**
  - Monsters stay.
  - The job-level byte follows the new job.
  - The draw is seeded per entry, so the files are the same every build.
- **Switch:** Tests\vanillasquads.txt keeps vanilla's squads.
- **Mix in battle_entd1 (keys 1–127):** Archer 37 → 7, Squire 13 → 49, Thief 3 → 22, White Mage 5 → 19.
- **Battle-load redraw (Regabond said yes 2026-12-31):** as a random battle loads, its squad is redrawn by the chapter
  you're in now, with the same rules and a fresh draw each battle. Older battlefields get later-chapter jobs.
  - **Hook:** the call sits in the E7 spot (Battle_PlaceEntryUnits, before any unit is built or its look queued).
  - **Chapter:** the main story progress (situation counter 0) is compared with the Chapter table's progress marks,
    as the save list does.
  - **Fallbacks:** an unknown chapter falls back to the place's chapter. Tests\nosquadredraw.txt (or
    vanillasquads.txt) leaves the data squads.
  - Dark Knight is only drawn here, never in the shipped files.
- **Fix:** E5's slot lookup now uses Battle_GetEntryBlock's index (key & 127, or key − 512).
