# Status scaling and low-Brave rewards (ideas, 2026-12-20)

## Which stat a status chance scales with

**Abilities: a data choice.**
- An ability's hit chance comes from its formula, and the formula sets the stat. So each status ability can be moved
  to the stat that suits it by changing its formula id, with the X value for the base chance.

| Scales with | Formulas | Example use |
|---|---|---|
| MA × Faith (caster's and target's) | 10 (hostile), 11 (friendly) | magick statuses (Poison, Slow, Sleep) |
| MA, no Faith | 61, 65, 80/81 | "spiritual" or Talk-style ones that shouldn't care about faith |
| PA | 43 (plus stat drain), 51, 53 | physical tricks: Rend, leg/arm strikes |
| Speed | 63, 64 (Undead only) | Leg Shot, Arm Shot, Seal Evil: quick, precise moves |
| Brave | none in data | would need a hook |
| flat | 28/29 (X %), 56 (100 %) | performances, monster breaths |

**Weapon on-hit statuses (the 19% procs): code.**
- The chance doesn't scale with anything today. Scaling it (e.g. 10% + PA, or + Brave/5) needs a hook in the same
  weapon-damage code as the gun and axe/flail hooks.
- Cheap to add once that hook exists.

## Low-Brave rewards

**Vanilla:**
- Low Brave is nearly all downside: fewer reactions (they fire at Brave %), lower katana and knight-sword damage, and
  fists hit for PA × Brave.
- The exception is Treasure Hunter (Move-Find Item), which finds the rare item at low Brave.

**No damage or hit formula in the data uses "100 − Brave"**, so anything new here needs a hook. Ideas, most natural
first:

| Idea | Effect | Feel |
|---|---|---|
| Cautious evasion | + (100 − Brave) / 5 % physical evasion (Brave 30 gives +14%) | timid units dodge more: the main counterweight to fewer reactions |
| Survival instinct | low-Brave units get a little extra Speed or Move while at critical HP | they run, then come back |
| Careful hands | Items, Throw and Steal succeed more often (or heal more) at low Brave | support and thief play for timid units |
| Steady aim | bows and guns get + (100 − Brave) / 10 % hit chance | snipers don't need courage |
| Treasure Hunter | keep vanilla | already a low-Brave perk |

- I'd start with **Cautious evasion**: one hook in the hit-chance step, easy to explain in the job and Brave help text.

## Recruits (Regabond, 2026-12-20)

- Cost, EXP and JP of new recruits follow the **average level of the party's top 5 units**.
- **No pre-learned abilities.**
- Implementation goes in research/code_features.md, part 2: a fix-up after the hire. It needs the roster record layout
  (level, EXP, JP and learned-ability bits) and the Guild's fee routine.
