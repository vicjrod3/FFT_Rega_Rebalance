# Test battle (2.11.1)

- Built by tools/gen_test_battle.py as the game's OverrideEntryData table (keyed by encounter and unit slot): the
  516 vanilla rows plus 118 rows for the Mandalia Plains random battles 157-168 (North/South/West 1-4). 155
  ("South 5") is left alone: it has scripted always-present Chocobos.
- Each row sets Spriteset (128 male, 129 female, 130 monster), MainJob, Reaction and, for the Goblins, Level 1;
  everything else is "leave as is" (-1 / 255), so team, position, presence and the party-based level stay the game's.
- Unit order: always-present slots first, then random slots. The slot data comes from the game's ENTD files via the
  Mod Studio's read-only ENTD reader (GPL-3, FFTPatcher layout).
- OptionFiles copies Options/TestBattle/.../overrideentrydata.nxd into the live nxd folder while Tests\testbattle.txt
  exists and deletes it otherwise; a restart is needed when the file changes (as for the other options).
- Covers: Dragonheart, First Strike, Archer's Bane (use bows/guns on the Archer), Mana Shield, enemy Auto-Potion,
  Cup of Life, Soulbind, crystals (Lv1 Goblins die in one hit), and the Knight's Parry by job on enemy Knights.

## 2.11.2: humans only in human slots (coordinator's run, battle 2)
- 2.11.1 put the test Knights into monster slots: they spawned with no gear and an Archer's body. An override can't
  change a slot's monster/male/female flag (ENTD byte), and monster slots have gear 0 (none) where human slots have
  254 (chosen by level), so a human in a monster slot gets neither gear nor a matching sprite.
- Now: monsters go into monster slots, humans into human slots (keeping the slot's own sprite set, i.e. its gender),
  preferring a slot whose original job is the unit's job (the battle may load graphics by the slot's job).
- Human slots exist only in 158, 160, 162, 164, 166 and 168, and almost all are random, so the human test units
  appear only in those variants and by chance; 157/159/161/163/165/167 bring only the monster tests.
