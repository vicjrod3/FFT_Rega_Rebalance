"""Wiki data export (Regabond, 2026-12-24): wiki/data.json, the effective game data with Regabond's defaults.

Layers: vanilla tables (Mod Studio data) < Regabond's live tables (= every Configure Mod option at its default) for
items, jobs, abilities, statuses; WotL Restoration's reference tables for its items 261-315; Regabond's text (item,
ability, job, command names and descriptions); Regabond's battle-code rules described as text (they change numbers
the tables can't show). Item rows come from tools/equipment_audit.py, so they carry the full abilities column.

Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I tools/export_wiki.py [FF16Tools.CLI.exe]
"""
import json, os, re, sqlite3, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
sys.path.insert(0, HERE)
import equipment_audit as A  # noqa: E402  (builds every item row, abilities included)
import equipment_notes as N  # noqa: E402

P = A.P
VAN, MOD = P.VAN, P.MOD
CLI = sys.argv[1] if len(sys.argv) > 1 else 'E:/Dev/FFT/Legacy/Tools/1.13.0/FF16Tools.CLI-win-x64/win-x64/FF16Tools.CLI.exe'
NXD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'data', 'enhanced', 'nxd')

# ------------------------------------------------------------------ text (Regabond's nxd -> sqlite)
db = os.path.join(tempfile.gettempdir(), 'regabond_wiki_text.sqlite')
subprocess.run([CLI, 'nxd-to-sqlite', '-i', NXD, '-o', db, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
con = sqlite3.connect(db)
TAG = re.compile(r'</?color[^>]*>|<[^>]+>')


def clean(s):
    return TAG.sub('', s or '').strip()


def text(table, cols='Name, Description'):
    return {r[0]: [clean(x) for x in r[1:]] for r in con.execute(f'select Key, {cols} from "{table}"')}


ITEM_T, ABIL_T, JOB_T, CMD_T = text('Item-en'), text('Ability-en'), text('Job-en'), text('JobCommand-en')

ELEMENTS = [(0x80, 'Fire'), (0x40, 'Lightning'), (0x20, 'Ice'), (0x10, 'Wind'), (0x08, 'Earth'), (0x04, 'Water'),
            (0x02, 'Holy'), (0x01, 'Dark')]


def elements(v):
    v = int(v)
    return [n for b, n in ELEMENTS if v & b] if v > 0 else []


# ------------------------------------------------------------------ rules the tables can't show
RULES = [
    'Guns: damage = WP x (6 + level / 20); stats, Brave and Faith do not matter. Magic guns cast their spell at Faith/3 %.',
    'Axes: damage rolls 75-100% of PA. Flails and bags: 50-100% of PA (vanilla: 1-100%).',
    'Bare hands: XA = PA x (Brave + 40) / 60; Brawler grows with level (x1.5 + Lv/100).',
    'Weapon on-hit procs: 19%; axes and flails 50%. Status chances scale with the target\'s Brave: '
    'Berserk/Doom/Confuse land more on brave targets, Charm/Traitor/Sleep less (x60%..x100%).',
    'Geomancy: status chance = min(80, X + 5 x PA), not scaled by Brave.',
    'Talk skills: Insult and Condemn use Brave/5 in place of MA; Entice uses (100 - Brave)/5.',
    'Evasion: class evasion counts from the front only (physical), shields from front and sides, the accessory slot '
    '(cloaks, and Regabond\'s armor evasion) from every side; each layer rolls separately. Physical attacks roll P-Ev, '
    'magic formulas roll M-Ev (no class evasion). Abilities without the Evadeable flag skip evasion entirely: Holy, '
    'Meteor, summons, Geomancy, the -ja spells, Holy Sword skills, Crush, Shockwave, Duskblade...',
    'Armor evasion (ItemEvasion.txt) is added to the accessory slot, capped at 80%.',
    'Spell power: x1.3 on damage spells (Configure Mod: Spell power).',
]

# ------------------------------------------------------------------ items
items = []
for r in A.rows:
    N.annotate(r, A)
    t = ITEM_T.get(r['id'], ['', ''])
    items.append({
        'id': r['id'], 'name': r['name'], 'kind': r['kind'], 'family': r['cat'], 'chapter': r['chapter'],
        'source': r['shop'], 'unlock_level': r['lv'] if r['chapter'] != 'rare' else None, 'price': r['price'],
        'wotl': r['source'] == 'WotL',
        'wp': r.get('wp'), 'parry': r.get('wev'), 'formula': r.get('formula'), 'element': None if r.get('element') in (None, 'None') else r.get('element'),
        'range': r.get('range'), 'attack_flags': r.get('flags'), 'on_hit': r.get('proc') or None, 'natural_user': r.get('user'),
        'damage': {f'lv{L}': r.get(f'dmg{L}') for L in A.LEVELS}, 'hits_to_ko_at_tier': r.get('htk_tier'),
        'hp': r.get('hpb'), 'mp': r.get('mpb'),
        'shield_evasion': [r['pev_sh'], r['mev_sh']] if 'pev_sh' in r else None,
        'accessory_evasion': [r['pev_acc'], r['mev_acc']] if 'pev_acc' in r else None,
        'item_evasion': [r['pev'], r['mev']] if (r.get('pev') or r.get('mev')) else None,
        'bonuses': r.get('nums') or {}, 'abilities': r['abilities'], 'feature_score': r['feat_score'],
        'effective_hp': {k: r.get(f'ehp_{k}') for k in ('front', 'side', 'back', 'mag')} if r.get('ehp_front') else None,
        'description': t[1] if len(t) > 1 and t[1] else r.get('desc', ''),
    })

# ------------------------------------------------------------------ shops by chapter
shops = P.merged('ItemShops', 'ItemShopsData.xml')
order = sorted(P.SHOP_LEVEL.items(), key=lambda kv: kv[1])
by_unlock = [{'unlock': k, 'level': v, 'items': [i['id'] for i in items if i['source'] == k]} for k, v in order]
towns = {i: s.get('Shops', '') for i, s in shops.items() if s.get('Shops') not in (None, '', 'None')}

# ------------------------------------------------------------------ abilities
ABIL = P.merged('Ability', 'AbilityData.xml')
cols = None
defaults = {}
for line in open(os.path.join(VAN, 'AbilityActionDefaults.txt'), encoding='utf-8'):
    if line.startswith('#columns:'):
        cols = line.split(':', 1)[1].strip().split('|')
    elif line.strip() and not line.startswith('#') and cols:
        v = line.strip().split('|')
        defaults[int(v[0])] = dict(zip(cols[1:], (int(x) for x in v[1:])))
over = {r[0]: dict(zip([c[1] for c in con.execute('pragma table_info(OverrideAbilityActionData)')], r))
        for r in con.execute('select * from OverrideAbilityActionData')}
FORM = {}
for line in open(os.path.join(VAN, 'FormulaNames.txt'), encoding='utf-8'):
    m = re.match(r'(\d+)\|(.*)', line)
    if m: FORM[int(m[1])] = m[2].strip()
OPT = P.load(os.path.join(VAN, 'ItemOptionsData.xml'), 'ItemOptions')

# skillsets: which command lists each ability
CMDS = P.merged('JobCommand', 'JobCommandData.xml')


def command_abilities(c):
    ext = set(re.findall(r'ExtendedAbility(\d+)', c.get('ExtendAbilityIdFlagBits', '') or ''))
    ids = []
    for n in range(1, 17):
        a = int(c.get(f'AbilityId{n}', 0) or 0)
        if a or str(n) in ext:
            ids.append(a + (256 if str(n) in ext else 0))
    ext2 = set(re.findall(r'ExtendRSMId(\d+)', c.get('ExtendReactionSupportMovementIdFlagBits', '') or ''))
    rsm = []
    for n in range(1, 7):
        a = int(c.get(f'ReactionSupportMovementId{n}', 0) or 0)
        if a or str(n) in ext2:
            rsm.append(a + (256 if str(n) in ext2 else 0))
    return ids, rsm


skillset_of = {}
commands = []
for cid, c in sorted(CMDS.items()):
    ids, rsm = command_abilities(c)
    if not ids and not rsm:
        continue
    name = CMD_T.get(cid, [''])[0]
    commands.append({'id': cid, 'name': name, 'abilities': ids, 'reaction_support_movement': rsm})
    for a in ids + rsm:
        if name:
            skillset_of.setdefault(a, []).append(name)

# Which evasion a formula rolls (fft_enhanced.exe: formula routines reaching 0x3055F0 = physical, 0x306D70 = magical);
# the roll only happens when the ability's Flags4 has 0x02 (Evadeable; 0x30588C tests [0x7B079A] = Flags4).
EV_PATH = {f: 'physical' for f in (1, 2, 5, 6, 37, 38, 39, 40, 43, 44, 45, 46, 47, 48, 49, 50, 55, 77, 79, 80, 99, 101, 102, 104)}
EV_PATH.update({f: 'magic' for f in (8, 9, 10, 14, 15, 16, 21, 22, 23, 26, 27, 30, 31, 36, 61, 78, 83, 85, 86, 89, 94, 95, 97, 98)})
abilities = []
for aid in sorted(set(ABIL) | set(defaults)):
    a, d, o = ABIL.get(aid, {}), dict(defaults.get(aid, {})), over.get(aid, {})
    for k in ('Range', 'EffectArea', 'Vertical', 'Element', 'Formula', 'X', 'Y', 'InflictStatus', 'CT', 'MPCost'):
        if o.get(k, -1) not in (-1, None):
            d[k] = o[k]
    for col, names in (('Flags12', ('Flags1', 'Flags2')), ('Flags34', ('Flags3', 'Flags4'))):
        for n, v in zip(names, json.loads(o.get(col) or '[]')):
            if v != -1: d[n] = v
    t = ABIL_T.get(aid, ['', ''])
    name = t[0] or a.get('_name', '')
    if not name:
        continue
    inflict = d.get('InflictStatus', 0)
    st = OPT.get(inflict) if inflict else None
    abilities.append({
        'id': aid, 'name': name, 'type': a.get('AbilityType'), 'skillsets': skillset_of.get(aid, []),
        'jp': int(a.get('JPCost', 0) or 0), 'learn_chance': int(a.get('ChanceToLearn', 0) or 0),
        'mp': d.get('MPCost'), 'ct': d.get('CT'), 'range': d.get('Range'), 'area': d.get('EffectArea'), 'vertical': d.get('Vertical'),
        'formula': d.get('Formula'), 'formula_text': FORM.get(d.get('Formula'), ''), 'x': d.get('X'), 'y': d.get('Y'),
        'element': elements(d.get('Element', 0) or 0),
        'status': f"{st['OptionType']}: {st['Effects']}" if st and st.get('OptionType') != 'None' else None,
        'flags': a.get('AIBehaviorFlags', ''), 'evadeable': bool(d.get('Flags4', 0) & 2),
        'evasion': ('none' if not d.get('Flags4', 0) & 2 else EV_PATH.get(d.get('Formula'), 'none')),
        'description': t[1] if len(t) > 1 else '',
    })

# ------------------------------------------------------------------ jobs and monsters
NEED = P.merged('JobNeedLevel', 'JobNeedLevelData.xml')
MCMD = P.merged('MonsterJobCommand', 'MonsterJobCommandData.xml')
GENERIC = range(74, 94)
need_by_job = {}
for i, n in NEED.items():
    req = {k: int(v) for k, v in n.items() if not k.startswith('_') and k != 'Id' and v.isdigit() and int(v)}
    need_by_job[n.get('_name', str(i))] = req


def stats_block(j):
    out = {}
    for s in ('HP', 'MP', 'Speed', 'PA', 'MA'):
        out[s] = {'multiplier': int(j.get(f'{s}Multiplier', 0) or 0), 'growth': int(j.get(f'{s}Growth', 0) or 0)}
    return out


def lv_stats(jid, base_hp=30):
    j = P.job(jid)
    return {f'lv{L}': {'hp': P.hp(base_hp, j['HPMultiplier'], j['HPGrowth'], L), 'pa': P.pa(jid, L), 'ma': P.ma(jid, L),
                       'sp': P.sp(jid, L)} for L in (1, 10, 20, 35, 50, 99)}


VJOB = P.load(os.path.join(VAN, 'JobData.xml'), 'Job')
jobs, monsters = [], []
for jid, j in sorted(P.JOBS.items()):
    t = JOB_T.get(jid, ['', '', ''])
    name = t[0] or VJOB.get(jid, {}).get('_name', '')
    if not name:
        continue
    common = {
        'id': jid, 'name': name, 'stats': stats_block(j), 'move': int(j.get('Move', 0) or 0), 'jump': int(j.get('Jump', 0) or 0),
        'class_evasion': int(j.get('CharacterEvasion', 0) or 0),
        'innate_status': j.get('InnateStatus'), 'immune': j.get('ImmuneStatus'), 'starting_status': j.get('StartingStatus'),
        'absorb': j.get('AbsorbElements'), 'nullify': j.get('NullifyElements'), 'halve': j.get('HalveElements'), 'weak': j.get('WeakElements'),
        'description': t[1] if len(t) > 1 else '',
    }
    if jid in MCMD or int(j.get('MonsterPortrait', 0) or 0) or jid >= 94 and jid not in range(160, 174):
        m = MCMD.get(int(j.get('JobCommandId', 0) or 0), MCMD.get(jid, {}))
        common['abilities'] = [int(m.get(f'AbilityId{n}', 0) or 0) for n in range(1, 5) if int(m.get(f'AbilityId{n}', 0) or 0)]
        common['at_level'] = lv_stats(jid, 120) if jid in P.JOBS else None
        monsters.append(common)
    else:
        cid = int(j.get('JobCommandId', 0) or 0)
        common.update({
            'generic': jid in GENERIC, 'skillset': CMD_T.get(cid, [''])[0], 'command_id': cid,
            'innate_abilities': [int(j.get(f'InnateAbilityId{n}', 0) or 0) for n in range(1, 5) if int(j.get(f'InnateAbilityId{n}', 0) or 0)],
            'equips': [x.strip() for x in (j.get('EquippableItems') or '').split(',') if x.strip()],
            'unlock': need_by_job.get(name, {}),
            'at_level': lv_stats(jid) if jid in GENERIC else None,
        })
        jobs.append(common)

# ------------------------------------------------------------------ statuses
STAT = P.load(os.path.join(VAN, 'StatusEffectData.xml'), 'StatusEffect')
mst = P.merged('StatusEffect', 'StatusEffectData.xml')
statuses = [{'id': i, 'name': STAT[i].get('_name', ''), 'order': mst[i].get('Order'), 'counter': mst[i].get('Counter'),
             'cancels': mst[i].get('CancelFlags'), 'no_stack': mst[i].get('NoStackFlags')} for i in sorted(mst) if STAT.get(i, {}).get('_name')]

# ------------------------------------------------------------------ options (Configure Mod) at their defaults
opts = []
cfg = open(os.path.join(ROOT, 'src', 'RegabondMod', 'Config.cs'), encoding='utf-8').read()
for m in re.finditer(r'\[DisplayName\("([^"]+)"\)\](.*?)public (\w+) (\w+) \{ get; set; \} = ([\w.]+);', cfg, re.S):
    desc = ' '.join(re.findall(r'"((?:[^"\\]|\\.)*)"', re.search(r'Description\((.*?)\)\]', m[2], re.S)[1])) if 'Description(' in m[2] else ''
    opts.append({'name': m[1], 'default': m[5].split('.')[-1], 'description': desc.replace('\\"', '"')})


# ------------------------------------------------------------------ glossary (keywords the page can link / tooltip)
GLOSSARY = {
    'status': {
        'KO': 'Knocked out; crystallizes after 3 turns unless revived.', 'Undead': 'Healing hurts, Phoenix Down/Raise can kill; revives on its own.',
        'Stone': 'Petrified: out of the fight until cured.', 'Doom': 'KO when its counter reaches 0.', 'Stop': 'Cannot act or move; evasion gone.',
        'Sleep': 'Cannot act; wakes when hit. Evasion gone.', 'Charm': 'Fights for the other side.', 'Traitor': 'Switches sides for the battle.',
        'Confuse': 'Acts at random.', 'Berserk': 'Attacks the nearest enemy automatically; PA x1.5.', 'Toad': 'Turned into a frog: only Attack.',
        'Chicken': 'Flees; Brave below 10.', 'Blind': 'Physical attacks miss more.', 'Silence': 'Cannot use spells or songs.',
        'Disable': 'Cannot act (can move).', 'Immobilize': 'Cannot move (can act).', 'Slow': 'CT fills at half speed.', 'Poison': 'Loses HP each turn.',
        'Oil': 'Takes double Fire damage.', 'Vampire': 'Becomes a vampire under AI control.', 'Haste': 'CT fills 1.5x faster.',
        'Protect': 'Physical damage x2/3.', 'Shell': 'Magic damage x2/3.', 'Regen': 'Regains HP each turn.', 'Reraise': 'Revives automatically when KO.',
        'Float': 'Immune to Earth; hovers over water and traps.', 'Reflect': 'Reflectable spells bounce back.', 'Faith': 'Faith 100: spells hit and heal harder, both ways.',
        'Atheist': 'Faith 0: immune to most spells, including healing.', 'Invisible': 'Untargetable by most attacks until it acts; enemies ignore it.',
    },
    'element': {e: f'{e} element. Absorb heals, Null blocks, Half halves, Weak doubles, Boost raises the wielder\'s {e} damage by 25%.'
                for e in ('Fire', 'Ice', 'Lightning', 'Wind', 'Earth', 'Water', 'Holy', 'Dark')},
    'stat': {'PA': 'Physical Attack: most weapons and physical skills.', 'MA': 'Magick Attack: spells, staves, poles, cast procs.',
             'Speed': 'How fast CT fills; also knives, bows and Throw.', 'Brave': 'Reaction chance; knight swords, katanas and bare hands scale with it.',
             'Faith': 'Spell power and hit chance, given and received.', 'Move': 'Tiles per move.', 'Jump': 'Height a unit can climb.',
             'WP': 'Weapon power.', 'Parry': 'Weapon evasion, used with the Parry reaction (innate on Knights).',
             'P-Ev': 'Physical evasion %.', 'M-Ev': 'Magic evasion %: dodges Evadeable magic (black magick, status magick, breaths); not Holy, summons, Geomancy.',
             'EHP': 'Effective HP: HP x Protect/Shell / product of (1 - evasion) for each layer that applies from that side.'},
    'flag': {'Doublehand-able': 'Can be held in both hands with Doublehand: damage x1.5.', 'dual-wield': 'Can be used with Dual Wield: two strikes.',
             'Throw-able': 'Ninjas can Throw it.', 'two-handed only (no shield)': 'Always takes both hands; no shield.',
             'Evadeable': 'The ability can be dodged. Abilities without it ignore evasion entirely.',
             'women only': 'Only female units can equip it.'},
    'tier': {'Legendary': 'Rare gear that punches above the rest (marked with a star).',
             'Unique': 'Can be had at most once or twice in a playthrough (no shop, Den or random-battle source).',
             'rare': 'Not sold: found, stolen, poached or story reward.'},
}
KEYWORDS = sorted({k for g in GLOSSARY.values() for k in g}, key=len, reverse=True)
for it in items:
    txt = ' '.join(str(it.get(k) or '') for k in ('abilities', 'on_hit', 'element')).replace('Holy Sword', '')
    it['keywords'] = sorted({k for k in KEYWORDS if re.search(r'(?<![A-Za-z])' + re.escape(k) + r'(?![a-z])', txt)})

version = json.load(open(os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'ModConfig.json'), encoding='utf-8-sig'))['ModVersion']
out = {'mod': "Regabond's Rebalance", 'version': version,
       'notes': 'Effective data with every Configure Mod option at its default. Chapters: Ch1..Ch4 by shop unlock; "rare" = not sold.',
       'chapter_levels': {'Ch1': 1, 'Ch2': 15, 'Ch3': 27, 'Ch4': 40, 'rare': A.RARE_LV},
       'rules': RULES, 'glossary': GLOSSARY, 'options': opts, 'items': items, 'shops': {'by_unlock': by_unlock, 'towns_by_shop_row': towns},
       'jobs': jobs, 'commands': commands, 'abilities': abilities, 'monsters': monsters, 'statuses': statuses}
os.makedirs(os.path.join(ROOT, 'wiki'), exist_ok=True)
path = os.path.join(ROOT, 'wiki', 'data.json')
json.dump(out, open(path, 'w', encoding='utf-8'), ensure_ascii=False, indent=1, default=str)
print(path, os.path.getsize(path), 'bytes;', {k: len(v) for k, v in out.items() if isinstance(v, list)})
