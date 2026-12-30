"""2.40.x healing pass (Regabond 2026-12-30: about 1.5-2 hits of healing per action; research/healing_audit.md).
Sets Y in every overrideabilityactiondata.nxd copy: the Cure line and Moogle, Murasame (scaled by the core now,
DamageCore.cs), Bizen Osafune (MP damage MA x 2) and Chakra (PA x 3; its MP is a quarter of the HP, MonkArts.cs).
Potions are PotionHooks.cs + tools/potion_text.py, Seraph Song PerformerHooks.cs. Idempotent.
Usage: python -I -X utf8 tools/heal_pass.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
POWER = {1: 19, 3: 20, 4: 23, 60: 15,  # Cure, Curaga, Curaja, Moogle (Cura 17 unchanged)
         79: 10, 78: 2, 106: 3}       # Murasame (now in the core), Bizen Osafune (MP damage MA x 2), Chakra (PA x 3, Brawler)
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
