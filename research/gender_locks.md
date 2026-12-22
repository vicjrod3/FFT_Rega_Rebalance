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
