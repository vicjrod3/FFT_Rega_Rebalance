"""Lists every weapon's grip flags as the game will load them (base v2.3 dump / WotL Restoration + our overrides).
Writes research/handedness.md. Usage: python -I -X utf8 tools/hand_audit.py"""
import os, re
from collections import defaultdict
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')
B = os.path.join(ROOT, 'original-v2.3', 'FFT.Regabonds.Rebalance-v2', 'FFTIVC', 'tables', 'enhanced')
W = r'C:\Reloaded-II\Mods\WotLCharacters\TableData'
def rd(p): return open(p, encoding='utf-8').read() if os.path.exists(p) else ''
def merge(tag, *srcs):
    out = {}
    for s in srcs:
        for b in re.findall(rf'<{tag}>(.*?)</{tag}>', s, re.S):
            f = dict(re.findall(r'<(\w+)>([^<]*)</\1>', b))
            if f.get('Id', '').isdigit(): out.setdefault(int(f['Id']), {}).update(f)
    return out
items = merge('Item', rd(os.path.join(B, 'ItemData.xml')), rd(os.path.join(W, 'WotLItemData.xml')), rd(os.path.join(T, 'ItemData.xml')))
weap = merge('ItemWeapon', rd(os.path.join(B, 'ItemWeaponData.xml')), rd(os.path.join(T, 'ItemWeaponData.xml')))
wweap = merge('ItemWeapon', rd(os.path.join(W, 'WotLItemWeaponData.xml')), rd(os.path.join(T, 'WotLItemWeaponData.xml')))
names = {}
for s in (rd(os.path.join(B, 'ItemData.xml')), rd(os.path.join(W, 'WotLItemData.xml'))):
    for i, n in re.findall(r'<Id>(\d+)</Id>\s*<!--\s*([^/(>]+?)\s*(?:/|\(|-->)', s): names.setdefault(int(i), n)
import sys, sqlite3
if len(sys.argv) > 1:
    c = sqlite3.connect(sys.argv[1]); t = [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0]
    names.update({k: n.lstrip('★ ') for k, n in c.execute(f'select Key, Name from "{t}"') if n})
def grip(fl):
    f = [x.strip() for x in fl.split(',')]
    if 'ForcedTwoHands' in f: return '2H only'
    return ('1H or 2H' if 'TwoHands' in f else '1H only') + (', dual wield' if 'TwoSwords' in f else ', no dual wield')
CUTS = [(11,'Knife'),(19,'NinjaBlade'),(33,'Sword'),(38,'KnightSword'),(48,'Katana'),(51,'Axe'),(59,'Rod'),(67,'Staff'),(71,'Flail'),(77,'Gun'),(83,'Crossbow'),(92,'Bow'),(95,'Instrument'),(99,'Book'),(107,'Polearm'),(115,'Pole'),(119,'Bag'),(122,'Cloth'),(128,'Throw')]
def CAT(i): return next((c for lim, c in CUTS if i < lim), '?')
rows = defaultdict(list)
for i in list(range(1, 128)) + [256, 257] + list(range(261, 283)): items.setdefault(i, {})
for i, it in sorted(items.items()):
    if not (1 <= i <= 127 or i in (256, 257) or 261 <= i <= 282): continue
    ad = int(it.get('AdditionalDataId', i)); src = wweap.get(i) if i >= 261 else weap.get(ad)
    if not src: continue
    rows[(it.get('ItemCategory') if i > 255 else None) or CAT(i)].append((names.get(i, str(i)), grip(src.get('AttackFlags', 'None'))))
out = ['# Weapon grips (as loaded)', '', '*(tools/hand_audit.py)*', '',
       '- **2H only:** both hands, no shield.',
       '- **1H or 2H:** can be held in two hands (Doublehand / Two-hand support).',
       '- **Dual wield:** a Dual Wield unit can carry two.', '', 'Notes, anomalies and decisions: research/handedness_notes.md (hand-written; this file is regenerated).', '']
for cat, L in rows.items():
    g = defaultdict(list)
    for n, k in L: g[k].append(n)
    out.append(f'## {cat}')
    for k, ns in g.items(): out.append(f'- **{k}:** ' + ', '.join(ns))
    out.append('')
open(os.path.join(ROOT, "research", "handedness.md"), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
print('\n'.join(out))
