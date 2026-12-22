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
