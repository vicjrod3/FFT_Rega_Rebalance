# Status abilities: which stat each should scale with (draft, 2026-12-20)

**How hit chance can scale today.** Each ability's formula picks the stat; switching formula is a table edit. X is
the base chance.

| Code | Hit chance | Formulas |
|---|---|---|
| MA·F | (MA + X)% × caster's and target's Faith | 10 hostile, 11 friendly |
| MA | (MA + X)%, no Faith | 61, 65 / 80 / 81 (status) |
| PA | (PA + X)% | 51 (status), 43 (with stat drain) |
| SP | (Speed + X)% | 63, 64 (Undead only) |
| flat | X% or 100% | 28/29, 56 |
| Brave / low Brave | — | needs the battle-code hook (research/damage_code.md) |

**Rule of thumb for the draft:**
- magick → MA·F;
- trained techniques → the job's main stat;
- quick tricks → Speed;
- words and nerve → Brave (once hooked);
- monster bodies → PA.

## Proposed changes

| Ability (job) | Status | Now | Proposed | Why |
|---|---|---|---|---|
| Doom Fist (Monk) | Doom | MA (80) | **PA (51)**, X 30 | Monk is a PA job; martial technique |
| Purification, Revive (Monk) | cure, KO | PA | keep | already PA |
| Steal Heart, Plunder Heart (Thief) | Charm | MA, opposite sex (41) | keep MA | charm is personal magnetism |
| Entice, Condemn, Insult, Mimic Darlavon (Orator) | Traitor, Doom, Berserk, Sleep | MA (42) | **Brave** (hook): Insult and Condemn up with high Brave; Entice up with *low* Brave | taunts take nerve; enticing a foe away takes cunning |
| Leg Shot, Arm Shot (Archer) | Immobilize, Disable | SP (63) | keep | precise, quick shots |
| Seal Evil | Stone (Undead) | SP (64) | keep | |
| Geomancy (12) | various | 19% proc | **built: 30% for the 8 milder statuses**, 19% for Stop, Stone, Doom, KO | replaces the multi-hit idea |
| Holy sword skills (Agrias, Orlandeau) | Stop, Doom, KO, Silence, Confuse | 19% proc | keep | story units are already strong |
| Muramasa, Ame-no-Murakumo (Samurai) | Doom/Confuse, Slow | damage + status (32) | keep | |
| Monster physical status attacks: Venom Fang, Eye Gouge, Beak, Sleep Touch, Zombie Touch, Oily Touch, Ink | Poison, Blind, Stone, Sleep, Undead, Oil, Blind | MA (80) | **PA (51)**, X −10 so typical chances stay close | bites and claws: a strong monster lands them more |
| Bewitching Gaze, Mind Blast, Doom, Blaster (monsters) | various | MA (61/80) | keep | mental and magical |
| Breath and touch "100%" monster skills (Bad Breath, Petrify, Goo...) | various | 100% (56) | keep, maybe 80% flat (28) later | |
| Mystic Arts (Oracle): Umbra, Quiescence, Fervor, Delirium, Repose, Induration... | various | MA·F (10) | keep | Faith is the Oracle's identity |
| Black/Time magick: Poison, Toad, Slow, Stop, Immobilize, Sleep... | various | MA·F (10) | keep | |
| White magick buffs, Esuna | buffs | MA·F (11) | keep | |
| Bard / Dancer songs and dances | various | flat X% (28/29) | keep, or Brave for dances (hook) | a performer's nerve |

## Open questions for Regabond

1. Monk Doom Fist and monster physical attacks to PA: yes?
2. Orator Talk skills on Brave (high Brave for taunts, low for Entice)? This needs the hook, so not before the next
   code batch.
3. Any job whose statuses you'd like on Speed (e.g. Ninja-style tricks)?
