"""Story loadouts, Ch1-4 (research/battle_audit.md, Regabond 2026-12-31: "Your ch1-4 revisions look good. Let's use them").

Turns the audit's per-battle picks (the Ch1 list, the locked Ch2 table, the Ch3 table with its revised secondaries, the
Ch1-3 re-review (rev) and the Ch4 table) into one table of ENTD entry edits, written to
src/RegabondMod/StoryLoadoutsData.cs. StoryLoadouts.cs applies them to the battle's 16 entries in memory at battle load
(before any unit is built), so the shipped battle files stay vanilla and Tests\\nostoryloadouts.txt turns it all off.

Unit letters (Knight A, B, ...) are the job's slots in slot order; where the audit names a slot, that slot is used.
Lesson units (385 slots 4 and 6, 411 slot 10, 413 slot 2, 417 slot 6) are never edited. A unit's E3 trophy piece is
left to E3. Every slot is checked against research/data/encounters.tsv (vanilla job) before it is written.
Usage: python -I -X utf8 tools/story_loadouts.py
"""
import csv, os

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
JOB = {'Squire': 74, 'Chemist': 75, 'Knight': 76, 'Archer': 77, 'Monk': 78, 'White Mage': 79, 'Black Mage': 80,
       'Time Mage': 81, 'Summoner': 82, 'Thief': 83, 'Orator': 84, 'Mystic': 85, 'Geomancer': 86, 'Dragoon': 87,
       'Samurai': 88, 'Ninja': 89, 'Arithmetician': 90, 'Performer': 91, 'Mime': 93, 'Dark Knight': 160,
       'Machinist': 0}
SET = {'Fundaments': 5, 'Items': 6, 'Arts of War': 7, 'Aim': 8, 'Martial Arts': 9, 'White Magicks': 10,
       'Black Magicks': 11, 'Time Magicks': 12, 'Summon': 13, 'Steal': 14, 'Speechcraft': 15, 'Mystic Arts': 16,
       'Geomancy': 17, 'Jump': 18, 'Iaido': 19, 'Throw': 20, 'Arithmeticks': 21, 'Bardsong': 22, 'Dance': 23}
ABIL = {'Speed Surge': 424, 'Vigilance': 426, 'Dragonheart': 427, 'Critical Quick': 433, 'Magick Counter': 435,
        'Counter Tackle': 436, 'Absorb MP': 438, 'Gil Snapper': 439, 'Auto-Potion': 441, 'Counter': 442,
        'Mana Shield': 445, 'Parry': 447, 'Reflexes': 449, 'Sticky Fingers': 450, 'Shirahadori': 451,
        "Archer's Bane": 452, 'First Strike': 453, 'Halve MP': 462, 'Attack Boost': 465, 'Arcane Strength': 467,
        'Arcane Defense': 468, 'Concentration': 469, 'Throw Items': 474, 'Safeguard': 475, 'Doublehand': 476,
        'Dual Wield': 477, 'Evasive Stance': 479, 'Swiftspell': 482, 'Guardian': 483, 'Move +1': 486,
        'Move +2': 487, 'Lifefont': 493, 'Encore Step': 508, 'Dread March': 511}
RSM = {424: 'r', 426: 'r', 427: 'r', 433: 'r', 435: 'r', 436: 'r', 438: 'r', 439: 'r', 441: 'r', 442: 'r', 445: 'r',
       447: 'r', 449: 'r', 450: 'r', 451: 'r', 452: 'r', 453: 'r', 462: 'p', 465: 'p', 467: 'p', 468: 'p', 469: 'p',
       474: 'p', 475: 'p', 476: 'p', 477: 'p', 479: 'p', 482: 'p', 483: 'p', 486: 'm', 487: 'm', 493: 'm', 508: 'm',
       511: 'm'}
ITEM = {'Iron Sword': 21, 'Mythril Sword': 22, 'Thunder Rod': 52, 'Flame Rod': 53, "Lamia's Harp": 92,
        'Mythril Spear': 101, 'Mythril Shield': 132, 'Golden Shield': 133, 'Ice Shield': 134, 'Flame Shield': 135,
        'Diamond Shield': 137, 'Bronze Helm': 145, 'Mythril Helm': 148, 'Crystal Helm': 154, "Wizard's Hat": 161,
        'Headband': 163, 'Lambent Hat': 167, 'Crystal Mail': 182, 'Mythril Vest': 190, 'Jujitsu Gi': 194,
        'Power Garb': 195, 'Hempen Robe': 200, "Wizard's Robe": 202, 'White Robe': 204, 'Black Robe': 205,
        'Battle Boots': 208, 'Spiked Boots': 209, 'Germinas Boots': 210, 'Hermes Shoes': 213, 'Power Gauntlets': 215,
        'Magepower Gloves': 217, 'Magick Ring': 221, 'Japa Mala': 226, "Mage's Cloak": 231}
LESSON = {(385, 4), (385, 6), (411, 10), (413, 2), (417, 6)}

def U(slot, job=None, sec=None, *abils, gear=(), was=None):
    return dict(slot=slot, job=job, sec=sec, abils=abils, gear=gear, was=was)

# battle: [units]. "was" = the vanilla job the slot must have (checked).
PLAN = {
    # ---- Chapter 1 (Regabond's list + rev) ----
    389: [U(3, 'Archer', was='Squire', gear=('Battle Boots',)),                       # BA7
          U(4, None, None, 'Evasive Stance', was='Squire')],                          # BA7 (rev): guards when hurt
    385: [U(5, 'White Mage', was='Archer', gear=('Mythril Vest',))],                  # BA8 (slot 5, Regabond)
    386: [U(5, 'Squire', None, 'Evasive Stance', was='Knight', gear=('Bronze Helm',)),  # BA9
          U(4, gear=('Headband',), was='Monk')],
    395: [U(7, 'Archer', was='Thief'),                                                # BA10
          U(5, None, 'Items', was='Thief'),                                           # BA10 (rev)
          U(3, gear=('Mythril Vest',), was='White Mage')],
    399: [U(6, 'Mystic', was='Knight', gear=('Mythril Helm',)),                       # BA11
          U(2, None, 'Items', 'Throw Items', was='Knight'),                           # BA11 (rev): Oil, then fire
          U(3, gear=('Flame Rod',), was='Black Mage')],
    400: [U(4, None, 'Fundaments', 'Counter', was='Monk'),                            # BA12: two different Monks
          U(5, gear=('Headband',), was='Monk')],                                      # the Inner Calm one (its kit)
    401: [U(5, 'Dragoon', was='Knight', gear=('Spiked Boots',)),                      # BA13 Lancer
          U(4, 'Squire', None, 'Evasive Stance', was='Knight'),                       # BA13 Steel Squire
          U(6, None, 'Items', was='Knight'),                                          # BA13 (rev)
          U(9, gear=('Thunder Rod',), was='Black Mage')],
    # ---- Chapter 2 (locked team loadouts + rev) ----
    403: [U(4, None, 'Items', 'Throw Items', was='Archer', gear=('Battle Boots',)),   # (Concentration: one support only)
          U(5, None, 'Aim', 'Speed Surge', was='Archer'),
          U(1, None, 'Arts of War', 'Vigilance', was='Thief'),
          U(6, None, 'Steal', 'Gil Snapper', was='Thief'),
          U(7, None, 'Items', 'Magick Counter', was='Black Mage', gear=('Hempen Robe',)),
          U(8, None, 'Black Magicks', 'Arcane Strength', was='Black Mage', gear=("Wizard's Hat",))],
    405: [U(4, None, 'Fundaments', 'Guardian', was='Knight', gear=('Mythril Shield',)),
          U(8, None, 'Martial Arts', 'Counter', was='Knight', gear=('Headband',)),
          U(5, None, 'Items', 'Throw Items', was='Knight'),
          U(6, None, 'Black Magicks', 'Parry', was='Knight', gear=('Mythril Sword',))],
    407: [U(6, 'Thief', 'Steal', 'Move +1', was='Archer', gear=('Battle Boots',)),
          U(5, None, 'Fundaments', 'Concentration', was='Archer'),
          U(1, None, 'Items', 'Throw Items', was='Knight'),
          U(4, None, 'Arts of War', 'Parry', was='Knight', gear=('Iron Sword',)),
          U(2, None, 'Black Magicks', 'Magick Counter', was='Black Mage'),
          U(3, None, 'White Magicks', 'Arcane Strength', was='Black Mage', gear=('Mythril Vest',))],
    409: [U(7, 'Dragoon', 'Items', 'Counter Tackle', was='Knight', gear=('Spiked Boots',)),
          U(2, None, 'Fundaments', 'Guardian', was='Knight', gear=('Mythril Shield',)),
          U(5, None, 'Black Magicks', 'Magick Counter', was='Summoner', gear=("Wizard's Hat",)),
          U(6, None, 'White Magicks', 'Arcane Defense', was='Summoner'),
          U(3, None, 'Items', 'Throw Items', was='Archer'),
          U(4, None, 'Aim', 'Speed Surge', was='Archer')],
    411: [U(9, 'Geomancer', 'Geomancy', 'Attack Boost', was='Thief', gear=('Headband',)),
          U(2, None, 'Steal', 'Sticky Fingers', was='Thief'),
          U(3, None, 'Items', 'Throw Items', was='Thief', gear=('Battle Boots',)),
          U(5, None, 'Aim', 'Concentration', was='Archer'),
          U(6, None, 'Speechcraft', "Archer's Bane", was='Archer'),                   # BA18 (rev): Speechcraft
          U(7, None, 'Summon', 'Critical Quick', was='Summoner'),
          U(8, None, 'Time Magicks', 'Mana Shield', was='Summoner', gear=('Mythril Vest',))],
    413: [U(6, 'White Mage', 'Black Magicks', 'Arcane Defense', was='Black Mage', gear=("Wizard's Robe",)),
          U(5, None, 'Time Magicks', 'Swiftspell', was='Black Mage', gear=('Mythril Helm',)),
          U(1, None, 'Fundaments', 'Guardian', was='Knight'),
          U(4, None, 'Martial Arts', 'Counter', was='Knight', gear=('Headband',)),
          U(3, None, 'Items', 'Throw Items', was='Archer')],
    414: [U(7, 'White Mage', 'Items', was='Time Mage'),
          U(6, None, 'Time Magicks', 'Swiftspell', was='Time Mage', gear=('Mythril Vest',)),
          U(2, None, 'Fundaments', 'Guardian', was='Knight', gear=('Golden Shield',)),
          U(3, None, 'Arts of War', 'Parry', was='Knight'),
          U(4, None, 'Martial Arts', 'Counter', was='Knight', gear=('Headband',)),
          U(1, None, 'Items', 'Throw Items', was='Archer'),
          U(5, None, 'Aim', 'Concentration', was='Archer')],
    415: [U(5, 'Geomancer', 'Geomancy', 'Attack Boost', was='Knight', gear=('Power Gauntlets',)),
          U(2, 'Mystic', 'Mystic Arts', 'Absorb MP', was='Archer', gear=('Mythril Helm',)),
          U(6, None, 'Items', was='Summoner'),
          U(3, None, 'Martial Arts', 'Counter', was='Knight'),
          U(4, None, 'Fundaments', 'Guardian', was='Knight', gear=('Mythril Shield',)),
          U(1, None, 'Throw', 'Parry', was='Archer')],                                # BA21 (rev): Throw
    # ---- Chapter 3 (table + revised secondaries) ----
    417: [U(4, 'Geomancer', 'Martial Arts', 'Attack Boost', was='Thief', gear=('Power Gauntlets',)),
          U(1, None, 'Speechcraft', 'Sticky Fingers', was='Thief'),
          U(5, None, 'Fundaments', 'Vigilance', was='Thief', gear=('Headband',)),
          U(2, None, 'White Magicks', 'Auto-Potion', was='Chemist'),
          U(3, None, 'Throw', 'Throw Items', was='Chemist', gear=('Germinas Boots',))],   # (Safeguard: one support only)
    420: [U(2, None, 'Time Magicks', 'Mana Shield', was='Knight', gear=('Mythril Sword', 'Mythril Helm')),
          U(3, None, 'Fundaments', 'Guardian', was='Knight', gear=('Golden Shield',)),
          U(5, None, 'Iaido', 'Parry', was='Knight'),
          U(4, None, 'Mystic Arts', 'Counter', was='Monk', gear=('Jujitsu Gi',)),
          U(6, None, 'Items', 'Throw Items', 'Lifefont', was='Monk')],
    422: [U(3, 'Ninja', 'Steal', 'Vigilance', was='Dragoon', gear=('Battle Boots',)),
          U(1, None, 'Fundaments', 'Dragonheart', was='Dragoon', gear=('Mythril Spear',)),
          U(2, None, 'Items', 'Counter Tackle', was='Dragoon'),
          U(5, None, 'Black Magicks', 'Swiftspell', was='Time Mage', gear=("Wizard's Robe",)),
          U(6, None, 'Summon', 'Critical Quick', was='Time Mage'),
          U(4, None, 'Time Magicks', was='Chemist')],
    423: [U(1, 'Geomancer', 'Arts of War', 'Attack Boost', was='Knight', gear=('Power Gauntlets',)),
          U(2, None, 'Martial Arts', 'Parry', was='Knight', gear=('Ice Shield',)),
          U(4, None, 'Items', 'Throw Items', was='Archer'),
          U(5, None, 'Jump', 'Concentration', was='Archer'),
          U(3, None, 'Time Magicks', 'Halve MP', was='Summoner', gear=('Mythril Vest',))],
    424: [U(1, 'Dragoon', 'Items', 'Dragonheart', was='Knight', gear=('Spiked Boots',)),
          U(3, 'White Mage', 'Time Magicks', 'Arcane Defense', was='Archer', gear=("Wizard's Robe",)),
          U(2, None, 'Fundaments', 'Guardian', was='Knight', gear=('Ice Shield',)),
          U(6, None, 'Martial Arts', 'Counter', was='Knight'),
          U(7, None, 'Jump', 'Parry', was='Knight'),
          U(4, None, 'Time Magicks', 'Swiftspell', was='Black Mage', gear=('Magepower Gloves',))],
    426: [U(2, 'Performer', None, 'Encore Step', was='Squire', gear=("Lamia's Harp",)),
          U(0, None, 'Bardsong', 'Counter Tackle', was='Squire', gear=('Headband',)),
          U(7, None, 'Fundaments', 'Guardian', was='Knight'),
          U(1, None, 'Items', 'Throw Items', was='Chemist'),
          U(3, None, 'Black Magicks', was='Chemist'),
          U(4, None, 'Aim', 'Concentration', was='Archer'),
          U(5, None, 'Items', 'Move +2', was='Thief', gear=('Germinas Boots',))],
    428: [U(3, 'Time Mage', 'Arithmeticks', 'Swiftspell', was='Summoner', gear=('Magepower Gloves',)),
          U(2, None, 'Steal', 'Vigilance', was='Ninja'),
          U(4, None, 'Fundaments', 'Counter', was='Ninja', gear=('Headband',)),
          U(6, None, 'Items', 'Move +2', was='Ninja'),
          U(5, None, 'White Magicks', 'Halve MP', was='Summoner', gear=("Wizard's Robe",))],
    430: [U(1, None, 'Time Magicks', 'Swiftspell', was='Black Mage', gear=("Wizard's Robe",)),
          U(3, None, 'Black Magicks', 'Magick Counter', was='Black Mage'),
          U(2, None, 'Black Magicks', 'Mana Shield', was='Time Mage', gear=('Mythril Vest',)),
          U(4, None, 'Time Magicks', 'Arcane Defense', was='Time Mage', gear=("Mage's Cloak",))],
    431: [U(5, 'Samurai', 'Arts of War', 'Doublehand', was='Knight', gear=('Power Gauntlets',)),
          U(4, 'Geomancer', 'Items', 'Attack Boost', was='Archer'),
          U(6, None, 'Fundaments', 'Guardian', was='Knight', gear=('Ice Shield',)),
          U(7, None, 'Martial Arts', 'Counter', was='Knight'),
          U(8, None, 'Time Magicks', 'Parry', was='Knight'),
          U(2, None, 'Items', 'Throw Items', was='Archer', gear=('Germinas Boots',)),
          U(3, None, 'Geomancy', 'Concentration', was='Archer')],
    # ---- Chapter 4 (team loadouts) ----
    442: [U(0, 'Samurai', None, 'Doublehand', 'Shirahadori', was='Knight', gear=('Power Garb',)),
          U(4, None, 'Fundaments', 'Dragonheart', was='Dragoon', gear=('Mythril Spear',)),
          U(5, None, 'Items', 'Throw Items', was='Dragoon'),
          U(1, None, None, 'Swiftspell', was='Black Mage', gear=('Black Robe',)),
          U(3, None, 'Time Magicks', 'Mana Shield', was='Black Mage'),
          U(2, None, None, "Archer's Bane", was='Archer')],
    443: [U(1, 'Performer', None, 'Encore Step', was='Summoner', gear=("Lamia's Harp",)),
          U(5, None, 'Fundaments', 'First Strike', was='Ninja', gear=('Germinas Boots',)),
          U(4, None, 'Time Magicks', 'Halve MP', was='Summoner', gear=('Black Robe',)),
          U(2, None, 'Items', 'Throw Items', was='Archer'),
          U(3, None, None, 'Concentration', was='Archer')],
    445: [U(6, 'Geomancer', None, 'Attack Boost', was='Knight'),
          U(3, 'White Mage', 'Time Magicks', 'Arcane Defense', was='Mystic', gear=('White Robe',)),
          U(2, None, None, 'Absorb MP', was='Mystic', gear=('Japa Mala',)),
          U(4, None, 'Fundaments', 'Guardian', was='Knight', gear=('Diamond Shield',)),
          U(5, None, 'Martial Arts', 'Counter', was='Knight')],
    447: [U(2, 'Chemist', None, 'Auto-Potion', was='Knight', gear=('Germinas Boots',)),
          U(1, None, 'Fundaments', 'Guardian', was='Knight', gear=('Flame Shield',)),
          U(6, None, None, 'Counter', was='Machinist'),
          U(7, None, 'Items', was='Machinist'),
          U(4, None, 'Items', 'Throw Items', was='Archer'),
          U(5, None, None, "Archer's Bane", was='Archer'),
          U(3, None, None, 'Swiftspell', was='Black Mage', gear=('Flame Rod',))],
    448: [U(2, 'Arithmetician', was='Knight', gear=("Mage's Cloak",)),
          U(0, None, 'Fundaments', 'Guardian', was='Knight'),
          U(1, None, None, 'Parry', was='Knight'),
          U(5, None, 'Steal', 'Reflexes', was='Ninja', gear=('Battle Boots',)),
          U(6, None, 'Martial Arts', 'Move +2', was='Thief', gear=('Headband',)),
          U(3, None, 'Items', 'Throw Items', was='Archer'),
          U(4, None, None, 'Concentration', was='Archer')],
    449: [U(1, None, 'Fundaments', 'Doublehand', was='Dragoon', gear=('Power Garb',)),
          U(2, None, 'Items', 'Dragonheart', was='Dragoon'),
          U(4, None, 'Time Magicks', 'Swiftspell', was='Summoner', gear=('Black Robe',)),
          U(5, None, None, 'Counter', 'Lifefont', was='Monk'),
          U(3, None, 'Items', 'Throw Items', was='Archer'),
          U(0, None, None, "Archer's Bane", was='Archer')],
    450: [U(6, 'Chemist', None, 'Auto-Potion', was='Knight'),
          U(7, 'Samurai', None, 'Doublehand', 'Shirahadori', was='Knight', gear=('Power Garb',)),
          U(2, None, 'Martial Arts', 'Counter', was='Knight'),
          U(3, None, 'Fundaments', 'Guardian', was='Knight', gear=('Flame Shield',)),
          U(4, None, None, 'Swiftspell', was='Black Mage', gear=('Flame Rod',)),
          U(5, None, 'Time Magicks', 'Mana Shield', was='Black Mage'),
          U(0, None, 'Items', 'Throw Items', was='Archer'),
          U(1, None, None, 'Concentration', was='Archer')],
    452: [U(3, 'Performer', None, 'Encore Step', was='Archer', gear=("Lamia's Harp",)),
          U(2, 'Mime', was='Thief'),
          U(0, None, 'Steal', 'Reflexes', was='Ninja', gear=('Germinas Boots',)),
          U(1, None, None, 'Vigilance', was='Thief', gear=('Hermes Shoes',)),
          U(4, None, 'Items', 'Throw Items', was='Archer'),
          U(5, None, None, 'Concentration', was='Archer')],
    453: [U(1, None, 'Fundaments', "Archer's Bane", was='Archer'),
          U(2, None, 'Items', 'Throw Items', was='Archer'),
          U(0, None, 'Time Magicks', was='Mystic', gear=('Japa Mala',)),
          U(3, None, None, 'Halve MP', was='Summoner', gear=('Black Robe',))],
    435: [U(1, 'Dark Knight', None, 'Doublehand', 'Dread March', was='Knight', gear=('Crystal Mail',)),
          U(6, 'Performer', None, was='Archer', gear=("Lamia's Harp",)),
          U(4, None, 'Fundaments', 'Shirahadori', was='Monk', gear=('Power Garb',)),
          U(5, None, None, 'Counter', was='Monk'),
          U(2, None, 'Martial Arts', 'Doublehand', was='Knight'),
          U(3, None, None, 'Parry', was='Knight')],
    436: [U(3, 'Geomancer', None, 'Attack Boost', was='Summoner'),
          U(1, None, 'Time Magicks', 'Swiftspell', was='Black Mage', gear=('Lambent Hat',)),
          U(2, None, None, 'Magick Counter', was='Black Mage'),
          U(4, None, 'White Magicks', 'Mana Shield', was='Time Mage', gear=('Black Robe',)),
          U(5, None, None, 'Halve MP', was='Summoner', gear=('Magick Ring',))],
    438: [U(1, 'Mime', was='Time Mage'),
          U(2, None, None, 'Swiftspell', was='Time Mage', gear=('Black Robe',)),
          U(5, None, 'Fundaments', 'Guardian', was='Samurai', gear=('Crystal Helm',)),
          U(6, None, None, 'Doublehand', was='Samurai'),
          U(3, None, 'Steal', 'Reflexes', was='Ninja'),
          U(4, None, None, 'Dual Wield', was='Ninja', gear=('Hermes Shoes',))],
    439: [U(1, None, 'White Magicks', 'Auto-Potion', was='Chemist', gear=('Germinas Boots',))],
    457: [U(2, 'Ninja', None, 'Dual Wield', 'Reflexes', was='Knight', gear=('Hermes Shoes',)),
          U(3, None, 'Fundaments', 'Guardian', was='Knight', gear=('Diamond Shield',))],
    459: [U(3, 'Dragoon', None, 'Dragonheart', was='Knight', gear=('Germinas Boots',)),
          U(5, 'Samurai', None, 'Doublehand', was='Knight', gear=('Power Garb',)),
          U(2, None, 'Fundaments', 'Guardian', was='Knight', gear=('Diamond Shield',)),
          U(4, None, 'Martial Arts', 'Counter', was='Knight'),
          U(6, None, None, 'Parry', was='Knight')],
    460: [U(5, 'Performer', None, was='Orator', gear=("Lamia's Harp",)),
          U(3, 'Mime', was='Geomancer'),
          U(4, None, None, 'Mana Shield', was='Orator'),
          U(2, None, None, 'Attack Boost', was='Geomancer'),
          U(0, None, 'Time Magicks', 'Swiftspell', was='White Mage', gear=('White Robe',)),
          U(1, None, None, 'Halve MP', was='Summoner', gear=('Magick Ring',))],
}

def slot_of(item):
    return 0x15 if item < 128 else 0x16 if item < 144 else 0x12 if item < 172 else 0x13 if item < 208 else 0x14

def main():
    rows = list(csv.DictReader(open(os.path.join(REPO, 'research', 'data', 'encounters.tsv'), encoding='utf8'), delimiter='\t'))
    vjob = {(int(r['battle']), int(r['slot'])): (r['job_name'], r['team']) for r in rows}
    out, exp, n = [], [], 0
    vid = {(int(r['battle']), int(r['slot'])): int(r['job']) for r in rows}
    for b, units in PLAN.items():
        for u in units:
            s = u['slot']
            assert (b, s) not in LESSON, (b, s)
            name, team = vjob.get((b, s), ('?', '?'))
            assert team == 'enemy' and name == u['was'], (b, s, name, team, u['was'])
            exp.append(f'        ({b}, {s}, {vid[(b, s)]}),')
            ed = []
            if u['job']: ed.append((0x0A, JOB[u['job']]))
            if u['sec']: ed.append((0x0B, SET[u['sec']]))
            for a in u['abils']:
                aid = ABIL[a]; ed.append(({'r': 0x0C, 'p': 0x0E, 'm': 0x10}[RSM[aid]], aid))
            for g in u['gear']:
                ed.append((slot_of(ITEM[g]), ITEM[g]))
            fields = [x[0] for x in ed]
            assert len(fields) == len(set(fields)), (b, s, ed)
            for off, v in ed:
                out.append(f'        ({b}, {s}, 0x{off:02X}, {v}),')
                n += 1
    cs = ('// Generated by tools/story_loadouts.py (research/battle_audit.md Ch1-4 loadouts, Regabond 2026-12-31). Do not edit.\n'
          'namespace FFT.Regabonds.Rebalance;\n\ninternal static partial class StoryLoadouts\n{\n'
          '    /// <summary>(battle, entry slot, entry byte offset, value): offsets 0x0C / 0x0E / 0x10 are 16-bit abilities; job\n'
          '    /// 160 (Dark Knight) falls back to Samurai without WotL Restoration.</summary>\n'
          '    private static readonly (int Battle, int Slot, int Offset, int Value)[] Edits =\n    {\n'
          + '\n'.join(out) + '\n    };\n\n'
          '    /// <summary>(battle, slot, vanilla job): an edit is applied only while the slot holds this job.</summary>\n'
          '    private static readonly (int Battle, int Slot, int Job)[] Expected =\n    {\n'
          + '\n'.join(exp) + '\n    };\n}\n')
    open(os.path.join(REPO, 'src', 'RegabondMod', 'StoryLoadoutsData.cs'), 'w', encoding='utf8', newline='\n').write(cs)
    print(f'{n} edits, {sum(len(v) for v in PLAN.values())} units, {len(PLAN)} battles')

if __name__ == '__main__':
    main()
