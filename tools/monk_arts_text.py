"""2.40.x Cyclone (100) and Pummel (101) in the damage core (Regabond 2026-12-30, fix 1; MonkArts.cs): their text in every
ability.en.nxd copy says they scale like a punch (PA and Brave) and how much. Idempotent.
Usage: python -I -X utf8 tools/monk_arts_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TEXT = {
    100: 'Turns in a circle, striking with backhand blows to attack adjacent units, each for most of a punch.\n'
         '<color=151>Scaling:</color> PA and Brave',
    101: 'Strikes two to four times in quick succession to attack an adjacent unit; each blow is half a punch and rolls to hit on its own.\n'
         '<color=151>Scaling:</color> PA and Brave',
}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k, t in TEXT.items():
        if c.execute('select Description from "Ability-en" where Key=?', (k,)).fetchone()[0] != t:
            c.execute('update "Ability-en" set Description=? where Key=?', (t, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
