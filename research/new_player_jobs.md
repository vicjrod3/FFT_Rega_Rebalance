# More jobs for the player's generics (research, 2026-12-31; nothing built)

Regabond: open up more jobs the player's generics can expand into, maybe by reusing story jobs (Sacred Blade, Holy
Knight, Arc Knight, Sky Pirate and so on).

Sources: research/jp_pool.md, research/performer_rework.md, research/gender_locks.md and skeewirt/fft-tic-reference
(CC BY 4.0): PerJobSlotStateLayouts, Unit_QueueJobAbilitiesToLearn, the JP-slot map 0x2B8F18.

## The real limits
- **Progress slots:** every unit has 23 job slots (learned bits, level nibble, JP and total JP) in the save record,
  the party-menu copy and the battle unit. They all move together, 0x2E bytes of JP words.
  - **0–19:** the 20 generic jobs, 74 Squire … 93 Mime.
  - **20–21:** Dark Knight and Onion Knight (160/161). WotL Restoration uses them, and they can hold data even in a
    stock save.
  - **22:** never mapped by the game, but **ours**: the GJP pool (research/jp_pool.md).
  - **Freed by our Performer merge:** slot 18 (job 92, Dancer). Performer is job 91 for both genders, and 92 is now
    refused to everyone. **That's the only free slot.**
  - Every non-generic job maps to slot 0 (0x2B8F18). That's why story characters' special jobs have no progress of
    their own.
- **Mod Studio Framework's one extra job:** not confirmed from anything I may read; their loader source has a no-AI
  notice. I'd treat it as unknown and check it only through their public docs.
- **Job level thresholds:** the generaljob NXD rows 0–19 only. A slot past 19 reads garbage for its level (that's
  why 20+ needs care).
- **Job Tree (UI):** fixed panel positions for the 20 generics. Bard and Dancer share one panel that JobList_Build
  swaps by gender, so a unit's list must hold exactly one of 91/92.
  - A new job on 92 has **no panel of its own** unless the Job Tree layout code is changed. That's the biggest single
    cost of every option.
- **Unlock rules:** JobNeedLevelData.xml (data) has one row per generic, with the levels needed in other jobs.
- **Sprites:** generic sprites are computed from the job (male = 2 × job − 0x34, female + 1). Only jobs 74–93 have
  generic sheets.
  - Job 92's male slot (132) is empty and its female slot (133) is the Dancer.
  - A story job (Holy Knight, Sky Pirate and so on) has only its character's sprite. A generic in it would look like
    Agrias or Balthier, or fall back to a broken look, so story jobs can't simply be handed to generics.
- **Skillsets:** fully reusable by any job. The JobCommand rows just list ability ids. Holy Sword (needs a sword),
  Aimed Shot (a gun), Sky Mantra and the rest would work on a generic, within those weapon needs.
- **Gender:** the exe refuses 91 to women and 92 to men by fixed id in eight places (BardDancerRefusedBySex). Our
  Performer patch already changed those places. A new 92 job must be allowed for both genders there.

## Options (cheapest first)
- **J1: "Prestige" jobs that share a parent's slot.** A new job id maps to the slot of the job it grows out of
  (0x2B8F18 hook): for example, Holy Knight shares the Knight's level and JP.
  - It uses the parent's sprite (the Knight look) and has its own skillset, equipment and stats.
  - No save change.
  - Needs: the slot-map hook, a way to pick it (Job Tree: a second panel, or the parent's panel switching when a
    condition is met), and the job's name and description text.
  - The catch: it's "Knight, mastered" more than a separate job. Its JP is the Knight's.
- **J2: The freed Dancer slot (92 / slot 18) as a full new job.** It has its own progress and its own unlock row
  (JobNeedLevelData).
  - Art: copy an existing generic sheet into sprite slots 132/133 (a file replacement), or reuse the Dancer for
    women and a copy for men.
  - Code: allow 92 for both genders in the eight checks, and give it a Job Tree panel (the hard part).
  - One job, real progress, no save risk (slot 18 already exists in every save).
- **J3: J2 plus J1.** The one free slot becomes a real job, and each "prestige" line shares its parent.
- **J4: A code-hooked extra job with its own storage.** It needs more than 23 slots: a save-format extension or our
  own side file per save.
  - High risk: every copy (save, menu, battle) moves 23 slots, and recruits, dismissal and death need handling.
  - Not recommended.

## Candidates (skillset reused from the story job, generic look)
| Job | Skillset reused | Look | Proposed unlock (JobNeedLevelData) | Option |
|---|---|---|---|---|
| Sacred Blade | Sacred Rites (142, ours) | Black Mage or Thief copy | Black Mage 5, Thief 4 | J2 (its own slot) |
| Holy Knight | Holy Sword (swords) | Knight | Knight 6, White Mage 4 | J1 (Knight) |
| Divine Knight | Unyielding Blade (break gear) | Knight | Knight 5, Mystic 4 | J1 (Knight) |
| Machinist | Aimed Shot (guns) | Archer | Archer 5, Chemist 4 | J1 (Archer) |
| Sky Pirate | Steal plus | Thief | Thief 6, Ninja 3 | J1 (Thief) |
| Skyseer | Sky Mantra | Mystic | Mystic 5, Geomancer 4 | J1 (Mystic) |
| Templar | Spellblade | Knight | Knight 5, Mystic 5 | J1 (Knight) |

Each needs a name and description, the command name if new (text), equipment, stats and an innate, all data. The
code parts are the slot map (J1) and the gender and panel work (J2).

## Recommendation
**J1 first, for two or three prestige jobs** (Holy Knight, Machinist, Sky Pirate). It adds jobs without touching the
save or needing new art, and the story skillsets come along whole.

**J2 next,** for one full new job (Sacred Blade fits, since it already exists) once the Job Tree panel question is
solved. Before either, read the Job Tree's panel layout (JobList_Build and the screen's panel table): how a
second panel could be added or a panel swapped is the real gate for both.
