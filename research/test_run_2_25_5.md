# 2.25.5 test run (2026-12-27, run by Regabond; log battle-20261226-2142.txt)

| Check | Result |
|---|---|
| Grid | Numbers good; "gil"/"gJP" labels one more notch smaller. |
| Portrait | Rapha II and Mustadio II both show young Ramza (Mustadio's earlier "right" face was also young Ramza). The +0x73 = 0x80 change did nothing. |
| Refusal | Still kicked to the Guild menu, no message. The Guild menu step routine (0x2EDCC0) never ran while the refusal waited: it runs when a Guild menu command is picked, not every frame. |
| Status job box | Spacing right; number still the label's size (setting the JP number's size fields 40/16 changed nothing visible). |
| Recruit page job box | Gap too wide ("gJP   7342"): the right-aligned box grows the gap with each digit. |

Portrait conclusion: roster units get their face from the character id (0x32AB3C: char < 0x80 -> face table by id).
The Guild preview never calls that routine. Its candidate records carry a generic face variant (byte 7; 0 for the
uniques), and the face appears to come from job/sex/variant, which has no entry for a unique's job, so it falls to
young Ramza. I did not find the preview's face code.
