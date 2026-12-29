"""2.39.1: the learn screens and the purchase read an ability's JP cost from its Ability name row (ability.en.nxd,
JpCost1 + 256 * JpCost2; skeewirt's Ability_GetJpCost), not from AbilityData.xml. This copies every JPCost that
AbilityData.xml sets into all ability.en.nxd copies. Idempotent.
Usage: python -I -X utf8 tools/sync_jp_costs.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
x = open(os.path.join(MOD, 'FFTIVC/tables/enhanced/AbilityData.xml'), encoding='utf-8-sig').read()
JP = {int(i): int(v) for i, v in re.findall(r'<Id>(\d+)</Id>[^<]*(?:<!--[^>]*-->)?\s*<JPCost>(\d+)</JPCost>', x)}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); changed = []
    for k, a, b in c.execute('select Key, JpCost1, JpCost2 from "Ability-en"').fetchall():
        if k in JP and a + 256 * b != JP[k]:
            c.execute('update "Ability-en" set JpCost1=?, JpCost2=? where Key=?', (JP[k] & 0xFF, JP[k] >> 8, k))
            changed.append(f'{k}: {a + 256 * b} -> {JP[k]}')
    c.commit(); c.close()
    if changed:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{os.path.relpath(p, MOD)}: {", ".join(changed) or "in step"}')
