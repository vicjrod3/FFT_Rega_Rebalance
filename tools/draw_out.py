"""2.40.x Draw Out in the damage core (Regabond 2026-12-30, audit item 1): formula 32 (MA x Y, no Faith) is now scaled
by the core (x0.65 and the spread, DamageCore.cs), and each blade's power (Y) is set so a Samurai lands near a Black
Mage's spell of the same tier at Faith 65 / 65 (research/ability_audit.md). Blades with a status chance sit lower.
Sets Y in every overrideabilityactiondata.nxd copy. Idempotent.
Usage: python -I -X utf8 tools/draw_out.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
POWER = {77: 5, 80: 4, 82: 6, 83: 8, 85: 10}  # Kotetsu, Ame-no-Murakumo, Muramasa, Kiku-ichimonji, Chirijiraden
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'overrideabilityactiondata.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0; t = 'OverrideAbilityActionData'
    for k, y in POWER.items():
        row = c.execute(f'select Y from {t} where Key=?', (k,)).fetchone()
        if row is None:
            c.execute(f'insert into {t} (Key, unused, Flags12, Flags34, Range, EffectArea, Vertical, Element, Formula, X, Y, '
                      'InflictStatus, CT, MPCost) values (?, 0, "[]", "[]", -1, -1, -1, -1, -1, -1, ?, -1, -1, -1)', (k, y)); n += 1
        elif row[0] != y:
            c.execute(f'update {t} set Y=? where Key=?', (y, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
