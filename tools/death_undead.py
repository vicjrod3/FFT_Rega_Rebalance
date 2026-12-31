"""Death heals undead modestly (Regabond 2026-12-31: the Yuguewood coven is all undead and needs a fitting sustain; keep
healing modest). Formula 14 (Death) turns into a heal of Y% of max HP on an Undead target (skeewirt/fft-tic-reference,
CC BY 4.0: Formula_14_DeathInstantKill); on a living target the KO lands whatever Y is. Sets Y = 30 on ability 30 in
every overrideabilityactiondata.nxd copy, keeping the row's other overrides (MP 32, range 3). Idempotent.
Usage: python -I -X utf8 tools/death_undead.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
ID, Y = 30, -1  # reverted 2026-12-31 (Regabond: Death needs no cap): -1 = the game's own Y
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'overrideabilityactiondata.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db)
    row = c.execute('select Y from OverrideAbilityActionData where Key=?', (ID,)).fetchone()
    n = 0
    if row is None:
        c.execute('insert into OverrideAbilityActionData (Key, unused, Flags12, Flags34, Range, EffectArea, Vertical, Element, Formula, X, Y, InflictStatus, CT, MPCost) values (?,0,"[]","[]",-1,-1,-1,-1,-1,-1,?,-1,-1,-1)', (ID, Y)); n = 1
    elif row[0] != Y:
        c.execute('update OverrideAbilityActionData set Y=? where Key=?', (Y, ID)); n = 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
