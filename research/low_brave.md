# What low Brave could be good for (2026-12-20)

**Today:**
- High Brave helps: reactions trigger at Brave %; katana, knight-sword and bare-hand damage scale with it.
- Low Brave only helps Treasure Hunter (move-find items), which Regabond already has in mind.

**Below:** procs and statuses that would scale with *low* Brave. All need the battle-code hook. With the damage and proc
routines found, each is a small addition.

| # | Idea | Rule (Brave 30 → value) | Feel |
|---|---|---|---|
| 1 | **Defensive reactions use low Brave** | reactions that protect or flee (Parry, Reflexes-style dodges, Auto-Potion, Regenerate, Absorb MP, Critical: Quick) trigger at (100 − Brave)% instead of Brave% (70%) | the big one: brave units hit back, cautious units survive. Gives every Brave value a role |
| 2 | Cautious evasion | + (100 − Brave) / 5 % physical evasion (+14%) | timid units are harder to pin down |
| 3 | Dirty fighting | knife, ninja-blade and bow status procs: 19% + (100 − Brave) / 4 (36%) | Poison or Blind on hit from a sneaky fighter; pairs with "knives bring utility" |
| 4 | Resist bravado statuses | Berserk, Traitor (Entice) and Charm land (100 − Brave) / 2 % less often (−35%) | a fearful unit won't charge in or be lured |
| 5 | Fear statuses land more | Sleep, Confuse, Doom land Brave / 4 % less on brave units, so more on timid ones | the flip side of 4, so low Brave isn't free |
| 6 | Careful hands | Items and Throw: + (100 − Brave) / 2 % healing / hit (+35%) | Chemists and Ninjas don't need courage |
| 7 | Steal and Talk | Steal, Entice: + (100 − Brave) / 5 % hit (+14%) | thieves and silver tongues |
| 8 | Run for it | Move +1 while at critical HP if Brave < 50 | they flee, then come back |

**Recommendation:**
- Build **1** first: it's thematic, easy to explain, and makes low Brave a real build choice.
- Then **3** (it fits the knife-utility goal) and **4** + **5** as a pair.

**Text:** each idea needs one line in the help text for Brave, and in the descriptions of the abilities it touches.
