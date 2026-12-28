"""Concise results workbook for Regabond (balance/Regabond_balance_results_2026-12-28.xlsx). Run from the repo root."""
import sys, re; sys.path.insert(0, 'tools')
import numbers_sheet as N, numbers_proposal as NP
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
R = NP.run(N)
T = list(NP.TARGETS)
wb = Workbook()
HEAD = PatternFill('solid', fgColor='1F3864'); HF = Font(bold=True, color='FFFFFF')
BAND = PatternFill('solid', fgColor='EEF2F8'); thin = Side(style='thin', color='C9D1E0')
def sheet(title, header, rows, widths, first=False, note=None):
    ws = wb.active if first else wb.create_sheet(title); ws.title = title
    r0 = 1
    if note:
        ws.cell(1, 1, note).font = Font(italic=True, color='555555'); r0 = 3
    for c, h in enumerate(header, 1):
        x = ws.cell(r0, c, h); x.fill = HEAD; x.font = HF; x.alignment = Alignment(wrap_text=True, vertical='center')
    for i, row in enumerate(rows):
        for c, v in enumerate(row, 1):
            x = ws.cell(r0 + 1 + i, c, v); x.alignment = Alignment(wrap_text=True, vertical='top')
            x.border = Border(bottom=thin)
            if i % 2: x.fill = BAND
    for c, w in enumerate(widths, 1): ws.column_dimensions[chr(64 + c)].width = w
    ws.freeze_panes = ws.cell(r0 + 1, 1)
    return ws

dec = [
    ('Kill targets', 'Landed physical hits to KO: Knight 8, Squire 6, Black Mage 4', 'Decided'),
    ('Weapon Power', 'Whole numbers only; the +-10% role step becomes a hidden power % in the core', 'Decided (whole numbers) / proposed (hidden %)'),
    ('Knight swords', 'Two-handed only: Power 8 = a sword (5) with Doublehand x1.6; no shield', 'Proposed (Regabond\'s rule)'),
    ('Ninja blades', 'Power 3; Dual Wield without the support ability (feasible: our code sets the Dual Wield bit)', 'Proposed'),
    ('Dual Wield', 'Each hit x0.8 (0.75 also modelled)', 'Proposed'),
    ('Crossbows / bows', 'Crossbow range 3, scales with level like guns, 90% share; bow range 5, 80%; guns range 7, 85%', 'Proposed'),
    ('Speed', 'Speed no longer in any damage formula (knives, ninja blades, bows use PA)', 'Proposed'),
    ('Core formula', 'Damage = 0.65 x Stat x Weapon Power x random spread (90-110%)', 'Proposed'),
    ('Equipment', 'Options, not progression: early items on the same baseline as later ones', 'Decided'),
    ('Legendary items', 'A unique effect plus at most +10%', 'Decided'),
    ('Spells', 'One power per tier (Y 9 / 14 / 18); edge over Knights = skips Parry and evasion', 'Decided'),
    ('Rods', 'Hit = 1 damage; every Attack casts the tier-1 spell of its element at Y 8', 'Decided'),
    ('Axes', 'Weapon Power 7, no roll; cleave: main target 100%, side tiles 50% (allies too)', 'Decided'),
    ('Knives', 'Power 4; +1 Speed; Poison on knives that have no effect', 'Agreed, build on hold'),
    ('Flails', 'Knockback 40% (replaces the Rush proc); spread 60-140%; -1 Speed', 'Decided'),
    ('Heavy armor', 'Body armor -1 Move (stacks with a flail\'s -1 Speed); HP stays 36', 'Decided (HP: proposed)'),
    ('Family effects', 'None for ninja blades, spears, bows, crossbows, books (single items may have one)', 'Decided'),
    ('Offensive vs utility', 'Draft: utility weapons hit for about 65% and carry a benefit', 'Revisit later'),
    ('Monsters', 'Separate pass', 'Later'),
]
sheet('Decisions', ['Topic', 'Rule', 'Status'], dec, [20, 80, 22], first=True)

ev = {r['Target']: r['Attempts (mix)'] for r in R['EVAROWS']}
spell = {(r['Level'], ): r for r in R['SPELLT'] if r['Option'] == 'A'}
rows = []
for r in R['TGT']:
    L = r['Level']; s = spell.get((L,))
    rows.append([L] + [r[f'{t} HP'] for t in T] + [r[f'{t} hits'] for t in T]
                + ([s[f'{t} casts'] for t in T] if s else ['', '', '']))
sheet('Kill targets', ['Level'] + [f'{t} HP' for t in T] + [f'{t} hits' for t in T] + [f'{t} Fire casts' for t in T], rows,
      [7, 10, 10, 13, 11, 11, 14, 14, 14, 16],
      note=f'Hits = landed physical hits by a typical attack. Fire = tier-1 spell, Y 9, average Faith (shown at Lv 10-50). With Parry/evasion the physical attempts are about Knight {ev["Knight"]}, Squire {ev["Squire"]}, Black Mage {ev["Black Mage"]}.')

import re
fam = [[re.sub(r'(?<=[a-z])(?=[A-Z])', ' ', f['Family']), f['Group (draft)'], f['Baseline WP'], f['WP now (range)'], f['Knight Lv25'], f['Squire Lv25'], f['Black Mage Lv25'], f['Proposed benefit']] for f in R['FAM']]
sheet('Weapons', ['Family', 'Group (draft)', 'Power (proposed)', 'Power now', 'Hits on Knight Lv25', 'Squire Lv25', 'Black Mage Lv25', 'Benefit'], fam,
      [14, 13, 11, 11, 11, 11, 13, 70], note='Hits to KO at Lv25 for the family baseline. Utility families hit less on purpose and carry the benefit.')

jobs = [[j['Job'], j['HP mult now'], j['HP mult proposed'], j['HP Lv10'], j['HP Lv25'], j['HP Lv50'], j['HP Lv99'], j['Typical armor']] for j in R['JOBS']]
sheet('Jobs', ['Job', 'HP mult now', 'HP mult proposed', 'HP Lv10', 'HP Lv25', 'HP Lv50', 'HP Lv99', 'Typical armor'], jobs,
      [16, 11, 13, 9, 9, 9, 9, 30], note='Max HP with typical armor. Base: spawn HP 65, PA/MA 6; growth HP 30, PA/MA 40; Speed unchanged.')

arm = [[{'Armor': 'Body armor', 'HairAdornment': 'Hair adornment'}.get(k, k), v, {'Armor': '-1 Move (heavy)'}.get(k, '')] for k, v in NP.ARMOR_BASE.items()] + [['Shield', 0, 'Evasion only (proposed 25 physical / 5 magic)']]
sheet('Armor', ['Slot', 'HP (every chapter)', 'Note'], arm, [16, 18, 50], note='Flat HP per slot; items differ by their extra (immunity, stat or element), not by HP.')

sp = [['Tier 1 (Fire)', 9], ['Tier 2 (Fira)', 14], ['Tier 3 (Firaga)', 18], ['Rod cantrip', 8]]
sheet('Spells', ['Spell', 'Power (Y)'], sp, [18, 12], note='Damage = 0.65 x MA x Y x caster Faith x target Faith. No scaling on the target\'s HP.')
kn = [[k['Knife WP'], k['vs ref Lv25'], k['Knight Lv25'], k['Squire Lv25'], k['Black Mage Lv25'], k['With +1 Speed (Lv25)']] for k in R['KNIFE']]
sheet('Knives', ['Power', 'Of a typical attack', 'Hits on Knight Lv25', 'Squire', 'Black Mage', 'With +1 Speed'], kn, [8, 12, 12, 9, 11, 50],
      note='Thief with Attack Boost. Power 4 + the extra turns from +1 Speed lands at a typical attack; Poison 19% on top.')
dw = [[d['Dual Wield per hit'], d['vs ref Lv25'], d['Knight Lv25'], d['Squire Lv25'], d['Black Mage Lv25']] for d in R['DW']]
sheet('Dual Wield', ['Per hit', 'Two hits vs a typical attack', 'Hits on Knight Lv25', 'Squire', 'Black Mage'], dw, [10, 16, 14, 9, 11],
      note='Ninja with two ninja blades at Power 3 (two strikes per Attack).')

# ---- gear: current effects and the proposed changes, per item
FAMILY_RULE = {
    'Knife': '+1 Speed; Poison 19% if it has no other on-hit effect', 'Flail': 'Knockback 40% (replaces Rush); -1 Speed; damage 60-140%',
    'Rod': 'Hit does 1; always casts its element tier-1 spell (cantrip Y 8)', 'Axe': 'Cleave: main target 100%, side tiles 50%',
    'KnightSword': 'Two-handed only (no shield)', 'NinjaBlade': 'Dual Wield without the support ability',
    'Crossbow': 'Range 3; power scales with level', 'Bow': 'Range 5', 'Gun': 'Range 7', 'Armor': '-1 Move (heavy)'}
ideas = {}
for line in open('research/gear_ideas.md', encoding='utf-8'):
    c = [x.strip() for x in line.strip().strip('|').split('|')]
    if len(c) == 4 and not c[2].startswith(('No', 'Fits')) and c[3] not in ('—', 'Suggested items'):
        ideas.setdefault('', []).append((c[0], c[1], c[3]))
def matches(name):
    out = []
    for idea, src, items in ideas.get('', []):
        if re.search(r'(?<![\w])' + re.escape(name.split(' (')[0]) + r'(?![\w])', items) or (name.split()[0] in items and len(name.split()[0]) > 4 and name.split()[0] in items.split(',')[0]):
            out.append(f'{idea} ({src})')
    return '; '.join(out)
wp_new = {f['Family']: f['Baseline WP'] for f in R['FAM']}
gear = []
order = {'Weapon': 0, 'Shield': 1, 'Head': 2, 'Body': 3, 'Accessory': 4}
for r in sorted(N.E.rows, key=lambda r: (order.get(r.get('kind'), 9), r.get('cat') or '', r['id'])):
    name = r['name'].split(' (no ')[0]
    cur = (r.get('abilities') or '').replace('AllOrNothing: ', '').replace('Separate: ', '')
    prop = '; '.join(x for x in (FAMILY_RULE.get(r.get('cat'), ''), matches(name)) if x)
    pw = f"{r.get('wp')} -> {wp_new.get(r.get('cat'), '')}" if r.get('kind') == 'Weapon' else ''
    gear.append([r.get('kind'), re.sub(r'(?<=[a-z])(?=[A-Z])', ' ', r.get('cat') or ''), name, pw, cur, prop])
sheet('Gear effects', ['Slot', 'Kind', 'Item', 'Power now -> proposed', 'Current effects', 'Proposed (decided family rules + ideas from other mods)'], gear,
      [10, 14, 24, 12, 60, 70], note='Ideas credit their mod: AN Antidote, DE Difficulty Enhanced, XII FFTIVC XII, IR Ivalice ReMixed, MG Medicine. Full list in research/gear_ideas.md.')

out = 'balance/Regabond_balance_results_2026-12-28.xlsx'
wb.save(out); print(out)
