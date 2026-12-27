# 2.25.4 test run (2026-12-27, run by Regabond; log battle-20261226-2128.txt)

| Check | Result |
|---|---|
| Grid | Good; one more notch smaller wanted. |
| Rapha II portrait | Still wrong. Regabond: fix it or drop returning uniques. |
| Refusal | Still no message: kicked to the Guild menu. Log: 0x2D541C(0xB811, -1) called right after the frame (state 0x14); nothing drew, because vanilla also sets the menu's step to 3 (the message step) in the Guild menu's own routine. |
| Status job box | "JP 770 / gJ209": the number starts on the label's "P", and is the label's size, not the JP number's. |

Portrait finding: the three returning uniques' menu units differ at +0x73 (Mustadio 0x80, right; Rapha 0x81, wrong;
Agrias 0x98, wrong). The face routines switch on that kind of byte: 0x80/0x81 the male/female generic formulas, others
by job; Rapha's young-Ramza face is exactly the female formula with her job 25.
