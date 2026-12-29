"""Core build step 4 (2.36.0): gear-effect text, now that the effects are defaults.
Flails with Rush: "On hit: 50% casts Rush" -> "On hit: 40% knockback"; every flail: Speed -1. Knives: Speed +1.
Body armor ("Armor" category): Move -1. Range lines: guns 7, crossbows 3. The Equipped line gets the entry (a new Equipped line after On hit, or after the
first line, when there is none). Edits every item.en.nxd. Idempotent.
Usage: python -I -X utf8 tools/core_step4_text.py <FF16Tools.CLI.exe> <work dir>
"""
import csv, glob, os, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
EQ, HIT = '<color=151>Equipped:</color> ', '<color=151>On hit:</color> '
rows = list(csv.DictReader(open(os.path.join(ROOT, 'balance', 'equipment_audit.csv'), encoding='utf-8-sig')))
ADD = {}
for r in rows:
    i = int(r['Id'])
    if r['Category'] == 'Flail': ADD[i] = 'Speed -1'
    elif r['Category'] == 'Knife': ADD[i] = 'Speed +1'
    elif r['Category'] == 'Armor': ADD[i] = 'Move -1'
RANGE = {int(r['Id']): {'Gun': 7, 'Crossbow': 3}[r['Category']] for r in rows if r['Category'] in ('Gun', 'Crossbow') and int(r['Id']) < 128}


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def fix(key, d):
    if key in RANGE:
        import re
        d = re.sub(r'(<color=151>Range:</color> )\d+', lambda m: m.group(1) + str(RANGE[key]), d)
    d = d.replace(HIT + '50% casts Rush', HIT + '40% knockback')
    add = ADD.get(key)
    if not add or add in d: return d
    lines = d.split('\n')
    for j, l in enumerate(lines):
        if l.startswith(EQ): lines[j] = l + ', ' + add; return '\n'.join(lines)
    at = max([j for j, l in enumerate(lines) if l.startswith(HIT)], default=0) + 1
    lines.insert(at, EQ + add)
    return '\n'.join(lines)


for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for key, desc in c.execute('select Key, Description from "Item-en"').fetchall():
        if not desc or (key not in ADD and key not in RANGE): continue
        nd = fix(key, desc)
        if nd != desc: c.execute('update "Item-en" set Description=? where Key=?', (nd, key)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n:3} row(s): {os.path.relpath(p, MOD)}')
