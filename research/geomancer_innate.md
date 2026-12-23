# Geomancer innate: a weapon attack also casts the tile's Geomancy (feasibility, 2026-12-22; nothing built)

Regabond: a Geomancer's weapon attack also triggers the Geomancy ability of the tile it stands on, damage plus status
(elemental warrior). Fallback: only the tile's status as a weapon proc. Maybe a learnable Support ability.

## What the game already has
- **Nature's Wrath (Counter Flood)**, the Geomancer's reaction: when hit, the unit answers with the Geomancy ability
  of its own tile. So the game already maps tile -> Geomancy ability (terrain table) and queues that ability as a
  follow-up action of a unit. That is most of the work.
- Our reaction hooks (ReactionHooks.cs) already sit on the reaction dispatch (the hit / damage lists), and the
  weapon proc check (WeaponHooks.cs, the "damage + status" routine) runs once per hit with the attacker known.

## Preferred version (full Geomancy after the weapon hit)
1. After a Geomancer's weapon attack resolves (attacker's job = Geomancer, or it has the new support), queue the
   tile's Geomancy ability for the attacker, targeting the same target, the way Nature's Wrath queues its counter.
2. Find the Nature's Wrath trigger in the reaction list (its ability id and the routine it calls with the tile's
   ability), and call that routine for the attacker from our post-attack point.
3. Guards: once per attack (no chain with Nature's Wrath or with counters), never when the attacker is KO'd /
   stopped / charmed, off on error. The Geomancy uses its own formula, AoE and proc chance (now single target for
   the strong statuses).
Risk: medium. It adds an action to the queue, like a reaction; the reaction code is where we crashed today (a log
line, not the queueing), so this gets a read-only probe first: log the Nature's Wrath dispatch once, then build.

## Fallback (status only, as a weapon proc)
The proc routine applies one status per hit. "Multiple procs per hit" means calling the status part twice: once for
the weapon's own status, once for the tile's status (from the terrain -> ability -> InflictStatus mapping), each with
its own roll. Low-medium risk, inside one routine we already replicate.

## As a support ability
Possible: use an unused support id (the Performer merge frees one) with "Geomancer innate or this support" as the
check. Needs ability text and a JP cost; the job's innate stays.

## Plan
1. Probe build: log the Nature's Wrath trigger (who, tile, ability id queued). Read-only.
2. Build the preferred version behind a guard; keep the fallback in reserve.

## Finding (2026-12-23, log battle-20261223-1021.txt + code)
- Not a bug in the tile lookup: Nature's Wrath never got that far on the real hit. The game's hit-reaction list
  (0x30BBA8) calls the queue routine 0x30BDC0 with mask 0x80 for Nature's Wrath (0x10 for Counter, Vanish, etc.,
  0x40 for Magick Counter); 0x30BDC0 queues only if the action's reaction-flags byte has a mask bit. A weapon attack
  has 0x12 (the archer at 10:37:55, actor 0x07), so Nature's Wrath doesn't answer plain attacks, in vanilla either;
  Counter (mask 0x10) then fell through. The forced path at 0x30B922 tests the same 0x80.
- The "queued" lines with flags 0x92 (10:35:09, 10:37:55 actor 0x01) were evaluations of monster abilities 335/338
  (which carry 0x80), apparently AI look-ahead; they never ran.
- 0x30BDC0 writes only slot+0x10 = reaction id and slot+0x28 = the answered action's ability (word at 0x7B0778).
  The tile -> Geomancy ability resolution happens later, when the queued reaction runs; not found yet.
- Next: Tests\naturewrath.txt (2.11.11) lets Nature's Wrath answer 0x10 hits, so a weapon hit on a Geomancer with
  it equipped queues the counter; the "action:" log line of the counter then shows the resolved Geomancy ability
  and the reaction watch shows the slot as it runs. With that, the innate (attacker casts its tile's Geomancy after
  a weapon hit) can reuse the game's own resolution.

## Probe result and build (2.12.0)
- Probe run (log battle-20261223-1223.txt): with Tests\naturewrath.txt, Madison (Nature's Wrath) on a grass tile
  answered a weapon hit with "ability 130 formula 36" (the tile's Geomancy), proc 80%.
- The reaction runner 0x282E38 dispatches queued reactions (unit +0x1CE) by id; 0x1B5's case (0x2830D0): tile index
  = y (+0x50) x map width (byte 0xC6AD6A) + layer (+0x51 bit 7) x 256 + x (+0x4F); surface = byte at 0xD8DCB0 +
  index x 8, & 0x3F; ability = byte at 0x67F750 + surface; then 0x283280(unit, 0x11, ability, 0) builds the action
  at unit +0x1A0 aimed at the unit in the counter-target index 0x186AFF4 (no range check with r9 = 0).
- "auto" (0x186AF80) is 1 for forecasts/previews (no roll) and 0 for the real hit; the actor byte (0x7B0770) is the
  acting unit's index for real actions (values above 0x14 are previews' virtual units).
- GeomancerInnate.cs: after the hit-reaction dispatch (0x30BBA8) of a real hit with ability 0 by a job-86 unit, it
  queues 0x1B5 on the Geomancer; when the runner handles it, the counter-target index is the unit it hit (units
  before it react first; later ones wait one call). Dropped if not run within 5 s. Generic innates On only.
- To check in game: a Geomancer (job 86) attacks with its weapon; the log shows "geomancer innate: ... hit ...",
  then "... casts ability N (its tile's Geomancy) at ...", and the Geomancy animation plays on the target.
  Watch for: target correct, no self-cast, no softlock when the target dies from the weapon hit or when the target
  also counters.
