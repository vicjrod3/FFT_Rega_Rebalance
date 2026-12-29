"""2.39.1 (Regabond): the Performer job reaches 2 tiles farther with Perform abilities (PerformerHooks.OnGetRec).
Adds "(N+2 as a Performer)" after "within N tiles" in rows 86-99 of every ability.en.nxd copy. Idempotent.
Usage: python -I -X utf8 tools/perform_range_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0; seen = []
    for k, desc in c.execute('select Key, Description from "Ability-en" where Key between 86 and 99').fetchall():
        if not desc or 'as a Performer' in desc: continue
        new = re.sub(r'within (\d+) tiles', lambda m: f'within {m.group(1)} tiles ({int(m.group(1)) + 2} as a Performer)', desc, count=1)
        if new != desc: c.execute('update "Ability-en" set Description=? where Key=?', (new, k)); n += 1
        else: seen.append(k)
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}; no "within N tiles": {seen}')
