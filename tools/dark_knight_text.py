"""2.40.x Dark Knight vs low Brave (Regabond 2026-12-30): adds one line to the five Dark Knight abilities' text in every
ability.en.nxd copy: damage x1.4 at target Brave 30 or less, x1.0 at 70, x0.8 at 90 or more (DamageCore). Idempotent.
Usage: python -I -X utf8 tools/dark_knight_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
IDS = (45, 184, 219, 220, 357)
LINE = '<color=151>Brave:</color> more damage the lower the target\'s Brave (x1.4 at 30, x0.8 at 90)'
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k in IDS:
        t = c.execute('select Description from "Ability-en" where Key=?', (k,)).fetchone()[0] or ''
        if LINE in t: continue
        c.execute('update "Ability-en" set Description=? where Key=?', (t + '\n' + LINE, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
