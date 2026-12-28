# Handoff

## Pending in-game checks (Regabond, 2026-12-24: keep as reminders)
The one ordered script for the next launch is research/NEXT_TEST_RUN.md (covers everything below and 2.21.0).
- **Axe cleave (2.19.0):** one swing with two foes in the three tiles (front + both sides). Both should take damage and
  the battle log line should read "axe cleave (hit): ... 2 foe(s) in the area". Side-tile hits and ally skipping are
  already confirmed (2.18.1 test).
- **Flame Rod + Oil (Tests\procstack.txt on):** Oil has never landed yet (3 rolls at 19%, all missed). Look for
  "extra status record 101 (19%) landed" and Oil on the target. A run with the chance at 100% would settle it fast.
- **HP cap test (Tests\hpcap.txt):** confirmed (first player unit 1500/1500). Turn it off (rename to hpcap.off.txt)
  once nothing else needs it.
- Area preview probe (2.20.0): make Tests\areapreview.txt, aim an area spell at 2+ units and an axe Attack with
  foes beside the target, hold 2 s each; the "area preview:" lines and "ui text (area target" dumps feed the build.

## Older notes (2026-12-22, overnight)

**Installed: 2.9.18 (pending install)** (check ModVersion in C:\Reloaded-II\Mods\FFT.Regabonds.Rebalance\ModConfig.json).

## Untested in game (2.9.6 to 2.9.11): one session
1. Knight with Parry + Counter: both can trigger, one per hit (fall-through). The battle log `parry:` and `reaction:` lines show the rolls.
2. Two reactions on one unit (for example Vanish + Counter): low-Brave reactions favour low Brave.
3. Monk First Strike: if the attacker survives and can act, its attack still goes ahead (log: "survived and still acts").
4. Manafont + Lifefont together after moving (log `after move:`). The popup may show only one of them.
5. Blade Grasp (Shirahadori) capped at 80% at 100 Brave; Dragonheart is now high Brave.
6. Iaido / area preview: target an enemy, then Iaido, with the battle log on; the `hud layout` lines are for the preview build.
7. Guild careers: recruit jobs, job levels, learned abilities, GJP left over (`guild: candidate` lines). Rare bulk-GJP finds are about 1 in 16.
8. Guild fees and the GJP rows (from 2.9.5).
10. 2.9.12: careers also pick a secondary skillset, reaction, support and movement from learned abilities (check
    the recruit's equip screen). The battle log has `gil:` lines for every gil change (for the currency plan).
11. 2.9.13: hire a Guild recruit once; the `guild: hire fee` line shows the menu's gil-check value (for the can't-afford fix).
12. 2.9.14: a unit with two of Mana Shield / Cup of Life / Soulbind: when the first doesn't trigger, the next is tried (log line `tried 0x...`).
13. 2.9.15, fallen uniques return (option A): after a story character has fallen (crystal or chest), open the Guild a
    few times (1 in 3 lists offers one). Check that the candidate shows, has the unique's Brave/Faith, a matching
    generic job (Holy Knight -> Knight, Machinist -> Archer, ...), no gear, a 3x fee, and can be hired. Also hire a
    different recruit first and check the 3x fee stays on the right one (the list may shift). Log: `returning unique`.
    2.9.16: the copy is named for its generation ("Mustadio II"; "Mustadio III" if that copy falls too). The name
    field's location and encoding are a best guess (record +0xDC, detected UTF-16/UTF-8): check the name shows in
    the Guild list and after hiring. If the log says "keeps its generic name", the field wasn't recognized.
    A unique is offered again only after its latest copy has fallen.
14. 2.9.17 Guild fees: the game's single fee value (vanilla 1,500 for everyone: title, confirm-screen fee board,
    and the gil check) now follows the selected recruit's scaled fee. Check: the confirm board shows the grid's fee
    (Bruce Lv9 = 2,150); with less gil than the fee, the hire is refused; the charged amount (`gil: -N`) matches.
    The grid title should read "Who will you recruit?" with no fee (log `guild fee: title ...` or `no title ... among N texts`).
    Each grid card shows "N GJP" right of its fee (position is approximate; tell me if it overlaps).
15. 2.9.18 inspect probe (read-only): with the battle log on, open the Guild recruit list and move over a few
    recruits, open one's confirm screen; then leave, open the party roster, pick a unit, open its job grid, a job
    card and its abilities. The `menu probe:` lines tell me how those screens pick their unit.
9. Performer: Bard and Dancer both show as "Performer" with songs and dances, unlocked by Orator 3 + Geomancer 3.

## Done overnight (research, pushed)
- research/currency_balance.md: cost table by shop tier and a draft gil progression plan (targets per chapter).
- research/guild_afford.md: where the Guild's gil check is; fix options. 2.9.13 logs that value at each hire.
- research/guild_uniques.md: story-safety list; Regabond chose A (generic copy); built in 2.9.15.
- research/enhanced_encounters.md: secondary objectives and dynamic loot notes.

- research/gender_locks.md: unlock/JP gender checks found; the gear check isn't (needs a live session); one-id Performer plan.

## Next steps
- Area-damage preview build (after the HUD layout log).
- A can't-afford check for the scaled Guild fee.
- Career follow-up: pick the secondary skillset, reaction, support and movement (offsets confirmed, see recruit_careers.md).
- Full-game currency balance; enhanced encounters (secondary objectives, dynamic loot).
- Remove the gender locks; free the Performer slot (one id, sprite by gender).
- Final options pass. With Text: Vanilla, our job and skillset text is removed, so the names go back to Bard/Dancer.
- Weather effects in story missions and random encounters (Regabond, 2026-12-26). Research later; see encounters_plan.md section 8.

## Bonus (check on later; Regabond, 2026-12-28)
- Equipment visuals on characters. No work yet. The game draws only the held weapon/shield, and only during action
  animations (fft-tic-reference: ItemSprite_LoadPalettes, weapon sheet g2d entry 161, battle_wep1/2_shp.bin frames,
  WeaponPoseFollowsTheEquipCategory). Options:
  - Cheap: a different held picture or palette for some weapons; reuse the unused sheet pictures (boomerang, disc,
    two dolls). Mostly data/palette work.
  - Medium: keep the weapon visible while standing or walking. New drawing code; unexplored.
  - Big: armor, helmets or accessories on the body. The body is one drawing per job, so it needs new art for every
    job and pose plus a layering system. Likely out of scope.

## 2.9.19-2.9.21 test list (2026-12-22)
16. Crash fix: reaction rolls on any attack (the Monk crash). On an error the Reloaded log says "reactions: error in ..."
    and reactions are vanilla until restart.
17. Job grid GJP row: label clear of the bar; a 4-digit value right-aligned, shrunk, with a narrow comma.
18. New recruits: abilities in their prerequisite jobs, about 20% of the budget as GJP, a secondary and an R/S.
19. Crystals: 3 turns, full vanilla ability offer; a picker who knows some of them gets JP ("crystal: N known abilities").
20. Geomancy: Toad/Stop/Petrify/Confuse/Sleep/Doom/KO single target; Toad/Confuse/Sleep 25% + 5 x PA.
21. Font test: Potion's description ends with "Font test: 1★ 2☆ 3◆ 4◇ 5• 6† 7♦ 8✦ 9※" - which numbers show a symbol?
22. Nature's Wrath probe: a Geomancer with Nature's Wrath gets hit (on any terrain); the `nature probe:` lines.

## Performance (2.10.7, 2026-12-23) - rule: the mod must not cost frame time
- UI text work (Guild fee/gJP lines, job grid/cards, status gJP, help line) runs only after a change: input
  (the action state UpdateActions fills, bytes that change every frame auto-masked), mouse, menu state 0x1848BB0,
  selected recruit; then a 45-frame settle window; plus a light check every 30 frames as a safety net. A quiet
  frame does one 128-byte compare, GetCursorPos and two key reads.
- The full UI walks (Locate/LocateGuild, ~150 ms) run once per screen open (and once when the hire confirmation
  opens), never per frame.
- Logging: off unless Logs\enable.txt exists. BattleLog.Write($"...") uses an interpolated-string handler, so with
  the log off nothing is formatted and the holes aren't evaluated (no cost in the battle hooks).
- Hot battle hooks: no allocations on the common path (reaction fall-through loop replaced a closure).
- Measured timings: pending the first 2.10.7 session ("ui timing" lines every 5 s on busy screens: frame gap,
  mod time per frame avg/max, Guild hook call counts, what triggered the work). Tests\uigate-off.txt gives the
  before numbers in the same build. Fill in: idle frame cost, Guild screen, battle turn.
- Suspect to check in those numbers: "fee value writes" per 5 s. If the game resets the fee value every frame and
  SyncGate writes it back every frame, the Guild grid may be refreshing constantly (the slow sprites).

## Test setup (2026-12-23)
- research/test_saves.md: save backup, tools/save_swap.ps1, crash-dump .reg files (enable/undo) in E:\Dev\FFT\dumps.
- research/test_battle.md: Tests\testbattle.txt (Mandalia Plains test enemies). Currently ON in the installed mod
  together with Logs\enable.txt, for the coordinator's driven test run; turn off = delete the file (the mod removes
  the live overrideentrydata.nxd at the next start).
- Crash dumps ON since 2026-12-23 18:18 UTC (Regabond ran enable-crash-dumps.reg; key verified: DumpType 2,
  DumpFolder E:\Dev\FFT\dumps, DumpCount 5). After a crash, read the newest .dmp there. Undo: disable-crash-dumps.reg.

## 2.11.3 run (log battle-20261223-1021.txt, coordinator drove)
- Fall-through confirmed: Nature's Wrath (Madison, unit 17 job 87) didn't answer, lent Counter (secondreaction.txt)
  then triggered, "vanilla would have stopped" (10:37:55, 10:38:02).
- Nature's Wrath DID queue 3 times ("nature probe:" at 10:35:09 x2 during the Red Dragon's AI preview of ability 335,
  10:37:55 real hit). Queued slot +0x10 = 0x1B5 (the reaction), +0x28 = the hit's ability (0x14F) or 0 on the real
  hit. No geomancy follow-up action logged, so the queued Nature's Wrath produced no attack there.
- No Vanish (Zell) or First Strike rolls logged; no Knight was hit.
- Guild confirm (menu state 0x2C) look found no "1500" text: 2.11.4 matches with format codes skipped and logs texts.
- Timing: idle heartbeat frames spent up to 16 ms in the HUD layout log and 7 ms in value lines: 2.11.4 fixes.

## 2.11.4 - 2.11.10 (Guild UI and idle cost, tested by the coordinator 2026-12-23)
- Idle: the twice-a-second heartbeat compares a cheap fingerprint (pool, grid, selection, Guild state) and runs the
  UI pass only on a change: idle mod time 0.16 ms/frame + 18-24 ms spikes -> 0.005 ms, no spikes. The HUD layout
  log (16 ms a look) is opt-in via Tests\hudwatch.txt. Reaction-slot watch builds its text only on change.
- Guild menu states: 0x2B grid, 0x15 recruit detail page, 0x2C hire confirmation.
- Confirm fee: the box's pieces live in a big UI (TextBoardBuySell/Gil "1,500" with comma codes, and
  Gil/.../TextBoardReferralFee/Title). First confirm per session walks the big UIs (~340 ms once), then the pieces
  are reused (no walk). Fee now matches the grid (tested on 6 recruits).
- Recruit detail page gJP: looked for 0.3 s after 0x15; first detail page per session is a full pass (~170 ms),
  later ones skip the walk when the line is alive. Shown as one string "gJP 1293" in the label piece (box sized to
  the text; the piece is right-aligned); no separate number, no bar copy, no comma (every comma form drew gaps).
- Party status pages show no gJP line (not asked for; left as is).
- "Rare find" recruits (1 in 16) show ~6,000-9,000 gJP by design.

## 2.11.11: Nature's Wrath probe (Geomancer innate not built yet)
- Why Nature's Wrath didn't answer the archer: see research/geomancer_innate.md "Finding" (vanilla: it answers only
  actions flagged 0x80, never plain weapon attacks). The innate needs the tile -> Geomancy resolution, found only
  when a Nature's Wrath counter actually runs.
- In-game check (test saves only: save_swap.ps1 use guild-tests-1223, restore after): create Tests\naturewrath.txt,
  start the game, Mandalia test battle, Madison (Geomancer, Nature's Wrath equipped) on different terrain types;
  let enemies hit her with weapons. Wanted in the log: "nature probe: ... queued", then an "action: unit 17 -> ..."
  line with the Geomancy ability id, per terrain. "[not the frame thread]" marks checks off the game's frame thread.

## 2.12.0 (not installed; coordinator tests with Regabond's go)
- Geomancer innate built (GeomancerInnate.cs; research/geomancer_innate.md "Probe result and build"). Job text
  (innates On variants) adds "Weapon attacks also cast the Geomancy of the tile it stands on."
- Recruit/status gJP: back to label + number pieces; the right-aligned number moves right 17 px per digit past the
  vanilla JP number's count, so it starts like "JP 298" and the label stays put.
- Probe saves stored as test state "probe-1223"; Regabond's saves restored and verified; Tests\naturewrath.txt removed.

## 2.12.1 (2026-12-23)
- Geomancer innate fix: the attacker now comes from the weapon routine's attacker pointer (WeaponHooks.AttackerGlobal);
  the 0x7B0770 byte is not a unit index (read 0x01 when unit 16 attacked). Hits inside a reaction are skipped.
- Verified in game: Agrias (unit 16, job 86) hit Red Panther unit 2 twice: weapon 81, then ability 130 (tile Geomancy,
  formula 36) at unit 2 for 84, proc 80% landed, each once, never on herself; battle continued normally.
- Untested: the target reacting first (Vigilance rolled no both times), and a weapon hit that KOs the target.
- Cosmetic: the banner reads "Nature's Wrath" (the innate uses that reaction's slot).
- gJP header label moved 42 px left (HeaderLabelLeft) so it starts under "JP"; not yet seen in game.
- Test state stored as geo-1223; Regabond's saves restored and match the backup.

## Standing rule (Regabond, relayed 2026-12-23): copy vanilla mechanics
Don't reinvent the wheel: for UI and features, reuse the mechanics of working vanilla UI/features (their widgets, data
sources and formats) rather than drawing over them or tuning pixel offsets. Feed values at the game's own source.

## 2.12.3 (2026-12-23)
- Confirm-box fee source found: the hire confirmation ("ComfirmWindowEmploy") is set up by a window routine at
  0x29E86C (vtable entry at 0x712538) that builds the two fee entries (TextBoardBuySell's Gil, the ReferralFee board)
  from a constant: `mov dword [rsp+30h], 5DCh` at 0x29E99B and 0x29E9E9. 0x2EECF8 (the "shown fee" getter) is never
  used by it. GuildHooks now hooks 0x29E86C and writes the selected recruit's fee into those two immediates just
  before it runs (log "guild fee: confirm window set up with N ... at the source"). When that ran within 3 s, the
  confirm look skips the text fix ("confirm box fed at the source - no text fix"); otherwise the old fix still runs.
  Unverified: whether the routine runs on every confirm open (the log line answers it).
- Recruit page gJP row: label back at the JP label's own place (HeaderLabelLeft 0); the bar copy 37 further left
  (BarBeforeLabel) so it is in front of "gJP". The 2.12.1 "42 px right" report was probably from another page.
