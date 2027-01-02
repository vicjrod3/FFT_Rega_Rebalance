"""Dark Knight low Faith text (Regabond 2027-01-02). Idempotent.
The six Spellblade spells are shared with Meliadoul's Spellblade, so their Hit line says when low Faith applies:
"Hit: MA and Faith; low Faith from the Dark Knight command" (DarkFaith.cs). Every ability.en.nxd copy.
Usage: python -I -X utf8 tools/dk_faith_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
IDS = (234, 240, 246, 247, 244, 239)  # Blind, Silence, Sleep, Break, Dispel, Zombie
OLD = '<color=151>Hit:</color> MA and Faith'
NEW = OLD + '; low Faith from the Dark Knight command'
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k in IDS:
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if row and row[0] and OLD in row[0] and NEW not in row[0]:
            c.execute(f'update {t} set Description=? where Key=?', (row[0].replace(OLD, NEW), k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
