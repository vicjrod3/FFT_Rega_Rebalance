# Standing gear rules

*(Regabond's decisions; every new gear proposal is checked against these before it is shown)*

| Rule | What it says | Since | Where |
|---|---|---|---|
| Flat gear | No progression in power by chapter. Items differ in identity, not tier, apart from Early / Normal / Legendary. | 2026-12-29 | research/bland_items.md |
| Chapters introduce mechanics | Chapters only introduce mechanics and the jobs you can expect. A defensive trait arrives in the chapter where enemies start using that threat, so there's no KO protection early. | 2026-12-30 | research/shields_cloaks.md |
| Value budget: shields, cloaks, clothes, robes | Each item has an evasion budget; traits cost points; stronger traits mean less evasion; the total is not the same for every item. Shield 50 (6 per point, floor 14), cloak 40 (5, floor 10), clothes and robes 16 (3, floor 0); Legendary +10 (+5 body). | 2026-12-30 | tools/shields_cloaks.py |
| Mythril family | Magick-related, each piece its own way. Not all MA +1: MA +1 on the Mythril Sword, Bow, Vest and Helm; Silence on the Knife and Shield; magic evasion on the Armor. | 2026-12-30 | research/bland_items.md |
| Gold family | Faith up, Dark resist, Holy boost. Golden Shield halves Dark, Helm gives Faith at battle start, Hairpin boosts Holy, Armor boosts Holy and halves Dark, Staff halves and boosts Holy and casts Holy, Axe has Holy attacks. | 2026-12-30 | tools/gear_families.py |
| Other families | Platinum = anti-magic (Shell, Silence), Crystal = Stone ward (Crystal Mail: immune Stone and Doom), Diamond = Protect. | 2026-12-30 | research/shields_cloaks.md |
| Stacking caps | The best gear combination gives at most PA +5, MA +7 and Speed +3. tools/stacking_audit.py must stay under them. | 2026-12-31 | research/stat_stacking.md |
| Speed from weapons | Knives and the Ninja Blade give Speed +1 once, in code. Flails, the Giant's Axe and the Iron Sword give Speed -1. | 2026-12-31 | GearEffects.cs |
| Knives | WP 3: partly utility. | 2026-12-30 | research/DECISIONS_FOR_REVIEW.md |
| Knight swords | Two-handed only (no shield, no dual wield), WP 8: about 4.0 hits to KO a same-level Squire. That's a little above a sword with Doublehand (5 x 1.5 = 7.5). | 2026-12-31 | research/handedness_notes.md |
| Two-handed only | Axes, bows, fell swords, flails and knight swords. Doublehand gives them no bonus: they don't have the "may be held in both hands" flag. | 2026-12-31 | research/handedness_notes.md |
| No dual wield | The MA +2/+3 weapons, the Materia Blades and the Iron Sword can't be dual-wielded, so MA and PA stacking stays under the caps. | 2026-12-31 | research/handedness.md |
| Doublehand | x1.5 on weapons that may be held in both hands. | 2.10 | WeaponHooks.cs |
| Genji pieces | Each piece has its own bonus on Elmdor's theme (the undying vampire lord, a samurai), no set bonus. The Gloves grant Dual Wield; their PA +2 / MA +2 is split over the Helm and the Armor (none on the Shield: the caps). Legendary tier, not sold: all four are awarded when Elmdor is beaten at Limberry Castle Keep, where he has Safeguard. | 2026-12-31 | tools/bland_build.py |
| Onion set | Onion Knight only (game lock). Legendary tier, a bit above flat: sword WP 7, shield 40/40, helm HP 20, armour HP 44 (since 2027-01-02 as percents: helm 67%, armour 94%). | 2026-12-30 | research/bland_items.md |
| Unique characters | Each keeps their signature weapon class in any job (Mustadio guns, Agrias/Meliadoul/Orlandeau swords and knight swords, Cloud every sword type, and so on). | 2026-12-30 | SignatureGear.cs |
| Bonus rows | Rows 0-84 are the game's; WotL Restoration's 85-105 are its items; 106-254 are free for new bonuses (WotL Restoration's header). A row shared by items is never edited for one of them. | 2026-12-31 | tools/bland_build.py |
| Category themes | Every item of a category shares its category's theme so players can learn it once: the scaling stat (all rods and staves MA, all knight swords and katanas PA and Brave, all guns and crossbows Level, and so on), and descriptions state that theme with the same words across the category. An item that breaks its theme is listed for a pick, not changed quietly. | 2027-01-02 | Regabond's call (P11) |
| Armor HP is a percent | Every helm, hat, hair adornment, armor, clothing and robe adds its HP as a percent of the wearer's HP before gear (summed, applied once). Bands: helm 56, hat 40, hair 40, armor 150 (130 until P14: pays for body armor's Move -1), clothing 110, robe 82, so the plain heavy set is x3.06 (gear 67% of max HP), clothing + hat x2.5 (60%), robe + hat x2.22 (55%). Legendary x1.2. Perks cost HP: x max(0.6, 1 - 0.08 x perk score). Perk score: PA/MA +1 = 1 per point, Speed +1 = 2, Jump +1 = 0.5, off-theme evasion 0.5, each status immunity 0.5 (Ribbon 5), battle-start status 1, always-on status 1.5, element halve/boost 0.5 each, absorb/null 1, no Move -1 on armor 1. Move -1 on armor, evasion on clothing and robes, and MP are theme, not perks. Job HP multipliers and growth were cut so totals match the flat version at every level. | 2027-01-02 | ArmorHp.cs, tools/armor_hp_percent.py |
| Chapter 1 starters | The first piece of each category (Leather Helm, Leather Cap, Leather Armor, Clothing, Hempen Robe) is x0.8 of its band with no perks; no HP progression by tier otherwise (P14). Perks must fit the item's name, material, lore and look. | 2027-01-02 | research/armor_pass.md |
| Heavy armor uses a knight frame | Heavy armor and helms take their percent of a knight frame, not the wearer's own HP: the unit's raw HP on the Knight's multiplier (88), counted 75% of the way up from its own HP when that is lower. A Black Mage in plain heavy armor + helm sits at about 80% of a Knight, as with vanilla's flat armor. Clothing, hats and robes use the wearer's own HP. | 2027-01-02 | ArmorHp.cs (Regabond's pick: match vanilla, about 80%) |
| Job magick evasion | The magick check's class slot (0 in the game) holds a per-job value from JobMagickEvasion.txt: every side, evadable abilities only, statuses clear it, cap 80. Shown in the status screen's job M-Ev cell. All 0 until the list in research/job_magick_evasion.md is approved. | 2027-01-02 | EvasionHooks.cs, JobMEvDisplay.cs |
| Armor MP is a percent | Same as HP, bands reversed: robe 100% of pre-gear MP (legendary 120), clothing 10%, armor, helms, hats and hair 0. MP-themed pieces (today's flat MP / 40, the pre-gear MP of a Lv20 caster): Mythril Helm/Armor/Vest and Lambent Hat 25, Gaia Gear 25, Wizard Clothing, Grand Helm, Genji Armor, Vanguard Helm and Acacia Hat 50, Maximillian and Rubber Suit 75, Brave Suit 100, Brass Coronet 150. Job MP unchanged. | 2027-01-02 | ArmorHp.cs, tools/armor_hp_percent.py |

## Theme breaks (found 2027-01-02; Regabond's picks the same day)

- **Swords (PA):** Coral Sword and Icebrand keep PA and MA ((PA+MA)/2 in code) as a stated **spellblade** sub-theme:
  magick-infused swords. Their Scaling line reads "PA and MA (spellblade)". Built (tools/theme_text_pass.py).
- **Cloths (PA and MA):** the game's cloth stat is (PA+MA)/2 (Formula_WeaponAB, category 18; the damage core keeps
  it), which is what we want. The text said PA; it now says PA and MA. Built.
- **Harps (PA and MA):** Faerie Harp heals and scales on MA: a stated exception, "the one healing harp". Built.
- **Staves (MA):** Zeus Mace drops its PA +1 and gets nothing in its place (Regabond's pick): it keeps its
  Lightning boost, half Lightning and Thundara on hit. Its text no longer speaks of the wielder's might. Built.
- **Throwing stars:** every star shows its Attack Power line; Yagyu Darkrood got "Attack Power: 8". Built.
- **Guns:** Stoneshooter's self-Immobilize is a stated exception, the price of the strongest gun. Built.
