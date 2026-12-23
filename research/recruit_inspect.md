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

## Regabond (2026-12-22): reuse the vanilla roster screens, no custom summary
Findings so far: the menu-unit builder 0x28B7D0 is called only by the Guild (list build 0x2EFBE0 and GuildFrame
0x2EF3FC), which fills the shared menu-unit pointer array 0x1800F50 with the candidates. If the roster's job grid /
job card / ability screens read their unit through that same array (by the selected index 0x1811428), they could show
a candidate without borrowing a roster slot; opening them would then be a menu-state change (0x1848BB0) to the
roster's job-screen state, guarded and restored on exit, with learning/equipping/job changes blocked.
2.9.18 adds a read-only probe (`menu probe:` lines: state, selected index, menu unit pointer on every change) to
confirm this in one short test before anything is built.

## 2026-12-23: what the 2.9.18 probe showed (2.10.1 session log)
- The Guild's candidates and the party roster use **one shared menu-unit array** (0x1800F50): candidate k and party
  slot k get the same pointer (e.g. 0x...15A0 for both sel 0). So the roster's screens read "menu unit [sel]", and a
  candidate loaded there could in principle be shown by them.
- Menu state (0x1848BB0): 0x2B Guild grid, 0x15 recruit status page, 0x2C confirm, 0x14 roster status. Browsing the
  roster's job grid, job cards and Learn list all logged **0x0000**: that variable doesn't tell those screens apart,
  so it can't drive (or guard) a jump into them.
- Decision: not built in 2.10.2. Next step is a probe of the screen stack those job screens use (another variable),
  logged while Regabond opens Units > a unit > Jobs > a job card > Learn Abilities and backs out, once.

## 2026-12-23: 2.12.6 probe run (Units > unit > Jobs > job card > Learn, back out; battle-20261223-1518.txt)
- **0x1811424** (a word just before the selected index 0x1811428) goes 0x00 -> 0x0E when the Jobs screen opens
  (probe 8) and back to 0x00 when it closes (probe 16); unchanged on the job card and Learn screens in between.
  Best candidate for "which roster sub-screen": next step is static RE of its writers (the sub-menu dispatcher).
- A group flips on every open and close (0x1849E19, 0x184B200, 0x1874A18/19, 0x1876B68): transition flags.
- 0x184B1FD and 0x18622E5 only count up: counters, not a screen id.
- The "screens" line was capped at 24 widget names per UI and the big UIs list the same first names on every
  screen, so it didn't separate the screens; a set difference between settles would be needed.
- 2.12.6 crashed on the Guild grid right after (coreclr AV reading 0): the cross-UI coin/label copies; 2.12.7
  copies within one UI only.

## 2026-12-23: static trace of 0x1811424 (offline)
- 0x1811424 is the party menu's **sub-screen id**, used by dozens of routines. The dispatcher at 0x2BC720 turns a
  UI command id (read from [g_3CDA...+0x3488], compared with +0x348C) into a screen id:
  0x452 -> 3 (calls 0x369AB0), 0x3EB -> 5, 0x454 -> 0x1D, 0x4B0/0x7D0 -> 0x10 (0x332DB0), 0x514 -> 0x12 (0x3666CC),
  **0x578 -> 0x0E = Jobs (calls 0x367F30 -> jmp 0x368B4C)**, 0x5DC -> 0x1B; also 0x19, 0x1A, 0x1C, 0x1E.
- The job card and Learn Abilities are states inside screen 0x0E (its handler family 0x366xxx-0x369xxx also
  writes 0x1811424: 9, 0x11, 0x13...). 0x367F38 takes a unit index in cx and builds per-unit job data (calls
  0x2888E8 with 0x36 and the unit), the likely entry point for showing a non-party unit's job tree.
- 0x1811428 (selected index) is read by the same family; the Jobs screen works from the party slot.
- Next for recruit inspect: find how 0x368B4C picks the unit (slot -> unit record) so a candidate's record can
  be presented for the screen's duration.

## 2026-12-23: gil coin on the Guild grid: no safe inline route
- The game's text has an inline icon code (U+E104 then U+F0000+id; `<icon=N>` in the text tables, drawn by
  0x3DDC38 from the Icon table). Every font_icon, base, treasure, glossary and poacher icon was viewed: none
  is the coin.
- The coin (IconGil) is a part of ui/ffto/common/textureparts/ui_common_02_uitx, used only by the gil sub-UI
  (ffto_common_gil.uib, embedded in the Guild UI as TextBoardGillType02). The Guild grid UI
  (ffto_warriors_guild.uib) loads ui_unit_tex_02, ui_unit_status_01 and ui_shop_parts only, so it has no node
  that can show the coin. The fee line keeps "gil".

## 2026-12-23: how the Jobs screen picks its unit (offline); verdict
- The party menu's screens (Jobs = sub-screen 0x0E, handler 0x368B4C, family 0x366000-0x36C000) read their unit
  only through the shared menu-unit array 0x1800F50[0x1811428] (32 references there, none to the roster array
  0x11A7D10). So they *would* show a candidate if its menu unit sat in that array, as it does while the Guild runs.
- Slot 0x36 of that array is the Jobs screen's preview unit: 0x367F38 is the job-change preview/dissolve effect, and
  0x2888E8(slot, job, apply) is the job change itself (it rewrites the unit's job and gear: a write path to block).
- **Blocker:** the party menu runs on its own screen controller (global 0x3CD9DC0: command at +0x3488/+0x348C, set
  by 0xEBF88, dispatched by 0x2BC720). The Guild never uses that controller (no call to 0xEBF88 from the Guild
  code); it is a separate state machine (0x1848BB0). Opening the Jobs screen from the Guild means switching the menu
  system into the party menu while keeping the Guild's candidate menu units in place, and the party menu's own
  setup would rebuild those units from the roster. There is no small, guarded switch for that, and it can't be
  checked without the game running: not built.
- What would be needed: one live probe session (debugger-free, read-only) logging which routines build the menu
  units when the party menu opens, then an experiment behind a test-switch file, tried by Regabond with a stored save.

## 2026-12-23: unit probe run (2.12.8, battle-20261223-1540.txt)
- Party menu commands seen (0xEBF88): 0x3E8 open the menu, 0x44C a unit's status, 0x578 Jobs (screen id 0x0E),
  0x0 close. The job card and Learn are inside Jobs (no new command).
- The list 0x1800F50 is filled once at load (build 0x284F6C(0,0,0) -> writer 0x285C30(0,0,0x35)). Opening the
  party menu calls build(0,0,0) again but changes no pointers: it refills the same buffers from the roster. Closing
  runs build(0,1,0), writer(0x12,0,1), build(0,0xFF,0).
- Entering the Guild grid swaps the list's pointers (the Guild's builder 0x28B7D0, not hooked here); leaving the
  Guild calls build at state 0x0D, which puts entries 1..14 back.
- Verdict: the Guild has no path into the party menu's controller, so the Jobs screen can't be opened from the Guild.

## 2.12.9 experiment (Tests\inspect.txt, test saves only)
The last recruit selected in the Guild is shown in the party menu's first slot the next time the menu opens: after
each build(0,0,...) the Guild's builder 0x28B7D0 is run on that recruit into slot 0. Guards: job change 0x2888E8 is
refused for slot 0; roster record 0 and the recruit's record are snapshotted and written back after every rebuild
and at the close sequence's last rebuild (mode 0xFF), which ends it. Equipping (inventory moves) is not guarded.

## Parked by Regabond 2026-12-23: he declined the first-party-slot experiment; it and the unit probe were removed in 2.13.0.
