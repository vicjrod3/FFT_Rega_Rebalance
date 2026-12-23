# Can the 999 HP cap be lifted? (research, 2026-12-23)

Read-only look at FFT_enhanced.exe, nothing built. Addresses are RVAs.

## Verdict: partial → likely feasible, needs one live UI test

The cap is not spread through the game. It's a short list of `999` constants, every one a single
immediate value that a hook or a 4-byte patch can raise. The storage already holds bigger numbers. The
one unknown is the **screens**: whether the HUD, status screens and damage popups draw 4 digits cleanly.
Only an in-game test can show that.

## Storage (fine)

- **Battle unit:** HP, max HP, MP and max MP are 16-bit words (+0x30/+0x32/+0x34/+0x36). The damage code
  compares them as signed words, so the safe ceiling is 32,767. 9,999 fits easily.
- **Roster/save:** the unit record keeps the *raw* HP/MP growth value (24 bits, clamped to 0xFFFFFF at
  0x276F8E). Max HP is recalculated from it at every battle and menu, and the cap is applied then.
  Nothing capped is written to the save, so raising the cap and later lowering it again is
  **save-compatible** both ways.
- **The engine already supports more than 999.** The stat routine (0x276EBC) picks the cap from unit byte
  +6 bit 0x04: 999 normally, **65,535** with the flag. The flag also divides by 10 instead of 100, so
  stats come out ×10. It's an unused or special-unit path, so it can't be used as is. It does show that
  the code after it copes with HP above 999.

## Every 999 site that matters (9)

| # | RVA | What it caps | Change needed |
|---|---|---|---|
| 1 | 0x276F11 | stat calc: max HP / max MP from raw growth | raise 999 (or set the 0x04 path's cap without ×10) |
| 2 | 0x277B8B | equipment bonus added to max HP / max MP | raise 999 |
| 3 | 0x284A7D | copy of HP / max HP / MP into the **display** struct (clamps <1000) | raise, *or keep it to show 999 while the real value is higher* |
| 4 | 0x30A321 | final damage/heal result: HP damage, HP heal, MP damage, MP heal (the **999 damage cap**) | raise if hits should do more than 999 |
| 5 | 0x30A0F5 | two formula outputs (damage/heal pair) | with #4 |
| 6 | 0x3095C6 | a %-of-max-HP formula result | with #4 |
| 7 | 0x30C518 | another formula's damage result (clamped 1..999) | with #4 |
| 8 | 0x30B9CD | absorb or restore amount added to the heal field (reaction 0x1BD path) | with #4 |
| 9 | 0x30BCF5 | same, second path | with #4 |

The other `0x3E7` constants in the exe aren't HP: a timer (0x3485BE), loop bounds (0x3FB3E0, 0x3912B6),
UI list code (0x391D75) and a non-battle routine (0xF00B6).

- **MP:** sites 1, 2 and 3 cap MP together with HP. Raising MP is the same work and optional.
- **The 999 damage cap:** sites 4-9 are separate from the HP cap. HP could go past 999 while single hits
  stay capped at 999. With our pacing, hits are well under 999, so the damage cap barely matters
  until the late game.

## Formulas and AI

- **%-based formulas** (Gravity/Graviga, Lich, Demi-type, Blood Price-style MaxHP%) read the 16-bit max
  HP. They scale naturally. Their results then pass through the damage cap (#4-#7).
- **Death/Doom/KO checks** test HP == 0, not 999.
- **No AI code compares HP against 999.** I didn't find a 999 constant in the AI routines.
- **Fixed amounts** (Potion 30/70/150, Elixir sets HP to max, Phoenix Down) are unaffected.

## Risks

- **UI (unknown, main risk):** whether 4-digit HP fits in the battle HUD, unit status screens, formation
  and party menus, and damage popups. Site 3 suggests the screens were only ever given ≤999. They might
  cut off a digit, overlap the "/", or draw correctly.
- **Other mods:** anything else that assumes ≤999 (e.g. WotL Restoration's own code, if any).

## How to try it cheaply (when wanted)

A DLL option that patches sites 1-3 to 9,999 at start, with our JobData unchanged. Then give one unit max
HP over 999 for a single battle (e.g. a temporary JobData multiplier), and look at the HUD, status screen,
formation menu and a heal popup. If the screens are fine, add sites 4-9 for the damage cap as a separate
choice. Undo is turning the option off. Saves aren't affected.

**Count:** 9 code sites (3 for the HP cap, 6 for the damage cap). Risk: low in the battle code,
unknown in the UI.

## Test result (Regabond, 2026-12-23, 2.10.1)
- Battle HUD: "HP 1500/1500" drew cleanly (4 digits fit).
- In-battle Units > Status for the same unit: 999/999. One more clamp exists on the status-screen path; not a 0x3E7
  immediate nor a 16-bit compare with 1000 (searched). Still to find.
- The crash during enemy turns in that session was not the HP test: all four recent dumps (also before the test
  existed) share one signature, traced to the gJP screen pieces being written after their screen was freed (2.10.4).
- Test turned off on Regabond's PC (Tests/hpcap.txt deleted) until the status clamp is found.

## 2.10.5: the real crash (enemy turns)
- Dump 27752 (resumed autosave): the original fault is native, FFT_enhanced+0x30B11A `mov byte [r11+2], 0xB`
  (write to 0x2), in the Shirahadori/Archer's Bane routine 0x30AFEC, right after its call to the reaction roll 0x278E68.
- 0x278E68 is a leaf without unwind data that never writes r11; the compiler let callers keep pointers in r11 across
  the call. Our managed roll hook clobbered r11. The coreclr frames in every dump are the secondary crash.
- Fix: RegSave.cs - the roll hook goes through a stub that saves r11 (and the shown-fee getter 0x2EECF8 saves r9-r11,
  the volatile registers it leaves alone). Checked all hooked functions: every other one clobbers all volatiles itself.
- Stub verified standalone (scratchpad refl test): without it managed code trashes r10/r11; with it they survive.
- Not caused by the HP test; units with HP 1500 in the autosave are harmless (16-bit fields, damage cap 999).
- Who: in that battle units 0-15 are the enemies (unit 0 = the Mindflayer, job 108) and 16-20 Regabond's party. The
  Blade Grasp unit is Regabond's unit 19 (job 80, reaction 0x1C3); the crash came while the AI planned enemy unit 4's
  attacks on units 18-20 (log 02:00:30). The Mindflayer has no Blade Grasp.

## 2.13.0: the status-screen clamp found (static)
- Two more copies of a battle unit's HP / max HP / MP / max MP (+0x30/+0x32/+0x34/+0x36) into a display struct
  (+0x0C/+0x10/+0x12/+0x16), in 0x360048 (at 0x360135) and 0x39625C (at 0x3962DD). They clamp with
  `mov edx, 1000; lea eax, [rdx-1]; cmp cx, dx; jb; mov cx, ax`, so no 0x3E7 immediate: that's why the earlier
  search missed them. The site-3 copy (0x284A08) builds from computed stats; these two build from the battle unit,
  which is what the in-battle Status page shows.
- HpCapTest now also sets those two 1000s to Cap + 1 (still only with Tests\hpcap.txt).
