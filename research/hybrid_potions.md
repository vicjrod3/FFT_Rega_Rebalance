# Hybrid potions: model (2026-12-23; approved idea, not built)

Regabond approved potions/ethers that restore a fixed amount plus a share of the max. Proposal: about half the
old flat amount plus 10/20/30% of max HP. Player HP from balance/pacing.py (our growth, best shop gear by level).

| Unit | Lv | Max HP | Potion now → hybrid | Hi-Potion now → hybrid | X-Potion now → hybrid |
|---|---|---|---|---|---|
| Knight (armor+helm) | 10 | 137 | 30 (21%) → 33 (24%) | 60 (43%) → 67 (48%) | 120 (87%) → 121 (88%) |
| Knight (armor+helm) | 20 | 213 | 30 (14%) → 41 (19%) | 60 (28%) → 82 (38%) | 120 (56%) → 143 (67%) |
| Knight (armor+helm) | 30 | 288 | 30 (10%) → 48 (16%) | 60 (20%) → 97 (33%) | 120 (41%) → 166 (57%) |
| Knight (armor+helm) | 50 | 447 | 30 (6%) → 64 (14%) | 60 (13%) → 129 (28%) | 120 (26%) → 214 (47%) |
| Knight (armor+helm) | 70 | 542 | 30 (5%) → 74 (13%) | 60 (11%) → 148 (27%) | 120 (22%) → 242 (44%) |
| Knight (armor+helm) | 99 | 622 | 30 (4%) → 82 (13%) | 60 (9%) → 164 (26%) | 120 (19%) → 266 (42%) |
| Black Mage (robe+hat) | 10 | 68 | 30 (44%) → 26 (38%) | 60 (88%) → 53 (77%) | 120 (176%) → 100 (147%) |
| Black Mage (robe+hat) | 20 | 98 | 30 (30%) → 29 (29%) | 60 (61%) → 59 (60%) | 120 (122%) → 109 (111%) |
| Black Mage (robe+hat) | 30 | 143 | 30 (20%) → 34 (23%) | 60 (41%) → 68 (47%) | 120 (83%) → 122 (85%) |
| Black Mage (robe+hat) | 50 | 225 | 30 (13%) → 42 (18%) | 60 (26%) → 85 (37%) | 120 (53%) → 147 (65%) |
| Black Mage (robe+hat) | 70 | 272 | 30 (11%) → 47 (17%) | 60 (22%) → 94 (34%) | 120 (44%) → 161 (59%) |
| Black Mage (robe+hat) | 99 | 330 | 30 (9%) → 53 (16%) | 60 (18%) → 106 (32%) | 120 (36%) → 179 (54%) |

- Proposed: Potion 20 + 10%, Hi-Potion 40 + 20%, X-Potion 80 + 30% of max HP; Ether 10 + 10%, Hi-Ether 25 + 20% of
  max MP. Elixir stays full.
- Early game (Lv10) they heal about what they do now; late game a Potion is still ~13% of a Knight's HP instead of 5%,
  and an X-Potion ~43% instead of 19%.
- Against the pacing (a player takes 5-9 hits to fall): a Potion undoes about one hit at every level, an X-Potion
  about three. Monster HP isn't involved unless monsters use items (they don't; enemy Chemists heal humans).
- Build: item heals use the item formula with X = the amount; the % part needs a hook in that formula (add
  max HP x p% to the result), plus new description lines ("HP: 20 + 10%"). Low risk, one hook, after Regabond's OK on
  the numbers.


## Built in 2.11.0 (src/RegabondMod/PotionHooks.cs)
- Formulas 0x48 (0x308C30, HP) and 0x49 (0x306BD0, MP) are wrapped: the game's amount (X x 10) is replaced after the
  original runs, so the undead case (0x306378 keeps it as damage) and the preview stay the game's. Items, Throw
  Items, Auto-Potion and enemy item use all go through these formulas. Elixir (0x4A) unchanged.
- Auto-Potion (Regabond, best fit): the game's pick loop at 0x283036 (first in stock of table 0x7154B8 = Potion,
  Hi-Potion, X-Potion) is replaced by a call to PotionHooks.Pick: the smallest potion whose heal covers max HP - HP,
  else the largest in stock. Units flagged +0x1EE & 0x30 still always use a Potion (the game's branch before it).
  The battle log writes "auto-potion:" lines with the missing HP, stock and pick.
- Open: whether HP at the pick is already after the hit (assumed; the log line will show it).
