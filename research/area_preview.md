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

## Step 1b (2.20.0, 2026-12-24): what the code shows, and the probe

**What the game code shows (static, read-only):**
- Each unit has its own result record at unit +0x1BE. The routine that runs an action (0x281CE8) and the one-target
  forecast 0x283C00 clear it (0x30A410) and fill it through the pointer at 0x186AF70.
  - 0x283C00(attacker, target, action record) copies the action into the attacker, computes the action's area
    (0x281C24), checks that the target's tile is marked, then runs the damage gathering (0x3099B0) for that target
    with the "auto" flag 0x186AF80 = 2 (no random rolls). That's exactly a single-target forecast.
  - It has no direct caller in the exe (only its .pdata entry), so it's reached through a pointer built at runtime
    or from the AI. Its existence still means "forecast this action on unit X" is one call.
- The player's cursor forecast path isn't identified yet. The writers of the auto flag are 0x283C00 (2), the AI
  turn routine 0x31F130 (1), and two reaction routines (0x30D1CC, 0x30FE60: 2).
- The targeting area routine 0x27FFE8 marks tiles (+5 bit 0x80); AxeCleave already hooks it, and every action's
  targeting passes there, so it's the natural place to notice "the player is aiming at an area".
- Our earlier HUD layout log (hudwatch) never saw the battle HUD: the only "hud layout" lines (2026-12-23 02:24)
  are the party roster UI. The battle HUD is skipped by the normal UI dumps (over 1,000 widgets).

**The probe (Tests\areapreview.txt, with Logs\enable.txt):**
- From the area hook, when the aimed action or tile changes: the units on marked tiles, their HP and their record
  bytes (unit +0x1B8..+0x1EF); then, at the next change, the same records again (the forecast is written after the
  area).
- The first two areas with 2+ units ask for one UI dump that includes the battle HUD's number pieces.
- Off: one bool test per area call. On: a 20-byte compare per call, work only on change, at most 80 lines.

**What the log answers:**
1. Does the game already fill a forecast for every unit in the area, or only the one under the cursor? If every
   unit's record holds numbers, the data is there and only the display is new. If only the cursor unit's, the build
   calls the one-target forecast (0x283C00's logic) per unit in the area with the auto flag set.
2. Which HUD pieces hold the forecast's hit % and damage, so a build can feed the same box (copy of the game's own
   pieces, never a new widget).

**Plan after the log:** show the forecast of the unit under the cursor as today, plus a short "area: N foes, total
X damage" line in the same box, or let the cursor-unit box cycle through the units in the area. Regabond picks once
the data is known.

## Step 1c (2026-12-24, static): the AI already forecasts every unit in an area
- The AI's action scorer 0x38ABA4 runs the action routine 0x281CE8 (after 0x28198C sets the unit's action), which
  marks the area and fills **every** affected unit's result record. It then walks the returned unit list (stack
  buffer +0x32, 0xFF-terminated) and adds each unit's unit +0x1EA (result +0x2C, the hit chance; 0x283C00 clears
  the same word) into its score (0x1872358). The AI turn routine 0x31F130 sets the "auto" flag 0x186AF80 = 1 around
  this (no random rolls), then 0 for the real action.
- So the game has a ready "forecast this action on everyone in its area" path: flag 1, 0x28198C + 0x281CE8 for the
  acting unit, read each listed unit's record, flag back. That's the game's own numbers for an area preview (no
  formulas of ours), which is what Regabond asked for (reuse the game's forecast).
- Still unknown: whether the player's cursor box uses the same path (then every unit's record is already filled
  while aiming, and only the display is new), and which HUD pieces show hit % and damage. The 2.20.0 probe answers
  both on the next run.
- Build plan after the run:
  1. If the records are filled while aiming: read them on the aim-change event (the area hook), nothing to compute.
  2. If not: on aim change, run the AI's path once for the aimed action (flag 1, then restore), on the game's thread
     inside the area hook, never per frame.
  3. Display: feed the existing forecast box with the unit under the cursor (vanilla) and add one line "Area: N
     targets, ~X total damage, lowest hit Y%" in the same box's text piece (copy of the game's piece, like the GJP
     line), or let L/R cycle through the units in the area if the box can be refilled. Regabond picks.
