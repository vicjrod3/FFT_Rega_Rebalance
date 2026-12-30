# Final formula audit (2026-12-30)

Regabond asked: every formula id, still used or not, by whom (after our tables, hooks and the monster pass), and its status.
- **Formula names:** skeewirt's fft-tic-reference (CC BY 4.0), not the Mod Studio's FormulaNames.txt. The ids are the same 0..106.
- **Users:** read from the exe's skillsets, weapon and chemist records, with our overrides applied:
  JobCommandData, MonsterJobCommandData, ItemWeaponData, overrideabilityactiondata, and the BattleItems rows.
- **Special ids:** Throw, Jump and magic guns (ids above the action table) are added by hand.
- **Tool:** `tools/formula_audit.py`. Outputs: `balance/formula_audit.csv` (one row per formula, for a filterable view)
  and `balance/formula_audit_users.csv` (one row per user).

## Count
- **107 formula ids** (0..106).
- **93 in use**, 14 unused or empty (ids with no formula, or no user left).
- **By status:** core (our 0.65 core) 23, hooked (our code changes it) 13, data only (Y / rows) 2,
  vanilla (in use, unchanged) 55, unused 14.
- Every hooked or data formula is in use. "Unused" includes ids 0, 17, 19, 24, 25 and 70, which have no formula.

## In use, unchanged, and dealing damage or healing
These are the ones to check against the plan.

| Formula | Name | Users | Note |
|---|---|---|---|
| 9 | Gravity | Gravity, Graviga, Lich | fits: % of max HP, scales with the target |
| 13 | RaiseRevive | Raise, Arise | fits: revive |
| 15 | MPDrainMagical | Empowerment, Syphon | fits: % drain |
| 16 | HPDrainMagical | Invigoration, Drain | fits: % drain |
| 23 | Gravija | Gravija | fits: to 1 HP, status-like |
| 27 | Magicksap | Magicksap | fits: % MP |
| 44 | RendMP | Rend MP | fits: % MP |
| 53 | Revive | Revive, Squeal (monster) | fits: revive |
| 60 | Chant | Sanguine Sword, Chant, Energize | fits: the user pays HP; Sanguine Sword gets the Dark Knight multiplier |
| 67 | MissingHPDamage | Revengeance, Vengeance, Blade Burst, Almagest (+1 more) | fits: by HP lost (situational) |
| 68 | CurrentMPDamage | Manaburn | fits: by current MP |
| 69 | MissingHPAlt | Ascension | fits: by HP lost |
| 71 | HPDrain | Blood Drain, Blood Drain (monster) | fits: % drain |
| 75 | ItemRevive | Phoenix Down [item] | fits: Phoenix Down |
| 76 | MagicHealSimplified | Choco Cure (monster), Life Nymph (monster) | **look at:** monster heals MA x 1-3 are tiny next to the new monster MA; could use MA x 5.5 like the other monster skills |
| 77 | PhysicalHPDrain | Bloodfeast (monster), Drain Touch (monster) | fits: % drain |
| 79 | PhysicalMissingHP | Goblin Punch (monster) | fits: Goblin Punch by HP lost |
| 82 | SelfDestructHPBasedDamage | Self-Destruct (monster) | fits: Self-Destruct by HP |
| 83 | MonsterHPDamageMagicChain | Twister, Tri-Breath (monster) | fits: % of HP (Twister, Tri-Breath) |
| 84 | MPRestorationMagicBased | Magick Nymph (monster) | **look at:** Magick Nymph MP restore MA x 1, tiny |
| 91 | DragonSGiftSpeciesGatedHPMPGift | Dragon's Gift | fits: Dragon's Gift |
| 94 | TriElementReDispatchesToF30 | Dark Whisper (monster) | **look at:** Tiamat's Dark Whisper runs formula 30, MA x (MA + Y) / 2, outside the core: it grows with MA squared and skipped N3. Candidate: formula 78 + the monster rule (1.5) |
| 106 | ReDispatchChainFormula | Barrage | fits: Barrage runs the weapon's formula, which is in the core |

**Three to look at** (the rest fit the plan: percentages, by-HP-lost, revives):
- **94, Dark Whisper (Tiamat).** It grows with MA squared and sits outside the core, so the monster pass missed it.
  The fix would be formula 78 with the monster rule, 1.5 hits.
- **76 / 84, monster heals and MP restore** (Choco Cure, Life Nymph, Magick Nymph). They stay at MA x 1-3, which is very
  low now. They could use MA x 5.5 like the other monster skills.

## All formulas

| Formula | Name | Kind | Status | Users | Note |
|---|---|---|---|---|---|
| 0 | - | none | unused | - | no formula in the table |
| 1 | NormalAttack | damage | core | Choco Beak (monster), Tackle (monster), Bite (monster), Claw (monster), Tentacles (monster), Chop (monster) (+105 more) | WeaponHooks family stat + DamageCore x0.65; monsters use natural power 5.5 (N3) |
| 2 | WeaponCastsSpell | damage | core | Bizen Osafune [weapon], ★ Chirijiraden [weapon], Thunder Rod [weapon], Flame Rod [weapon], Ice Rod [weapon], Poison Rod [weapon] (+16 more) | weapon attack in the core; the spell cast is a proc on every hit (WeaponHooks); magic guns go back to formula 4 |
| 3 | WeaponPowerSquared | damage | core | Romandan Pistol [weapon], Mythril Gun [weapon], Stoneshooter [weapon] | guns: 5 + 0.15 x level as the stat (WeaponHooks); Charge in the core |
| 4 | MagicGun | damage | hooked | magic guns via WeaponHooks | magic guns: WP x spell power x Faith x Faith, sent here by WeaponHooks (no table users) |
| 5 | WeaponAttackNoElement | damage | unused | - | weapon attack without element; no current user |
| 6 | WeaponDrainHP | drain | core | Blood Sword [weapon], Murasame [weapon], Bloodstring Harp [weapon] | weapon drain in the core; the drain finish is scaled once |
| 7 | WeaponHeal | heal | core | Healing Staff [weapon], Faerie Harp [weapon] | healing weapons in the core |
| 8 | BlackMagickSummonDamage | damage | core | Holy, Fire, Fira, Firaga, Firaja, Thunder (+33 more) | spells in the core; tiers 12/17/20/25 (data); rod cantrip |
| 9 | Gravity | damage | vanilla | Gravity, Graviga, Lich | % of max HP; scales with the target by design |
| 10 | FaithBasedStatus | status | vanilla | Poison, Toad, Slow, Slowja, Stop, Immobilize (+32 more) | Faith status |
| 11 | FaithBasedBuff | buff | vanilla | Reraise, Regen, Protect, Protectja, Shell, Shellja (+9 more) | Faith buff |
| 12 | MagicalHealing | heal | core | Cure, Cura, Curaga, Curaja, Moogle, Faerie | healing magic in the core; Cure line Y set by heal_pass |
| 13 | RaiseRevive | heal | vanilla | Raise, Arise | revive, % of max HP |
| 14 | DeathInstantKill | status | vanilla | Death | instant death |
| 15 | MPDrainMagical | drain | vanilla | Empowerment, Syphon | % MP drain |
| 16 | HPDrainMagical | drain | vanilla | Invigoration, Drain | % HP drain |
| 17 | - | none | unused | - | no formula in the table |
| 18 | Quick | buff | vanilla | Quick | Quick |
| 19 | - | none | unused | - | no formula in the table |
| 20 | GolemShield | buff | vanilla | Golem | Golem |
| 21 | Return | utility | vanilla | Return | Return |
| 22 | Disempower | utility | vanilla | Disempower | MP to 0 |
| 23 | Gravija | damage | vanilla | Gravija | to 1 HP |
| 24 | - | none | unused | - | no formula in the table |
| 25 | - | none | unused | - | no formula in the table |
| 26 | StatSap | status | vanilla | Speedsap, Powersap, Mindsap | stat sap |
| 27 | Magicksap | drain | vanilla | Magicksap | % MP damage |
| 28 | BardSongs | heal | hooked | Seraph Song, Battle Chant, Nameless Song, Finale | songs: PerformerHooks (Seraph Song MA x 6, songs while dancing) |
| 29 | DancerDances | damage | hooked | Witch Hunt, Mincing Minuet, Slow Dance, Magick Melody, Heathen Frolic, Distracting Dance (+1 more) | dances: PerformerHooks |
| 30 | IaidoHeaven | damage | unused | - | Heaven line moved to formula 78 (unique_core); HeavenNether strike rule |
| 31 | IaidoNether | damage | core | Hell's Wrath, Nether Ashura, Nether Blade, Nether Maelstrom, Corporeal Void, Impiety | Nether line, inverse Faith, in the core; HeavenNether strikes x units/tiles |
| 32 | DrawOutDamage | damage | core | Kotetsu, Ame-no-Murakumo, Muramasa, Kiku-ichimonji, Chirijiraden | Draw Out, MA x Y no Faith (draw_out.py) |
| 33 | DrawOutDamageStatus | damage | data | Bizen Osafune | Bizen Osafune: MP damage MA x 2 (heal_pass); MP damage, not in the core |
| 34 | DrawOutBuff | buff | vanilla | Kiyomori, Masamune | Draw Out buffs |
| 35 | DrawOutHeal | heal | core | Murasame | Murasame, MA x 10 in the core |
| 36 | Geomancy | damage | core | Sinkhole, Torrent, Tanglevine, Contortion, Tremor, Wind Slash (+6 more) | GeomancyCore: (PA + MA) x 13/8 x 2; status chance per terrain |
| 37 | RendEquipment | utility | vanilla | Rend Helm, Rend Armor, Rend Shield, Rend Weapon | rend equipment |
| 38 | StealEquipment | utility | hooked | Steal Helm, Steal Armor, Steal Shield, Steal Weapon, Steal Accessory, Plunder Helm (+4 more) | steal: success marked for our steal rules |
| 39 | StealGil | utility | vanilla | Steal Gil, Glitterlust (monster), Plunder Gil | steal gil |
| 40 | StealEXP | utility | vanilla | Plunder EXP | steal EXP |
| 41 | StealHeartCharm | status | hooked | Steal Heart, Charm, Snort (monster), Plunder Heart | Charm / Steal Heart work on any target |
| 42 | Speechcraft | status | hooked | Entice, Stall, Praise, Intimidate, Preach, Enlighten (+4 more) | Speechcraft Brave talk uses MA |
| 43 | RendStats | status | vanilla | Rend Speed, Rend Power, Rend Magick | rend stats |
| 44 | RendMP | drain | vanilla | Rend MP | rend MP % |
| 45 | HolySword | damage | core | Judgment Blade, Cleansing Strike, Northswain's Strike, Hallowed Bolt, Divine Ruination | Holy Sword PA x (WP + Y), Y lowered |
| 46 | DarkSwordCrush | damage | core | Crush Armor, Crush Helm, Crush Weapon, Crush Accessory | Crush |
| 47 | DuskbladeMPDrain | damage | core | Duskblade, Infernal Strike, Mage Masher [weapon] | Duskblade, Infernal Strike; Mage Masher poison hook |
| 48 | ShadowbladeHPDrain | damage | core | Shadowblade | Shadowblade |
| 49 | MonkPhysicalAveraged | damage | hooked | Ashura, Cyclone, Aurablast, Shockwave, Bomblet (monster), Choco Pellets (monster) (+6 more) | MonkArts: Monk moves on the punch; monster physical specials 1.3/1.5 x their attack (N3) |
| 50 | PummelRandomHits | damage | hooked | Pummel | Pummel: 2-4 half punches, each rolls to hit |
| 51 | Purification | status | vanilla | Doom Fist, Purification, Eye Gouge (monster), Venom Fang (monster), Ink (monster), Zombie Touch (monster) (+3 more) | status by PA + X |
| 52 | Chakra | heal | hooked | Chakra | Chakra PA x 3, MP a quarter |
| 53 | Revive | heal | vanilla | Revive, Squeal (monster) | revive by PA |
| 54 | FocusAccumulate | buff | vanilla | Focus, Beef Up (monster) | Focus |
| 55 | RushBasicPhysical | damage | core | Rush, Throw Stone | Rush / Throw Stone PA x 1..Y in the core; Rush knockback hook |
| 56 | StatusOnlyApplication | status | data | Salve, Petrify, Shadowbind, Suffocate, Petrify, Fowlheart (+21 more) | status only; Oil Flask uses new inflict row 127, Antidote + Blind, Gold Needle + Silence |
| 57 | Tailwind | buff | vanilla | Tailwind | Tailwind |
| 58 | Steel | buff | hooked | Prayer, Inner Calm, Steel, Stand Fast, Lion's Heart [item], Saint's Candle [item] (+2 more) | Steel, Prayer, Inner Calm, Stand Fast; the four Brave/Faith items (BattleItems) |
| 59 | Shout | buff | vanilla | Shout | Shout |
| 60 | Chant | heal | vanilla | Sanguine Sword, Chant, Energize | Chant / Energize: user pays HP; Sanguine Sword gets the Dark Knight Brave multiplier |
| 61 | MagicStatusOnly | status | vanilla | Blaster (monster), Mind Blast (monster), Doom (monster) | magic status |
| 62 | ReduceTo1HP | damage | unused | - | to 1 HP, no user |
| 63 | AimedShotSpeedBased | status | hooked | Leg Shot, Arm Shot | Leg / Arm Shot hit rule |
| 64 | SealEvil | status | vanilla | Seal Evil | Seal Evil |
| 65 | CelestialStasis | status | vanilla | Celestial Stasis | Celestial Stasis |
| 66 | ConstructPhysical | damage | core | Destroy, Compress, Dispose, Pulverize | constructs PA x Y, Y halved |
| 67 | MissingHPDamage | damage | vanilla | Revengeance, Vengeance, Blade Burst, Almagest, Karma | by HP lost |
| 68 | CurrentMPDamage | damage | vanilla | Manaburn | current MP |
| 69 | MissingHPAlt | damage | vanilla | Ascension | by HP lost |
| 70 | - | none | unused | - | no formula in the table |
| 71 | HPDrain | drain | vanilla | Blood Drain, Blood Drain (monster) | % HP drain |
| 72 | ItemRestoreHP | heal | hooked | Potion [item], High Potion [item] | Potion / Hi-Potion: flat + % max HP (PotionHooks) |
| 73 | ItemRestoreMP | heal | hooked | Ether [item], High Ether [item] | Ether / Hi-Ether (PotionHooks) |
| 74 | ItemRestoreAll | heal | unused | - | Elixir slot is now the Saint's Candle (N1) |
| 75 | ItemRevive | heal | vanilla | Phoenix Down [item] | Phoenix Down |
| 76 | MagicHealSimplified | heal | vanilla | Choco Cure (monster), Life Nymph (monster) | monster heals MA x 1-3 |
| 77 | PhysicalHPDrain | drain | vanilla | Bloodfeast (monster), Drain Touch (monster) | % drain |
| 78 | MAYPhysicalFullChain | damage | core | Heaven's Wrath, Ashura, Adamantine Blade, Maelstrom, Celestial Void, Divinity (+29 more) | MA x Y in the core: Cloud, Reis, Heaven line, breaths; monster MA skills MA x 5.5 x 1.0/1.5 (N3) |
| 79 | PhysicalMissingHP | damage | vanilla | Goblin Punch (monster) | by HP lost |
| 80 | PhysicalStatus | status | vanilla | Bewitching Gaze (monster) | physical status |
| 81 | MonsterBuffHealMagicHitStatus | status | vanilla | Choco Esuna (monster), Guardian Nymph (monster), Shell Nymph (monster) | monster status by MA |
| 82 | SelfDestructHPBasedDamage | damage | vanilla | Self-Destruct (monster) | self-destruct by HP |
| 83 | MonsterHPDamageMagicChain | damage | vanilla | Twister, Tri-Breath (monster) | % of HP |
| 84 | MPRestorationMagicBased | heal | vanilla | Magick Nymph (monster) | MP restore MA x Y |
| 85 | PeckPhysicalHitPADrain | status | vanilla | Peck (monster) | PA down |
| 86 | BeamPhysicalHitMADrain | status | vanilla | Beam (monster) | MA down |
| 87 | BequeathBaconSelfSacrifice | utility | vanilla | Bequeath Bacon (monster) | Bequeath Bacon |
| 88 | MalboroSporesMagicHitRecruitment | status | vanilla | Malboro Spores (monster) | Malboro Spores |
| 89 | LevelDrainPhysicalHitLevelSteal | status | vanilla | Level Drain (monster) | Level Drain |
| 90 | DragonSCharmSpeciesGatedStatus | status | vanilla | Dragon's Charm | Dragon's Charm |
| 91 | DragonSGiftSpeciesGatedHPMPGift | heal | vanilla | Dragon's Gift | Dragon's Gift |
| 92 | DragonSMightSpeciesGatedAllStatBoost | buff | vanilla | Dragon's Might | Dragon's Might |
| 93 | DragonSSpeedSpeciesGatedAllBuff | buff | vanilla | Dragon's Speed | Dragon's Speed |
| 94 | TriElementReDispatchesToF30 | damage | vanilla | Dark Whisper (monster) | Dark Whisper: runs formula 30 (MA x (MA + Y) / 2, not in the core) |
| 95 | NanoflareReDispatchesToF30 | damage | unused | - | Nanoflare moved to formula 78 |
| 96 | MagicAveraged | damage | unused | - | no user |
| 97 | MagicBasedBraveModify | status | vanilla | Trepidation, Chicken | Brave change by MA |
| 98 | PhysicalBasedBraveModify | status | vanilla | Dread Gaze (monster) | Brave change |
| 99 | SpeedTimesWeaponPower | damage | core | Throw (Ninja, items), Throw Bombs | Throw: PA x WP (ThrowAim) in the core; bombs by level |
| 100 | JumpDamage | damage | core | Jump (Dragoon) | Jump: spear 1.5 x attack in the core |
| 101 | Physical80HPDrain | drain | unused | - | no user (Infernal Strike moved to 47) |
| 102 | WotLPhysical80MPDrain | drain | unused | - | no user |
| 103 | WotLHolySwordAlias | damage | core | Crushing Blow | Crushing Blow + Dark Knight Brave multiplier |
| 104 | WotLDistanceScaledPhysical | damage | core | Abyssal Blade | Abyssal Blade + Dark Knight multiplier |
| 105 | WotLLevelScaledPhysical | damage | core | Unholy Sacrifice | Unholy Sacrifice + Dark Knight multiplier, halved |
| 106 | ReDispatchChainFormula | damage | vanilla | Barrage | Barrage: re-dispatch to another formula (the weapon's) |
