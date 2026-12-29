"""2.39.1 (option 5, Regabond 2026-12-29): Steel (151) for the Squire, one ally within 2 tiles (was range 3, Ramza only).
Sets Range 2 in every overrideabilityactiondata.nxd copy and the first line of its text in every ability.en.nxd copy.
The Squire skillset row (5) is in JobCommandData.xml. Idempotent.
Usage: python -I -X utf8 tools/steel_squire.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TEXT = 'Cheers on an ally within 2 tiles, increasing its bravery for the duration of battle.'
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def edit(pattern, fn):
    for p in sorted(glob.glob(os.path.join(MOD, '**', pattern), recursive=True)):
        d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
        db = os.path.join(WORK, 'db.sqlite')
        if os.path.exists(db): os.remove(db)
        run('nxd-to-sqlite', '-i', d, '-o', db)
        c = sqlite3.connect(db); n = fn(c); c.commit(); c.close()
        if n:
            out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
            run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
        print(f'{n} row(s): {os.path.relpath(p, MOD)}')
def rng(c):
    r = c.execute('select Range from OverrideAbilityActionData where Key=151').fetchone()[0]
    if r == 2: return 0
    c.execute('update OverrideAbilityActionData set Range=2 where Key=151'); return 1
def txt(c):
    d = c.execute('select Description from "Ability-en" where Key=151').fetchone()[0]
    new = TEXT + ('\n' + d.split('\n', 1)[1] if '\n' in d else '')
    if new == d: return 0
    c.execute('update "Ability-en" set Description=? where Key=151', (new,)); return 1
edit('overrideabilityactiondata.nxd', rng)
edit('ability.en.nxd', txt)
