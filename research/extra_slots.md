# More ability slots: Mod Studio Framework vs our own route (2026-12-30)

Regabond asked whether we can add more ability slots or tables. Research only: nothing installed and no mod-list change.

## Where we stand natively

- **Skillsets store each ability in 9 bits**, so ids stop at 511. The game decides an ability's kind from its id
  range alone (the classifier at 0x275A78):

  | Ids | Kind |
  |---|---|
  | 1–367 | normal actions (the action table has 368 rows) |
  | 368–381 | items |
  | 382–393 | Throw |
  | 394–405 | Jump |
  | 406–421 | Aim and Arithmeticks targets: kinds the game runs in code, with no action row |
  | 422–453 | reactions |
  | 454–485 | supports |
  | 486–511 | movements |

  So a free reaction id can't become a movement ability, and 368–421 can't hold normal actions.
- **The movement tab's real limit (found today):** three filters list a skillset's abilities by tab, at 0x2867BC,
  0x28A370 and 0x392620. Each keeps movements only from 486 to 509. That is why Encore Step never showed at 510.
  - Dread March now widens all three to 486–511 at load (commit 42a1565). Ids 510 and 511 can now be listed.
  - 510 stays empty for yuz's Rampart.
- **Ids still free in the stock data, after Prayer (40), Stand Fast (226) and Dread March (511):**
  - Actions: none. More would have to come from merging duplicates, such as Tentacles 325 into 285, which Regabond
    has held for now.
  - Reactions: **440** (the leftover "Reflect" row) and **443**.
  - Supports: **483** (481 stays empty for Rampart).
  - Movements: none (510 is Rampart's, 511 is Dread March). 497, 499 and 505 are monster innates.

## 1. Mod Studio Framework (bundled with Dark Knight & Onion Knight)

- **License:** the GNU GPL, version 3 or later (its NOTICE.md and LICENSE). It has no no-AI notice.
  - I read only its README and NOTICE, not its code.
  - It isn't installed on this PC. The Reloaded mods folder has WotLCharacters but no framework.
- **What it extends (README 1.36–1.41, 2.0.7):**
  - **Actions 549–1023.** Each is a folder, `ModStudioAbilities/<name>/ability.json`, holding:
    - a Like: a stock action 1–367 that gives its look, effect, motion and sound;
    - its 8-byte record and 14-byte action;
    - its name and text.
  - To make them work it patches about 83 places:
    - the skillset reader, action getter and effect chooser;
    - 25 kind compares;
    - nine places that cut ids to 9 bits;
    - the battle menu's confirm and the turn order;
    - the three tables read by id (record, effect, animation), moved to 1,024-row copies.
  - **Items 316–381.**
  - **Jobs.**
  - **Reactions, supports and movements: not supported.** Its README says what they do "is the game's code". A
    mod's job may only list stock ones (422–511).
- **The blocker for us:** a mod's new ability can only be placed in a skillset that belongs to a job its own mod adds
  (job.json `Actions`, by name). The README describes no way to put one into a stock job's skillset. Stand Fast and
  Inner Calm belong in the Knight and Monk lists, so the framework as documented can't place them.
  - Getting past that means either a framework change by its authors, or our DLL writing into the framework's own
    per-place list. The second needs reading its GPL code and ties us to its internals.
- **As a dependency:**
  - Possible: add `fftivc.utility.modstudio.eventsetup` to ModDependencies and ship its copy. GPL-3: keep its
    license and notice, and credit Mod Studio and Zodi.
  - Every player must install it, placed directly after the mod loader.
- **Coexistence:**
  - **WotL Restoration:** handled by the framework itself since 2.0.7 (it finds its places past WotL
    Restoration's hooks).
  - **Our hooks:** mostly fine, because our formula hooks read the ability id as a 16-bit word. Three risks:
    - **(a)** Our signatures sit at function starts the framework also takes. If a pattern no longer matches,
      that feature turns off and logs it.
    - **(b)** Prayer, Stand Fast and Dread March write into the stock record, animation and effect tables at load.
      The framework copies the stock tables "at the tables' setup, a battle unit's making and a save's load". If
      it copies before we write, our changes are lost.
    - **(c)** Its Dark Knight & Onion Knight companion hooks the reaction/support/movement lister. Our Dark Knight
      is the stock one, but both mods on together would need a test.

## 2. Our own route

- **Ids 368–511 are all taken by kinds**, so enlarging the action table past 367 inside the 9-bit range is
  impossible. New actions need ids past 511. That means doing everything the framework does: the side list for
  wider skillset entries, every kind compare, the nine-bit cuts, the menu confirm and the turn order, three moved
  tables (21 + 4 + 8 sites), and new text rows.
  - The framework's own count is 83 patches and many test rounds. For us that would be weeks of work, high risk,
    and a copy of GPL work that already exists.
- **Reactions, supports and movements past 511 cost even more:** the same storage problem, plus the kind classifier.
  We'd write the effects in our DLL either way.
- **Cheap wins already available:**
  - Movement 486–511 is now fully usable (done).
  - Reactions 440 and 443 and support 483 are free today.
  - Duplicate merges (Tentacles 325 into 285, and the others in the earlier list) give actions one at a time, each
    with Regabond's OK.

## Recommendation

1. **Don't adopt the framework now.** As documented it can't put new actions into the Knight or Monk lists, and it
   adds a required install and two load-order risks for the tables we patch.
2. **Use the native ids first.** Inner Calm can take the next duplicate merge Regabond approves. Item ideas I1–I4
   don't need ability ids at all (items have their own table; the framework's 316–381 item range is the only
   reason to revisit it there). New passives can use 440, 443 and 483.
3. **Revisit the framework** if we need more than one or two more actions. The first step then is reading its GPL
   code to see whether our DLL can name a framework ability inside a stock skillset. If it can, it's a much smaller
   job than the 83-patch route.
4. **Don't build our own action table enlargement.** It costs too much for a few slots.
