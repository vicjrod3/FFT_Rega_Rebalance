"""Round 2 of the equipment audit (Regabond, 2026-12-24): "you missed part of what makes an item".

For every row built by tools/equipment_audit.py this adds:
  abilities  - everything the item does, in one place: stats, auto-statuses (always / at battle start), immunities,
               elements (absorb / null / half / weak / boost), on-hit proc and its chance, formula, element, range and
               hand flags (Doublehand, dual wield, throwable, two-handed only), parry, evasion, and Regabond's code rules
               (axe/flail/bag rolls, guns, magic guns, Brave-scaled swords).
  feat_score - a rough value of the non-stat features (see VALUE below): what can justify an item sitting off the curve.
  feat_note  - the redeeming (+) and damning (-) features by name.
  ehp_*      - effective HP. Armor: its natural wearer at the item's tier wearing only this piece.
               EHP = HP x Protect/Shell factor / product(1 - evasion of every layer that applies from that side).
               Shields and accessories: the multiplier they give (x1.25 = 25% more effective HP from that side).

Evasion layers (research/evasion_code.md, fft_enhanced.exe): class evasion front only; shields front and side; the
accessory slot (mantles + Regabond's item evasion) every side. Each layer rolls separately, so they multiply.
Code read 2026-12-24 (0x30588C): for any ability other than the plain Attack the evasion roll only happens when the
ability's Flags4 has 0x02 (Evadeable). Physical formulas roll P-Ev, magic formulas M-Ev. 72 of 157 magic abilities
can be dodged (black magick, Time/status magick, breaths); Holy, Meteor, summons, Geomancy, the -ja spells cannot.
EHP vs magic = HP x Shell / (1 - M-Ev), i.e. against an evadeable spell.
"""

PROTECT_ALWAYS, PROTECT_START = 1.5, 1.25   # Protect/Shell: damage x2/3 (always) / for the opening turns

# Value of a feature, in "points" (1 point ~ the worth of PA/MA +1 on the right job). Negative = a drawback.
ALWAYS = {'Haste': 4, 'Reraise': 4, 'Invisible': 4, 'Protect': 2.5, 'Shell': 2, 'Regen': 2.5, 'Float': 1.5, 'Reflect': 1,
          'Faith': 1, 'Atheist': -1, 'Undead': -1.5, 'Berserk': -2, 'Slow': -3, 'Charm': -4, 'Toad': -4}
START = {'Haste': 2, 'Reraise': 3, 'Invisible': 2.5, 'Protect': 1.25, 'Shell': 1, 'Regen': 1.25, 'Float': 0.75,
         'Reflect': 0.5, 'Faith': 0.5, 'Immobilize': -1, 'Undead': -1}
IMMUNE_BIG = {'KO', 'Stone', 'Doom', 'Stop', 'Charm', 'Traitor', 'Berserk', 'Confuse', 'Sleep', 'Toad', 'Vampire', 'Undead'}
STAT = {'PA': 1, 'MA': 1, 'Sp': 2.5, 'Move': 1.5, 'Jump': 0.5}
ELEM = {'Absorb': 1, 'Null': 0.75, 'Half': 0.5, 'Weak': -0.75, 'Boost': 0.5}
PROC_STATUS = {'Stone': 3, 'KO': 3, 'Death': 3, 'Doom': 2.5, 'Stop': 2.5, 'Charm': 2, 'Traitor': 2, 'Confuse': 1.5,
               'Sleep': 1.5, 'Toad': 1.5, 'Disable': 1.5, 'Immobilize': 1, 'Silence': 1, 'Slow': 1.5, 'Blind': 1,
               'Poison': 0.75, 'Oil': 0.75, 'Undead': 0.5, 'Berserk': 0.5, 'Faith': 0.25, 'Vampire': 1.5,
               'Atheist': 0.5, 'Chicken': 0.5}
HANDS = {'TwoHands': 'Doublehand-able', 'TwoSwords': 'dual-wield', 'Throwable': 'Throw-able',
         'ForcedTwoHands': 'two-handed only (no shield)'}
RANGE_KIND = {'Striking': 'melee', 'Lunging': 'reach 2 (hits 2 tiles in line)', 'Direct': 'ranged, straight line',
              'Arc': 'ranged arc'}
FEMALE = {'Bag', 'Perfume', 'HairAdornment'}
CAT_RULE = {
    'Axe': 'damage rolls 75-100% of PA; strikes the front and both side tiles, allies spared (Regabond)', 'Flail': 'damage rolls 50-100% of PA (Regabond)',
    'Bag': 'damage rolls 50-100% of PA (Regabond)', 'Gun': 'damage WP x (6 + Lv/20): ignores stats, Brave, Faith',
    'KnightSword': 'damage scales with Brave; Holy Sword skills scale with its WP', 'Katana': 'damage scales with Brave; Draw Out',
    'FellSword': 'damage scales with Brave', 'Polearm': 'Jump uses its WP', 'Throwing': 'Throw ammo (Sp x WP)',
    'Bomb': 'Throw ammo (Sp x WP)', 'Knife': 'XA (PA+Sp)/2', 'NinjaBlade': 'XA (PA+Sp)/2', 'Bow': 'XA (PA+Sp)/2',
    'Staff': 'XA = MA', 'Pole': 'XA = MA', 'Instrument': 'XA (PA+MA)/2', 'Book': 'XA (PA+MA)/2', 'Cloth': 'XA (PA+MA)/2',
}
# Behaviour hard-coded in the game for an item, not in any table (by item name).
HARD = {'Materia Blade': 'required for Cloud\'s Limit skills', 'Materia Blade Plus': 'counts as a Materia Blade?'}


def _split(v):
    return [x.strip() for x in str(v).split(',') if x.strip()]


def features(r):
    """(text parts, score, +notes, -notes)."""
    nums = r.get('nums', {})
    parts, score, plus, minus = [], 0.0, [], []

    def add(txt, pts):
        nonlocal score
        score += pts
        if pts >= 1: plus.append(txt)
        elif pts <= -0.75: minus.append(txt)

    for k, lab in (('PA', 'PA'), ('MA', 'MA'), ('Sp', 'Speed'), ('Move', 'Move'), ('Jump', 'Jump')):
        if nums.get(k):
            v = nums[k]; parts.append(f'{lab} {v:+d}'); add(f'{lab} {v:+d}', STAT[k] * v)
    for s in _split(nums.get('Always', '')):
        parts.append(f'always {s}'); add(f'always {s}', ALWAYS.get(s, 1))
    for s in _split(nums.get('Starts', '')):
        parts.append(f'starts with {s}'); add(f'starts with {s}', START.get(s, 0.5))
    imm = _split(nums.get('Immune', ''))
    if imm:
        parts.append('immune ' + ', '.join(imm))
        add(f'immune to {len(imm)} statuses' if len(imm) > 3 else 'immune ' + ', '.join(imm),
            sum(0.5 if s in IMMUNE_BIG else 0.25 for s in imm))
    for k, lab in (('Absorb', 'absorbs'), ('Null', 'nullifies'), ('Half', 'halves'), ('Weak', 'weak to'), ('Boost', 'boosts')):
        es = _split(nums.get(k, ''))
        if es:
            parts.append(f"{lab} {', '.join(es)}"); add(f"{lab} {', '.join(es)}", ELEM[k] * len(es))
    if nums.get('JP'):
        parts.append('JP Boost'); add('JP Boost', 1)
    if r['kind'] == 'Weapon':
        f = r.get('formula')
        if r.get('element') not in (None, '', 'None'):
            parts.append(f"{r['element']} element"); score += 0.5
        proc = r.get('proc') or ''
        if proc:
            parts.append('on hit: ' + proc)
            if f == 2:
                add('casts ' + proc.split('casts ')[-1].split(' (')[0], 1.5 if '50%' not in proc else 2)
            elif f == 6:
                add('drains HP', 1.5)
            elif f == 7:
                add('heals instead of hurting', -2)
            else:
                st = proc.split(': ')[-1].split(' (')[0]
                pts = sum(PROC_STATUS.get(s, 1) for s in _split(st))
                if proc.startswith('Cancel'): pts = 0.5
                add(('cures ' if proc.startswith('Cancel') else 'inflicts ') + st, pts)
        fl = _split(r.get('flags', ''))
        hands = [HANDS[x] for x in fl if x in HANDS]
        if 'ForcedTwoHands' in fl:
            hands = [h for h in hands if h != 'Doublehand-able']
        kind = [RANGE_KIND[x] for x in fl if x in RANGE_KIND]
        rng = r.get('range')
        parts.append(f"range {rng}" + (f" ({kind[0]})" if kind else ''))
        if hands: parts.append(', '.join(hands))
        if r.get('wev'): parts.append(f"parry {r['wev']}")
        if r.get('cat') in CAT_RULE: parts.append(CAT_RULE[r['cat']])
        if r.get('id') in (74, 75, 76): parts.append('magic gun: casts at Faith/3 %')
    if r.get('pev_sh') or r.get('mev_sh'):
        parts.append(f"shield evasion {r.get('pev_sh', 0)}/{r.get('mev_sh', 0)} (front+side)")
    if r.get('pev_acc') or r.get('mev_acc'):
        parts.append(f"evasion {r.get('pev_acc', 0)}/{r.get('mev_acc', 0)} (all sides)")
    if r.get('pev') or r.get('mev'):
        parts.append(f"item evasion {r.get('pev', 0)}/{r.get('mev', 0)} (all sides)")
    if r.get('mpb'):
        parts.append(f"MP {r['mpb']:+d}"); add(f"MP +{r['mpb']}", 0.5 + r['mpb'] / 40)
    if r.get('name') in HARD:
        parts.append(HARD[r['name']]); plus.append(HARD[r['name']])
    if r.get('cat') in FEMALE:
        parts.append('women only'); minus.append('women only')
    return parts, round(score, 1), plus, minus


def enrich(r, E):
    parts, score, plus, minus = features(r)
    if r.get('hpb'):
        parts.insert(0, f"HP {r['hpb']:+d}")
    r['abilities'] = '; '.join(parts)
    r['feat_score'] = score
    r['feat_note'] = '; '.join(['+ ' + p for p in plus] + ['- ' + m for m in minus])
    nums = r.get('nums', {})
    always, start = _split(nums.get('Always', '')), _split(nums.get('Starts', ''))
    prot = PROTECT_ALWAYS if 'Protect' in always else PROTECT_START if 'Protect' in start else 1.0
    shell = PROTECT_ALWAYS if 'Shell' in always else PROTECT_START if 'Shell' in start else 1.0
    pev, mev = (r.get('pev') or 0) / 100, (r.get('mev') or 0) / 100
    if r['kind'] in ('Head', 'Body'):
        jid = {'Knight': E.KNIGHT, 'Thief': E.THIEF, 'Black Mage': E.BLACK}[r['wearer']]
        cev = int(E.P.JOBS[jid].get('CharacterEvasion', 0) or 0) / 100
        hp = r['basehp_tier'] + r['hpb']
        r['ehp_front'] = round(hp * prot / ((1 - cev) * (1 - pev)))
        r['ehp_side'] = r['ehp_back'] = round(hp * prot / (1 - pev))
        r['ehp_mag'] = round(hp * shell / (1 - mev))
        r['ehp_note'] = f"{r['wearer']} Lv{r['lv']} base {r['basehp_tier']} + item; class Ev {int(cev*100)} front only"
    elif r['kind'] in ('Shield', 'Accessory'):
        ps = (r.get('pev_sh') or 0) / 100
        pa = min(0.8, (r.get('pev_acc') or 0) / 100 + pev)
        r['ehp_front'] = f"x{prot / ((1 - ps) * (1 - pa)):.2f}"
        r['ehp_side'] = r['ehp_front']
        r['ehp_back'] = f"x{prot / (1 - pa):.2f}"
        ms = (r.get('mev_sh') or 0) / 100
        ma = min(0.8, (r.get('mev_acc') or 0) / 100 + mev)
        r['ehp_mag'] = f"x{shell / ((1 - ms) * (1 - ma)):.2f}"
        r['ehp_note'] = 'multiplier on the wearer; magic: vs evadeable spells (not Holy, summons, Geomancy)'
