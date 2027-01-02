# Invisible enemies against the player (research, 2026-12-31; nothing built)

Regabond's question: can an invisible ENEMY be
- **(a)** truly invisible to the player (the sprite hidden, though still in the turn order), or
- **(b)** not directly targetable by the player while invisible (area effects still hit)?

Sources: skeewirt/fft-tic-reference (CC BY 4.0) and the exe, read-only.

## How Invisible works today (status 19, unit +0x63 bit 0x10)
- **AI:** Ai_LeavesUnitOut drops units of the other side with Invisible from the AI's targeting. That's the stealth
  you see when you vanish.
- **Player:** nothing stops you. The unit is drawn see-through: BattleUnit_SetStatusVisual (0x1FB064) sets the
  status's mask on the scene object's sprite-change word (+0x160), and SceneUnit_ApplyStatusVisuals draws it
  semi-transparent. Targeting is tile-based and doesn't look at Invisible.
- **The invisible attacker:** Formula_PhysicalEvadeGate zeroes the target's evasion when the attacker has +0x63 &
  0x10, so its physical hits can't be evaded (confirmed in code). The magic gate doesn't test it.
- **How it ends:** the user's own action removes it (BattleAct_BuildResult, the caster block). The turn-end check
  BTurn_QueueInvisibilityEnd and KO also clear it.

## Route (a): hide the sprite
- **Hook:** BattleUnit_SetStatusVisual (0x1FB064). When status 19 turns on for a unit that isn't player-controlled
  (+5 bit 3 clear), also set the scene object's hide state; clear it when the status turns off. This runs only on a
  status change, so there's no per-frame cost.
- **Still to find:** the scene object's "don't draw" bit. Something hides parked units, and the event "hide unit"
  opcodes set something too. That has to be read before building.
- **Edge cases:**
  - Its shadow, HP or status icons, and the turn-order portrait (the turn order can stay).
  - Hovering the tile may still show the unit's info panel.
  - Its own action ends Invisible, so it reappears exactly when it strikes. That's good for Valmafra's opener.
  - Vanish Mantle and our Thief/Ninja starting Invisible would hide enemy Thieves and Ninjas too, which is a big
    change for random battles. One option: limit it to named units.
- **Risk:** medium. It's rendering state on the scene object, and a wrong bit could leave a unit hidden after the
  status ends. It doesn't touch the text routine or the AI.

## Route (b): you can't aim at it while it's invisible
- **Hook:** the range ring that marks the tiles an action may be aimed at (BattleRange_MarkRing, the outer boundary
  of BattleRange_ApplyShape). When the acting unit is player-controlled and the action is single-target (effect area
  0), clear the in-range mark of every tile holding an invisible unit of the other side. That runs once per range
  build (when you open an ability's targeting), not per frame. Check that TileOverlay_Update doesn't rebuild it
  every frame; if it does, cache by action.
- **Area effects:** abilities with an area keep their full range, so you can still centre Fira on her tile or next
  to her and she's hit. Only "click her directly" (attacks, single-target spells, Steal) is refused.
- **Edge cases:**
  - Only player-controlled actors are filtered, so the AI and your own invisible units are unaffected.
  - A guest (AI-controlled ally) can still target her. That's fine, since the AI already leaves her out.
  - Reactions (Counter and the like) aren't aimed through the range ring, so she can still be countered when she
    strikes. That fits "you can hit back once she shows herself".
  - Weapon reach with no ability (Attack) uses sub_140280170, the one-tile strike, so it needs the same filter.
  - Item throws (kinds 1, 2, 8, 10) go the same way and need it too.
  - Valmafra's opener: you can't click her until she acts, which ends Invisible.
- **Risk:** low to medium. Tile-mask edits are the same kind of thing the Arithmeticks marker does. Nothing is drawn
  differently, so no rendering state can stick.

## Recommendation
**Route (b) first.** It's a real gameplay effect ("you can't single out what you can't see"), keeps area spells as
the answer, has no rendering risk and costs nothing per frame. It gives Thieves, Ninjas and Valmafra a true opener.

Route (a) can follow, after the scene object's hide bit is found. Consider limiting it to named units so random
Thieves and Ninjas stay visible.

## Built 2026-12-31: route (b) (Regabond: "Both, (b) first"; InvisibleAim.cs, untested)
- **Hook:** the single epilogue of BattleRange_MarkRing (0x27FF3C). Its markers set tile record byte 5 bit 0x40
  (0x27F974, 0x27F5B4, 0x27F270).
- **What it does:** for a player-controlled actor and a single-target action, it clears that bit on tiles holding an
  invisible unit of another team:
  - single-target means an ability whose action record byte +1 (effect area) is 0;
  - items, throws and weapon strikes always count as single-target.
- **Switch:** Tests\noinvisaim.txt. With Logs\enable.txt, the battle log shows "invisible enemies: N tile(s) left
  out…".
- **To confirm in game:** that record byte +1 is the effect area. If area spells also refuse her tile, it isn't.

## Route (a): the hide bit (static read, 2026-12-31)
- **There's no "hidden" look in the game.** Invisible is status 19; BattleUnit_SetStatusVisual gets argument 20 and
  sets mask 0x10 (table 0x6735D0[20]) on the scene object's +0x160.
- **What that does:** SceneUnit_ApplyStatusVisuals (0x1FAFA5) turns it into draw flags +0x18 |= 1, &= ~0x60, the
  semi-transparent draw. No other code tests that bit.
- **SceneUnit_Draw (0x26D200)** draws nothing when:
  - the depth +0x138 is outside 1..383 (unsafe: result labels then never finish and the battle stalls, per TIC), or
  - **the body word +0x1F8 is 0.**
- **The deployment screen itself** saves and restores that word to take units off the picture (Deployment_Start and
  its restore), so zeroing it is the game's own hide.

## Route (a) removed 2027-01-02 (Regabond's call)
Regabond (2027-01-02): "lets scrap trying to make invisible units actually invisible. Just giving hidden enemies a
benefit that works against players too will be enough." The benefit is route (b) plus the game's own unevadable
physical hits from an invisible attacker.
The sprite hide (InvisibleHide.cs, Tests\invishide.txt, commit ee06dee) was taken out before it was tested. The
targeting rule stays: the player's single-target actions can't pick an invisible enemy, areas still hit it, and the AI
already ignores invisible foes. The notes below are kept as research.

### What was built 2026-12-31 (removed)
- **Hook:** the entry of BattleUnit_SetStatusVisual (0x1FB064). It runs only when a status look changes.
- **Hiding:** when Invisible turns on for a unit that is neither player-controlled nor on team 0, the body word is
  saved and zeroed. When it turns off (its own action, end of the effect, KO), the saved value is put back. The saved
  list is cleared at each battle load.
- **Probe:** with Logs\enable.txt, each change logs "hidden invisible enemies: unit N: hidden / shown again /
  Invisible again, body word X".
- **Unknowns for the test:**
  - Does the motion code write the word back, so the unit reappears by itself?
  - Is a starting Invisible's look applied after the scene object exists? If not, a unit that starts hidden is drawn
    see-through, not hidden.
  - Do the shadow, the status icons and the HP tag still show?
