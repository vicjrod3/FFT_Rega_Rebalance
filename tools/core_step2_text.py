"""Core build step 2 (2026-12-29): the item Scaling lines follow the damage core.

Knives, ninja blades, bows: "PA and Speed" -> "PA" (Speed is out of the damage). Axes: "PA (75-100%)" -> "PA" (no roll).
Flails, bags: "PA (50-100%)" -> "PA (60-140%)" (the wide spread). Guns: "WP (+ level)" -> "Level"; crossbows "PA" -> "Level"
(5 + 0.15 x level in place of PA). Hand-written rules on the Scaling line only; the generated-text tools aren't used.
Edits every item.en.nxd that has Scaling lines. Idempotent.
Usage: python -I -X utf8 tools/core_step2_text.py <FF16Tools.CLI.exe> <work dir>
"""
import csv, glob, os, re, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
LINE = re.compile(r'(<color=151>Scaling:</color> )([^\n]*)')
SAME = {'PA and Speed': 'PA', 'PA (75-100%)': 'PA', 'PA (50-100%)': 'PA (60-140%)', 'WP (+ level)': 'Level'}
rows = list(csv.DictReader(open(os.path.join(ROOT, 'balance', 'equipment_audit.csv'), encoding='utf-8-sig')))
CROSSBOWS = {int(r['Id']) for r in rows if r['Category'] == 'Crossbow'}


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def new_desc(key, d):
    def f(m):
        v = m.group(2)
        if key in CROSSBOWS and v == 'PA': v = 'Level'
        return m.group(1) + SAME.get(v, v)
    return LINE.sub(f, d, count=1)


for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for key, desc in c.execute('select Key, Description from "Item-en"').fetchall():
        if not desc: continue
        nd = new_desc(key, desc)
        if nd != desc: c.execute('update "Item-en" set Description=? where Key=?', (nd, key)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n:3} row(s): {os.path.relpath(p, MOD)}')
