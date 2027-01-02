"""MR4 element lines in the monster job texts (Regabond 2027-01-02, research/monster_review.md): Bombs weak to Ice and
Water (no Halves: Ice), Behemoths weak to Lightning, the plain Dragon halves Earth. Edits job.en.nxd and the Regabond
job-text copies (not the Vanilla ones); the element line goes before the "Magick evasion N%." sentence
(tools/job_mev_text.py). Running it again changes nothing.
Usage: python tools/mr4_job_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
def bomb(d):
    d = d.replace(' Halves: Ice.', '')
    return d if 'Weak: Ice, Water.' in d else d.replace('Weak: Water.', 'Weak: Ice, Water.', 1)
def add(line):
    def f(d):
        if line in d: return d
        m = re.search(r' Magick evasion \d+%\.$', d)
        return d[:m.start()] + '\n' + line + d[m.start():] if m else d + '\n' + line
    return f
FIX = {100: bomb, 101: bomb, 102: bomb, 133: add('Weak: Lightning.'), 134: add('Weak: Lightning.'),
       135: add('Weak: Lightning.'), 136: add('Halves: Earth.')}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
os.makedirs(WORK, exist_ok=True)
for p in sorted(p for p in glob.glob(os.path.join(MOD, '**', 'job.en.nxd'), recursive=True) if 'Vanilla' not in p):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k, f in FIX.items():
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        new = f(row[0])
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
