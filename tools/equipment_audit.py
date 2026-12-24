"""Equipment audit (research/equipment_audit.md): every item as the game sees it with Regabond's defaults.

Sources: vanilla tables (Mod Studio data) + Regabond's live tables for ids 0-260; WotL Restoration's reference
tables (positional) for 261-315; ItemEvasion.txt; the battle-code rules in src/RegabondMod/WeaponHooks.cs.
Stats and HP come from balance/pacing.py (the growth rule checked against play).

Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I tools/equipment_audit.py   (needs openpyxl; writes balance/equipment_audit.*)
"""
import csv, importlib.util, json, math, os, re, statistics, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location('pacing', os.path.join(ROOT, 'balance', 'pacing.py'))
P = importlib.util.module_from_spec(spec); spec.loader.exec_module(P)
VAN, MOD = P.VAN, P.MOD
WOTL = 'C:/Reloaded-II/Mods/WotLCharacters/TableData'
OUT = os.path.join(ROOT, 'balance')


def positional(file, tag):
    s = open(os.path.join(WOTL, file), encoding='utf-8-sig').read()
    s = s[s.rfind('<Entries>'):]
    return [{k: v for k, v in re.findall(r'<(\w+)>([^<]*)</\1>', m)} for m in re.findall(rf'<{tag}>(.*?)</{tag}>', s, re.S)]


ITEMS, WEAP, ARM = P.ITEMS, P.WEAP, P.ARM
SHLD = P.merged('ItemShield', 'ItemShieldData.xml')
ACC = P.merged('ItemAccessory', 'ItemAccessoryData.xml')
BON = P.merged('ItemEquipBonus', 'ItemEquipBonusData.xml')
OPT = P.load(os.path.join(VAN, 'ItemOptionsData.xml'), 'ItemOptions')
ABIL = P.load(os.path.join(VAN, 'AbilityData.xml'), 'Ability')
VITEMS = P.load(os.path.join(VAN, 'ItemData.xml'), 'Item')
VWEAP = P.load(os.path.join(VAN, 'ItemWeaponData.xml'), 'ItemWeapon')
VARM = P.load(os.path.join(VAN, 'ItemArmorData.xml'), 'ItemArmor')
VBON = P.load(os.path.join(VAN, 'ItemEquipBonusData.xml'), 'ItemEquipBonus')

# WotL Restoration (positional tables, ids from its file headers)
wj = json.load(open(os.path.join(VAN, 'WotLItems.json'), encoding='utf-8'))['Items']
wi = positional('WotLItemData.xml', 'Item')
ww = positional('WotLItemWeaponData.xml', 'ItemWeapon')
wa = positional('WotLItemArmorData.xml', 'ItemArmor')
ws = positional('WotLItemShieldData.xml', 'ItemShield')
wc = positional('WotLItemAccessoryData.xml', 'ItemAccessory')
wb = positional('WotLItemEquipBonusData.xml', 'ItemEquipBonus')
for n, b in enumerate(wb):
    BON[85 + n] = b
kinds = {'Weapon': [], 'Shield': [], 'Head': [], 'Body': [], 'Accessory': []}
for n, j in enumerate(wj):
    d = dict(wi[n]); d['_name'] = j['Name']; d['_wotl'] = True; d['_desc'] = j['Description']
    ITEMS[j['Item']] = d
    kinds[j['Kind']].append(j['Item'])
for k, tbl, dst in (('Weapon', ww, WEAP), ('Shield', ws, SHLD), ('Accessory', wc, ACC)):
    for n, i in enumerate(kinds[k]):
        dst[('w', i)] = tbl[n]
for n, i in enumerate(kinds['Head'] + kinds['Body']):
    ARM[('w', i)] = wa[n]
# Regabond's own WotL overlays (WotL Restoration applies them on top; Ids are item ids, equip bonus Ids are rows)
for file, tag, dst in (('WotLItemWeaponData.xml', 'ItemWeapon', WEAP), ('WotLItemArmorData.xml', 'ItemArmor', ARM),
                       ('WotLItemShieldData.xml', 'ItemShield', SHLD), ('WotLItemAccessoryData.xml', 'ItemAccessory', ACC)):
    if os.path.exists(os.path.join(MOD, file)):
        for i, v in P.load(os.path.join(MOD, file), tag).items():
            dst.setdefault(('w', i), {}).update({k: x for k, x in v.items() if not k.startswith('_')})
if os.path.exists(os.path.join(MOD, 'WotLItemEquipBonusData.xml')):
    for i, v in P.load(os.path.join(MOD, 'WotLItemEquipBonusData.xml'), 'ItemEquipBonus').items():
        BON.setdefault(i, {}).update({k: x for k, x in v.items() if not k.startswith('_')})

EVA = {}
for line in open(os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'ItemEvasion.txt'), encoding='utf-8'):
    m = re.match(r'\s*(\d+)\s+(\d+)\s+(\d+)', line)
    if m:
        EVA[int(m[1])] = (int(m[2]), int(m[3]))


def sub(tbl, i, it):
    return tbl.get(('w', i)) if it.get('_wotl') else tbl.get(int(it.get('AdditionalDataId', 0) or 0))


SHOP = dict(P.SHOP_LEVEL)
CH = {1: 'Ch1', 15: 'Ch2', 27: 'Ch3', 40: 'Ch4'}


def chapter(lv):
    return [v for k, v in CH.items() if lv >= k][-1]


RARE_LV = 50   # unsold items (found, stolen, poached, WotL): judged at Ch4 strength
WEAPON_CATS = ['Knife', 'NinjaBlade', 'Sword', 'KnightSword', 'FellSword', 'Katana', 'Axe', 'Rod', 'Staff', 'Flail', 'Gun',
               'Crossbow', 'Bow', 'Instrument', 'Book', 'Polearm', 'Pole', 'Bag', 'Cloth', 'Throwing', 'Bomb']
SQUIRE, CHEMIST, KNIGHT, ARCHER, MONK, WHITE, BLACK, TIME, SUMMON, THIEF, ORATOR, MYSTIC, GEO, DRAGOON, SAMURAI, NINJA, ARITH, BARD, DANCER = \
    74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92
USER = {'Knife': THIEF, 'NinjaBlade': NINJA, 'Sword': KNIGHT, 'KnightSword': KNIGHT, 'FellSword': KNIGHT, 'Katana': SAMURAI,
        'Axe': GEO, 'Rod': BLACK, 'Staff': WHITE, 'Flail': GEO, 'Gun': CHEMIST, 'Crossbow': ARCHER, 'Bow': ARCHER,
        'Instrument': BARD, 'Book': MYSTIC, 'Polearm': DRAGOON, 'Pole': MYSTIC, 'Bag': DANCER, 'Cloth': DANCER,
        'Throwing': NINJA, 'Bomb': NINJA}
JOBN = {SQUIRE: 'Squire', CHEMIST: 'Chemist', KNIGHT: 'Knight', ARCHER: 'Archer', MONK: 'Monk', WHITE: 'White Mage',
        BLACK: 'Black Mage', TIME: 'Time Mage', SUMMON: 'Summoner', THIEF: 'Thief', ORATOR: 'Orator', MYSTIC: 'Mystic',
        GEO: 'Geomancer', DRAGOON: 'Dragoon', SAMURAI: 'Samurai', NINJA: 'Ninja', ARITH: 'Arithmetician', BARD: 'Bard',
        DANCER: 'Dancer'}
BRAVE = 70
LEVELS = (10, 20, 35, 50)


def mp(jid, L):
    j = P.JOBS[jid]
    return P.hp(12, int(j['MPMultiplier']), int(j['MPGrowth']), L)


def basehp(jid, L):
    j = P.job(jid)
    return P.hp(30, j['HPMultiplier'], j['HPGrowth'], L)


def bonus_text(b):
    if not b:
        return '', {}
    parts, nums = [], {}
    for k, lab in (('PABonus', 'PA'), ('MABonus', 'MA'), ('SpeedBonus', 'Sp'), ('MoveBonus', 'Move'), ('JumpBonus', 'Jump')):
        v = int(b.get(k, 0) or 0)
        if v:
            parts.append(f'{lab} {v:+d}'); nums[lab] = v
    for k, lab in (('InnateStatus', 'Always'), ('StartingStatus', 'Starts'), ('ImmuneStatus', 'Immune'),
                   ('AbsorbElements', 'Absorb'), ('NullifyElements', 'Null'), ('HalveElements', 'Half'),
                   ('WeakElements', 'Weak'), ('StrongElements', 'Boost')):
        v = (b.get(k, 'None') or 'None').replace('\xa0', ' ').replace(',  ', ', ')
        if v and v != 'None':
            parts.append(f'{lab}: {v}'); nums[lab] = v
    if b.get('BoostJP') == 'true':
        parts.append('JP Boost'); nums['JP'] = 1
    return '; '.join(parts), nums


def xa(cat, pa, ma, sp, L):
    if cat in ('Knife', 'NinjaBlade', 'Bow'): return (pa + sp) // 2
    if cat in ('KnightSword', 'Katana', 'FellSword'): return pa * BRAVE // 100
    if cat == 'Axe': return pa * 0.875
    if cat in ('Flail', 'Bag'): return pa * 0.75
    if cat in ('Staff', 'Pole'): return ma
    if cat in ('Instrument', 'Book', 'Cloth'): return (pa + ma) // 2
    if cat == 'Gun': return 6 + L // 20
    if cat in ('Throwing', 'Bomb'): return sp
    return pa   # Sword, Rod, Crossbow, Polearm


def weapon_damage(cat, wp, nums, L):
    jid = USER[cat]
    pa = P.pa(jid, L) + nums.get('PA', 0); ma = P.ma(jid, L) + nums.get('MA', 0); sp = P.sp(jid, L) + nums.get('Sp', 0)
    return int(xa(cat, pa, ma, sp, L) * wp)


# typical target HP at a level: on-level Knight / Thief / Black Mage with gear, and the median monster family
MONS = P.monster_rows()


def target_hp(L):
    h = P.human_hp(L)
    mons = statistics.median(P.hp(120, m, g, L) for _, _, m, g in MONS)
    return {'Knight': h['Knight (armor+helm)'], 'Thief': h['Thief (clothing+hat)'], 'Black Mage': h['Black Mage (robe+hat)'],
            'Monster (median)': int(mons)}


TGT = {L: target_hp(L) for L in set(LEVELS) | set(SHOP.values()) | {RARE_LV, 70}}


def typical(L):
    t = TGT[L] if L in TGT else target_hp(L)
    return sum(t.values()) / len(t)


rows = []
for i in sorted(k for k in ITEMS if isinstance(k, int)):
    it = ITEMS[i]
    cat = it.get('ItemCategory', 'None')
    if i == 0 or cat in ('None', 'Item') or not it.get('_name'):
        continue
    sa = it.get('ShopAvailability', 'Blank')
    sold = sa in SHOP
    lv = SHOP[sa] if sold else RARE_LV
    v = VITEMS.get(i, {})
    r = dict(id=i, name=it['_name'], cat=cat, source='WotL' if it.get('_wotl') else 'vanilla',
             shop=sa if sold else ('not sold (WotL)' if it.get('_wotl') else 'not sold'), lv=lv, chapter=chapter(lv) if sold else 'rare',
             price=int(it.get('Price', 0) or 0), changed=[])
    if not it.get('_wotl'):
        for k in ('Price', 'ShopAvailability', 'EquipBonusId'):
            if v.get(k) != it.get(k):
                r['changed'].append(f'{k} {v.get(k)}->{it.get(k)}')
    bid = int(it.get('EquipBonusId', 0) or 0)
    r['bonus'], nums = bonus_text(BON.get(bid))
    if not it.get('_wotl'):
        vb, _ = bonus_text(VBON.get(int(v.get('EquipBonusId', 0) or 0)))
        if vb != r['bonus']:
            r['changed'].append(f'bonus [{vb or "-"}]->[{r["bonus"] or "-"}]')
    r['nums'] = nums
    pev, mev = EVA.get(i, (0, 0))
    if 'Weapon' in it.get('TypeFlags', '') or cat in WEAPON_CATS:
        w = sub(WEAP, i, it) or {}
        wp, ev, f = int(w.get('Power', 0)), int(w.get('Evasion', 0)), int(w.get('Formula', 1))
        r.update(kind='Weapon', wp=wp, wev=ev, formula=f, element=w.get('Elements', 'None'), flags=w.get('AttackFlags', ''),
                 range=w.get('Range', ''))
        o = int(w.get('OptionsAbilityId', 0) or 0)
        if f == 2 and o:
            ch = '50%' if cat in ('Axe', 'Flail') else '25%' if i == 64 else '100%' if cat in ('Rod', 'Staff') else ('Faith/3' if i in (74, 75, 76) else '19%')
            r['proc'] = f"casts {ABIL.get(o, {}).get('_name', o)} ({ch}, wielder's MA)"
        elif o and o in OPT and OPT[o].get('OptionType') != 'None':
            t = OPT[o]
            r['proc'] = f"{t['OptionType']}: {t['Effects']} (19%)" if f in (1, 5) or i == 73 else f"{t['OptionType']}: {t['Effects']}"
        elif f == 6: r['proc'] = 'drains HP'
        elif f == 7: r['proc'] = 'heals the target'
        elif f == 4: r['proc'] = 'casts its element spell'
        else: r['proc'] = ''
        if not it.get('_wotl'):
            vw = VWEAP.get(int(it.get('AdditionalDataId', 0) or 0), {})
            for k in ('Power', 'Evasion', 'Formula', 'Elements', 'OptionsAbilityId', 'Range'):
                if vw.get(k) != w.get(k):
                    r['changed'].append(f'{k} {vw.get(k)}->{w.get(k)}')
        if cat in USER:
            r['user'] = JOBN[USER[cat]]
            for L in LEVELS:
                r[f'dmg{L}'] = weapon_damage(cat, wp, nums, L) if L >= min(lv, 50) - 5 else None
            d = weapon_damage(cat, wp, nums, lv)
            r['dmg_tier'] = d
            r['htk_tier'] = round(typical(lv) / max(1, d), 1)
    elif cat == 'Shield':
        s = sub(SHLD, i, it) or {}
        r.update(kind='Shield', pev_sh=int(s.get('PhysicalEvasion', 0)), mev_sh=int(s.get('MagicalEvasion', 0)))
    elif cat in ('Helmet', 'Hat', 'HairAdornment', 'Armor', 'Clothing', 'Robe'):
        a = sub(ARM, i, it) or {}
        r.update(kind='Head' if cat in ('Helmet', 'Hat', 'HairAdornment') else 'Body', hpb=int(a.get('HPBonus', 0)),
                 mpb=int(a.get('MPBonus', 0)))
        if not it.get('_wotl'):
            va = VARM.get(int(it.get('AdditionalDataId', 0) or 0), {})
            for k in ('HPBonus', 'MPBonus'):
                if va.get(k) != a.get(k):
                    r['changed'].append(f'{k} {va.get(k)}->{a.get(k)}')
        wearer = {'Helmet': KNIGHT, 'Armor': KNIGHT, 'Hat': THIEF, 'Clothing': THIEF, 'Robe': BLACK, 'HairAdornment': THIEF}[cat]
        r['wearer'] = JOBN[wearer]
        b = basehp(wearer, lv)
        r['basehp_tier'] = b
        r['hp_share'] = round(100 * r['hpb'] / b) if b else 0
        r['basemp_tier'] = mp(BLACK if cat in ('Robe', 'Hat') else wearer, lv)
    else:
        a = sub(ACC, i, it) or {}
        r.update(kind='Accessory', pev_acc=int(a.get('PhysicalEvasion', 0)), mev_acc=int(a.get('MagicalEvasion', 0)))
    r['pev'], r['mev'] = pev, mev
    if it.get('_wotl'):
        r['desc'] = it.get('_desc', '')
    rows.append(r)

import equipment_abilities as AB   # abilities column, feature score, effective HP (round 2)
for r in rows:
    AB.enrich(r, sys.modules[__name__])

# ---------------------------------------------------------------- outputs
COLS = [('id', 'Id'), ('chapter', 'Chapter'), ('name', 'Name'), ('source', 'Source'), ('kind', 'Kind'), ('cat', 'Category'),
        ('shop', 'Shop'), ('lv', 'Judged at Lv'), ('price', 'Price'), ('wp', 'WP'), ('wev', 'Parry Ev'), ('formula', 'Formula'),
        ('element', 'Element'), ('proc', 'On hit'), ('user', 'Natural user'), ('dmg10', 'Dmg Lv10'), ('dmg20', 'Dmg Lv20'),
        ('dmg35', 'Dmg Lv35'), ('dmg50', 'Dmg Lv50'), ('dmg_tier', 'Dmg at tier'), ('htk_tier', 'Hits to KO at tier'),
        ('hpb', 'HP'), ('mpb', 'MP'), ('wearer', 'Wearer'), ('basehp_tier', 'Wearer base HP at tier'), ('hp_share', 'HP % of base'),
        ('hp_target', 'HP target (P2)'), ('basemp_tier', 'Base MP at tier'), ('pev_sh', 'Shield P-Ev'), ('mev_sh', 'Shield M-Ev'), ('pev_acc', 'Acc P-Ev'),
        ('mev_acc', 'Acc M-Ev'), ('pev', 'Item P-Ev (hook)'), ('mev', 'Item M-Ev (hook)'), ('bonus', 'Bonuses/status/elements'),
        ('abilities', 'Abilities (everything the item does)'), ('feat_score', 'Feature score'), ('feat_note', 'Redeeming / damning'),
        ('ehp_front', 'EHP front (phys)'), ('ehp_side', 'EHP side (phys)'), ('ehp_back', 'EHP back (phys)'), ('ehp_mag', 'EHP vs magic'),
        ('ehp_note', 'EHP basis'),
        ('changed', 'Regabond changes vs vanilla'), ('role', 'Role'), ('flag', 'Flag'), ('proposal', 'Proposal')]


def cell(r, k):
    v = r.get(k)
    if isinstance(v, list): return '; '.join(v)
    return '' if v is None else v


if __name__ == '__main__':
    import equipment_notes as N
    for r in rows:
        N.annotate(r, sys.modules[__name__])
    with open(os.path.join(OUT, 'equipment_audit.csv'), 'w', newline='', encoding='utf-8-sig') as f:
        w = csv.writer(f); w.writerow([h for _, h in COLS])
        for r in rows: w.writerow([cell(r, k) for k, _ in COLS])
    json.dump({'rows': rows, 'targets': {L: TGT[L] for L in sorted(TGT)}}, open(os.path.join(OUT, 'equipment_audit.json'), 'w'), default=str, indent=0)
    try:
        import openpyxl
        from openpyxl.styles import Font, PatternFill, Alignment
        wb = openpyxl.Workbook(); ws = wb.active; ws.title = 'Items'
        ws.append([h for _, h in COLS])
        for c in ws[1]: c.font = Font(bold=True); c.fill = PatternFill('solid', fgColor='DDE4EE'); c.alignment = Alignment(wrap_text=True, vertical='top')
        for r in rows: ws.append([cell(r, k) for k, _ in COLS])
        ws.freeze_panes = 'D2'; ws.auto_filter.ref = ws.dimensions
        widths = {'Abilities (everything the item does)': 60, 'Redeeming / damning': 40, 'EHP basis': 30, 'Name': 22, 'On hit': 30, 'Bonuses/status/elements': 40, 'Regabond changes vs vanilla': 40, 'Role': 40, 'Flag': 30, 'Proposal': 45, 'Shop': 20}
        for n, (_, h) in enumerate(COLS, 1):
            ws.column_dimensions[openpyxl.utils.get_column_letter(n)].width = widths.get(h, 10)
        t = wb.create_sheet('Targets')
        t.append(['Level', 'Knight HP (armor+helm)', 'Thief HP (clothing+hat)', 'Black Mage HP (robe+hat)', 'Monster median HP'])
        for L in sorted(TGT): t.append([L] + list(TGT[L].values()))
        wb.save(os.path.join(OUT, 'equipment_audit.xlsx'))
    except ImportError:
        print('openpyxl missing: CSV only')
    print(len(rows), 'items')
