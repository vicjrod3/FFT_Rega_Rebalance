# Can proc and status chances be changed? (research, 2026-12-20)

**Short answer:**
- **Ability status chances can be changed:** they're data, the X (or Y) value in `overrideabilityactiondata`, which
  Regabond already ships.
- **Weapon on-hit procs can't:** the chance is fixed in the game code.
- **Reactions:** they fire at the unit's Brave %, fixed in code. The only lever is Brave itself.

## 1. Weapon on-hit effects

**Status procs** (formula 1/5 with an ItemOptions entry):
- `ItemWeaponData.OptionsAbilityId` points at an `ItemOptionsData` row.
- That row only holds **which** statuses and how they're picked:
  - `AllOrNothing`: all of them or none;
  - `Random`: one of the list;
  - `Separate`: each one rolled on its own;
  - `Cancel`: removes the statuses instead.
- **There's no chance field.** The roll is in the game code (FFT's weapon status rate, commonly given as 19%).

**Spell procs** (formula 2):
- The formula itself is defined as "Dmg [Weapon] **19%** Cast Spell".
- The chance is part of the formula, and no table holds it.
- Regabond uses this for axes (Ashura) and flails (Rush).

**What data can do:**
- Pick a different status, or several (`Separate` rolls each one, so 2 statuses = 2 chances).
- Switch a weapon to an ability formula with its own fixed effect (45/46/47/48), at the cost of the proc.
- An actual rate change (say 19% → 25%) needs a **code hook** on the proc roll. That's the same kind of battle-code hook
  as the axe-roll idea: real effort and conflict risk. Not recommended for now.

## 2. Ability status chances (data, changeable)

- Hit chance comes from the formula plus X (sometimes Y), and X lives in `overrideabilityactiondata`.
- Magick formulas (`F(...)`) also multiply by the caster's and target's Faith.
- Regabond currently overrides **none** of these X values, so they're all vanilla.
- Raising or lowering one is a one-cell change, and it could sit behind a Configure Mod option like Spell power.
- Below: every ability whose hit chance is not a flat 100%, from the vanilla action data in the Mod Studio
  (`data/AbilityActionDefaults.txt` + `FormulaNames.txt`).

<details><summary>All 160 status/hit-chance abilities (vanilla)</summary>

| Id | Ability | Formula | Hit chance | Regabond X |
|---|---|---|---|---|
| 0 | None | 13 | (MA+0) x Faith%s | — |
| 5 | Raise | 13 | (MA+180) x Faith%s | — |
| 6 | Arise | 13 | (MA+160) x Faith%s | — |
| 7 | Reraise | 11 | (MA+140) x Faith%s | — |
| 8 | Regen | 11 | (MA+170) x Faith%s | — |
| 9 | Protect | 11 | (MA+200) x Faith%s | — |
| 10 | Protectja | 11 | (MA+120) x Faith%s | — |
| 11 | Shell | 11 | (MA+200) x Faith%s | — |
| 12 | Shellja | 11 | (MA+120) x Faith%s | — |
| 13 | Wall | 11 | (MA+140) x Faith%s | — |
| 14 | Esuna | 11 | (MA+190) x Faith%s | — |
| 28 | Poison | 10 | (MA+160) x Faith%s | — |
| 29 | Toad | 10 | (MA+120) x Faith%s | — |
| 30 | Death | 14 | (MA+100) x Faith%s | — |
| 32 | Haste | 11 | (MA+180) x Faith%s | — |
| 33 | Hasteja | 11 | (MA+240) x Faith%s | — |
| 34 | Slow | 10 | (MA+180) x Faith%s | — |
| 35 | Slowja | 10 | (MA+240) x Faith%s | — |
| 36 | Stop | 10 | (MA+110) x Faith%s | — |
| 37 | Immobilize | 10 | (MA+190) x Faith%s | — |
| 38 | Float | 11 | (MA+140) x Faith%s | — |
| 39 | Reflect | 11 | (MA+180) x Faith%s | — |
| 41 | Quick | 18 | (MA+140) x Faith%s | — |
| 42 | Gravity | 9 | (MA+190) x Faith%s | — |
| 43 | Graviga | 9 | (MA+120) x Faith%s | — |
| 46 | Umbra | 10 | (MA+200) x Faith%s | — |
| 47 | Empowerment | 15 | (MA+160) x Faith%s | — |
| 48 | Invigoration | 16 | (MA+160) x Faith%s | — |
| 49 | Belief | 10 | (MA+150) x Faith%s | — |
| 50 | Disbelief | 10 | (MA+150) x Faith%s | — |
| 51 | Corruption | 10 | (MA+100) x Faith%s | — |
| 52 | Quiescence | 10 | (MA+180) x Faith%s | — |
| 53 | Fervor | 10 | (MA+120) x Faith%s | — |
| 54 | Trepidation | 97 | (MA+140) x Faith%s | — |
| 55 | Delirium | 10 | (MA+130) x Faith%s | — |
| 56 | Harmony | 10 | (MA+200) x Faith%s | — |
| 57 | Hesitation | 10 | (MA+185) x Faith%s | — |
| 58 | Repose | 10 | (MA+170) x Faith%s | — |
| 59 | Induration | 10 | (MA+120) x Faith%s | — |
| 65 | Golem | 20 | MA+200 | — |
| 66 | Carbuncle | 11 | (MA+150) x Faith%s | — |
| 71 | Sylph | 10 | (MA+150) x Faith%s | — |
| 73 | Lich | 9 | (MA+160) x Faith%s | — |
| 86 | Seraph Song | 28 | 100 | — |
| 87 | Life's Anthem | 28 | 100 | — |
| 88 | Rousing Melody | 28 | 50 | — |
| 89 | Battle Chant | 28 | 50 | — |
| 90 | Magickal Refrain | 28 | 50 | — |
| 91 | Nameless Song | 28 | 50 | — |
| 92 | Finale | 28 | 50 | — |
| 93 | Witch Hunt | 29 | 100 | — |
| 94 | Mincing Minuet | 29 | 100 | — |
| 95 | Slow Dance | 29 | 50 | — |
| 96 | Polka | 29 | 50 | — |
| 97 | Heathen Frolic | 29 | 50 | — |
| 98 | Forbidden Dance | 29 | 50 | — |
| 99 | Last Waltz | 29 | 34 | — |
| 104 | Doom Fist | 80 | MA+50 | — |
| 105 | Purification | 51 | PA+120 | — |
| 107 | Revive | 53 | PA+70 | — |
| 108 | Steal Gil | 39 | Speed+200 | — |
| 109 | Steal Heart | 41 | MA+50 | — |
| 110 | Steal Helm | 38 | Speed+40 | — |
| 111 | Steal Armor | 38 | Speed+35 | — |
| 112 | Steal Shield | 38 | Speed+35 | — |
| 113 | Steal Weapon | 38 | Speed+30 | — |
| 114 | Steal Accessory | 38 | Speed+40 | — |
| 115 | Steal EXP | 40 | Speed+70 | — |
| 116 | Entice | 42 | MA+20 | — |
| 117 | Stall | 42 | MA+30 | — |
| 118 | Praise | 42 | MA+50 | — |
| 119 | Intimidate | 42 | MA+90 | — |
| 120 | Preach | 42 | MA+50 | — |
| 121 | Enlighten | 42 | MA+90 | — |
| 122 | Condemn | 42 | MA+30 | — |
| 123 | Defraud | 42 | MA+90 | — |
| 124 | Insult | 42 | MA+40 | — |
| 125 | Mimic Darlavon | 42 | MA+40 | — |
| 138 | Rend Helm | 37 | Equipped:Break Hit_(PA+WP+Y)% NS PE ELSE WeaponStrike //1TargetOnly NS PE | — |
| 139 | Rend Armor | 37 | Equipped:Break Hit_(PA+WP+Y)% NS PE ELSE WeaponStrike //1TargetOnly NS PE | — |
| 140 | Rend Shield | 37 | Equipped:Break Hit_(PA+WP+Y)% NS PE ELSE WeaponStrike //1TargetOnly NS PE | — |
| 141 | Rend Weapon | 37 | Equipped:Break Hit_(PA+WP+Y)% NS PE ELSE WeaponStrike //1TargetOnly NS PE | — |
| 142 | Rend MP | 44 | PA+50 | — |
| 143 | Rend Speed | 43 | PA+50 | — |
| 144 | Rend Power | 43 | PA+50 | — |
| 145 | Rend Magick | 43 | PA+50 | — |
| 167 | Dispelna | 11 | (MA+200) x Faith%s | — |
| 168 | Celestial Stasis | 65 | MA+50 | — |
| 196 | Magicksap | 27 | DmgMP_(MA+Y)% Hit_F(X)% NS ME | — |
| 197 | Speedsap | 26 | Hit_F(MA+Y)% //-PA/MA/SP_(X) NS ME | — |
| 198 | Powersap | 26 | Hit_F(MA+Y)% //-PA/MA/SP_(X) NS ME | — |
| 199 | Mindsap | 26 | Hit_F(MA+Y)% //-PA/MA/SP_(X) NS ME | — |
| 201 | Charm | 41 | MA+70 | — |
| 205 | Biora | 10 | (MA+110) x Faith%s | — |
| 206 | Biora | 10 | (MA+110) x Faith%s | — |
| 207 | Biora | 10 | (MA+120) x Faith%s | — |
| 208 | Biora | 10 | (MA+110) x Faith%s | — |
| 212 | Aegis | 11 | (MA+200) x Faith%s | — |
| 213 | Leg Shot | 63 | Speed+50 | — |
| 214 | Arm Shot | 63 | Speed+50 | — |
| 215 | Seal Evil | 64 | Speed+70 | — |
| 221 | Toadja | 10 | (MA+160) x Faith%s | — |
| 222 | Gravija | 23 | (MA+160) x Faith%s | — |
| 224 | Blindja | 10 | (MA+200) x Faith%s | — |
| 227 | Confuseja | 10 | (MA+160) x Faith%s | — |
| 228 | Sleepja | 10 | (MA+150) x Faith%s | — |
| 231 | Disempower | 22 | (MA+200) x Faith%s | — |
| 232 | Dispelja | 10 | (MA+200) x Faith%s | — |
| 233 | Return | 21 | (MA+200) x Faith%s | — |
| 234 | Blind | 10 | (MA+220) x Faith%s | — |
| 235 | Syphon | 15 | (MA+200) x Faith%s | — |
| 236 | Drain | 16 | (MA+200) x Faith%s | — |
| 237 | Faith | 10 | (MA+200) x Faith%s | — |
| 238 | Doubt | 10 | (MA+200) x Faith%s | — |
| 239 | Zombie | 10 | (MA+190) x Faith%s | — |
| 240 | Silence | 10 | (MA+200) x Faith%s | — |
| 241 | Berserk | 10 | (MA+180) x Faith%s | — |
| 242 | Chicken | 97 | (MA+200) x Faith%s | — |
| 243 | Confuse | 10 | (MA+190) x Faith%s | — |
| 244 | Dispel | 10 | (MA+200) x Faith%s | — |
| 245 | Disable | 10 | (MA+200) x Faith%s | — |
| 246 | Sleep | 10 | (MA+190) x Faith%s | — |
| 247 | Break | 10 | (MA+180) x Faith%s | — |
| 268 | Choco Esuna | 81 | MA+65 | — |
| 271 | Goblin Punch | 79 | MA+35 | — |
| 273 | Eye Gouge | 80 | MA+45 | — |
| 274 | Bloodfeast | 77 | MA+30 | — |
| 282 | Blaster | 61 | MA+30 | — |
| 283 | Venom Fang | 80 | MA+40 | — |
| 286 | Ink | 80 | MA+50 | — |
| 288 | Mind Blast | 61 | MA+35 | — |
| 289 | Level Drain | 89 | MA+60 | — |
| 296 | Zombie Touch | 80 | MA+45 | — |
| 297 | Sleep Touch | 80 | MA+40 | — |
| 298 | Drain Touch | 77 | MA+60 | — |
| 299 | Oily Touch | 80 | MA+50 | — |
| 301 | Bewitching Gaze | 80 | MA+35 | — |
| 302 | Dread Gaze | 98 | MA+40 | — |
| 303 | Beam | 86 | MA+55 | — |
| 304 | Doom | 61 | MA+40 | — |
| 306 | Beak | 80 | MA+37 | — |
| 307 | Glitterlust | 39 | Speed+200 | — |
| 309 | Peck | 85 | MA+45 | — |
| 311 | Snort | 41 | MA+40 | — |
| 312 | Squeal | 53 | PA+70 | — |
| 316 | Guardian Nymph | 81 | MA+45 | — |
| 317 | Shell Nymph | 81 | MA+45 | — |
| 332 | Twister | 83 | MA+50 | — |
| 341 | Tri-Breath | 83 | MA+120 | — |
| 342 | Tri-Thunder | 94 | 3 hits | — |
| 343 | Tri-Flame | 94 | 3 hits | — |
| 344 | Dark Whisper | 94 | 6 hits | — |
| 359 | Plunder Gil | 39 | Speed+200 | — |
| 360 | Plunder Heart | 41 | MA+60 | — |
| 361 | Plunder Helm | 38 | Speed+50 | — |
| 362 | Plunder Armor | 38 | Speed+45 | — |
| 363 | Plunder Shield | 38 | Speed+45 | — |
| 364 | Plunder Weapon | 38 | Speed+40 | — |
| 365 | Plunder Accessory | 38 | Speed+50 | — |
| 366 | Plunder EXP | 40 | Speed+80 | — |

</details>

**Always hit (100%), no chance to tune:** Ague, Aphony, Bad Breath, Befuddle, Bind, Chant, Darkness, Dischord, Embrace, Energize, Finishing Touch, Fowlheart, Goo, Grand Cross, Kiyomori, Lick, Masamune, Nightmare, Parasite, Petrify, Poisonous Frog, Salve, Shadowbind, Suffocate, Toot.

**Notes for tuning:**
- **`(MA+X) × Faith`:** the Faith factor is caster Faith% × target Faith%. At Faith 70/70 the chance is about 49% of
  (MA+X). Example: Blind (X 220, about MA 10) gives about 100% against average Faith, but only 45% against a Faith-30
  target.
- **`MA+X` / `PA+X` / `Speed+X` (no Faith):** monster touches (Venom Fang 40, Sleep Touch 40), Rend (PA+50), Leg/Arm
  Shot (Speed+50), Talk Skill (MA+20..50).
- **Rend Speed/Power/Magick:** X is the amount removed (2–3) and Y is the chance base (PA+50). Both can be tuned.

## 3. Reactions

- Reaction abilities (Counter, Parry, Auto-Potion and so on) trigger at the unit's **Brave %**, a rule in the game code.
  No table holds a per-reaction chance.
- **Data levers:**
  - Brave itself (story units, Orator Talk Skill effects, and the Brave changes of Steel/Praise).
  - Which reactions a unit has (innates, the Monster Equipment slots).
- A per-reaction rate needs a code hook. Not recommended.

## Proposed next steps (need Regabond)

1. Decide whether any ability's hit chance should move. For example, Regabond's longer fights may make early
   Sleep/Stop too strong or too weak. I'd tie it to play-testing.
2. If yes: a Configure Mod option "Status hit chance": Regabond (tuned X) / Vanilla, built like Spell power.
3. Weapon proc rates stay at 19% unless Regabond wants the code hook.
