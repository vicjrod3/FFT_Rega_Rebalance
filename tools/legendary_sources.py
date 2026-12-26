"""Item sources (read-only, game data via the Mod Studio's GPL-3 readers), for the Unique tier question
(Regabond 2026-12-26). For every non-consumable item: shop, poach products (repeatable), ENTD units carrying it
(story = once per battle, random = repeatable via Steal), war trophies, Move-Find tiles.
Run: python -I -X utf8 tools/legendary_sources.py <poach sqlite> <item.en sqlite> > research/item_sources.tsv"""
import sys, re, os, sqlite3, collections
STUDIO = 'E:/Dev/FFT/Tools/The-Ivalice-Chronicles-Mod-Studio-0.13.1'
MODX = 'E:/Dev/FFT/Regabonds Rebalance/FFT.Regabonds.Rebalance/FFTIVC/tables/enhanced/ItemData.xml'
sys.path.insert(0, STUDIO)
from mod_studio.entd import EntdTables, read_unit, UNIT_BYTES
from mod_studio.battle_maps import read_battle_maps
GAME = os.path.join(STUDIO, 'local_data', 'UnpackedGame')
item = collections.defaultdict(dict)
for p in (os.path.join(STUDIO, 'data/ItemData.xml'), MODX):
    x = open(p, encoding='utf-8-sig').read()
    for m in re.finditer(r'<Id>(\d+)</Id>(?:\s*<!--\s*([^/]+?)\s*/)?(.*?)</Item>', x, re.S):
        e = item[int(m.group(1))]
        if m.group(2): e['name'] = m.group(2).strip()
        for k, v in re.findall(r'<(ItemCategory|ShopAvailability)>([^<]*)<', m.group(3)): e[k] = v
NAMES = sqlite3.connect(sys.argv[2]) if len(sys.argv) > 2 else None
if NAMES:
    for k, n in NAMES.execute('select Key, Name from "Item-en"'):
        if n: item[k]['name'] = re.sub(r'^[☆★]\s?', '', n)
byname = {e.get('name', '').lower(): i for i, e in item.items()}
src = collections.defaultdict(list)
for i, e in item.items():
    if e.get('ShopAvailability', 'None').startswith('Chapter'): src[i].append('shop ' + e['ShopAvailability'])
# poach products
c = sqlite3.connect(sys.argv[1])
for k, n, d in c.execute('select Key, UnknownC, Unknown18 from "PoachItem-en"'):
    m = re.search(r'Used to produce (?:an? |a pair of |a vial of |a copy of )?(.+?)\.?$', (d or '').strip())
    if not m: continue
    nm = m.group(1).strip().lower()
    i = byname.get(nm) or byname.get(nm.rstrip('s')) or next((j for t, j in byname.items() if t and t.lower() == nm), None)
    if i is None:
        i = next((j for t, j in byname.items() if t and (t in nm or nm in t) and len(t) > 4), None)
    if i: src[i].append(('poach rare ' if '<icon' in n else 'poach ') + n.replace(' carcass', '').replace('<icon=103>', ''))
entd = EntdTables.from_folder(GAME)
bm = read_battle_maps(GAME)
story = {s.battle for s in bm.scenarios if s.is_battle} | {s.scene for s in bm.scenarios if s.is_battle}
rand = {}
for r in bm.random:
    for b in r.battles: rand.setdefault(b, set()).add(('DD' if r.deep_dungeon else 'map') + str(r.map))
for key in entd.battles():
    blk = entd.block(key)
    if not blk: continue
    kind = 'story' if key in story else ('random' if key in rand else 'unplaced')
    for slot in range(len(blk) // UNIT_BYTES):
        u = read_unit(blk[slot*UNIT_BYTES:(slot+1)*UNIT_BYTES], key, slot).values
        if not (u['main_job'] or u['sprite_set']): continue
        for f in ('head', 'body', 'accessory', 'right_hand', 'left_hand'):
            v = u[f]
            if 0 < v < 0xFE and u['team'] == 1: src[v].append(f'{kind} enemy b{key}' + (' ' + ','.join(sorted(rand[key])) if key in rand else ''))
            elif 0 < v < 0xFE and kind == 'story': src[v].append(f'story team{u["team"]} b{key}')
        if 0 < u['war_trophy'] < 0xFE: src[u['war_trophy']].append(f'{kind} trophy b{key}')
x = open(os.path.join(STUDIO, 'data/MapTrapFormationData.xml'), encoding='utf-8-sig').read()
for m in re.finditer(r'<Id>(\d+)</Id>(.*?)</MapTrapFormation>', x, re.S):
    for kind, v in re.findall(r'<(RareItemId|CommonItemId)\d>(\d+)<', m.group(2)):
        if int(v): src[int(v)].append(f'move-find {"rare" if kind.startswith("Rare") else "common"} map{m.group(1)}')
NOCAT = {'Item', 'Bomb', 'Throwing', 'None', ''}
for i in range(1, 316):
    e = item.get(i, {})
    if e.get('ItemCategory', '') in NOCAT and i < 261: continue
    s = src.get(i, [])
    rep = any(t.startswith(('shop', 'poach', 'random enemy')) for t in s)
    once = [t for t in s if t.startswith(('story', 'move-find'))]
    cnt = len({t.split(' map')[0] if t.startswith('move-find') else t for t in once})
    verdict = 'repeatable' if rep else ('unique' if 0 < len(once) <= 2 else ('limited' if once else 'no source in data'))
    summary = collections.Counter(re.sub(r' b\d+.*| map\d+', '', t) for t in s)
    print('\t'.join([str(i), e.get('name', '?'), e.get('ItemCategory', ''), verdict, str(len(once)), '; '.join(f'{k} x{v}' for k, v in summary.items())]))
