"""Level comparison model for balance/level_comparison.xlsx: vanilla vs 2.4.2 vs 2.4.3 vs current, with on-level gear.

Writes one CSV per sheet into <out dir>; tools/level_comparison_xlsx.ps1 assembles them in Excel.
Usage: python -I tools/level_comparison.py <vanilla TableData dir> <2.4.2 tables dir> <2.4.3 tables dir> <out dir>

Model (FFT formulas):
- Stats: raw = base*16384, each level-up adds raw // (growth + level); shown = raw*mult // 1638400.
  Vanilla humans = average of male (30/14/5/4, Sp 6) and female (28/15/4/5) units; Regabond = 30/16/4/3 for both.
  Monsters 35/8/5/5 Sp 5 (Regabond MP 20).
- Gear: best head (helmet, else hat) and body (armor, else clothing, else robe) HP the job can wear, RequiredLevel <= level,
  shop items only below Lv60 (Lv60 = anything, like auto-equipped late enemies). Shields and accessories left out.
- Weapon: best power in the family with RequiredLevel <= level (shop items below Lv60).
- Damage formulas by weapon family; Brave and Faith 70; innates applied (Attack Boost x4/3, Brawler x1.5 on fists,
  Doublehand x2 on one-handed swords/katanas, Magick Boost x4/3).
- Expected hits: target's class evasion (front attack) lowers physical hits; spells ignore it.
- Monster attacks: PA x floor(PA x Brave/100), x1.25 calibration to play (Bomb ~35 at Lv11).
"""
import csv
import os
import re
import sys
import xml.etree.ElementTree as ET

VAN, V242, V243, OUT = sys.argv[1:5]
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASE = os.path.join(REPO, 'FFT.Regabonds.Rebalance', 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced')
LIVE = os.path.join(REPO, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')
LEVELS = [5, 10, 15, 20, 25, 35, 45, 60]
BRAVE = FAITH = 70
MON_CALIB = 1.25
GENERIC = list(range(74, 94))


def load(path):
    if not os.path.exists(path):
        return {}
    return {int(e.find('Id').text): {c.tag: (c.text or '').strip() for c in e if len(c) == 0}
            for e in ET.parse(path).getroot().find('Entries')}


def names(path):
    return {int(a): b.split(' / ')[0].strip() for a, b in re.findall(r'<Id>(\d+)</Id> <!-- ([^>]*?) -->',
                                                                   open(path, encoding='utf-8').read())}


def merged(table, override_dirs):
    base = load(os.path.join(VAN, table + '.xml'))
    for d in override_dirs:
        for i, row in load(os.path.join(d, table + '.xml')).items():
            base.setdefault(i, {}).update(row)
    return base


JOBNAME = names(os.path.join(VAN, 'JobData.xml'))
ITEMNAME = names(os.path.join(VAN, 'ItemData.xml'))
VERSIONS = {
    'vanilla': [],
    '2.4.2': [V242],
    '2.4.3': [V243],
    '2.4.4': [LIVE, BASE],
}
CUR = '2.4.4'
SPELL_Q = {'vanilla': {'Fire': 14, 'Fira': 18, 'Firaga': 24}, 'regabond': {'Fire': 18, 'Fira': 23, 'Firaga': 31}}


class Version:
    def __init__(self, key):
        self.key = key
        d = VERSIONS[key]
        self.job = merged('JobData', d)
        self.wpn = merged('ItemWeaponData', d)
        self.arm = merged('ItemArmorData', d)
        self.item = merged('ItemData', d)
        spawn = merged('SpawnData', d)
        self.human_bases = [{k: int(spawn[r][k]) for k in ('HP', 'MP', 'Speed', 'PA', 'MA')} for r in (0, 1)]
        self.mon_base = {k: int(spawn[3][k]) for k in ('HP', 'MP', 'Speed', 'PA', 'MA')}
        self.spell_q = SPELL_Q['vanilla' if key == 'vanilla' else 'regabond']

    def jv(self, i, k):
        return int(self.job[i][k])

    def innates(self, i):
        return {int(self.job[i].get(f'InnateAbilityId{n}', 0) or 0) for n in range(1, 5)}

    def equips(self, i):
        return {s.strip() for s in self.job[i].get('EquippableItems', '').split(',')}

    def stat(self, base, i, s, level):
        g, m = self.jv(i, s + 'Growth'), self.jv(i, s + 'Multiplier')
        raw = base * 16384
        for lv in range(1, level):
            raw += raw // (g + lv)
        return raw * m // 1638400

    def unit(self, i, level, monster=False):
        bases = [self.mon_base] if monster else self.human_bases
        out = {}
        for s, b in (('HP', 'HP'), ('PA', 'PA'), ('MA', 'MA'), ('Speed', 'Speed')):
            out[s] = sum(self.stat(bb[b], i, s, level) for bb in bases) / len(bases)
        out['Ev'] = int(self.job[i].get('CharacterEvasion', 0) or 0)
        return out

    def available(self, item_id, level):
        it = self.item.get(item_id, {})
        if int(it.get('RequiredLevel', 99) or 99) > level:
            return False
        return level >= 60 or it.get('ShopAvailability') not in ('Unknown20', 'Blank', None)

    def gear_hp(self, i, level):
        eq = self.equips(i)
        total = 0
        for cats in (('Helmet', 'Hat'), ('Armor', 'Clothing', 'Robe')):
            best = 0
            for aid, a in self.arm.items():
                item_id = aid + 144
                cat = self.item.get(item_id, {}).get('ItemCategory')
                if cat in cats and cat in eq and self.available(item_id, level):
                    best = max(best, int(a['HPBonus']))
            total += best
        return total

    def weapon(self, family, level):
        best = None
        for wid, w in self.wpn.items():
            if self.item.get(wid, {}).get('ItemCategory') == family and self.available(wid, level):
                if best is None or int(w['Power']) > best[1]:
                    best = (wid, int(w['Power']))
        return best


FAMILIES = [  # (label, item category, preferred jobs)
    ('Sword', 'Sword', [76, 74]), ('Knight sword', 'KnightSword', [76]), ('Knife', 'Knife', [83, 84]),
    ('Ninja blade', 'NinjaBlade', [87]), ('Katana', 'Katana', [88]), ('Axe', 'Axe', [74, 76]),
    ('Flail', 'Flail', [76, 74, 79]), ('Spear', 'Polearm', [85]), ('Rod', 'Rod', [80, 81]), ('Staff', 'Staff', [79]),
    ('Bow', 'Bow', [77]), ('Crossbow', 'Crossbow', [77, 83]), ('Gun', 'Gun', [84, 89]), ('Fist', None, [78]),
]
ATTACK_BOOST, MAGICK_BOOST, BRAWLER, DOUBLEHAND = 465, 467, 472, 476


def damage(v, label, cat, job, level):
    u = v.unit(job, level)
    pa, ma, sp = int(u['PA']), int(u['MA']), int(u['Speed'])
    inn = v.innates(job)
    if cat is None:  # fists
        d = pa * (pa * BRAVE // 100)
        if BRAWLER in inn:
            d = d * 3 // 2
        return d, 'unarmed'
    w = v.weapon(cat, level)
    if not w:
        return None, '-'
    wp = w[1]
    if cat in ('Sword', 'Polearm', 'Crossbow', 'Rod'):
        d = pa * wp
    elif cat in ('KnightSword', 'Katana'):
        d = (pa * BRAVE // 100) * wp
    elif cat in ('Knife', 'NinjaBlade', 'Bow'):
        d = (pa + sp) // 2 * wp
    elif cat in ('Axe', 'Flail'):
        d = (pa + 1) / 2 * wp
    elif cat == 'Staff':
        d = ma * wp
    elif cat == 'Gun':
        d = wp * wp
    else:
        d = pa * wp
    if DOUBLEHAND in inn and cat in ('Sword', 'Katana', 'KnightSword', 'Axe', 'Flail'):
        d *= 2
    if ATTACK_BOOST in inn:
        d = d * 4 / 3
    return d, f'{ITEMNAME.get(w[0], w[0])} (WP {wp})'


def pick_job(v, cat, prefs):
    for j in prefs:
        if cat is None or cat in v.equips(j):
            return j
    for j in GENERIC:
        if cat in v.equips(j):
            return j
    return None


def spell(v, name, level, job=80):
    u = v.unit(job, level)
    d = int(u['MA']) * v.spell_q[name] * FAITH // 100 * FAITH // 100
    if MAGICK_BOOST in v.innates(job):
        d = d * 4 / 3
    return d


def avg_enemy(v, level):
    hp = [v.unit(j, level)['HP'] + v.gear_hp(j, level) for j in GENERIC]
    ev = [v.unit(j, level)['Ev'] for j in GENERIC]
    return sum(hp) / len(hp), sum(ev) / len(ev)


MONSTERS = [('Chocobo', 94), ('Goblin', 97), ('Bomb', 100), ('Red Panther', 103), ('Skeleton', 109), ('Ghoul', 112),
            ('Minotaur', 128), ('Behemoth', 133), ('Dragon', 136), ('Red Dragon', 138), ('Tiamat', 141)]


def mon_attack(v, i, level):
    pa = int(v.unit(i, level, monster=True)['PA'])
    return pa * (pa * BRAVE // 100) * MON_CALIB


def write(name, rows):
    with open(os.path.join(OUT, name + '.csv'), 'w', encoding='utf-8-sig', newline='') as f:
        csv.writer(f).writerows(rows)


def r1(x):
    return '' if x is None else round(x, 1)


def main():
    os.makedirs(OUT, exist_ok=True)
    vs = {k: Version(k) for k in VERSIONS}
    head = ['', 'Version'] + [f'Lv{l}' for l in LEVELS]

    # 1. Human HP with gear
    rows = [['Job', 'Version'] + [f'Lv{l}' for l in LEVELS]]
    for j in GENERIC:
        for k, v in vs.items():
            rows.append([JOBNAME[j], k] + [round(v.unit(j, l)['HP'] + v.gear_hp(j, l)) for l in LEVELS])
    rows.append([])
    rows.append(['Gear HP alone (best head + body), Knight / Black Mage'])
    for j in (76, 80):
        for k, v in vs.items():
            rows.append([JOBNAME[j] + ' gear', k] + [v.gear_hp(j, l) for l in LEVELS])
    write('2_HP_Humans', rows)

    # 2. Monster HP
    rows = [['Monster', 'Version'] + [f'Lv{l}' for l in LEVELS]]
    for n, i in MONSTERS:
        for k, v in vs.items():
            rows.append([n, k] + [round(v.unit(i, l, True)['HP']) for l in LEVELS])
    write('3_HP_Monsters', rows)

    # 3. Damage per weapon family vs an average enemy of the same level
    dmg_rows = [['Weapon family', 'Job', 'Version'] + [f'Lv{l}' for l in LEVELS]]
    htk_rows = [['Attack', 'Version'] + [f'Lv{l}' for l in LEVELS]]
    wpn_rows = [['Weapon family', 'Version'] + [f'Lv{l}' for l in LEVELS]]
    chart = [['Level'] + [f[0] for f in FAMILIES] + ['Fire', 'Fira', 'Firaga']]
    chart_data = {}
    for label, cat, prefs in FAMILIES:
        for k, v in vs.items():
            j = pick_job(v, cat, prefs)
            ds, ws, hs = [], [], []
            for l in LEVELS:
                d, wname = damage(v, label, cat, j, l) if j else (None, '-')
                hp, ev = avg_enemy(v, l)
                ds.append(r1(d)); ws.append(wname)
                h = None if not d else hp / (d * (100 - ev) / 100)
                hs.append(r1(h))
                if k == CUR:
                    chart_data.setdefault(l, {})[label] = r1(h)
            dmg_rows.append([label, JOBNAME.get(j, '-'), k] + ds)
            wpn_rows.append([label, k] + ws)
            htk_rows.append([f'{label} ({JOBNAME.get(j, "-")})', k] + hs)
    for name in ('Fire', 'Fira', 'Firaga'):
        for k, v in vs.items():
            ds = [r1(spell(v, name, l)) for l in LEVELS]
            dmg_rows.append([name, 'Black Mage', k] + ds)
            hs = [r1(avg_enemy(v, l)[0] / spell(v, name, l)) for l in LEVELS]
            htk_rows.append([f'{name} (Black Mage)', k] + hs)
            if k == CUR:
                for l, h in zip(LEVELS, hs):
                    chart_data[l][name] = h
    dmg_rows.append([])
    dmg_rows.append(['Average enemy of the same level (generic jobs, geared): HP / class evasion %'])
    for k, v in vs.items():
        dmg_rows.append(['Average enemy', 'HP', k] + [round(avg_enemy(v, l)[0]) for l in LEVELS])
        dmg_rows.append(['Average enemy', 'Evasion %', k] + [round(avg_enemy(v, l)[1], 1) for l in LEVELS])
    write('4_Damage', dmg_rows)
    write('5_Weapons_used', wpn_rows)
    write('6_Hits_to_kill', htk_rows)
    for l in LEVELS:
        chart.append([l] + [chart_data[l].get(c, '') for c in chart[0][1:]])
    write('9_Chart_data', chart)

    # 4. Monster attacks vs an average geared party unit
    rows = [['Monster', 'Version', 'Measure'] + [f'Lv{l}' for l in LEVELS]]
    for n, i in MONSTERS:
        for k, v in vs.items():
            hits, dm = [], []
            for l in LEVELS:
                d = mon_attack(v, i, l)
                hp, ev = avg_enemy(v, l)
                dm.append(round(d))
                hits.append(r1(hp / (d * (100 - ev) / 100)) if d else '')
            rows.append([n, k, 'normal attack damage'] + dm)
            rows.append([n, k, 'hits to KO avg geared unit'] + hits)
    write('7_Monster_attacks', rows)

    # 5. Hits-to-kill matrix (2.4.3), attackers x targets, at Lv10 / 25 / 45
    v = vs[CUR]
    targets = [('Avg human', None)] + [(JOBNAME[j], j) for j in (76, 80, 78)] + [(n, i) for n, i in MONSTERS]
    rows = []
    for l in (10, 25, 45):
        rows.append([f'Level {l} ({CUR}): normal hits to kill, rows = attacker, columns = target'])
        rows.append(['Attacker'] + [t[0] for t in targets])
        attackers = []
        for label, cat, prefs in FAMILIES:
            j = pick_job(v, cat, prefs)
            d, _ = damage(v, label, cat, j, l) if j else (None, '')
            attackers.append((f'{label} ({JOBNAME.get(j, "-")})', d, True))
        for name in ('Fire', 'Fira', 'Firaga'):
            attackers.append((f'{name} (Black Mage)', spell(v, name, l), False))
        for n, i in MONSTERS:
            attackers.append((f'{n} attack', mon_attack(v, i, l), True))
        for an, d, physical in attackers:
            row = [an]
            for tn, ti in targets:
                if ti is None:
                    hp, ev = avg_enemy(v, l)
                elif ti >= 94:
                    u = v.unit(ti, l, True); hp, ev = u['HP'], u['Ev']
                else:
                    u = v.unit(ti, l); hp, ev = u['HP'] + v.gear_hp(ti, l), u['Ev']
                row.append(r1(hp / (d * ((100 - ev) / 100 if physical else 1))) if d else '')
            rows.append(row)
        rows.append([])
    write('8_Matrix_' + CUR, rows)

    # Calibration
    v2 = vs['2.4.2']
    med = v2.unit(84, 11)
    ks = int(v2.wpn[78]['Power'])
    bomb = mon_attack(v2, 100, 11)
    skel = mon_attack(v2, 109, 11)
    bow = damage(v2, 'Bow', 'Bow', 77, 11)
    rows = [['Observation (Regabond, Lv11, 2.4.2)', 'Seen in play', 'Model', 'Note'],
            ['Mediator + Knightslayer vs Skeleton', 12, int(med['PA']) * ks, f'PA {int(med["PA"])} x WP {ks}; exact match'],
            ['Bomb normal attack', '30-40', round(bomb), f'raw model {round(bomb / MON_CALIB)} x {MON_CALIB} calibration'],
            ['Skeleton normal attack', '30-40', round(skel), 'same calibration'],
            ['Bomb fire skill', 'about 18', '', 'MA-based; not modelled, unchanged in 2.4.3'],
            ['Archer bow', 'about right', round(bow[0]), bow[1]],
            [],
            [CUR + ' versus the same fight'],
            ['Mediator + Knightslayer', '', int(vs[CUR].unit(84, 11)['PA']) * int(vs[CUR].wpn[78]['Power']), f'WP {vs[CUR].wpn[78]["Power"]}'],
            ['Bomb normal attack', '', round(mon_attack(vs[CUR], 100, 11)), f'PA multiplier {vs[CUR].jv(100, "PAMultiplier")}'],
            ['Skeleton normal attack', '', round(mon_attack(vs[CUR], 109, 11)), f'PA multiplier {vs[CUR].jv(109, "PAMultiplier")}']]
    write('1_Calibration', rows)
    print('written to', OUT)


main()
