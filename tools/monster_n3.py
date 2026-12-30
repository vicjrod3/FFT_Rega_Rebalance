"""N3 monster pass, build (Regabond 2026-12-30; research/monster_pass.md). Idempotent: every value is absolute.
- M1: monster PA multipliers x1.335 and MA x1.092 of the pre-N3 values (OLD below), so monster PA and MA average about
  110% of a human's (raw 6, C 40, M 100) at Lv10/30/50. The natural power 5.5 is in WeaponHooks.FistXa.
- M2: HP multipliers so small monsters take about 6 player hits and big ones about 8.5 (mean of Lv10/30/50).
- M4 (Regabond's refinement): the monster-only MA skills (formula 78) use the natural power too: MA x 5.5 x 1.0 (1.5 for
  breaths and signature spells). Y is set to the nearest whole number (6 / 8) and DamageCore.MonsterSkill rescales the
  result to the exact 5.5 x multiple when the user is a monster.
- M4b: Cat Scratch and Tail Sweep move to formula 49, which MonkArts.Percent49 turns into a share of the monster's attack.
Skills a player job also uses are not touched. Writes JobData.xml (both copies) and every overrideabilityactiondata.nxd.
Needs balance/monster_pass.json (tools/monster_pass.py) for growth constants and skill users.
Usage: python -I -X utf8 tools/monster_n3.py <FF16Tools.CLI.exe> <work dir>"""
import glob, json, os, re, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
PA_K, MA_K = 1.335, 1.092
OLD = {94: (86, 94), 95: (101, 105), 96: (90, 99), 97: (92, 85), 98: (98, 87), 99: (93, 92), 100: (99, 93), 101: (94, 94),
       102: (89, 96), 103: (89, 91), 104: (96, 105), 105: (94, 85), 106: (90, 96), 107: (92, 96), 108: (93, 92), 109: (92, 90),
       110: (93, 110), 111: (87, 100), 112: (94, 105), 113: (97, 106), 114: (88, 110), 115: (93, 89), 116: (103, 95),
       117: (89, 120), 118: (91, 85), 119: (91, 90), 120: (91, 100), 121: (70, 110), 122: (80, 110), 123: (114, 110),
       124: (104, 100), 125: (89, 95), 126: (87, 99), 127: (81, 100), 128: (85, 100), 129: (87, 100), 130: (92, 99),
       131: (87, 110), 132: (80, 95), 133: (79, 105), 134: (80, 100), 135: (80, 90), 136: (86, 100), 137: (81, 105),
       138: (82, 100), 139: (75, 100), 140: (77, 100), 141: (81, 120)}
BIG = set(range(124, 142))  # Dryad .. Tiamat
HIT_SMALL, HIT_BIG = 6.0, 8.5
LO, HI = 1.05, 1.20
KEEP_PA = (121, 122, 123)  # Regabond 2026-12-30: the Pig line keeps its feel (Pig weak, Swine middle, Wild Boar strong): PA only x1.335, no band  # PA / MA band vs a human (raw 6, C 40, M 100)
MA78 = {267: 1.5, 276: 1.0, 278: 1.0, 279: 1.0, 291: 1.0, 292: 1.0, 293: 1.0, 294: 1.0, 308: 1.0, 315: 1.0, 322: 1.0,
        324: 1.5, 334: 1.5, 337: 1.5, 338: 1.5, 339: 1.5, 342: 1.5, 343: 1.5, 344: 1.5}
TO49 = (281, 336)
TO78 = (344,)  # Dark Whisper: formula 94 (runs 30, MA x (MA + Y) / 2, outside the core) -> 78 and the monster rule
HEALY = {269: 6, 318: 6, 319: 1}  # Choco Cure, Life Nymph, Magick Nymph: Y ~ 5.5 x percent (DamageCore.MonsterHeal rescales)
RAW_HP, RAW = 121.5, 5.5


def grow(b, c, l):
    r = int(b * 16384)
    for lv in range(1, l): r += r // (c + lv)
    return r
def stat(b, c, m, l): return grow(b, c, l) * m // 1638400
def hit(l): return (stat(65, 30, 158, l) + 33) / 6


mons = {m['job']: m for m in json.load(open(os.path.join(ROOT, 'balance', 'monster_pass.json'), encoding='utf-8'))}
new = {}
for j, (pa, ma) in OLD.items():
    c = mons[j]['cur']
    t = HIT_BIG if j in BIG else HIT_SMALL
    hits = lambda m: sum(stat(RAW_HP, c['HPGrowth'], m, l) / hit(l) for l in (10, 30, 50)) / 3
    hp = min(range(40, 256), key=lambda m: abs(hits(m) - t))
    v = dict(PAMultiplier=round(pa * PA_K), MAMultiplier=round(ma * MA_K), HPMultiplier=hp)
    # Regabond 2026-12-30 follow-up: every family's PA and MA within 105-120% of a human's (mean of Lv10/30/50), so the
    # skills monsters share with player jobs land right without monster-only changes
    for k in ('PA', 'MA'):
        if k == 'PA' and j in KEEP_PA: continue
        r = sum(stat(RAW, c[k + 'Growth'], v[k + 'Multiplier'], l) / stat(6, 40, 100, l) for l in (10, 30, 50)) / 3
        if not LO <= r <= HI:
            g = min(range(40, 256), key=lambda m: abs(sum(stat(RAW, c[k + 'Growth'], m, l) / stat(6, 40, 100, l) for l in (10, 30, 50)) / 3 - (LO if r < LO else HI)))
            v[k + 'Multiplier'] = g
    new[j] = v

for p in (os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced', 'JobData.xml'),
          os.path.join(MOD, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced', 'JobData.xml')):
    s = open(p, encoding='utf-8', newline='').read(); nl = '\r\n' if '\r\n' in s else '\n'
    for j, vals in new.items():
        m = re.search(rf'(<Job>\s*<Id>{j}</Id>.*?)(\s*</Job>)', s, re.S)
        block = m.group(1)
        for k, v in vals.items():
            if f'<{k}>' in block: block = re.sub(rf'<{k}>\d+</{k}>', f'<{k}>{v}</{k}>', block)
            else: block += f'{nl}      <{k}>{v}</{k}>'
        s = s[:m.start(1)] + block + s[m.end(1):]
    open(p, 'w', encoding='utf-8', newline='').write(s)
    print('JobData:', os.path.relpath(p, MOD))

# M4: Y = natural power x multiple, rounded (DamageCore rescales to the exact value)
ys = {a: round(5.5 * t) for a, t in MA78.items()}
print('MA skill Y:', ys)


def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'overrideabilityactiondata.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0; t = 'OverrideAbilityActionData'
    want = [(a, 'Y', y) for a, y in ys.items()] + [(a, 'Formula', 49) for a in TO49] + [(a, 'Formula', 78) for a in TO78] + \
           [(a, 'Y', y) for a, y in HEALY.items()]
    for k, col, v in want:
        row = c.execute(f'select {col} from {t} where Key=?', (k,)).fetchone()
        if row is None:
            c.execute(f'insert into {t} (Key, unused, Flags12, Flags34, Range, EffectArea, Vertical, Element, Formula, X, Y, '
                      'InflictStatus, CT, MPCost) values (?, 0, "[]", "[]", -1, -1, -1, -1, -1, -1, -1, -1, -1, -1)', (k,))
            c.execute(f'update {t} set {col}=? where Key=?', (v, k)); n += 1
        elif row[0] != v:
            c.execute(f'update {t} set {col}=? where Key=?', (v, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
