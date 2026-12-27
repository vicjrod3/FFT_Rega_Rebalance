# 2.25.3 test run (2026-12-27, run by Regabond; log battle-20261226-2102.txt)

| Check | Result |
|---|---|
| Axe | Pass: Nature's Wrath on 2 separate targets; hits on foes at height 1 and 1.5 (log: 1-2 foes in the area). |
| Equip list counts | Pass: normal counts. |
| Portrait | Mustadio II correct. |
| Refusal | Ran (fee 14,700, gil 8,332; 0x2E -> 0x14) but landed on the Guild menu (Recruit/Rename) with no box: 0x14 is the Guild menu. |
| Grid | Wants a space after "gil", and labels and values a notch smaller. |
| Job box | The gJP number went to the start of the line ("6743Machinist", "209Knight"): ButtonJob's layer also places its pieces itself. |
| Timing | Steady state 0 VirtualQuery calls, ~0.01-0.3 ms average; each cursor move still ~18 ms (100-400 VirtualQuery calls after the selection-change reset). |
