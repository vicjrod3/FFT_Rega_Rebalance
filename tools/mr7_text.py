"""MR7 (Regabond 2027-01-02, "update descriptions so they're accurate"; research/monster_review.md MR10/MR11): monster
ability texts that didn't match their action data. The breaths and Ink hit an area (area 2), Tail Sweep reaches 2 tiles,
Tri-Attack hits the units around its target (area 1). Exact-text edits in every ability.en.nxd copy; running it again
changes nothing. Spark's heal line is gone (the 2027-01-02 test: no heal).
Usage: python tools/mr7_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
EDITS = {
    248: [('ice damage to a distant unit.', 'ice damage to distant units.')],
    249: [('fire damage to a distant unit.', 'fire damage to distant units.')],
    250: [('lightning damage to a distant unit.', 'lightning damage to distant units.')],
    324: [('to attack a distant unit, dealing fire damage.', 'to attack distant units, dealing fire damage.')],
    286: [('inflicting Blindness on a distant unit.', 'inflicting Blindness on distant units.')],
    336: [('Swings a thick tail to attack an adjacent unit.', 'Swings a thick tail to attack a unit up to 2 tiles away.')],
    340: [('lashes out to attack an adjacent unit.', 'lashes out to attack an adjacent unit and those beside it.')],
    # Spark (seen 2027-01-02: an Exploder's Spark hit three units and gave its user no HP; the record has no heal part)
    279: [('dealing fire damage to surrounding units while restoring one\'s HP.', 'dealing fire damage to surrounding units.')],
}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
os.makedirs(WORK, exist_ok=True)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k, pairs in EDITS.items():
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        new = row[0]
        for a, b in pairs:
            if b not in new: new = new.replace(a, b, 1)
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
