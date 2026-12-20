# Battle damage code in fft_enhanced.exe (2026-12-20)

**How I found it:**
- Disassembled with capstone (Python venv at `E:\Dev\FFT\.re-venv`; helpers in `tools/re/lib.py`, signatures in
  `tools/re/sig.py`).
- The exe is from Steam, dated 2026-09-16. RVAs below are relative to its base (0x140000000).
- Starting points: the chance-roll and unit offsets in the FFT Multiplayer mod's HOW-IT-WORKS (MIT-0).

## The formula table

- 0x682BC8 + 8 × formula = the routine for weapon/ability formula 1..106. The dispatcher is at 0x309F53:
  `call [r12 + rax*8 + 0x682BC8]`. It ignores the return value.
- FFTPatcher's names match by formula number. Formula 3 (guns) → 0x3071A4, formula 4 (magic guns) → 0x3071DC.

## Shared globals (the "calc block")

| Address | Meaning |
|---|---|
| 0x7B0770 (s16) | XA: the stat part (PA, MA, ...) |
| 0x7B0772 (s16) | YA: usually WP |
| 0x7B077A (u16) | attacker's weapon item id (0 = bare hands) |
| 0x7B0787 (u8) | extra added to XA by weapon formulas |
| 0x7B07AC (u8) | weapon power (WP) |
| [0x186AF78] | attacker's battle unit; +0x29 level, +0x2B Brave, +0x2D Faith, +0x3E PA, +0x3F MA, +0x40 Speed, +0x99.. support bits |
| [0x186AF68] | the defender |
| [0x186AF70] | the action result (+6 damage) |

## Routines

| RVA | What |
|---|---|
| 0x305A48 | XA by weapon type (below); YA = WP |
| 0x306E34 | XA modifiers: ×2 charge case, Attack Boost ×4/3 (attacker +0x99 bit 0x10), Martial Arts ×3/2 bare-handed, Berserk ×3/2, then defender modifiers |
| 0x305EB4 | critical hit: 4% chance, XA += random 0..XA−1 |
| 0x305F08 | damage = XA × YA, capped at 32767 |
| 0x30D088 | random 0..32767 (the shared generator) |
| 0x2B8C44 | item id → item data record (+5 = weapon type) |

**XA by weapon type (0x305A48):**

| Type id | Weapons | XA |
|---|---|---|
| 0 | bare hands | PA (YA = PA × Brave / 100) |
| 1, 2, 0xC, 0x20 | knife, ninja blade, bow, (0x20) | (PA + Speed) / 2 |
| 3, 7, 0xB, 0xF | sword, rod, crossbow, polearm | PA |
| 4, 5 | knight sword, katana | PA × Brave / 100 |
| 6, 9, 0x11 | axe, flail, bag | random 1..PA (0x305B14) |
| 8, 0x10 | staff, pole | MA |
| 0xD, 0xE, 0x12 | instrument, book, cloth | (PA + MA) / 2 |
| 0x23 | (a TIC type) | PA × (100 − Faith) / 100 |
| 0xA | gun | (not used: guns are formula 3) |

**Formula 3, guns (0x3071A4):** XA = WP + [0x7B0787], YA = WP, then 0x306E34, 0x305EB4, 0x305F08.

## What Regabond hooks (2.4.6, `src/RegabondMod/WeaponHooks.cs`)

- **Guns:** formula 3's routine is replaced by the same steps with XA = 3 + level / 5 (+ the extra). So damage =
  WP × (3 + level/5), and Attack Boost and criticals still apply.
- **Axes and flails:** after 0x305A48, the 1..PA roll is mapped evenly onto 75–100% (axes) or 50–100% (flails) of PA.
- **Neither adds a random draw**, so battles stay in step for mods that replay them (Multiplayer).
- Signatures are in `WeaponHooks.cs`. All globals are read from the instructions themselves.

**Status procs (0x306C10):**
- Every "damage + status" proc goes through this routine: weapon status procs, Geomancy, Bio, holy-sword skills.
- It calls the chance roll 0x278E68(100, 19). The roll returns 0 on success. Crushing Blow (0xDB) uses
  MA − MA + 45 instead.
- Regabond's hook replicates it step for step, but takes the chance from the ability's X for formula 36 (Geomancy;
  X is unused there). The ability id is at 0x7B0778, the formula id at 0x7B0788, and the ability record is copied to
  0x7B0794 (X at 0x7B079D, Y at 0x7B079E).

**Not yet used, but now reachable:**
- weapon on-hit status chances (the 19%);
- Brave- or level-based scaling for any weapon type;
- a low-Brave evasion bonus (needs the hit-chance routine; the chance roll 0x278E68 is called from 22 formula
  routines).
