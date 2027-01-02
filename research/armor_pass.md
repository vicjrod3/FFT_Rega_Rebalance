# P14: armor pass (built 2027-01-02)

Regabond's picks (2027-01-02):
- **A, no HP progression.** HP% doesn't rise by tier. Instead, the first piece of each category found in Chapter 1
  is worse than the rest.
- **B2, -1 Move on every heavy body armor.** The plate armors must be worth that Move.
- **C, yes.** The other low-tier pieces get small traits. The starters stay perk-less.
- Every perk should fit the item's name, material, lore text and look. The table's last column gives the reason
  for each.

## What changed

- **Starters** (x0.8 of their band, no perks). Their HP% had been the band figure; their perks are now removed.

| Starter | HP% | Perks removed |
|---|---|---|
| Leather Helm | 56 -> 45 | - |
| Leather Cap | 40 -> 32 | - |
| Leather Armor | 130 -> 120 (band 150 x 0.8) | - (Move -1 stays, as on all body armor) |
| Clothing | 110 -> 88 | Evasion 10%, magick evasion 6% |
| Hempen Robe | 82 -> 66 | Magick evasion 16% |

  There's no Chapter 1 hair adornment. Shields carry no HP, so they're not in this pass.
- **Body armor band 130 -> 150, to pay for the Move -1.**
  - Plain plate now gives 150%: a Knight-frame unit in plate + helm has 206% on top of its own HP.
    - That's 1.23x the HP of clothing + hat (150%); it was 1.14x.
  - Perks still cost HP as before (x0.92 per perk point), so plate with perks sits at 138-144%.
- **Move -1:** already in the game since 2026-12-31 (GearEffects: body armor -1 Move, the Linen Cuirass exempt; the
  item texts say "Move -1").
  - The logs of 2027-01-01 show it on.
  - If a unit in plate didn't lose Move, please say where you saw it (status screen, move range in battle). A
    screen that reads Move from somewhere else would need its own fix.
- **C:** the Barbut gains Immune: Poison (HP 56 -> 54). The other low-tier non-starters already had one trait each:
  - Plumed Hat: Charm.
  - Red Hood: halves Fire.
  - Linen Cuirass: light, so no Move -1.
  - Chainmail: evasion 5.
  - Leather Clothing: Jump +1.
  - Leather Plate: Poison.
  - Silken Robe: Sleep.

  Bronze Helm and Bronze Armor stay the plain, full-HP picks.
- **Tools:** tools/armor_hp_percent.py (band, STARTER, Barbut), tools/p14_text.py (texts), ItemEvasion.txt, and
  ItemData.xml (Barbut's EquipBonusId 58, the Poison row it shares with Leather Plate).

## Flags for Regabond

1. **Knights, Dragoons and Samurai (Move 3) walk 2 tiles in plate.** This was already so before this pass.
   - If that's too slow, the Linen Cuirass is their Move-3 armor.
   - Or base Move 4 for those three jobs.
2. **Weak perk fits.** I'd keep each of these unless a better fit comes up. Suggestions:
   - Iron Helm (Sleep): "a sturdy iron helm" says nothing about sleep. No better fit found; keep.
   - Plumed Hat (Charm): a plume has no natural power. Proposal: Jump +1 (light and lofty).
   - Plate Mail (halves Earth): no earth in its lore ("special design increases protection"). Proposal: keep, or
     Evasion +5% like Chainmail.
   - Ringmail (Oil): proposal: halves Lightning (the metal rings ground the charge), or keep.
   - Adamant Vest (Immobilize) and Brigandine (Disable): sewn-in plates, no link. No better fit found; keep.
   - Silken Robe (Sleep): silk is soft, not waking. Proposal: immune Poison (the fine weave keeps spores out), or
     keep.
3. **Hempen Robe loses 16% magick evasion.** It was the robe line's highest. The other robes keep theirs.

## Every piece now

| Id | Item | Now (HP% / MP% / perks) | Why the perk fits |
|---|---|---|---|
| 144 | Leather Helm | Max HP +45% | Starter: worse on purpose (x0.8), no perk. |
| 145 | Bronze Helm | Max HP +56% | "An ordinary bronze helm": the plain one, full HP. |
| 146 | Iron Helm | Max HP +54%; Immune: Confuse | Sturdy iron takes the dazing blows (Regabond 2027-01-02, was Sleep). |
| 147 | Barbut | Max HP +54%; Immune: Blind | The T-shaped face opening keeps grit and ink out of the eyes (Regabond 2027-01-02, was Poison). |
| 148 | Mythril Helm | Max HP +52%, Max MP +25%, MA +1 | Mythril is the magick metal: MP and MA. |
| 149 | Golden Helm | Max HP +52%; Grants: Faith (battle start) | Gold ornament, the divine metal: Faith. |
| 150 | Close Helmet | Max HP +54%; Immune: Blind | The faceguard protects the eyes. |
| 151 | Diamond Helm | Max HP +54%; Immune: Confuse | "Magickal jewels": a clear mind. |
| 152 | Platinum Helm | Max HP +54%; Halves: Holy | White platinum, the holy alloy: halves Holy. |
| 153 | Circlet | Max HP +49%, MA +1; Immune: Charm | Jewelled and light: MA, and a charm ward. |
| 154 | Crystal Helm | Max HP +54%; Immune: Stone | Crystal: immune to Stone. |
| 155 | ★ Genji Helm | Max HP +51%, PA +1, MA +1; Immune: Confuse, Berserk (legendary) | Legendary samurai helm: both stats, a steady mind. |
| 156 | ★ Grand Helm | Max HP +62%, Max MP +50%; Immune: Blind, Sleep (legendary) | "May protect from misfortune": Blind and Sleep wards, MP. |
| 157 | Leather Cap | Max HP +32% | Starter: worse on purpose (x0.8), no perk. |
| 158 | Plumed Hat | Max HP +38%; Immune: Charm | A proud plume: charm ward. Weak fit (see flags). |
| 159 | Red Hood | Max HP +38%; Halves: Fire | Deep red dye: halves Fire. |
| 160 | Headgear | Max HP +37%, PA +1 | "Designed with fighters in mind": PA. |
| 161 | Wizard's Hat | Max HP +35%, MA +1; Immune: Toad | Arcane symbol: MA; ward against Toad (a mage's curse). |
| 162 | Green Beret | Max HP +34%, Speed +1 | "Little time to waste": Speed. |
| 163 | Headband | Max HP +35%, PA +1; Immune: Confuse | "Strengthens resolve and might": PA, no Confuse. |
| 164 | Celebrant's Miter | Max HP +32%, MA +2; Immune: Undead | Clergy, "mystical": MA +2, ward against Undead. |
| 165 | Black Cowl | Max HP +37%; Immune: Doom, Undead | Pitch-black cloth: wards against Doom and Undead. |
| 166 | Gold Hairpin | Max HP +38%; Boosts: Holy | Gold: boosts Holy. |
| 167 | Lambent Hat | Max HP +32%, Max MP +25%, Speed +1; Immune: Blind | "Crystals increase agility": Speed; MP. |
| 168 | Thief's Cap | Max HP +29%, Speed +1, Evasion +10%; Immune: Disable, Immobilize | "Increases agility, stimulates the feet": Speed, evasion, no Disable/Immobilize. |
| 169 | Hairband | Max HP +34%; Immune: Confuse, Charm, Berserk, Sleep | Calm mind: mental wards. |
| 170 | Barrette | Max HP +32%; Immune: Poison, Blind, Silence, Toad, Stone | Crimson gem: body wards. |
| 171 | Ribbon | Max HP +24%; Immune: most status ailments | "Mystical energies": most wards. |
| 172 | Leather Armor | Max HP +120%, Move -1 | Starter: worse on purpose (x0.8), no perk. |
| 173 | Linen Cuirass | Max HP +138% | Bronze plate on a woven tunic: light, no Move -1 (its perk). |
| 174 | Bronze Armor | Max HP +150%, Move -1 | "Simple armor": the plain one, full HP. |
| 175 | Chainmail | Max HP +144%, Evasion +5%, Move -1 | Interlocking rings turn glancing blows: evasion 5. |
| 176 | Mythril Armor | Max HP +144%, Max MP +25%, Magic evasion +8%, Move -1 | Mythril, "light and sturdy": MP and magick evasion. |
| 177 | Plate Mail | Max HP +144%, Evasion +5%, Move -1 | Evasion +5% (Regabond 2027-01-02, was Halves Earth). |
| 178 | Golden Armor | Max HP +138%, Move -1; Boosts: Holy; Halves: Dark | Gold: boosts Holy, halves Dark. |
| 179 | Diamond Armor | Max HP +144%, Move -1; Boosts: Earth | Gemstones from the earth: boosts Earth. |
| 180 | Platinum Armor | Max HP +138%, Move -1; Grants: Shell (battle start) | White alloy: Shell. |
| 181 | Carabineer Mail | Max HP +138%, Move -1; Immune: Immobilize; Grants: can't be knocked back | "Withstand the heaviest blows": no knockback, no Immobilize. |
| 182 | Crystal Mail | Max HP +138%, Move -1; Immune: Stone, Doom | Crystal: immune to Stone and Doom. |
| 183 | ★ Genji Armor | Max HP +130%, Max MP +50%, PA +1, MA +1, Move -1; Grants: Regen (battle start); Immune: Doom (legendary) | Legendary: both stats, Regen, MP. |
| 184 | Mirror Mail | Max HP +132%, Move -1; Grants: Reflect | "Reflects magicks": Reflect. |
| 185 | ★ Maximillian | Max HP +144%, Max MP +75%, Move -1; Grants: Protect; Immune: Stop, Slow (legendary) | "Finest materials": Protect, Stop/Slow wards, MP. |
| 186 | Clothing | Max HP +88%, Max MP +10% | Starter: worse on purpose (x0.8), evasion removed. |
| 187 | Leather Clothing | Max HP +106%, Max MP +10%, Jump +1, Evasion +13% | Supple leather: Jump +1, evasion. |
| 188 | Leather Plate | Max HP +106%, Max MP +10%, Evasion +13%; Immune: Poison | Thick leather: no Poison, evasion. |
| 189 | Ringmail | Max HP +110%, Max MP +10%, Evasion +9%, Magic evasion +4% | No perk: plain rings, more HP (Regabond 2027-01-02, was Immune Oil). |
| 190 | Mythril Vest | Max HP +101%, Max MP +25%, MA +1, Evasion +4%, Magic evasion +6% | Mythril plates: MP, MA. |
| 191 | Adamant Vest | Max HP +106%, Max MP +10%, Evasion +11%, Magic evasion +2%; Halves: Earth | Adamant is ore from deep earth (Regabond 2027-01-02, was Immune Immobilize). |
| 192 | Wizard Clothing | Max HP +106%, Max MP +50%, Evasion +3%, Magic evasion +10%; Immune: Silence | Mage's outfit: MP, magick evasion, no Silence. |
| 193 | Brigandine | Max HP +106%, Max MP +10%, Evasion +11%, Magic evasion +6% | A light soldier's jacket built for moving: Evasion 7 -> 11 (Regabond 2027-01-02, was Immune Disable). |
| 194 | Jujitsu Gi | Max HP +101%, Max MP +10%, PA +1, Evasion +10% | Martial arts: PA. |
| 195 | Power Garb | Max HP +92%, Max MP +10%, PA +2, Evasion +4% | "Strength surges": PA +2. |
| 196 | Gaia Gear | Max HP +97%, Max MP +25%, Evasion +4%; Absorbs: Earth; Boosts: Earth | "Power of the earth": absorbs and boosts Earth. |
| 197 | Ninja Gear | Max HP +101%, Max MP +10%, Evasion +7%; Grants: Invisible (battle start) | "Blend into surroundings": Invisible. |
| 198 | Black Garb | Max HP +106%, Max MP +10%, Evasion +8%, Magic evasion +2%; Immune: Stop | "Immune to the passage of time": no Stop. |
| 199 | Rubber Suit | Max HP +101%, Max MP +75%, Evasion +7%; Nullifies: Lightning | "Electrically insulated": nullifies Lightning; MP. |
| 200 | Hempen Robe | Max HP +66%, Max MP +100% | Starter: worse on purpose (x0.8), magick evasion removed. |
| 201 | Silken Robe | Max HP +79%, Max MP +100%, Evasion +4%, Magic evasion +14% | Smooth silk turns spells aside: magic evasion 9 -> 14 (Regabond 2027-01-02, was Immune Sleep). |
| 202 | Wizard's Robe | Max HP +72%, Max MP +100%, MA +1, Evasion +1%, Magic evasion +6%; Immune: Berserk | Covers the body: MA, no Berserk. |
| 203 | Chameleon Robe | Max HP +75%, Max MP +100%, Evasion +2%, Magic evasion +5%; Grants: Invisible (battle start) | "Blessed, shining pigments": Invisible. |
| 204 | White Robe | Max HP +66%, Max MP +100%, MA +1, Magic evasion +1%; Halves: Fire, Ice, Lightning | "Protection against elemental magicks": halves three elements, MA. |
| 205 | Black Robe | Max HP +66%, Max MP +100%, MA +1, Evasion +1%; Boosts: Fire, Ice, Lightning | "Increase elemental magicks": boosts three, MA. |
| 206 | Luminous Robe | Max HP +75%, Max MP +100%, Magic evasion +10%; Halves: Holy, Dark | "Glow faintly with magick": halves Holy and Dark, magick evasion. |
| 207 | ★ Lordly Robe | Max HP +67%, Max MP +120%, MA +1, Magic evasion +5%; Grants: Protect, Shell (legendary) | Legendary noble robe: Protect and Shell, MA. |
| 292 | ★ Vanguard Helm | Max HP +56%, Max MP +50%; Grants: Protect; Immune: Stop (legendary) | Legendary vanguard: Protect, no Stop, MP. |
| 293 | ★ Onion Helm | Max HP +67% (legendary) | Legendary: the Onion Knight's HP. |
| 294 | ★ Acacia Hat | Max HP +35%, Max MP +50%; raises speed and grants immunity to Confusion, Berserk and Charmed. (legendary) | Acacia "keeps the mind clear": Speed, mental wards. |
| 295 | ★ Brass Coronet | Max HP +38%, Max MP +150%; raises magick attack power and grants immunity to Silence. (legendary) | "Sharpens magickal focus": MA, no Silence. |
| 300 | ★ Grand Armor | Max HP +137%, Move -1; grants Reraise and Regen. (legendary) | Legendary: Reraise, Regen. |
| 301 | ★ Onion Armor | Max HP +108%, Move -1; grants Reraise, Regen, Protect and Shell. (legendary) | Legendary: Reraise, Regen, Protect, Shell. |
| 302 | ★ Minerva Bustier | Max HP +79%, Max MP +12%; nullifies damage from fire, lightning, wind and dark and halves damage from ice, earth, water and holy. (legendary) | "Turns aside the elements": element wards. |
| 303 | ★ Mirage Vest | Max HP +116%, Max MP +12%; grants immunity to Stone, Poison and Sleep. (legendary) | "Bends the light": body wards. |
| 304 | ★ Brave Suit | Max HP +100%, Max MP +100%; grants Reraise and Regen. (legendary) | "Fills with courage": Reraise, Regen. |
| 305 | ★ Sage's Robe | Max HP +67%, Max MP +120%; halves damage from all elements. (legendary) | "Wards against every element". |

## Perk fits, round 2 (Regabond 2027-01-02)

**Regabond's verdicts:**
- Plumed Hat keeps Immune Charm ("it's charming").
- **Plate Mail: built.** Halves Earth -> Evasion +5% (ItemEvasion.txt; EquipBonusId 83 -> 0, since row 83 is shared with the Diamond Shield and Bracelet). Perk score stays .5 (like the Chainmail's Evasion +5%), so HP +144% is unchanged.
- Knights, Dragoons and Samurai keep Move 2 in heavy armor.
- Bad fits that need a new perk: Barbut (not Poison), Iron Helm (not Sleep), Ringmail (not Oil, not halves Lightning), Adamant Vest (not Immobilize), Brigandine (not Disable), Silken Robe (not Sleep, not Poison).

**Regabond's picks (2027-01-02), all built:** Barbut A, Iron Helm B, Ringmail B, Adamant Vest A, Brigandine A, Silken Robe A. The per-item table above shows the results.

**The proposals as shown:** two options each.
- Every option uses an existing equip-bonus row or ItemEvasion.txt. No free rows are left.
- "No perk" means perk score .5 -> 0, which is about +4% HP.

| Item | A (recommended) | B | Feasibility |
|---|---|---|---|
| Barbut 147 | Immune Blind: the T-shaped face opening keeps grit and ink out of the eyes. | Immune Confuse: the closed helm takes the dazing blows. | A: row 76 (Close Helmet, Buckler). B: row 50 (Diamond Helm). |
| Iron Helm 146 | No perk: plain, honest iron, the fullest helm HP. | Immune Confuse (if the Barbut takes Blind). | A: text and PERKS only. B: row 50. |
| Ringmail 189 | Immune Poison: the rings turn fangs and stings. | No perk, more HP. | A: row 58 (Leather Plate, Poison Rod). |
| Adamant Vest 191 | Halves Earth: adamant is ore from deep earth. It takes the perk Plate Mail gave up. | No perk, more HP. | A: row 83. Immune Stone was left out because Stone wards belong to the Crystal family (gear_rules.md). |
| Brigandine 193 | Evasion +4% (7 -> 11): a soldier's light jacket of sewn-in plates, built for moving. | No perk, more HP. | A: ItemEvasion.txt. Immune Slow would need a new row (none free). Steal resistance would need new code. |
| Silken Robe 201 | Magick evasion +5% (9 -> 14): the smooth silk turns spells aside. | Immune Silence: a fine mage's robe, like Wizard Clothing. | A: ItemEvasion.txt. B: row 59 (Wizard Clothing). |

Knockback immunity (an idea for the Ringmail): the game has no such item flag, and our code could only block Regabond's own pushes (flails, Heave), not critical hits. Left out.
