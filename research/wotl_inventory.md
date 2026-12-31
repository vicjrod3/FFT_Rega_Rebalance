# WotL items in the inventory and on the victory screen (2026-12-31)

Regabond: stolen WotL gear should go on the victory screen too. Static research only (testing on hold).
Sources: skeewirt's fft-tic-reference (CC BY 4.0), the game exe read with our own disassembler, and WotL Restoration's
(Dana Crysalis, 3.1.0) ModConfig and its DLL's log strings only. Its source code wasn't read.

## How the base game stores items
- g_InventoryCounts (image +0x11A7C00): one count byte per item id 0..260 (261 bytes, saved with the game).
  20 code operands use that displacement, image-relative.
- The add/get routines serve ids 0..0x104 only. About 39 code sites compare an id with 0x105.
- The victory page (BattleSpoils_Award 0x2C9F78) gives each listed item itself:
  - it asks the owned count (0x278FEC reads [id + 0x11A7C00]);
  - at 99 it pays a quarter of the price;
  - otherwise it runs `inc byte [id + 0x11A7C00]` at 0x2CA084.
  There is no id check, so a WotL id (0x105..0x13B) on the vanilla bag would write past it, into whatever follows.

## What WotL Restoration does (from its log strings)
- "Item expansion armed: page …, relocations, hooks, items": it moves the bag to a new page and rewrites the code
  sites that address it.
- Sites it names include the bag add/get, the steal ("relocated bag"), the Throw list, the battle-end returns and the
  owned mirror.
- "item expansion not armed: War of the Lions items are left out of the rewards" and "spoils builder not found; no
  rewards": its Rendezvous missions put WotL items through the game's spoils list. So the victory page handles WotL
  ids once its expansion is armed.
- If its expansion fails to arm (a game update), WotL items are unavailable altogether.

## What I built (untested)
- ExtraSpoils reads two operands from game memory once per won battle, with no writes:
  - the award's `inc` (0x2CA084);
  - the owned-count read (0x279003).
- WotL ids (up to 0x13B) are listed only when both operands no longer point at +0x11A7C00 and point at the same new
  bag. That means WotL Restoration moved the bag and covers this handout.
- Otherwise WotL ids stay off the list and keep the old path (back after 3 battles).
- Probe: with logging on, each won battle logs one line when the result changes:
  `extra spoils probe: award bag +0x…, count bag +0x… -> WotL ids allowed (bag moved) / kept off the list`.

## Probe plan (next run)
1. Win any battle with logging on and read the probe line.
   - "allowed": the relocation reaches the victory page.
   - "kept off the list": WotL Restoration doesn't relocate these two operands (it may hook instead). Then we look at
     which of its hooks covers the handout before allowing WotL ids.
2. If allowed: have an enemy steal a WotL item (a test switch can equip one) and win. It should be listed under Spoils
   of War and its count go up by one. Check that it shows in the item list afterwards.
