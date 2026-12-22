# Multiple reactions and the Knight's innate Parry (research, 2026-12-22)

**Regabond (12:21 AM):** the Knight had no innate Parry before, because when a unit has several reactions only the
lowest-id one triggers. He thought the Multiple Abilities mod fixes this.

## What the game code shows (read-only disassembly)
- **Parry is not a triggered reaction in this code.** It is an evasion switch.
  - Physical evasion gathering, 0x3055F0, checks the defender's reaction flag byte +0x97 bit 0x40 (Parry).
  - When the bit is set and 0x30DD1C(unit) returns 0, the weapon's own evasion (weapon data +5) fills the
    right-hand and left-hand shield slots, 0x7B0782 and 0x7B0783.
  - 0x30DD1C is a status and terrain check: it returns 1 for certain statuses (+0x65 & 4, +0x1B4 & 0x40) and 2 on
    some deep-tile cases.
  - No Brave roll, and nothing there looks at the unit's other reactions.
- **So, if the +0x97 Parry bit is set, Parry works alongside any other reaction.** Triggered reactions (Counter,
  Hamedo-style and so on) would be chosen elsewhere, after the hit.
- **Open:** whether the battle-unit builder sets the innate Parry bit when the unit also has an equipped reaction,
  i.e. only one reaction stored and turned into bits. I haven't found that builder yet: no direct or indexed OR into
  +0x95..+0x97 in the unit code; the bits may be copied as a block.

## Multiple Abilities 1.4.35 (masklovesmirror)
- Its description and settings text cover support (2-8), secondary action (1-8) and movement (1-8) slots, plus a
  battle command table move.
- Nothing about reactions: the only "Reaction" string is a name. It ships no licence or readme, and the source isn't
  read (closed).
- It doesn't fix multiple reactions, as far as its own text says. Compatibility stands as in research/companions.md:
  no shared territory with our hooks.

## Options
- **(a) Depend on Multiple Abilities:** no. It doesn't cover reactions, and its extra slots break balance (DESIGN.md
  "don't combine" list).
- **(b) Our own fix:** if the test below shows the Parry bit missing when a reaction is equipped, set it back for
  Knights after the battle unit is built (one small hook, our own code). Effort: small once the builder is found.
- **(c) Revert the Knight to Defense Boost:** a one-line table change, no risk. Parry is still learnable.
- **Recommendation:** first a cheap check. In the next build, the battle log notes, on each physical evasion roll,
  whether the defender's Parry bit is set. Then one fight with a Knight wearing another reaction (Counter or Rampart's
  ZoC) shows whether the innate survives:
  - bit set: nothing to fix;
  - bit missing: (b), or (c) if Regabond prefers simple.
