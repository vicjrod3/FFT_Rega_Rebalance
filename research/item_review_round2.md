# Item review, round 2: details for Regabond (2026-12-21)

Items 6, 8 and 11 from research/item_review.md. Nothing here is built yet.

## 6. Spell-casting martial weapons

These weapons cast a spell on 19% of hits, using the **wielder's MA**. Their natural users have little MA, so the
procs are weak.

| Item (Lv) | Now | Natural users | Proc today (Lv25 Knight MA 3 / Archer MA 3) |
|---|---|---|---|
| Coral Sword (15) | WP 6, Lightning, casts Thunder | Knight, Squire, Geomancer | small |
| Icebrand (34) | WP 9, Ice, casts Blizzard, Boosts Ice | same | small |
| Ice Bow (11) | WP 5, Ice, casts Blizzard | Archer | small |
| Lightning Bow (15) | WP 5, Lightning, casts Thunder | Archer | small |
| Holy Lance (50) | WP 9, Holy, casts Holy | Dragoon | medium (Holy is a big spell, low MA) |

**Options:**
- **A. Element only:** drop the proc, keep the element and the normal PA damage. Tables only.
  - Simple, and works with Boost-element gear and Oil-style combos.
  - Downside: these become plain weapons with an element.
- **B. Spellblade:** drop the proc and use (PA + MA) / 2 × WP, the rule books, instruments and cloths already use.
  - Done in our damage hook by item id. **Feasible:** the same hook that narrows the axe roll knows the weapon id.
  - The damage keeps the weapon's element.
  - These become the hybrid weapons: best for Geomancers, Dark Knights, and mages with Equip Swords.
- **C. Keep the cast** (as now): rewards cross-class mages; weak on the natural users.

**Numbers for B** (WP raised so a hybrid matches a plain sword of the same tier):

| Weapon (WP now → B) | Knight (PA 5–6, MA 2–3) | Geomancer (PA 5–6, MA 4–5) | Black Mage with Equip Swords (PA 4, MA 5) | Plain sword, same tier |
|---|---|---|---|---|
| Coral Sword 6 → 8 (Lv15) | 24 (was 30) | 32 | 32 (was 24) | Ancient Sword WP 7: ~35 |
| Icebrand 9 → 12 (Lv34) | ~48 (was ~63) | ~66 | ~60 (was ~40) | Platinum Sword WP 8: ~56 |

- Knights lose about a fifth with them, and hybrids gain about a third.
- With "Boosts Ice" on Icebrand and a Black Robe, a hybrid gets a real spellblade build.
- **Bows:** Archers already use (PA + Speed) / 2. Switching to (PA + MA) / 2 only hurts them, so for bows I'd use A.
- **Holy Lance:** it's a legendary item, and Jump doesn't use this formula. A keeps its Holy identity without a weak
  cast; B would make it a White Mage/Dragoon hybrid spear.

**My pick:**
- B for Coral Sword and Icebrand: the "MA-based martial weapons" you described.
- A for the two bows.
- A for Holy Lance, plus Boosts Holy so it pairs with the Golden Armor.

## 8. Dead or confusing items

| Item | Vanilla | Now | Options | My pick |
|---|---|---|---|---|
| **Cursed Ring** (222) | PA/MA/Speed +1, Undead, immune Traitor | Undead, immune Traitor (no upside) | a) vanilla's +1/+1/+1 back; b) PA +2, MA +2, Undead (bigger risk/reward); c) Undead + Absorbs Dark + Regen (an undead-build ring) | **a**: the classic trade (healing hurts, Phoenix Down kills) |
| **Platinum Sword** (27) | WP 12 | Lv28, 11000g, WP 8; the earlier, cheaper Diamond Sword has WP 9 | a) WP 10 (just better); b) WP 9 + magic evasion +10% (new lever; fits Platinum Armor's Shell); c) swap levels/prices with Diamond Sword | **b**: a sword for the Knight who fears mages |
| **Protect Ring** (220) | immune Doom/Sleep (no Protect even in vanilla) | immune Sleep/Doom, physical evasion 15 | a) innate Protect + immune Sleep; b) rename it in text (e.g. "Warding Ring") and keep it; c) leave | **a**, together with the Jade Armlet row below |
| **Jade Armlet** (225) | immune Stop/Stone | innate Protect, immune Stone/Stop, physical evasion 10 | a) back to immunities + evasion 10 (Protect moves to the ring); b) keep Protect, give the ring something else | **a** |
| **Ninja Blade** (11) | WP 8 | WP 6 | keep plain (baseline) | keep |
| **Kunai** (12) | WP 9 | WP 6, Ev 10 | a) Immobilize on hit; b) Blind on hit; c) Ev 15 | **a**: pins a target for the Ninja's second hit |
| **Kodachi** (15) | WP 10 | WP 7, Ev 5 | a) Ev 20 (parries with Parry/Knight innate); b) Slow on hit; c) magic evasion +5% (hook) | **a** |
| **Ninja Longblade** (22) | WP 12 | WP 8, Ev 10 | a) Dark element + Blind on hit; b) Poison on hit; c) Boosts Dark | **a** |
| **Sasuke's Blade** (50) | WP 14 | WP 9, Ev 15 | a) starts battle with Haste; b) innate Regen; c) Ev 25 | **a**: a legendary reward that changes turn order once |
| **Iga Blade / Koga Blade** | — | Move +1 / Undead on hit | keep | keep |

**Other identity ideas from the review** (small; build any you like):
- Hunting Crossbow: Slow instead of a second Oil.
- Flail of Flame: Oil on hit, so its own next Fire hit doubles.
- Kiyomori: starts battle with Protect. Masamune: innate Regen.
- Partisan and Obelisk: Immobilize on hit.
- Mythril Spear: immune to Silence, like the Mythril Shield.
- Close Helmet: immune to Blind. Carabineer Mail: immune to Immobilize. Adamant Vest: immune to Poison.
- Cashmere: Charm on hit.

## 11. Stoneshooter

**Now:** Lv50 gun, WP 7, Earth. The wielder **starts battle petrified** (vanilla does the same).

**Options:**
- **a) Keep the curse as a puzzle:**
  - It's only usable with Stone immunity: Crystal Helm, Jade Armlet, Barrette, Ribbon.
  - If immunity blocks a starting status (to test in game), the gun becomes a reward for building around it.
  - Raise WP to about 9 so the reward is worth it.
- **b) Turn it outward:** no self-harm, Stone on 19% of hits (a petrify sniper). Strong at range 6.
- **c) Lighter self-harm:** starts battle with Immobilize or Slow ("too heavy to carry"), and Stone on hit.

**My pick:** **a** if the immunity test works (keeps your weird self-harm and adds a combo), otherwise **c**.

**Test:** equip it with a Crystal Helm and start a battle. Does the unit start petrified or not?
