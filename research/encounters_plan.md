# Plan: story battles, random encounters and bosses (2026-12-24, plan only, nothing built)

Regabond's list item 7. Pillars it answers to (DESIGN.md): 1 scaling and variety, 2 Normal and Hard both playable,
3 fights 2-3× vanilla with small numbers, 4 permadeath relief, 5 items as progression and loot, 6 bosses scale with new
mechanics, 7 fresh monsters. Earlier research it builds on: research/encounters.md (where levels live, the three
level options already built, default off), research/enhanced_encounters.md (objectives, loot), SpawnData/monster HP
work (DESIGN.md "Monster HP"), the Harder Story Battles and Enhanced Encounters Ch4 survey (numbers and ideas only;
credit if anything is used).

## 1. Where we stand
- **Levels:** Story / Random enemy level (Vanilla, +2, +4, +6) and Boss level bonus (+0, +3, +6) exist as options,
  all off. They edit the ENTD files' level byte (fixed level +N; 254 and 100+N follow the party). Vanilla story
  battles are mostly **fixed** levels (711 fixed generics vs 332 that follow the party), so a player who grinds
  out-levels them, and a player who rushes is under-levelled for the fixed ones.
- **Stats:** monsters' HP refitted (SpawnData row 3, families' multipliers); human enemies use the same job growth as
  the party; gear on "level-appropriate" (254) generics follows the shop tiers.
- **Code we can reuse:** the unit array and battle log, TurnCheck (per-turn hook), the action and area hooks, the
  damage/evasion/reaction hooks, battle start (first JP is late; see step 2.1) and battle end (0x2C60E4).

## 2. Story battles
### 2.1 Scaling rule (code, small)
- Rule: **enemy level = max(its fixed level, party level − 2)** for generics, and the same with +B for named
  enemies (Boss level bonus). The party level is the average of the five highest-level units (the rule the Guild
  already uses, so recruits and enemies move together).
- Why a hook instead of ENTD edits: the ENTD level byte can say "fixed" or "party + N", never "the higher of the
  two". A grinder gets enemies at their level; a rusher still meets the designed minimum.
- How: find where the battle loader turns the ENTD level byte into a unit level (it handles 254 and 100+N, so it
  compares with 0xFE and subtracts 100), and hook it. One call per enemy at battle load; nothing per frame. The ENTD
  options then become the "+N on top" knob for Hard.
- Normal vs Hard: Normal uses the rule as is. Hard (Tactician) already multiplies enemy stats, so the plan keeps
  levels the same on both and lets the game's own multiplier do the rest (pillar 2: no runaway stats).

### 2.2 Variety (data, ENTD files)
- Each story battle keeps its story units and win condition. Only generic enemy slots change.
- Per chapter, a pool of job "squads" (for example Ch2: Knight + Archer + Chemist; Time Mage + Summoner; Thief +
  Ninja + Monk) replaces the repeated vanilla mixes in some battles, with gear from the chapter's shop tier and one
  slot at the next tier (loot, 4.2).
- Some generic slots get the jobs that rarely appear as enemies (Mime, Calculator, Dark Knight, Onion Knight from
  WotL Restoration, Performer), with abilities chosen to show what the job does.
- Built by a generator (tools/gen_entd.py): reads the vanilla ENTD files, a per-battle squad list (data file), writes
  the edited files into the Options/Encounters copies, as the level options already do. Story-only cutscene units and
  guests are never touched (team bits check, as today).

### 2.3 Story bosses (see 3 for the mechanics)
- Each named boss gets: its level from 2.1 + the Boss bonus, a gear check against its chapter tier, and one or two
  mechanics from section 3, chosen to fit the character. Draft list:

| Battle | Boss | Mechanic ideas |
|---|---|---|
| Ch1 Sand Rat's Sietch / Ziekden | Milleuda, Wiegraf (Ch1) | Rally: allies within 3 tiles get +1 Brave per turn while the boss stands; Wiegraf "Last stand" at 30% HP (Protect + Shell). |
| Ch2 Zeirchele / Zaland | Gragoroth, Elmdor (Ch2 cameo) | Elmdor: Shirahadori-like parry at 50% vs weapon hits, vampiric drain on his weapon. |
| Ch2 Golgollada / Lionel | Gaffgarion, Cúchulainn | Gaffgarion: HP drain on every hit; Cúchulainn: phase 2 at 50% summons undead adds, poison aura. |
| Ch3 Riovanes | Wiegraf → Belias | Two-phase already; Belias gets a telegraphed big spell (charge shown, 2 turns) and adds. |
| Ch3 Monastery Vaults / Yardrow | Izlude, Rofel, Kletian | Kletian: magic counter on every spell hit; Rofel: steals equipment (feeds the Den list). |
| Ch4 Fort Besselat / Mount Germinas | Balk, Zalbag | Balk: gun range +1, Stop on hit at 25%; Zalbag as a vampire: drains, revives once. |
| Ch4 Lost Halidom, Airship Graveyard | Hashmal, Ultima | Phases by HP; adds; a turn-order disruptor (slows everyone once per phase). |

  These are starting points for Regabond to pick from, not a fixed list.

## 3. Boss mechanics (code toolkit, reused across bosses)
All built on hooks we already have; each mechanic is a small rule keyed by the boss's character id, so story
scripts never see a change.
1. **Phases by HP:** at 75/50/25% (TurnCheck or after-damage), apply a status set (Protect, Shell, Haste, Regen,
   Reraise), or switch its skillset row (JobCommandData already editable).
2. **Telegraphed attacks:** a charged ability with a long CT the player can see (vanilla's charge display), area
   marked; rewards positioning in longer fights (pillar 3).
3. **Adds:** at a phase, revive or reveal pre-placed hidden units (ENTD units with the "appear later" flag) instead of
   spawning new ones (spawning isn't known in code).
4. **Boss resolve:** bosses halve the duration of disabling statuses (Stop, Sleep, Don't Act, Charm) instead of
   being immune, so status builds still work against them (pillar 3: duration spells matter).
5. **Turn economy:** small CT bonus (+10-20% speed) instead of raw stats; on Hard, the game's multiplier stacks.
6. **Auras:** units within N tiles get a buff or debuff each turn (Brave up for allies, Faith down for foes).
7. **Signature counters:** reuse the reaction system (multiple reactions, 2.11) for boss-only reactions.

## 4. Random encounters
### 4.1 Composition and scaling
- Levels: party level − 1 to + 2 (spread by slot), from the same rule as 2.1 (random battles already use 254).
- Composition: per map region and chapter, a table of monster families and human squads, rolled per battle; more
  variety (pillar 7) and fewer "five Goblins" battles. Monster abilities from the fresh-abilities work.
- Count: 4-6 enemies on Normal, 5-7 on Hard, as fights are already 2-3× longer.

### 4.2 Rewards (ties to the currency plan)
- Dynamic loot (research/enhanced_encounters.md): each defeated enemy adds its gear and its job's tier to a pool;
  1-2 rolls per battle, more with a met objective. The 2.21.0 price curve sets what a drop is worth (half price on
  sale).
- Secondary objective per random battle (no KO / under N turns / leader first / spare them / steal N), shown at
  battle start; rewards: bonus gil (~25%), JP, a loot roll, a recruit offer.
- The 2.19.1 battle-end gil line measures what battles pay before any of this is tuned.

### 4.3 Deep Dungeon / late game
- Floors keep their party + N levels; loot pools there lean to rare items (the 20,000-gil rares become drops).

## 5. Monsters (fresh abilities)
- Each family gets one ability that uses a game system players don't usually see from monsters (Brave/Faith shifts,
  charge times, reactions, terrain), drawn from the 6 free ability slots and the dead duplicates listed in
  research/free_slots.md.

## 6. Order of work (each step one build, tested in batches)
1. Battle-start hook and a read-only log of every battle's enemies (job, level, gear) and result. Gives the data
   for everything below; costs nothing per frame. (Fits the next test run.)
2. Story scaling rule (2.1) behind an option, default on for Normal.
3. Boss toolkit: phases + resolve + CT bonus (3.1, 3.4, 3.5) on two bosses (Wiegraf Ch1, Gaffgarion) as the pilot.
4. Random-encounter tables and the ENTD generator (2.2, 4.1).
5. Loot and objectives (4.2), after the gil measurement.
6. Remaining bosses from the table; monster abilities.

## 7. Questions for Regabond (my defaults in brackets)
1. Story floor rule: max(fixed, party − 2)? [yes, −2]
2. Should enemies ever be above the party in story battles outside boss fights? [no; Hard does that]
3. Boss immunity: halve disabling statuses instead of immune? [yes]
4. ENTD variety: OK to change generic enemy jobs in story battles (story units untouched)? [yes]
5. Pilot bosses: Wiegraf (Ch1) and Gaffgarion? [yes]

## 8. Later: weather (Regabond, 2026-12-26)
Weather effects for story missions and random encounters. Not researched yet: find how the game stores and applies weather per map/battle (rain/snow/fog and their element modifiers), then decide whether random encounters roll weather and whether story battles get fixed or rolled weather.
