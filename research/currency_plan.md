# Currency plan (research, 2026-12-24; no build)

Regabond's goals for gil:
- Prices give progression: a new tier should feel like a goal, not an automatic refresh.
- Old gear stays relevant (the 2.17 squash already makes a Ch2 Masterwork piece do 85-100% of the Ch4 piece at Lv50).
- Consumables are worth an action (hybrid potions, 2.11.0).
- Fights are 2-3× vanilla length, so there are fewer battles per hour and per chapter.

This builds on research/currency_balance.md (cost table, first draft of targets). Sources: wiki/data.json (2.19.0
items, prices, shop unlocks), the game's code (read-only), the battle logs.

## 1. What we know for sure

**Sinks:**
- **Shop gear** (wiki data, 2.19.0). Section 2 has the per-chapter numbers.
- **Guild recruits:** the vanilla fee (1,000 + the recruit's gear; the log showed 1,350 for one recruit) plus 100 per
  level above 1 (GuildHooks.FeePerLevel). A Lv9 recruit cost 2,150. Returning uniques are planned at 3×.
- **Consumables:** one fixed price each. Regabond changed Ether 150, Hi-Ether 400, Elixir 5,000 (Ch4 shop). The others
  keep vanilla prices (not in our tables; to read from the game, since the vanilla table folder is off limits).

**Sources:**
- **Selling:** exactly half the price, coded (0x2874A8: price / 2, minimum 1). The same routine auto-sells anything
  above 99 in the bag (0x2846C0, 0x101058).
- **Rare items** (87, not in shops) have prices up to 60,000, so one sells for up to 30,000. Their price matters only
  for selling and for the Poachers' Den.
- **The other sources** have no numbers yet: post-battle spoils, treasure / Move-Find, poaching, errands, Gil
  Snapper / Steal Gil.
  - The routine that adds gil (0x284684) is called from shops (buy/sell 0x36B9DA), the Guild hire (0x2EF5A8), the bag
    overflow, one battle routine (0x30AD4D, half of a value; likely Gil Snapper/Steal Gil) and a few menus.
  - So battle spoils probably reach the gil variable another way (event or result screen). Not found yet.

**Measured income:** almost none. The battle log writes "gil: total N at this battle's first JP". The logs so far
come from test saves that were reloaded (57,332 and 69,832), so they show no per-battle income.

## 2. Spending per chapter

Party kit = five units, each buying the newest piece per slot at the chapter's last shop unlock:
- Knight: sword, shield, helmet, armor, cloak;
- Black Mage: rod, hat, robe, ring;
- Archer: bow, hat, clothing, shoes;
- Monk: hat, clothing, armlet;
- Thief: knife, hat, clothing, shoes.

| Chapter (last unlock, level) | Party kit | Knight | Black Mage | Archer | Monk | Thief | Whole shop stock |
|---|---|---|---|---|---|---|---|
| 1 (Kill Miluda, Lv12) | 20,700 | 5,700 | 4,300 | 4,400 | 1,900 | 4,400 | 36,520 (41 items) |
| 2 (Save Agrias, Lv24) | 63,100 | 17,800 | 13,000 | 11,000 | 11,500 | 9,800 | 134,000 (51) |
| 3 (Save Rafa, Lv36) | 193,000 | 56,000 | 44,000 | 32,000 | 32,000 | 29,000 | 573,200 (67) |
| 4 (Kill Elmdor, Lv48) | 391,000 | 160,000 | 70,000 | 64,000 | 47,000 | 50,000 | 709,000 (33) |

- **Price grows about 3× per chapter, power doesn't.** After the squash, a piece one chapter old does 85-100% of the
  newest piece's damage. So a full refresh is rarely needed, and the price is the gate, as planned.
- **The Ch4 Knight is the outlier:** Genji Shield 60,000 and Genji Gloves 60,000 make up 120,000 of its 160,000.
- **Recruits are nearly free late:** a Lv45 recruit costs about 5,400 + gear, under 3% of a Ch4 party kit.

## 3. Targets (to confirm with Regabond)

- By each chapter's end, the party can afford about two thirds of its kit. Cumulative spend: Ch1 ~14,000,
  Ch2 ~42,000, Ch3 ~130,000, Ch4 ~260,000.
- On top: one or two recruits, and consumables at about 10% of spending.
- With about 15 / 20 / 25 / 25 battles per chapter (longer fights), the net gil needed per battle is roughly:

| Chapter | Net gil per battle |
|---|---|
| 1 | 900 |
| 2 | 1,400 |
| 3 | 3,500 |
| 4 | 5,200 |

  Selling and treasure count toward these.
- **Where gil should pile up or run short:**
  - **Starves:** early Ch2, when the price step (Mythril Armor 3,200, Plate Mail 4,200) hits while battles still pay
    Ch1 money.
  - **Piles up:** mid Ch3 onward, if spoils follow vanilla's level-based curve while old gear stays good. Selling
    rares (up to 30,000 each) makes it worse.
  - Measurement (proposal 1) tells which one actually happens.

## 4. Proposals (numbered for Regabond)

1. **Measure first (read-only code, small).**
   - At the end of every battle, log the gil change since the battle started: "gil: battle end +N, total T".
   - Tag each AddGil call by caller (shop, Guild, overflow sale, battle).
   - Then one normal play session gives income by chapter, and proposals 6-8 can be sized from real numbers.
   - We already have a "total at first JP" line, so this is a second read of the same variable.
   - **Built in 2.19.1** (GilLog.cs, only with Logs\enable.txt): at each battle's end (the roster update 0x2C60E4)
     the log writes "gil: battle end, total T; +D since this battle's first JP (+A through AddGil, +S set by the
     game)". Every AddGil change is already its own line. Gil set after that point (post-battle scripts) shows as the
     gap between this end total and the next battle's first-JP total, minus the AddGil lines in between.
2. **Ch2/early Masterwork price bumps** (squash lever: the numbers stay, the price is the gate).
   - Rule: if a Ch1/Ch2 piece does at least 85% of its line's top damage at Lv50, its price rises to 35% of the top
     piece's price (rounded to 500, never lower).

   | Line | Item | Lv50 damage vs top | Price now | Proposed |
   |---|---|---|---|---|
   | Knife | Platinum Dagger (Ch2) | 100% of Air Knife (8,000) | 1,800 | 3,000 |
   | Sword | Coral Sword (Ch2) | 89% of Runeblade (20,000) | 3,300 | 7,000 |
   | Flail | Iron Flail (Ch2) | 90% of Morning Star (9,000) | 1,200 | 3,000 |
   | Polearm | Javelin (Ch2) | 88% of Obelisk (10,000) | 1,000 | 3,500 |
   | Polearm | Spear (Ch2) | 88% of Obelisk (10,000) | 2,000 | 3,500 |
   | Book | Battle Folio (Ch2) | 100% of Papyrus Codex (10,000) | 3,000 | 3,500 |
   | Staff | Serpent Staff (Ch2) | 100% of Golden Staff (7,000) | 2,200 | 2,500 |

   - Already at or above the rule (no change): Giant's Axe 4,000, Healing Staff 4,000, Mage's Staff 4,000, Romandan
     Pistol 5,000, Lamia's Harp 5,000.
   - Bombs, shuriken and Poison Rod (500, 100% of the rod line) are left out: ammo, and the rod line is about its
     spell.
3. **Price inversions to fix (a later piece is cheaper and better, or the reverse):**
   - Mythril Sword (Ch1, 1,600) does less damage than Iron Sword (900). It's the MA +1 sword. Either 1,200, or accept
     it as a caster's blade.
   - Proudhide Bag (Ch3, 30,000) and Hardscale Bag (Ch4, 40,000) do the same damage as Catskin Bag (10,000). Their
     features (Regen; Speed +1) justify a premium, but not 3-4×. Proposed: 18,000 and 25,000.
   - Healing Staff (Ch1, 4,000) already equals the top staff (Golden Staff 7,000). Fine as a price gate in Ch1.
4. **Ch4 outliers:**
   - Genji Shield 60,000 → 35,000. Genji Gloves 60,000 → 35,000 (Bracers are 30,000).
   - Ribbon stays 35,000 (its immunity list is the premium).
   - This brings the Ch4 Knight kit from 160,000 to about 110,000 and the party kit to about 340,000.
5. **Rare items' sell value.**
   - Rare prices (up to 60,000, sold for half) are the biggest pile-up risk once poaching and treasure come online.
   - Options: a) lower rare prices to about the Ch4 shop level (cap 30,000); b) a separate sell ratio for rare items
     (code: the sell routine is one small function). Lean: a), since it is table-only and also sets the Poachers' Den
     price.
6. **Guild fee scale** (now 100 per level above 1).
   - Options:
     - a) keep;
     - b) 10 × level²: Lv10 1,000, Lv20 4,000, Lv30 9,000, Lv45 ~20,000.
   - With b), a late recruit costs about a gear piece of its tier. Uniques at 3× would cost 60,000 at Lv45, which
     fits the "permadeath relief costs something" idea.
   - Lean: b), after proposal 1 shows late income.
7. **Consumables:**
   - Keep potions cheap so they are worth an action at any point (hybrid heals).
   - Check vanilla Phoenix Down / Remedy prices against Ch3-4 income once measured.
   - Elixir 5,000 in the Ch4 shop stays.
   - No per-chapter pricing is possible (one price per item).
8. **Battle income scale, only if proposal 1 shows a mismatch:** scale post-battle gil by chapter with a hook at the
   spoils step. That step still has to be found.
9. **New sink, already planned:** buying back stolen or broken gear at the Poachers' Den (research/poachers_den.md).

## 5. Side finding (equipment, not currency)

- Two ItemData items share one armor record, so one HP value is written over the other:
  - **Chainmail (175) and Akademy Tunic (259)** share record 31. Chainmail's planned 80 HP became 24.
  - **Headgear (160) and Akademy Beret (258)** share record 16. Headgear has 12 HP at Ch2.
- The 2.15 HP pass set the value per record, so the later item won.
- Fix: give the two Akademy pieces their own armor record (free record ids needed), or let them share the Ch1 value
  on purpose. A data-only fix.
- **Fixed in 2.19.1.** The armor table has no free rows (64, all used by vanilla armor), so the Akademy pieces now
  point to the rows of the Ch1 pieces they match. Akademy Beret uses Leather Cap's row (12 HP, unchanged). Akademy
  Tunic uses Clothing's row (26 HP, was 24; no row has 24). Chainmail is back to its planned 80 HP and Headgear to 22
  (the values the 2.15 pass computed).

## Next steps
1. Regabond picks from proposals 2-7.
2. Build proposal 1 (log only) with the next code batch, so a normal play session measures income.
3. Table edits for 2-5 (ItemData Price, live + Options/Base), then audit, wiki export and the item text pass for
   prices shown in text.
