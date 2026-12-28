# Replacing the damage formulas: feasibility (2026-12-28, research only)

Sources: skeewirt's fft-tic-reference (CC BY 4.0) — Battle_ResolveAction, sub_14030A11C, Battle_Rand15,
Ai_SimulateActionOnTargets, Battle_AITurnRun, the Formula_* entries; our hooks in src/RegabondMod/WeaponHooks.cs.

## 1. One dispatch point: yes

- Every action and target goes through **Battle_ResolveAction (0x3099B0)**.
- It picks the formula id (1..106) and calls `g_FormulaHandlers[id]` (table 0x682BC8), the only caller besides the
  formula-106 re-dispatch.
- Afterwards **sub_14030A11C** finishes the result:
  - Battle_ScaleByDifficulty on the HP/MP damage words;
  - a per-formula post hook;
  - the 999 clamp.
- So there are three clean levers:
  - **(a) Per-formula table entries.** Repoint `g_FormulaHandlers[id]` to our C# for chosen ids, keeping the original
    pointer as the fallback. No detour on the shared path; ids we don't touch run vanilla.
  - **(b) The shared steps the handlers call.** These are what we already use:
    - the weapon XA step (all weapon formulas);
    - the gun routine;
    - the boost step (Doublehand, Attack Boost, Brawler);
    - the hit roll and proc check.
  - **(c) One post step.** Hook the finish step to rescale the final damage/heal word by formula class (a damage
    divisor), before the clamp. That covers every damaging formula at once.

## 2. AI and forecast use the same code: yes

- **The forecast** runs the same resolver with `Battle_Rand15` fixed at 0x4000 while g_BattleSimulating is set (so a preview
  never shows a critical).
- **AI planning** (Ai_SimulateActionOnTargets via BattleAct_BuildResult) and the AI's look-ahead trials (Battle_AITurnRun)
  resolve on the preview table with the same handlers.
- Anything done inside the resolver is seen by the preview and the AI alike. Our gun, axe/flail, fist and Geomancy
  hooks already show correct numbers in the forecast.
- Rule to keep: no random draws of our own inside a formula (use Battle_Rand15), or previews would flicker.

## 3. Formulas that matter

- 88 formula ids are used by 507 abilities, but the numbers come from about **12**:
  - weapon attack (1, 2, 5, 6, 7 by weapon type);
  - magic MA×Y with Faith (8, 78, 30/31/32);
  - hybrids (36 Geomancy, 49 Ashura-style, 45, 55 Rush);
  - heals (12, 76);
  - %-of-HP damage (9, 14, 83).
- The rest are hit-chance status formulas (10, 11, 51, 56...) or specials (steal, Brave/Faith, Golem, dragon). They have
  no damage to tune and stay vanilla.

## 4. Effort, risk, performance

- **Effort:** small-to-medium, because most of it exists.
  - Weapons already route through our XA hook.
  - Add one hook on the magic chain's MA×Y step and one on the finish step: about 2 hooks, a Formulas.txt table and
    a test battle.
- **Risk:** low if we keep the vanilla handlers and change only their inputs (XA/YA) and the final number. The
  handlers set hit, evade, critical, knockback, element, status and reaction flags, which we keep.
  - Rewriting whole handlers (lever a) is higher risk: each one would have to repeat those side effects.
  - So use (a) only for a formula we really want to own (for example a new Speed-weapon formula).
- **Performance: zero per-frame cost.** The hooks run once per resolve, the same as today's weapon hooks.
  - AI trials resolve many times per enemy turn, but each call is a few multiplications in C#.
  - We'd log the timing of one AI turn before and after, as we did for the reaction hooks.

## 5. What it frees up

- **Fine steps.**
  - Damage can be computed in hundredths and rounded once at the end. PA and WP integer steps stop jumping
    ±14–17%.
  - WP can be read in half steps (stored ×2), so item ±10% is real.
- **Headroom below 999.**
  - A per-class damage scale (lever c) lets HP stay mid-sized (Knight Lv99 about 600 instead of 933). That leaves
    room for HP items, Monk HP and boss HP without the cap.
  - Damage numbers shrink to match; the hits-to-kill ratio is what's tuned.
- **Speed weapons** (knives, bows, ninja blades): XA = PA + Speed × k scaled to track PA growth, or a level term. This
  removes the −12 to −15% drift.
- **Brave control.** Brave-based swords can use PA × (Brave + 130) / 200 (±10% over Brave 50..90 instead of ±29%), or
  ignore Brave.
- **Flat gear.** One rule per family: family baseline × item role factor. WP becomes a role value rather than a tier.
- **Magic in the same frame.** MA × Y with a per-tier Y. The tier-1 spell can equal one typical attack, without retuning every
  spell's Y in the tables.

## Revised numbers approach (if custom formulas are used)

- **Keep the growth change:** HP and PA/MA grow alike, which is what keeps hits-to-kill flat. Add a global damage scale
  of about 0.65 so HP can drop by the same factor:
  - human HP base about 65 instead of 100;
  - Knight / Squire / Black Mage at Lv50 about 400 / 300 / 200, and at Lv99 about 610 / 460 / 300;
  - plenty of room under 999.
- **Weapons:** damage = PA × WP × scale, with WP in half steps.
  - Family baselines stay as in the proposed families tab, now with ±10% steps.
  - Speed, Brave, gun and fist terms rewritten as above so every offensive family is within ±5% of the reference at
    every level.
- **Armor HP** scales by the same 0.65: heavy armor 36, helm 16, clothing 23, hat 10, robe 16. Flat in every chapter.
- **Utility families:** 65% of the reference, with their benefit.
- **Spells:** Y per tier. Tier 1 = one typical attack, tier 2 ×1.5, tier 3 ×2.
