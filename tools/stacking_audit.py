"""Gear stacking audit (Regabond 2026-12-30: "We don't want much stacking in PA, MA, or Speed").

For PA, MA and Speed: the best item per slot, and the most one unit can stack. Dual wield counts two weapons.
Reads our ItemData / ItemEquipBonusData plus WotL Restoration's WotL tables (installed copy), with our WotL
overrides on top. Writes research/stat_stacking.md. Usage: python -I -X utf8 tools/stacking_audit.py"""
import os, re
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')
W = r'C:\Reloaded-II\Mods\WotLCharacters\TableData'
def rd(p): return open(p, encoding='utf-8').read() if os.path.exists(p) else ''
def blocks(s, tag): return re.findall(rf'<{tag}>(.*?)</{tag}>', s, re.S)
def f(b, k):
    m = re.search(rf'<{k}>([^<]*)</{k}>', b); return m.group(1) if m else None
rows = {}
for src in (rd(os.path.join(W, 'WotLItemEquipBonusData.xml')), rd(os.path.join(T, 'ItemEquipBonusData.xml')), rd(os.path.join(T, 'WotLItemEquipBonusData.xml'))):
    for b in blocks(src, 'ItemEquipBonus'):
        if not (f(b, 'Id') or '').isdigit(): continue
        i = int(f(b, 'Id')); r = rows.setdefault(i, {})
        for k, n in (('PABonus', 'PA'), ('MABonus', 'MA'), ('SpeedBonus', 'Speed')):
            if f(b, k) is not None: r[n] = int(f(b, k))
items = {}
for src in (rd(os.path.join(W, 'WotLItemData.xml')), rd(os.path.join(T, 'ItemData.xml'))):
    for b in blocks(src, 'Item'):
        if not (f(b, 'Id') or '').isdigit(): continue
        i = int(f(b, 'Id')); it = items.setdefault(i, {})
        m = re.search(r'<Id>\d+</Id>\s*<!--\s*([^/>(]+)', b)
        if m: it.setdefault('name', m.group(1).strip())
        if f(b, 'EquipBonusId') is not None: it['eb'] = int(f(b, 'EquipBonusId'))
        if f(b, 'ItemCategory') is not None: it['cat'] = f(b, 'ItemCategory')
# vanilla items keep their own row unless we set it: names / rows we don't override are read from the comment list
for i, r in rows.items():
    pass
WEAPON_NAMES = {'Materia Blade Plus', 'Rod', 'Oak Staff'}
def slot(i, cat, name=''):
    if name in WEAPON_NAMES: return 'weapon'
    if cat:
        c = cat.lower()
        if c in ('shield',): return 'shield'
        if c in ('helmet', 'hat', 'hairadornment'): return 'head'
        if c in ('armor', 'clothing', 'robe'): return 'body'
        if c in ('shoes', 'armguard', 'ring', 'armlet', 'cloak', 'perfume', 'accessory'): return 'accessory'
        return 'weapon'
    return 'weapon' if i < 128 else 'shield' if i < 144 else 'head' if i < 172 else 'body' if i < 208 else 'accessory'
# rows we don't list in ItemData: use the row comments (item names) from our bonus table
names = {}
for b in blocks(rd(os.path.join(T, 'ItemEquipBonusData.xml')), 'ItemEquipBonus'):
    m = re.search(r'<Id>(\d+)</Id>\s*<!--\s*(.*?)\s*-->', b)
    if m:
        for n in m.group(2).split(','):
            n = re.sub(r'\s*(\(.*\)|--.*)$', '', n.strip())
            if n: names[n] = int(m.group(1))
gear = {}   # name -> (slot, PA, MA, Speed)
for i, it in items.items():
    if 'eb' in it and it['eb'] in rows and it.get('name'):
        r = rows[it['eb']]; gear[it['name']] = (slot(i, it.get('cat'), it['name']), r.get('PA', 0), r.get('MA', 0), r.get('Speed', 0))
slot_of = {it['name']: slot(i, it.get('cat'), it['name']) for i, it in items.items() if it.get('name')}
for n, row in names.items():
    if n not in gear and row in rows:
        r = rows[row]; gear[n] = ('weapon' if n in WEAPON_NAMES else slot_of.get(n, '?'), r.get('PA', 0), r.get('MA', 0), r.get('Speed', 0))
out = ['# Gear stacking: PA, MA and Speed (tools/stacking_audit.py, 2026-12-30)', '',
       'Regabond: "We don\'t want much stacking in PA, MA, or Speed."', '',
       'The best piece per slot, and the most one unit can stack (dual wield = two weapons; a two-hander or a shield',
       'replaces the second weapon). Gear only: support abilities and statuses (Haste) are not counted.', '']
for k, idx in (('PA', 1), ('MA', 2), ('Speed', 3)):
    best = {}
    for n, g in gear.items():
        if g[idx] > 0 and (g[idx], n) not in best.get(g[0], []): best.setdefault(g[0], []).append((g[idx], n))
    if k == 'Speed': best.setdefault('weapon', []).append((1, 'any knife (code: +1 once, even with two)'))
    for s in best: best[s].sort(reverse=True)
    out += [f'## {k}', '', '| Slot | Best | Others with it |', '|---|---|---|']
    tot = 0
    for s in ('weapon', 'shield', 'head', 'body', 'accessory', '?'):
        if s in best:
            v, n = best[s][0]; tot += v
            out.append(f'| {s} | {n} +{v} | ' + ', '.join(f'{nn} +{vv}' for vv, nn in best[s][1:]) + ' |')
    two = best.get('weapon', [])
    dual = two[0][0] + (two[1][0] if len(two) > 1 else 0) if two else 0
    sh = best.get('shield', [(0, '')])[0][0]
    out += ['', f'**Most stacked:** weapon + shield + head + body + accessory = **+{tot}**' +
            (f'; dual wield instead of a shield: +{tot - sh - (two[0][0] if two else 0) + dual}' if two else ''), '']
open(os.path.join(ROOT, 'research', 'stat_stacking.md'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
print('\n'.join(out))
