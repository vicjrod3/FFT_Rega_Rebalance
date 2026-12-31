"""generaljob.nxd rows for the Job Tree panels of Dark Knight (slot 20) and Onion Knight (slot 21) (JobTreePanels.cs).
Starts from the game's own table (Mod Studio's unpacked copy, read only) and writes FFTIVC/data/enhanced/nxd/generaljob.nxd:
- row 20 (Dark Knight, panel at the top-right corner 1628,90) and a new row 21 (Onion Knight, top-left 200,90): the
  requirement list shown on the tree (values as GenericJobs 0.0.12 ships them, MIT: Dark Knight Knight / Black Mage /
  Geomancer / Dragoon / Samurai / Ninja 8, Onion Knight Squire / Chemist 6), position code 7 for each (no arrow or level
  label node exists for them, so the tree skips those), and cursor neighbours;
- neighbours into them from Squire (left), Chemist (right), Archer (up) and Black Mage (up).
Cursor columns: Unknown28..Unknown64 are 16 candidates, the first per direction then the second, directions in the order
right, down-right, down, down-left, left, up-left, up, up-right (20 = none); Unknown68..Unknown77 the matching flags
(1 = the move goes round the board). Usage: python -I -X utf8 tools/job_tree_rows.py <FF16Tools.CLI.exe> <work dir>"""
import os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
STOCK = r'E:\Dev\FFT\Tools\The-Ivalice-Chronicles-Mod-Studio-0.13.1\local_data\UnpackedGame\nxd\generaljob.nxd'
OUT = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'data', 'enhanced', 'nxd', 'generaljob.nxd')
R, DR, D, DL, L, UL, U, UR = range(8)
CAND = [f'Unknown{0x28 + 4 * i:X}' for i in range(16)]
FLAG = [f'Unknown{0x68 + i:X}' for i in range(16)]
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
shutil.rmtree(WORK, ignore_errors=True); os.makedirs(os.path.join(WORK, 'in'))
shutil.copy(STOCK, os.path.join(WORK, 'in'))
db = os.path.join(WORK, 'db.sqlite'); run('nxd-to-sqlite', '-i', os.path.join(WORK, 'in'), '-o', db)
c = sqlite3.connect(db)
def nav(key, first, flags=None):
    """first: {direction: panel}; flags: {direction: 1}. Second candidates stay none."""
    vals = [20] * 16; fl = [0] * 16
    for d, p in first.items(): vals[d] = p
    for d, f in (flags or {}).items(): fl[d] = f
    sets = ', '.join(f'{col}=?' for col in CAND + FLAG)
    c.execute(f'update GeneralJob set {sets} where Key=?', (*vals, *fl, key))
def set_one(key, d, panel, flag=0):
    c.execute(f'update GeneralJob set {CAND[d]}=?, {FLAG[d]}=? where Key=?', (panel, flag, key))
cols = [r[1] for r in c.execute('pragma table_info(GeneralJob)')]
if c.execute('select count(*) from GeneralJob where Key=21').fetchone()[0] == 0:
    row = list(c.execute('select * from GeneralJob where Key=20').fetchone()); row[0] = 21
    c.execute(f'insert into GeneralJob ({",".join(cols)}) values ({",".join("?" * len(cols))})', row)
c.execute('update GeneralJob set RequiredJobIds=?, RequiredJobLevels=?, RequiredJobPositions=? where Key=20',
          ('[2,6,12,13,14,15]', '[8,8,8,8,8,8]', '[7,7,7,7,7,7]'))
c.execute('update GeneralJob set RequiredJobIds=?, RequiredJobLevels=?, RequiredJobPositions=? where Key=21',
          ('[0,1]', '[6,6]', '[7,7]'))
# Dark Knight (1628,90): left Chemist, down Black Mage, down-left White Mage, right round to Onion Knight, up round to Summoner
nav(20, {R: 21, D: 6, DL: 5, L: 1, U: 8}, {R: 1, U: 1})
# Onion Knight (200,90): right Squire, down Archer, down-right Knight, left round to Dark Knight, up round to Thief
nav(21, {R: 0, D: 3, DR: 2, L: 20, U: 9}, {L: 1, U: 1})
set_one(0, L, 21)        # Squire: left to Onion Knight (was Chemist, round the board)
set_one(1, R, 20)        # Chemist: right to Dark Knight (was Squire, round the board)
set_one(3, U, 21)        # Archer: up to Onion Knight (was Squire)
set_one(6, U, 20)        # Black Mage: up to Dark Knight (was Chemist)
c.commit(); c.close()
out = os.path.join(WORK, 'out'); run('sqlite-to-nxd', '-i', db, '-o', out)
shutil.copy(os.path.join(out, 'generaljob.nxd'), OUT); print('wrote', OUT)
