# Enemy AI: does it use our features? (started 2026-12-31; research only, nothing built)

Regabond: after the battle audit, clean up the enemy AI so it uses our features better, or at all. This file collects
AI issues noticed while doing N6, missions and the battle audit. The full pass (how the AI picks actions, feature by
feature, AI-xx fixes ranked data first, then code) comes after the audit.

## Noted so far
- From N6 (research/encounters_n6.md, "AI limits"):
  - Calculator aims badly and often hits its own side.
  - Mime is useless alone.
  - The AI never combines Oil Flask with fire across two units.
  - Dark Knight spends HP even at low HP.
  - Performer's dance-while-singing (K1) is untested with an AI unit.
- ENTD AI byte 35: focus unit 0x40, stay near XY 0x20, aggressive 0x10, defensive 0x08. These are data knobs per
  unit (the Mod Studio's field names, from FFTPatcher).
- From missions (research/encounter_missions.md):
  - R1 leaders may flee and drag a fight out.
  - R2 VIP guests may be ignored or rushed. Tune with the byte-35 flags (focus unit, defensive).
- From the battle audit (research/battle_audit.md):
  - Several swaps add Oil Flask Chemists next to Black Mages. Whether the AI throws Oil before the fire spell lands
    is the key AI check.
  - Squires and Knights with Defend: does the AI ever use it?
  - The Mime swaps (430, 452) depend on an acting ally nearby.

## How the AI picks an action (2026-12-31; skeewirt/fft-tic-reference, CC BY 4.0, plus the exe)
- **Listing:** the AI lists each unit's usable abilities (Ai_ListUnitCommands, rebuilt at battle load and when
  statuses change).
- **Simulation:** for each action and tile it simulates the turn on a preview copy (Battle_AITurnRun). A trial roll is
  the middle value and a hit always lands.
- **Scoring:** the outcome is scored by the tail at 0x38A849..0x38A9D3. For every unit:
  - HP × 128 / max HP;
  - plus tbl_AiStatusValue[s] (0x7B22F0, 40 int16) for each status it has;
  - plus an MP term (MP × 64 / max MP, scaled by a per-unit AI byte);
  - plus 51 per matching stored word.
  - The acting side adds and the other side subtracts. Ai_ComparePlans keeps the highest worth, and the hit chance
    only breaks ties.
- **What isn't scored at all:** Brave, Faith, PA, MA and Speed.

### What that means for our features
| Feature | AI value today | Effect |
|---|---|---|
| Steel, Stand Fast, Inner Calm (Brave), Prayer (Faith), Battle Chant, Magick Melody (stacks) | 0 | never better than doing nothing; only picked on ties |
| Defend / Evasive Stance (status 6 Defending) | 0 | same: only "used" on ties, which is why it seemed tied to the support |
| Oil (status 16) | +7 on an enemy (status value −7) | far below a normal hit (a 20% HP hit ≈ 26), so Oil Flask is rarely thrown and never set up for fire |
| Haste 19, Regen/Protect/Shell 25, Reraise 12, Faith 6, Slow −39, Stop −90 | as listed | the stock buffs and debuffs work |
| Dark Knight HP costs | HP lost counts against itself | it should avoid them at low HP. If it doesn't, the cost isn't in the simulated result (to check) |
| Math Skill | simulated like any area spell | it hits its own side when the sum comes out positive, which is consistent with the low −1 per wrong-side target |

## Proposals (AI-xx; nothing built)
- **AI1 (data, small): adjust tbl_AiStatusValue in memory at load.**
  - Defending 0 → +15, so a hurt unit takes the stance.
  - Oil −7 → −20, so Oil Flask is worth a turn.
  - Other values stay as they are. This is "feed the value at the source": same table, same scoring.
- **AI2 (code, one hook in the score tail at 0x38A984, before the side sign).** It adds a stat term for each unit:
  - (Brave − 50) / 2 for units with a Brave-scaling attack;
  - (Faith − 50) / 4 for casters;
  - 8 per PA / MA / Speed stack.
  - With it the AI values Steel, Stand Fast, Inner Calm, Prayer, Battle Chant and debuffs like Doubt Faith, at about
    the scale of Haste (19).
  - It runs only inside AI trials (already per decision, not per frame).
  - Needs: the unit field offsets in the preview record (r10 = record base + the HP word at +0x16), read in the exe
    before building.
- **AI3 (data): ENTD byte 35 flags per story unit.** "Defensive" for VIP guests and R2 escorts, "focus unit" for
  lieutenants guarding a boss. These go in the battle-audit tables as they're built.
- **AI4 (check):**
  - the Dark Knight HP cost in the simulated result;
  - Math Skill's wrong-side penalty (−1; −4 with flags4 bit 3: set bit 3 on Math Skill actions so the AI avoids
    hitting allies);
  - the Performer's dance-while-singing (K1) with an AI unit.
- **Order:** AI1 and the Math Skill flag first (data), then AI2 (code). Each is behind a Tests switch until tested.

## Built 2026-12-31 (Regabond approved AI1 and AI2; AiTuning.cs, untested)
- **AI1:** at load, tbl_AiStatusValue Defending 0 → +15 and Oil −7 → −20. Turned off by Tests\noaistatus.txt.
- **AI2:** a hook at 0x38A984 adds this term to each unit's worth, before the side sign:
  (Brave − 50) + (Faith − 50) / 2 (only when MA > PA) + 4 × (PA + MA + Speed).
  - r10 there is the preview unit + 0x1A. MP, max MP and the statuses line up with the unit's +0x34, +0x36 and +0x61,
    so Brave, Faith, PA, MA and Speed are at r10 + 0x11, 0x13, 0x24, 0x25 and 0x26.
  - Steel's +10 Brave is worth about 10, a PA stack 4, Prayer's +10 Faith 5 on a caster. A normal hit is about 26,
    so attacks still win when they're available.
  - Turned off by Tests\noaistats.txt.

## AI3 built 2026-12-31: Arithmetician aim (ArithAim.cs, untested)
- **When:** at the start of each AI turn (Battle_AITurnPrepare 0x31F534), for an AI-controlled unit that uses
  Arithmeticks.
- **What:** it keeps only the one target pair (CT/Level/EXP/Height × Prime/5/4/3) with the best "your side hit minus
  its side hit", and only when that's positive. With no positive pair, there's no Math Skill that turn. The other
  pairs' learned bits are cleared.
- **How the test works:** it copies the game's own marker, sub_140280850 (the value per stat, the exclusions, the
  prime table and the tile height).
- **Who it skips:** player-controlled units (+5 bit 3), so a charmed or confused player Arithmetician keeps its list.
- **Random squads:** Arithmeticians join from Ch3, at battle load only and only while AI3 is on.
- **Switch:** Tests\noarithaim.txt.
- **Risk to check:** the AI command row is built at load and on status changes. If the Math Skill pairs are read from
  that cached row rather than the live learned bits, the turn's pick has no effect.
