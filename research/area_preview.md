# Area-damage preview (Regabond, 2026-12-22 12:54 AM)

**Request:** for Iaido and other area abilities that don't directly target an enemy, show a number in the expected
hit/damage box:
- the caster's own calculated damage, with no target taken into account;
- the status chances;
- no hit %.

## What we know
- The box is filled by the game's forecast for the unit under the cursor. The forecast runs the same gathering code
  as a real hit, with the "preview" flag 0x186AF80 set, which skips the random rolls; see multiple_reactions.md.
  The shown hit chance is in the result record (+0x2C). Iaido and other self-centred abilities target the caster's
  own tile, so there's no forecast and the box stays empty.
- The box lives in the battle HUD UI (~1,400 widgets). Our UI dumps have always skipped it, so its layout isn't in
  any log yet.

## Step 1 (2.9.10): read-only layout log
- UiTextProbe.HudWatch watches the big UIs (battle HUD and menus). Whenever the set of shown widgets changes, it logs
  the change ("hud layout #n: +added / -gone") and the text of the newly shown widgets.
- It only reads, at most 200 changes per session. Any error switches it off alone; the GJP lines carry on.
- **Regabond's part (with the reaction tests):**
  1. Target an enemy with a normal attack, so the box shows.
  2. Open Iaido (or another self-centred ability) and move the cursor over its area.
  3. Back out.

  The log then shows the box's widgets and whether it hides for self-target.

## Step 2 (after the log): the number
- **Damage:** the ability's formula with the caster's stats (PA/MA/WP/Brave/Faith as the formula uses them) and the
  target's terms set neutral (×1: no defence, element, zodiac or Faith). Two ways, to be chosen once the log is in:
  - (a) Call the game's forecast against a neutral stand-in unit: a scratch copy of the caster with defensive bits
    cleared and Faith 100 for magick. This is closest to the real numbers, but it's the riskiest part, because the
    forecast expects a real target.
  - (b) Compute it ourselves from the formula tables we already use (WeaponHooks / damage notes) for the formulas
    Iaido and the area spells use. Safer; covers the common formulas.
- **Status:** the ability's status chance from its data, after our target-free rules; otherwise the base %.
- **Display:** the same safe method as GJP. Copy the box's own text pieces, write on the quiet frame tick, never
  inside builds, and switch off on error. If the game hides the whole box for self-target, show copies of its pieces
  anyway, or fall back to the help line.

**Effort:** step 2 is one to two builds after the log. **Risk:** low for (b) with copied pieces; medium for (a).
