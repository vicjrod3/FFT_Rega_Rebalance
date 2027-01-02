"""P4 (Regabond 2027-01-02, option A): Concentration ignores job evasion only; Archer's Bane covers every ranged
physical attack (bows, crossbows, guns, throwing stars) and adds 20% evasion against them. Rewrites both descriptions
in every ability.en.nxd copy (labelled copies get the labelled text, plain copies the plain text). Idempotent.
Usage: python tools/p4_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
C = '<color=151>'
TEXT = {
    452: (f"Increases the evasion rate against ranged attacks.\n{C}Grants:</color> blocks arrows, bolts, bullets and throwing stars; +20% evasion against them\n{C}Trigger:</color> High Brave (max 80%).",
          "Increases the evasion rate against ranged attacks: arrows, bolts, bullets and throwing stars. Can block them (high Brave, at most 80%) and gives 20% evasion against them."),
    469: (f"Ignores the target's job evasion when attacking.\n{C}Grants:</color> physical attacks ignore job evasion; shields, weapons and cloaks still count",
          "Ignores the target's job evasion when attacking. Shields, weapons and cloaks still count."),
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
    for k, (rich, plain) in TEXT.items():
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        new = rich if C in row[0] else plain
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
