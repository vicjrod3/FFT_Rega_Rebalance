# Brave and Faith: plan for options 4, 5 and 6 (2026-12-28, proposal only, nothing built)

Regabond's picks, numbered as in the Claude Doc and research/brave_faith_options.md:
- **4 (main): growth through actions.**
- **5: temporary tools spread across more jobs.**
- **6: rare consumables for permanent changes.**

Every number below is a starting point for Regabond to change.

## Change of direction (Regabond, 2026-12-28 23:16): temporary stacks, no permanent change

Regabond: "no or almost no permanent changes", with "different kinds of stacking temporary buffs that expire during the fight". This replaces the ledger and the kept shares below (open question 1 is moot). The events in section 4 stay; they now give stacks instead of lasting points.

**Stack kinds** (each kind stacks on its own; a unit can hold several kinds at once)

| Kind | Stat | Gained from (section 4 events) | Per stack | Max stacks |
|---|---|---|---|---|
| **Valor** | Brave + | front/side weapon hit, KO an enemy (2 stacks), survive a crit | +3 Brave | 4 |
| **Shaken** | Brave - | hit from behind, ally within 3 tiles KO'd, hanging back near an enemy | -3 Brave | 4 |
| **Devotion** | Faith + | cast a Faith spell, healed or buffed by one, next to an ally | +3 Faith | 4 |
| **Doubt** | Faith - | any spell on it misses; D1, D2, D4, D6 below | -3 Faith | 4 |

**More Doubt triggers (numbered as in the chat list; Regabond 23:23 picked D1, D2, D4, D6)**
- D1 (picked) Isolated: ends its turn with no ally within 3 tiles.
- D2 (picked) Spell turned away: its spell is reflected, absorbed, or nullified by immunity.
- D3 (not picked) Broken concentration: a spell it was charging is cancelled (KO, Stop, Sleep, Silence, Don't Act) or the target left the area.
- D4 (picked) Dispelled: it loses its buffs.
- D5 (not picked) Heal undone: an ally it healed or buffed is KO'd before the healer's next turn.
- D6 (picked) Caster doubts too: when its own spell misses, the caster also gets Doubt.

**Expiry: three choices** (I suggest A)
- **A. Each stack lasts 3 of the unit's own turns.** Gaining a stack refreshes nothing else; old stacks drop off one by one, so a unit that stops fighting well loses its Valor.
- **B. All stacks of a kind last until 3 turns after the last gain.** Simpler to read; keeps a streak going.
- **C. No timer; the battle value drifts 2 points back toward the unit's normal value at each of its turns.** No stack count to track, but less visible.

**Rules**
- Stacks change the battle value (Unit_ChangeBattleStat, like Praise), so reaction rates and Faith-scaled damage react at once. Brave still can't drop below 10 from stacks alone in a way that makes a unit Chicken: Shaken stops at battle Brave 10.
- Opposite kinds don't cancel stacks; their effects just add (Valor 2 + Shaken 1 = +3 Brave).
- Nothing is kept after the battle. The vanilla 1/4 carry-over is switched off for all sources, or kept only for the Mediator (open question 5).
- Checked once per unit turn (turn start), not per frame.
- Visible as a log line now ("Agrias: Valor 2 (Brave 70 -> 76)"); later as a status icon or a line in the unit panel.

**Where it lives and when it runs**
- State: our own table of 21 battle units × 4 kinds (stack count plus the turns left for each stack). There are no free status slots, so it doesn't use statuses. Cleared when a battle loads and when it ends.
- Tick: once per unit turn at BattleTurn_EndEventCheck (0x204B78, end of a unit's turn): count down that unit's stacks and remove the expired ones from its battle value. No per-frame work.
- AI trials: the AI tests its moves by running the real action code with g_BattleSimulating (0x186AF80) set. Every gain is skipped while it's set, so trials never add stacks.
- Nothing stays: the battle values (+0x2B/+0x2D) are thrown away at battle end, and the carry-over at 0x2C59C4 is set to keep 0 (or only the Mediator's share, question 5).
- Display: the status screen and the unit panel already show the live battle Brave/Faith during a battle (to confirm in the next test run), so stacks show up there as the number changing. Stack names go in the log for now.

**Job tools and the Mediator (option 5)**
- They stay as they are in battle and fit the same picture: Praise or a Bard song is just more temporary Brave.
- I suggest they give stacks of the matching kind (Praise = 1 Valor, Threaten = 1 Shaken, Preach = 1 Devotion, Enlighten = 1 Doubt), so they expire too. Otherwise they keep vanilla's flat change, which lasts until the battle ends.
- Kept after the battle: 0 (suggested), or a tiny 1/8 (question 5).

**Consumables (option 6)**
- Suggested: make them battle items that give 2 stacks of their kind (Lion's Heart = Valor ×2 and so on), at the same rare sources. That fits "temporary".
- Alternative: keep them as the one small permanent route (+3 kept, wider limits), which is the "almost" in "almost no" (question 7).

**What is still permanent ("almost no")**
- Only the rare consumables in section 6, if Regabond keeps them.
- The Mediator, if question 5 keeps vanilla's 1/4.

Sections 4–6 below are kept for their event lists, tools and items; their "kept" shares are superseded.

## How the pieces fit

- **Battle value vs. kept value.** Each unit has a kept Brave/Faith (save bytes +0x2A / +0x2C) and a battle value (+0x2B / +0x2D). Vanilla moves the kept value 1/4 of the way to the battle value when the battle ends.
- **Plan.** Replace that single 1/4 with a ledger that knows where each change came from:
  - **actions (4):** half of the change is kept;
  - **job tools and the Mediator (5):** 1/8 is kept (half of vanilla), so they stay mostly a battle tactic;
  - **consumables (6):** all of it is kept.
- **Limits.** Kept values from actions and tools stay inside **Brave 20–85, Faith 20–80**:
  - never near Chicken (Brave below 10);
  - never in the leave-the-party warnings (Faith 85–94);
  - never past the desertion point (above 94).
- **Consumables** can go wider, to **Brave 10–90, Faith 10–84**: still no Chicken and no desertion warning.

## 4. Growth through actions

These move the battle value with Unit_ChangeBattleStat, the same way Praise does, so the change shows during the battle. Brave changes also move reaction rates at once.

**Brave events**

| Event | Change |
|---|---|
| Lands a weapon hit on an enemy from the front or side | +1 (once per turn) |
| Lands the hit that KOs an enemy | +2 |
| Survives a critical hit | +1 |
| Hit from behind by an enemy | -1 (once per turn) |
| An ally within 3 tiles is KO'd | -1 |
| Is KO'd | -3 |
| Ends its turn with no action, while an enemy is within 3 tiles (hanging back) | -1 (confirmed by Regabond) |

**Faith events**

| Event | Change |
|---|---|
| Casts a Faith-scaled spell (damage, heal or status) | +1 (once per turn) |
| Receives a heal or buff from an ally's Faith-scaled spell | +1 (once per turn) |
| Hit by an enemy's Faith-scaled spell | -1 (once per turn) |
| Any spell aimed at it misses, from an ally or an enemy | -1 (Regabond: all spells) |
| Starts or ends its turn next to an ally | +1 (once per turn; Regabond's addition) |
| Uses a non-magic healing item on itself or an ally | none (keeps items neutral) |

**Caps and what is kept**
- From actions, each stat moves at most **±8 per battle** (battle value).
- Half of that is kept, so a unit moves at most **±4 per battle**. Over 10 battles that adds up to ±20 at most, and in practice far less because events point both ways.
- Rounding goes toward zero, so ±1 in a battle keeps nothing. Small swings cost nothing; only a pattern of play moves a unit.
- Monsters and guests: none of this (their values stay as set).

**How players see it**
- When the battle ends, the log gets a line for each unit: "Ramza: Brave 72 -> 74 (actions +3, Praise +1)".
- **Later, UI:** add the same text to the vanilla after-battle Brave/Faith message list (AfterBattle_ShowBraveFaithWarnings). That list already shows one line per unit, so a custom line would sit in it naturally.
- The status screen already shows the kept values.

## The Mediator

- Praise, Threaten, Preach and Enlighten keep their battle effect unchanged, so they still work as tactics: raise an ally's reaction rate, or lower an enemy's Faith before your mages hit it.
- Only 1/8 of their change is kept (vanilla keeps 1/4), so farming them is half as fast. That keeps a route for players who want it, without making it the main one.
- Alternative: keep none of it (0), if Regabond wants the Mediator purely tactical.

## 5. Temporary tools spread across more jobs

These are battle-only: 1/8 is kept, like the Mediator. About 6 free ability slots are used. Existing abilities are reused where they fit.

| Job | Tool | Effect (battle) | Source |
|---|---|---|---|
| Squire | **Steel** | self Brave +5, now targets one ally in range 2 (vanilla: self only) | existing, retuned |
| Squire (Ramza) | **Shout** | stays as is (self Brave +10 plus stats) | existing |
| Knight | **Stand Fast** | self Brave +10; the unit can't be knocked back until its next turn | new slot |
| Monk | **Inner Calm** | self Brave +10, Faith -10 | new slot |
| White Mage | **Prayer** | one ally Faith +10 | new slot |
| Time Mage | **Doubt** | one enemy Faith -15 (magic hit, no Faith in the hit) | new slot |
| Archer | **Steady** | self Brave +5, plus the current Focus-style accuracy | new slot |
| Bard | **Battle Chant / Magickal Refrain** | add +2 Brave / +2 Faith per pulse to allies, on top of their PA/MA | existing, retuned |
| Mediator | Praise / Threaten / Preach / Enlighten | unchanged in battle; 1/8 kept | existing |

Enemy side: Dread Gaze stays. The AI already uses Praise-type abilities, so the new ones should copy those abilities' AI flags.

## 6. Rare consumables

Use 2–4 unused item ids. They're used from the Item command in battle (one hook) and are fully kept.

| Item | Effect | Source |
|---|---|---|
| **Lion's Heart** | Brave +3, kept | rare poach from the Behemoth line (Behemoth King, Dark Behemoth); Chapter 4 shops, 15,000 gil |
| **Saint's Candle** | Faith +3, kept | rare poach from the Archaic Demon line (Ultima Demon); Chapter 4 shops, 15,000 gil |
| **Hare's Foot** | Brave -3, kept (for Treasure Hunter / low-Brave builds) | rare poach from the Chocobo line; Poachers' Den, 5,000 gil |
| **Ash of Doubt** | Faith -3, kept (for anti-magic tanks) | rare poach from the Bomb line; Poachers' Den, 5,000 gil |

Regabond: these are rare, poached or expensive in shops, never random loot. Poaching uses the vanilla rare slot. The + items cost 15,000 gil and appear only in Chapter 4; the - items are cheaper (5,000) since they're a niche choice. Monsters and prices are a starting point. The free item ids and the item text still need to be found (the Repair work already maps the item table).

## Hook points (from skeewirt/fft-tic-reference, CC BY 4.0)

- **Battle_ApplyActionResult:** applies result +0x18 (Brave, on +0x2B) and +0x19 (Faith, on +0x2D) through Unit_ChangeBattleStat (0x30C080). It knows the actor, target and ability, so it's where the ledger tags each change: action, tool/Mediator or item.
- **AfterBattle_ListBraveFaithWarnings (0x2C59C4):** does the 1/4 carry-over (moves +42/+44 toward +43/+45) and builds the warning list (Brave 6–15, Faith 85–94). The ledger's rules replace the 1/4 here, before the warning list is built, so the vanilla warnings still read the new values.
- **Events for option 4:**
  - KO: the fallen-units hook already in the mod.
  - Criticals: Formula_CritRoll.
  - Front, side or back hit: the facing check of the evasion step (to find).
  - Spell casts: formula ids 8/10/11 (Faith-scaled).
  - "No action": the turn-end step (to find).
- **Chicken** (ChickenBelowBraveTen): our limits keep kept Brave at 20 or more, so a unit only turns Chicken from battle-time drops, as in vanilla.

## Open questions for Regabond

1. ~~Should actions keep 1/2 and tools 1/8?~~ Moot: Regabond chose temporary stacks with no permanent change (23:16).
2. ~~Should the "hanging back" -1 Brave stay?~~ Answered: yes. Added: next to an ally +1 Faith.
3. ~~Should enemy spells missing lower Faith?~~ Answered: yes, for every spell (ally or enemy).
4. ~~Consumables: rare loot only, or also a shop?~~ Answered: rare, poached or expensive in shops (table above).
5. Should the Mediator (Praise, Threaten, Preach, Enlighten) still keep vanilla's 1/4 after a battle, or nothing?
6. Stack expiry: A, B or C (see the change of direction section)?
7. Keep the rare consumables in section 6 as the only permanent route, or drop them too?
