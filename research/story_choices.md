# P5: story choices that matter (Regabond's pick C, 2027-01-02) - proposal

The game has six two-option choice balloons (scenario files 0090, 0470, 0540, 1070, 5060, 5080). The answer goes to
event variable 24 (0 = first option, 1 = second), which the event script branches on
(fft-tic-reference behaviors/StoryChoiceBalloon.md). Three come before a battle:

| # | Battle | Option 1 | Option 2 | Vanilla effect |
|---|---|---|---|---|
| C1 | Mandalia Plain (Ch1, 0090) | "Our first duty is to defeat the Brigade." | "We must rescue their captive!" | option 2 makes Algus a guest to protect |
| C2 | Araguay Woods (Ch1, 0470) | "We should be on our way through the wood." | "Perhaps we could use it..." | option 2 makes Boco a guest to protect |
| C3 | Zaland, Mustadio chased (Ch2, 0540) | "I'd sooner avoid trouble, but we've no choice." | "We cannot stand by and watch!" | none: same battle |

The other three (1070 Scriptures, 5060 flower girl, 5080 Beowulf) aren't before a battle; left alone.

## Rule for option C ("both, one choice each")

The hard-nosed option changes the **enemy list**; the merciful option changes the **reward**. Each battle's two options
then play differently, and the merciful one still has its vanilla guest to protect.

| # | Option 1 (enemy list) | Option 2 (reward) |
|---|---|---|
| C1 | You strike first: the Brigade's Chemist and one Thief aren't there (4 enemies instead of 6), but the remaining ones are a level higher. | Algus, grateful, hands over a Phoenix Down x2 and 800 gil at the end (about a Ch1 battle's gil x3). |
| C2 | Leaving the bird: the goblin pack is bigger (+2 Goblins) and a Red Panther joins; no guest to watch. | Boco joins (vanilla) and the chocobo's forage: a Hi-Potion x2 and an Elixir-tier item (Ether x2) at the end. |
| C3 | Reluctant help: fewer enemies chase Mustadio (-1 Knight), a shorter fight. | Full-hearted help: Mustadio gives a gun early (a Romandan Pistol) at the end. |

How it would be built: a battle-start hook reads variable 24 for these three battles (the story loadout code already
edits story battle units by battle id) and removes or adds the listed units; the rewards are added when the battle is
won (items to the inventory, gil to the party) with a line in the battle log. Tests\nostorychoice.txt turns it off.

**Needs Regabond's call:** the rule (hard option = enemies, merciful = reward) and the nine changes above.

## Regabond's answer (2027-01-02) and what is built

Regabond: "sounds like a good plan", with one change: C1's first option drops **a Chemist and a Squire**.

- **Rewards, built (StoryChoices.cs, Tests\nostorychoice.txt off).**
  - They show on the victory page: the items through the victory-list hook (ExtraSpoils, like the Genji set), the
    gil through its gil hook. The game lists and gives them itself.
  - C1: Phoenix Down x2 + 800 gil. C2: High Potion x2 + Ether x2. C3: Romandan Pistol.
  - No reward is a non-item, so nothing needs another way to be shown.
  - The answer is read from event variable 24 when the battle is won. The battle log writes the value, so a test
    confirms it.
- **Enemy lists, not built yet.**
  - Each choice is made in the battle's opening scene, after the game has placed the battle's units (the balloon
    runs with the units already on the map), so the entry edits at battle load can't know the answer.
  - Route: at load, park the units that depend on the answer (presence 0x00: built, off the field, not counted for
    victory). After the choice, bring them in for the answer that has them, the way the game's own scripts do
    (ShowPreviewUnit / BattleUnit_RevealOnField).
    - C1: a Squire and the Red Panther (slot 7) are parked and come in on the merciful answer.
    - C2: two extra Goblins (9,4), (10,4) and a Red Panther (9,7) are parked and come in on the hard answer.
    - C3: one Knight is parked and comes in on the merciful answer.
  - This calls game routines mid-battle, so it needs a test session to build safely (the 2027-01-01 chest runs
    showed what happens when a unit's state is changed without the game's own routine).
- **Enemy lists, built 2027-01-02 (second pass):**
  - C2 Araguay Woods: the two Goblins (9,4), (10,4) and the Red Panther (9,7) are entries 9-11 of battle 404 in the
    battle entries the mod writes at start into battle_entd4_ent.bin (EnemyLevels.Added). Copies written at load were never built (the Dorter
    probe: record tile (0,0), slot 0xFF). Built hidden at load, revealed on the first turn on the hard answer; with the
    enemy lists off they stay hidden. Not run in game yet: no save before Araguay Woods.
  - C3 Zaland: the opening event reveals the Knights itself, so instead the first turn takes Knight entry 4 off the field
    on the hard answer, with event opcode 0x3E's steps (SceneUnit_Release, slot byte 0xFF, on-field 0: parked, not
    counted). Seen 2027-01-02 from slot 15 (loaded, never saved): log "entry 4 taken off the field", 5 enemies on the
    field, the battle won normally, no pistol on the victory page (hard answer), 3,500 gil (halved).
- **Note on C1:** Mandalia (battle 389) has no Chemist: it's Thief, Squire x4 and Red Panther (and no entry
  override changes that). Regabond 2027-01-02: drop **a Squire and the Red Panther** instead.
