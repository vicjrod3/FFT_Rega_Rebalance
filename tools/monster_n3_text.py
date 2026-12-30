"""N3 M4b text (2026-12-30): the monster physical specials scale like the monster's attack (PA and Brave, natural power),
so their Scaling line reads "PA and Brave"; Cat Scratch and Tail Sweep no longer vary (formula 49), so their "varies
greatly" sentence and random-damage flag go. Edits every ability.en.nxd copy (coloured or plain). Idempotent.
Usage: python -I -X utf8 tools/monster_n3_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
PHYS = (266, 272, 225, 321, 331, 281, 336)
FIXED = (281, 336)
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0; t = '"Ability-en"'
    for k in PHYS:
        desc, rnd = c.execute(f'select Description, IsRandomDamage from {t} where Key=?', (k,)).fetchone()
        nd = re.sub(r'(Scaling:(?:</color>)? PA)(?! and)', r'\1 and Brave', desc)
        nr = rnd
        if k in FIXED: nd = nd.replace(' The damage dealt varies greatly.', ''); nr = 0
        if nd != desc or nr != rnd:
            c.execute(f'update {t} set Description=?, IsRandomDamage=? where Key=?', (nd, nr, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
