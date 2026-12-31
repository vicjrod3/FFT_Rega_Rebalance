"""Gear workbook: every weapon, shield, helm, body piece and accessory, the baseline against the current build, plus
the open proposals, the stacking check, the evasion budget rules and the weapon grips.

Writes balance/gear_changes.xlsx.

Sources (all allowed, read-only):
- original-v2.3 full tables (our first release's full dump). Bonus rows, prices, shops, grips and armour HP are the
  game's, but weapon power and evasion were already rescaled there.
- WotL Restoration's WotL tables (C:\\Reloaded-II\\Mods\\WotLCharacters\\TableData).
- Our tables, ItemEvasion.txt and item.en.nxd (names, tag lines).
- research/*.md for the proposals, budget, stacking and grips.

Usage: python -I -X utf8 tools/gear_workbook.py <FF16Tools.CLI.exe> <scratch dir>
"""
import os, re, sys, shutil, sqlite3, subprocess
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment
from openpyxl.utils import get_column_letter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')
B = os.path.join(ROOT, 'original-v2.3', 'FFT.Regabonds.Rebalance-v2', 'FFTIVC', 'tables', 'enhanced')
W = r'C:\Reloaded-II\Mods\WotLCharacters\TableData'
TOOL, WORK = sys.argv[1], sys.argv[2]

def rd(p): return open(p, encoding='utf-8-sig').read() if os.path.exists(p) else ''
def merge(tag, *srcs):
    out = {}
    for s in srcs:
        for b in re.findall(rf'<{tag}>(.*?)</{tag}>', s, re.S):
            f = dict(re.findall(r'<(\w+)>([^<]*)</\1>', b))
            if f.get('Id', '').isdigit(): out.setdefault(int(f['Id']), {}).update(f)
    return out
def both(name, tag, wotl=None):
    base = merge(tag, rd(os.path.join(B, name)), rd(os.path.join(W, wotl)) if wotl else '')
    cur = merge(tag, rd(os.path.join(B, name)), rd(os.path.join(W, wotl)) if wotl else '', rd(os.path.join(T, name)),
                rd(os.path.join(T, wotl)) if wotl else '')
    return base, cur
ITEM = both('ItemData.xml', 'Item', 'WotLItemData.xml')
WEAP = both('ItemWeaponData.xml', 'ItemWeapon')
WWEAP = both('WotLItemWeaponData.xml', 'ItemWeapon')
SHLD = both('ItemShieldData.xml', 'ItemShield')
WSHLD = both('WotLItemShieldData.xml', 'ItemShield')
ARM = both('ItemArmorData.xml', 'ItemArmor')
WARM = both('WotLItemArmorData.xml', 'ItemArmor')
ACC = both('ItemAccessoryData.xml', 'ItemAccessory')
WACC = both('WotLItemAccessoryData.xml', 'ItemAccessory')
BON = both('ItemEquipBonusData.xml', 'ItemEquipBonus')
WBON = both('WotLItemEquipBonusData.xml', 'ItemEquipBonus')
# the WotL sub-tables live in WotL Restoration's files only
for pair, f, tag in ((WWEAP, 'WotLItemWeaponData.xml', 'ItemWeapon'), (WSHLD, 'WotLItemShieldData.xml', 'ItemShield'),
                     (WARM, 'WotLItemArmorData.xml', 'ItemArmor'), (WACC, 'WotLItemAccessoryData.xml', 'ItemAccessory'),
                     (WBON, 'WotLItemEquipBonusData.xml', 'ItemEquipBonus')):
    pair[0].clear(); pair[0].update(merge(tag, rd(os.path.join(W, f))))
    pair[1].clear(); pair[1].update(merge(tag, rd(os.path.join(W, f)), rd(os.path.join(T, f))))

IEV = {}
for line in rd(os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'ItemEvasion.txt')).splitlines():
    m = re.match(r'\s*(\d+)\s+(\d+)\s+(\d+)', line)
    if m: IEV[int(m.group(1))] = (int(m.group(2)), int(m.group(3)))

# names and tag lines from the current item.en.nxd
d = os.path.join(WORK, 'in'); shutil.rmtree(WORK, ignore_errors=True); os.makedirs(d)
shutil.copy(os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'data', 'enhanced', 'nxd', 'item.en.nxd'), d)
db = os.path.join(WORK, 'item.sqlite')
subprocess.run([TOOL, 'nxd-to-sqlite', '-i', d, '-o', db, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
c = sqlite3.connect(db); t = [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0]
NAME, TAGS = {}, {}
for k, n, desc in c.execute(f'select Key, Name, Description from "{t}"'):
    NAME[k] = n or ''
    TAGS[k] = ' / '.join(re.sub(r'</?color[^>]*>', '', l) for l in (desc or '').split('\n') if '<color=151>' in l)

WCAT = [(11, 'Knife'), (19, 'Ninja Blade'), (33, 'Sword'), (38, 'Knight Sword'), (48, 'Katana'), (51, 'Axe'), (59, 'Rod'),
        (67, 'Staff'), (71, 'Flail'), (77, 'Gun'), (83, 'Crossbow'), (92, 'Bow'), (95, 'Instrument'), (99, 'Book'),
        (107, 'Polearm'), (115, 'Pole'), (119, 'Bag'), (122, 'Cloth'), (128, 'Throwing')]
def slot_of(i, cat):
    c = (cat or '').lower()
    if i < 128 or i in (256, 257) or 261 <= i <= 282: return 'Weapon'
    if c == 'shield' or 128 <= i < 144 or i in (283, 284, 285, 286, 287, 288, 289): return 'Shield'
    if c in ('helmet', 'hat', 'hairadornment') or 144 <= i < 172: return 'Head'
    if c in ('armor', 'clothing', 'robe') or 172 <= i < 208: return 'Body'
    return 'Accessory'
def wtype(i, cat):
    if i < 128: return next(n for lim, n in WCAT if i < lim)
    return cat or ''
def hands(fl):
    f = [x.strip() for x in (fl or '').split(',')]
    if not fl: return ''
    if 'ForcedTwoHands' in f: return '2H only'
    return ('1H/2H' if 'TwoHands' in f else '1H') + (' + dual' if 'TwoSwords' in f else '')

BCOLS = ['WP / HP', 'MP', 'W-Ev / P-Ev', 'M-Ev', 'PA', 'MA', 'Speed', 'Move', 'Jump', 'Element', 'Halves', 'Absorb/Null',
         'Weak', 'Boosts', 'Immune', 'Innate', 'Start', 'Hands', 'Range', 'Price', 'Shop']
def values(i, which):
    it = ITEM[which].get(i, {})
    cat = it.get('ItemCategory', '') or ITEM[0].get(i, {}).get('ItemCategory', ''); s = slot_of(i, cat)
    base_ad = {'Weapon': i, 'Shield': i - 128, 'Head': i - 144, 'Body': i - 144, 'Accessory': i - 208}[s]
    ad = int(it.get('AdditionalDataId', '') or base_ad)
    wotl = i >= 261
    v = dict.fromkeys(BCOLS, '')
    if s == 'Weapon':
        w = (WWEAP if wotl else WEAP)[which].get(i if wotl else ad, {})
        v.update({'WP / HP': w.get('Power', ''), 'W-Ev / P-Ev': w.get('Evasion', ''), 'Element': w.get('Elements', ''),
                  'Hands': hands(w.get('AttackFlags', '')), 'Range': w.get('Range', '')})
    elif s == 'Shield':
        x = (WSHLD if wotl else SHLD)[which].get(i if wotl else ad, {})
        v.update({'W-Ev / P-Ev': x.get('PhysicalEvasion', ''), 'M-Ev': x.get('MagicalEvasion', '')})
    elif s in ('Head', 'Body'):
        x = (WARM if wotl else ARM)[which].get(i if wotl else ad, {})
        v.update({'WP / HP': x.get('HPBonus', ''), 'MP': x.get('MPBonus', '')})
        if which == 1 and i in IEV and any(IEV[i]): v.update({'W-Ev / P-Ev': IEV[i][0], 'M-Ev': IEV[i][1]})
    else:
        x = (WACC if wotl else ACC)[which].get(i if wotl else ad, {})
        v.update({'W-Ev / P-Ev': x.get('PhysicalEvasion', ''), 'M-Ev': x.get('MagicalEvasion', '')})
    eb = int(it.get('EquipBonusId', 0) or 0)
    r = (WBON if eb >= 85 else BON)[which].get(eb, {}) if eb else {}   # rows 85-254 are WotL Restoration's, for any item
    nz = lambda k: '' if r.get(k, '') in ('', '0', 'None') else r[k]
    v.update({'PA': nz('PABonus'), 'MA': nz('MABonus'), 'Speed': nz('SpeedBonus'), 'Move': nz('MoveBonus'),
              'Jump': nz('JumpBonus'), 'Halves': nz('HalveElements'), 'Weak': nz('WeakElements'),
              'Boosts': nz('StrongElements'), 'Immune': nz('ImmuneStatus'), 'Innate': nz('InnateStatus'),
              'Start': nz('StartingStatus'),
              'Absorb/Null': ' / '.join(x for x in (nz('AbsorbElements'), nz('NullifyElements')) if x)})
    if v['Element'] == 'None': v['Element'] = ''
    v.update({'Price': it.get('Price', ''), 'Shop': it.get('ShopAvailability', '')})
    for k in v:
        if isinstance(v[k], str) and re.fullmatch(r'-?\d+', v[k]): v[k] = int(v[k])
    return s, cat, v

# proposals: tables in research/bland_items.md whose first column is a ref (B1a, M3, ...)
PROPS, PROPROWS = {}, []
for line in rd(os.path.join(ROOT, 'research', 'bland_items.md')).splitlines():
    cells = [x.strip() for x in line.strip().strip('|').split('|')] if line.startswith('|') else []
    if len(cells) >= 3 and re.fullmatch(r'[A-Z]{1,2}\d+[a-z]?', cells[0]):
        PROPROWS.append(cells)
        for nm in re.split(r'\s*[/,]\s*', re.sub(r'\(.*?\)', '', cells[1])):
            if nm: PROPS.setdefault(nm.strip().lower(), []).append(cells[0])
# B refs Regabond approved on 2026-12-31 are built (research/bland_build.md); these stay open
OPEN = set()   # B1k, B4e/B10 and the Materia Blade's MP were built on 2026-12-31 too
def is_open(ref): return ref in OPEN or not ref.startswith('B')
CODE = {11: 'Speed +1 counted once with knives (code)', 21: 'Speed -1 (code); no dual wield', 49: 'Speed -1 (code)',
        265: 'side tiles take full damage (code); no cleave when thrown', 273: 'knockback 80% (code)',
        69: 'flail knockback plus Immobilize (code)', 263: 'gun proc 19% Slow (code)', 276: 'Jump damage x1.5 (code)',
        105: 'x2 damage to dragons and hydras (code)', 84: 'x2 damage to undead (code)', 173: 'no Move -1 (code)',
        106: 'renamed Pike (text)', 32: 'MP +30 (code)', 274: 'arrow pierces: the tile behind takes half (code)', 216: 'grants Dual Wield (code); Legendary, won from Elmdor'}
HREF = {}
for i in (32, 256): HREF[i] = 'H1 (built)'
for i in (33, 34, 35, 36, 37, 275): HREF[i] = 'H2 (built: two-handed only, WP 8)'
for i in (67, 68, 69, 70, 273): HREF[i] = 'H3 (built)'

ids = [i for i in range(1, 261) if i in ITEM[1] or i in ITEM[0]] + [i for i in range(261, 316) if i in ITEM[1]]
rows = []
for i in ids:
    name = (NAME.get(i) or '').lstrip('★ ').strip() or f'item {i}'
    if name.lower() in ('', 'nothing equipped') or i in (258, 259, 260) and False: continue
    s, cat, bv = values(i, 0)
    _, _, cv = values(i, 1)
    if s == 'Weapon' and not any(cv.values()): continue
    tags = TAGS.get(i, '')
    tier = 'Legendary' if ('★' in (NAME.get(i) or '') or 'Legendary' in tags) else (
        'Early' if str(cv['Shop']).startswith('Chapter1') else 'Normal')
    diff = [k for k in BCOLS if str(bv[k]) != str(cv[k])]
    if s in ('Head', 'Body') and i in IEV and not bv['W-Ev / P-Ev']:
        pass  # item evasion is new in our code; counted in diff already
    ref = ', '.join(PROPS.get(name.lower(), []))
    if i in HREF: ref = (ref + ', ' if ref else '') + HREF[i]
    refs = PROPS.get(name.lower(), [])
    if refs: ref = ', '.join(r + ('' if is_open(r) else ' (built)') for r in refs) + (', ' + HREF[i] if i in HREF else '')
    pending = any(is_open(r) for r in refs) or 'pending' in HREF.get(i, '')
    status = 'proposed / pending Regabond' if pending else ('changed (built)' if diff or i in CODE else 'unchanged')
    note = '; '.join(f'{k} {bv[k] if bv[k] != "" else "-"} -> {cv[k] if cv[k] != "" else "-"}' for k in diff)
    if i in CODE: note = (note + '; ' if note else '') + CODE[i]
    rows.append((i, name, s, wtype(i, cat) if s == 'Weapon' else (cat or s), tier, bv, cv, status, ref, note, tags, diff))

F = 'Arial'
HDR = Font(name=F, bold=True, color='FFFFFF'); HFILL = PatternFill('solid', fgColor='1F3864')
BODY = Font(name=F, size=10); BOLD = Font(name=F, size=10, bold=True)
CHG = PatternFill('solid', fgColor='FCE4D6'); PROP = PatternFill('solid', fgColor='DDEBF7'); SUB = PatternFill('solid', fgColor='D9E1F2')
wb = Workbook()

def sheet(ws, header, data, widths=None, wrap_cols=()):
    ws.append(header)
    for c in ws[1]: c.font = HDR; c.fill = HFILL; c.alignment = Alignment(wrap_text=True, vertical='center')
    for r in data: ws.append(list(r))
    for row in ws.iter_rows(min_row=2):
        for c in row:
            c.font = BODY
            if c.column in wrap_cols: c.alignment = Alignment(wrap_text=True, vertical='top')
    ws.freeze_panes = 'B2'; ws.auto_filter.ref = ws.dimensions
    for j, h in enumerate(header, 1):
        w = (widths or {}).get(h) or min(60, max(len(str(h)), *(len(str(r[j - 1])) for r in data)) + 2) if data else len(h) + 2
        ws.column_dimensions[get_column_letter(j)].width = w

# 1) Gear
ws = wb.active; ws.title = 'Gear'
head = ['Id', 'Name', 'Slot', 'Type', 'Tier'] + [f'Base: {k}' for k in BCOLS] + [f'Now: {k}' for k in BCOLS] + \
       ['Status', 'Proposal ref', 'Change note (base -> now)', 'In-game tags (now)']
data = [[i, n, s, ty, tr] + [bv[k] for k in BCOLS] + [cv[k] for k in BCOLS] + [st, ref, note, tags]
        for i, n, s, ty, tr, bv, cv, st, ref, note, tags, diff in rows]
ws.append(['', '', '', '', ''] + ['Baseline (v2.3 full tables + WotL Restoration)'] + [''] * (len(BCOLS) - 1) +
          ['Current build (our tables, untested where noted)'] + [''] * (len(BCOLS) - 1) + ['', '', '', ''])
ws.merge_cells(start_row=1, start_column=6, end_row=1, end_column=5 + len(BCOLS))
ws.merge_cells(start_row=1, start_column=6 + len(BCOLS), end_row=1, end_column=5 + 2 * len(BCOLS))
for c in ws[1]: c.font = BOLD; c.fill = SUB; c.alignment = Alignment(horizontal='center')
ws.append(head)
for c in ws[2]: c.font = HDR; c.fill = HFILL; c.alignment = Alignment(wrap_text=True, vertical='center')
for r in data: ws.append(r)
n0 = 6 + len(BCOLS)
for ri, row in enumerate(rows, start=3):
    diff = row[-1]; st = row[7]
    for c in ws[ri]: c.font = BODY
    for k in diff: ws.cell(ri, n0 + BCOLS.index(k)).fill = CHG
    if st.startswith('proposed'):
        for col in (2, n0 + len(BCOLS), n0 + len(BCOLS) + 1): ws.cell(ri, col).fill = PROP
    elif st.startswith('changed'): ws.cell(ri, n0 + len(BCOLS)).fill = CHG
ws.freeze_panes = 'C3'; ws.auto_filter.ref = f'A2:{get_column_letter(len(head))}{len(rows) + 2}'
for j, h in enumerate(head, 1):
    L = max([len(str(h))] + [len(str(r[j - 1])) for r in data])
    ws.column_dimensions[get_column_letter(j)].width = min(50, max(6, L + 2)) if j > 5 else [6, 22, 10, 13, 10][j - 1]
ws.row_dimensions[2].height = 30

# 2) Proposals (built or open)
ws = wb.create_sheet('Proposals')
sheet(ws, ['Ref', 'State', 'Item(s)', 'Tier', 'Before', 'Proposal', 'More'],
      [[p[0], 'open' if is_open(p[0]) else 'built (untested)'] + (p[1:] + ['', '', '', '', ''])[:5] for p in PROPROWS],
      widths={'Ref': 7, 'State': 14, 'Item(s)': 30, 'Tier': 8, 'Before': 40, 'Proposal': 70, 'More': 40}, wrap_cols=(3, 5, 6, 7))
extra = []
for r in extra: ws.append(list(r))
for row in ws.iter_rows(min_row=ws.max_row):
    for c in row: c.font = BODY; c.alignment = Alignment(wrap_text=True, vertical='top')

# 3-5) tables copied from research docs
def md_tables(path, want=None):
    out, cur, title = [], None, ''
    for line in rd(path).splitlines():
        if line.startswith('#'): title = line.strip('# ').strip()
        if line.startswith('|') and not re.fullmatch(r'\|[\s\-|:]+\|?', line.strip()):
            cells = [re.sub(r'\*\*', '', x.strip()) for x in line.strip().strip('|').split('|')]
            if cur is None: cur = (title, cells, []); out.append(cur)
            else: cur[2].append(cells)
        elif not line.startswith('|'): cur = None
    return [x for x in out if not want or any(w in x[0] for w in want)]
def tables_sheet(name, tables, notes=()):
    ws = wb.create_sheet(name); r = 1; widths = {}
    for n in notes:
        ws.cell(r, 1, n).font = BODY; r += 1
    if notes: r += 1
    for title, hdr, body in tables:
        ws.cell(r, 1, title).font = Font(name=F, bold=True, size=11); r += 1
        for j, h in enumerate(hdr, 1):
            c = ws.cell(r, j, h); c.font = HDR; c.fill = HFILL; widths[j] = max(widths.get(j, 0), len(h))
        r += 1
        for row in body:
            for j, v in enumerate(row, 1):
                v2 = int(v) if re.fullmatch(r'-?\d+', v) else v
                ws.cell(r, j, v2).font = BODY; widths[j] = max(widths.get(j, 0), len(v))
            r += 1
        r += 1
    for j, w in widths.items(): ws.column_dimensions[get_column_letter(j)].width = min(60, w + 2)
    ws.freeze_panes = 'A2'
    return ws
tables_sheet('Stacking', md_tables(os.path.join(ROOT, 'research', 'stat_stacking.md')),
             notes=['Standing rule (Regabond 2026-12-31): soft caps for the best gear combination are PA +5, MA +7, Speed +3.',
                    'MA +2/+3 weapons and the Materia Blades cannot be dual-wielded; knives give Speed +1 once (code).',
                    'Base = the v2.3 full tables + WotL Restoration, standing in for vanilla. Full lists: research/stat_stacking.md.'])
tables_sheet('Evasion budget', md_tables(os.path.join(ROOT, 'research', 'shields_cloaks.md')),
             notes=['Shields, cloaks, clothes and robes: no progression, a value budget per item (research/shields_cloaks.md).'])
tables_sheet('Rules', md_tables(os.path.join(ROOT, 'research', 'gear_rules.md')),
             notes=['Standing gear rules: every new proposal is checked against these first (research/gear_rules.md).'])
tables_sheet('Conflicts resolved', md_tables(os.path.join(ROOT, 'research', 'bland_build.md')),
             notes=['Bland list (2026-12-31): where a later rule changed an approved B item, and what was built (research/bland_build.md).'])
ws = wb.create_sheet('Handedness')
grip = []
for line in rd(os.path.join(ROOT, 'research', 'handedness.md')).splitlines():
    if line.startswith('## '): typ = line[3:]
    m = re.match(r'- \*\*(.+?):\*\* (.+)', line)
    if m and line.count(',') and 'typ' in dir(): grip.append((typ, m.group(1), m.group(2)))
sheet(ws, ['Type', 'Grip', 'Weapons'], grip, widths={'Type': 14, 'Grip': 22, 'Weapons': 110}, wrap_cols=(3,))
ws.append([]); ws.append(['Notes', '', 'Doublehand needs the "may be held in both hands" flag; two-handed-only weapons dropped it (2026-12-31), so they get no Doublehand bonus. Knight swords are two-handed only too. Details: research/handedness_notes.md'])

# 6) Legend
ws = wb.create_sheet('Legend')
leg = [('Gear sheet', ''), ('Base columns', 'original-v2.3 full tables (our first release\'s dump) plus WotL Restoration\'s WotL tables. Bonus rows, prices, shops, grips and armour HP are the game\'s; weapon power and evasion were already rescaled in v2.3, so "Base: WP" is not vanilla WP.'),
       ('Blank base cell', 'the v2.3 dump left that field or item out (it held 177 of the items), so the game value isn\'t shown; or the item has no such field.'),
       ('Now columns', 'the current build: our tables over the base, plus ItemEvasion.txt (clothes and robes evasion, our battle code).'),
       ('Orange cell', 'differs from the base (built change).'), ('Blue cell', 'item has a proposal waiting for Regabond (Proposals sheet, state "open").'),
       ('Status', 'unchanged / changed (built) / proposed / pending Regabond. Everything built since the last test is untested.'),
       ('Proposal ref', 'B# = bland-items list (research/bland_items.md), M# = Mythril family, H# = weapon grips (research/handedness_notes.md).'),
       ('Tier', 'Legendary = a starred item or Tier: Legendary in its text; Early = sold from Chapter 1; Normal = the rest.'),
       ('Hands', '1H = one hand; 1H/2H = can be held in both hands (Doublehand works); + dual = Dual Wield can carry two; 2H only = no shield, no Doublehand bonus.'),
       ('In-game tags', 'the coloured tag lines of the current item description (Equipped, Immune, Grants, Tier ...).'),
       ('Rebuild', 'python -I -X utf8 tools/gear_workbook.py <FF16Tools.CLI.exe> <scratch dir>')]
sheet(ws, ['Item', 'Meaning'], leg, widths={'Item': 16, 'Meaning': 120}, wrap_cols=(2,))
ws['A1'].fill = HFILL
for c, f in (('A6', CHG), ('A7', PROP)): ws[c].fill = f

out = os.path.join(ROOT, 'balance', 'gear_changes.xlsx'); wb.save(out)
print(out, len(rows), 'items;', sum(1 for r in rows if r[7].startswith('changed')), 'changed;', sum(1 for r in rows if r[7].startswith('proposed')), 'proposed;', len(PROPROWS), 'proposals')
