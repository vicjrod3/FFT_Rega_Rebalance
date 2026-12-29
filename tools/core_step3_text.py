"""Core build step 3 (2.35.0): rod cantrip text. Thunder/Flame/Ice Rod and Wizard's Rod hit for a flat 1 and always cast
the tier-1 spell at power 8 (DamageCore); axes' side tiles take half. Edits the On hit and Scaling lines in every item.en.nxd. Idempotent.
Usage: python -I -X utf8 tools/core_step3_text.py <FF16Tools.CLI.exe> <work dir>
"""
import glob, os, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
H, S = '<color=151>On hit:</color> ', '<color=151>Scaling:</color> '
EDITS = {
    52: [(H + 'always casts Thunder', H + '1 damage, always casts Thunder (power 8)')],
    53: [(H + 'always casts Fire', H + '1 damage, always casts Fire (power 8)')],
    54: [(H + 'always casts Blizzard', H + '1 damage, always casts Blizzard (power 8)')],
    56: [(H + 'always casts Firaga, Thundaga or Blizzaga', H + '1 damage, always casts Fire, Thunder or Blizzard (power 8)')],
}
for k in EDITS: EDITS[k].append((S + 'PA', S + 'MA and Faith (the cast)'))


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k, edits in EDITS.items():
        desc = c.execute('select Description from "Item-en" where Key=?', (k,)).fetchone()[0]
        new = desc
        for a, b in edits:
            if b not in new: new = new.replace(a + '\n', b + '\n') if a + '\n' in new else (new[:-len(a)] + b if new.endswith(a) else new)
        if new != desc: c.execute('update "Item-en" set Description=? where Key=?', (new, k)); n += 1
    # axes: the cleave's side tiles take half damage, allies included (the old line still said allies are spared)
    for k, desc in c.execute('select Key, Description from "Item-en"').fetchall():
        if desc and 'strikes the front and both side tiles; allies are spared' in desc:
            c.execute('update "Item-en" set Description=? where Key=?', (desc.replace(
                'strikes the front and both side tiles; allies are spared',
                'strikes the front tile, and both side tiles for half (allies too)'), k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
