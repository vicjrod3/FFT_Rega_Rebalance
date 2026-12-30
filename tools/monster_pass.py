"""N3 monster pass (2026-12-30): every monster family's stats and skills against the 6-hit pacing.
Reads (read-only): the game exe (job table 0x785E30, monster skillsets 0x67F4C0, action records 0x789620, start row 3 of
the spawn stats 0x67F7D0 / 0x67F800; layouts from skeewirt's fft-tic-reference, CC BY 4.0) and our own tables (JobData.xml,
MonsterJobCommandData.xml, SpawnData.xml, overrideabilityactiondata / ability / job .nxd). Writes balance/monster_pass.csv
and balance/monster_pass.json, prints markdown tables for research/monster_pass.md.
Model (same as tools/formula_curves.py): stat = grow(raw, C, level) x M% >> 14; core x0.65, spread averaged out.
- Monster spawn raw: HP 120 + 0..3 (our SpawnData), PA and MA 5 + 0..1, Speed 5 (exe start row 3): averages used.
- Monster Brave 60 (spawned monsters roll 45..74), Faith 60. Target: a same-level Squire (65 HP base, x158, flat armour 33),
  Brave 70, Faith 65.
- Monster Attack (natural weapon, damage core, N3 M1): XA = PA x (Brave + 130) x 5.5 / 400 (whole number), YA 2, x 0.65.
- N3 M4b: Choco Pellets, Spin Punch, the Grenade's Bomblet, Feral Spin, Heave, Cat Scratch = 1.3 attacks, Tail Sweep 1.5
  (MonkArts.Percent49). N3 M4: the monster-only formula 78 skills = MA x 5.5 x 1.0 / 1.5 (DamageCore.MonsterSkill).
- One player hit = the target's HP / 6 (the pacing rule); a monster should take ~6 of those too.
Usage: <re-venv python> -I -X utf8 tools/monster_pass.py <FF16Tools.CLI.exe> <work dir>"""
import csv, json, os, shutil, sqlite3, subprocess, sys, xml.etree.ElementTree as ET
import pefile

TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
TAB = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
NXD = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'nxd')
EXE = r'C:/Program Files (x86)/Steam/steamapps/common/FINAL FANTASY TACTICS - The Ivalice Chronicles/FFT_enhanced.exe'
img = pefile.PE(EXE, fast_load=True).get_memory_mapped_image()

LEVELS = (10, 30, 50)
CORE, M_BRAVE, M_FAITH, T_FAITH = 0.65, 60, 60, 65


def grow(base, c, l):
    raw = int(base * 16384)
    for lv in range(1, l):
        raw += raw // (c + lv)
    return raw


def stat(base, c, m, l): return grow(base, c, l) * m // 1638400
def squire_hp(l): return stat(65, 30, 158, l) + 33
def hit(l): return squire_hp(l) / 6


def sqlite_of(name):
    d = os.path.join(WORK, name); shutil.rmtree(d, ignore_errors=True); os.makedirs(os.path.join(d, 'in'))
    shutil.copy(os.path.join(NXD, name + '.nxd'), os.path.join(d, 'in'))
    db = os.path.join(d, 'db.sqlite')
    subprocess.run([TOOL, 'nxd-to-sqlite', '-i', os.path.join(d, 'in'), '-o', db, '-g', 'fft'], check=True,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    return sqlite3.connect(db)


def xml(p):
    return {int(e.find('Id').text): {c.tag: c.text for c in e} for e in ET.parse(p).getroot().find('Entries')}


jx, mx = xml(os.path.join(TAB, 'JobData.xml')), xml(os.path.join(TAB, 'MonsterJobCommandData.xml'))
spawn = xml(os.path.join(TAB, 'SpawnData.xml')).get(3, {})
jobs = {r[0]: r[1] for r in sqlite_of('job.en').execute('select Key, Name from "Job-en"')}
abil = {r[0]: r[1] for r in sqlite_of('ability.en').execute('select Key, Name from "Ability-en"')}
ov = {r[0]: r for r in sqlite_of('overrideabilityactiondata').execute(
    'select Key, Range, EffectArea, Vertical, Element, Formula, X, Y, InflictStatus, CT, MPCost from OverrideAbilityActionData')}

base = img[0x67F7D0 + 12 * 3: 0x67F7D0 + 12 * 3 + 5]; span = img[0x67F800 + 5 * 3: 0x67F800 + 5 * 3 + 5]
RAW = {'HP': int(spawn.get('HP', base[0])) + span[0] / 2, 'SP': base[2] + span[2] / 2, 'PA': base[3] + span[3] / 2, 'MA': base[4] + span[4] / 2}
F = {'HPGrowth': 0xE, 'HPMultiplier': 0xF, 'SpeedGrowth': 0x12, 'SpeedMultiplier': 0x13, 'PAGrowth': 0x14, 'PAMultiplier': 0x15,
     'MAGrowth': 0x16, 'MAMultiplier': 0x17, 'Move': 0x18}


def action(a):
    if a > 367: return None
    r = img[0x789620 + 20 * a: 0x789620 + 20 * a + 14]
    rec = dict(range=r[0], area=r[1], vert=r[2], element=r[7], formula=r[8], x=r[9], y=r[10], inflict=r[11], ct=r[12], mp=r[13])
    o = ov.get(a)
    if o:
        for k, v in zip(('range', 'area', 'vert', 'element', 'formula', 'x', 'y', 'inflict', 'ct', 'mp'), o[1:]):
            if v is not None and v >= 0: rec[k] = v
    return rec


POWER10 = 55  # WeaponHooks.MonsterFistPower10
PHYS = {266: 130, 272: 130, 225: 130, 321: 130, 331: 130, 281: 130, 336: 150}                   # MonkArts.Percent49
MAGIC = {a: 100 for a in (276, 278, 279, 291, 292, 293, 294, 308, 315, 322)}                     # MonkArts.MonsterMagicPercent
MAGIC.update({a: 150 for a in (267, 324, 334, 337, 338, 339, 342, 343, 344)})
def xa(pa): return max(1, int(pa * (M_BRAVE + 130) * POWER10 / 4000))
def attack(pa): return xa(pa) * 2 * CORE


def damage(f, x, y, pa, ma, a=0):
    """Average HP damage of the formulas monsters use; None = not a stat-based damage formula."""
    if a in PHYS: return max(1, xa(pa) * PHYS[a] // 100) * 2 * CORE
    if a in MAGIC: return ma * POWER10 * MAGIC[a] / 1000 * CORE
    if f in (1, 2, 3, 5, 6, 7): return attack(pa)                       # weapon formula on bare hands
    if f == 49: return pa * (pa + y) / 2 * CORE
    if f == 55: return pa * (y + 1) / 2 * CORE                           # PA x 1..Y
    if f == 78: return ma * y * CORE
    if f == 8: return ma * y * M_FAITH * T_FAITH / 10000 * CORE
    if f == 31: return ma * y * (100 - M_FAITH) * (100 - T_FAITH) / 10000 * CORE
    if f == 36: return (pa + ma) * 13 / 8 * 2 * CORE                     # GeomancyCore
    if f == 50: return attack(pa) * 0.5 * 3                              # Pummel: 2-4 blows of half a hit (MonkArts)
    return None


NOTE = {9: '% of HP', 13: 'revive', 14: 'death', 67: 'by HP lost', 69: 'by HP lost', 71: '% drain', 77: '% drain', 79: 'by HP lost',
        82: 'self-KO, by HP', 83: '% of HP', 60: 'max HP / 5 heal', 68: 'MP-based', 33: 'formula 33 (check)'}

out = []
for j in range(94, 160):
    row = img[0x785E30 + 49 * j: 0x785E30 + 49 * j + 49]
    ss = row[0]
    if not 176 <= ss <= 223: continue
    van = {k: row[o] for k, o in F.items()}
    cur = dict(van)
    for k, v in jx.get(j, {}).items():
        if k in cur: cur[k] = int(v)
    srow = img[0x67F4C0 + 5 * (ss - 176): 0x67F4C0 + 5 * (ss - 176) + 5]
    ids = [srow[1 + i] | (((srow[0] >> (7 - i)) & 1) << 8) for i in range(4)]
    for i in range(4):
        v = mx.get(ss, {}).get(f'AbilityId{i + 1}')
        if v is not None: ids[i] = int(v)
    m = dict(job=j, name=jobs.get(j, f'job {j}'), van=van, cur=cur, levels={})
    m['skills'] = [dict(id=a, name=abil.get(a, str(a)), **(action(a) or {})) for a in ids if a]
    for l in LEVELS:
        hp = stat(RAW['HP'], cur['HPGrowth'], cur['HPMultiplier'], l)
        pa = stat(RAW['PA'], cur['PAGrowth'], cur['PAMultiplier'], l)
        ma = stat(RAW['MA'], cur['MAGrowth'], cur['MAMultiplier'], l)
        sp = stat(RAW['SP'], cur['SpeedGrowth'], cur['SpeedMultiplier'], l)
        atk = attack(pa)
        sk = []
        for s in m['skills']:
            d = damage(s.get('formula'), s.get('x'), s.get('y'), pa, ma, s['id'])
            sk.append(dict(name=s['name'], dmg=None if d is None else round(d, 1), ratio=None if d is None else round(d / atk, 2),
                           hits=None if d is None else round(d / hit(l), 2),
                           note=NOTE.get(s.get('formula'), '')))
        m['levels'][l] = dict(hp=hp, pa=pa, ma=ma, sp=sp, atk=round(atk, 1), human_hits=round(squire_hp(l) / atk, 1),
                              player_hits=round(hp / hit(l), 1), skills=sk)
    out.append(m)

os.makedirs(os.path.join(ROOT, 'balance'), exist_ok=True)
json.dump(out, open(os.path.join(ROOT, 'balance', 'monster_pass.json'), 'w', encoding='utf-8'), indent=1)
with open(os.path.join(ROOT, 'balance', 'monster_pass.csv'), 'w', newline='', encoding='utf-8') as f:
    w = csv.writer(f)
    w.writerow(['job', 'monster', 'level', 'hp', 'pa', 'ma', 'speed', 'attack', 'attacks_to_ko_squire', 'player_hits_to_kill',
                'skill', 'skill_damage', 'skill_vs_attack', 'note'])
    for m in out:
        for l, v in m['levels'].items():
            for s in v['skills']:
                w.writerow([m['job'], m['name'], l, v['hp'], v['pa'], v['ma'], v['sp'], v['atk'], v['human_hits'], v['player_hits'],
                            s['name'], s['dmg'], s['ratio'], s['note']])

print('target Squire HP', [squire_hp(l) for l in LEVELS], 'one hit', [round(hit(l), 1) for l in LEVELS], 'raw', RAW)
print('| Monster | HP Lv10/30/50 | player hits to kill | Attack | attacks to KO a Squire | strongest skill (hits, Lv30) |')
print('|---|---|---|---|---|---|')
for m in out:
    L = m['levels']
    best = max((s for s in L[30]['skills'] if s['ratio'] is not None), key=lambda s: s['ratio'], default=None)
    bs = f"{best['name']} {best['hits']} hits" if best else '-'
    print(f"| {m['name']} | {L[10]['hp']}/{L[30]['hp']}/{L[50]['hp']} | {L[10]['player_hits']}/{L[30]['player_hits']}/{L[50]['player_hits']} | "
          f"{L[10]['atk']:.0f}/{L[30]['atk']:.0f}/{L[50]['atk']:.0f} | {L[10]['human_hits']}/{L[30]['human_hits']}/{L[50]['human_hits']} | {bs} |")
