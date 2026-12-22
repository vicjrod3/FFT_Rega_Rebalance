# Guild recruit "inspect" (research plan, 2026-12-22; nothing built)

Regabond: look at a recruit's jobs and learned abilities before hiring, like the party roster's job grid and job cards.

## What we know
- The Guild is one menu state machine, GuildFrame (0x2EEE30), branching on the menu state at 0x1848BB0. The confirm
  dialog ("So, you'll hire this sellsword...") is one of its states, and it shows the unit panel, equipment and
  ability list from the candidate's menu unit (0x37415A0 + index x 0x280, built by 0x28B7D0 from the record).
- The roster's job grid and job cards read the roster record (0x11A7D10 + slot x 0x258). A candidate record has the
  same layout for its first 0x234 bytes (job levels, learned bits, JP), so those screens could show it, if they
  could be pointed at it.

## Options, by risk
1. **Open the roster's job screen for a candidate (high risk).** That needs a menu entry beside Recruit/Cancel (menu
   build = crash-prone, and our hard rule is no work inside menu builds) or a button handler, plus pointing the roster
   screen at a record that isn't in the roster. A temporary roster slot (copy the candidate into a free slot while
   inspecting, clear it after) is the only way I see; it touches save data, so it needs a careful live test first.
2. **Hire-and-dismiss (no code):** hiring then dismissing shows everything, but costs the fee; not a real option.
3. **Read-only summary on the confirm screen (low risk, recommended first):** with the safe UI-tree text method
   (as the GJP rows), add a few lines to the confirm screen's panel area: the career ("Geomancer Lv2; Squire 2,
   Knight 2, Monk 3"), learned abilities per job (names from the ability text), and the equipped reaction /
   support / movement. All from the candidate record; no menu change, no reference nodes copied, no text-lookup hook.
   The careers already log exactly this per recruit (`guild: candidate N ...`), so the text is ready.

## Next step
Build option 3 after Regabond's OK; investigate option 1 only in a live session with the battle log on.
