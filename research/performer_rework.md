# Performer rework (Regabond's sheet, 2026-12-29)

Bard and Dancer become one Performer job. Numbering P1–P20 follows his sheet, top to bottom.
Feasibility: **data** = table edit only; **small code** = a hook that branches on the ability id; **code** = new mechanic.

## How performances work now (vanilla)
- Songs are formula 28 and dances formula 29. Both roll X% per unit, then pick the effect **by ability id** inside the
  formula (86–92 songs, 93–99 dances). Changing an effect means a hook on that branch, or giving the ability another
  formula.
- Area 255 hits every unit on that side of the map. A performance repeats each turn until the performer is hit or acts.
- **Ranges (Regabond, 2026-12-29):** dances radius 6 around the performer, Magick Melody 8; songs radius 4. Data
  (Range 0, Area N). To test: that the repeating dance accepts an area other than 255.
- **Songs become instant (Regabond):** CT 0, one cast, no repeat, and casting one doesn't end a dance in progress.
  CT 0 is data. Keeping the dance going is code: the performing state (the repeating ability and its status bit) has
  to survive the unit's song action. Needs research on where the game clears it when the unit acts.

## Job
- **Job slot and gender:** generic jobs are one job id each, and the game picks the male or female sprite by the
  unit's gender. Bard (91) and Dancer (92) are the exceptions: each has only one gender's sprite. Since 2.9.11 men get
  91 and women get 92, on one shared skillset (22/23 hold the same list), so in play it is already one job. Merging them onto one job id needs the game's
  sprite-by-gender logic, which isn't found yet. Proposal: keep two ids and rename both "Performer".
- **Equipment:** the two lists already match except Books (Bard only). Proposal: use the union, Bard's list, so both get
  Books.
- **Innate:** Bard has Magick Defense Boost, Dancer Defense Boost. Proposal: give both one innate. Pick one, or replace
  them with a new one later.

## Songs (allies, radius 4, instant)
| # | Ability | New effect | Proposed numbers | Feasibility |
|---|---|---|---|---|
| P1 | Seraph Song | Restores HP **or** MP | HP MA+20 if HP is below max, else MP MA+10 | small code |
| P2 | Life's Anthem | REMOVE | frees ability 87 | data |
| P3 | Rousing Melody | REMOVE | frees 88 | data |
| P4 | Battle Chant | Brave or Faith up | +1 temporary Brave or Faith stack, chosen at random per ally (Regabond, 2026-12-29) | small code |
| P5 | Magickal Refrain | REMOVE | frees 90 | data |
| P6 | Nameless Song | Random buff | Haste/Protect/Shell/Regen/Reraise, X 50 (vanilla's list; only the area changes) | data |
| P7 | Finale | Target ally's next attack is a critical | single target, range 4, instant | code (flag on the ally, read by the crit roll) |

## Dances (enemies, radius 6; Magick Melody 8)
| # | Ability | New effect | Proposed numbers | Feasibility |
|---|---|---|---|---|
| P8 | Witch Hunt | MP drain % | 15% of target max MP; the performer gains what's drained | small code |
| P9 | Mincing Minuet | −HP | vanilla damage (weapon value + WP) through the new core (x0.65 + spread) | data/small code |
| P10 | Slow Dance | Slow, Stop, Sleep, or −25 CT | one of the four at random, X 50 (Brave-scaled) | data (status row) + small code (CT) |
| P11 | Polka → Magick Melody | Faith up, all allies | +1 Faith stack, allies within 8, X 50 | data (rename, target allies) + small code |
| P12 | Heathen Frolick | Brave or Faith down | −1 Brave or Faith stack, chosen at random per enemy | small code |
| P13 | Distracting Dance (was Forbidden Dance) | Random status | Blind/Confuse/Silence/Toad/Poison, X 50 (Sleep, Stop and Slow move to P10) | data (a free status row, 29–31) |
| P14 | Last Waltz | Doom | Doom, X 34 (vanilla's X), Brave-scaled | data (status row) + small code (id 99 is hard-wired to all stats down) |

## Support / reactions (kept as they are)
P15 Magick Surge, P16 Faith Surge, P17 Strength Surge, P18 Bravery Surge.

## Movement (Movement +3, Jump +3, Fly removed): pick 1–2
| # | Idea | Effect | Feasibility |
|---|---|---|---|
| P19a | Encore Step | When it moves, allies within 2 regain 5% of max HP (Move-HP Up aimed outward) | code |
| P19b | Crowd Pleaser | Moving earns JP (a copy of vanilla's Move-Get JP effect) | data |
| P19c | Light Feet | Move +1 and ignores terrain movement cost | code (Move +1 alone is data) |
| P20 | Curtain Call | Teleport up to 3 tiles (Teleport, shorter, never fails) | code |

## Ability-slot budget
- Freed: 87, 88, 90 (cut songs) + Movement +3 (488), Jump +3 (491), Fly. Six ids, plus the 6 free from free_slots.md.
- New ids needed: 0. Every song and dance keeps its id and gets a new effect.
- Movement: P19b/P19c/P20 can reuse 488/491/Fly. The rest still needs ids from the 6 free + 3 cut.
