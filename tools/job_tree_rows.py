"""generaljob.nxd rows for the Job Tree panels of Dark Knight (slot 20) and Onion Knight (slot 21) (JobTreePanels.cs).
Starts from the game's own table (Mod Studio's unpacked copy, read only) and writes FFTIVC/data/enhanced/nxd/generaljob.nxd:
- row 20 (Dark Knight, panel at the top-right corner 1628,90) and a new row 21 (Onion Knight, top-left 200,90): the
  requirement list shown on the tree (values as GenericJobs 0.0.12 ships them, MIT: Dark Knight Knight / Black Mage /
  Geomancer / Dragoon / Samurai / Ninja 8, Onion Knight Squire / Chemist 6), position code 7 for each (no arrow or level
  label node exists for them, so the tree skips those), and cursor neighbours;
- neighbours into them from Squire (left), Chemist (right), Archer (up) and Black Mage (up);
- rows 1..19 (Chemist..Mime): the requirement list the game enforces, i.e. the stock JobNeedLevel rows (copied from
  the exe at 0x67F390, 12 bytes each, 24 nibbles = the level needed in each job index) with our JobNeedLevelData.xml
  over them; a requirement is a level of 2 or more. A pair that has a stock arrow keeps that arrow's position code (its
  arrow and "Lv." board then show the new level); a new pair gets the code of the arrow JobTreePanels.cs adds for it
  (NEW_ARROWS), else 7 (no arrow, no board; it still counts).
Dark Knight shows Knight, Black Mage, Geomancer, Dragoon, Samurai and Ninja 8: the exe's unlock row 19 (index 20) holds
Geomancer / Dragoon / Samurai / Ninja 8, and the stock code adds story stage 20 + every ability learned in Knight and
Black Mage (ids at 0x71EA38); shown as level 8. Onion Knight's row 20 is Squire 6 + Chemist 6.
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
shutil.copy(db, os.path.join(WORK, 'stock.sqlite'))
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
import json, xml.etree.ElementTree as ET
STOCK_NEED = ['000000000000000000000000', '200000000000000000000000', '200000000000000000000000', '203000000000000000000000',
              '020000000000000000000000', '020000000000000000000000', '020000300000000000000000', '020000330000000000000000',
              '200300000000000000000000', '020003000003000000000000', '020003000000000000000000', '203040000000000000000000',
              '200300000400000000000000', '204350000400020000000000', '203440000500200000000000', '020005540004000000000000',
              '020003335053000000000000', '203340000400550000000000', '883343335453550000000000']
NAMES = ('Squire Chemist Knight Archer Monk WhiteMage BlackMage TimeMage Summoner Thief Orator Mystic Geomancer Dragoon '
         'Samurai Ninja Arithmetician Bard Dancer Mime').split()
need = {r + 1: [int(ch, 16) for ch in STOCK_NEED[r]][:20] for r in range(19)}
need[20] = [0] * 12 + [8, 8, 8, 8] + [0] * 4                       # stock Dark Knight row 19: Geo/Drg/Sam/Nin 8
need[21] = [6, 6] + [0] * 18                                       # stock Onion Knight row 20
for e in ET.parse(os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced', 'JobNeedLevelData.xml')).getroot().iter('JobNeedLevel'):
    j = int(e.find('Id').text) + 1                      # Id n is job index n + 1 (Id 3 = Monk, index 4)
    for ch in e:
        if ch.tag in NAMES: need[j][NAMES.index(ch.tag)] = int(ch.text)
stock = sqlite3.connect(os.path.join(WORK, 'stock.sqlite'))
# Pairs with no stock arrow that JobTreePanels.cs draws (NewArrows): (job, required job) -> position code, the side of the
# required panel whose "Lv." board shows the level (1 left, 2 right, 3 bottom, 4 top); a side another arrow already uses
# is only shared at the same level. Samurai also lists Archer a second time with code 5 (see below).
NEW_ARROWS = {(8, 6): 2,      # Black -> Summoner, right
              (10, 5): 1,     # White -> Orator, left
              (13, 2): 3,     # Knight -> Dragoon, bottom (shared with Monk, level 2)
              (14, 3): 2,     # Archer -> Samurai, right (shared with Ninja, level 2)
              (15, 4): 1,     # Monk -> Ninja, left
              (16, 8): 1,     # Summoner -> Arithmetician, left
              (17, 12): 4,    # Geomancer -> Bard, top
              (18, 10): 1}    # Orator -> Dancer, left
for j in range(1, 22):
    if j >= 20:
        req = [(n, v) for n, v in enumerate(need[j]) if v >= 2]
        c.execute('update GeneralJob set RequiredJobIds=?, RequiredJobLevels=?, RequiredJobPositions=? where Key=?',
                  (json.dumps([n for n, _ in req], separators=(',', ':')), json.dumps([v for _, v in req], separators=(',', ':')),
                   json.dumps([7] * len(req), separators=(',', ':')), j))
        print(('DarkKnight' if j == 20 else 'OnionKnight').ljust(14), ', '.join(f'{NAMES[n]} {v}' for n, v in req))
        continue
    ids0, lv0, pos0 = (json.loads(x) for x in stock.execute(
        'select RequiredJobIds, RequiredJobLevels, RequiredJobPositions from GeneralJob where Key=?', (j,)).fetchone())
    arrow = dict(zip(ids0, pos0))
    req = [(n, v) for n, v in enumerate(need[j]) if v >= 2]
    ids = [n for n, _ in req]; lv = [v for _, v in req]; pos = [arrow.get(n, NEW_ARROWS.get((j, n), 7)) for n in ids]
    if j == 14 and 3 in ids:                            # Samurai: Archer again, code 5 = the "LineArcherLv02" piece
        ids.append(3); lv.append(lv[ids.index(3)]); pos.append(5)
    c.execute('update GeneralJob set RequiredJobIds=?, RequiredJobLevels=?, RequiredJobPositions=? where Key=?',
              (json.dumps(ids, separators=(',', ':')), json.dumps(lv, separators=(',', ':')), json.dumps(pos, separators=(',', ':')), j))
    print(f'{NAMES[j]:14}', ', '.join(f'{NAMES[n]} {v}{"" if p != 7 else " (no arrow)"}' for n, v, p in zip(ids, lv, pos)))
c.commit(); c.close()
out = os.path.join(WORK, 'out'); run('sqlite-to-nxd', '-i', db, '-o', out)
shutil.copy(os.path.join(out, 'generaljob.nxd'), OUT); print('wrote', OUT)
