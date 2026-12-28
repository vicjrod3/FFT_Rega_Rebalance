# Community findings vs our open problems (2026-12-28)

Main source: **skeewirt/fft-tic-reference** (GitHub, CC BY 4.0; analysis notes only, written for tools and AI readers),
cloned to E:\Dev\FFT\_reference\fft-tic-reference. Its build hash (sha256 937233f7…b5d5, 12,158,720 bytes) is exactly
Regabond's FFT_enhanced.exe, so its addresses apply as written. Credited in README.md.
Also searched: Nenkai's modding docs (setup only), Nexus, FFHacktics forum posts. Skipped anything with a no-AI notice
(Nenkai's modloader source).

| # | Open problem | What the reference says | Status |
|---|---|---|---|
| 1 | Women-only gear | Item_CanUnitEquip (0x2886D0) is purely "job mask bit of the item's category" plus five special ids for jobs 161/164. No sex test anywhere in the equip path (UnitWork_ApplyJobRow copies job row +9..+13 to unit +0x52; Unit_ApplyEquipAbilities ORs in the Equip-X supports; the lists, shops and Optimize all use that mask). In the live game every generic job's mask already has Hair Adornment (22) and Perfume (31); Bags (17) are only on Bard/Dancer rows. FFHacktics: in PSX the lock was a sex-keyed "extra equipment" table giving women Ribbons/Bags/Perfume; IC has no such step. | **Likely nothing to remove.** Needs one look: can a man equip a Ribbon/Perfume in the party menu? If yes, the only "lock" left is Bags = Bard/Dancer job data (a JobData edit, not code). |
| 2 | Exact "until next turn" | Status countdowns (+0x66..) drop by 1 per clock tick (Battle_TurnEngine phase 4). BTurn_OnTurnStartStatus (0x30F9A0) runs at each unit's turn start and ends Evading by setting the pending-remove set (unit +0x1BE+0x22); returning 2 lets the turn start with it applied. | **Built (2.30.0):** bonus Protect/Shell are queued for removal at the caster's next turn start, same as vanilla Defend. Not yet seen in game (needs a rock/wood tile). |
| 3 | Heal numbers for our direct heals | g_CasterResultBlock (0x186AFC0) is applied to the acting unit at the end of every action (BattleAct_EndStep → Battle_ApplyCasterResult 0x30C1C4), then the caster's result labels and status visuals show. ActionResult layout: hit +0, HP heal +8, MP heal +0xC, CT delta +0x15 (bit 7 = up), status add +0x1D, remove +0x22, kind bits +0x27. | **Built and tested (2.30.0):** the bonus writes into that block; Tanglevine at half HP showed a green 48 on Agrias, HP 141 → 189, no "no effect" message, no follow-up action. |
| 4 | Follow-up/reaction path | Battle_ResolveReaction 0x283C00, Reaction_PickOnHit 0x30BBA8 (our dispatch hook), the after-damage chain at the tail of Battle_ApplyActionResult. Formula 72 (Potion) rebuilds its item from 0x7B077E as low byte + 0x10, so our 2.29.6 byte was already right: the "no effect" came from elsewhere in the follow-up. | The bonus no longer uses the follow-up (item 3). The on-hit Nature's Wrath cast still does, unchanged. |
| 5 | Returning specials' Guild portrait | PortraitCode_FillCell 0x2E16A8 (code → atlas cell and colour), PartyMenuFaceChain flow, NamedCharactersKeepTheirOwnLookWhateverTheirJob. | Reading list for #10 (parked until Regabond resumes it). |
| 6 | Weather | Scene variable 35 = weather level 0..4; WorldWeather_Update 0x304330 changes it as the calendar advances (WeatherBySeason table); EventCmd_Weather 0x24C068 draws it; Battle_MoveRange_WeatherCost 0x27AD6C gives weather-dependent move costs. | Makes the weather proposal doable: read scene var 35 in battle for weather effects; no new state needed. |
| 7 | Other simplifications | Battle_ApplyActionResult 0x30A488 is the one place HP/MP move (useful for HP-cap and potions); g_BattleContextGate 0x186AF80 is non-zero during previews/AI look-ahead (a clean "is this real?" test for our hooks); ItemRecord byte +5 is the equip category (Item_FindCategoryIndex for item kinds). | Notes for later; no change built. |

## Built from this (2.30.0)
- Geomancy direct-cast bonus rides the caster's own result: heals, MP, CT, cures and buffs land at the end of the cast
  with the game's numbers, tint and icons. The old follow-up path stays only as a fallback if the code isn't found.
- Bonus Protect/Shell end when the caster's next turn starts (vanilla Evading mechanism); a Protect/Shell the unit
  already had isn't shortened.
