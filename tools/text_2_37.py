"""2.37.0 text (Regabond, 2026-12-29): Poison Rod and Rod of Faith become cantrip rods (1 damage, always cast Poison /
Faith); Flail of Flame: knockback, no Oil; Scorpion Tail: knockback and Poison; Mage Masher: Poison 19% with its MP drain.
Edits every item.en.nxd (the Text/Regabond copy has no Scaling lines). Idempotent.
Usage: python -I -X utf8 tools/text_2_37.py <FF16Tools.CLI.exe> <work dir>
"""
import glob, os, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
H, S = '<color=151>On hit:</color> ', '<color=151>Scaling:</color> '
EDITS = {
    55: [(H + 'always casts Poison', H + '1 damage, always casts Poison'), (S + 'PA\n', S + 'MA and Faith (the cast)\n'), (S + 'PA', S + 'MA and Faith (the cast)')],
    58: [(H + '19% gives Faith', H + '1 damage, always casts Faith'), (S + 'PA\n', S + 'MA and Faith (the cast)\n')],
    68: [(H + '50% Oil', H + '40% knockback')],
    70: [(H + '50% Poison', H + '40% knockback, 50% Poison')],
}


def mage_masher(d):
    if H in d: return d
    first, _, rest = d.partition('\n')
    return first + '\n' + H + '19% Poison' + ('\n' + rest if rest else '')


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k in list(EDITS) + [4]:
        desc = c.execute('select Description from "Item-en" where Key=?', (k,)).fetchone()[0]
        new = desc
        if k == 4: new = mage_masher(new)
        else:
            for a, b in EDITS[k]:
                if b.strip() in new: continue
                if a.endswith('\n') or a + '\n' in new: new = new.replace(a + ('' if a.endswith('\n') else '\n'), b + ('' if b.endswith('\n') else '\n'), 1)
                elif new.endswith(a): new = new[:-len(a)] + b
        if new != desc: c.execute('update "Item-en" set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
