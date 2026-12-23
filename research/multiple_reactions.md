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

**Correction (Regabond, 12:31 AM):** what Multiple Abilities fixes is movement-ability **stacking** (Manafont +
Lifefont, Accrue EXP + Accrue JP all applying after a move), which its extra movement slots need. Not reactions.
So Multiple Abilities = extra slots + movement stacking fix.

# First Strike (research, 2026-12-22)

Regabond: First Strike should strike first, and the attacker should still act if it survives.

- **Ids:** First Strike is ability 453 (0x1C5). The reaction flags are 32 bits at battle unit +0x94..+0x97, one per
  reaction from 422 (0x1A6) to 453. First Strike is +0x97 bit 0x01, Parry +0x97 bit 0x40.
- **The check:** 0x282BDC (called from the action state machine at 0x206615).
  - It finds the unit the action targets (0x282754). That unit needs the First Strike bit and has to pass its rolls
    (Brave via 0x278E68, a status check 0x278FA8).
  - Then it saves the reactor's own action (0x14 bytes to 0x186AF88) and sets the reactor's action to 0x1C5.
  - It sets the **First Strike flag 0x186AFF8 = 1** and returns the reactor's index. The caller then runs the First
    Strike action.
  - The flag is cleared at the start of the check, so it covers one action.
- **The cancel:** the attacker's action step, function at 0x28198C (called from the state machine at 0x2064A1),
  tests the flag at 0x2819D9.
  - Flag set: result 6 and cleanup 0x2829FC (the action is dropped).
  - Flag clear: the usual can-act check 0x2828E4, then the action goes ahead.
  - Two other checks skip work while the flag is set: 0x2833C0, a reaction step, and 0x30CD22.
- **Change idea:** a hook on 0x28198C that clears the flag when the attacker is alive and able (not KO, Stop,
  Petrify, Sleep or Don't Act). The existing can-act check 0x2828E4 then handles the rest, and the action proceeds.
- **Risks to test:**
  1. First Strike triggering again on the resumed action, which could loop. Guard: allow one First Strike per
     action, keyed on the acting unit and turn.
  2. The target's other reactions (Counter) firing on the resumed attack: probably fine and wanted.
  3. The attacker moved out of range or behind cover by knockback: the game's own checks should apply.
  4. Range: ranged First Strike is vanilla-restricted already.
- **Status:** not built. The loop and state risks need one careful build and an in-game check, with a log line on
  each First Strike and resume.

# Reactions in the game code (2026-12-22) and what 2.9.7 changes

**How the game picks reactions.** The reaction bits are battle unit +0x94..+0x97, one per reaction 422..453. Each
check point is a cascade that takes the first reaction the unit has, in a fixed order, and gives only that one its
Brave roll. If the roll fails, nothing else is tried. That's the "only one reaction triggers" Regabond remembered.
- **On hit** (0x30BBA8, inside the per-target damage step 0x30A488), in this order:
  1. Vanish, Vigilance, Dragonheart, Bravery Surge
  2. Faith Surge
  3. Counter Tackle, Nature's Wrath
  4. Absorb MP
  5. Counter, Magick Counter

  The roll helpers are 0x30BDC0 (id, attack-type mask) and 0x30BEB4 (id; needs MP in the hit).
- **After damage** (end of 0x30A488), in this order: Strength, Magick and Speed Surge, Regenerate, Critical HP, MP and
  Quick, Bonecrusher, Gil Snapper, Auto-Potion. Helpers: 0x30BE18 (needs HP damage) and 0x30BE68 (needs Critical).
- **Damage swap** (0x30BC64): Mana Shield, Cup of Life, Soulbind (inline rolls).
- **Evasive** (0x30AFEC): Shirahadori, then Archer's Bane. Brave rolls; the hit's shown miss chance is set to
  100 - Brave.
- **First Strike** is separate (0x282BDC, see above). Parry is an evasion switch with no roll.
- Every roll is 0x278E68(100, Brave): it returns 0 when random % 100 < Brave.

**2.9.7, our own hooks (no other mod's code):**
- **Fall-through:** the four roll helpers are each called from one cascade only. Our hook takes the game's first
  pick, then tries each later reaction the unit has, in the game's order, until one triggers. Still one reaction per
  hit (the game has one reaction slot); Mana Shield/Cup of Life/Soulbind and the evasive pair aren't changed yet.
- **Low-Brave defensive reactions:** while a defensive reaction's roll runs, the roll uses 100 - Brave.
- **First Strike:** when the attacker's action step sees the First Strike flag, the flag is cleared if the attacker
  is alive, not Petrified, Stopped, Asleep, Charmed or under Don't Act, and still on the same tile. The game's own
  can-act check then runs as for any action. A second First Strike on the resumed attack is blocked.
- **Battle log:** "reaction:" lines (each roll with its chance and result; fall-through triggers) and "first strike:"
  lines (strike, resume or cancel, with the reason).

**Classification (Regabond can change it):**

| Group | Reactions | Trigger |
|---|---|---|
| Defensive | Vanish, Vigilance, Dragonheart, Regenerate, Critical: Recover HP, Critical: Recover MP, Critical: Quick, Absorb MP, Auto-Potion, Cup of Life, Mana Shield | Low Brave, (100 - Brave)% |
| Offensive | Counter, Counter Tackle, Magick Counter, Nature's Wrath, Bonecrusher, First Strike | High Brave, Brave% |
| Neutral, flagged | Strength Surge, Magick Surge, Speed Surge, Bravery Surge, Faith Surge, Gil Snapper | Brave% for now |
| Flagged | Soulbind | Brave% for now: it hits back |
| Flagged | Shirahadori, Archer's Bane | Brave% for now: evasive, but their roll also sets the hit's shown miss chance |
| No roll | Parry, Reflexes, Earplugs, Sticky Fingers | Nothing to flip |

Descriptions: each rolled reaction ends with "Trigger: Low Brave." or "Trigger: High Brave."
(tools/reaction_text_pass.py). First Strike's text now says the attacker still acts if able.

**Movement abilities (not done yet).** A movement ability that's equipped and one that's innate are both set as bits
on the unit. Whether Manafont and Lifefont both apply after a move depends on the post-move code; I haven't found it
yet. Next research step.

# 2.9.8: movement stacking and 80% caps

**After-move abilities.** 0x30C5A0 (called from the post-move step 0x20435C) builds flags the same way as 0x271AC0:
- +0x9C 0x01 Lifefont, +0x9D 0x80 Manafont, 0x40 Accrue EXP, 0x20 Accrue JP.
- It applies only the first one: Lifefont heals maxHP/10 (rounded up), Manafont maxMP/10, and Accrue EXP and
  Accrue JP use 0x283B78, doubled by the matching support.
- Each one writes its own field of the result record (unit +0x1BE): +0x08 HP heal, +0x0C MP heal, +0x2A EXP,
  +0x2B JP. +0x27 is a bit set of effect kinds (0x40 HP heal, 0x10 MP heal, 1 EXP/JP), the same way Chakra heals
  both at once.

Our hook (MoveHooks) runs the game's step, then fills in every other after-move ability the unit has. The battle log
writes an "after move:" line when it adds one. Passive movement abilities (Move+, Jump+, terrain) are plain bits and
already add up.

**80% caps (Regabond, 12:44 AM: "some reactions need a maximum trigger rate").** Chance = 0.8 × Brave, or
0.8 × (100 − Brave) for the low-Brave ones.
- **Capped:** Vanish, Vigilance, Dragonheart, Critical: Recover HP, Critical: Quick, Mana Shield, Shirahadori (Blade
  Grasp), Archer's Bane.
- **Uncapped, small or heal effects:** Regenerate, Critical: Recover MP, Absorb MP, Auto-Potion, Cup of Life.
- **Uncapped, flagged:** the counters (Counter, Counter Tackle, Magick Counter, Nature's Wrath, Bonecrusher, First
  Strike). At Brave 97+ they counter nearly every hit, as in vanilla.

Shirahadori and Archer's Bane are hooked at 0x30AFEC. After the game's roll, the hit's shown chance (+0x2C =
100 − Brave) is moved to 100 − the capped chance, when that path wrote it.

Descriptions end with "Trigger: Low/High Brave (max 80%).", and Shirahadori's says "80% of its bravery value".

**2.9.9 (Regabond, 12:48 AM):** Dragonheart triggers on high Brave (it fits the knightly Lancers and dragons). It keeps the 80% cap: 0.8 × Brave.

## 2.10.9: the innate Parry did wipe the equipped reaction (2.10.5 log)
- Unit 16 as a Knight (job 76) logged reaction slot 0x1BF (Parry) and reaction flags 00 00 40 on every physical roll:
  only the Parry bit, no First Strike bit (+0x97 bit 0x01) and no First Strike roll in the whole log, though Regabond had
  First Strike equipped on Ramza. An innate reaction in the job table replaces the equipped one when the battle unit
  is built (as with monsters, whose innate reaction shows up as their "equipped" reaction).
- Fix: Parry removed from the Knight's innates (JobData, both copies); EvasionHooks.OnPhys sets the Parry bit for jobs
  in ParryJobs (76) just for the game's own evasion gather and clears it after, so the game's Parry rules apply and
  the equipped reaction is untouched. Hooked even with no item-evasion bonuses.
- Side effect: the Knight's job screen no longer lists Parry under innate abilities.
- Other human jobs: no innate reactions (all innates are supports or movement), so nothing else is wiped.
