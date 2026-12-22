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
