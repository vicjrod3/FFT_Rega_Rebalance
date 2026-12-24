"""2.14.0 equipment pass (Regabond's picks from research/equipment_audit.md, 2026-12-24): P3, P11, P12, P13 (raises).

Idempotent: sets values in Regabond's overlay tables, adding an entry/element where it is missing, keeping comments.
Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I tools/apply_2_14.py
"""
import os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
MODDIR = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
LIVE = os.path.join(MODDIR, 'FFTIVC', 'tables', 'enhanced')
BASE = os.path.join(MODDIR, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced')
sys.path.insert(0, HERE)
import equipment_audit as A  # noqa: E402

CH_EV = {'Ch1': 5, 'Ch2': 8, 'Ch3': 10, 'Ch4': 12, 'rare': 15}   # P3: clothing P-Ev / robe M-Ev by chapter

# P13: shield name -> P/M evasion
SHIELDS = {'Buckler': (15, 5), 'Round Shield': (20, 5), 'Bronze Shield': (10, 10), 'Mythril Shield': (10, 20),
           'Golden Shield': (12, 20), 'Ice Shield': (28, 5), 'Flame Shield': (28, 5), 'Diamond Shield': (20, 25),
           'Platinum Shield': (38, 5), 'Crystal Shield': (22, 30), 'Genji Shield': (40, 5), 'Kaiser Shield': (20, 35),
           'Venetian Shield': (25, 38), 'Aegis Shield': (5, 40)}   # 2.15.0: full P13 (magic evasion confirmed to work on spells)
ESCUTCHEON_II = 143                      # P3 trim: 50/40 -> 45/35
CLOAKS = {'Leather Cloak': (18, 8), "Mage's Cloak": (8, 20), 'Elven Cloak': (28, 12), 'Vampire Cape': (15, 35),
          'Featherweave Cloak': (40, 15)}
DEFENDER, DEFENDER_PARRY = 33, 45        # P3 trim: parry 60 -> 45
# P11: WotL Restoration's accessory bonus rows (read by WotL Restoration from our WotLItemEquipBonusData.xml)
WOTL_BONUS = {104: {'PABonus': 1, 'MABonus': 1, 'InnateStatus': 'Haste'},      # Tynar Rouge (was PA/MA +3, Haste+Shell+Protect)
              101: {'SpeedBonus': 0},                                          # Brigand's Gloves (keeps Haste)
              103: {'SpeedBonus': 0}}                                          # Empyreal Armband (keeps its immunities)


def set_value(path, tag, eid, field, value):
    s = open(path, encoding='utf-8-sig').read()
    m = re.search(rf'(<{tag}>\s*<Id>{eid}</Id>.*?)(</{tag}>)', s, re.S)
    if not m:
        entry = f'  <{tag}>\n      <Id>{eid}</Id>\n      <{field}>{value}</{field}>\n    </{tag}>\n  '
        s = s.replace('</Entries>', entry + '</Entries>', 1)
    else:
        body = m.group(1)
        if re.search(rf'<{field}>[^<]*</{field}>', body):
            body = re.sub(rf'<{field}>[^<]*</{field}>', f'<{field}>{value}</{field}>', body, count=1)
        else:
            body = body.rstrip() + f'\n      <{field}>{value}</{field}>\n    '
        s = s[:m.start()] + body + m.group(2) + s[m.end():]
    open(path, 'w', encoding='utf-8').write(s)


def by_name():
    return {it['_name']: (i, it) for i, it in A.ITEMS.items() if isinstance(i, int) and it.get('_name')}


def main():
    names = by_name()
    sub = lambda n: int(names[n][1].get('AdditionalDataId', 0))
    for n, (p, m) in SHIELDS.items():
        f = os.path.join(LIVE, 'ItemShieldData.xml')
        set_value(f, 'ItemShield', sub(n), 'PhysicalEvasion', p); set_value(f, 'ItemShield', sub(n), 'MagicalEvasion', m)
    esc = int(A.ITEMS[ESCUTCHEON_II].get('AdditionalDataId', 0))
    set_value(os.path.join(LIVE, 'ItemShieldData.xml'), 'ItemShield', esc, 'PhysicalEvasion', 45)
    set_value(os.path.join(LIVE, 'ItemShieldData.xml'), 'ItemShield', esc, 'MagicalEvasion', 35)
    for n, (p, m) in CLOAKS.items():
        f = os.path.join(LIVE, 'ItemAccessoryData.xml')
        set_value(f, 'ItemAccessory', sub(n), 'PhysicalEvasion', p); set_value(f, 'ItemAccessory', sub(n), 'MagicalEvasion', m)
    wid = int(A.ITEMS[DEFENDER].get('AdditionalDataId', 0))
    for d in (LIVE, BASE):
        f = os.path.join(d, 'ItemWeaponData.xml')
        if os.path.exists(f):
            set_value(f, 'ItemWeapon', wid, 'Evasion', DEFENDER_PARRY)
    # P3: ItemEvasion.txt ladder for clothing (physical) and robes (magical); every other line kept as is
    ev = os.path.join(MODDIR, 'ItemEvasion.txt')
    lines = open(ev, encoding='utf-8').read().splitlines()
    rows = {r['id']: r for r in A.rows}
    out = []
    for line in lines:
        m = re.match(r'(\d+)\s+(\d+)\s+(\d+)(.*)', line)
        if m and int(m[1]) in rows and rows[int(m[1])]['cat'] in ('Clothing', 'Robe') and rows[int(m[1])]['source'] == 'vanilla':
            r = rows[int(m[1])]
            v = CH_EV[r['chapter']] if r['id'] != 259 else CH_EV['Ch1']   # Akademy Tunic: Ch1
            p, mm = (v, int(m[3])) if r['cat'] == 'Clothing' else (int(m[2]), v)
            line = f'{m[1]} {p} {mm}{m[4]}'
        out.append(line)
    open(ev, 'w', encoding='utf-8').write('\n'.join(out) + '\n')
    # P11
    wb = os.path.join(LIVE, 'WotLItemEquipBonusData.xml')
    if not os.path.exists(wb):
        open(wb, 'w', encoding='utf-8').write(
            '<?xml version="1.0" encoding="utf-8"?>\n<!-- Regabond: WotL Restoration equip bonus rows (read by WotL Restoration; '
            'ignored without it). 2.14.0 P11: Tynar Rouge PA/MA +1 and Haste only; Brigand\'s Gloves and Empyreal Armband '
            'lose Speed +1. -->\n<ItemEquipBonusTable>\n  <Version>1</Version>\n  <Entries>\n  </Entries>\n</ItemEquipBonusTable>\n')
    for rid, vals in WOTL_BONUS.items():
        for k, v in vals.items():
            set_value(wb, 'ItemEquipBonus', rid, k, v)
    print('done')


if __name__ == '__main__':
    main()
