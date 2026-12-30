# Defend as an action for every job (Regabond's to-do)

Research only, nothing built. Sources: our own tables (Ability-en, AbilityData), the mod's code and the game exe (read-only).

## What the game already has

- **Evasive Stance (support 479)** is the old "Defend". Its text in the game: "Adds the Evasive Stance command, which greatly increases the unit's physical and magickal parry and evasion rates until its next turn."
  - It's a support ability that adds a battle command beside Attack, the same way Reequip (480) adds Reequip.
  - The mod already lowers its JP cost to 20 (the "Evasive Stance / Aim +20 JP cost" option; OptionFiles ReplacedAbilities 413 and 479).
- **Vigilance (reaction 426)** puts the unit into that same stance when it takes a physical hit.
- In battle the support bits sit in unit bytes +0x96 to +0x9A. They run in order from Brawler (472) = +0x9A 0x20 and Safeguard (475) = +0x9A 0x04. That puts Evasive Stance at **+0x9B 0x40** and Reequip at +0x9B 0x20. Not checked yet: where the menu reads that bit.
- I found no other Defend row in the ability tables. The AI already knows how to use Evasive Stance.
- Stand Fast (Knight, our id 226) is a brace with an aura: no knockback while braced, and Brave +10 next to the Knight. Defend shouldn't copy it.

## Options

| # | What | Effort | Risk |
|---|------|--------|------|
| D1 | **Every unit has Evasive Stance.** Hook the place where the battle menu and the AI check +0x9B & 0x40 so it always reads as set. The command then shows for every job, and the game's own stance, animation and AI use all come with it. The support slot is freed, so 479 can be dropped from shops and learn lists or left as a no-op. | Small to medium (find the bit test) | Low: game logic, no new menu |
| D2 | **Data only:** add 479 to each job's innate abilities (JobData InnateAbilityId1-4). There's no code, but many generic jobs already use their innate slots (Reequip, Throw Items, Parry, our innates), so not every job has room. | Small | Medium: slot clashes per job; special jobs differ |
| D3 | **Wait = Defend:** a unit that ends its turn without acting gets the stance until its next turn. No command and no slot; the AI benefits automatically. Uses the existing turn-end (Acted flag) and turn-start hooks. | Small | Low, but it's invisible: players won't know unless the text says so |
| D4 | **A new command next to Attack and Wait.** Means UI and menu work, plus AI flags. | Large | High |

On what Defend should do, on top of any of D1-D3:
- E1: keep the game's stance as is (parry and evasion up until the next turn).
- E2: also take 25% less damage until the next turn, in the damage core (one check on the target's stance flag). Our damage is now flat and doesn't rely on evasion, so a stance that only raises evasion does less than it used to.
- E3: Brave stacks: defending counts as "holding ground", so no Brave loss from being "isolated near an enemy" while in the stance. Stand Fast's aura still stacks with it.

I'd go with **D1 + E2**: every unit gets the game's own Defend command, plus a damage cut that works with the new flat damage. D3 is the fallback if the bit test is hard to hook.

## Questions for Regabond
1. D1 (a command for every unit), D2 (innate where there's room), D3 (Wait = Defend) or D4?
2. The effect: E1 only, E1 + E2 (25% less damage), and/or E3 (Brave stacks)?
