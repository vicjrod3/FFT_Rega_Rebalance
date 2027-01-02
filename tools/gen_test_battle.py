"""Test battle (Tests\\testbattle.txt, 2.11.1): every Mandalia Plains random battle gets a fixed set of enemies that
trigger the reactions and effects still untested. Built as the game's own OverrideEntryData table (vanilla rows kept,
rows for encounters 157-168 added or replaced), written to Options/TestBattle/; the DLL copies it into
FFTIVC/data/enhanced/nxd only while the test file exists (restart the game once after creating or deleting it).

Units go into each battle's always-present slots first, then its random slots, in this order:
  Red Dragon (Dragonheart, innate), Knight with First Strike, Archer with Archer's Bane, White Mage with Mana Shield,
  Chemist with Auto-Potion, Monk with Cup of Life, Knight with Soulbind, two Lv1 Goblins (die fast: crystals),
  Dragon (Dragonheart).
Usage: python -I -X utf8 tools/gen_test_battle.py <FF16Tools.CLI.exe> <vanilla overrideentrydata.nxd> <Mod Studio dir> <work dir> [2]
"""
import os, shutil, sqlite3, subprocess, sys

TOOL, VAN, STUDIO, WORK = sys.argv[1:5]
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, 'FFT.Regabonds.Rebalance', 'Options', 'TestBattle', 'FFTIVC', 'data', 'enhanced', 'nxd')
ENCOUNTERS = list(range(157, 169))  # North, South, West 1-4 (155 "South 5" has scripted Chocobos)
MALE, FEMALE, MONSTER = 128, 129, 130
UNITS = [  # (label, sprite set, job, reaction or -1, level or -1)
    ('Red Dragon', MONSTER, 138, -1, -1),
    ('Knight / First Strike', MALE, 76, 453, -1),
    ("Archer / Archer's Bane", MALE, 77, 452, -1),
    ('White Mage / Mana Shield', FEMALE, 79, 445, -1),
    ('Chemist / Auto-Potion', MALE, 75, 441, -1),
    ('Monk / Cup of Life', MALE, 78, 444, -1),
    ('Knight / Soulbind', FEMALE, 76, 446, -1),
    ('Goblin Lv1', MONSTER, 97, -1, 1),
    ('Goblin Lv1', MONSTER, 97, -1, 1),
    ('Dragon', MONSTER, 136, -1, -1),
]
# Set 2 (2027-01-02, pass "2" as a fifth argument): the checks the 2027-01-02 run couldn't reach - Choco Meteor (Red
# Chocobo), Heave (Behemoth), Spark (Exploder), the Dark Knight command's low Faith, Archer's Bane against a gun.
UNITS2 = [
    ('Red Chocobo', MONSTER, 96, -1, -1),
    ('Dark Knight', MALE, 160, -1, -1),
    ("Archer / Archer's Bane", MALE, 77, 452, -1),
    ('Behemoth', MONSTER, 133, -1, -1),
    ('Exploder', MONSTER, 102, -1, -1),
    ('Dark Knight', FEMALE, 160, -1, -1),
    ('Red Chocobo', MONSTER, 96, -1, -1),
    ('Behemoth', MONSTER, 133, -1, -1),
    ('Exploder', MONSTER, 102, -1, -1),
]
if len(sys.argv) > 5 and sys.argv[5] == '2': UNITS = UNITS2


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


sys.path.insert(0, STUDIO)
from mod_studio.entd import EntdTables  # GPL-3 reader of the game's ENTD files (read-only)
entd = EntdTables.from_folder(os.path.join(STUDIO, 'local_data', 'UnpackedGame'))

d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
shutil.copy(VAN, d)
db = os.path.join(WORK, 'oe.sqlite')
if os.path.exists(db): os.remove(db)
run('nxd-to-sqlite', '-i', d, '-o', db)
c = sqlite3.connect(db)
cols = [r[1] for r in c.execute('pragma table_info("OverrideEntryData")')]
template = dict(zip(cols, c.execute('select * from OverrideEntryData where Key=83 and Key2=10').fetchone()))
plan = []
for k in ENCOUNTERS:
    slots = [(s, entd.unit_at(k, s)) for s in range(16)]
    slots = [(s, u.values) for s, u in slots if u and u.occupied and u.values.get('main_job')]
    # 2.11.2: a slot's monster/male/female flag and its gear (0 = none on monster slots, 254 = by level on human
    # slots) can't be changed by an override, so humans go only into human slots and monsters into monster slots.
    # A human keeps the slot's own sprite set (gender) and prefers a slot whose original job is its own job (the
    # battle may load the slot's original job graphics: 2.11.1 Knights in other slots looked like Archers).
    free = {s: v for s, v in slots}
    for label, sprite, job, reaction, level in UNITS:
        human = sprite != MONSTER
        cands = [s for s, v in free.items() if (not v.get('monster')) == human]
        if not cands: continue
        cands.sort(key=lambda s: (free[s]['main_job'] != job, not free[s].get('always_present'), s))
        s0 = cands[0]; v = free.pop(s0)
        row = dict(template, Key=k, Key2=s0, Spriteset=0 if human else sprite, MainJob=job, Reaction=reaction, Level=level)
        c.execute('delete from OverrideEntryData where Key=? and Key2=?', (k, s0))
        c.execute(f'insert into OverrideEntryData ({",".join(chr(34)+x+chr(34) for x in cols)}) values ({",".join("?"*len(cols))})',
                  [row[x] for x in cols])
        plan.append((k, s0, label, 'always' if v.get('always_present') else 'random', 'same job' if v['main_job'] == job else ''))
c.commit(); c.close()
out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
run('sqlite-to-nxd', '-i', db, '-o', out)
os.makedirs(OUT, exist_ok=True)
shutil.copy(os.path.join(out, 'overrideentrydata.nxd'), OUT)
for p in plan: print(*p)
print(len(plan), 'rows for', len(ENCOUNTERS), 'encounters ->', OUT)
