"""2.40.x Dread March (id 511, Dark Knight movement): name, text, icon and JP cost in every ability.en.nxd copy (icon
and look copied from Movement +3's old row style: Jump +3, 491). Idempotent.
Usage: python -I -X utf8 tools/dread_march_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
ID, JP, NAME = 511, 400, 'Dread March'
TEXT = ('After moving, strikes fear into every foe within 2 tiles, lowering its bravery. Innate to Dark Knights; '
        'a Dark Knight that also equips it doubles the effect.\n<color=151>Inflicts:</color> Brave -3 (Shaken)')
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db)
    icon = c.execute('select IconId from "Ability-en" where Key=491').fetchone()[0]
    want = (icon, NAME, TEXT, JP & 0xFF, JP >> 8)  # the cost is two bytes: JpCost1 low, JpCost2 high
    row = c.execute('select IconId, Name, Description, JpCost1, JpCost2 from "Ability-en" where Key=?', (ID,)).fetchone()
    n = 0
    if row is None or tuple(row) != want:
        c.execute('update "Ability-en" set IconId=?, Name=?, Description=?, JpCost1=?, JpCost2=? where Key=?', (*want, ID)); n = 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
