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
