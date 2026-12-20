"""Generates the "Regabond + formulas" text: weapon and spell descriptions that state the damage formula and the
current numbers, for the Text option's third choice.

Weapons (item.en, ids 1-127): the flavour text is kept; old "When attacking ..." clauses and <color> number lines are
replaced by lines built from ItemWeaponData (formula, power, on-hit effect, element, range).
Spells (ability.en): abilities with a magick damage/heal/status formula get a line with the formula, MP, CT and range,
built from the overrideabilityactiondata of each Spell power x Spell economy variant (vanilla values where it says -1).
The game's text has no value placeholders (only <br>, <color=151>..</color> and newlines), so each option combination
gets its own file.

Outputs FFT.Regabonds.Rebalance/Options/FormulaText/Items/<CombatPacing>/.../item.en.nxd and
Options/FormulaText/Abilities/<x1.3|x1.0>_<SpellEconomy>/.../ability.en.nxd.
Usage: python -I tools/gen_formula_text.py <FF16Tools.CLI.exe> <vanilla TableData dir> <Mod Studio data dir> <work dir>
"""
import os
import re
import shutil
import sqlite3
import subprocess
import sys
import xml.etree.ElementTree as ET

TOOL, VAN, STUDIO, WORK = sys.argv[1:5]
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(REPO, 'FFT.Regabonds.Rebalance')
NXD = os.path.join('FFTIVC', 'data', 'enhanced', 'nxd')
TEXT = os.path.join(MOD, 'Options', 'Text', 'Regabond', NXD)
BASE_TABLES = os.path.join(MOD, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced')
COLOR = '<color=151>{}</color> '
LIMIT_ITEM, LIMIT_ABILITY = 225, 200  # visible characters, under the longest vanilla texts (243 / 212)
ELEMENTS = [(1, 'Dark'), (2, 'Holy'), (4, 'Water'), (8, 'Earth'), (16, 'Wind'), (32, 'Ice'), (64, 'Lightning'), (128, 'Fire')]


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def to_sqlite(nxd_path, name):
    d = os.path.join(WORK, name)
    shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    shutil.copy(nxd_path, d)
    db = os.path.join(WORK, name + '.sqlite')
    if os.path.exists(db):
        os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    return db


def load(path):
    return {int(e.find('Id').text): {c.tag: (c.text or '').strip() for c in e if len(c) == 0}
            for e in ET.parse(path).getroot().find('Entries')}


def label(name):
    return COLOR.format(name + ':')


# ---------------- weapons ----------------
TYPE_FORMULA = {
    'Knife': '(PA+Speed)/2 x {wp}', 'NinjaBlade': '(PA+Speed)/2 x {wp}', 'Bow': '(PA+Speed)/2 x {wp}',
    'Sword': 'PA x {wp}', 'Polearm': 'PA x {wp}', 'Crossbow': 'PA x {wp}', 'Rod': 'PA x {wp}', 'Cloth': 'PA x {wp}',
    'KnightSword': 'PA x Brave% x {wp}', 'Katana': 'PA x Brave% x {wp}',
    'Axe': 'random 1-PA x {wp}', 'Flail': 'random 1-PA x {wp}', 'Bag': 'random 1-PA x {wp}',
    'Staff': 'MA x {wp}', 'Pole': 'MA x {wp}', 'Book': '(PA+MA)/2 x {wp}', 'Instrument': '(PA+MA)/2 x {wp}',
    'Gun': '{wp} x {wp}', 'Throwing': 'Speed x {wp}', 'Bomb': 'Speed x {wp}',
}
OLD_CLAUSE = re.compile(r'(When attacking, [^.]*\.\s*|The damage dealt varies greatly\.\s*)')


def weapon_text(old, cat, w, opts, ability_names):
    lines = old.split('\n')
    keep = [l for l in lines if not l.startswith('<color=151>')]
    text = '\n'.join(keep)
    text = OLD_CLAUSE.sub('', text).replace(' \n', '\n').strip()
    text = re.sub(r'\n\s*$', '', text)
    wp = int(w['Power'])
    f = int(w['Formula'])
    oid = int(w.get('OptionsAbilityId', 0) or 0)
    if f == 3:
        dmg = f'{wp} x {wp} = {wp * wp}'
    elif f == 4:
        dmg = f'casts {"/".join(n for b, n in ELEMENTS if n in w.get("Elements", ""))} magick (power {wp})'
    elif f == 7:
        dmg = f'heals the target, MA x {wp}'
    elif f in (45, 47, 48):
        dmg = f'PA x {wp}' + {47: ', absorbs MP', 48: ', absorbs HP', 45: ''}[f]
    else:
        dmg = TYPE_FORMULA.get(cat, 'PA x {wp}').format(wp=wp)
        if f == 6:
            dmg += ', absorbs HP'
    parts = [label('Damage') + dmg]
    if f == 2 and oid:
        parts.append(label('On hit') + f'19%: casts {ability_names.get(oid, oid)}')
    elif f in (1, 5, 6) and oid and opts.get(oid, {}).get('OptionType') not in (None, 'None', 'Cancel'):
        o = opts[oid]
        eff = o['Effects'].replace(', ', ' + ' if o['OptionType'] == 'AllOrNothing' else ' or ')
        parts.append(label('On hit') + f'19% {eff}')
    el = w.get('Elements', 'None')
    if el and el != 'None' and f != 4:
        parts.append(label('Element') + el)
    rng = int(w.get('Range', 1) or 1)
    if rng > 1 and cat not in ('Throwing', 'Bomb'):
        parts.append(label('Range') + str(rng))
    return fit(text, '  '.join(parts), LIMIT_ITEM)


# ---------------- spells ----------------
def studio_defaults():
    cols, rows = None, {}
    for line in open(os.path.join(STUDIO, 'AbilityActionDefaults.txt'), encoding='utf-8'):
        if line.startswith('#columns:'):
            cols = line.split(':', 1)[1].strip().split('|')
        elif line.strip() and not line.startswith('#'):
            p = line.strip().split('|')
            rows[int(p[0])] = dict(zip(cols, p))
    return rows


def spell_line(a):
    f, x, y = int(a['Formula']), int(a['X']), int(a['Y'])
    if f in (8, 78):
        what = f'{label("Damage")}MA x {y}' + (' x Faith' if f == 8 else '')
    elif f in (12, 76, 35):
        what = f'{label("Heals")}MA x {y}' + (' x Faith' if f == 12 else '')
    elif f in (10, 11, 9, 14, 13, 21, 18):
        what = f'{label("Hit")}(MA + {x})% x Faith'
    elif f == 9:
        what = f'{label("Damage")}{y}%'
    else:
        return None
    mp, ct, rng, area = int(a['MPCost']), int(a['CT']), int(a['Range']), int(a['EffectArea'])
    bits = [what, f'{label("MP")}{mp}']
    if ct:
        bits.append(f'{label("CT")}{ct}')
    bits.append(f'{label("Range")}{rng}')
    if area > 1:
        bits.append(f'{label("Area")}{area}')
    return '  '.join(bits)


def visible(t):
    return len(re.sub(r'<[^>]*>', '', t))


def fit(flavour, line, limit):
    """Joins flavour text and the formula line, dropping trailing flavour sentences until it fits the limit."""
    text = flavour.strip()
    while visible(text) + 1 + visible(line) > limit:
        cut = max(text.rfind('. ', 0, len(text) - 1), text.rfind('.\n', 0, len(text) - 1))
        if cut < 0:
            text = ''
            break
        text = text[:cut + 1]
    return (text + '\n' + line) if text else line


def write_variant(base_db, table, updates, out_dir):
    db = os.path.join(WORK, 'tmp.sqlite')
    shutil.copy(base_db, db)
    c = sqlite3.connect(db)
    for k, d in updates.items():
        c.execute(f'update "{table}" set Description=? where Key=?', (d, k))
    c.commit(); c.close()
    os.makedirs(out_dir, exist_ok=True)
    run('sqlite-to-nxd', '-i', db, '-o', out_dir)
    os.remove(db)


def main():
    os.makedirs(WORK, exist_ok=True)
    item_db = to_sqlite(os.path.join(TEXT, 'item.en.nxd'), 'item')
    ab_db = to_sqlite(os.path.join(TEXT, 'ability.en.nxd'), 'ability')
    ic = sqlite3.connect(item_db)
    items = {k: (n, d) for k, n, d in ic.execute('select Key, Name, Description from "Item-en"')}
    abilities = {k: (n, d) for k, n, d in sqlite3.connect(ab_db).execute('select Key, Name, Description from "Ability-en"')}
    ability_names = {k: v[0] for k, v in abilities.items()}
    item_max = max(visible(d or '') for _, d in items.values())
    ab_max = max(visible(d or '') for _, d in abilities.values())
    vw, vi = load(os.path.join(VAN, 'ItemWeaponData.xml')), load(os.path.join(VAN, 'ItemData.xml'))
    rw, ri = load(os.path.join(BASE_TABLES, 'ItemWeaponData.xml')), load(os.path.join(BASE_TABLES, 'ItemData.xml'))
    opts = load(os.path.join(VAN, 'ItemOptionsData.xml'))
    report = []
    samples = {}
    for pacing in ('Regabond', 'Vanilla'):
        up = {}
        for i in range(1, 128):
            w = dict(vw[i])
            override = dict(rw.get(i, {}))
            if pacing == 'Vanilla':
                override.pop('Power', None); override.pop('Evasion', None)
            w.update(override)
            cat = dict(vi[i], **ri.get(i, {})).get('ItemCategory')
            if i not in items or not items[i][1]:
                continue
            up[i] = weapon_text(items[i][1], cat, w, opts, ability_names)
        write_variant(item_db, 'Item-en', up, os.path.join(MOD, 'Options', 'FormulaText', 'Items', pacing, NXD))
        over = [(k, visible(d)) for k, d in up.items() if visible(d) > item_max]
        report.append((f'items {pacing}', len(up), max(visible(d) for d in up.values()), item_max, over))
        if pacing == 'Regabond':
            samples.update({items[k][0]: up[k] for k in (3, 4, 19, 38, 48, 71, 78, 89, 122)})
    defaults = studio_defaults()
    for power in ('x1.3', 'x1.0'):
        for econ in ('Regabond', 'Vanilla'):
            nxd = os.path.join(MOD, 'Options', 'Spells', f'{power}_{econ}', NXD, 'overrideabilityactiondata.nxd')
            odb = to_sqlite(nxd, f'oaa_{power}_{econ}')
            ov = {r[0]: r for r in sqlite3.connect(odb).execute(
                'select Key, Range, EffectArea, Formula, X, Y, CT, MPCost from OverrideAbilityActionData')}
            up = {}
            for k, a in defaults.items():
                if k not in abilities or not abilities[k][1] or k > 367:
                    continue
                a = dict(a)
                if k in ov:
                    for col, val in zip(('Range', 'EffectArea', 'Formula', 'X', 'Y', 'CT', 'MPCost'), ov[k][1:]):
                        if val != -1:
                            a[col] = str(val)
                line = spell_line(a)
                if not line or int(a['MPCost']) == 0:
                    continue
                desc = re.sub(r'\n<color=151>.*$', '', abilities[k][1], flags=re.S)
                desc = re.sub(r' Trades [^.]*\.', '', desc)
                up[k] = fit(desc, line, LIMIT_ABILITY)
            write_variant(ab_db, 'Ability-en', up,
                          os.path.join(MOD, 'Options', 'FormulaText', 'Abilities', f'{power}_{econ}', NXD))
            over = [(k, visible(d)) for k, d in up.items() if visible(d) > ab_max]
            report.append((f'spells {power}_{econ}', len(up), max(visible(d) for d in up.values()), ab_max, over))
            if power == 'x1.3' and econ == 'Regabond':
                samples.update({abilities[k][0]: up[k] for k in (16, 18, 1, 28, 34, 9) if k in up})
    for name, d in samples.items():
        print(f'--- {name}\n{d}')
    for r in report:
        print(f'{r[0]}: {r[1]} texts, longest {r[2]} (base max {r[3]}), over: {r[4] or "none"}')


main()
