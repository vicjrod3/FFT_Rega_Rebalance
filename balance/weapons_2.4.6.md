# Weapons, round 2: axes, flails, guns and knives (2026-12-20)

This follows Regabond's answers to `weapons_2.4.4.md`.

## Axes and flails: what the tables can do

**Procs are a table edit.**
- `ItemWeaponData.Formula = 2` + `OptionsAbilityId` casts an ability on 19% of hits. Regabond already uses it: axes
  cast Ashura (76) and flails cast Rush (147).
- `Formula 1/5/6` + `OptionsAbilityId` → an `ItemOptions` row gives a *status* proc instead.

**The damage roll is not in any table.**
- Formula 2 is defined as "weapon damage + 19% cast", and "weapon damage" means the weapon *type's* rule. For axes and
  flails that rule is random 1..PA × WP, and it's fixed in the game's code.
- I checked every formula a weapon can use (FFTPatcher's list, 0–106) and the other tables (`ItemWeaponData`,
  `ItemOptions`, `AbilityMath`, `AbilityEffectNumberFilter`). None sets a random range. The formulas that roll are
  50 and 55, and they use X/Y values that weapons don't have.
- So 75–100% for axes and 50–100% for flails can't be done in data while keeping the procs.

**Closest data-only choices:**

| Choice | Roll | Proc | Note |
|---|---|---|---|
| Now (formula 2) | 1..PA (e.g. 25–100% at PA 4) | Ashura / Rush 19% | swingy |
| Formula 45 | 100% (PA × WP) | none | WP about 12% lower gives the average of 75–100%; loses the identity |
| Formula 1 + status proc | 1..PA | a status (e.g. Immobilize) | still swingy |

**A hook gives exactly what Regabond asked for.**
- The roll lives in the weapon-damage routine, the same code the gun hook needs (below).
- Once that routine is found, axes at 75–100% and flails at 50–100% are a few lines more, and the procs stay as they
  are.
- **Recommendation:** do it in the same hook project as guns.

**The "spin" idea (Ashura hits all adjacent squares):**
- Ashura's area is a table value: ability 76 has EffectArea 2 now, and 1 would be the four adjacent tiles. It already
  centres on the user (Range 0).
- **But** ability 76 is also the Samurai's Draw Out Ashura, so the Samurai's would shrink too.
- A separate spin would need a free ability slot to copy Ashura into, pointed at only by axes. I haven't confirmed a free
  slot yet. *Regabond's call: shrink Ashura for both, or wait for a free slot.*

## Guns: the level-scaling hook (research only)

**Wanted:** damage = WP × (a + Level / b), ignoring stats.

**How a Reloaded C# hook would get there:**
1. Find the routine that works out formula 3 (WP × WP). The game picks a routine per formula id. The Multiplayer mod
   (MIT-0) shows the method: a signature scan of fft_enhanced.exe, then `IReloadedHooks.CreateHook` on the function
   found.
2. Read the attacker's level from the battle unit (+0x29, documented in the Multiplayer mod) and the weapon power the
   routine already loaded. Write the new damage and skip the original WP × WP.
3. Add axes 75–100% and flails 50–100% in the same routine (point 1 of this file).

**Effort:**
- Finding the routine: the main work, one or two sessions. I'd need a disassembler (for example the `capstone` Python
  package, an install that downloads from PyPI) or a run with Cheat Engine, which is already on this PC.
- Writing and testing the hook: another session.

**Risk:**
- This is the first battle-code change in Regabond. A wrong offset crashes the game, like the Knightslayer crash.
- Signature scans fail safely (the hook just doesn't install) after a game update.
- I'd put it behind a Configure Mod option, default off until tested.

**Prior art:**
- epicbrownie's Beastmaster is installed only as a DLL. There's no source or licence here, so I haven't looked inside.
- The Multiplayer mod's source (MIT-0) is the model for the scan and hook code.

**Proposed numbers:** a = 3, b = 5, with guns Romandan 5, Mythril 6, Stoneshooter 7 (sold from Ch4).

| Level | Mythril Gun 6 × (3 + L/5) | Enemy HP | Hits |
|---|---|---|---|
| 15 | 36 | 155 | 6.0 |
| 25 | 48 | 220 | 6.4 |
| 35 | 60 | 267 | 6.2 |
| 45 | 72 | 310 | 6.0 |
| 60 | 90 | 364 | 5.6 |

(The Romandan Pistol at Lv11–15 does 26–30, about 7 hits.)

## Knives (built in 2.4.6)

**Targets:**
- a Thief, who has Attack Boost, takes 6–7 hits;
- anyone without Attack Boost is 1–2 hits behind the main weapons.

| Set | Thief Lv10–45 | Without Attack Boost | Sword (Knight) |
|---|---|---|---|
| 2.4.5 (Regabond's) | 4.8–6.3 | 6.4–8.4 | 5.6–7.2 |
| Earlier cut proposal | 6.7–8.3 | 8.9–11.1 | |
| **2.4.6 (built)** | **5.4–6.7** | **7.1–8.9** | |

- **2.4.6 changes:** Orichalcum Dirk and Assassin's Dagger 7 → 6, Air Knife 8 → 6, Zwill 8 → 7.
- The early knives stay as Regabond had them: Platinum Dagger at 4 would put a Thief at 7.9 hits at Lv20, so it stays at 5.
- **Dagger:** +1 Speed (equip bonus row 79). Its text no longer says Poison; the Mythril Knife keeps Poison.
