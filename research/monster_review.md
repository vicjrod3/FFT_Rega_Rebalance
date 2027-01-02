# Monster review after P1 and armor HP % (2027-01-02) - proposals, nothing built

Regabond asked for a review of the monsters once the playtest batch was done: stats against same-level humans after
P1, natural weapon power, elements, statuses, skills, evasion and magick evasion per family.

**Model:** tools/monster_pass.py, with one change: the target Squire now has P1 (-15%) and armor HP % (Leather
Clothing 106% + hat 38%). So the target is 141 / 194 / 248 HP at Lv10 / 30 / 50 (was 165 / 231 / 298), and one
player hit (target HP / 6) is 23.5 / 32.3 / 41.3. The N3 numbers are in research/monster_pass.md.

## Where the monsters stand now

| Measure | Target | Small monsters | Big monsters (Dryad .. Tiamat) |
|---|---|---|---|
| Player hits to kill | ~6 / ~8.5 | 4.9 / 5.8 / 6.2 | 7.5 / 8.2 / 8.4 |
| Monster attacks to KO the Squire | ~6 | 4.7 - 6.0 | 4.7 - 6.0 |
| Strongest skill (Lv30) | 1.3 - 1.5 hits | 1.1 - 2.0 | 1.1 - 2.3 |

- P1 cut monster HP 20% and human HP 15%, so monsters fall a bit faster: about 0.3 of a hit less than N3.
- Monster damage didn't change, but humans have 15% less HP. So a monster now KOs a Squire in about 5.3 attacks,
  not 6.3. A human Squire hitting another Squire is in the same place (about 5.1), so the two stay even.
- Outliers: Wild Boar takes 4.1 attacks (the Pig line's kept feel); the Greater Hydra's Bahamut is 2.33 hits; the
  1.5-signature breaths (Choco Meteor, Breathe Fire, Gigaflare, the dragon and Tri- breaths) are 1.99 hits.

## Proposals

- **MR1 Natural weapon power.** 5.5 now. Options: **a)** keep it (monsters are about as deadly as a human now);
  **b)** 5.0 (a Squire survives about 5.8 attacks, near the 6-hit target). My pick: **a)** until the next test logs a
  few monster hits. N3 found play ran about 30% above the model, which would point to b) or lower.
- **MR2 Signature skills at 1.5 -> 1.35.** This would bring the breaths and Choco Meteor from 1.99 to about 1.8 hits,
  more in line with the 1.3x physical specials (1.45 - 1.6 hits). Bahamut (2.33) is the summon's own power, the same
  as for a human caster. It stays.
- **MR3 Early monster rows 169-173** (a second Red Panther, Goblin, Black Goblin, Bomb and Chocobo). N3 left them out:
  their PA is 86-99 (the main rows are 115-131) and their HP multiplier is 96-114 (main rows 69-78). So they have about
  45% more HP and about 25% less punch than their twins. I don't know yet which battles place them. Options: **a)**
  give them their main row's stats; **b)** keep them as a tougher, softer-hitting early version; **c)** first find
  where they spawn.
- **MR4 Elements:**
  - The plain Dragon, the three Behemoths and the Pig line have no elements at all.
  - Proposal: Behemoths weak to Ice (their Gigaflare is fire). The plain Dragon halves Earth. The Pig line stays
    plain on purpose.
  - The Bomb line halves Ice (vanilla data). That's odd for a fire body; my proposal is weak to Ice and Water.
- **MR5 Evasion:**
  - Jura Aevis, Steelhawk and Cockatrice have 50% class evasion. With our armor evasion that's the hardest target
    in the game for physical attacks.
  - Proposal: 35, so the Ghoul line's 40 is the top.
  - The Pig line's 36-42 stays: small, hard-to-hit pigs are part of the pig feel.
- **MR6 Magick evasion per family** (job M-Ev, the new cell). Rule: spirits, eyes and magical families evade magick,
  and beasts don't. The third variant of a family gets +5.

| Family | M-Ev | Family | M-Ev |
|---|---|---|---|
| Chocobos | 0 | Pigs | 0 |
| Goblins | 0 | Dryad / Treants | 15 |
| Bombs | 10 | Wisenkin / Minotaur / Sekhret | 0 |
| Panthers | 0 | Malboros | 5 |
| Piscodaemons | 15 | Behemoths | 10 |
| Skeletons | 10 | Dragons | 10 |
| Ghouls | 25 | Hydras | 15 |
| Floating Eyes | 20 | Story bosses and Lucavi | 0 (they already have Magick Counter / Swiftspell) |
| Jura Aevis | 5 | | |

  Only evadable spells roll it (research/evadable_abilities.md), so damage magick is hit, and Geomancy, Iaido and
  summons aren't.
- **MR7 Skill texts:** the N3 descriptions (tools/monster_n3_text.py) still give the N3 multiples. If MR1 or MR2
  change, the "Scaling" lines and the hit counts in those texts change with them, and nothing else needs text.
- **Statuses:** I found nothing out of line. The status skills (Eye Gouge, Venom Fang, Sleep Touch, Bewitching Gaze,
  Dread Gaze, Doom, Level Drain, Malboro Spores) keep their vanilla hit rates, and Regenerate / Vanish / Counter
  innates fit their families.

**Needs Regabond's call:** MR1 a/b, MR2 yes/no, MR3 a/b/c, MR4, MR5, the MR6 table.
