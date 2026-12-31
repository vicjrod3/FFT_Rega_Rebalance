# More jobs for the player's generics (research, 2026-12-31; nothing built)

Regabond: open up more jobs the player's generics can expand into, maybe by reusing story jobs (Sacred Blade, Holy
Knight, Ark Knight, Sky Pirate and so on).

Sources: skeewirt/fft-tic-reference (CC BY 4.0):
- Job_IdToIndex, JobList_Build, Unit_BuildJobUnlockMask;
- JobTree_FillJobRecords, JobTree_SetPanelRecord;
- JobArraysInThePartyRecordHoldStockIndicesOnly, AJobTypeAbove124HasCardsButNoPartyFlag,
  CharacterNumberIsAlsoItsJobAndShape.

Also our research/jp_pool.md, research/performer_rework.md, our job.en.nxd and the installed mod list.

## The real limits
1. **Job index (the hard ceiling).** Every per-job record is indexed by Job_IdToIndex. It maps 74..93 to 0..19 and
   160/161 to 20/21, and **every other job id to 0 (Squire)**. The records it indexes:
   - the unlock mask (3 bytes, bit per index; index 0's bit is discarded);
   - learned bits (3 bytes per index);
   - levels (a nibble per index);
   - JP and total JP (23 words).

   Learned bits from index 22 on overlap the levels array of the same record, so **22 indices (0–21) are all there
   are.** Who holds them:

   | Index | Job | Status |
   |---|---|---|
   | 0–19 | the generics | |
   | 18 | Dancer (92) | **free**: our Performer merge puts both genders on 91 |
   | 20 | Dark Knight (160) | WotL Restoration (enabled in your list) |
   | 21 | Onion Knight (161) | WotL Restoration |
   | 22 | | JP words only (our GJP); no learned bits, no unlock bit |

   **So without code there is exactly one free real job slot: 18.**
2. **Story jobs on a generic.** Their job ids are below 74, so they map to index 0. A generic in Holy Knight would:
   - earn Squire's JP and level;
   - learn into Squire's learned bits, so Holy Sword slot 1 equals Squire slot 1, and learning one marks the other.

   That's broken, so a story job can't simply be opened up as-is.
3. **The story rows are shared.** Agrias is job 30 and also 5 and 52, Mustadio 22/34/43, and so on. Editing a story
   row changes the story character, so new player jobs must be copies, never the story rows themselves.
4. **Sprites.**
   - A generic's look is computed only for jobs 74..93 (2 × job − 52, + 1 for women), plus 160/161/164.
   - Any other job falls to the character-byte path, so a generic in a story job would draw a wrong or story look.
   - Story sheets are characters (Agrias, Balthier), not generic-looking.
   - Job 92 has an **empty male sheet slot (132)**; its female slot (133) is the Dancer.
5. **Unlock rules.** g_JobNeedLevelRows has 19 rows (Chemist..Mime), 24 nibbles each (level required per job index).
   JobNeedLevelData.xml edits them as data. Dark Knight and Onion Knight have their own story check.
6. **Job Tree (UI).**
   - At most 20 panels (cap 0x13); the fill loop stops at 19.
   - Panels follow the list position, not the job id. JobTree_SetPanelRecord adds 1 for 92/93 because the list
     holds only one of Bard/Dancer.
   - Dark Knight and Onion Knight are in the job list (job change) but never on the tree.
   - The job list loop covers ids 75..93, 160, 161 only.
7. **Job cards.** A job type above 124 can bring its own card pictures through data. TIC saw it live: JobType row +
   Icon rows, no code.
8. **Skillsets** are fully reusable: a command row is just ability ids. Weapon needs come along (Holy Sword needs a
   sword, Aimed Shot a gun).
9. **"Mod Studio Framework's one extra job":** I can't confirm it from anything I may read (the loader carries a
   no-AI notice), and it isn't in your mod list. Treat it as unknown.

## Options (cheapest first)
- **J1: Swap a weak generic's slot.** Turn one generic (say Squire's late value, or a job you find dull) into a new
  job: skillset, equipment, stats, name, card.
  - All data except the sprite, which keeps that job's sheet.
  - Breaks: that job is gone, and saves keep its levels and JP under the new job.
  - Cost: hours. Risk: low.
- **J2: The freed slot 18 (job 92) as one full new job.**
  - Code: allow 92 for both genders (our Performer patch already touches the eight checks); drop the 91/92 sex filter
    for 92 in JobList_Build; change JobTree_SetPanelRecord's +1 so 92 gets its own panel and Mime moves to the 20th.
  - Data: JobNeedLevelData row 18 for its unlock, a sheet copy into slots 132/133 (a file replacement), a JobType
    card.
  - Breaks: women's old Dancer levels/JP (unused since the merge) would show under the new job; reset them once on load.
  - Cost: a day or two. Risk: medium (Job Tree layout).
- **J3: "Prestige" jobs that share a parent's index.** New job rows (copied, not the story rows) map to the parent's
  index (a Job_IdToIndex hook): Holy Knight → Knight, Machinist → Archer.
  - Learned bits are shared, so the prestige skillset puts its abilities in **slots the parent leaves empty**. A job
    has 16 action slots.
    - Two prestige jobs on one parent must split those empty slots: their slot numbers may not overlap, or learning
      one marks the other.
    - Example: the Knight uses 1–8 plus Rampart in 9, so 10–16 (7 slots) are free. That's room for Holy Sword (6), not
      Holy Sword plus Fell Sword (10).
    - Full parents (Mystic, White Mage, Black Mage) can't take a prestige job.
  - JP and level are the parent's. The job shows the parent's look.
  - Code: the index map, the job list loop (to list them), and an unlock rule (a parent level plus a second job, read
    from our own table).
  - Not on the tree (like Dark Knight), only in the job list.
  - Cost: two or three days. Risk: medium.
- **J4: A job with its own storage past index 21.** It needs a save-format extension or our own side file:
  - every copy (save, menu, battle) moves 22–23 slots;
  - recruits, dismissal and death need handling.

  Risk: high. Not recommended.

## Candidates (copied rows; parent's look; skillset reused; one parent's free slots each)
| Job | Skillset reused (story row) | Parent (look, JP) | Proposed unlock | Fits |
|---|---|---|---|---|
| Holy Knight | Holy Sword (29/33/40), 6 | Knight (slots 10–15) | Knight 5, White Mage 4 | J3 |
| Divine Knight | Unyielding Blade (60/64…), 4 | Monk (about 7 free) | Monk 5, Knight 4 | J3 |
| Machinist | Aimed Shot (37/38), 3 | Archer (9–11) | Archer 5, Chemist 3 | J3 |
| Game Hunter (WotL 163) | 226 | Archer (12–16, if it fits) | Archer 5, Thief 4 | J3 |
| Sky Pirate (WotL 162) | 225 | Thief (about 7 free) | Thief 5, Ninja 3 | J3 |
| Ark Knight | Fell Sword (75), 4 | Dragoon (Jump leaves most slots free) | Dragoon 4, Black Mage 4 | J3 |
| Skyseer / Netherseer | Sky / Nether Mantra (45/50, 46), 6 | Mystic is full; Geomancer or Squire if room | Mystic 4, Geomancer 4 | J3, or J2 |
| Templar | Spellblade (69) | Time Mage if room | Knight 5, Time Mage 4 | J3 |
| Sacred Blade (ours) | Sacred Rites 142 | its own slot 18 | Black Mage 5, Thief 4 | J2 |

The free-slot counts are from vanilla layouts plus our edits; they need an exact count per parent before building.

Left out:
- Sword Saint and Soldier: too strong or tied to one character.
- Princess, Astrologer, Cleric: no real kit.
- Dragonkin: the dragon summons need Reis's setup.

## Recommendation
**J3 for three to five prestige jobs** (Holy Knight, Machinist, Ark Knight, Skyseer, Sky Pirate). It's the only route
that adds several jobs:
- no save risk, since JP stays on the parent;
- no new art;
- the story skillsets come along whole.

**Later, J2 for one full job with its own progress** (Sacred Blade fits). J1 only if you want a quick trial of a single
job.

Before building J3:
1. Read Job_IdToIndex's callers and the learn screen's slot listing, to confirm that slots 9–14 of a job show and save
   correctly.
2. Check gear_rules.md for the weapon needs.

## How WotL Restoration's Dark Knight and Onion Knight got in (2026-12-31)
Read from TIC (exe) and WotL Restoration's ModConfig, table data and DLL strings only, no source.

**Already in the stock IVC exe** (left over from WotL):
- Job_IdToIndex maps 160/161 to progress slots 20/21, and every save record already has those slots. TIC notes they
  can hold data even in a stock save.
- JobList_Build's loop already emits 160 and 161 (ids 75..93, then 160, 161).
- Unit_BuildJobUnlockMask has a story check for the two hidden jobs.
- The look formula special-cases 160/161/164.
- The Dark Knight skillset (224) is built in.
- Job rows and text exist for 160–168: Dark Knight, Onion Knight, Sky Pirate, Game Hunter and others.

**Added by the mod:** the DLL names a DarkKnightSlot, a JobListFn with JOB_LIST_SIGNATURE, JOB_JP_SIGNATURE,
UnitUnlocks, OnionKnightMastered and "Cast job levels". So the mod:
- hooks the job list, JP and unlock code to switch on what the game already had;
- adds the items and characters as table data.

The Job Tree still has no panel for them; they're in the job change list only.

**Room for more?** No. The mod used the two spare slots the game had reserved (20/21). It didn't widen anything. The
ceiling stays at 22 progress slots, so its path doesn't open more. J2 (the freed Dancer slot) and J3 (prestige jobs on
a parent's slot) remain the routes. J3 can follow its approach: hook Job_IdToIndex and the job list loop, list the job
like Dark Knight (job change list, no tree panel).

## Job Tree panels for Dark Knight and Onion Knight (2026-12-31; blocked on one file)
Prior art: **cipherxof/FFTGenericJobs** (MIT, TriggerHappy; Nexus "Dark Knight and Onion Knight (Generic)"). Its PR #2
"Job tree support" (thanked to Dana) is JobTree.cs. The code side is clear:
- It enlarges the tree object (0x2FD8 → 0x3C90) and moves the per-job panel records to the new end.
- Every 20/19 bound becomes 22/21 (about 40 one-byte or four-byte patches, each checked against the original bytes).
- The node-name switch is extended in assembly: slot 20 → "DarkKnight", 21 → "OnionKnight". rcx is kept, because
  callers reuse it.
- A panel is filled by job rather than by menu position.
- Requirement level labels for generaljob position type 7 ("LvLn…" nodes).
- Confirm on a Dark Knight or Onion Knight node returns to the unit's current job.
- The Job Help art "hidden" flag is cleared for 0xA0/0xA1.

**The blocker is data, not code.** The tree finds each panel by name in ui/ffto/unit/ffto_job_tree.uib.
- The stock layout has no "DarkKnight" or "OnionKnight" nodes, and no "LvLn" labels.
- generaljob.nxd needs rows 20–21 (cursor neighbours and requirement lines).
- Those come with the mod's release (GenericJobs0.0.12.7z, 869 KB on its GitHub releases), not with its source.
- Mod Studio's uib module can only change numbers already in a layout, not add boxes, and the format isn't fully
  understood. So authoring the nodes ourselves is risky.

**Options:**
- **T1 (recommended):** with your OK, download that release, take its layout and generaljob rows, and port JobTree.cs
  into our DLL with credit (MIT).
  - Plus a Tests switch, logging only behind Logs\enable.txt, and nothing per frame (all patches at load).
  - WotL Restoration's DLL already expects GenericJobs to be present at times ("set already by GenericJobs?"), so
    the two are built to coexist. I'd check our patches don't double up with WotL's job list hook.
- **T2:** you install GenericJobs yourself (a mod-list change, your call).
- **T3:** build the layout nodes ourselves. Slow and risky.

## J5: more than 22 jobs' progress through a side file (research, 2026-12-31)
Prior art: none found online for IVC. GenericJobs' own config says no more than two extra jobs are supported, which
is the 20/21 slots. Dana's Red Mage/Blue Mage jobs exist, but how they store progress isn't public.

**What the save already has:** each unit record (0x258 bytes) has:
- learned bits for 22 indices (66 bytes);
- 24 level nibbles (indices 22–23 spare);
- 23 JP and total-JP words (22 is our GJP);
- a 24-bit unlock mask (22–23 spare).

The learned bits are the wall: there's no room for a 23rd job's abilities in the record.

**Design (if built): swap-in, not redirect.**
- Extra jobs live in a side file. While a unit is in an extra job, that job's progress (JP, total JP, level, learned
  bits) is copied into a host index, and copied back out when it leaves.
- The host: index 18 (freed Dancer), or 22/23 extended.
- Every reader (menus, JP gain, learn screen, job levels, AI) then sees a normal job, so only the job-to-index map
  and the swap points need hooks: job change, save, load, battle start and end.
- Limit: one extra job live per unit at a time.
  - A second extra job as a secondary needs a second host, or its abilities read as unlearned.
  - Unlock rules for the new jobs need our own check (the game's rows stop at 19).

**How many:** unlimited in principle (the side file grows); one or two live per unit.

**What reads progress:**
- the job change list and tree;
- the learn screen (JP shown at 0x2B9384);
- AddJp (0x283664, battle JP and spillover);
- JobLevelJp thresholds (generaljob rows 0–19);
- Unit_BuildJobUnlockMask;
- the secondary skillset's learned bits;
- enemy units (ENTD jobs). An enemy in an extra job has no side file, so it maps to its host index, with its
  own-job abilities guaranteed as today.

**Risks:**
- Save corruption if a swap is missed, for example a crash between a swap and a save, or a menu path we don't hook.
- The side file must be keyed to the save slot and to the unit. The save slot isn't known yet (the same gap as for
  GJP option B), and units move on dismissal.
- **Shared JP** (fftivc.mechanics.sharedjp, in your list, closed source) writes JP across jobs. It could write into
  the host while a swapped job sits there; run with it off.
- Steam Cloud syncs only the game's own save files. A side file kept in the mod folder won't sync between PCs, and
  one kept beside the saves might.

**Effort:** one to two weeks plus a lot of testing. High risk. Old saves don't matter to you, which removes the
migration part.

**Recommendation:** J3 (prestige jobs on a parent's slot) first. It gives most of the variety with no save changes.
Build J5 only if you later want several jobs with fully separate progress.

## Update 2026-12-31 (after the download Regabond approved)
**GenericJobs 0.0.12** (downloaded to E:\Dev\FFT\_ref\GenericJobs-0.0.12, nothing run):
- It's dated 2026-09-27, before the Job Tree PR (merged 2026-11-07), and no later release exists.
- It has **no ffto_job_tree.uib**.
- Its generaljob.nxd has rows 20–21 (Dark Knight: Squire, Time Mage, Ninja, Arithmetician, Bard, Dancer 8; Onion
  Knight: Squire and Chemist 6), but no tree positions and no cursor neighbours.
- So the edited layout the PR needs isn't published there. It's probably in Dana's own build. A GitHub code search
  finds no copy.

**The Ivalice Chronicles Mod Studio Framework (Zodi-ark, GPL-3.0; helper/ModStudioEventSetup)** has already solved
both problems, with no layout file:
- **JobTree.cs (1.49):** the mods' jobs get boxes on Job Progress at runtime. The layouts' own "copy a box" call
  copies the first job's box for each new job, in columns to the right. The cursor neighbours are its own, and the
  view slides. The slide is per frame while the cursor moves on the tree.
- **JobRoom.cs and JobProgress.cs (1.36–1.38):** new jobs with real progress.
  - The new job's JP, total JP and level go in **slot 22**.
  - Its learned abilities go in **Mime's learned row 19**, which Mime never uses since it learns nothing.
  - For more than one new job, one job is "loaded" in that room for every unit at a time. The others' 8 bytes per
    unit are kept by the framework, swapped on every reach of a job (the 0x2B8F18 slot map, and the battle's two
    skillset readers), on both the party side and the battle side, and marked in the save's variables, so saves,
    battle restarts and in-battle saves stay right.
  - That's J5, built and tested over several of their versions.
  - Free job ids per them: 142, 143, 146–149, 155–159. We just took 142 for Sacred Rites as a skillset, not a job, so
    no clash.
- **Clash with us:** slot 22 is our GJP pool. Using their framework, or copying its method, needs GJP moved (for
  example into our own side storage) or dropped.

**What this means:**
- **Tree panels:** port the framework's runtime box copy instead of the missing uib. It's GPL-3 code, though, and our
  repo has no licence. Copying it means our mod's code becomes GPL-3 if published. Otherwise I write our own version
  from the idea alone (the layouts' copy call), which is more work and more testing.
- **More jobs:** Mod Studio Framework, used as a mod, is the existing answer for many new jobs, if you're fine
  loading it and moving GJP off slot 22.

## Built 2026-12-31: Job Tree panels for Dark Knight and Onion Knight (JobTreePanels.cs; untested)
Regabond's option A: our own code, no GPL code copied.
- **Tree patches:** adapted from cipherxof/FFTGenericJobs (MIT, credit TriggerHappy and Dana Crysalis):
  - the tree object grows 0x2FD8 → 0x3C90 and its records move to the end;
  - 38 bound and offset patches, all checked against the original bytes first (all matched this exe);
  - the node-name switch gives slots 20/21 "DarkKnight"/"OnionKnight" (rax only);
  - a panel is filled by its job;
  - confirm on Dark Knight or Onion Knight returns the unit's current job (the job screen's first page has no place
    for them);
  - their Job Help art isn't hidden.
- **The two panels:** instead of the unpublished layout, the layouts' own copy of a box (0x3FAD88; idea from Mod
  Studio Framework's job boxes) copies the Squire box twice when the tree finds its JobTree piece (0x13368D), renames
  the copies and moves them into the free top corners: Dark Knight (1628,90), Onion Knight (200,90). The game's own loop
  then finds them like its 20. No sliding view.
- **generaljob.nxd** (tools/job_tree_rows.py, from the game's table):
  - row 20 and a new row 21 hold the requirement lists (GenericJobs' values) with position code 7, so no arrows or
    level labels: no nodes exist for them;
  - cursor neighbours run both ways (Squire ← → Onion Knight, Chemist ← → Dark Knight, Archer and Black Mage up).
- **Cost and switch:** all at load or tree build, nothing per frame. Tests\nojobtree.txt turns it off.
- **Coexistence:** WotL Restoration hooks the job list, JP and unlock code, not these tree functions. The byte checks
  leave everything off if anything differs.
- **Unknowns for the test:**
  - The copies may show the Squire figure until filled.
  - The panels' place in the layer's draw order.
  - Row 21's JP thresholds now exist (standard table) where the game had none.

## Job Tree requirements vs our unlock changes (static check, 2026-12-31; nothing built)
**What reads what:**
- **The real unlock is JobNeedLevel.** Unit_BuildJobUnlockMask uses g_JobNeedLevelRows, which JobNeedLevelData.xml
  edits. The job list's locked/unlocked state comes from that mask, so the job change itself already follows our chains.
- **The Job Tree reads generaljob.nxd only** (JobTree_RefreshAddon reads one row per panel). That covers its
  requirement arrows, their lit/unlit state and the "Lv. n" boards. I found no other screen that prints requirements.
- **So the tree still shows the vanilla chains.** That's true with our own generaljob.nxd (built from the stock table)
  and with Antidote's (Antidote's own chains).

**Arrows are fixed layout pieces.** The layout holds 41 Line* nodes: 30 named arrows (`Line<required><job>`, or
`Line<job>Lv02` for Squire/Chemist's two-branch arrows) and 11 shape pieces. The tree wires an arrow by name and skips
one that doesn't exist. An arrow that is no longer referenced stays drawn in its resting look.
- Position code 7 (used for Dark Knight and Onion Knight) makes no name match. The requirement is kept for the lock
  state, with no arrow and no board, so nothing else is overwritten.

**Enforced unlocks vs what the tree shows (our JobNeedLevelData over the stock rows):**

| Job | Game enforces | Tree shows |
|---|---|---|
| Monk | Knight 2 | Knight 3 |
| Time Mage | Black 2 | Black 3 |
| Summoner | Black 2, Time 2 | Time 3 |
| Thief | Archer 2 | Archer 3 |
| Orator | White 2, Mystic 2 | Mystic 3 |
| Mystic | White 2 | White 3 |
| Geomancer | Monk 3 | Monk 4 |
| Dragoon | Knight 2, Thief 2 | Thief 4 |
| Samurai | Knight 2, Archer 2, Monk 2 | Knight 4, Monk 5, Dragoon 2 |
| Ninja | Archer 2, Monk 2, Thief 2, **Geomancer 2** | Archer 4, Thief 5, Geomancer 2 |
| Arithmetician | White 4, Black 4, Time 4, Summoner 3, Mystic 3 | White 5, Black 5, Time 4, Mystic 4 |
| Bard / Dancer | Orator 3, Geomancer 3 | Summoner 5 + Orator 5 / Geomancer 5 + Dragoon 5 |
| Mime | Squire 5, Chemist 5, Summoner 4, Orator 4, Geomancer 4, Dragoon 4 | the same jobs at 8 / 8 / 5 / 5 / 5 / 5 |

Squire, Chemist, Knight, Archer, White Mage and Black Mage already match.
- Note on Ninja: our XML leaves the stock **Geomancer 2** in place (it sets only Archer, Monk and Thief). If Ninja was
  meant to be Archer 2 / Monk 2 / Thief 2 only, the XML needs `<Geomancer>0</Geomancer>`.
- **Arrows the new chains need but the layout lacks (8):** Black→Summoner, White→Orator, Knight→Dragoon,
  Archer→Samurai, Monk→Ninja, Summoner→Arithmetician, Geomancer→Bard, Orator→Dancer.
- **Arrows still drawn for requirements we removed (3):** Dragoon→Samurai, Summoner→Bard, Dragoon→Dancer.
- **Dark Knight / Onion Knight rules:**
  - The stock rule for Dark Knight (job 160, bit 0x8) is story stage 20 or later plus every ability learned in Knight
    (76) and Black Mage (80). The ids are at 0x71EA38 and read (76, 80) here.
  - WotL Restoration hooks unlocks ("UnitUnlocks", "OnionKnightMastered"), so its exact gate can't be read from strings.
  - Onion Knight's level is mastered jobs + 1 (Job_LearnAbilityByMenu).
  - **So the Dark Knight list I shipped (Knight / Black / Geomancer / Dragoon / Samurai / Ninja 8) is GenericJobs'
    own rule, not the one our setup enforces.** Onion Knight's Squire 6 / Chemist 6 is WotL's original rule and
    probably right.

**Fix proposal (numbered; not built):**
1. **Requirement lists (data only, small):** tools/job_tree_rows.py rewrites generaljob rows 1–19 from the enforced
   JobNeedLevel rows.
   - Pairs that have an arrow keep its stock position code, so the arrow and its board show the new level and light
     correctly.
   - New pairs get code 7: they count for lock state, with no arrow and no board.
   - Dark Knight row 20 becomes Knight 8 + Black Mage 8 (closest to "everything learned"). Onion Knight stays
     Squire 6 + Chemist 6.
2. **Hide the 3 obsolete arrows:** once, when the tree is built, look each one up by name (the same lookup the game
   uses) and clear its visible flag. Same cost as the panel copies: one-time, nothing per frame.
3. **The 8 missing arrows:**
   - Arrows are made of straight and elbow pieces that fit fixed spots, so copying a whole arrow rarely fits.
   - Option a: build each one from the shape pieces (LineLeft, LineBottom, LineBottomLeft…) with the same box-copy,
     move and size calls. That's per-arrow geometry work, about a day for all 8.
   - Option b: copy only the level board ("Lv. 2") beside the panel, with no line.
   - Option c: leave them out.
   - Recommendation: a later, after 1 and 2 are tested.
4. **Dark Knight / Onion Knight arrows:** their requirements sit across the whole board (6 jobs for Dark Knight), so
   arrows would cross other panels. I recommend none, with lock state only, unless a short line to one parent is wanted.
5. **Ninja:** decide whether Geomancer 2 stays (see above).

**Built 2026-12-31 (fixes 1 and 2; untested):**
- tools/job_tree_rows.py now writes rows 1–19 from the enforced unlocks. Arrows keep their stock code; the 8 new pairs
  got code 7 (now their arrows' codes, see below). Dark Knight row 20 is Knight 8 + Black Mage 8 (the stock rule is assumed; WotL's own isn't readable from
  its data). Ninja is kept as enforced (with Geomancer 2).
- JobTreePanels.cs hides the 3 stale arrows once at tree build (visible byte cleared and moved off the board).
  Tests\nostalearrows.txt turns that part off. NEXT_TEST_RUN check 18.

**The 8 missing arrows: built and seen in game 2026-12-31 (option 3a):**
- JobTreePanels.cs copies a stock arrow of the wanted shape for each (the shapes are separate pieces the arrows refer
  to, so a copy keeps the shape), renames it to the name the tree looks up, then places, sizes and, where needed, turns
  it (scale and rotation about the centre, as the stock Geomancer arrows do). Same box copy as the two panels; once at
  tree build, nothing per frame. Tests\nonewarrows.txt turns it off (the "Lv." boards then show without lines).
- Routes (tools/job_tree_arrows.py lays them out from the stock layout and draws a preview):
  1. Black → Summoner: round the right of Time, into Summoner's right (board right of Black).
  2. White → Orator: round the left of Mystic, into Orator's left (board left of White).
  3. Knight → Dragoon: down past Monk and Dancer, into Dragoon's right (shares Knight's bottom "Lv. 2").
  4. Monk → Ninja: down, into Ninja's right above Geomancer's arrow (board left of Monk).
  5. Archer → Samurai: two pieces. "LineArcherLv02" runs from Archer to under Knight's base; "LineArcherSamurai"
     carries on round into Samurai's right. Row 14 lists Archer twice, the second with code 5, so the tree lights the
     "Line<job>Lv<level>" piece too (the stock Squire/Chemist two-branch naming). Boards shared at Lv. 2.
  6. Summoner → Arithmetician: up beside Summoner, into Arithmetician's right under Time's arrow (board left).
  7. Geomancer → Bard: over the middle row, into Bard's top (board above Geomancer).
  8. Orator → Dancer: straight left into Dancer's right (board left of Orator).
- tools/job_tree_rows.py gives these pairs their side codes (NEW_ARROWS) instead of 7.
- Bard / Dancer: the layout's 'Bard' / 'Dancer' states hide the other sex's stock arrows by name; ours aren't in them,
  so the panel fill (the same record, job 91 or 92) moves the other one off the board. With WotL Restoration both sexes
  get one "Performer" panel on Bard's spot, so 7 shows and 8 stays hidden.
- Seen in game: a man (Black Mage, Samurai hover) and a woman (Samurai, Performer hover): every arrow drawn where
  planned, lit with its requirement, boards right. Lines cross in the middle (Geomancer → Bard and Orator → Dancer
  over the Mime and Samurai lines; Monk → Ninja over Knight → Dragoon); no bridge pieces yet.

**Correction 2026-12-31 (Dark Knight):**
- The exe's unlock table already has rows for the two hidden jobs:
  - row 19 (Dark Knight): Geomancer, Dragoon, Samurai and Ninja 8;
  - row 20 (Onion Knight): Squire 6 + Chemist 6.
- The stock code also adds story stage 20 and every Knight and Black Mage ability learned.
- The stock loop reads only rows 0–18; WotL Restoration presumably reads these two.
- v2.3's JobNeedLevelData.xml set the same values explicitly; the v2.4 rewrite (only edited fields) dropped Ids 19/20,
  so the stock values stand.
- Tree row 20 is back to Knight, Black Mage, Geomancer, Dragoon, Samurai and Ninja 8 (Knight/Black Mage meaning
  "all learned").

**Regabond's original docs on job requirements (searched 2026-12-31):**
- The patch-notes .docx files, the XML Changes .xlsx, Change Log, Pending Changes and the Nexus zip say nothing about
  requirements.
- legacy/.../Stats2.xlsx has a "Job Requirements" sheet: a generaljob (tree) table draft, Feb 2026, no comments.
- v2.3's shipped JobNeedLevelData.xml is the clearest statement of intent. It sets Ninja = Archer 2, Monk 2, Thief 2,
  **Geomancer 2** explicitly, so Geomancer 2 is intended.

## Prestige plan (J3) for Regabond's 6 jobs (2026-12-31; plan only, nothing built)
**How J3 works:**
- A prestige job is a new job row (free job ids 142, 143, 146–149, 155–159) that maps to its parent's progress slot
  through a Job_IdToIndex hook. It shares the parent's level, JP and learned bits.
- Learned bits follow the slot **position**, so the prestige skillset puts its abilities only in positions the parent
  leaves empty. Any position 0–15 works for actions: stock Black Mage and Summoner fill all 16, and our Chemist uses
  0–14. Positions 16–21 are for reaction, support and movement abilities.
- Free positions counted from the exe's skillset table (0x67E210, 25 bytes a set) with our JobCommandData.xml on top:

| Parent | Free action positions | Free R/S/M positions |
|---|---|---|
| Squire | 5–15 (11) | none |
| Chemist | 15 | 21 |
| Knight | 9–15 (7) | 20, 21 |
| Archer | 5–15 (11) | 21 |
| Monk | 9–15 (7) | 21 |
| White / Black / Summoner | none | 18–21 |
| Time Mage | 12–15 (4) | 21 |
| Thief | 7, 9–15 (8) | none |
| Orator | 10–15 (6) | 20, 21 |
| Mystic | 15 | 20, 21 |
| **Geomancer** | **12–15 (4)** | **21** |
| Dragoon | 6–15 (10) | 19–21 |
| Samurai | 10–15 (6) | 21 |
| Ninja | 4–15 (12) | 20, 21 |
| Arithmetician | 8–15 (8) | 21 |
| Bard / Dancer (Performer) | 11–15 (5) | none |
| **Mime** | **all 22 (Mime learns nothing)** | all |

**Proposed placement (no two jobs share a parent, so no conflicts):**

| Prestige job | Skillset (actions) | Parent: positions | Unlock (proposal) |
|---|---|---|---|
| Holy Knight | Holy Sword: Judgment Blade, Cleansing Strike, Northswain's Strike, Hallowed Bolt, Divine Ruination, Chant (6) | Knight 9–14 | Knight 5 + White Mage 4 |
| Divine Knight | Unyielding Blade: Crush Armor / Helm / Weapon / Accessory (4) | Monk 9–12 | Monk 5 + Knight 4 |
| Machinist | Aimed Shot (ours): Leg Shot, Arm Shot, Seal Evil, Salve, Tailwind (5) | Archer 5–9 | Archer 5 + Chemist 3 |
| Skyseer / Netherseer | Sky Mantra (6) + Nether Mantra (6) | Geomancer (your pick): only 12–15 + 21 free | Geomancer 5 + Mystic 4 |
| Templar | Spellblade: 15 status blades | Mime's row 0–14 (+ R/S/M free) | Knight 5 + Time Mage 4 |
| Sacred Blade | Sacred Rites 142: Death, Steal Heart, Disbelief, Hesitation, Poison (5) | Thief 7, 9–12 | Black Mage 5 + Thief 4 |

**Notes and choices:**
- **Geomancer and the seers:** the 12 mantra actions don't fit in 4 action positions. Options:
  - **(a)** one combined "Seer" job with 4 picks (e.g. Heaven's Wrath, Hell's Wrath, Celestial Void, Corporeal Void)
    plus 1 R/S/M;
  - **(b)** Skyseer on Geomancer (4 picks) and Netherseer on a roomier parent (Ninja 12, Dragoon 10, Arithmetician 8);
  - **(c)** move Geomancy's own abilities. Not recommended: it breaks learned bits in existing saves.
- **Templar on Mime's row:** Mime learns nothing, so its learned row and its 22 positions are free. That makes Templar
  almost a full job of its own.
  - The catch: Templar's JP and level are Mime's, so playing Templar levels Mime. No unlock requires Mime, so nothing
    else changes.
  - Fallback: 12 trimmed Spellblade spells on Ninja.
- **Sacred Blade:**
  - The old idea (J2, the freed Dancer slot) doesn't work: since the 2.9.11 Performer merge, women use job 92 as
    Performer, so slot 18 isn't free.
  - On Thief it gets its 5 actions. Its 3 R/S/M (Magick Counter, Swiftspell, Movement +1) already exist on Black Mage,
    Time Mage and Squire, so they're dropped.
  - Dragoon is the alternative if all 8 are wanted (10 + 3 free).
- **Gear:** each job copies its story job's equipment within gear_rules.md (knight swords are two-handed only):
  - Holy Knight, Divine Knight and Templar: swords, knight swords, shields, heavy armor;
  - Machinist: guns, hats, clothes;
  - Seers: Geomancer's gear plus robes;
  - Sacred Blade keeps job 33's V1 row.
- **Story abilities need JP costs:** AbilityData JP cost and learn rate must be set, because the story-only ones
  aren't priced for buying.
- **Build pieces:**
  - new job rows, text and skillsets;
  - hooks: Job_IdToIndex (prestige → parent slot), the job list (show when unlocked), the unlock rule and the sprite
    (see below);
  - no Job Tree panels at first (later, the same box-copy as Dark Knight and Onion Knight could add them).
  - About 2–3 days for all six, untested until a game run.

## Can a prestige job have its own sprite or colours? (static research, 2026-12-31)
**How the game picks a look:**
- **Sprite number:** a generic unit's sprite number isn't stored. About ten places compute it as job × 2 − 0x34 (+1
  for women) (GenericUnitSpriteNumberFromJob).
  - The sprite tables stop at sprite 169, so a new job id (142 and up gives 230+) must be mapped. One hook at those
    sites gives a prestige job any existing sprite number: the parent's by default.
- **Colours:**
  - In the HD build, the HD sheet gives the shape. The colours come from the first 0x200 bytes (the palettes) of that
    sprite number's classic file (EnhancedDrawsHdSheetsWithTheClassicFilePalette, HdSheetFromSlotColoursFromRecord).
  - Generic looks (sprites 96–133, and the Dark Knight / Onion Knight pairs 159–162) pick their palette row from the
    unit (team colours, 5 rows). Other looks use a fixed character palette (BattlePaletteSourceByLookRange).
- **Dark Knight / Onion Knight (WotL, GenericJobs):** their sprites 159–162 are already in the game: HD sheets 1110+
  and classic files 880–883 from the handheld edition. The mods only expose them; they didn't make art.
- **Battle limit:** only 10 distinct looks draw correctly in a battle (OnlyTenDistinctLooksDrawCorrectly). A prestige
  job with its own look takes one more of those 10.

**The three routes:**
1. **Recolour the parent's sheet: feasible, recommended.**
   - Give each prestige job a spare sprite pair (e.g. 88/89–94/95, 156/157, 164–169: free numbers whose table rows are
     unused or point at handheld files). Point its HD sheet entry at the parent's sheet and its classic file at a new
     palette file: a copy of the parent's .spr with recoloured palettes, for example a gold-trimmed Holy Knight.
   - Include the pair in the team-colour branch (a one-time patch), so allies and enemies still differ.
   - Both genders work: one number each.
   - It looks exactly as good as the parent in HD, just different colours.
   - Cost: about 1 day of code, plus palette editing (16 colours × 5 team rows per gender per job).
   - Risk: whether the mod loader can add a classic file at a spare number needs a check before building.
2. **Use the story character's sheet (Agrias's Holy Knight and so on): possible, not recommended.**
   - Cheap, one mapping.
   - But each sheet is one person (face and hair), so every Holy Knight looks like Agrias, and only one gender exists
     (Agrias, Meliadoul, Rapha female; Mustadio, Beowulf, Orlandeau, Marach male). The other gender keeps the parent's
     sprite.
   - It also uses the character palette (no team colours), and the portrait comes from the sprite number (Agrias's
     face) unless that is remapped too.
3. **A new sheet: not practical without an artist.**
   - HD sheets are hand-painted frames for every pose, times two genders, plus classic art for the palette file.
   - Weeks of art per job. Porting tools (the Sprite Porter mod) still need source art.

The Mod Studio Framework's handling of colours for its own jobs isn't in the files I have from it, so nothing from it
is used here.

## Dark Knight / Onion Knight requirements: where the gates live (research, 2026-12-31; build waits for Regabond's pick)
Everything is in **Unit_BuildJobUnlockMask (0x348684)**. Its result is recomputed whenever the job screens build a
party record.
- **Row loop:** `mov r15d, 0x13` at 0x3486F8 (count byte at 0x3486FA). It checks 19 rows (Chemist..Mime), and the
  bits run 0x400000 >> n. With a count of 21 (0x15) it also checks row 19 (bit 0x8, Dark Knight) and row 20 (bit 0x4,
  Onion Knight).
  - In the stock game the two bits are never set by the loop. So WotL Restoration (or GenericJobs) must raise this count
    or hook the function: its strings name UnitUnlocks / OnionKnightMastered. Its code can't be read here.
- **Story gate and "all abilities learned" check:** they sit at the tail, 0x348774:
  `cmp r12d, 0x14; jl 0x348806` (41 83 FC 14 0F 8C 88 00 00 00).
  - r12 is the story stage. Below 20, the code jumps to `and ebx, 0xFFFFFFF7`, which clears Dark Knight's bit.
  - From 20 on it loops over the two job ids at 0x71EA38 (76 Knight, 80 Black Mage). Each job's 24 skillset entries
    (from Skillset_BuildAbilityList) must be learned, else the same clear runs.
  - Onion Knight (0x4) has no extra gate; only its row.
- **Safe patch (proposal):**
  1. Byte-check both sites. If the loop count is already 0x15 (WotL's doing), leave it; if it's 0x13, write 0x15.
  2. Replace the 10 bytes at 0x348774 with `jmp 0x348809` (E9 + rel32, then 5 nops). That skips the story gate and the
     ability check, so only the rows count.
  3. If either site doesn't match (for example another mod replaced the function), leave everything off and log it.
  4. A Tests switch (Tests\nodkgate.txt) turns it off. It's one-time; nothing runs per frame.
  - Caveat: if WotL replaces the whole function instead of calling the original, our patch won't apply. The log will
    say so, and the test run shows it.
- **Rows:** JobNeedLevelData.xml Id 19 = Dark Knight, Id 20 = Onion Knight (Id n is job index n + 1; Id max 21; the
  loader's fields include DarkKnight / OnionKnight). Set Regabond's pick there, zeroing every other job in those rows,
  because the stock rows already hold Geomancer / Dragoon / Samurai / Ninja 8 and Squire / Chemist 6.
- **Tree sync:** tools/job_tree_rows.py would read Ids 19 and 20 from the XML for tree rows 20 and 21, so the lists
  follow the data like rows 1–19 do.

**Seer decision (Regabond, 2026-12-31 07:30):**
- One combined Seer job on **Arithmetician**, with 4 abilities from each Mantra. Arithmetician's free action positions
  8–15 hold exactly 8 abilities; position 21 is also free.
- Proposed picks, each job's damage spells plus its void spell:
  - Sky Mantra: Heaven's Wrath, Adamantine Blade, Maelstrom, Celestial Void;
  - Nether Mantra: Hell's Wrath, Nether Blade, Nether Maelstrom, Corporeal Void;
  - dropped: Ashura, Nether Ashura, Divinity, Impiety.
- Proposed unlock: Arithmetician 4 + Mystic 4.
- Geomancer stays as it is.

**Regabond, 2026-12-31 07:33:**
- **Unlocks raised to 6 + 6:** Holy Knight = Knight 6 + White Mage 6; Divine Knight = Monk 6 + Knight 6; Machinist =
  Archer 6 + Chemist 6.
- **Templar dropped.** Some Spellblade spells move onto existing jobs instead.
  - The 15 are Blind, Syphon, Drain, Faith, Doubt, Zombie, Silence, Berserk, Chicken, Confuse, Dispel, Disable, Sleep,
    Break and Vengeance.
  - Most are sword-range copies of Mystic's spells (Umbra = Blind, Invigoration = Drain, Belief = Faith, Disbelief,
    Corruption, Quiescence, Fervor, Trepidation, Delirium, Harmony, Hesitation, Repose, Induration). The ones Mystic
    doesn't cover are Syphon (MP drain at sword range) and Vengeance.
  - Free action positions left after the prestige placements: Samurai 10–15 (6), Dragoon 6–15 (10), Ninja 4–15 (12),
    Squire 5–15 (11), Orator 10–15 (6), Knight 15 (1), Monk 13–15 (3), Thief 13–15 (3), Archer 10–15 (6).
  - Proposal: Samurai, a sword job, takes 4–6 of them: Syphon, Drain, Silence, Sleep, Break, Vengeance. Or Dragoon
    takes them if Samurai should stay as it is.
- **Mime's row is free again** (it was Templar's). It's kept for a later full job.

**Spellblade onto existing jobs: options (proposal, 2026-12-31):**
- **Facts:**
  - The 15 abilities are ids 234–247 and 256. Our AbilityData already prices them: Blind 20, Syphon 40, Drain 80,
    Faith 80, Doubt 80, Zombie 60, Silence 40, Berserk 80, Chicken 200, Confuse 80, Dispel 120, Disable 20, Sleep 70,
    Break 120, Vengeance 240.
  - They hit at weapon range using MA. Only Drain and Syphon restore anything, to the user, so the healing target isn't
    affected.
  - The formula pass keeps their formula ids. No new formulas are needed.
  - Vengeance is already in WotL's Dark Knight set (224).
- **Options:**
  1. **Samurai, positions 10–15 (recommended):** Syphon, Drain, Silence, Sleep, Break, plus Dispel. A sword job that
     already scales on MA (Iaido), so the spells hit properly. Fills Samurai's free actions.
  2. **Split by theme:**
     - Samurai: Syphon, Drain, Break (10–12);
     - Ninja: Blind, Silence, Sleep (4–6; fast status opener);
     - Knight 15: Dispel.
     Spreads them out. Ninja's MA is low, so its status spells land less often.
  3. **Orator 10–15:** Silence, Sleep, Confuse, Berserk, Faith, Doubt, the "talking down" status kit; plus Samurai
     Syphon and Drain. It overlaps Mystic most.
  4. **Smallest:** Samurai takes only the two Mystic doesn't cover, Syphon and Drain, plus Break (10–12). Everything
     else stays Mystic's.
- **Left out of every option:**
  - Chicken (200 JP; it changes Brave, which our Brave system governs);
  - Zombie;
  - Vengeance (Dark Knight has it).

**Sacred Blade (Regabond, 2026-12-31):** stays on Thief, 5 actions (positions 7, 9–12), no R/S/M of its own.

**Spellblade on Dark Knight? (check, 2026-12-31):**
- **Dark Knight's kit:** it's skillset 224, in the exe's special block (0x67F340), with names from WotL's text.
  - Actions: Sanguine Sword (absorb HP), Infernal Strike (absorb MP), Crushing Blow, Abyssal Blade, Unholy Sacrifice.
  - Support/reaction/movement: HP Boost, Vehemence, Movement +3, Jump +3.
- **Free positions:** 5–15 (11 actions) and 20–21. Dark Knight has its own progress slot (20), so it shares nothing.
- **Overlap:** Sanguine Sword already is Drain and Infernal Strike already is Syphon, so those two shouldn't go on
  Dark Knight.
- **Stats:** Dark Knight's row has PA 140, MA 80 (Samurai PA 128, MA 90; Mystic MA 120). Spellblade scales on MA, so
  its status spells land a bit less often on Dark Knight than on Samurai. Dark Knight is still a fair fit.
- **How it would be built:** skillset 224 is past the loader's Id limit (175), so it's written at load, after
  checking that those positions are empty. WotL only uses positions 0–4 and 16–19.

**Built 2026-12-31: prestige stage A + B1 (untested, inert in play).**
- PrestigeJobs.cs writes skillsets 77–81 and job rows 142, 143 and 146–148 (copies of the parent's row, with its own
  skillset and the story job's gear).
- It replaces Job_IdToIndex (0x2B8F18, after a byte check) with the same mapping plus prestige job → parent slot. That
  part fails safe: if WotL or another mod has hooked that function, it's left off and logged.
- Nothing has these jobs yet. Still to build:
  - **B2:** the job list with a second page on the job screen (adapting FFTGenericJobs' paging, MIT) and the 24-entry
    list buffers;
  - **B3:** the unlock rule (6 + 6, 6 + 6, 6 + 6, Black Mage 5 + Thief 4, Arithmetician 4 + Mystic 4);
  - **B4:** the sprite number and recolour (palette-file check first);
  - **B5:** text (job and skillset names).

### Bridges at the crossings: built and seen in game 2026-12-31

Where our arrows cross other lines the tree now has the game's own bridges. The stock layout has two, "Cross" and
"Cross2", where the Samurai lines pass under Geomancer -> Mime: a 6 x 14 dark box drawn over the lower line, across the
upper one, so the lower line breaks either side of it. JobTreePanels.cs copies that piece for each of our 18 crossings and
puts each copy in the arrow layer right after the lower line (turned a quarter where the lower line runs across).
`tools/job_tree_arrows.py` finds the crossings and prints the table: the layer draws its list from the file's last piece
to its first, so the line drawn first is the lower one; the script reproduces the two stock Cross places exactly.

- The 7 bridges on Geomancer -> Bard and the 7 on Orator -> Dancer show and hide with that arrow (the Bard / Dancer
  record decides, as for the arrows).
- Seen on Ramza's tree (WotL's one Performer panel): dark breaks where Geomancer -> Bard passes over the lit Samurai
  lines, the Mime lines, White -> Orator and Mystic -> Orator; Archer -> Samurai breaks under Geomancer -> Mime; no stray
  breaks on the hidden Orator -> Dancer row. Grey over grey the break is faint, as the stock ones are.
- `Tests\nonewarrows.txt` drops the bridges with the new arrows.
