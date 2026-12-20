"""Tunes monster job PA multipliers per family (balance/playtest_1.md, 2.4.3).

Target: a monster's normal attack (unarmed: PA x floor(PA x Brave/100)) needs about 6 hits to KO an on-level party unit of
average geared HP (mean of a heavy-armor Knight and a clothes Mediator, shop gear).
Each family's members are taken at tier levels 10 / 25 / 45 (first / second / third member). Each member gets the geometric mean of
its family factor and its own fit: family shape is kept, outliers move toward 6 hits. No multiplier goes up. The model is calibrated to play: Bomb at Lv11 hit about 35.
Usage: python -I tools/tune_monster_pa.py <vanilla TableData dir> [--write]
"""
import math
import re
import sys

sys.argv, WRITE = [a for a in sys.argv if a != '--write'], '--write' in sys.argv
sys.argv = sys.argv[:2] + [None]
import importlib.util  # noqa: E402

spec = importlib.util.spec_from_file_location('pm', 'tools/playtest_model.py')
VAN = sys.argv[1]

import xml.etree.ElementTree as ET  # noqa: E402

BASE = 'FFT.Regabonds.Rebalance/Options/Base/FFTIVC/tables/enhanced/JobData.xml'


def load(p):
    return {int(e.find('Id').text): {c.tag: c.text for c in e} for e in ET.parse(p).getroot().find('Entries')}


vj, rj = load(VAN + '/JobData.xml'), load(BASE)
names = {}
for line in open(VAN + '/JobData.xml', encoding='utf-8'):
    m = re.search(r'<Id>(\d+)</Id> <!-- ([^/]+?) /', line)
    if m:
        names[int(m.group(1))] = m.group(2).strip()


def jv(i, k):
    return int(rj.get(i, {}).get(k, vj[i][k]))


def stat(base, growth, mult, level):
    raw = base * 16384
    for lv in range(1, level):
        raw += raw // (growth + lv)
    return raw * mult // 1638400


BRAVE = 70


def hit(i, level, mult):
    pa = stat(5, jv(i, 'PAGrowth'), mult, level)
    return pa * (pa * BRAVE // 100)


# Average on-level geared party HP (from playtest_model.py, shop gear): Knight / Mediator
PARTY_PTS = [(10, (153 + 112) / 2), (25, (291 + 202) / 2), (45, (410 + 282) / 2)]


def party_hp(level):
    """Linear between the modelled points (playtest_model.py), extended past both ends."""
    pts = PARTY_PTS
    for (a, ha), (b, hb) in zip(pts, pts[1:]):
        if level <= b or (a, ha) == pts[-2]:
            return ha + (hb - ha) * (level - a) / (b - a)
CALIB = 35 / hit(100, 11, jv(100, 'PAMultiplier'))  # observed Bomb hit / model
# Rough encounter level of each family's three members (story and random battles).
TIER = {94: (8, 20, 35), 97: (8, 20, 35), 100: (10, 25, 40), 103: (8, 20, 35), 106: (12, 25, 40), 109: (10, 25, 40),
        112: (12, 25, 40), 115: (10, 25, 40), 118: (10, 25, 40), 121: (15, 30, 45), 124: (15, 30, 45),
        127: (20, 30, 45), 130: (20, 35, 45), 133: (30, 40, 50), 136: (25, 35, 45), 139: (35, 45, 50)}
FAMILIES = [list(range(s, s + 3)) for s in range(94, 142, 3)]
SPREAD = range(-2, 3)  # average over nearby levels: integer PA makes single levels jumpy


def hits(i, level, mult):
    return sum(party_hp(level + d) / max(1, hit(i, level + d, mult) * CALIB) for d in SPREAD) / len(SPREAD)


def target(level):
    return party_hp(level) / 6 / CALIB


print(f'calibration: model x{CALIB:.2f} = play')
new = {}
rows = []
for fam in FAMILIES:
    logs = []
    for i, lv in zip(fam, TIER[fam[0]]):
        logs.append(math.log(math.sqrt(hits(i, lv, jv(i, 'PAMultiplier')) / 6)))
    f_fam = math.exp(sum(logs) / len(logs))
    for (i, lv), lg in zip(zip(fam, TIER[fam[0]]), logs):
        # Half family factor (keeps the family's shape), half the member's own fit (pulls outliers toward 6 hits).
        f = min(1.0, math.sqrt(f_fam * math.exp(lg)))
        old = jv(i, 'PAMultiplier')
        new[i] = max(1, round(old * f))
        h_old, h_new = hits(i, lv, old), hits(i, lv, new[i])
        rows.append((names[i], int(vj[i]['PAMultiplier']), old, new[i], lv, h_old, h_new))
print('| Monster | Vanilla | 2.4.2 | 2.4.3 | Tier Lv | Hits to KO avg party unit: 2.4.2 -> 2.4.3 |')
print('|---|---|---|---|---|---|')
for r in rows:
    print(f'| {r[0]} | {r[1]} | {r[2]} | **{r[3]}** | {r[4]} | {r[5]:.1f} -> {r[6]:.1f} |')

if WRITE:
    text = open(BASE, encoding='utf-8', newline='').read()
    for i, m in new.items():
        pat = re.compile(r'(<Id>' + str(i) + r'</Id>.*?)(</Job>)', re.S)
        blk = pat.search(text)
        body = blk.group(1)
        if '<PAMultiplier>' in body:
            body2 = re.sub(r'<PAMultiplier>\d+</PAMultiplier>', f'<PAMultiplier>{m}</PAMultiplier>', body)
        else:
            ind = re.search(r'\n(\s*)<', body).group(1)
            nl = '\r\n' if '\r\n' in body else '\n'
            body2 = body.rstrip(' ') + f'{ind}<PAMultiplier>{m}</PAMultiplier>{nl}    '
            body2 = body.rstrip(' ').rstrip('\r\n') + f'{nl}{ind}<PAMultiplier>{m}</PAMultiplier>{nl}    '
        if m == jv(i, 'PAMultiplier'):
            continue
        text = text[:blk.start()] + body2 + blk.group(2) + text[blk.end():]
    open(BASE, 'w', encoding='utf-8', newline='').write(text)
    print('written', BASE)
