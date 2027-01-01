# Results of the 2.31.0 run (2026-12-28, played by Claude; two random battles at Lenalian Plateau, nothing saved)

# Results of test 5 (2026-12-30, played by Claude; two Mandalia Plain battles, left through the menu, nothing saved)
Switches: Tests\freejp.txt (new: Guardian, Stand Fast, Inner Calm, Kotetsu, Murasame cost 1 JP), testbattle.txt and the test 4 switches.
- PASS Inner Calm: Zell Brave 93 -> 100 (cap), Faith 9 -> 0 (floor), shown on his panel.
- PASS Stand Fast: "Stand Fast: unit 16 braced"; Ramza 98 -> 100 and the adjacent Zell 93 -> 100; Ramza back to 90 on his next turn.
- PASS Draw Out: Kotetsu "XA 8 x YA 5, damage 40", "core: formula 32: damage 40 -> 28".
- CRASH, fixed: Rend Helm aimed at Alicia (Guardian) crashed at 0x307F92. The Safeguard test is a leaf and its caller at
  0x307F8D keeps r10 across the call; the managed hook clobbered r10. A custom Reloaded convention saving r10/r11 still
  closed the game; the fix that held is a native stub (push r10/r11, call the handler, pop) in front of the handler.
- PASS Guardian (preview): Rend Helm on Alicia (Guardian, Crystal Helm) 0%; on Jeanne next to her 0% (that one was also
  caught by Shirahadori); on Zell (not next to her, Lambent Hat) 46%. No "Guardian:" log line: the game settles the hit at
  the preview, which the log skips (simulation), so the real resolve never asked again.
- Lost on restarts: a Formation change only lasts until the game closes (no saving), so I redid them each launch.
  "Continue" resumes a battle in progress, which saved the second setup.
- Not reached: a knight-sword hit by a player unit, the Encore Step green number.

# Results of test 4 (2026-12-30, played by Claude; one Lenalian Plateau battle, left through the menu, nothing saved)
Build eded452 (Defend, Guardian, teststock), switches encoreapply.txt + teststock.txt + hurtallies.txt + bravestacks.txt.
- PASS D1: a Monk (Zell), a Performer, a Knight (Ramza) and a Black Mage all list Evasive Stance under Abilities; the command's help shows the new 479 text.
- PASS E2: Jeanne's knife on Swift in the stance: "core: formula 1: damage 32 -> 22", "defend: ... damage 22 -> 17"; the forecast showed 17.
- PASS Holy Sword landed: Judgment Blade on the Dragon, "core: formula 45: damage 35 -> 22". MP 5.
- PASS Encore Step apply: "Encore Step: unit 20 +6 HP ... record applied by the game's routine (HP 93 -> 99)". No green number seen in the screenshot taken ~3 s after the move.
- PASS Faith fix: Zell's missed attack ended with the empty self-apply and no "cast a spell (Devotion)" line.
- Guardian: listed in the Squire's support list with its text and icon, but cost 1274 JP: the cost is JpCost1 + 256 x JpCost2 and row 483 had JpCost2 = 4. Fixed (tools/guardian.py writes both; now 250). Not tested in battle (no unit had the Squire JP; no break or steal seen).
- FAIL teststock: Defender wasn't in Gariland's list. The modloader counted no change for its shop list or ShopAvailability (same as vanilla), so something else hides it (likely an item flag). Not chased further.
- Not reached: knight-sword hit, Stand Fast (Ramza hasn't learned it), Inner Calm, Draw Out.

## 2026-12-31 gear build checks (untested builds e04f18f .. this one)
1. Victory screen (ExtraSpoils): win any battle after an enemy steals a party item. The item should be listed under
   Spoils of War and be in the inventory once, not twice. Log lines: "extra spoils: added ..." and "stolen 0x.. ->
   recovered on the victory list". If the log says "given directly", note the reason it gives.
2. Genji set: beat Elmdor at Limberry Castle Keep. Steal should fail on him (Safeguard), and all four pieces should be on the
   victory list and in the inventory once ("Genji set: ... all four pieces were on the victory list").
3. Weapons whose edits were lost at start before 475f202: knight swords two-handed (no shield), MA weapons not dual-wieldable,
   Gastrophetes range 5, Orochi Water + Poison.
5. WotL items on the victory list: read the "extra spoils probe" line after any win (research/wotl_inventory.md).
   If it says "allowed", a stolen WotL item should be listed and in the inventory once afterwards.
4. Sagittarius pierce ("sagittarius pierce" lines), Materia Blade max MP +30 on the status screen, Genji Gloves -> second
   weapon offered in the equip menu, Genji Armor Regen at battle start.

## NEXT: short manual run for Regabond (written 2026-12-30; reaches what runs 1-3 couldn't)
Setup before the game starts (all removable):
1. Make `Logs\enable.txt` exist (battle log) and add `Tests\encoreapply.txt` (Encore Step number). Keep `Tests\hurtallies.txt` (allies start hurt, so heals show).
2. Formation (normal play):
   - Ramza: Knight. Check that Arts of War lists **Stand Fast**; if not, learn it (cheap). Equip a **knight sword** if any Outfitter sells one (Defender / Save the Queen class). If none is sold, tell me and I'll add a removable `Tests\teststock.txt` that stocks one at the Outfitter.
   - Agrias: Holy Knight (already set) with her Diamond Sword.
   - Zell: Monk (already set). Learn **Inner Calm** once he has the JP.
   - Swift: Black Mage with White Magicks as her secondary (already set).
   - Someone with Samurai JP (Agrias has Samurai Lv3, 417 JP): learn **Kotetsu** (and Murasame if affordable) and set Iaido as the secondary. Draw Out needs a katana in the inventory.
   - Jeanne: Performer with Encore Step as her movement ability.
3. Battle: any random battle (Lenalian Plateau works). Play by hand.

In battle, once each (wait for each to resolve):
- **Agrias:** walk next to an enemy, then Holy Sword > Judgment Blade on it (range 1 here: aim at an adjacent enemy). Then one area skill (Hallowed Bolt or Divine Ruination).
- **Ramza:** Attack with the knight sword. Then Arts of War > Stand Fast with an ally next to him; screenshot the Brave numbers.
- **Zell:** Pummel or Cyclone on an adjacent enemy (not diagonal), Chakra, then Inner Calm.
- **Samurai:** Draw Out > Kotetsu on an enemy, then Murasame on a hurt ally.
- **Jeanne:** move next to a hurt ally; screenshot right after the move (is there a green number on the ally?).
- **Swift:** Cure on a hurt ally.
- Then leave through Tab > System Menu > Return to World Map. No saving needed.

Afterward, send me the battle log (Mods\FFT.Regabonds.Rebalance\Logs\battle-*.txt, the newest) plus the screenshots. I'll check for:
- core lines for the Holy Sword skills, the knight sword (WP 7), Draw Out and Inner Calm
- Stand Fast's "brace" and aura lines
- "Encore Step: unit N record applied by the game's routine"
- no "cast a spell (Devotion)" when a Monk or a Knight acts
- Not reachable yet: **Dark Knight** and **Cloud** aren't in the roster. Possible next step: let `Tests\testbattle.txt` add an enemy Dark Knight, so its skills show in the log. Cloud stays untestable until he joins.

- Pass: knife +1 Speed (Madison, Thief 9 -> 10), flail -1 Speed (Agrias 7 -> 6), Platinum Armor -1 Move (Ramza 5 -> 4); shown on the equip preview and status.
- Pass: flail knockback rolls at 40% and Rush no longer casts (one roll, missed).
- Pass: Dual Wield x0.8 (Zell, 13 strikes: XA 11 -> 9 before Attack Boost).
- Pass: Wizard's Rod casts tier-1 Fire after its hit.
- FAIL: Snow. The roll logs Snow, but the battle shows rain and Fire gets no cut. "map loaded with" never logs, so the 0x8B step never took the pending roll. 2.31.1 adds a probe line ("weather probe: cmd ... mode ...") to see which check fails.
- Not tested: fog, mid-battle probe, axe side tiles (no axe user), Protect/Shell, Doublehand.
- Text: Morning Star's description still says "50% casts Rush".
- Dropped: ninja-blade dual wield without the support (Regabond: Ninjas have it innately). Code removed; its test file was moved to Tests\_off-20261228.

# Results of the 2.32.x run (2026-12-28, played by Claude; three random battles at Lenalian Plateau, two won, no manual save)
- Pass: Snow (2.32.1). Cause of the 2.31 failure: the weather command is one byte, but the register held 0xC332008B, so the full-int compare against 0x8B never matched. Fixed with `code & 0xFF`. Snowflakes show; "snow cuts Fire 1008 -> 756".
- Pass: Fog rolls, "map loaded with Fog", grey tint applied. Not seen: a fog reach cut (no ranged attacker targeted far enough).
- Pass (stacks): front/side Valor (once per turn), survive a crit, hit from behind (Shaken), hung back near an enemy, ally KO'd nearby (Shaken), next to an ally (Devotion), isolated D1, drift 2 per turn, KO lock +3 (never drifts), "nothing kept" after both wins (Brave/Faith back to own values).
- Pass (2.32.2): spells. Cast (Devotion), a spell on it missed (Doubt), its spell missed (D6), healed/buffed by a spell (Devotion, on a raise).
- Fixed in 2.32.2: a charged spell's release read ability 0 (g_BattleActionWord is 0 then), so Flare counted as a weapon hit. Now reads the formula block's ability word. Drift target was 102 with KO locks; now capped at 100.
- Not tested: D2 (nullified/absorbed), D4 (buffs removed), axe side tiles, Protect/Shell end, Doublehand.
- Balance note: D1 (isolated) fired 17 times in one battle, mostly on enemies that spread out. It may be too common.
- Note: the game's own autosave updated after each win (EXP/JP/gil from the test battles). Manual saves untouched.

# Next test run (2.32.0; batches the 2.31.x checks below)
Switch: Tests\bravestacks.txt (temporary Brave/Faith stacks). Logs need Logs\enable.txt. Any save; never save.
1. **Weather probe:** one random battle. Send the "weather probe" lines. Then do the 2.31.0 list below (fog, mid-battle probe, axe, Protect/Shell, Doublehand).
2. **Brave/Faith stacks** (same battles; log lines start with "brave stacks"):
   1. A front or side weapon hit on an enemy: the attacker's Brave +3 (once per turn).
   2. A weapon hit from behind: the target's Brave -3.
   3. A KO on an enemy: the attacker gets a lock (+3 Brave that never drifts). Allies within 3 tiles of a KO'd unit get -3 Brave.
   4. Casting a spell: the caster's Faith +3. A heal or buff spell on an ally: the target's Faith +3.
   5. A spell misses: target and caster Faith -3. A nullified or absorbed spell: the caster's Faith -3.
   6. End of a turn: Brave and Faith drift 2 back; next to an ally Faith +3; no ally within 3 tiles Faith -3; no action with an enemy within 3 tiles Brave -3.
   7. The status screen in battle shows the changed Brave/Faith.
   8. After the battle: the line "battle over, nothing kept"; the status screen shows each unit's Brave/Faith as before the battle.
   9. The AI turns don't add "brave stacks" lines for units that didn't act.

# Next test run (2.31.0, installed 2026-12-28; all test switches on in the installed copy)

Switches in the installed mod folder:
- Weather.txt: weather is on.
- Tests\weather.txt: forces a weather kind; it holds "snow" and is re-read at each encounter.
- Tests\weatherprobe-later.txt: installs the probe hook. Creating Tests\weatherprobe.txt between battles turns the probe on.
- Tests\geareffects.txt, dwpenalty.txt: the gear tests below.

Any save; never save. Logs: Logs\battle-*.txt.

1. **Snow (random battle):**
   - snowflakes draw on a random map;
   - the lighting looks snowy;
   - a Fire spell logs the snow cut (x3/4).
2. **Fog:** write "fog" to Tests\weather.txt and fight another random battle.
   - Bows and guns have 1 less range ("fog reach" lines in the log).
   - Does the tint read as fog?
3. **Probe:** create Tests\weatherprobe.txt, then fight a battle.
   - At the 3rd turn: does rain start mid-battle, and does the orange tint show?
4. **Protect/Shell fix (2.30.1):** a Geomancer casts Tremor on rock (Protect) or uses wood (Shell).
   - The status ends at the caster's next turn start.
5. **Knives:** a unit with a knife shows +1 Speed, a flail -1 Speed, Armor -1 Move (the status screen and the move range).
6. **Flail hits:** about 40% knock the target back. No Rush cast. Log line "flail knockback".
7. **Axe cleave:** units on the side tiles take about half (log "axe side tile").
8. **Wizard's Rod:** casts Fire, Thunder or Blizzard only.
9. **Dual Wield (Zell, Ninja):** each strike logs "dual wield: XA a -> b (80%)". (Ninja-blade dual wield without the support was dropped: Ninjas have it innately.)
   - Also check: does the Doublehand bonus apply to a two-handed-only weapon? Flails are now two-handed only (H3); try Doublehand with an Iron Flail. Check that knight swords and Materia Blades can no longer be dual-wielded.

# Next test run (2.28.0)

Test save: say "set up" (geo-1223), or your own save with a Geomancer.
1. Geomancer casts Geomancy directly (Tanglevine on grass is fine): the Potion number on the Geomancer.
   Try 2-3 different spells (Tremor Protect, Wind Slash Shell, Torrent CT).
2. Guild, vanilla refusal: with gil under 1,500, pick Recruit on the Guild menu (the vanilla message).
3. Guild, ours: with more than 1,500 gil, try to hire a recruit you can't afford.
4. Guild: recruits' levels mostly a few below your party's; jobs mostly basic/mid ones.

## For Regabond's next run (after 2.29.4, 2026-12-27)
1. Hurt Geomancer on grass casts Tanglevine: Potion heal number shows (I couldn't get Agrias hurt; at full HP the bonus is now skipped silently - verified).
2. Geomancer attacks from a tile whose Geomancy it hasn't learned: no cast (log: "hasn't learned its tile's Geomancy").
3. Snowstorm / Sinkhole bonus if you reach snow or wasteland.
4. Same-gender Charm / Steal Heart lands.
5. Rare gear stolen or broken in a real battle -> shows in a shop as "(Repair)" / "(Recovered)"; stolen items on the victory screen.
Repair test rows are off; restore by moving Tests/_off-20261227/repairtest.txt back to Tests/ and repair-testrows.txt to Fallen/repair.txt.

## Performer (2.38.0 / 2.39.0)
- Log line at start: "Performer job: one job (91) for both genders ... (13 patches)" and "Performer: songs/dances reworked".
- A woman's Job Tree / job change list shows Performer in the Bard spot (Dancer sprite), and changing works; a man's
  list unchanged. A new female recruit can earn JP and learn as a Performer.
- Equip Encore Step and Swift Feet from the Movement slot (ids 510 / 481).
- Dances: only foes within 6 are hit (Magick Melody: allies within 8); songs: instant, allies within 4.
- Sing while a dance is going: does the dance continue? Read the "performer: charge state ..." log lines either way.
- Finale on an ally, then that ally attacks: always a critical. Witch Hunt drains MP to the Performer.
- Slow Dance, Distracting Dance, Last Waltz statuses; Battle Chant / Heathen Frolic / Magick Melody Brave/Faith numbers.
- Swift Feet: an ally starting its turn within 2 has +1 Move. Encore Step: allies within 2 heal after the move.

## 2.39.1 checks
- Performer dancing: Attack, an Item, a song -> each resolves and the dance keeps ticking (log "instant action N while
  dancing" then "action done"). A charged spell (secondary Black Magicks) ends the dance.
- A non-Performer with Performance as a secondary: a song ends its dance.
- Swift Feet (488) equipped: the Performer's own Move is NOT +3; an ally starting its turn within 2 gets Move +1.
- Performer job text shows the new innate; no Defense Boost.
- Last Waltz, Magick Melody, Nameless Song (untested in 2.39).
- GJP: buy an ability that takes JP from GJP; screenshot the learn screen right after. Which part is stale (row grey
  state, the gJP number, the cost)? Then reopen and compare.
- Learn screen costs: Encore Step 300, Teleport 260, Zodiark 400.
- Firestorm (weather is still parked: needs Weather.txt from research/weather_table.txt, or Tests/weather.txt
  containing "Firestorm"): flakes fall under an orange light; log "firestorm boosts Fire" (x5/4) and "cuts Ice"
  (net x3/4). Ember flakes need the texture swap (research/firestorm_visuals.md) - not built yet.
- Brave/Faith gear (with Tests\bravestacks.txt): a helmet wearer starts +3 Brave, hat/robe +3 Faith (log "wears a");
  Bracers/Japa Mala/Cursed Ring tick 1 per turn up to 6 and don't drift back.
- Throw (Ninja): log "throw: ... uses PA in place of Speed", forecast = PA x WP x 0.65. Leg/Arm Shot: log "aimed shot:
  ... uses N" (bow = PA); hit % in the forecast = N + X.

## 2026-12-30 run (build f899518)
- Pass: Seraph Song random HP/MP (log: HP +32 on two allies, MP +22 on three).
- Pass: song mid-dance keeps the dance; the dance goes back as soon as the caster's own result is applied, and the turn list shows "Witch Hunt" again.
- Pass: Finale forecast shows the ability name, no "CT = 100".
- Pass: Firestorm light. The game resets the colour lookup after the map-load step (first turn read 0.46 0.52 0.54, mid 0.5); the first-turn re-apply makes the battle visibly orange-brown.
- Open: "using another ability will cancel the performance" notice. Probe: it is battle dialog row 100, the generic message window shared by several message paths (0xEE640, 0xEEC18, 0xEF12C, 0xEF5DC, 0xEF9EC); the caller that picks the performing text was not found. Left as is for now.
- Not seen: Encore Step number (Jeanne moved with Encore Step, but no hurt ally was within 2 tiles).

## 2026-12-30 run 2 (build a79a8bb, Tests\dialogprobe.txt)
- Performing notice found. Opening Abilities on a performing unit runs the command-menu step at RVA 0x237494:
  unit +0x61 & 0x08 (Readying) -> scene code 0x8001 (the charging notice); else +0x61 & 0x01 (Performing) -> 0x8002.
  The code goes to scene block +0xC24, and the message routine 0xEF9EC shows it (record 0 / 2 / 0x10 / 0x8002, via
  0x23286C or its twin 0x2E8E54). The Performing check is the single `test al,1` at 0x237554 (A8 01, je 0x237633).
- Fix options: hide (make that test never match, 1 byte, no per-frame work) or reword the message text so it says
  only non-song abilities cancel the dance (the text table holding it isn't located yet). Asked Regabond.
- Leg Shot: the forecast read 0% "Will Not Hit Target" on a target below a ledge, and no "aimed shot:" log line, so the
  game stopped before the hit formula (line of fire, I think). Not a valid test; retry on an open target.
- Encore Step: moved, step result 0, still no hurt ally within 2 tiles. Untested.
- Jeanne's Performance list now shows the Dancer dances too (Slow Dance ... Last Waltz), and Reequip shows.
- The game was closed by killing my own PID mid-move (the system menu only allowed Units then). Nothing saved.

## 2026-12-30 run 3 (build 33fa113; resumed the game's own mid-battle suspend, rain, not a firestorm)
- PASS: performing notice shows the new text ("...any ability other than a song will cancel the performance.").
- PASS: hurtallies.txt drops player units to 70% at their turn start.
- Encore Step: heals written to the allies' result records (+9, +13), but the game didn't apply them; the fallback
  healed directly at the next turn start. So HP rises but no green number. Needs another way to show the number.
- Leg Shot (Mustadio, gun, Lv12): forecast 56% Immobilize. Log: "uses 6 in place of Speed 50". Speed (+0x40, capped 50)
  was 50, so vanilla would have shown 100%; the gun's stat (5 + 0.15 x level) is 6. Asked Regabond whether that's the drop
  he wants for guns.
- Zell's Throw list shows Flameburst/Snowmelt/Spark Bomb; the bomb help still says "Scaling: Speed" (Throw now uses PA x WP).
  Couldn't steer the target cursor onto a foe in time; bombs not thrown.
- Embers not seen: a resumed battle doesn't roll weather. Needs a fresh Firestorm battle.

## Watch (Regabond 2026-12-30)

- Dread March: Brave -3 per foe (x2 when a Dark Knight also equips it) may feel too weak. Note how much it moves foes and the Dark Knight damage that follows; raise BraveLoss in DreadMarch.cs if it does not feel effective.
- Aurablast / Shockwave / Ashura (audit item 2): the log's "monk arts" lines should show XA = 0.9 / 0.8 / 1.2 x the punch
  XA. Expect about 33 / 29 a target from a Lv30 Monk; Ashura about 1.2 x a Samurai's punch stat.
- Rush (audit item 7): "rush: knockback 80% rolled/missed" after each hit; about 4 in 5 hits push. A braced Knight
  (Stand Fast) is still not moved. Throw Stone keeps the game's Brave rule.
- Sanguine Sword: the exe row says formula 60 (Chant's), but the text says PA x WP drain. Note which happens.
- Draw Out (audit item 1): now in the core, no Faith. Powers Kotetsu 5, Ame-no-Murakumo 4, Muramasa 6, Kiku-ichimonji 8,
  Chirijiraden 10. Expect a Lv30 Samurai (MA about 9) to do about 29 / 23 / 35 / 47 / 59 a target.
- Geomancy (G1): "geomancy: ... -> XA" lines; XA = (PA + MA) x 13 / 8, half on the innate's on-hit cast. Expect a Lv30
  Geomancer about 36 direct, about 18 on the on-hit cast.
- Unique skills in the core (audit items 3 and 5): Holy Sword (Agrias / Orlandeau) about 1.3-1.6x her normal attack;
  Crush / Duskblade / Shadowblade about 1x (check Duskblade's MP and Shadowblade's heal follow the scaled damage);
  Crushing Blow 1.3x before the Brave multiplier; Cloud's Braver about 30 at Lv30; Reis's breaths about 45, Holy
  Breath about 91 (now formula 78). Monster breaths should look as before.
- MP costs: Hallowed Bolt / Divine Ruination 10 (other Holy Sword 5); Dark Knight Sanguine Sword / Infernal Strike /
  Crushing Blow 5, Abyssal Blade / Unholy Sacrifice 10. Check a unique foe with low MP falls back to other actions
  (the menu greys out a skill it can't pay for; the AI should pick something else, not stall).
- Healing pass (Regabond: 1.5-2 hits a heal): Cure about 62 at Lv30 (White Mage, Faith 65/65), Curaga 66, Curaja 75,
  Moogle 49; Potion 25+15%, Hi-Potion 30+18%, X-Potion 40+22% of max HP; Murasame about 58 an ally ("core: formula 35"
  line); Chakra about 58 HP and a quarter of that as MP; Seraph Song MA x 6 HP or MA x 3 MP; Bizen Osafune MA x 2 MP.
- Cloud's Limit: try a sword, a knight sword, a katana and a ninja blade (all usable; Cloud can now equip all four), and a knife or bare hands (greyed out). Holy Sword must still refuse a katana.
- Launch: the game window tends to open on the right display. Check which display it's on and move it to the left one
  before driving it (Regabond 2026-12-30).
- Dark Knight trio (2.40.x): the "dark knight: ability ... xN%" line is now followed by a "core: formula ..." line for
  Crushing Blow (103), Infernal Strike (now formula 47), Abyssal Blade (104) and Unholy Sacrifice (105). Expect at
  Lv30 vs Brave 70: Infernal Strike about 1x an attack (and its MP gain), Crushing Blow 1.3x, Abyssal Blade 1.3x next
  to it / 1.1x two tiles / 0.5x farther, Unholy Sacrifice about 1.6x. Sanguine Sword's exe row is formula 60 (Chant's
  code: caster pays max HP / 5, target heals twice that) - see what it really does.
- Formula map batch (research/formula_map.md): Jump (spear) about 1.5x an attack; constructs, Cat Scratch, Tail
  Sweep, Bomblet and friends show "core: formula 66 / 55 / 49" lines; the Heaven's and Nether lines and the Hydra
  line's Tri-Flame land on spell tiers.
- Traps (TrapHooks): on a Deep Dungeon floor or map 71/72/75/76, stop on a trap tile. The battle log should show a
  "trap:" line; the traps behave as vanilla (always land unless immune; Steel Needle takes max HP / 5).
- Heaven's line retuned to vanilla ratios (Y 9/10/11/11/12/16): about 1.0-1.3x a normal attack at Lv30.
- Heaven/Nether (HeavenNether.cs): an Elmdore / Celia / Lede style caster. Log lines "heaven/nether: ability N strikes
  K" (Heaven's line only), then one "strike on (x,y) - U unit(s) in T tile(s)" per strike, landing only on occupied
  tiles; each strike's core damage is x U / T. No strike should land on an empty tile while a unit is in the area.
- F1-F3 / Holy Sword areas: Unholy Sacrifice about half of before (log "core:" then the halved number); Crushing Blow
  power 2, Abyssal Blade 1; Judgment Blade about Agrias's normal attack per target, Hallowed Bolt / Divine Ruination
  about 1.1x, Cleansing Strike about 1.4x, Northswain's about 1.25x.

## 2026-12-30 run 4 (build ffb1510, unattended, resumed the suspended Lenalian Plateau battle on Auto-battle)
- Pass: every hook installs (Limit any blade, traps 100%, Heaven/Nether, Dread March, core, guns, Cyclone/Pummel, Geomancy).
- Pass: core lines for formulas 1, 49, 55 and 99 (monster skills in the core), Rush "knockback 80% rolled".
- Pass: Throw uses PA; Dual Wield x0.8; fallen gear went back to the inventory when Zell fell.
- Known: Encore Step heals by the fallback (no green number).
- Odd, probably vanilla: a dragon's attack logged "boost: XA 13 -> 1" (it had status icons up; the game's own step).
- Not covered (no such unit in the party): Monk arts, Holy/Dark Sword, Heaven/Nether, Cloud's Limit, traps, Draw Out,
  heals. The battle menu offered only Units while on Auto-battle, so I closed my own game process; nothing saved.

## Test 2 (knight swords WP 7, spells S2)
- Ramza (Knight) attacks: forecast and "core: formula 1" about 7/8 of before for the same target.
- Any tier-1 to tier-4 black magic: "core: formula 8" lines; tier 1 about 1/3 more than before.

## Test 2 results (build d64ea87, 2026-12-30; fresh Lenalian Plateau battle, nothing saved, left via the battle menu)
- Pass: S2. Fire logs "ability 16 formula 8; ... YA 12" and "core: formula 8: damage 60 -> 40".
- Pass: Firestorm with ember flakes ("ember/ash flakes on", "firestorm boosts Fire 240 -> 300"), orange tint on turn 1.
- Pass: Geomancy G1 (Agrias PA 5 MA 7 -> XA 19, core 38 -> 25) and the Geomancer's Tanglevine bonus (+46 HP).
- Pass: Leg Shot uses the gun stat ("uses 6 in place of Speed 8"); guns WP 5 x 6.
- Pass: core lines for formulas 2, 3, 8, 36 and 49. Nameless Song cast (no error); Encore Step fallback as before.
- Not seen: a knight-sword hit (Ramza stayed on Protect Ally). The WP 7 data change is in the installed tables.
- Note: the battle menu's options only look grey; they are selectable (I misread that in runs 2 and 4).

## Test 3 results (build d64ea87, 2026-12-30; fresh Lenalian Plateau battle, nothing saved, left via the battle menu)
Job changes made in Formation for this run (Regabond's 2026-12-29 approval to make classes and abilities available; left as they are):
- Agrias: Geomancer -> Holy Knight, equipped Diamond Sword, Circlet, Black Robe (her Morning Star came off).
- Zell: Ninja -> Monk; learned Cyclone and Pummel with Monk JP.
- Swift: secondary Time Magicks -> White Magicks (knows Cure).

Results:
- Pass: Holy Sword shows the new MP costs (5 / 5 / 5 / 10 / 10).
- Pass: Pummel "3 blows, each rolls to hit: 53 53 53 -> 3 landed, damage 159", core 159 -> 102.
- Pass: Cyclone ran by hand (it hit no one; the enemy was diagonal). Monk punches and Aurablast/Shockwave-type arts log through the core (formula 49/50).
- Pass: Chakra healed Zell 263 -> 338. Cure previewed 126 on Swift (MA 12, Faith 80); a heal logged "formula 12: healing 209 -> 148".
- Pass: spells S2 at tier 4: Blizzaja "XA 12 x YA 25, damage 248 -> 161" (enemy weak to ice; Firestorm cut Ice 375 -> 225 on one cast).
- Pass: fallen gear returned Jeanne's 3 items ("Obtained a lambent hat").
- Not seen: a Holy Sword hit resolving (the AI chose Northswain's Strike once but no action/core line followed), Stand Fast, Inner Calm, Draw Out (no one has it learned), knight swords (none in the inventory), Dark Knight and Cloud (not in the roster).
- To check: Zell's Cyclone gave him "cast a spell (Devotion): Faith 9 -> 12". BraveStacks treats any action whose record has the Silence-blocked bit (rec[5] & 0x20) as a spell; Martial Arts may carry that bit in this version. Needs a look before changing.
- To check: Pummel 102 and Cure 126-148 are big next to ~400 HP targets; compare with the 1.5-2 hit healing target and the curves.
- Follow-up: the Devotion false trigger was a stale ability in an empty self-apply, not Martial Arts; fixed (see DECISIONS_FOR_REVIEW.md), untested.
- Follow-up: Pummel ~102 and Cure 126-148 on ~400 HP targets are about 4 hits to KO and about 2 hits undone, in line with the targets (Pummel ~1.5 punches, heals 1.5-2 hits). No change.

## Next run: Encore Step green number (test switch, off until a run is approved)
- Why no green number: the after-move step applies and shows only the mover's own record. The allies' records we fill are never applied, so the turn-start fallback heals them silently.
- New path: create an empty file Mods\FFT.Regabonds.Rebalance\Tests\encoreapply.txt. Encore Step then applies each ally's record right away with the game's own apply routine (the one the caster-result routine calls), with the target and record globals pointed at the ally and put back afterward.
- Look for: "Encore Step: unit N record applied by the game's routine (HP a -> b)", no "fallback" line, and whether a green number shows on the ally. If HP rises but no number shows, the label pass is separate and needs another look. Delete the file to turn it off.

## Tonight: E14 HD look fix (Tests\hdlooks.txt, build after 3c34121)
Turn on Tests\hdlooks.txt and Logs\enable.txt.
1. **Load:** the console shows "HD looks (test): ON". If it shows "left off - 0x…", note the address (a stock-code
   mismatch: WotL Restoration or another mod patched that spot).
2. **11+ looks:** start a random battle at Mandalia Plain with Tests\testbattle.txt (or any random battle with many
   jobs). Deploy 5 units of 5 different jobs. Look for:
   - every unit drawn with its own sprite, at deployment and while walking;
   - none built from another unit's sheet pieces (the stock bug);
   - its own portrait in the unit panel, deployment list and Combat Timeline.
3. **No crash at deployment or Commence.** Play through the first enemy phase.
4. **WotL Restoration's 6th unit:** with WotL loaded, deploy 6 units. Check that the 6th draws and acts normally.
   Check whether the console still says ON.
5. **Random-battle budget:** count the enemies' distinct looks (up to 9 now, was 4). The unit count must not exceed
   11 enemies.
6. **A story battle** (any) looks exactly as before.
7. Without hdlooks.txt everything is stock (a control run).

## Tonight: N6 E2–E5, E7 (no switch needed; Tests\nolevelscale.txt turns E5/E7 off)
With Logs\enable.txt:
1. **Load:** the console shows "level scale: party level = average of the 5 highest…".
2. **E7:** at any battle load, the log shows "level scale: party level N (5 highest: …; game's rule: M)".
   "Party level" random enemies should be about N.
3. **E5:** in a story battle with a low fixed-level generic, the log shows "level scale: battle B slot S level L ->
   F". Named bosses are never listed.
4. **E2:** win a random battle with monsters a few times. The log shows "poach item N to the Poachers' Den" for
   about 10% of them. Check that the Poachers' Den lists the item. No crash at the victory screen.
5. **E3:** beat Brigands' Den (or any listed battle) and the lieutenant's piece is on the victory list.
6. **E4:** a Deep Dungeon floor logs "enemy loot (battle K, 25%)".
7. **Random squads:** random battles show the new jobs (Squires, Thieves and White Mages in Ch1 places). No
   missing or garbled sprites. Tests\vanillasquads.txt brings vanilla back.

## Tonight: Hard (Tactician) and Death on undead
8. **Hard:** on a Tactician save, the console shows "Hard (Tactician): same numbers as normal…".
   - Damage previews match normal mode.
   - A random battle logs "Hard: battle K: entry N always present, entry M upgraded loadout", with one more enemy than
     on normal.
   - Ch3–4 story enemies' Speed matches normal (compare one boss's Speed on both modes if possible).
9. **Death heals undead:** at Yuguewood (or any undead), the undead mages cast Death on a hurt undead ally, and it
   heals (vanilla amount). Death on a living unit still KOs.
11. **Enemy AI (AI1/AI2):** the console shows "enemy AI (AI1)…" and "(AI2)…".
    - Enemy Squires and Knights sometimes use Defend or Steel when nothing better is in reach.
    - Enemy Chemists throw Oil Flask on a team with fire.
    - Watch for an AI that only buffs and never attacks. If you see it, turn AI2 off with Tests\noaistats.txt.
12. **Hard champion and +2:** on Tactician, random-battle enemies are about 2 levels higher than on normal.
    - One champion appears: the battle's top enemy job, party + 5, better gear. The log shows "champion: job J".
13. **AI3 Arithmetician:** BA37, or a Ch3+ random battle with an Arithmetician.
    - With Logs\enable.txt, each of its turns logs "AI3: unit N: <stat> x <divisor> (K of yours hit…)".
    - Its Math Skill should hit mostly your units.
    - If it still hits its own side, tell me (the command row may be cached).
14. **Valmafra (Sacred Blade):**
    - In battle 499 she starts hidden, has Sacred Rites (Death, Steal Heart, Disbelief, Hesitation, Poison), Magick
      Counter and Swiftspell.
    - The job shows the name "Sacred Blade".
    - In the 451 scene (beside Delita and Orlandeau), see whether she looks see-through or odd. If she does, tell me
      and I'll drop the starting Invisible for that scene.
15. **Invisible enemies (b):** against an enemy Thief, Ninja or Valmafra that starts hidden:
    - Attack, a single-target spell or Steal can't pick its tile.
    - An area spell (Fira, Curaga on yourself next to it) can be centred on or next to it and hits it.
    - Your own vanished units are unaffected, and enemies still can't target them.
16. **Hidden invisible enemies (a), opt-in:** only with an empty file Tests\invishide.txt in the mod folder (plus
    Logs\enable.txt for the probe):
    - Is an enemy Thief, Ninja or Valmafra that starts hidden, or vanishes, not drawn at all?
    - Does it reappear when it acts or the effect ends?
    - Do its shadow, icons or tag still show?
    - Send me the battle log lines starting "hidden invisible enemies".
17. **Job Tree panels (Dark Knight, Onion Knight):** on a unit's Job Tree:
    - Two new panels at the top corners (Dark Knight right, Onion Knight left), with the right figure, name and level
      (or locked).
    - The cursor reaches them from Squire / Archer (Onion Knight) and Chemist / Black Mage (Dark Knight).
    - Confirm on one goes back to the job screen without a crash.
    - The other 20 panels look and behave as before.
    - Page 2 of the job menu then the tree: no crash.
    - Tests\nojobtree.txt turns it off.
18. **Job Tree requirements match our unlocks:** on the Job Tree:
    - The "Lv." numbers on existing arrows show our levels (Monk ← Knight 2, Geomancer ← Monk 3, Mime ← Squire 5 …).
    - Arrows light up when met.
    - The 3 old arrows are gone (Dragoon→Samurai, Summoner→Bard, Dragoon→Dancer).
    - No other arrow or panel moved.
    - Tests\nostalearrows.txt brings the 3 arrows back.
19. **Dark Knight / Onion Knight unlock:** a unit with Knight 6 + Black Mage 6 has the Dark Knight panel lit on the Job
    Tree; Squire 6 + Chemist 6 lights Onion Knight. (Tree verified 2026-12-31; picking the job waits for B2, the job
    screen's second page.) Tests\nodkgate.txt turns it off.
20. **Dark Knight's new spells:**
    - A Dark Knight's ability list shows Blind, Silence, Sleep, Break, Dispel and Zombie after its own five, with JP
      costs (20 / 40 / 70 / 120 / 120 / 60).
    - They can be learned and used, and they hit at weapon range.
    - Tests\nodkspells.txt removes them.
21. **B2, job screen page two (Dark Knight, Onion Knight):** on the job screen of a unit that has Dark Knight unlocked
    (Jeanne, save record 4):
    - Scrolling down past the bottom row shows page two: page one's bottom row on top, then Dark Knight (and Onion
      Knight once unlocked). Scrolling up from the top row goes back.
    - Dark Knight shows "Lv. 1", not "Lv. Lv. --"; the same on its Job Tree panel.
    - Choosing Dark Knight changes the job; the unit's ability list then shows its kit (check 20 follows from here).
    - Its reaction / support / movement abilities, once learned, can be set from another job.
    - A unit without Dark Knight unlocked (Ramza) gets no page two; a monster's job screen is as before.
    - The Job Tree opened from page two, then closed: no crash, back on page one.
    - Tests\nojobpages.txt turns it off; Tests\nodkrsm.txt turns off only the reaction / support / movement part.
22. **B3 + B4, prestige jobs (opt-in: create Tests\prestigelist.txt):** on the job screen of a generic with Knight 6 +
    White Mage 6 (or another pair: Monk 6 + Knight 6, Archer 6 + Chemist 6, Black Mage 5 + Thief 4, Arithmetician 4 +
    Mystic 4):
    - Page two lists the prestige job after Dark Knight / Onion Knight. A unit without the levels doesn't get it.
    - Choosing it: the unit looks like the parent job (Knight figure for Holy Knight); no crash on the job screen, the
      formation screen or in battle. Its name and its command's name show (B5: Holy Sword, Unyielding Blade,
      Aimed Shot, Sacred Rites, Mantras).
    - Its level and JP are the parent's; its ability list is its own skillset.
    - Without prestigelist.txt nothing is listed. Tests\noprestigelooks.txt turns the look swap off.

## 2026-12-31 evening builds (bridges, Masamune, Hard text)
23. **Masamune with the Genji set:** beat Elmdor at Limberry Castle Keep (check 2). The victory list shows the
    Masamune along with the four Genji pieces. Tests\nomasamune.txt leaves it out.
24. **Hard description:** Configure Mod -> Difficulty levels reads "Tactician 100/100/100/100 like Normal" and lists the
    Hard unit changes (no Speed bonuses, enemy levels +2, champion).
25. **Job Tree bridges:** seen in game 2026-12-31 on a man's tree. On a woman's tree without WotL Restoration, Orator ->
    Dancer shows with its bridges and Geomancer -> Bard is hidden with its bridges.
26. **Story loadouts (Ch1-4):** the console shows "Story loadouts: 469 edits in 40 story battles". In any story battle
    from Ch2 on (e.g. Dugeura Pass, Bervenia), the log shows "story loadouts: battle K: N edits" and the units match
    research/battle_audit.md (e.g. Dugeura Pass: a Samurai with Doublehand / Shirahadori, a Swiftspell Black Mage in a
    Black Robe). No missing sprites. Tests\nostoryloadouts.txt turns it off.
27. **Missions (P1-P4)** - for this check, make `Tests\missionsalways.txt` (every random battle gets a mission) and
    `Logs\enable.txt`; delete missionsalways.txt afterwards (normally 1 random battle in 3). The log line
    "mission: battle K: <kind>" names the mission. Doc: research/encounter_missions.md (last section).
    - **Banner:** the opening line reads the mission ("Defeat the leader!", "Protect the VIP!", "Survive 6 turns!",
      "Defeat half of the enemies!") instead of "Defeat all enemies!"; the pause menu shows the same line.
    - **P1 leader:** the leader has the boss marker; beating it wins the battle with others still standing.
    - **P2 VIP:** the VIP is on your side (AI-run) with the rescue marker; its KO loses the battle. Do the enemies go
      for it all the time, never, or only when it's exposed or low? (AI2: Tests\novipai.txt turns the half worth off.)
    - **P3 survive / rout:** "mission: survived 6 turns - won" or "mission: rout - N of M enemies standing - won" and the
      victory follows after that action.
    - **P4 reinforcements:** with Leader or Survive, 1-2 enemies are missing at the start; at the leader's half HP (or
      the party's 3rd turn) they appear at their tiles, drawn correctly, and take turns ("mission: reinforcement entry N
      ... on the field").
28. **E14 + Prestige looks:** with Tests\hdlooks.txt, the console no longer says "HD looks (test): left off - 0x26E88B";
    prestige-job portraits in battle still show their parent job's face.
29. **Ribbon and the rare pass (2027-01-01):** no shop sells the Ribbon (Ch4 shops); winning Riovanes Castle Roof lists
    it on the victory page ("Ribbon award: battle 433 won"). Ragnarok shows Lv 97 in the shop/item info if shown there.
30. **Mission bonuses R7-R9** - make `Tests\bonusalways.txt` (delete afterwards). The banner ends with "Bonus: ...".
    - **R7 nobody falls:** win with nobody down: the victory page's gil is 25% higher ("mission bonus: nobody fell - gil
      X + Y"). Let a unit fall in another run: "no bonus".
    - **R8 win fast:** "win within N party turns" at the start; a win in time logs "N GJP to K unit(s)" and the units'
      pool grows by 100.
    - **R9 leader falls first:** with "Defeat the leader!" and a human leader, beat it first: one of its items is on the
      victory page.

## Check 31: weather on by default (2027-01-01)
- Configure Mod shows **Weather** (On). The load log says "weather: per-battle rolls for 19 random-battle maps".
- In random battles the objective line (banner, pause menu) ends with the weather, e.g. "Fog: bows and guns -1 range."
- Tests\weather.txt was set aside (weather.txt.off-2027-01-01), so the rolls come from Weather.txt.
- Firestorm only at Mount Bervenia (often) and Zeklaus/Beddha (rarely). No weather 3 times in a row on one map.
- Fog: ranged attacks (3+ tiles) log "weather: fog - ... attacks from N tiles: accessory evasion A% -> B%" and miss more.
- Snow at Germinas / Dugeura / Grogh / Lenalian: white ground (seen working at Mandalia with Snow forced).
- Seasons: in an odd month random battles show "Winter." and snow where rain would be; in an even month "Summer." and rain in place of snow.
- Story weather: at Riovanes Roof, Golgollada, Besselat, Poescas, Finnath the log shows "weather: story battle K (map M): level A -> B"; A says what the game set itself.
- R5 treasure hunt: banner "Open 2 of 3 chests!"; 3 chests stand on the field from the first turn, each with an item a little under the party level; stepping on 2 wins (log "mission: treasure hunt - chest ... opened by the party (n/2)").
