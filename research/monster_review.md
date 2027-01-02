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

---
## Part 2: every monster ability (2027-01-02) - proposals, nothing built

This part has one line per ability that a normal monster uses (jobs 94-141).

- Sources: the action records in the exe with our overrideabilityactiondata on top, the inflict rows, the AI bit
  (bit 31 of the ability's AI hints), and today's ability.en texts.
- "Hits" = damage at Lv30 in player hits on the target Squire (see the model above). Empty = no damage.
- Formula numbers are decimal.
- Status: "(one)" = one of the list at random, "(each)" = each rolled separately, "(cure)" = removes them.

| Ability | Used by (hits at Lv30) | Formula X/Y | Range / area / vert | Element | Status | Evade | AI | Flag |
|---|---|---|---|---|---|---|---|---|
| Regen | Hydra | 11 170/0 | 3/2/0 | - | Regen | no | yes |  |
| Protect | Behemoth | 11 200/0 | 3/1/1 | - | Protect | no | yes |  |
| Esuna | Piscodaemon | 11 190/0 | 3/1/2 | - | Stone/Blind/Confuse/Silence/Berserk/Toad/Poison/Sleep/Immobilize/Disable (cure) | no | yes |  |
| Fira | Grenade 1.47 | 8 0/17 | 2/2/1 | Fire | - | yes | yes |  |
| Haste | Behemoth King | 11 180/0 | 3/1/1 | - | Haste | no | yes |  |
| Stop | Ghast | 10 110/0 | 3/1/0 | - | Stop | yes | yes |  |
| Quick | Floating Eye | 18 140/0 | 3/0/0 | - | - | no | yes |  |
| Corruption | Revenant | 10 100/0 | 3/0/0 | - | Undead | yes | yes |  |
| Trepidation | Floating Eye | 97 140/30 | 3/0/0 | - | - | yes | yes |  |
| Harmony | Ochu | 10 200/0 | 3/0/0 | - | Float/Reraise/Invisible/Regen/Protect/Shell/Haste/Faith/Reflect (cure) | no | yes |  |
| Titan | Minotaur 1.32 | 8 0/14 | 2/2/6 | Earth | - | no | yes |  |
| Bahamut | Greater Hydra 2.33 | 8 0/27 | 2/4/3 | - | - | no | yes | MR2 (kept) |
| Sylph | Greater Malboro | 10 150/0 | 2/3/3 | - | Silence | no | yes |  |
| Bizen Osafune | Dark Behemoth | 33 0/2 | 0/2/3 | - | - | no | yes |  |
| Pummel | Malboro 1.69 | 50 9/0 | 1/0/1 | - | - | yes | yes |  |
| Chakra | Hydra | 52 0/3 | 0/1/0 | - | - | no | yes |  |
| Revive | Dragon, Blue Dragon, Red Dragon | 53 70/20 | 1/0/0 | - | KO (cure) | no | yes |  |
| Steal Helm | Steelhawk | 38 40/0 | 1/0/1 | - | - | yes | yes |  |
| Torrent | Jura Aevis 1.44 | 36 25/2 | 5/0/1 | Water | Toad | no | yes |  |
| Tanglevine | Dryad 1.57 | 36 12/2 | 5/0/1 | - | Stop | no | yes |  |
| Wind Blast | Jura Aevis 1.44 | 36 40/2 | 5/1/1 | Wind | Slow | no | yes |  |
| Rend Armor | Wisenkin | 37 0/40 | 0/0/0 | - | - | yes | yes |  |
| Focus | Chocobo | 54 0/1 | 0/0/0 | - | - | no | yes |  |
| Throw Stone | Goblin 0.33 | 55 0/2 | 2/0/0 | - | - | yes | yes | MR8 |
| Salve | Red Panther, Bonesnatch, Dryad, Treant | 56 0/0 | 1/0/2 | - | Blind/Silence/Poison (cure) | no | yes |  |
| Chant | Skeleton | 60 0/0 | 1/0/3 | - | - | no | yes |  |
| Shout | Dragon | 59 10/1 | 0/0/0 | - | - | no | no | MR9 |
| Nether Ashura | Ahriman 1.15 | 31 10/37 | 4/1/3 | Fire | - | no | yes |  |
| Manaburn | Ghoul | 68 0/0 | 5/0/3 | - | - | no | yes |  |
| Blood Drain | Vampire Cat | 71 0/25 | 1/0/0 | - | Vampire | no | yes |  |
| Bomblet | Bomb 1.22, Grenade 1.61, Exploder 1.45 | 49 0/0 | 1/0/0 | - | - | yes | yes |  |
| Zombie | Skeletal Fiend | 10 190/0 | 4/0/0 | - | Undead | yes | yes |  |
| Ice Breath | Blue Dragon 1.99 | 78 0/5 | 2/2/2 | Ice | - | yes | yes | MR10 |
| Fire Breath | Red Dragon 1.99 | 78 0/5 | 2/2/2 | Fire | - | yes | yes | MR10 |
| Thunder Breath | Blue Dragon 1.99, Red Dragon 1.99 | 78 0/5 | 2/2/2 | Lightning | - | yes | yes | MR10 |
| Choco Beak | Chocobo 1.13, Black Chocobo 1.25, Red Chocobo 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Choco Pellets | Black Chocobo 1.61, Red Chocobo 1.45 | 49 0/0 | 3/0/0 | - | - | yes | yes |  |
| Choco Meteor | Black Chocobo 1.99, Red Chocobo 1.99 | 78 0/8 | 5/0/0 | - | - | no | yes | MR14 |
| Choco Esuna | Chocobo, Black Chocobo | 81 65/0 | 0/1/2 | - | Stone/Blind/Silence/Poison/Stop/Immobilize/Disable (cure) | no | yes |  |
| Choco Cure | Chocobo, Red Chocobo | 76 0/6 | 0/1/2 | - | - | no | yes |  |
| Tackle | Goblin 1.13, Black Goblin 1.25 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Goblin Punch | Goblin, Black Goblin, Gobbledygook | 79 35/0 | 1/0/1 | - | - | yes | yes |  |
| Spin Punch | Black Goblin 1.61 | 49 0/0 | 0/1/1 | - | - | no | yes |  |
| Eye Gouge | Goblin, Gobbledygook | 51 30/0 | 1/0/2 | - | Blind | yes | yes |  |
| Bloodfeast | Gobbledygook | 77 30/75 | 1/0/0 | - | - | yes | yes |  |
| Bite | Bomb 1.25, Grenade 1.25, Exploder 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Self-Destruct | Bomb, Grenade, Exploder | 82 0/0 | 0/2/3 | - | Oil | no | yes |  |
| Flame Attack | Bomb 1.22 | 78 0/6 | 3/0/0 | Fire | - | yes | yes |  |
| Spark | Exploder 1.22 | 78 0/6 | 0/2/1 | Fire | - | no | yes | MR11 |
| Claw | Red Panther 1.13, Coeurl 1.25, Vampire Cat 1.13 | 1 0/0 | 1/0/3 | - | - | yes | yes |  |
| Cat Scratch | Red Panther 1.45, Coeurl 1.61, Vampire Cat 1.45 | 49 0/8 | 1/0/2 | - | - | yes | yes |  |
| Blaster | Coeurl, Vampire Cat | 61 30/0 | 3/0/0 | - | Stone/Stop (one) | yes | yes |  |
| Venom Fang | Red Panther, Coeurl | 51 25/0 | 1/0/2 | - | Poison | yes | yes |  |
| Tentacles | Piscodaemon 1.13, Squidraken 1.13, Mindflayer 1.25, Malboro 1.13, Ochu 1.13, Greater Malboro 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Ink | Piscodaemon, Squidraken, Mindflayer | 51 35/0 | 2/2/2 | - | Blind | yes | yes |  |
| Dischord | Piscodaemon, Squidraken | 56 0/0 | 0/2/1 | - | Float/Reraise/Invisible/Regen/Protect/Shell/Haste/Faith/Reflect (cure) | no | yes |  |
| Mind Blast | Squidraken, Mindflayer | 61 35/0 | 3/1/1 | - | Confuse/Berserk (one) | no | yes |  |
| Level Drain | Mindflayer | 89 60/0 | 4/0/0 | - | - | no | yes |  |
| Chop | Skeleton 1.25, Bonesnatch 1.25, Skeletal Fiend 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Thunder Anima | Skeleton 1.22 | 78 0/6 | 3/0/0 | Lightning | - | yes | yes |  |
| Water Anima | Skeleton 1.22, Bonesnatch 1.33 | 78 0/6 | 3/0/0 | Water | - | yes | yes |  |
| Ice Anima | Bonesnatch 1.33, Skeletal Fiend 1.22 | 78 0/6 | 3/0/0 | Ice | - | yes | yes |  |
| Wind Anima | Skeletal Fiend 1.22 | 78 0/6 | 3/0/0 | Wind | - | yes | yes |  |
| Ectoplasm | Ghoul 1.25, Ghast 1.25, Revenant 1.13 | 1 0/0 | 3/0/0 | - | - | yes | yes |  |
| Zombie Touch | Revenant | 51 30/0 | 1/0/2 | - | Undead | yes | yes |  |
| Sleep Touch | Ghoul | 51 25/0 | 1/0/2 | - | Sleep | yes | yes |  |
| Drain Touch | Ghast, Revenant | 77 60/34 | 1/0/2 | - | - | yes | yes |  |
| Oily Touch | Black Goblin, Ghoul, Ghast | 51 35/0 | 1/0/2 | - | Oil | yes | yes |  |
| Wing Buffet | Floating Eye 1.13, Ahriman 1.25, Plague Horror 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Bewitching Gaze | Ahriman, Plague Horror | 80 35/0 | 3/0/0 | - | Stone/Blind/Silence/Immobilize/Disable (one) | yes | yes |  |
| Dread Gaze | Floating Eye, Ahriman, Wisenkin | 98 40/10 | 3/0/0 | - | - | yes | yes |  |
| Beam | Plague Horror | 86 55/2 | 4/0/0 | - | - | no | yes |  |
| Doom | Plague Horror | 61 40/0 | 3/0/0 | - | Doom | no | yes |  |
| Talon Dive | Jura Aevis 1.13, Steelhawk 1.13, Cockatrice 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Beak | Steelhawk, Cockatrice | 51 22/0 | 1/0/0 | - | Stone | yes | yes |  |
| Glitterlust | Steelhawk | 39 200/0 | 1/0/1 | - | - | yes | no | AI off (vanilla) |
| Featherbomb | Jura Aevis 1.22, Cockatrice 1.22 | 78 0/6 | 3/0/0 | - | - | no | yes |  |
| Peck | Cockatrice | 85 45/2 | 1/0/1 | - | - | yes | yes |  |
| Reckless Charge | Pig 0.8, Swine 1.05, Wild Boar 1.45 | 1 0/0 | 1/0/0 | - | Confuse | yes | yes | MR8 (Pig) |
| Snort | Swine, Wild Boar | 41 40/0 | 1/0/1 | - | Charm | no | yes |  |
| Squeal | Pig | 53 70/100 | 1/0/1 | - | KO (cure) | no | yes |  |
| Toot | Swine | 56 0/0 | 1/0/1 | - | Confuse/Sleep (one) | no | yes |  |
| Bequeath Bacon | Wild Boar | 87 0/0 | 1/0/1 | - | Crystal | no | yes |  |
| Leaf Rain | Dryad 1.33, Treant 1.22, Elder Treant 1.33 | 78 0/6 | 0/1/0 | - | - | no | yes |  |
| Guardian Nymph | Dryad, Elder Treant | 81 45/0 | 0/1/0 | - | Protect | no | yes |  |
| Shell Nymph | Treant, Elder Treant | 81 45/0 | 0/1/0 | - | Shell | no | yes |  |
| Life Nymph | Treant | 76 0/6 | 0/1/0 | - | - | no | yes |  |
| Magick Nymph | Elder Treant | 84 0/1 | 0/1/0 | - | - | no | yes |  |
| Pickaxe | Wisenkin 1.13, Minotaur 1.13, Sekhret 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Feral Spin | Minotaur 1.45 | 49 0/1 | 0/1/1 | - | - | no | yes |  |
| Earthsplitter | Sekhret 1.33 | 78 0/6 | 0/2/1 | Earth | - | no | yes |  |
| Beef Up | Gobbledygook, Wisenkin, Sekhret | 54 0/2 | 0/0/0 | - | - | no | yes |  |
| Breathe Fire | Minotaur 1.99, Sekhret 1.99 | 78 0/8 | 2/2/2 | Fire | - | yes | yes | MR10 |
| Lick | Malboro, Ochu | 56 0/0 | 1/0/0 | - | Reflect | no | yes |  |
| Goo | Ochu | 56 0/0 | 1/0/1 | - | Immobilize | yes | yes |  |
| Bad Breath | Malboro, Greater Malboro | 56 0/0 | 0/2/0 | - | Stone/Blind/Confuse/Silence/Oil/Toad/Poison/Sleep (each) | no | yes |  |
| Malboro Spores | Greater Malboro | 88 5/0 | 1/0/0 | - | - | yes | yes |  |
| Gore | Behemoth 1.13, Behemoth King 1.13, Dark Behemoth 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Heave | Behemoth 1.45, Behemoth King 1.45, Dark Behemoth 1.45 | 49 0/2 | 1/0/0 | - | KO | yes | yes | MR12 |
| Twister | Behemoth King | 83 50/34 | 4/2/2 | Wind | - | no | yes |  |
| Almagest | Dark Behemoth | 67 0/0 | 4/2/1 | - | - | no | yes |  |
| Gigaflare | Behemoth 1.99 | 78 0/8 | 4/2/0 | - | - | no | yes | MR2 |
| Charge | Dragon 1.13, Blue Dragon 1.13, Red Dragon 1.13 | 1 0/0 | 1/0/2 | - | - | yes | yes |  |
| Tail Sweep | Dragon 1.69 | 49 0/15 | 2/0/2 | - | - | yes | yes | MR11 |
| Tri-Attack | Hydra 1.13, Greater Hydra 1.13 | 1 0/0 | 1/1/1 | - | - | yes | yes | MR11 |
| Tri-Breath | Hydra, Tiamat | 83 120/50 | 2/2/2 | - | - | yes | yes | MR13 |
| Tri-Thunder | Greater Hydra 1.82, Tiamat 1.99 | 78 2/8 | 4/1/0 | Lightning | - | no | yes | MR2 |
| Tri-Flame | Greater Hydra 1.82, Tiamat 1.99 | 78 2/8 | 4/1/0 | Fire | - | no | yes | MR2 |
| Dark Whisper | Tiamat 1.99 | 78 5/8 | 4/1/0 | Dark | KO/Sleep (each) | no | yes | MR12 |

### Flagged
- **MR8 Throw Stone is useless.**
  - 0.33 hits. It's the Goblin's only ranged option (formula 55, PA x 1..2, "varies greatly").
  - Proposal: move it to formula 49 at 0.8 of the monster's attack, like the M4b specials. Range 2 and knockback stay.
  - The Pig's Reckless Charge (0.8 hits) stays weak on purpose; it's part of the pig feel.
- **MR9 The Dragon never uses Shout.** Its AI bit is off, so the AI never picks it.
  - Proposal: turn the AI bit on.
  - Glitterlust's bit stays off, as in vanilla.
- **MR10 Breath texts and evasion.**
  - Ice, Fire and Thunder Breath and Breathe Fire hit an area (area 2), but the text says "a distant unit".
    Proposal: "distant units".
  - The breaths can be evaded, while the other 1.5x signature skills (Choco Meteor, Gigaflare, Tri-Flame,
    Tri-Thunder) can't. Options: **a)** leave it (a breath is aimed, so it can be dodged); **b)** make them all sure
    hits. My pick: a).
- **MR11 Other texts that don't match the data.**
  - Tail Sweep reaches 2 tiles but says "an adjacent unit". Proposal: "a unit up to 2 tiles away".
  - Tri-Attack hits the target and the tiles around it (area 1) but says "an adjacent unit". Proposal: "an adjacent
    unit and those beside it".
  - Spark's text says it restores the user's HP. The record has no heal part, so I expect it doesn't. I'd check it in
    a test before changing the text.
- **MR12 Instant KO on strong hits.**
  - Heave (1.45 hits) and Dark Whisper (1.99 hits) can also KO at once.
  - Under the new pacing, a KO roll on top of a heavy hit is harsh.
  - Proposal: keep the KO at a lower chance, or swap Heave's KO for knockback.
- **MR13 Tri-Breath** (Hydra, Tiamat) takes 50% of max HP in a radius-2 area.
  - It scales with our higher HP, but it's the strongest monster skill by far.
  - Proposal: 40%, nearer Twister (34%).
- **MR14 Choco Meteor** does 1.99 hits at range 5, as a sure hit with no charge time. The Black and Red Chocobo have
  it in Chapters 1-2.
  - Proposal: range 5 -> 4 plus MR2's 1.35x, or CT 2 so it can be stepped away from.

**Checked and fine:**
- every status skill's hit rate (vanilla);
- the heals: Choco Cure, Life Nymph, Magick Nymph, Chakra, Salve;
- the buffs: Focus, Beef Up, the Nymphs;
- Esuna, Harmony, Dischord, Level Drain, Malboro Spores, Self-Destruct, Bequeath Bacon;
- every AI bit except Shout's.

The Geomancy texts (Torrent, Tanglevine, Wind Blast) are shared with the Geomancer, so they show a "Geomancer bonus"
line that means nothing for a monster. I'd leave it.

**Needs Regabond's call:** MR8-MR14.

---
## Regabond's picks (2027-01-02) and what is built

- **MR1 a:** natural weapon power stays 5.5.
- **MR2 yes, built:** the signature skills (Choco Meteor, Breathe Fire, Gigaflare, Ice / Fire / Thunder Breath,
  Tri-Flame, Tri-Thunder, Dark Whisper) are 1.35x the monster's attack (was 1.5), MonkArts.MonsterMagicPercent 150 ->
  135. About 1.8 of a player hit at Lv30 (was 2.0). Their texts give no multiple, so no text change.
- **MR3 c, built:**
  - In the game's battle entries, only row 169 (the second Red Panther) is used: battles 513 and 527 (WotL's added
    battles, one enemy in 513, one parked ally in 527). Rows 170-173 appear in no battle entry.
  - MonsterTwins.cs: at battle load, any entry on 169-173 takes its main row (103, 97, 98, 100, 94).
  - So the five rows are free for other use. Their own data stays, unused. Tests\nomonstertwins.txt turns it off.
- **MR4, built:**
  - **Behemoths** (Behemoth, Behemoth King, Dark Behemoth) are weak to **Lightning** (they had no elements).
    - Why Lightning over Dark:
      - Only one family (the Piscodaemons) was weak to Lightning.
      - Almost every party has Lightning (Thunder spells, Thunder Rod, Lightning Bow), so the weakness gets used.
      - Dark damage is rare on the player side.
      - "Dark Behemoth weak to Dark" would read wrong.
  - **Bombs:** weak to Ice and Water; the half-Ice is gone.
  - **Plain Dragon:** halves Earth (Regabond's yes, 2027-01-02, built).
  - The monster job texts show the new element lines (tools/mr4_job_text.py).
- **MR5 yes, built:** Jura Aevis, Steelhawk and Cockatrice class evasion 50 -> 35.
- **MR6 yes, built:** monster magick evasion in JobMagickEvasion.txt (the family table above; the third variant +5;
  rows 169-173 as their main row). The job texts got their "Magick evasion N%." (tools/job_mev_text.py).
- **MR7, built (tools/mr7_text.py):** "distant units" for Ice / Fire / Thunder Breath, Breathe Fire and Ink (all hit an
  area). Tail Sweep: "a unit up to 2 tiles away". Tri-Attack: "an adjacent unit and those beside it".
  - Spark (tested 2027-01-02): an Exploder's Spark hit three units and gave its user no HP, so the text lost "while
    restoring one's HP" (tools/mr7_text.py).
- **MR8-MR14:** waiting for Regabond's picks (their text fixes are done under MR7).

### MR8-MR14 picks (Regabond 2027-01-02)
- **MR8:** no change. Throw Stone is the ability Squires share, a weak backup ranged attack on purpose.
- **MR9, built (ShoutAi.cs):** the Dragon now uses Shout.
  - Shout's AI hint word goes 0x40008009 -> 0x80008009 (bit 31, as on Focus and Beef Up).
  - Tests\noshoutai.txt turns it off.
- **MR10 / MR11, built:** texts fixed (see MR7 above).
  - A second pass over every monster ability, comparing range and area with the wording ("distant" / "adjacent",
    singular / plural, self), found nothing else.
  - Spark's heal line: fixed after the 2027-01-02 test (no heal).
- **MR12, built:** Heave always knocks the target back and no longer rolls its KO.
  - The push is the game's own knockback step, as for flails (WeaponHooks). Tests\noheaveknockback.txt turns it off.
  - New text: "Attacks an adjacent unit and knocks it back."
  - Dark Whisper is unchanged.
- **MR13, built:** Tri-Breath takes 40% of max HP (Y 50 -> 40).
- **MR14, built:** Choco Meteor range 5 -> 4. The 1.35x multiplier came with MR2.
- **Tool:** tools/mr_picks_data.py (Tri-Breath, Choco Meteor, Heave text).
