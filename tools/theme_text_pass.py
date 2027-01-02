"""Theme-break text fixes (Regabond's picks, 2027-01-02; research/gear_rules.md "Theme breaks"):
Coral Sword / Icebrand state the spellblade sub-theme, cloths say PA and MA (the game's cloth stat is (PA+MA)/2),
Faerie Harp and Stoneshooter state their exception, Zeus Mace loses its PA +1 (and the text that went with it), Yagyu Darkrood shows Attack Power like the other stars.
Exact-text edits in every item.en.nxd copy; running it again changes nothing.
Usage: python tools/theme_text_pass.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
C = '<color=151>'
EDITS = {
    24: [(f'{C}Scaling:</color> PA and MA', f'{C}Scaling:</color> PA and MA (spellblade)')],
    29: [(f'{C}Scaling:</color> PA and MA', f'{C}Scaling:</color> PA and MA (spellblade)')],
    119: [(f'{C}Scaling:</color> PA\n', f'{C}Scaling:</color> PA and MA\n')],
    120: [(f'{C}Scaling:</color> PA\n', f'{C}Scaling:</color> PA and MA\n')],
    121: [(f'{C}Scaling:</color> PA\n', f'{C}Scaling:</color> PA and MA\n')],
    94: [('MA (heals the target)', 'MA (heals the target; the one healing harp)')],
    124: [(f'damage.\n{C}Element:', f'damage.\n{C}Attack Power:</color> 8\n{C}Element:')],
    65: [('A staff that increases the might of its user.', 'A staff crackling with the thunder of the heavens.'),
         (f'\n{C}Equipped:</color> PA +1', '')],
    73: [('Immobilize (battle start)', 'Immobilize (battle start; the price of the strongest gun)')],
}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
os.makedirs(WORK, exist_ok=True)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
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
            if (b not in new) if b else (a in new): new = new.replace(a, b, 1)
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
