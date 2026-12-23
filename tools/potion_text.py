"""Hybrid potion text (2.11.0): the potion/ether lines state the new formula; Auto-Potion says how it picks.

Edits every item.en.nxd (ids 240-244) and ability.en.nxd (Items 368-372, Auto-Potion 441) in the mod folder.
Idempotent. Usage: python -I -X utf8 tools/potion_text.py <FF16Tools.CLI.exe> <work dir>
"""
import glob, os, re, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
C = '<color=151>{}</color> '
# PotionHooks.Hp / Mp
HP = {240: (20, 10), 241: (40, 20), 242: (80, 30)}
MP = {243: (10, 10), 244: (25, 20)}
ITEM_TO_ABILITY = {240: 368, 241: 369, 242: 370, 243: 371, 244: 372}
AUTO_POTION = ("Upon receiving damage, uses a potion from the inventory to restore one's own HP: the smallest potion "
               "that restores all the missing HP, or the strongest one owned if none does.")


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def line(item):
    if item in HP: f, p = HP[item]; return C.format('HP:') + f'{f} + {p}% of max HP'
    f, p = MP[item]; return C.format('MP:') + f'{f} + {p}% of max MP'


def fix(desc, item):
    # replace the trailing "<color=151>HP:</color> 30" style line (or a line we wrote before)
    new, n = re.subn(r'<color=151>(HP|MP):</color> [^\n]*$', line(item), desc)
    assert n == 1, (item, desc)
    return new


def edit(path, table, rows):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    shutil.copy(path, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db)
    changed = 0
    for key, fn in rows.items():
        r = c.execute(f'select Description from "{table}" where Key=?', (key,)).fetchone()
        if not r: continue
        new = fn(r[0])
        if new != r[0]:
            c.execute(f'update "{table}" set Description=? where Key=?', (new, key)); changed += 1
    c.commit(); c.close()
    if changed:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(path)), path)
    print(f'{changed} row(s): {os.path.relpath(path, MOD)}')


for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    edit(p, 'Item-en', {k: (lambda k: lambda s: fix(s, k))(k) for k in list(HP) + list(MP)})
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    rows = {a: (lambda k: lambda s: fix(s, k))(i) for i, a in ITEM_TO_ABILITY.items()}
    rows[441] = lambda s: re.sub(r'^.*?(?=\n|$)', AUTO_POTION, s, count=1)
    edit(p, 'Ability-en', rows)
