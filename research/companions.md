# Companion mods: Regabond's 2026-12-21 list

Checked from the archives in E:\Dev\FFT\_survey (READMEs, ModConfig.json, file lists). I read no mod source: the
Errands mod ships its assembly source without a stated licence, and the other three ship no source.

| Mod | What it changes | Conflicts with Regabond / WotL / our hooks | Verdict |
|---|---|---|---|
| **Sortie+** 1.1.0 (`fftivc.formation.sortieplus`, Nexus 199) | DLL + one UI file (ffto_battle_sortie_ver02.uib). Deploy 5–9 units (default 7); story battles +2 (default); adds deployment tiles; up to 21 units on the field | No table overlap. Our hooks already walk all 21 battle-unit slots (crystals, fallen units), so more party units are fine. Its README says to load it **below WotL Restoration** (MODPACK.md fixed). Balance: 7 units against unchanged enemy counts makes every fight easier and cuts the 2–3× fight length | **Optional, later.** Needs our story scaling to count deployed units (or a recommended setting: max 6, story +1). Keep off until then |
| **Unit Control** 1.2.0 (`fftivc.unitcontrol`, Nexus 132) | DLL (needs ff16.utility.framework). Switch human/AI control of any unit, guests and enemies included | Nothing shared with our hooks (damage, procs, evasion, crystals). Probably clashes with Multiplayer, which also decides who controls units | **Optional (testing tool).** Useful to us: AI-vs-AI battles to measure hits-to-kill and fight length without playing them. Not in the default stack |
| **Special Characters Can Go on Errands** 0.3.0 (`fftivc.gameplay.specialerrands`, Nexus 147) | DLL with in-memory patches to errand eligibility (special characters can go) and a fallback for the empty errand report | Nothing shared with our hooks; no tables. Fits the roster plans (uniques stay useful when benched). WotL's Balthier/Luso are in its test list | **Optional, wait.** The author marks 0.3 as a test build not yet confirmed in game. Revisit at a confirmed release |
| **Multiple Abilities** 1.4.35 (`fftivc.mechanics.multiabilities`, Nexus 188) | DLL. Up to 8 supports, 8 secondaries, 8 movement abilities per unit. Its Config.json has an empty "SlotTwo" section, maybe a per-unit limit | No code overlap with our hooks, but it turns on every combo the item review flags at once (Equip Axes + Magick Boost + Dual Wield, Speed/PA stacks) | **Skip** (unchanged). Worth one look at its Nexus page: if "SlotTwo" can limit it to one extra slot for chosen units, it could become a legendary-unit reward |

## Multiple Abilities: compatibility (Regabond, 2026-12-21: "1 extra secondary action command")

From its settings text (strings in the DLL; no decompiling):
- **Action slots** 1-8 (1 = normal), **Support slots 2-8** (no setting of 1: it always gives at least one extra
  support), **Movement slots** 1-8. Changes take effect at the next game start.
- "Battle command tables": Auto / InsideTheGame / Off. It moves the battle command list to free memory so it can hold
  the extra commands.
- It also makes Lifefont, Manafont, Accrue EXP and Accrue JP all apply after a move when several are equipped.
- Every patch checks the game's bytes first and logs what it found or skipped.

**Against Regabond's code:** no shared territory. It changes the equip screen, the battle Abilities menu, the command
list and the support/movement checks. We change damage, procs, hit rolls, evasion, crystals and fallen units. Our
signatures are read from the exe file on disk, so a function it patches first still gets found, and Reloaded chains
hooks. Crystals teach *learned* abilities and pass on JP: they don't touch equipped slots.

**Balance with "1 extra secondary":** Action slots 2 is exactly that, but Support slots can't go below 2, so every
unit also gets a second support. That second support is the bigger balance change (Equip X + Magick Boost, Dual
Wield + Attack Boost: see item_review.md). Options: accept it and tune for it, or ask its author for a "1" setting.

**Test (needs Regabond's OK to tick it in Reloaded):** enable it below Regabond with Action 2, Support 2, Movement 1;
launch, open the party menu and one battle, and send both mods' log lines. Its own log says which patches applied.


**2026-12-22 (Regabond):** Multiple Abilities also fixes movement-ability stacking (Manafont + Lifefont, Accrue EXP +
Accrue JP all apply after a move), needed for its extra movement slots. It doesn't touch reactions.
