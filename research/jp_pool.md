# Split JP pool (research, 2026-12-21)

**Regabond (2:46 PM card):** "True split pool". Most JP a unit earns goes to its current job, as in vanilla. A share
goes to a per-unit pool that can be spent on any job. Shared JP (fftivc.mechanics.sharedjp, by masklovesmirror)
stays installed until ours works. Its only options are a debug log and "Earn JP at highest job level", with no split
setting.

## Found (read-only disassembly)

### Earning
- **AddJp** (0x283664: unit index, amount, team, JP slot):
  - adds to the battle unit's job JP (+0xF0) and total JP (+0x11E), capped at 9,999 each;
  - then updates job levels (+0xE4) and unlocks (+0x9F).
- **Battle award** (0x28338C) calls AddJp twice:
  - 0x2835AF: the spillover loop. Every other unit in the battle gets a quarter of the base amount in the actor's
    job slot (vanilla's spillover to allies).
  - 0x283612: the actor's own JP, after JP Boost (×1.5) or the other JP multiplier.
- **0x30C7C4** calls AddJp once more (an ability effect that grants JP).
- **Our crystal code** (FallenHooks.Pickup) calls AddJp directly.
- **Job → JP slot** (0x2B8F18):
  - generic jobs 0x4A–0x5D → slots 0–19;
  - 0xA0/0xA1 (Dark Knight / Onion Knight) → slots 20–21;
  - every other job (story characters' special jobs) → slot 0.
- **Slot 22 is never mapped by the game.** The unit has 23 JP slots (+0xF0 / +0x11E on the battle unit, +0x80 /
  +0xAE on the roster record), and the last one is never used.

### Storage
- **Option A, slot 22 (preferred):** the pool is the unit's JP in slot 22.
  - It's already part of the roster record, so it saves and loads with the game, with no file of our own.
  - It moves with the unit (dismissal, death, recruits) and needs no save-slot detection.
  - Risk: another mod could use slot 22. WotL Restoration's jobs map to 20–21. Shared JP is closed-source to us, so
    whether it touches slot 22 is unknown; ours runs with Shared JP off anyway.
  - Check first: one test with the mod logging slot 22 for every unit at load. It should read 0 everywhere.
- **Option B, own file next to the save:** needs the loaded save slot (still unknown), and handling for recruits,
  dismissals and deaths. More work for no gain over A.
- The record's bytes 0x234–0x257 are not copied when a recruit is hired. Whether the game saves them is unknown, so
  don't use them.

### Spending
- **Not found yet:** the routine that buys an ability (the check that JP ≥ cost and the deduction). The writes to the
  menu unit's JP (+0xF8 on the 0x280-byte menu unit) found so far are the Onion Knight JP calculation and two cap
  clamps.
- **Next step:** find the ability-cost read. The cost comes from the ability data table, so look for the callers of
  its lookup that then subtract from a JP word. If static reading stalls: one in-game session where the mod
  *polls* the selected menu unit's JP words once a second and logs changes (read-only, no hook). That gives the
  exact time and amount of a purchase to match against the code.

## Design

1. **Earn:**
   - Hook AddJp. When the call comes from the battle award, split the amount: `PoolPercent` (default 25) goes to
     slot 22 (current and total), the rest to the job as usual.
   - Spillover to allies: split it the same way. Crystal JP and recruits' bonus JP: not split, since they are
     already targeted at jobs.
2. **Spend:**
   - Preferred: when an ability purchase finds the job's JP short, take the difference from slot 22 automatically,
     in the purchase routine itself (no menu or text hooks).
   - Fallback: when the abilities menu loads a unit, move slot 22 into the selected job's JP. Simpler, but the pool
     is then spent on whichever job you open first, which is not a true split.
3. **Show the pool:**
   - Feasible now: a battle-log line after each battle ("pool: unit 3 has 140 JP"). Possibly the unit's status
     screen, if the game lists slot 22 anywhere (probably not).
   - A proper display in the abilities menu needs the UI research (same as live description numbers).
4. **Shared JP:** if `fftivc.mechanics.sharedjp` is loaded, log a warning and leave our split off. They would fight
   over the same JP.

## Effort and risks
- **Earning plus slot-22 storage:** medium effort, low risk. One hook on a routine we already call.
- **Spending:** medium–high effort. It depends on finding the purchase routine. Risk is moderate: a mistake there
  could let abilities be bought for free or block purchases. Test with a fresh save copy.
- **Display:** low effort for the log; high for a real in-menu number.

## Purchase routine (found later the same day) and the 2.8.0 build

- **Buy** (0x2B9AD0: ability, job): reads the cost (0x2CC0AC, ability data +0x40), then subtracts it from the selected
  menu unit's current JP (+0xCA + slot × 2; the selected unit index is at 0x1811428).
- **Affordability:** the two learn-list builders (0x2867BC: unit, job, …; 0x28A474: …, unit, job, …) read the job's
  JP once and grey out what it can't pay for.
- **Menu JP number:** a UI callback (0x2B8FA8) returns the job's current JP.
- **Menu unit layout:** current JP at +0xCA and total at +0xF8, 23 words each (slot 22 = +0xF6 / +0x124). The
  record ↔ menu ↔ battle copies all move 23 words (0x2E bytes), so slot 22 travels with the unit.

**Built (JpPool.cs):**
- AddJp split 75/25.
- The purchase hook draws any shortfall from the pool.
- Both list builders run with the pool temporarily added to every job's JP of that unit, then the exact values are
  put back.
- The menu's JP number shows job JP + pool.
- Safety: a marker file after the first loaded save shows slot 22 = 0 for every unit; off while Shared JP is loaded.

## 2.8.2 (after Regabond's first test)
- The safety check runs on every use, so each loaded save is judged on its own (no marker file). It's off while
  Shared JP is loaded, or for a save whose roster shows Shared JP's leftovers: slot 22 non-zero and copied into 10+ jobs.
- The JP numbers on screen stay the job's own. The UI callback hook (0x2B8FA8) is gone. Only the learn lists count
  job JP + pool, so the gap between what's shown and what can be bought is the pool.
- The battle log lists every unit's pool when the pool turns on, and before each battle's first JP award, with one
  line per split and per purchase.

## 2.8.4: seeing the pool
- The learn screen's JP number is a UI callback (0x2B9384, registered at 0x2B9602 in slot 0x1876AE8). It returns the
  selected unit's JP in the job being learned (slot set at 0x2B92A0 when a job tile is confirmed). Hooked to return job
  JP + pool. The job grid's callback (0x2B8FA8) is not hooked, so the grid shows raw job JP and the difference is the pool.

## 2.8.13: GJP and the new UI's learn rows
- Regabond named the pool **GJP** (General JP).
- The new UI's learn screen fills each ability row with RowFn 0x367AA0 (row, list, index, flag): the cost (0x2CC0AC) goes to row +0x9C and the selected unit's job JP to +0xA0. The old list builders 0x2867BC/0x28A474 aren't used for greying there.
- 2.8.13 runs RowFn with GJP temporarily added to the selected unit's JP, like the old builders. The purchase (0x2B9AD0, which the new UI does call) draws the shortfall from GJP.
