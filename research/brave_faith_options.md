# Brave and Faith: options (2026-12-28, research only)

Regabond's question: today Brave and Faith mostly move over time only through the Orator/Mediator's Praise, Preach and Threaten-style skills, and he's not sure that's good. How could players engage with them more, or less?

## What they do today (vanilla, plus Regabond)

**Brave:**
- Sets the chance that a reaction ability fires (Brave %).
- Scales the damage of fists, knight swords and katanas (proposed core: × (Brave + 130) / 200).
- Low Brave helps one thing, Treasure Hunter. Below 10 the unit turns Chicken.

**Faith:**
- Scales magic both ways: the caster's Faith and the target's Faith both multiply spell damage, healing and status chances.
- At very high Faith a unit may leave the party.

**How they change:**
- Battle-only: the Orator's Praise / Preach / Threaten / Enlighten-style skills, and a few other abilities, change them during the battle.
- Permanent: a quarter of each battle-only change carries over afterwards (the vanilla rule). That carry-over is the "only the Mediator moves them" problem: it's slow, grindy and one-job.
- Our numbers model assumes Brave 70 and Faith 65 for everyone.

## Options

Numbered as in the Claude Doc (Regabond, 2026-12-28); the same numbers are used in brave_faith_plan.md.

| # | Option | What it changes | Pros | Cons | Default if picked |
|---|---|---|---|---|---|
| 1 | **No permanent shifts** | Drop the 1/4 carry-over; every battle starts at the unit's own Brave/Faith | Removes the grind and the leave-the-party risk; the Orator's skills stay a battle tactic | Takes away the only way to tune a unit long term (pair with 3 or 4) | carry-over 0 |
| 2 | **Job-based Brave/Faith** | Each job adds a modifier while it's the main job (Knight +10 Brave -10 Faith, Black Mage +15 Faith, Monk +10 Brave, etc.) | Ties the stats to identity; job choice becomes the way to tune them; no grind | Changes every unit when it changes job; needs a hook on the stat build | ±5 to ±15 per job |
| 3 | **Gear that sets or locks** | An item that locks Brave/Faith at its current value, or sets it to a value while worn (for example: an amulet "Faith 80 while worn", a helm "Brave can't drop") | An "options" item that fits our gear design; clear trade-offs | Each needs a hook (the bonus table has no Brave/Faith field) | 2–4 items |
| 4 | **Grow through actions** | Brave goes up a little when the unit attacks in melee or takes hits; Faith goes up when it casts or is healed by magic; small down-shifts for fleeing or not acting | Natural; rewards playing the unit's role; no grinding a single job | Hard to balance; needs a per-action hook and clear caps; can drift into the leave-the-party zone | +1 per battle cap, range 40–85 |
| 5 | **More battle-only sources** | Some items, statuses and job abilities raise or lower Brave/Faith for the battle (for example: Faith status +20, a war cry +10 Brave to allies, Fear -10 Brave on hit) | More decisions in a fight; uses the stats as a battle resource rather than a slow upgrade | Needs AI care (the AI already uses Praise/Preach); more to explain | 3–5 new sources, ±10 each |
| 6 | **Rare consumables** | Rare items that move Brave or Faith permanently by a few points (for example: +3 Brave, +3 Faith, and -3 versions) | A deliberate, limited way to tune a unit; no grinding | Needs free item slots and a use hook; loot tuning | 2–4 items, ±3 each |
| 7 | **Flatten their impact** | Narrow the range their effects work over (for example: damage × (Brave + 130) / 200 already gives only ±10% between 50 and 90; Faith could use (Faith + 100) / 165) | Random-start units are less lopsided; less "Faith 40 mage is useless" | They matter less, so engaging with them matters less too | Faith (Faith + 100) / 165 |

## Suggested combination

1 + 2 + 7, with 3 later as item options. (Superseded: Regabond picked 4, 5 and 6; see brave_faith_plan.md.)
- No permanent drift.
- Each job leans its own way, so a Black Mage plays as a high-Faith unit without grinding.
- Faith's swing is flattened enough that random-start units are all usable.
- 5 and 4 add the most play, but they're the most work and the hardest to balance. Leave them for after the core.

## Notes for the build (later)

- Option 1: one hook on the end-of-battle carry-over (to find; the Orator's change already goes through the battle-stat change routine).
- Options 2 and 7: they fit the stat-build hook planned for heavy gear (Unit_ApplyEquipment) and the damage core.
- Monsters keep their own values.
- Reaction rates stay Brave %, so option 2's Knight +10 Brave also means its reactions (Counter and the like) fire more often. Parry is evasion and isn't affected.
