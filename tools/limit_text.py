"""2.40.x Cloud's Limit (257-264) works with any sword, knight sword, katana or ninja blade (Regabond 2026-12-30;
LimitBlades.cs sets the "Materia Blade" weapon bit for those types; this also gives the Limit rows that need, byte 6 = 5). The game checks action byte 6 against the
unit's weapon bits (+0x1B6, set when equipment changes): bit 4 = Materia Blade or Materia Blade+, bit 8 = any sword,
knight sword or fell sword. Our overrideabilityactiondata already gives the Limit rows byte 6 = 9 (bit 8, no bit 4), so
they ask for a sword. This adds "Requires: a sword" to their text in every ability.en.nxd copy. Idempotent.
Usage: python -I -X utf8 tools/limit_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
LINE = '\n<color=151>Requires:</color> a sword, katana or ninja blade'
OLD = '\n<color=151>Requires:</color> a sword'
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def nxds(pat): return sorted(glob.glob(os.path.join(MOD, '**', pat), recursive=True))
for p in nxds('overrideabilityactiondata.nxd'):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k in range(257, 265):
        if c.execute('select Flags34 from OverrideAbilityActionData where Key=?', (k,)).fetchone()[0] != '[-1,5]':
            c.execute('update OverrideAbilityActionData set Flags34=? where Key=?', ('[-1,5]', k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
for p in nxds('ability.en.nxd'):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k in range(257, 265):
        t = c.execute('select Description from "Ability-en" where Key=?', (k,)).fetchone()[0]
        if LINE not in t:
            t = t.replace(OLD, '')
            c.execute('update "Ability-en" set Description=? where Key=?', (t + LINE, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
