"""Balance numbers sheet (Regabond, 2026-12-28): balance/numbers_2.30.xlsx.

Weapons, armor and jobs from the live tables (vanilla Mod Studio data + Regabond's tables, WotL via equipment_audit),
with damage from the formulas as the DLL implements them (src/RegabondMod/WeaponHooks.cs) and HP from the game's
growth rule (balance/pacing.py). Targets: on-level Knight (armor + helm), Squire (clothing + hat), Black Mage
(robe + hat), same level as the attacker. Goal: about 6 hits to KO (5-8 is fine).

Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/numbers_sheet.py
"""
import json, os, re, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import equipment_audit as E

P = E.P
ROOT = E.ROOT
LV = (10, 25, 40, 50)
TARGET, LO, HI = 6, 5, 8
SQUIRE, KNIGHT, BLACK, THIEF, SAMURAI, NINJA, MONK = 74, 76, 80, 83, 88, 89, 78
WIKI = json.load(open(os.path.join(ROOT, 'wiki', 'data.json'), encoding='utf-8'))
ABIL = {a['name']: a for a in WIKI['abilities']}
FAITH = P.FAITH
SPELLBLADES = {24, 29}
MAGIC_GUNS = {74, 75, 76}
GEAR_KINDS = {'body': ('Armor', 'Clothing', 'Robe'), 'head': ('Helmet', 'Hat', 'HairAdornment')}


def best_in(cats, L):
    """Most HP piece among categories, unlocked by level L (shop unlock; unsold gear from Lv70 as in pacing)."""
    b = (0, 0, '-')
    for c in cats:
        g = P.best(c, L)
        if g[1] > b[1]:
            b = g
    return b


def job_hp(jid, L, gear=True):
    j = P.job(jid)
    h = P.hp(30, j['HPMultiplier'], j['HPGrowth'], L)
    if not gear:
        return h, '', ''
    eq = P.JOBS[jid].get('EquippableItems', '')
    body = best_in([c for c in GEAR_KINDS['body'] if c in eq], L)
    head = best_in([c for c in GEAR_KINDS['head'] if c in eq], L)
    return h + body[1] + head[1], body[2], head[2]


TGT = {L: {'Knight': job_hp(KNIGHT, L)[0], 'Squire': job_hp(SQUIRE, L)[0], 'Black Mage': job_hp(BLACK, L)[0]} for L in LV}


def cast_damage(name, uid, L):
    """Damage of a weapon's follow-up cast by the natural user at level L (0 when it does no HP damage)."""
    a = ABIL.get(name)
    if not a or 'HP' not in (a.get('flags') or ''):
        return 0
    f, y = a.get('formula'), a.get('y') or 0
    if f == 55:                       # Rush: PA x random(1..Y)
        return P.pa(uid, L) * (1 + y) / 2
    if f in (8, 10):                  # MA x Y with both Faiths (the spell chain; Magick Boost not counted)
        return P.ma(uid, L) * y * FAITH // 100 * FAITH // 100
    return 0


def per_hit(r, L, sp_add=0):
    """Weapon damage of one hit by the natural user, as the hooks compute it."""
    cat, wp, i = r['cat'], r['wp'], r['id']
    uid = E.USER[cat]
    n = r.get('nums', {})
    pa = P.pa(uid, L) + n.get('PA', 0); ma = P.ma(uid, L) + n.get('MA', 0); sp = P.sp(uid, L) + n.get('Sp', 0) + sp_add
    if i in SPELLBLADES: x = (pa + ma) // 2
    elif cat == 'Gun' or i in MAGIC_GUNS: x = 6 + L // 20
    else: x = E.xa(cat, pa, ma, sp, L)
    d = x * wp
    if uid == THIEF: d = d * 4 / 3            # Thief innate Attack Boost
    if cat == 'Katana': d = d * 1.5          # Samurai innate Doublehand (x1.5 in Regabond)
    return d


def per_action(r, L, sp_add=0, cast=True):
    d = per_hit(r, L, sp_add)
    if E.USER[r['cat']] == NINJA and r['cat'] == 'NinjaBlade': d *= 2   # Ninja Dual Wield: two hits
    proc = r.get('proc') or ''
    m = re.match(r"casts (.+?) \((\d+)%", proc)
    extra = 0
    if cast and m:
        extra = int(m[2]) / 100 * cast_damage(m[1], E.USER[r['cat']], L)
    return d, extra


def available(r, L):
    return L >= min(r['lv'], 50) - 5


def flag(h):
    if h is None: return ''
    return 'LOW' if h < LO else 'HIGH' if h > HI else ''


def tier_level(r):
    lv = min(r['lv'], 50)
    return min((L for L in LV if L >= lv - 5), default=50)


def proposed(r):
    """Regabond's family picks (2026-12-28): knives +1 Speed and Poison 19% where they have no status; flails knockback 40%
    instead of their Rush casts (status procs kept)."""
    cat, proc = r['cat'], r.get('proc') or ''
    if cat == 'Knife':
        txt = 'Speed +1'
        if 'AllOrNothing' not in proc and 'casts' not in proc:
            txt += '; Poison 19%'
        return dict(sp=1, cast=True, text=txt)
    if cat == 'Flail':
        return dict(sp=0, cast=False, text='knockback 40%' + ('' if 'casts' in proc or not proc else f'; keeps {proc}'))
    return None


weapons = [r for r in E.rows if r.get('kind') == 'Weapon' and r['cat'] in E.USER and r['cat'] not in ('Throwing', 'Bomb')]
WROWS, FLAGS = [], []
for r in weapons:
    uid = E.USER[r['cat']]
    row = {'Family': r['cat'], 'Id': r['id'], 'Name': r['name'], 'Source': r['source'], 'Chapter': r['chapter'], 'Shop': r['shop'],
           'Unlock Lv': r['lv'] if r['chapter'] != 'rare' else 'rare', 'WP': r['wp'], 'Parry Ev': r['wev'], 'Formula': r['formula'],
           'Damage rule': '', 'Natural user': E.JOBN[uid], 'On hit (now)': r.get('proc') or '', 'Bonuses': r.get('bonus') or ''}
    c = r['cat']
    row['Damage rule'] = ('(PA+MA)/2 x WP' if r['id'] in SPELLBLADES else 'WP x (6 + Lv/20)' if c == 'Gun' or r['id'] in MAGIC_GUNS else
                          {'Knife': '(PA+Sp)/2 x WP', 'NinjaBlade': '(PA+Sp)/2 x WP', 'Bow': '(PA+Sp)/2 x WP',
                           'KnightSword': 'PA x Br/100 x WP', 'FellSword': 'PA x Br/100 x WP', 'Katana': 'PA x Br/100 x WP',
                           'Axe': '75-100% PA x WP', 'Flail': '50-100% PA x WP', 'Bag': '50-100% PA x WP', 'Staff': 'MA x WP',
                           'Pole': 'MA x WP', 'Instrument': '(PA+MA)/2 x WP', 'Book': '(PA+MA)/2 x WP',
                           'Cloth': '(PA+MA)/2 x WP'}.get(c, 'PA x WP'))
    extra_rule = {THIEF: ' x4/3 Attack Boost', SAMURAI: ' x1.5 Doublehand', NINJA: ' x2 hits (Dual Wield)'}.get(uid, '')
    if c in ('Knife', 'Katana', 'NinjaBlade'): row['Damage rule'] += extra_rule
    pr = proposed(r)
    row['Proposed change'] = pr['text'] if pr else ''
    tl = tier_level(r)
    for L in LV:
        if not available(r, L):
            for k in ('Dmg', 'Cast', 'Knight', 'Squire', 'Black Mage', 'Avg'):
                row[f'{k} Lv{L}'] = None
            continue
        d, x = per_action(r, L)
        row[f'Dmg Lv{L}'] = round(d); row[f'Cast Lv{L}'] = round(x, 1) if x else None
        hs = [round(TGT[L][t] / max(1, d + x), 1) for t in ('Knight', 'Squire', 'Black Mage')]
        row[f'Knight Lv{L}'], row[f'Squire Lv{L}'], row[f'Black Mage Lv{L}'] = hs
        row[f'Avg Lv{L}'] = round(sum(hs) / 3, 1)
    row['Tier Lv'] = tl
    row['Hits at tier'] = row.get(f'Avg Lv{tl}')
    row['Flag'] = flag(row['Hits at tier'])
    if pr:
        d, x = per_action(r, tl, pr['sp'], pr['cast'])
        h = round(sum(TGT[tl][t] for t in TGT[tl]) / 3 / max(1, d + x), 1)
        spd = P.sp(uid, tl) + r.get('nums', {}).get('Sp', 0)
        row['Proposed dmg at tier'] = round(d + x)
        row['Proposed hits at tier'] = h
        row['Proposed hits per enemy turn-equivalent'] = round(h * spd / (spd + pr['sp']), 1) if pr['sp'] else h
        row['Proposed flag'] = flag(h)
    WROWS.append(row)
    if row['Flag']:
        FLAGS.append(row)

# Monk bare hands (not an item): PA x (Br + 40) / 30, Brawler x(1.5 + Lv/100)
fist = {'Family': 'Fists', 'Name': 'Bare hands (Monk)', 'Chapter': 'Ch1', 'Natural user': 'Monk',
        'Damage rule': 'PA x (Br+40)/30 x (1.5 + Lv/100) Brawler', 'WP': None}
for L in LV:
    d = P.pa(MONK, L) * (P.BRAVE + 40) / 30 * (1.5 + L / 100)
    fist[f'Dmg Lv{L}'] = round(d)
    hs = [round(TGT[L][t] / d, 1) for t in ('Knight', 'Squire', 'Black Mage')]
    fist[f'Knight Lv{L}'], fist[f'Squire Lv{L}'], fist[f'Black Mage Lv{L}'] = hs
    fist[f'Avg Lv{L}'] = round(sum(hs) / 3, 1)
fist['Tier Lv'] = 'all'; fist['Hits at tier'] = round(sum(fist[f'Avg Lv{L}'] for L in LV) / 4, 1); fist['Flag'] = flag(fist['Hits at tier'])
WROWS.append(fist)

# ---- armor
AROWS = []
for r in E.rows:
    if r.get('kind') not in ('Head', 'Body'):
        continue
    AROWS.append({'Id': r['id'], 'Name': r['name'], 'Category': r['cat'], 'Source': r['source'], 'Chapter': r['chapter'],
                  'Shop': r['shop'], 'Unlock Lv': r['lv'] if r['chapter'] != 'rare' else 'rare', 'Price': r['price'],
                  'HP': r.get('hpb'), 'MP': r.get('mpb'), 'Phys Ev (hook)': r.get('pev') or None,
                  'Magic Ev (hook)': r.get('mev') or None, 'Bonuses': r.get('bonus') or '',
                  'Wearer base HP at unlock': r.get('basehp_tier'), 'HP % of wearer base': r.get('hp_share')})

# ---- jobs
JROWS = []
for jid in range(74, 93):
    j = P.JOBS[jid]; jj = P.job(jid)
    row = {'Id': jid, 'Job': E.JOBN.get(jid, j.get('_name')), 'HP mult': jj['HPMultiplier'], 'HP growth': jj['HPGrowth'],
           'MP mult': int(j['MPMultiplier']), 'MP growth': int(j['MPGrowth']), 'PA mult': jj['PAMultiplier'], 'PA growth': jj['PAGrowth'],
           'MA mult': jj['MAMultiplier'], 'MA growth': jj['MAGrowth'], 'Speed mult': jj['SpeedMultiplier'], 'Speed growth': jj['SpeedGrowth'],
           'Move': int(j.get('Move', 0)), 'Jump': int(j.get('Jump', 0)), 'C-Ev': int(j.get('CharacterEvasion', 0))}
    for L in LV:
        bare = job_hp(jid, L, False)[0]; full, body, head = job_hp(jid, L)
        row[f'HP Lv{L} bare'] = bare; row[f'HP Lv{L} geared'] = full
        row[f'Gear Lv{L}'] = f'{body} + {head}'
        row[f'PA/MA/Sp Lv{L}'] = f'{P.pa(jid, L)}/{P.ma(jid, L)}/{P.sp(jid, L)}'
    JROWS.append(row)

# ---- family summary
FAM = {}
for w in WROWS:
    if w.get('Hits at tier') is None: continue
    f = FAM.setdefault(w['Family'], [])
    f.append(w)
SROWS = []
for fam, ws in FAM.items():
    hs = [w['Hits at tier'] for w in ws]
    lo = min(ws, key=lambda w: w['Hits at tier']); hi = max(ws, key=lambda w: w['Hits at tier'])
    pro = [w['Proposed hits at tier'] for w in ws if w.get('Proposed hits at tier') is not None]
    SROWS.append({'Family': fam, 'Weapons': len(ws), 'Natural user': ws[0]['Natural user'], 'Avg hits at tier': round(sum(hs) / len(hs), 1),
                  'Fewest (best)': f"{lo['Name']} {lo['Hits at tier']}", 'Most (worst)': f"{hi['Name']} {hi['Hits at tier']}",
                  'Flagged': ', '.join(f"{w['Name']} ({w['Flag']} {w['Hits at tier']})" for w in ws if w['Flag']),
                  'Proposed avg': round(sum(pro) / len(pro), 1) if pro else None,
                  'Proposal': next((w['Proposed change'] for w in ws if w.get('Proposed change')), '')})

if __name__ == '__main__':
    import openpyxl
    from openpyxl.styles import Font, PatternFill, Alignment
    wb = openpyxl.Workbook()
    red, blue, head = PatternFill('solid', fgColor='F8D0D0'), PatternFill('solid', fgColor='D0DFF8'), PatternFill('solid', fgColor='DDE4EE')

    def sheet(title, rows, first=False, wide=()):
        ws = wb.active if first else wb.create_sheet(title)
        ws.title = title
        cols = []
        for r in rows:
            for k in r:
                if k not in cols: cols.append(k)
        ws.append(cols)
        for c in ws[1]: c.font = Font(bold=True); c.fill = head; c.alignment = Alignment(wrap_text=True, vertical='top')
        for r in rows:
            ws.append([r.get(k) for k in cols])
            for k in ('Flag', 'Proposed flag'):
                if k in cols and r.get(k):
                    ws.cell(ws.max_row, cols.index(k) + 1).fill = red if r[k] == 'HIGH' else blue
        ws.freeze_panes = 'D2'; ws.auto_filter.ref = ws.dimensions
        for n, k in enumerate(cols, 1):
            ws.column_dimensions[openpyxl.utils.get_column_letter(n)].width = 34 if k in wide else 22 if k in ('Name', 'Job') else 11
        return ws

    rd = wb.active; rd.title = 'Read me'
    for line in [
        'Regabond balance numbers. Two parts: "Now -" tabs = 2.30.1 as installed (live tables + the DLL formulas); "Proposal" / "Proposed" tabs = a from-scratch draft (tools/numbers_proposal.py), not built.',
        f'Target: about {TARGET} hits to KO a same-level, on-level-geared unit; {LO}-{HI} is fine. LOW = fewer than {LO} (too strong), HIGH = more than {HI} (too weak).',
        'Targets: Knight (armor + helm), Squire (clothing + hat), Black Mage (robe + hat). Gear = the most-HP piece unlocked in shops by that level.',
        'Attacker: the family\'s natural user at the same level, Brave 70, Faith 65. Innates counted: Thief Attack Boost x4/3 (knives), Samurai Doublehand x1.5 (katanas), Ninja Dual Wield (2 hits, ninja blades), Monk Brawler (fists).',
        'Not counted: evasion, Protect/Shell, zodiac, criticals, elements, status procs. Weapon casts (rods, flails\' Rush, magic guns) add chance x cast damage in the Cast column.',
        '"Hits at tier" = average over the three targets at the first listed level where the weapon is available (rare weapons: Lv50).',
        'Proposed: knives +1 Speed (also raises (PA+Sp)/2) and Poison 19% where none; flails knockback 40% in place of the Rush cast (no damage, so Rush\'s share is removed).',
        'Spawn bases used: human HP 30, PA 4, MA 5, Speed 6 (balance/pacing.py, checked in play). Monsters are left out (separate pass).']:
        rd.append([line])
    rd.column_dimensions['A'].width = 160
    import numbers_proposal as NP
    R = NP.run(sys.modules[__name__])
    pp = wb.create_sheet('Proposal')
    pp.append(['PROPOSED on custom formulas (draft, not built): gear gives options, not progression. A typical attack KOs a same-level Knight in ~8 hits, Squire ~6, Black Mage ~4, at every level.'])
    pp.append([]); pp.append(['Setting', 'Now', 'Proposed'])
    for c in pp[3]: c.font = Font(bold=True); c.fill = head
    for a in R['PARAMS']: pp.append(list(a))
    pp.append([]); pp.append(['Formulas (plain math)']); pp[pp.max_row][0].font = Font(bold=True)
    for f in R['FORMULAS']: pp.append(list(f))
    pp.append([]); pp.append(['What still wobbles']); pp[pp.max_row][0].font = Font(bold=True)
    for f in R['FIGHTS']: pp.append([f])
    pp.append([]); pp.append(['Open question', 'Default in this draft']); pp[pp.max_row][0].font = Font(bold=True)
    for q in R['OPEN']: pp.append(list(q))
    pp.column_dimensions['A'].width = 60; pp.column_dimensions['B'].width = 50; pp.column_dimensions['C'].width = 70
    sheet('Proposed targets', R['TGT'])
    sheet('Proposed families', R['FAM'], wide=('Proposed benefit',))
    sheet('Proposed weapons', R['WITEMS'], wide=('Why',))
    sheet('Proposed armor', R['AITEMS'], wide=('Why',))
    sheet('Proposed jobs', R['JOBS'], wide=('Typical armor',))
    sheet('Proposed magic', R['MAG'])
    sheet('Proposed rod cantrip', R['ROD'])
    sheet('Proposed evasion', R['EVAROWS'], wide=('Gear',))
    sheet('Proposed spell targets', R['SPELLT'])
    sheet('Now - weapons', WROWS, wide=('On hit (now)', 'Bonuses', 'Damage rule', 'Proposed change', 'Shop'))
    sheet('Now - families', SROWS, wide=('Fewest (best)', 'Most (worst)', 'Flagged', 'Proposal'))
    sheet('Now - armor', AROWS, wide=('Bonuses', 'Shop'))
    sheet('Now - jobs', JROWS, wide=tuple(f'Gear Lv{L}' for L in LV))
    t = wb.create_sheet('Now - targets'); t.append(['Level', 'Knight HP', 'Squire HP', 'Black Mage HP'])
    for L in LV: t.append([L, TGT[L]['Knight'], TGT[L]['Squire'], TGT[L]['Black Mage']])
    globals()['_R'] = R
    out = os.path.join(ROOT, 'balance', 'numbers_2.30.xlsx')
    wb.save(out)
    print(out, len(WROWS), 'weapons', len(AROWS), 'armor', len(JROWS), 'jobs')
    for L in LV: print(L, TGT[L])
    R = _R
    print('mult', R['mult'], 'base wp', R['base_wp'], 'y', round(R['y_ref']))
    for t in R['TGT']: print(t)
    for f in R['FAM']: print(f['Family'], f['Baseline WP'], f.get('Ideal WP'), [f.get(f'vs ref Lv{L}') for L in LV], f.get('Lv50 vs Lv10 drift'), [f.get(f'Squire Lv{L}') for L in LV])
    for m in R['MAG']: print(m)
