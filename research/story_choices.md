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
