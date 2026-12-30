"""N2 / AT3 (Regabond 2026-12-30): thrown bombs scale on the thrower's level, not PA or MA (ThrowAim.BombStat).
- Items 125-127 (Flameburst, Snowmelt, Spark): "Scaling: PA" -> "Scaling: Level" in every item.en.nxd copy that has
  the Scaling line.
- Ability 393 (Throw Bombs): the scaling line is added (the plain-text option set gets a sentence instead).
Idempotent. Usage: python -I -X utf8 tools/bomb_level.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
BOMBS = (125, 126, 127)
THROW = 393
BASE = 'Throws a bomb from the inventory to attack a distant foe.'
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def edit(pattern, fn):
    for p in sorted(glob.glob(os.path.join(MOD, '**', pattern), recursive=True)):
        d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
        db = os.path.join(WORK, 'db.sqlite')
        if os.path.exists(db): os.remove(db)
        run('nxd-to-sqlite', '-i', d, '-o', db)
        c = sqlite3.connect(db); n = fn(c, p); c.commit(); c.close()
        if n:
            out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
            run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
        print(f'{n} row(s): {os.path.relpath(p, MOD)}')
def table(c): return '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
def items(c, p):
    t = table(c); n = 0
    for k in BOMBS:
        d = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()[0]
        nd = d.replace('<color=151>Scaling:</color> PA', '<color=151>Scaling:</color> Level')
        if nd != d: c.execute(f'update {t} set Description=? where Key=?', (nd, k)); n += 1
    return n
def ability(c, p):
    t = table(c)
    d = c.execute(f'select Description from {t} where Key=?', (THROW,)).fetchone()[0]
    plain = os.sep + 'Text' + os.sep in p
    want = BASE + (' Damage grows with the thrower\'s level, not PA or MA.' if plain else '\n<color=151>Scaling:</color> Level')
    if d == want: return 0
    c.execute(f'update {t} set Description=? where Key=?', (want, THROW)); return 1
edit('item.en.nxd', items)
edit('ability.en.nxd', ability)
