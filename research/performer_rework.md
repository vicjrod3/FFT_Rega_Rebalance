# Performer rework (Regabond's sheet, 2026-12-29)

**Decided (Regabond, 2026-12-29):** one merged job (built 2.39.0, see the end); movement: Encore Step (P19a) and Swift
Feet (P21); Crowd Pleaser dropped ("2 abilities are enough"); innate Defense Boost.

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
  - How performing works (TIC reference, skeewirt): Performing is status 7 (+0x61 bit 0x01). The repeating ability
    is the word at +0x1A2, and the charge counter is +0x18D (copied from that ability's CT). Unit_SetChargeStateBits
    (0x279370) sets or clears all of it. A song is a performance today, so casting one replaces the dance.
  - Instant: songs get CT 0 and lose the repeat (the ability's performance/charge setting, data; to confirm which
    field).
  - Keeping the dance: when a Performing unit uses a song (86–92), save +0x1A2, +0x18D, +0x1BD and the Performing bit
    before the action and put them back after it. Small code, one hook on the action start/end. What isn't pinned
    down yet is where the game clears Performing when the unit acts (one probe in game finds it). Risk: low; the
    dance just keeps ticking on its own CT.
## Job
- **Job slot and gender:** generic jobs are one job id each. The game never stores their sprite: it computes it from
  the job and the gender, male = 2 x job − 0x34, female = that + 1 (TIC: GenericUnitSpriteNumberFromJob). Bard (91)
  therefore has a male sprite slot 130 and an unused female slot 131. Dancer (92) has an unused male slot 132 and its
  female sprite at 133. Vanilla made them two ids because each has only one gender's sheet. The Job Tree already
  shows a woman the Dancer panel in the Bard's place (JobList_Build swaps 91/92 by gender).
  - **One id is possible:** put a copy of the Dancer's sprite files (slot 133) into slot 131 (a file replacement through
    the mod loader, no code). Then job 91 shows the Bard on men and the Dancer on women, and job 92 is freed. To
    check: the file names of sprites 131/133 in the pac, and that WotL Restoration doesn't already use 131.
  - **Fallback:** keep 91 for men and 92 for women (since 2.9.11), with the same name, skillset, equipment and
    innate, so they play identically.
- **Equipment:** the two lists already match except Books (Bard only). Proposal: use the union, Bard's list, so both get
  Books.
- **Innate:** Bard has Magick Defense Boost, Dancer Defense Boost. Recommendation: **Defense Boost**. Dances reaching 6
  tiles put the Performer near the front, where physical hits are the main threat; casters are already handled by
  Shell from Nameless Song.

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
| P19b | Crowd Pleaser (was Gil Snapper, 439) | Gains gil when damaged, as Gil Snapper does (moved here and renamed). As a movement ability (gil on each move) it would need code | data as a reaction |
| P19c | Light Feet | Move +1 and ignores terrain movement cost | code (Move +1 alone is data) |
| P21 | Swift Feet (Regabond, 2026-12-29) | Allies that start their turn within 2 of the Performer get Move +1 for that turn | code (built 2.38.0) |
| P20 | Curtain Call | Teleport up to 3 tiles (Teleport, shorter, never fails) | code |

## Ability-slot budget
- Freed: 87, 88, 90 (cut songs) + Movement +3 (488), Jump +3 (491), Fly. Six ids, plus the 6 free from free_slots.md.
- New ids needed: 0. Every song and dance keeps its id and gets a new effect.
- Movement: P19b/P19c/P20 can reuse 488/491/Fly. The rest still needs ids from the 6 free + 3 cut.

## Build status (2.38.0)
- Built: P1, P4, P6, P7, P8, P10–P14 (code + data), ranges, instant songs, Encore Step (id 510), Swift Feet (id 481),
  Defense Boost innate for both, Books for both, text in every copy. Cut: 87, 88, 90, Movement +3, Jump +3, Fly.
- Movement ids: 481 and 510 were free; 488/491/507 keep built-in effects (Move +3 / Jump +3 / Fly), so they weren't reused.
- Not built yet: Crowd Pleaser (no "Find Gil" ability exists; asked Regabond: Gil Snapper or Treasure Hunter), the one-id
  merge (sprite copy + Job Tree), Mincing Minuet stays vanilla damage.
- To test in game: dance radius (area 6/8 on a repeating dance), song while dancing (log "charge state ..."), that
  481/510 can be equipped as movement abilities, Finale's crit, Witch Hunt's drain, Swift Feet's Move.

## One merged job: findings (2026-12-29)
- No sprite copy is needed. Sprite 131 (Bard's female slot, 2 x 91 - 0x34 + 1) is already the Dancer sheet (odori_w;
  130 is gin_m, the Bard). A woman in job 91 would show the Dancer as it is.
- The blocker is code, not art: the game refuses Bard (91) to women and Dancer (92) to men by fixed id in eight
  functions (TIC: BardDancerRefusedBySex): JP awards, starting JP/levels, ability learning, the two job lists and the
  unlock mask. The Job Tree also needs exactly one of 91/92 in a unit's list (panel positions).
- JP and job levels are kept per job, so a woman's Dancer JP/level (job 92) would have to move to 91, or be lost.
- Plan: patch the eight tests so 91 is allowed for both and 92 for neither, keep 92's data identical as a fallback,
  and move each woman's 92 JP/level into 91 once when a save loads. Needs an in-game test with a save that has a
  Dancer (not done; waiting for Regabond's go).

## Built 2.39.0
- Job 91 for both genders: the 13 byte patches in GenderLocks.InstallPerformer turn off the Bard tests and leave Dancer
  (92) out of both job lists and the unlock mask. No JP migration (Regabond restarts saves): a woman already in job 92
  keeps it and plays the same. Story/enemy units set to job 92 are unchanged (same skillset and look).
- Job descriptions updated in every job text copy.
