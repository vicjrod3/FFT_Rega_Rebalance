# 2.25.6 test run (2026-12-27, run by Regabond; log battle-20261226-2157.txt)

| Check | Result |
|---|---|
| Grid labels | OK; "Gil", not "gil". |
| Recruit page job box | Gap after "gJP" a little too wide; number still not the JP number's look. |
| Our refusal | Still kicked to the Guild menu, no message (log: no Guild menu object known). |
| Vanilla refusal (gil < 1,500, Recruit) | Message and buzzer. |

The Guild menu step hook (0x2EDCC0) logged no call at all, not even for vanilla's refusal, which can only come from
that routine (the one 0xB811 use, the one compare with the check value). The routine is called through the menu
dispatcher at 0x246608 (handler table 0x681400, index 10; menu objects on a stack of 0x5C each). Why the hook stays
silent is not known. 2.25.7 looks the Guild menu up on that stack at the refusal and logs the stack.

Job box dumps: same node type; the JP number has 40.0 at +0x74 and 1.0 at +0x78 where the title copy holds FLT_MAX.
