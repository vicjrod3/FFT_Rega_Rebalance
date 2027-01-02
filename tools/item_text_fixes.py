"""Small item text fixes in every item.en.nxd copy (Regabond 2027-01-02). Idempotent.
P6/P7: Potion 15 + 10% of max HP (was 25 + 15%), Hi-Potion 60 + 15% (was 30 + 18%).
P11: the plain Rod and Dragon Rod scale on MA (was PA), like every rod.
Usage: python -I -X utf8 tools/item_text_fixes.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
SWAP = {240: ('25 + 15% of max HP', '15 + 10% of max HP'), 241: ('30 + 18% of max HP', '60 + 15% of max HP'),
        51: ('<color=151>Scaling:</color> PA', '<color=151>Scaling:</color> MA'), 57: ('<color=151>Scaling:</color> PA', '<color=151>Scaling:</color> MA')}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k, (old, new) in SWAP.items():
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if row and row[0] and old in row[0] and new not in row[0]: c.execute(f'update {t} set Description=? where Key=?', (row[0].replace(old, new), k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
