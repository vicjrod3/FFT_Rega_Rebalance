"""Test switch data (Tests\\freejp.txt, 2.41.x): a copy of the x1.3_Regabond ability text table where Guardian (483),
Stand Fast (226), Inner Calm (115), Kotetsu (77) and Murasame (79) cost 1 JP, so a test run can learn them without a
save edit. OptionFiles uses it in place of the chosen ability.en.nxd while Tests\\freejp.txt exists. Rerun after any
ability text change. Usage: python -I -X utf8 tools/test_free_jp.py <FF16Tools.CLI.exe> <work dir>"""
import os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
NXD = os.path.join('FFTIVC', 'data', 'enhanced', 'nxd', 'ability.en.nxd')
SRC = os.path.join(MOD, 'Options', 'FormulaText', 'Abilities', 'x1.3_Regabond', NXD)
DST = os.path.join(MOD, 'Options', 'FormulaText', 'Abilities', 'TestFreeJp', NXD)
IDS = (483, 226, 115, 77, 79)
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(SRC, d)
db = os.path.join(WORK, 'db.sqlite')
if os.path.exists(db): os.remove(db)
run('nxd-to-sqlite', '-i', d, '-o', db)
c = sqlite3.connect(db)
for k in IDS: c.execute('update "Ability-en" set JpCost1=1, JpCost2=0 where Key=?', (k,))
print(c.execute(f'select Key, Name, JpCost1, JpCost2 from "Ability-en" where Key in {IDS}').fetchall())
c.commit(); c.close()
out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True); run('sqlite-to-nxd', '-i', db, '-o', out)
os.makedirs(os.path.dirname(DST), exist_ok=True); shutil.copy(os.path.join(out, 'ability.en.nxd'), DST)
