"""Core build step 2 (3.0 core, 2026-12-29): spell powers (Y) for the one damage core.

The DLL (DamageCore.cs) scales formula 8 (damage magic) and 12 (healing magic) by 0.65 x spread, like weapons.
The proposal (balance/Regabond_balance_results_2026-12-28.xlsx, Spells tab) sets the tier powers:
tier 1 = 9, tier 2 = 14, tier 3 = 18 (tier 4 = 24, same steps); heals about 1.2 x the damage tier.
Every other formula-8 spell keeps its vanilla power x 0.65 (tier 1 is vanilla 14 -> 9, the same factor).

These powers are for the default spell power option (x1.3). The x1.0 option keeps its meaning: damage spells at
1 / 1.3 of the default. Heals were never part of that option and are the same in both.

Writes an explicit Y into all four Options/Spells copies and the base copy (= x1.3_Regabond). Idempotent: the
vanilla Y comes from wiki/data.json (Regabond's effective values) and the x1.3 rows, never from the file being written.
Usage: python -I -X utf8 tools/core_step2_spells.py <FF16Tools.CLI.exe> <work dir>
"""
import json, os, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
NXD = os.path.join('FFTIVC', 'data', 'enhanced', 'nxd', 'overrideabilityactiondata.nxd')
TABLE = 'OverrideAbilityActionData'

# S2 (Regabond 2026-12-30, "spells may need a bit more damage, particularly the lower tier ones"): 12 / 17 / 20 / 25
TIER = {16: 12, 20: 12, 24: 12, 17: 17, 21: 17, 25: 17, 18: 20, 22: 20, 26: 20, 19: 25, 23: 25, 27: 25}
HEAL = {1: 11, 2: 17, 3: 22, 4: 29}          # Cure, Cura, Curaga, Curaja: 1.2 x the damage tier
HEAL_FACTOR = 11 / 14                         # other formula-12 heals (Moogle, Faerie): Cure's vanilla 14 -> 11
SCALE = 0.65                                  # other formula-8 spells: vanilla x 0.65
OPTION_FACTOR = 1.3


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def load(path):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    shutil.copy(path, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    return db


def save(db, path):
    out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
    run('sqlite-to-nxd', '-i', db, '-o', out)
    shutil.copy(os.path.join(out, os.path.basename(path)), path)


wiki = {a['id']: a for a in json.load(open(os.path.join(ROOT, 'wiki', 'data.json'), encoding='utf-8'))['abilities']}
x13 = os.path.join(MOD, 'Options', 'Spells', 'x1.3_Regabond', NXD)
c = sqlite3.connect(load(x13))
x13y = dict(c.execute(f'select Key, Y from "{TABLE}"'))
c.close()

# vanilla Y: the x1.3 copy's own value / 1.3 where it sets one (those rows were vanilla x 1.3), else the effective value
# Already-converted rows are recognised by the marker file so a second run doesn't divide twice.
marker = os.path.join(ROOT, 'balance', 'core_step2_vanilla_y.json')
if os.path.exists(marker):
    vanilla = {int(k): v for k, v in json.load(open(marker)).items()}
else:
    vanilla = {}
    for i, a in wiki.items():
        if a.get('formula') not in (8, 12) or i not in x13y: continue
        y = x13y[i]
        vanilla[i] = round(y / OPTION_FACTOR) if (y != -1 and a['formula'] == 8) else a['y']
    json.dump(vanilla, open(marker, 'w'), indent=1, sort_keys=True)

design = {}
for i, v in vanilla.items():
    f = wiki[i]['formula']
    if f == 12: design[i] = HEAL.get(i, max(1, round(v * HEAL_FACTOR)))
    else: design[i] = TIER.get(i, max(1, round(v * SCALE)))


def y_for(copy, i):
    if copy.startswith('x1.0') and wiki[i]['formula'] == 8:
        return max(1, round(design[i] / OPTION_FACTOR))
    return design[i]


targets = [(cp, os.path.join(MOD, 'Options', 'Spells', cp, NXD)) for cp in ('x1.0_Regabond', 'x1.0_Vanilla', 'x1.3_Regabond', 'x1.3_Vanilla')]
targets.append(('x1.3_Regabond', os.path.join(MOD, NXD)))
for cp, path in targets:
    db = load(path); c = sqlite3.connect(db); n = 0
    for i in sorted(design):
        y = y_for(cp, i)
        old = c.execute(f'select Y from "{TABLE}" where Key=?', (i,)).fetchone()
        if old and old[0] != y:
            c.execute(f'update "{TABLE}" set Y=? where Key=?', (y, i)); n += 1
    c.commit(); c.close()
    if n: save(db, path)
    print(f'{n:3} row(s): {os.path.relpath(path, MOD)}')
print('design (x1.3 default):', ', '.join(f"{i} {wiki[i]['name']} {vanilla[i]}->{design[i]}" for i in sorted(design)))
