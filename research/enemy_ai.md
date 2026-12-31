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
