"""Shields, cloaks, clothes and robes: no progression, a value budget (research/shields_cloaks.md).

Regabond 2026-12-30:
- Each item is its own combination of physical / magic evasion and traits.
- The stronger or more numerous an item's traits, the less evasion it has.
- No progression by chapter.

Writes:
- ItemShieldData, WotLItemShieldData, ItemAccessoryData: evasion.
- ItemData (both copies): EquipBonusId.
- ItemEquipBonusData: row 54, row comments.
- ItemEvasion.txt: clothes and robes.
- item.en.nxd (every copy): trait and evasion lines.

Idempotent. Usage: python -I -X utf8 tools/shields_cloaks.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, sqlite3, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
TAB = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
TOOL, WORK = sys.argv[1], sys.argv[2]

# Points per trait (the budget):
# - halve 1 element = 1; absorb or nullify = 3; each weakness = -1; boost = 1 per element
# - minor immunity = 1; major immunity (Stone, Stop, Doom, Confuse, Vampire) = 2
# - starting status (Protect, Shell, Float) = 2; starting Invisible = 3
# - innate Protect, Shell, Regen or Reflect = 3 each; innate Float = 2
# - PA / MA +1 = 2 per point; Speed +1 = 3; Move +1 = 2
def budget(kind, pts, legendary=False):
    base, cost, floor, leg = {'shield': (50, 6, 14, 10), 'cloak': (40, 5, 10, 10), 'body': (16, 3, 0, 5)}[kind]
    return max(floor, base - cost * pts) + (leg if legendary else 0)

# item: (name, kind, points, legendary, P, M, bonus row or None to keep, new trait text line or None)
ITEMS = {
    128: ('Escutcheon', 'shield', 0, 0, 25, 25, None, None),
    129: ('Buckler', 'shield', 1, 0, 32, 12, 76, ('Immune', 'Blind')),
    130: ('Bronze Shield', 'shield', 0, 0, 40, 10, None, None),
    131: ('Round Shield', 'shield', 1, 0, 20, 24, 52, ('Immune', 'Disable')),
    132: ('Mythril Shield', 'shield', 1, 0, 14, 30, None, None),
    133: ('Golden Shield', 'shield', 1, 0, 26, 18, None, None),
    134: ('Ice Shield', 'shield', 1, 0, 10, 34, None, None),       # absorb 3, two weaknesses -2
    135: ('Flame Shield', 'shield', 1, 0, 16, 28, None, None),
    136: ('Aegis Shield', 'shield', 2, 0, 6, 32, None, None),       # PS4 (2027-01-01): Shell at battle start (2 points)
    137: ('Diamond Shield', 'shield', 1, 0, 37, 7, None, ('Halves', 'Earth')),   # PS2 (2027-01-01): halves Earth; row set by bland_build
    138: ('Platinum Shield', 'shield', 2, 0, 24, 14, 84, ('Grants', 'Shell (battle start)')),   # Platinum = anti-magic family
    139: ('Crystal Shield', 'shield', 2, 0, 18, 20, 63, ('Immune', 'Stone')),
    140: ('Genji Shield', 'shield', 1, 1, 46, 8, None, ('Immune', 'Vampire')),   # Legendary (2026-12-31): budget 60   # Genji pieces (2026-12-31): row set by bland_build
    141: ('Kaiser Shield', 'shield', 3, 1, 22, 20, None, None),
    142: ('Venetian Shield', 'shield', 3, 1, 12, 30, None, None),
    143: ('Escutcheon II', 'shield', 0, 0, 50, 0, None, None),
    288: ('Onion Shield', 'shield', 0, 1, 40, 40, None, None),      # Regabond 2026-12-30: Onion set legendary, above budget
    289: ('Reverie Shield', 'shield', 8, 1, 12, 12, None, None),     # halves all 8 elements: floor 14 + 10
    229: ('Shoulder Cape', 'cloak', 0, 0, 20, 20, None, None),
    230: ('Leather Cloak', 'cloak', 0, 0, 30, 10, None, None),
    231: ("Mage's Cloak", 'cloak', 2, 0, 8, 22, None, None),
    232: ('Elven Cloak', 'cloak', 1, 0, 22, 13, 61, ('Immune', 'Sleep')),
    233: ('Vampire Cape', 'cloak', 2, 0, 10, 20, None, None),
    234: ('Featherweave Cloak', 'cloak', 2, 0, 20, 10, 74, ('Grants', 'Float')),
    235: ('Invisibility Cloak', 'cloak', 3, 1, 20, 15, None, None),
    186: ('Clothing', 'body', 0, 0, 10, 6, None, None),
    187: ('Leather Clothing', 'body', 1, 0, 13, 0, None, None),       # B29 Jump +1 (bland_build)
    188: ('Leather Plate', 'body', 1, 0, 13, 0, 58, ('Immune', 'Poison')),
    189: ('Ringmail', 'body', 1, 0, 9, 4, None, None),
    190: ('Mythril Vest', 'body', 2, 0, 4, 6, None, None),
    191: ('Adamant Vest', 'body', 1, 0, 11, 2, 78, ('Immune', 'Immobilize')),
    192: ('Wizard Clothing', 'body', 1, 0, 3, 10, None, None),        # B8d immune Silence, drops MA +1 (bland_build)
    193: ('Brigandine', 'body', 1, 0, 7, 6, None, None),
    194: ('Jujitsu Gi', 'body', 2, 0, 10, 0, None, None),
    195: ('Power Garb', 'body', 4, 0, 4, 0, None, None),              # B8c PA +2 (bland_build)
    196: ('Gaia Gear', 'body', 4, 0, 4, 0, None, None),
    197: ('Ninja Gear', 'body', 3, 0, 7, 0, None, None),        # Speed +1 trimmed (Speed cap +3, 2026-12-31)
    198: ('Black Garb', 'body', 2, 0, 8, 2, None, None),
    199: ('Rubber Suit', 'body', 3, 0, 7, 0, None, None),
    200: ('Hempen Robe', 'body', 0, 0, 0, 16, 0, None),             # plain now (drops MA +1)
    201: ('Silken Robe', 'body', 1, 0, 4, 9, None, None),             # B8e immune Sleep, drops MA +1 (bland_build)
    202: ("Wizard's Robe", 'body', 3, 0, 1, 6, None, None),      # MA +2 -> +1 (MA cap +7, 2026-12-31); B34 immune Berserk (2027-01-01)
    203: ('Chameleon Robe', 'body', 3, 0, 2, 5, None, None),
    204: ('White Robe', 'body', 5, 0, 0, 1, None, None),
    205: ('Black Robe', 'body', 5, 0, 1, 0, None, None),
    206: ('Luminous Robe', 'body', 2, 0, 0, 10, None, None),          # B30 halves Holy, Dark, drops MA +1 (bland_build)
    207: ('Lordly Robe', 'body', 8, 1, 0, 5, None, None),        # PA +2 trimmed (stacking, 2026-12-30)
}
for k, (n, kind, pts, leg, p, m, *_ ) in ITEMS.items():
    assert k == 288 or p + m == budget(kind, pts, leg), (n, p + m, budget(kind, pts, leg))
# shop chapter moved to the first threat (Black Garb: Time Mages' Stop; Crystal Shield: Stone)
SHOP = {198: 'Chapter3_Start', 139: 'Chapter3_SaveRafa'}
combos = [(v[4], v[5], v[6] if v[6] is not None else ('keep', k)) for k, v in ITEMS.items()]

def rd(p): return open(p, encoding='utf-8', newline='').read()
def wr(p, s): open(p, 'w', encoding='utf-8', newline='').write(s)

def set_fields(s, tag, key, fields):
    nl = '\r\n' if '\r\n' in s else '\n'
    m = re.search(rf'<{tag}>\s*<Id>{key}</Id>.*?</{tag}>', s, re.S)
    if not m:
        body = ''.join(f'{nl}      <{f}>{v}</{f}>' for f, v in fields)
        new = f'    <{tag}>{nl}      <Id>{key}</Id>{body}{nl}    </{tag}>{nl}  '
        i = s.rindex('</Entries>'); return s[:i] + new + s[i:]
    b = m.group(0)
    for f, v in fields:
        if re.search(rf'<{f}>[^<]*</{f}>', b): b = re.sub(rf'<{f}>[^<]*</{f}>', f'<{f}>{v}</{f}>', b)
        else: b = re.sub(rf'(<Id>{key}</Id>[^\r\n]*)', rf'\1{nl}      <{f}>{v}</{f}>', b, count=1)
    return s[:m.start()] + b + s[m.end():]

# 1. evasion tables
for fn, rng, off in (('ItemShieldData.xml', range(128, 144), 128), ('WotLItemShieldData.xml', (288, 289), 0),
                     ('ItemAccessoryData.xml', range(229, 236), 208)):
    p = os.path.join(TAB, fn); s = rd(p); tag = 'ItemShield' if 'Shield' in fn else 'ItemAccessory'
    for k in rng:
        v = ITEMS[k]; s = set_fields(s, tag, k - off, [('PhysicalEvasion', v[4]), ('MagicalEvasion', v[5])])
    wr(p, s)

# 2. bonus rows
p = os.path.join(TAB, 'ItemEquipBonusData.xml'); s = rd(p)
DROP = {52: ('Buckler',), 76: ('Round Shield',), 78: ('Leather Plate',), 58: ('Adamant Vest',), 82: ('Genji Shield',), 83: ('Diamond Shield',)}   # first-threat swap
# row 54 (Halves Holy in the first build) now belongs to tools/gear_families.py (Golden Helm)
for row, add in ((52, 'Round Shield'), (76, 'Buckler'), (63, 'Crystal Shield'), (82, 'Genji Shield'),
                 (61, 'Elven Cloak'), (74, 'Featherweave Cloak'), (78, 'Adamant Vest'), (58, 'Leather Plate'),
                 (84, 'Platinum Shield'), (82, 'Diamond Shield')):
    def f(m):
        names = [x.strip() for x in m.group(2).split(',') if x.strip() not in DROP.get(row, ())]
        if add not in names: names.append(add)
        return f'{m.group(1)}{", ".join(names)} -->'
    s = re.sub(rf'(<Id>{row}</Id> <!-- )([^>]*?) -->', f, s, count=1)
s = s.replace("Wizard Clothing, Hempen Robe, Silken Robe", "Wizard Clothing, Silken Robe")
wr(p, s)
for p in glob.glob(os.path.join(MOD, '**', 'ItemData.xml'), recursive=True):
    s = rd(p)
    for k, v in ITEMS.items():
        if v[6] is not None and k < 256: s = set_fields(s, 'Item', k, [('EquipBonusId', v[6])])
    for k, ch in SHOP.items(): s = set_fields(s, 'Item', k, [('ShopAvailability', ch)])
    wr(p, s)

# 3. ItemEvasion.txt
p = os.path.join(MOD, 'ItemEvasion.txt'); s = rd(p); nl = '\r\n' if '\r\n' in s else '\n'
for k, v in ITEMS.items():
    if v[1] == 'body':
        s = re.sub(rf'(?m)^{k} \d+ \d+  # .*$', f'{k} {v[4]} {v[5]}  # {v[0]}', s)
s = s.replace('Values from the 2026-12-21 item review (Regabond: conservative).',
              'Clothes and robes: flat value budget, no progression (2026-12-30, research/shields_cloaks.md).')
wr(p, s)

# 4. text
def evtext(p, m):
    out = []
    if p: out.append(f'Evasion +{p}%')
    if m: out.append(f'Magic evasion +{m}%')
    return out
def desc(k, d):
    v = ITEMS[k]
    lines = d.split('\n')
    if v[1] == 'body':
        eq = [l for l in lines if l.startswith('<color=151>Equipped:</color>')]
        parts = []
        if eq:
            parts = [x.strip() for x in eq[0].split('</color>', 1)[1].split(',')]
            parts = [x for x in parts if 'vasion' not in x and not (k == 200 and x == 'MA +1')]
        parts += evtext(v[4], v[5])
        new = '<color=151>Equipped:</color> ' + ', '.join(parts)
        if eq: lines[lines.index(eq[0])] = new
        else: lines.insert(1, new)
    gone = {137: 'Halves', 138: 'Halves', 140: 'Grants'}   # material families (2026-12-30): old trait lines
    if k in gone and v[7] and v[7][0] != gone[k]:
        lines = [l for l in lines if not l.startswith(f'<color=151>{gone[k]}:</color>')]
    if v[7]:
        t = f'<color=151>{v[7][0]}:</color> {v[7][1]}'
        old = [i for i, l in enumerate(lines) if l.startswith(f'<color=151>{v[7][0]}:</color>')]
        if old: lines[old[0]] = t
        elif t not in lines:
            tier = [i for i, l in enumerate(lines) if l.startswith('<color=151>Tier:')]
            lines.insert(tier[0] if tier else len(lines), t)
    return '\n'.join(lines)
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
n = 0
for path in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); os.makedirs(d, exist_ok=True)
    for f in glob.glob(os.path.join(d, '*')): os.remove(f)
    import shutil; shutil.copy(path, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    ch = 0
    for k in ITEMS:
        r = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not r: continue
        nd = desc(k, r[0])
        if nd != r[0]: c.execute(f'update {t} set Description=? where Key=?', (nd, k)); ch += 1
    c.commit(); c.close()
    if ch:
        out = os.path.join(WORK, 'out'); os.makedirs(out, exist_ok=True)
        for f in glob.glob(os.path.join(out, '*')): os.remove(f)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, 'item.en.nxd'), path); n += 1
print('item.en.nxd copies changed:', n)
