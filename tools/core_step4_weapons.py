"""Core build step 4 (2.36.0): weapon powers on the family baseline (balance/Regabond_balance_results_2026-12-28.xlsx,
Weapons tab, Regabond's review 2026-12-28: whole numbers, early items on the same baseline, legendaries keep their unique
effect and get at most +10%, which rounds away at these powers). Ranges: crossbows 3, guns 7 (bows keep 5, longbows 6).
Throwing stars and bombs (Throw, Speed x WP) are left alone. Edits ItemWeaponData.xml (base and Options/Base) and the
WotL overrides (power only). Idempotent.
"""
import csv, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
WP = {'Knife': 4, 'NinjaBlade': 3, 'Sword': 5, 'KnightSword': 7, 'Katana': 4, 'Axe': 7, 'Rod': 2, 'Staff': 3, 'Flail': 7,
      'Gun': 5, 'Crossbow': 6, 'Bow': 4, 'Instrument': 4, 'Book': 4, 'Polearm': 5, 'Pole': 4, 'Bag': 4, 'Cloth': 4, 'FellSword': 5}
RANGE = {'Crossbow': 3, 'Gun': 7}
rows = list(csv.DictReader(open(os.path.join(ROOT, 'balance', 'equipment_audit.csv'), encoding='utf-8-sig')))
CAT = {int(r['Id']): r['Category'] for r in rows if r['Kind'] == 'Weapon'}


def set_field(block, name, value):
    if re.search(rf'<{name}>-?\d+</{name}>', block):
        return re.sub(rf'<{name}>-?\d+</{name}>', f'<{name}>{value}</{name}>', block, count=1)
    m = re.search(r'(\r?\n)(\s*)</ItemWeapon>', block)
    nl, ind = m.group(1), m.group(2)
    return block[:m.start()] + f'{nl}{ind}  <{name}>{value}</{name}>' + block[m.start():]


def edit(path, ranges, all_ids):
    raw = open(path, 'rb').read(); bom = raw.startswith(b'\xef\xbb\xbf'); s = raw.decode('utf-8-sig')
    seen, n = set(), 0
    def blk(m):
        nonlocal n
        b = m.group(0); i = int(re.search(r'<Id>(\d+)</Id>', b).group(1)); seen.add(i)
        cat = CAT.get(i)
        if cat not in WP: return b
        nb = set_field(b, 'Power', WP[cat])
        if ranges and cat in RANGE: nb = set_field(nb, 'Range', RANGE[cat])
        n += nb != b
        return nb
    s = re.sub(r'<ItemWeapon>.*?</ItemWeapon>', blk, s, flags=re.S)
    nl = '\r\n' if '\r\n' in s else '\n'
    add = []
    for i in sorted(all_ids - seen):
        cat = CAT[i]
        lines = [f'    <ItemWeapon>', f'      <Id>{i}</Id>', f'      <Power>{WP[cat]}</Power>']
        if ranges and cat in RANGE: lines.append(f'      <Range>{RANGE[cat]}</Range>')
        lines.append('    </ItemWeapon>'); add.append(nl.join(lines))
    if add:
        k = s.rindex('</Entries>'); s = s[:k] + (nl.join(add) + nl + '  ').lstrip(' ') + s[k:] if False else s[:k].rstrip(' ') + nl.join(add) + nl + '  ' + s[k:]
        n += len(add)
    open(path, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
    print(f'{n:3} row(s): {os.path.relpath(path, MOD)}')


vanilla_ids = {i for i, c in CAT.items() if c in WP and i < 128}
wotl_ids = {i for i, c in CAT.items() if c in WP and i >= 256}
for p in (os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced', 'ItemWeaponData.xml'),
          os.path.join(MOD, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced', 'ItemWeaponData.xml')):
    edit(p, True, vanilla_ids)
edit(os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced', 'WotLItemWeaponData.xml'), False, wotl_ids)
