# Gender locks: code research (2026-12-22, in progress)

The inventory is in DESIGN.md's to-do. Code findings so far (read-only):
- Battle unit +0x06 gender byte: 0x80 male, 0x40 female, 0x20 monster. Record +0x04 uses the same bits.
- **Bard/Dancer JP lock:** AddJp (0x283664) refuses JP for job slot 17 (Bard) when female (+6 & 0x40) and slot 18
  (Dancer) when male (+6 & 0x80). With Performer (2.9.11) both genders have their own id, so this doesn't bite. A
  one-id Performer would need these two checks patched (two short jumps at 0x2836AD..0x2836CC).
- **Job unlock:** the unlock routine 0x348684 gets the gender byte (dl). Male (0x80 set) clears unlock bit 0x40
  (Dancer) and female (0x40 set) clears 0x20 (Bard) via the masks at 0x34875B..0x348771; monsters (0x20) unlock
  nothing. Patching those masks is the code half of "free the Performer slot".
- **Female-only gear:** not found yet. The obvious pattern (test [unit+6], 0x40 next to item category compares) has
  no hits: only four functions test the female bit that way, and none is an equip check. Next places to look: the
  equip-list builder (whatever filters items by the job's EquippableItems mask) and the shop/equip menu; the check
  is likely a mask (gender folded into the category bits) rather than a direct compare.
- **Opposite-sex abilities (Charm-type):** not started. Look in the ability effect / hit-chance code for a compare of
  attacker and target gender bytes (+6 & 0xC0).

## Female-only gear: searches tried (2026-12-22, no hit)
- Job data copy 0x276C64 (job table 0x785E30, 0x31 bytes per job): job +0x09..+0x0D (5 bytes) go to unit +0x52;
  that's the equip mask area. No AND mask on unit +0x52..+0x56 other than one at 0x35C37C (and [r+0x52], 1).
- No reads of unit +0x52..+0x56 next to a gender test, and no paired compares of two category numbers (0x16 / 0x1F,
  guessed from PSX order) within 40 bytes.
- Items have no gender flag (ItemData: hair adornments differ from hats only by category and Rare).
- Next idea: find the equip-menu list builder by its call to the item table (ItemData base) and step through it in a
  live session (break on the Ribbon's id while a male unit opens the headgear list). That needs the game running.

## Plan: Performer on one job id (frees 91 or 92)
1. Unlock: in 0x348684, stop clearing the Bard bit for women and the Dancer bit for men (masks at 0x34875B..0x348771),
   or better, clear Dancer (92) for everyone so only 91 shows.
2. JP: in AddJp 0x283664, drop the two gender exits for slots 17/18 (0x2836AD..0x2836CC).
3. Sprite: women on job 91 need the Dancer sprite set. The sprite comes from the job and gender; how the game picks
   a sprite for a job isn't found yet. That's the hard part and needs a live test.
4. Then 92 is free for a new job (JobData, JobCommandData, JobNeedLevelData, text).
Steps 1-2 are small byte patches but change the job list for every save, so not built without a test.

## 2.21.0 (2026-12-24)
- **Charm-type abilities: built (GenderLocks.cs).** Formula 0x29 (Steal Heart 109, Charm 201, Snort 311, Plunder
  Heart 360) is 0x308208, slot 0x28 of the formula table 0x682BD0 (table starts at formula 1). It XORs attacker and
  target gender bytes (+6) and misses when no bit of 0xE0 differs. The `jne` at 0x308263 is now a `jmp`, so the hit
  roll always runs. Their descriptions already don't mention gender.
- **Bard/Dancer:** gameplay is one job since 2.9.11 (Performer on 91 for men, 92 for women: same skillsets, unlock
  and text, gendered sprites). One id needs the sprite-by-gender logic: still not found statically.
- **Female-only gear: still not found.** Item rows (0x80EA90, 12 bytes) have category at +5: hair adornments 0x16,
  perfumes 0x1F; TypeFlags 0x22 / 0x0A where 0x02 is the modloader's "Rare" (shared by non-gendered rares), so
  there's no gender flag on the item. Scans of every function under 24 KB found no gender test (+6 & 0x40/0x80, direct
  or through a register) within 40 instructions of a 0x16/0x1F/Ribbon/Minerva compare, and no gender test followed by
  a mask edit. The check is probably table-driven (a per-category gender list) or lives in the menu's item filter.
  Next: a live look (equip menu for a male unit, read which routine skips the Ribbon). Added to the next test run as
  a data-capture step only if a probe can be designed; for now it's open.

## Female-only gear: 2026-12-27 pass (static, no hit; proposal)
- **What's locked:** categories Bag (0x11, 4 items), Hair Adornment (0x16: Cachusha, Barette, Ribbon) and Perfume
  (0x1F, 4 items) - by category, not per item (items carry no gender flag). Instrument/Cloth follow the Bard/Dancer jobs.
- **Searched today, no hit:** `test [reg+4|6], 0x40/0x80/0xC0` (13 sites, none next to item categories: the +4 hits
  are a different struct read with +5/+0xE/+0xF); category bitmask immediates (1<<0x11 | 1<<0x16 | 1<<0x1F and pairs:
  only data or unrelated adds). So the check is neither a gender compare beside a category compare nor a category
  bitmask. Most likely a per-gender table (e.g. a 2-entry "equippable categories" mask indexed by gender) read by the
  equip-candidate filter.
- **Proposal (no build):** find it live. Hook the equip menu's candidate routine (the one that walks ItemData for the
  headgear list) with a one-shot logger, open a male unit's headgear list with a Ribbon in the inventory, and log
  which branch drops it. Then either patch the table (Ribbon etc. for everyone) or leave the lock and rebalance
  those items. Regabond decides which; my default is to keep the lock (it's vanilla flavour) unless an item is a
  must-have (Ribbon), in which case make it unisex.

## Resolved (2026-12-28)
Regabond checked in game: every former women-only item (hair adornments, perfumes, Minerva Bustier) is already wearable by men and women in this version. The equip code has no sex test (research/community_findings.md). Nothing to remove. The only remaining restriction is Bags, which comes from job data (Bard/Dancer), not a gender rule.

## N4 final pass (2026-12-30)
- **Gear:** nothing to remove. Already unisex (see above). The Bags restriction is job data (the Performer's kit),
  not a gender rule.
- **Charm-type abilities** (Steal Heart 109, Charm 201, Snort 311, Plunder Heart 360): built in 2.21.0 and still on.
  None of their four descriptions mentions sex, so the text needs no change.
- **Bard/Dancer:** one Performer job (2.39.0). Recruit_GenerateUnit's Bard skip is already patched ("recruit Bard JP"
  and "recruit Bard level").
- **Guild cap: removed** (GenderLocks.GuildCap).
  - Guild_MakeCandidates capped the 15 candidates at 8 of either sex, so every list was 8/7.
  - Both `jne` become `jmp`, and each candidate is a fair coin flip. Two bytes, written once at start.
  - Harmless: the counters only fed those two tests.
- No other sex tests are left in the gameplay code I know of. The sprite and portrait per sex stays, as it should.
