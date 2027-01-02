# Job magick evasion (Regabond 2027-01-02)

**Built and on** (FFT.Regabonds.Rebalance/JobMagickEvasion.txt). Regabond's values (2027-01-02), below. Monsters stay 0 until
the monster review (research/monster_review.md).

## How it works

- The game's magick evasion check (0x306D70) rolls four slots: accessory, right hand, left hand and class. For magick
  it fills the first three and leaves the class slot (0x7B0784) at 0. EvasionHooks puts the defender's job value there,
  in the same step that adds item magick evasion (after the gather and its "caster invisible" clear, before the
  status step).
- So it follows the game's own rules: no facing step on the magick path (counts from every side), only for abilities
  with the evadable flag, cleared by Sleep, Stop, Disable, Confusion, Charging and Performing, capped at 80%.
- The hit forecast and the enemy AI read the same roll (Formula_EvadeRoll scales the shown hit by each slot), so both
  see it with no extra code. A miss by this slot uses the game's class-slot reason (4).
- Status screens: the job M-Ev cell is always written as 0 by three fills (no unit field behind it). JobMEvDisplay
  writes the job's value after each: PartyUnit_FillFromWork (party record +0x4E), PartyUnit_FillFromWorkRecord
  (battle roster copies) and the battle stats block (word 0x1407832FE). Not hooked while every job is 0.
- Tests\nojobmev.txt turns it off. Job descriptions end with "Magick evasion N%." (tools/job_mev_text.py).

## Values (Regabond's, 2027-01-02)

Squire 5, Chemist 5, Knight 0, Archer 0, Monk 10, White Mage 15, Black Mage 10, Time Mage 10, Summoner 10, Thief 0,
Orator 10, Mystic 30, Geomancer 10, Dragoon 0, Samurai 10, Ninja 0, Arithmetician 5, Performer 15, Mime 10,
Dark Knight 10, Onion Knight 5.

Story and prestige jobs copy their base job (the mapping is the comment on each line of JobMagickEvasion.txt): Ramza and
Delita's and Argath's Squires as Squire; Holy, Ark, Rune, White, Templar, Sword Saint, Soldier knights as Knight; Fell
Knight as Dark Knight; Princess, Celebrant and Clerics as White Mage; Astrologer as Time Mage; Sorcerer as Black Mage;
Machinists as Archer; Skyseer and Netherseer as Mystic (flag: 30 on story enemies); Divine Knight as Monk (its prestige
base); Sacred Blade and Nightblade as Thief; Assassins as Ninja; Dragonkin as Dragoon; prestige Seer as Arithmetician.
Lucavi and the Holy Dragon count as monsters (0 for now).

## First proposal (superseded)


Rule: casters, who have the lowest physical evasion (20), get the most; physical fighters, who have 30-50 C-Ev, get 0.
A job's C-Ev + M-Ev stays at 50 or below (Ninja's 50 C-Ev is the ceiling).

| # | Job | C-Ev now | Proposed M-Ev | Why |
|---|---|---|---|---|
| 1 | Squire | 25 | 5 | all-rounder, a little of everything |
| 2 | Chemist | 20 | 10 | support, no armor |
| 3 | Knight | 30 | 0 | heavy fighter; armor HP is its defence |
| 4 | Archer | 30 | 0 | physical |
| 5 | Monk | 40 | 0 | already high C-Ev |
| 6 | White Mage | 20 | 20 | caster |
| 7 | Black Mage | 20 | 20 | caster |
| 8 | Time Mage | 20 | 20 | caster |
| 9 | Summoner | 20 | 20 | caster |
| 10 | Thief | 45 | 0 | high physical dodge |
| 11 | Orator | 25 | 10 | support |
| 12 | Mystic | 25 | 25 | the mystic-type job: highest M-Ev |
| 13 | Geomancer | 30 | 10 | nature magick, half fighter |
| 14 | Dragoon | 35 | 0 | physical |
| 15 | Samurai | 40 | 5 | spirit from Iaido, small |
| 16 | Ninja | 50 | 0 | already the most evasive |
| 17 | Arithmetician | 20 | 15 | caster, fragile |
| 18 | Performer (Bard and Dancer merged) | 20 | 10 | support |
| 19 | Mime | 20 | 10 | copies spells |
| 20 | Dark Knight | stock | 10 | the low-Faith knight shrugs off magick |
| 21 | Onion Knight | stock | 5 | all-rounder like Squire |
| 22 | Story and prestige jobs | - | as their base job | e.g. Ramza's Squire 5 |
| 23 | Monsters | - | 0 | a later pass if wanted (ghosts, Mindflayers) |
