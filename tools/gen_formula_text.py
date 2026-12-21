"""Generates the "Regabond + scaling" text: weapon and ability descriptions that name the stats each one scales with
(e.g. "Scaling: PA and Speed", "Scaling: MA and Faith"), for the Text option's third choice.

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
TYPE_SCALING = {
    'Knife': 'PA and Speed', 'NinjaBlade': 'PA and Speed', 'Bow': 'PA and Speed',
    'Sword': 'PA', 'Polearm': 'PA', 'Crossbow': 'PA', 'Rod': 'PA', 'Cloth': 'PA',
    'KnightSword': 'PA and Brave', 'Katana': 'PA and Brave',
    'Axe': 'PA (75-100%)', 'Flail': 'PA (50-100%)', 'Bag': 'PA (50-100%)',
    'Staff': 'MA', 'Pole': 'MA', 'Book': 'PA and MA', 'Instrument': 'PA and MA',
    'Gun': 'WP (+ level)', 'Throwing': 'Speed', 'Bomb': 'Speed',
}
SPELLBLADES = {24, 29}  # the battle-code hook: (PA + MA) / 2 x WP
OLD_CLAUSE = re.compile(r'(When attacking, [^.]*\.\s*|The damage dealt varies greatly\.\s*)')


PACK_WIDTH = 0  # one labeled bit per line (Regabond, 2026-12-21: side-by-side bits wrapped mid-label in game)


def pack(labeled):
    """Puts short labeled bits side by side ("Element: Fire  Boosts: Fire") so a description stays 3-4 lines."""
    out = []
    for b in labeled:
        vis = lambda t: len(re.sub(r'<[^>]+>', '', t))
        if out and vis(out[-1]) + 2 + vis(b) <= PACK_WIDTH: out[-1] += '  ' + b
        else: out.append(b)
    return out


def weapon_text(old, cat, w, opts, ability_names):
    lines = old.split('\n')
    ours = re.compile(r'^<color=151>(?:Scaling|Range|Basic range):</color>')
    mech = [l for l in lines if l.startswith('<color=151>')]  # item_text_pass.py's labeled lines (Scaling/Range redone below)
    keep = [l for l in lines if not l.startswith('<color=151>')]
    text = '\n'.join(keep)
    text = OLD_CLAUSE.sub('', text).replace(' \n', '\n').strip()
    text = re.sub(r'\n\s*$', '', text)
    wp = int(w['Power'])
    f = int(w['Formula'])
    oid = int(w.get('OptionsAbilityId', 0) or 0)
    if f == 3:
        dmg = 'WP (+ level)'  # WeaponHooks: WP x (6 + level/20)
    elif f == 4:
        dmg = 'WP and Faith (caster and target)'  # magic guns: WP x a random Fire/Ice/Bolt tier's power
    elif f == 7:
        dmg = 'MA (heals the target)'
    elif f in (45, 47, 48):
        dmg = 'PA' + {47: ', absorbs MP', 48: ', absorbs HP', 45: ''}[f]
    elif w.get('_id') in SPELLBLADES:
        dmg = 'PA and MA'
    else:
        dmg = TYPE_SCALING.get(cat, 'PA')
        if f == 6:
            dmg += ', absorbs HP'
    parts = [label('Scaling') + dmg]
    # On-hit procs and elements are in the item's own text (tools/item_text_pass.py), with the real chances.
    pass
    rng = int(w.get('Range', 1) or 1)
    if rng > 1 and cat not in ('Throwing', 'Bomb'):
        parts.append(label('Range') + str(rng))
    bits = [x for l in mech for x in l.split('  ') if not ours.match(x)] + parts
    return fit(text, '\n'.join(pack(bits)), LIMIT_ITEM)


# ---------------- spells ----------------
def formula_names():
    names = {}
    for line in open(os.path.join(STUDIO, 'FormulaNames.txt'), encoding='utf-8'):
        if '|' in line and not line.startswith('#'):
            k, v = line.strip().split('|', 1)
            names[int(k)] = v
    return names


FORMULA_NAMES = formula_names()


def studio_defaults():
    cols, rows = None, {}
    for line in open(os.path.join(STUDIO, 'AbilityActionDefaults.txt'), encoding='utf-8'):
        if line.startswith('#columns:'):
            cols = line.split(':', 1)[1].strip().split('|')
        elif line.strip() and not line.startswith('#'):
            p = line.strip().split('|')
            rows[int(p[0])] = dict(zip(cols, p))
    return rows


STAT_TOKENS = [(r'\bPA\b', 'PA'), (r'\bMA\b', 'MA'), (r'\bSP\b', 'Speed'), (r'Brave', 'Brave'),
               (r'F\(|CasF|TarF', 'Faith'), (r'LVL', 'Level'), (r'MaxHP|CurHP', 'HP'), (r'CurMP', 'MP')]
SKIP_FORMULAS = {0, 2, 5, 17, 19, 24, 25, 70}


def stats_in(text):
    text = re.sub(r'[+-](PA|MA|SP|Brave)[/A-Za-z]*', '', text.split('//')[0])  # stat changes, notes: not scaling
    return [name for pat, name in STAT_TOKENS if re.search(pat, text)]


def spell_line(a):
    """'Scaling: MA and Faith' / 'Hit: MA and Faith': the stats that matter, from FFTPatcher's formula name."""
    f = int(a['Formula'])
    name = FORMULA_NAMES.get(f, '').split('//')[0]
    if f in SKIP_FORMULAS or not name or 'Blank' in name:
        return None
    i = name.find('Hit')
    effect, hit = (name[:i], name[i:]) if i >= 0 else (name, '')
    bits = []
    eff = stats_in(effect)
    if eff:
        bits.append(label('Scaling') + ' and '.join(eff))
    hs = stats_in(hit)
    talk = {'122': ['Brave'], '124': ['Brave'], '116': ['low Brave']}.get(str(a.get('id', '')))
    if talk and f == 42:  # the battle-code hook replaces MA with the caster's Brave
        hs = talk
    if hs:
        bits.append(label('Hit') + ' and '.join(hs))
    if f == 36:  # Geomancy: the battle-code hook gives min(80, X + 5 x PA) (vanilla 19%)
        x = int(a['X'])
        bits.append(label('Status') + (f"{x}% + 5 x PA (max 80%)" if x > 0 else "19%"))
    if not bits and f in FALLBACK:
        t = FALLBACK[f]
        t = t.replace('{BRAVE_PMS}', brave_pms(a.get('X'), a.get('Y')))
        bits.append(t.replace('{X}', str(a.get('X', ''))).replace('{Y}', str(a.get('Y', ''))))
    return '  '.join(bits) or None


# Formulas whose name lists no stat (Regabond: every description names what it scales with or how it hits).
FALLBACK = {
    1: label('Scaling') + 'PA (or the weapon)',
    28: label('Hit') + '{X}%', 29: label('Hit') + '{X}%',
    34: label('Hit') + '100%', 56: label('Hit') + '100%', 90: label('Hit') + '100%',
    # Buffs that add a set amount scale with nothing: they say what they grant (Regabond, 2026-12-21).
    54: label('Grants') + 'PA +{Y}', 57: label('Grants') + 'Speed +{Y}', 58: label('Grants') + 'Brave +{Y}',
    59: label('Grants') + '{BRAVE_PMS}', 92: label('Grants') + '{BRAVE_PMS}', 87: label('Grants') + 'Level +1',
    93: label('Grants') + 'an immediate turn',
    71: label('Scaling') + "target's HP ({Y}%)", 91: label('Scaling') + "target's max HP ({Y}%)",
    101: label('Scaling') + 'PA and WP, absorbs HP', 102: label('Scaling') + 'PA and WP',
    103: label('Hit') + "MA vs target's MA", 104: label('Scaling') + 'PA and WP',
    105: label('Scaling') + "caster's HP", 106: label('Scaling') + 'equipped weapon',
}


def brave_pms(x, y):
    """Shout-style buffs: Brave +X and PA/MA/Speed +Y, leaving out a part that is 0."""
    out = []
    if int(x or 0): out.append(f'Brave +{x}')
    if int(y or 0): out.append(f'PA, MA and Speed +{y}')
    return ', '.join(out) or 'nothing'


# Old unlabeled ability sentences -> the labeled vocabulary (None: already said by the Scaling/Hit line).
SENTENCE_LABELS = [
    (r"Uses the caster's and target's Faith\.", None),
    (r"Based on the target's max HP\.", None),
    (r"Better with a brave caster\.", ('Caster', 'High Brave')),
    (r"Better with a timid caster\.", ('Caster', 'Low Brave')),
    (r"More likely to land on brave targets\.", ('Target', 'High Brave')),
    (r"Less likely to land on brave targets\.", ('Target', 'Low Brave')),
    (r"Stronger against low-Faith targets\.", ('Target', 'Low Faith')),
    (r"Deals the target's missing HP\.", ('Damage', "target's missing HP")),
    (r"May cover the target in Oil\.", ('Inflicts', 'Oil')),
    (r"May inflict ([A-Za-z ]+)\.", ('Inflicts', r'\1')),
]


# Earlier wordings, already in the text, and their short forms (Regabond, 2026-12-21).
SHORTER = {
    '<color=151>Caster:</color> high Brave helps': '<color=151>Caster:</color> High Brave',
    '<color=151>Caster:</color> low Brave helps': '<color=151>Caster:</color> Low Brave',
    '<color=151>Target:</color> high Brave more likely': '<color=151>Target:</color> High Brave',
    '<color=151>Target:</color> high Brave resists': '<color=151>Target:</color> Low Brave',
    '<color=151>Target:</color> low Faith takes more': '<color=151>Target:</color> Low Faith',
}


# Lines for abilities with no formula of their own (the battle-code hooks).
EXTRA = {472: [label('Scaling') + 'PA and Brave (bare hands)']}  # Brawler; fists hit PA x (2 + Brave/20)


def ability_parts(desc):
    """Splits an ability text into lore and labeled bits (old sentences converted, existing colored bits kept)."""
    lore, bits = [], []
    for line in (desc or '').split('\n'):
        if line.startswith('<color=151>'):
            bits += [SHORTER.get(b, b).replace('<color=151>Cure:</color>', '<color=151>Cures:</color>') for b in line.split('  ')]
            continue
        rest = line
        for pat, lab_ in SENTENCE_LABELS:
            m = re.search(pat, rest)
            if m:
                if lab_: bits.append(label(lab_[0]) + m.expand(lab_[1]))
                rest = (rest[:m.start()] + rest[m.end():]).strip()
        if rest: lore.append(rest)
    return ' '.join(lore).replace(' <br>', '<br>'), bits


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
            w["_id"] = i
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
            for k, (n, d) in abilities.items():  # every ability: old sentences become labeled lines
                lore, bits = ability_parts(d)
                bits += [b for b in EXTRA.get(k, []) if b not in bits]
                if bits and (k not in defaults or k > 367):
                    up[k] = fit(lore, '\n'.join(pack(bits)), LIMIT_ABILITY)
            for k, a in defaults.items():
                if k not in abilities or not abilities[k][1] or k > 367:
                    continue
                a = dict(a)
                if k in ov:
                    for col, val in zip(('Range', 'EffectArea', 'Formula', 'X', 'Y', 'CT', 'MPCost'), ov[k][1:]):
                        if val != -1:
                            a[col] = str(val)
                line = spell_line(a)
                lore, bits = ability_parts(abilities[k][1])
                lore = re.sub(r' Trades [^.]*\.', '', lore)
                ours = re.compile(r'^<color=151>(?:Scaling|Hit|Status):</color>')
                bits = [b for b in bits if not ours.match(b)] + (line.split('  ') if line else [])
                bits += [b for b in EXTRA.get(k, []) if b not in bits]
                if bits:
                    up[k] = fit(lore, '\n'.join(pack(bits)), LIMIT_ABILITY)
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
