# Hook audit vs fft-tic-reference (2026-12-28)

Regabond asked: "did that research provide any better methods of building what we've already worked on so far?"

I resolved every byte signature in src/RegabondMod (102, at 89 distinct code sites) against Regabond's exe. Then I
looked each site up in skeewirt's fft-tic-reference (CC BY 4.0, same build). 74 signatures land in functions the
reference names; the rest are leaf helpers or mid-function patch sites. No code was changed for this audit.

**Short answer:** most of what we built already hooks the routine the reference names as the one place that job
happens. So the reference mostly confirms the method rather than replacing it. It did turn up:

- **2 real bugs:** hooks that also fire during the AI's trial runs.
- **1 explanation:** the "Leftover crash fixes" row below.
- **A handful of facts:** useful for future work.

## Two bugs the reference exposes (both small fixes)

The AI plans by **playing the battle forward on the live unit table**:

- Battle_AITurnRun runs the real turn engine for up to 255 steps, then puts 70 bytes per unit back (Ai_SaveTrialUnits).
- While it does, the simulation flag 0x186AF80 is 1. Ai_UnitTurnStep sets it at 0x31F23C.
- A trial keeps running until no unit is charging. So when an enemy plans a charged spell, the trial passes other
  units' turn starts.
- BTurn_OnTurnStartStatus runs in those trials. The reference notes this, and also that the trials make the
  random-number draws that follow come out differently.

The game state is restored after a trial; our side effects are not.

| # | Hook | What can go wrong | Fix |
|---|---|---|---|
| B1 | FallenHooks.TurnCheck (fallen gear back to the inventory, on BTurn_OnTurnStartStatus) | If a trial passes a KO'd ally's last countdown turn, its gear goes into the inventory, which no trial restores. That can happen once per trial, so there may be duplicate items. The unique can also be logged as "fell" when in reality the battle ends first and it survives. | Skip when `*0x186AF80 != 0`. We already read that flag (ReactionHooks.AutoPtr). One line. |
| B2 | GeomancerInnate.OnTurnStart (2.30.0 Protect/Shell until next turn) | A trial can "fire" the entry; 3 s later the entry is dropped. The caster's real next turn usually comes later than that, so Protect/Shell would run its normal length instead of ending. | Same flag test. Drop an entry only after a real fire, not on a 3-second timer. |

None of Regabond's logs show a crystal forming since the battle log was turned on, so B1 hasn't been seen yet. B2 would
show up in his next rock/wood test.

## Feature-by-feature

| Feature | Current method | Better method (if any) | Benefit | Risk / effort | Recommend |
|---|---|---|---|---|---|
| Guns (formula 3: WP x (base + level/div)) | Hook Formula_03_WeaponPowerSquared | None. The reference confirms formula 3 has no hit roll and uses inflict row 0, which is why Stoneshooter needs our formula-1 tail. | - | - | Keep |
| Axes / flails / bags PA roll | Hook Formula_WeaponAB (the weapon-category A/B setup) | None: it is the one place A/B come from, with six callers, all physical. | - | - | Keep |
| Rod spell on every hit; Geomancy proc chance | Hook Formula_StatusChance19 | None. The reference adds that the routine already skips its roll in previews (returns false when simulating = 2), so our change can't affect forecasts. | - | - | Keep |
| Brave scaling of hit/proc chance; Talk skills | Hook Formula_ChanceSum and Formula_ChanceRoll | None. ChanceRoll is the one place R+6 becomes the shown % and the roll; it already skips the roll in forecasts, and the shown % comes out right. | - | - | Keep |
| Spell + status on one weapon (Flame Rod pairing) | Patch at the inflict copy in Battle_ResolveAction; run Formula_StatusTailKeepHit with a second record | None. The reference names StatusTailKeepHit as the official "status rides on a hit without turning it into a miss" step, the one we chose. | - | - | Keep |
| Item evasion (armor/helm) | Hook both evade gathers (Formula_LoadEvadeBytes, Formula_MagicEvadeGate) plus Unit_LoadEquipmentAndEvade for the menus | One hook can't do both. The reference shows the formulas read the item records directly, not the unit's stored evade bytes, so both hooks are needed. | Confirms the design | - | Keep |
| Reactions: every reaction rolls, low-Brave defensive, First Strike | Hooks on the Reaction_Roll* helpers, Reaction_PickOnHit, BattleAct_BeginAction, Battle_PreviewUnitAction | None. The reference confirms our "in a reaction" flag is the game's own g_BattleStateGate (0x186AF9C) and our "auto" flag is g_BattleSimulating (0x186AF80). | Confirms | - | Keep |
| Leftover crash fixes (r11 save, pointer checks) | RegSave stub on roll leaves; check that the defender/slot pointers point into the unit table | The reference explains both crashes. The compiler keeps pointers in r11 across leaf calls (it notes this for Unit_LoadEquipmentAndEvade). AI trials run with the target pointers aimed at trial copies. | We now know why; no change | - | Keep (add the sim-flag test where a hook writes outside the unit table: B1/B2) |
| After-move stacking (Lifefont etc.) | Hook Unit_ApplyAfterMoveBonus and fill the other result fields | None. The reference matches our reading field by field, including both JP-doubling sources (JP Boost, +0x1F8 bit 0x800), which we already handle. | - | - | Keep |
| Hybrid potions | Wrap Formula_72/73 | None. The reference confirms the low-byte item round trip. | - | - | Keep |
| Auto-Potion pick | Replace the 3-entry loop in BattleAction_ReleaseCharged | None. | - | - | Keep |
| Crystal timer 3 -> 4 | Patch the immediate of the game's `mov [rcx+7],3` (the KO countdown setter, 0x278CF3) | None. The reference documents the counter (+7; 0xFF for protected units) and that its countdown happens in BTurn_OnTurnStartStatus. | - | - | Keep |
| Fallen gear -> inventory | AddItem when a party member's crystal/chest is queued at turn start | Same hook plus the sim-flag gate (B1). Alternative: do it once at battle end in AfterBattle_StoreUnits, which already returns a "gone" unit's gear unless +0x62 bit 0 is set. That could be simpler, but it needs a live check of which units it skips. | Safe against AI trials | Gate: 1 line. Battle-end move: medium plus a test. | Rework: add the gate now; leave the move for later |
| Crystal JP (known abilities -> JP) | Hooks on Unit_RollAbilityLearning and the pickup sub_1402722D8 | None. The reference confirms the pickup only ORs learned bits (no JP, no level), so ours is the only JP source. | - | - | Keep |
| Broken/stolen gear tracking | Battle end (AfterBattle_StoreUnits) plus the Steal formula (result +0x12 = 0x10), skipped when simulating | None. It matches the reference exactly. | - | - | Keep |
| Shop Repair rows | Append marked ids after Shop_BuildItemList; price/new flag in ShopEntry_Fill; buy in the shop command handler | None. The reference confirms the game's own list carries a flag bit in the id word (0x4000 = can't equip) and readers mask with 0x3FF, so our 0x1000/0x2000 markers copy that pattern. The "new" flag we set is entry +33, the game's own. | Confirms | - | Keep |
| Guild recruit scaling / careers / uniques | Hook Guild_MakeCandidates, then rebuild the menu unit | Possibly cleaner: the reference names PartyUnit_BuildFromRecord, which the game calls per candidate to build the list's display record. Our rebuild uses a routine the reference doesn't name (0x28B7D0). | One documented routine instead of an unnamed one | Low, but it touches a working feature | Keep (switch only if the list display ever breaks) |
| Guild refusal message / fee / grid text | Hooks on Guild_ScreenAction states, the errand confirm dialog, the fee routine, plus UI text writes | None found. The reference documents the gate byte (list made once per visit) and hire state 0x18, which match our handling. | - | - | Keep |
| JP pool (GJP) | Hooks on Unit_AwardJobJp, Unit_SpendJp, Ability_GetJpCost, the two list builders | None. Note for the future: Unit_AwardJobJp refuses Bard JP to women and Dancer JP to men by job index (17/18). If Performer is ever merged onto one job id, that test (and two in Unit_RollAbilityLearning) must go too. | Future note | - | Keep |
| Axe cleave | Hook BattleAction_GetRangeInfo and the targeting area; run BattleRange_MarkArea with Tri-Attack | None. The reference says every area the game uses is built by BattleRange_MarkArea, and that GetRangeInfo is also what the AI trial runs, so the AI sees the cleave too. | Confirms | - | Keep |
| Nature's Wrath re-queue (on-hit Geomancy) | Queue reaction 437 and steer the counter-target index | None. The reference notes BattleAction_ReleaseCharged can drop a queued reaction silently when building it fails (the target out of reach). That fits any "a cast didn't come" report. | Explains a possible miss | - | Keep |
| Geomancy direct-cast bonus | 2.30.0: write into g_CasterResultBlock (Battle_ApplyCasterResult) | Already the reference's method. The old follow-up/Potion fallback and the test switches (TestHalf, TestUnlearned, GenderDump) can now be deleted. | Less code, less to break | Low | Rework (cleanup), plus B2 |
| Charm gender lock | Patch the `jne` in Formula_41 | None. The reference confirms the XOR of the sex bytes at the same spot. | - | - | Keep |
| UI text (GJP line, Guild fee, area box) | Walk the GUI registry by hand; set text with GUITextNode_SetString; copy nodes | The reference names the game's own lookups: GUICore_FindWidgetByKey, GUIWidget_FindComponentByName, GUINode_FindPartByName, GUITextBoard_FindTextNode. It also confirms SetString with unchanged text costs no re-layout, so our repeated writes are cheap. | Sturdier node finding; less of our own tree code | Medium: UiTextProbe is 1,863 lines and works today | Keep for now; use the official lookups in any new UI work |
| Item text / descriptions | nxd/text files (no hooks; UITable_GetRow 0x3DBD60 stays off-limits) | None: the rule stays. The reference only describes that routine; we don't hook it. | - | - | Keep |
| HP cap test (off) | Three cap sites plus damage clamp | The reference lists sub_14030A11C as the one 999 clamp after every formula. It is already the site we patch for damage. | - | - | Keep (test-only) |
| Perf / per-frame tick | One frame hook with heartbeat and caching | None. | - | - | Keep |

## Smaller facts worth keeping
- Battle randomness: battle rolls and the AI share one generator, and other code draws from it at moments that depend
  on frame timing, so a battle never replays exactly. Our "no extra random draws" rule still helps keep the
  FFT Multiplayer copies alike; keep it.
- Armor and helms can't hold evasion in the data: Unit_LoadEquipmentAndEvade reads evasion only from the accessory,
  shield and weapon records. That confirms ItemEvasion.txt was the right route.
- Women-only gear: see community_findings.md (no sex test in the equip code).

## Recommended next steps
1. B1 + B2: test the simulation flag in the two turn-start hooks; drop the 3-second timer. A patch release; Regabond's
   rock/wood Geomancy test then checks B2.
2. Cleanup: remove the Geomancy follow-up fallback and the test switches.
3. Later or optional: move fallen-gear return to battle end; use the official GUI lookups in new UI code.
