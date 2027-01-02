"""Monster review MR13 / MR14 data and the MR12 Heave text (Regabond 2027-01-02, research/monster_review.md).
overrideabilityactiondata (every copy): Tri-Breath (341) Y 50 -> 40 (share of max HP), Choco Meteor (267) range 5 -> 4.
ability.en (every copy): Heave knocks back instead of its KO chance (WeaponHooks). Idempotent.
Usage: python tools/mr_picks_data.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
DATA = {341: {'Y': 40}, 267: {'Range': 4}}
TEXT = {331: [('Attacks an adjacent unit, and has a chance of causing instant KO.', 'Attacks an adjacent unit and knocks it back.')]}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def each(name, fn):
    for p in sorted(glob.glob(os.path.join(MOD, '**', name), recursive=True)):
        d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
        db = os.path.join(WORK, 'db.sqlite')
        if os.path.exists(db): os.remove(db)
        run('nxd-to-sqlite', '-i', d, '-o', db)
        c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
        n = fn(c, t); c.commit(); c.close()
        if n:
            out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
            run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
        print(f'{n} row(s): {os.path.relpath(p, MOD)}')
def data(c, t):
    n = 0
    for k, cols in DATA.items():
        for col, v in cols.items():
            if c.execute(f'select {col} from {t} where Key=?', (k,)).fetchone()[0] != v:
                c.execute(f'update {t} set {col}=? where Key=?', (v, k)); n += 1
    return n
def text(c, t):
    n = 0
    for k, pairs in TEXT.items():
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        new = row[0]
        for a, b in pairs:
            if b not in new: new = new.replace(a, b, 1)
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    return n
os.makedirs(WORK, exist_ok=True)
each('overrideabilityactiondata.nxd', data)
each('ability.en.nxd', text)
