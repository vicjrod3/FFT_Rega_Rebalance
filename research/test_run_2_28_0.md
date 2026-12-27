# 2.28.0 test run (2026-12-27, Regabond, own save; log battle-20261227-0031.txt)

| Check | Result |
|---|---|
| Our refusal | No message. Vanilla's (<1,500, Recruit) works, and never called the old message routine 0x2D541C (no "message routine" line at all). Found the Ivalice Chronicles gate: 0x1AE6D5, gil var 0x2C < 1,500 -> 0x152494(UI object [[0x3CD9DA8]+0x10]+0x98, 0x21D). 2.28.1 calls that after the refusal. |
| Recruits | Party top-5 average 44; levels 36-44 (rule: 32-44 centred 40). Dominy's 6,555 gJP: a "rare find" (1 in 16 recruits skip the career and bank bulk GJP). |
| Nature's Wrath on ranged | Pass. |
| Geomancy bonus | Detected each time (Tanglevine Potion x2, Torrent CT 0 -> 25, 2 -> 27, Tremor Protect), but no bonus action ran; Protect was then set directly. The game clears the queued reaction words when it sets up the action's reactions, so the word queued at detection was gone, and the runner dropped the bonus. 2.28.1 queues it again in the runner. |
| CT | +0x41 reads 0-6 while the Geomancer acts: this version seems to reset CT at the turn's start, so the +25 stays (next turn sooner). |

# 2.28.1 run (log battle-20261227-0055.txt)
- Refusal: message 0x21D and buzzer show (Regabond: "appear correctly"), but on the Guild menu. 2.28.2 refuses at the confirm box's request for the hire state (0x2C4880(0x2E) -> 0x2C4880(0x15), as "No"), so the page stays.
- Geomancy bonus: still "didn't run in 5 s". The log shows the runner is only called when a target of the action has a reaction queued (Counter Tackle/Vigilance runs), and the caster isn't a target. 2.28.2 puts a marker word on the hit unit and clears it in the runner hook. Protect's direct fallback worked (counter 0 -> 15).
