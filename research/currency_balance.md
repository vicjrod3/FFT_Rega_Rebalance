# Full-game currency balance (research, not started as a change)

Regabond's to-do (2026-12-22). This is the cost side, from ItemData (vanilla merged with Regabond's edits), by the shop tier
where items go on sale. Generated read-only; rerun the snippet in git history to refresh.

| Shop tier | Items | Min | Median | Max |
|---|---|---|---|---|
| Unknown20 | 47 | 10 | 10 | 60000 |
| Chapter1_Start | 20 | 10 | 120 | 400 |
| Chapter1_EnterIgros | 10 | 50 | 500 | 1000 |
| Chapter1_SaveElmdor | 14 | 300 | 800 | 2000 |
| Chapter2_Start | 13 | 50 | 1200 | 3200 |
| Chapter1_KillMiluda | 10 | 1200 | 1500 | 4000 |
| Chapter2_SaveOvelia | 11 | 500 | 2200 | 5000 |
| Chapter2_MeetDraclau | 24 | 250 | 3000 | 7000 |
| Chapter3_Start | 16 | 700 | 5000 | 20000 |
| Chapter2_SaveAgrias | 6 | 1200 | 5000 | 5000 |
| Chapter3_Zalmo | 20 | 300 | 7000 | 15000 |
| Chapter3_MeetVelius | 19 | 400 | 8000 | 30000 |
| Chapter3_SaveRafa | 14 | 4000 | 10000 | 30000 |
| Chapter4_Start | 9 | 1000 | 16000 | 20000 |
| Chapter4_Bethla | 17 | 7000 | 20000 | 40000 |
| Chapter4_KillElmdor | 8 | 12000 | 35000 | 60000 |

## Still to measure (income side; needs play logs, not tables)
- Gil per battle by chapter: post-battle rewards plus Gil Snapper and treasure. The battle log could record the gil
  before and after each battle (a read-only hook).
- Other sinks: Guild fees (scaled in 2.9.x), errands, and Regabond's slower, longer fights (2-3x length means fewer battles per hour).
- Goal to agree with Regabond: what share of a chapter's new shop tier a party of five can afford by the chapter's end.

## Levers
- Item prices (ItemData Price), shop tiers (ShopAvailability), post-battle gil, and the Guild fee scale.

## Draft progression plan (for Regabond to adjust)

### Goal
By each chapter's end, a party of five can afford about two thirds of that chapter's new gear tier: weapon, body,
head and accessory for each unit. They also have room for consumables and one or two Guild recruits. Older items
stay useful (design pillar), so a full refresh shouldn't be needed. Selling old gear (half price) covers part of it.

### Spending targets per chapter (from the table above; four slots × five units × the tier median)
| Chapter | Typical new-item price | Full refresh | Target spend (≈2/3) | Recruits (fee 1,000 + gear + 100/level; uniques ×3) |
|---|---|---|---|---|
| 1 | 500-1,500 | ~30,000 | ~20,000 | Lv8: ~2,000 each |
| 2 | 2,200-5,000 | ~70,000 | ~45,000 | Lv20: ~3,500 each |
| 3 | 5,000-10,000 | ~160,000 | ~105,000 | Lv35: ~5,000 each |
| 4 | 16,000-35,000 | ~500,000 | ~300,000 | Lv50: ~6,500 each |

### Income targets
- Battles per chapter, with Regabond's 2-3× longer fights (estimate, story plus random): about 15 / 20 / 25 / 25.
- Gil per battle needed to meet the target spend, net of selling:

| Chapter | Gil per battle |
|---|---|
| 1 | about 1,200 |
| 2 | about 2,000 |
| 3 | about 3,500 |
| 4 | about 10,000 |

- Chapter 4's jump is the steep part of vanilla's price curve. Either income rises with it, or Chapter 4 prices come
  down. My lean is to trim Chapter 4's top prices by about 30%, since the WotL legendaries already cost 1.5× the
  dearest item.
- Treasure, poaching and errands are bonuses on top. Plan them at about 20% of income, so battles carry about 80%.

### Knobs we control
- Shop prices and tiers (ItemData: Price, ShopAvailability). Table-only and safe.
- Battle gil. Not found as a table yet. The 2.9.12 gil log shows each change; a hook could scale rewards by chapter.
- Poach values (poach tables, not read yet), errand rewards, and selling price (half; code).
- Guild fees: 100 per level now (FeePerLevel), uniques ×3 planned.

### Next steps
1. Play one session with the battle log on. The `gil:` lines give real per-battle income by chapter.
2. Compare that with the income targets above, then pick between price edits (tables) and a reward-scale hook (code).
3. Fix the "Unknown20" tier (47 items, 10-60,000): these are probably not-for-sale items; check before editing.
