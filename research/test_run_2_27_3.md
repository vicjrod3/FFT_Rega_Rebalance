# 2.27.3 test run (2026-12-27, Regabond, test save geo-1223; log battle-20261227-0009.txt)

| Check | Result |
|---|---|
| Axe hits allies | Pass. |
| Geomancy direct-cast bonus | None showed. Log: bonus detected (Tanglevine Potion, Torrent +25 CT 6 -> 31 -> 56) but every queued follow-up "didn't run in 5 s": after an ability, the reaction runner isn't called unless a reaction is queued. 2.27.4 queues the word at once. The second area hit came 3.7 s later (dedupe window now 10 s). |
| Refusal message | Still none. Menu stack at the refusal: 1 level, handler 0 (not the Guild menu, index 10). The old menu code isn't what the TIC Guild screen runs. 2.28.0 logs every message-routine call (id, state) to compare vanilla's own refusal. |
| CT | Unit +0x41 read 6 while the Geomancer acted: CT may be reset at turn start in this version, or it isn't CT. To check: did its next turn come sooner? |
