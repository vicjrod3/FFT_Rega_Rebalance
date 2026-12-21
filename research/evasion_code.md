# Evasion code (fft_enhanced.exe, 2026-12-21)

**Tables:** only shields (ItemShieldData: physical, magical) and accessories (ItemAccessoryData: physical, magical)
have evasion fields, plus the weapon's own Evasion (used with Parry). ItemArmorData has HP and MP only;
ItemEquipBonusData has PA/MA/Speed/Move/Jump, statuses, elements and JP: no evasion, no MP. In the exe the shield
records (2 bytes) are at RVA 0x80FA90, armor (HP, MP) 0x80FAB0, accessories 0x80FB70.

**Lookups:** item id → record: shield 0x2B8CD4, armor 0x2B8D3C, accessory 0x2B8DA0, weapon 0x2B8C74.

**Gathering (the defender is the unit at [0x186AF68], the attacker at [0x186AF78]):**
- Physical 0x3055F0: one-byte slots at 0x7B077F (base 100), 0x7B0781 (accessory), 0x7B0782 (right-hand shield, or
  weapon evasion with Parry), 0x7B0783 (left hand), 0x7B0784 (class evasion, unit +0x4B). Nothing is gathered when the
  defender's +6 has 0x20.
- Its callers (0x306C90, 0x3072F8) then clear the slots when the attacker's +0x99 has 1 or +0x63 has 0x10, and halve
  the base when +0x62 has 0x30.
- Magical 0x306D70: the accessory's and shields' second byte into the same slots (no class evasion), the same clear.
- All three then call 0x305700 and 0x30573C (the defender's statuses clear every slot), then the facing step 0x305788
  and the roll.

**Regabond hook (src/RegabondMod/EvasionHooks.cs, Battle code changes):** bonuses from ItemEvasion.txt (per item id,
physical and magical) are added to the accessory slot: after 0x3055F0 for physical, at the start of 0x305700 (only on
the magical path) for magical. So they follow a mantle's rules and every status/facing step still applies. Capped at
80%. With every value at 0 the hooks aren't installed (the log says the code was found).
