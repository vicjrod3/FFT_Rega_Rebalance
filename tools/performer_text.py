"""Performer rework text (2.38.0): names and first paragraphs of the songs, dances and new movement abilities in every
ability.en.nxd. Later lines (Hit:) are kept, and Finale's Hit becomes 100%. Encore Step takes row 508
(vanilla A508) with Movement +3's icon; 2.39.1 drops the rows 481/510 that 2.38.0 added. Idempotent.
Usage: python -I -X utf8 tools/performer_text.py <FF16Tools.CLI.exe> <work dir>
"""
import glob, os, re, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TEXT = {
    86: (None, 'A song pleading for angelic protection. Instantly restores HP or MP (one at random) to each ally within 4 tiles.'),
    89: (None, 'A gallant song of battles fought and won. Instantly raises the Brave or the Faith (one at random) of allies within 4 tiles by 3.'),
    91: (None, 'A thoroughly mysterious song passed down through many an age. Instantly grants one of several beneficial statuses to allies within 4 tiles.'),
    92: (None, 'The ultimate song. Inspires one ally within 4 tiles: its next weapon attack is a critical hit (spells are not affected).'),
    93: (None, 'A dance renowned for its esoteric moves. On each turn spent performing, drains 15% of the max MP of foes within 6 tiles.'),
    94: (None, 'A dance exemplified by its fervent steps. On each turn spent performing, deals damage to foes within 6 tiles.'),
    95: (None, 'A dance best known for its sedate pace. On each turn spent performing, inflicts Slow, Stop or Sleep on foes within 6 tiles, or lowers their CT by 25.'),
    96: ('Magick Melody', 'A quick, vivacious dance. On each turn spent performing, raises the Faith of allies within 8 tiles by 3.'),
    97: (None, 'An exotic dance that clouds the mind. On each turn spent performing, lowers the Brave or the Faith (one at random) of foes within 6 tiles by 3.'),
    98: ('Distracting Dance', 'A mesmerizing dance. On each turn spent performing, inflicts Blind, Confuse, Silence, Toad or Poison on foes within 6 tiles.'),
    99: (None, 'The ultimate dance. On each turn spent performing, inflicts Doom on foes within 6 tiles.'),
    508: ('Encore Step', 'After moving, restores 5% of max HP to allies within 2 tiles.'),
    488: ('Swift Feet', 'Allies that start their turn within 2 tiles gain +1 Move for that turn.'),  # 2.39.1, was Movement +3
}


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    cols = [r[1] for r in c.execute('pragma table_info("Ability-en")')]
    for k, (name, first) in TEXT.items():
        row = c.execute('select Name, Description from "Ability-en" where Key=?', (k,)).fetchone()
        if row is None or row[0] is None:
            if row is None:
                src = c.execute(f'select {",".join(cols)} from "Ability-en" where Key=488').fetchone()
                vals = list(src); vals[0] = k
                c.execute(f'insert into "Ability-en" ({",".join(cols)}) values ({",".join("?" * len(cols))})', vals)
            c.execute('update "Ability-en" set Name=?, Description=? where Key=?', (name, first, k)); n += 1
            continue
        old_name, desc = row
        if k == 508 and old_name == 'A508': desc = ''
        rest = desc.split('\n', 1)[1] if '\n' in desc else ''
        if k in (89, 91, 92, 96): rest = re.sub(r'Hit:</color> \d+%', 'Hit:</color> 100%', rest)
        new = first + ('\n' + rest if rest else '')
        nn = name or old_name
        if k == 508:
            icon = c.execute('select IconId from "Ability-en" where Key=488').fetchone()[0]
            if c.execute('select IconId from "Ability-en" where Key=?', (k,)).fetchone()[0] != icon:
                c.execute('update "Ability-en" set IconId=? where Key=?', (icon, k)); n += 1
        if (nn, new) != (old_name, desc):
            c.execute('update "Ability-en" set Name=?, Description=? where Key=?', (nn, new, k)); n += 1
    # 2.39.1: rows 481 (Rampart's id, by yuz) and 510 (skipped by the movement lists) got text in 2.38.0; give them back
    # their empty vanilla cells (other mods, Rampart for one, change row 481 and need it there).
    for k in (481, 510):
        if c.execute('select Name from "Ability-en" where Key=?', (k,)).fetchone() not in (None, (None,)) or \
           c.execute('select count(*) from "Ability-en" where Key=?', (k,)).fetchone()[0] == 0:
            src = c.execute(f'select {",".join(cols)} from "Ability-en" where Key=511').fetchone()
            c.execute('delete from "Ability-en" where Key=?', (k,))
            vals = list(src); vals[0] = k
            if k == 481: vals[20] = 0  # the one cell where vanilla's 481 differs from 510/511
            c.execute(f'insert into "Ability-en" ({",".join(cols)}) values ({",".join("?" * len(cols))})', vals); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
