"""Final formula audit (2026-12-30, research/formula_audit_final.md): every formula id 0..106, who uses it after our
table changes and hooks, and its status. Read-only.
Reads: the game exe (ability action records 0x789620, skillsets 0x67E210 / monster 0x67F4C0 / special 0x67F340, weapon
records 0x80F690, chemist records 0x80FB70; layouts and formula names from skeewirt's fft-tic-reference, CC BY 4.0) and
our own tables (overrideabilityactiondata.nxd, JobCommandData.xml, MonsterJobCommandData.xml, ItemWeaponData.xml,
ability / item .nxd names). Writes balance/formula_audit.csv.
Usage: <re-venv python> -I -X utf8 tools/formula_audit.py <FF16Tools.CLI.exe> <work dir>"""
import csv, os, re, shutil, sqlite3, subprocess, sys, xml.etree.ElementTree as ET
import pefile

TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
TAB = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
NXD = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'nxd')
REF = r'E:/Dev/FFT/_reference/fft-tic-reference/docs/areas/formulas.md'
EXE = r'C:/Program Files (x86)/Steam/steamapps/common/FINAL FANTASY TACTICS - The Ivalice Chronicles/FFT_enhanced.exe'
img = pefile.PE(EXE, fast_load=True).get_memory_mapped_image()


def sqlite_of(name):
    d = os.path.join(WORK, name); shutil.rmtree(d, ignore_errors=True); os.makedirs(os.path.join(d, 'in'))
    shutil.copy(os.path.join(NXD, name + '.nxd'), os.path.join(d, 'in'))
    db = os.path.join(d, 'db.sqlite')
    subprocess.run([TOOL, 'nxd-to-sqlite', '-i', os.path.join(d, 'in'), '-o', db, '-g', 'fft'], check=True,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    return sqlite3.connect(db)


abil = {r[0]: r[1] for r in sqlite_of('ability.en').execute('select Key, Name from "Ability-en"')}
item = {r[0]: r[1] for r in sqlite_of('item.en').execute('select Key, Name from "Item-en"')}
ov = {r[0]: r for r in sqlite_of('overrideabilityactiondata').execute('select Key, Formula from OverrideAbilityActionData')}

names = {}
for m in re.finditer(r'\[Formula_(\d+)_(\w+)\]\([^)]*\) \| `[^`]*` \| ([^|]*)\|', open(REF, encoding='utf-8').read()):
    names[int(m.group(1))] = (m.group(2), m.group(3).strip())


def formula(a):
    f = img[0x789620 + 20 * a + 8]
    o = ov.get(a)
    if o and o[1] is not None and o[1] >= 0: f = o[1]
    return f


def rows(path, tag):
    out = {}
    if not os.path.exists(path): return out
    for e in ET.parse(path).getroot().iter(tag):
        out[int(e.findtext('Id'))] = {c.tag: c.text for c in e}
    return out


# skillsets (action slots only), with our XML overrides
used = {}  # ability id -> set of skillset labels
jx = rows(os.path.join(TAB, 'JobCommandData.xml'), 'JobCommand')
for s in range(176):
    r = img[0x67E210 + 25 * s: 0x67E210 + 25 * s + 25]
    ids = [r[3 + i] | (((r[i // 8] >> (7 - i % 8)) & 1) << 8) for i in range(16)]
    for i in range(16):
        v = jx.get(s, {}).get(f'AbilityId{i + 1}')
        if v is not None: ids[i] = int(v)
    for a in ids:
        if a: used.setdefault(a, set()).add(f'skillset {s}')
mx = rows(os.path.join(TAB, 'MonsterJobCommandData.xml'), 'MonsterJobCommand')
for s in range(176, 224):
    r = img[0x67F4C0 + 5 * (s - 176): 0x67F4C0 + 5 * (s - 176) + 5]
    ids = [r[1 + i] | (((r[0] >> (7 - i)) & 1) << 8) for i in range(4)]
    for i in range(4):
        v = mx.get(s, {}).get(f'AbilityId{i + 1}')
        if v is not None: ids[i] = int(v)
    for a in ids:
        if a: used.setdefault(a, set()).add('monster')
for s in range(224, 227):
    r = img[0x67F340 + 25 * (s - 224): 0x67F340 + 25 * (s - 224) + 25]
    for i in range(16):
        a = r[3 + i] | (((r[i // 8] >> (7 - i % 8)) & 1) << 8)
        if a: used.setdefault(a, set()).add(f'skillset {s}')

users = {f: [] for f in range(107)}
for a in range(1, 368):
    if a not in used: continue
    f = formula(a)
    if f in users: users[f].append(('ability', a, abil.get(a, str(a)), 'monster' if used[a] == {'monster'} else 'job'))
# weapons (item 1..127) with our ItemWeaponData overrides
wx = rows(os.path.join(TAB, 'ItemWeaponData.xml'), 'ItemWeapon')
for i in range(1, 128):
    f = img[0x80F690 + 8 * i + 2]
    if wx.get(i, {}).get('Formula') is not None: f = int(wx[i]['Formula'])
    if item.get(i) and f in users: users[f].append(('weapon', i, item[i], ''))
# chemist items, with BattleItems' load-time rows (N1)
CHEM = {242: 58, 245: 58, 247: 58, 249: 58, 248: 56}
for i in range(240, 256):
    f = CHEM.get(i, img[0x80FB70 + 3 * (i - 240)])
    if item.get(i) and f in users: users[f].append(('item', i, item[i], ''))

out = os.path.join(ROOT, 'balance', 'formula_audit_users.csv')
with open(out, 'w', newline='', encoding='utf-8') as fh:
    w = csv.writer(fh); w.writerow(['formula', 'name', 'kind', 'id', 'user', 'side'])
    for f in range(107):
        for u in users[f]: w.writerow([f, names.get(f, ('', ''))[0], *u])
for f in range(107):
    n = names.get(f, ('-', ''))[0]
    us = users[f]
    print(f, n, len(us), '; '.join(f"{u[2]}{'(m)' if u[3] == 'monster' else ''}{'[w]' if u[0] == 'weapon' else ''}{'[i]' if u[0] == 'item' else ''}" for u in us)[:400])

# ---- status of each formula (hand-written from our hooks and tools; see research/formula_audit_final.md) ----
# kind: damage / heal / drain / status / buff / utility / none.  status: core / hooked / data / vanilla / unused
C, H, D, V = 'core', 'hooked', 'data', 'vanilla'
INFO = {
    1: ('damage', C, 'WeaponHooks family stat + DamageCore x0.65; monsters use natural power 5.5 (N3)'),
    2: ('damage', C, 'weapon attack in the core; the spell cast is a proc on every hit (WeaponHooks); magic guns go back to formula 4'),
    3: ('damage', C, 'guns: 5 + 0.15 x level as the stat (WeaponHooks); Charge in the core'),
    4: ('damage', H, 'magic guns: WP x spell power x Faith x Faith, sent here by WeaponHooks (no table users)'),
    5: ('damage', C, 'weapon attack without element; no current user'),
    6: ('drain', C, 'weapon drain in the core; the drain finish is scaled once'),
    7: ('heal', C, 'healing weapons in the core'),
    8: ('damage', C, 'spells in the core; tiers 12/17/20/25 (data); rod cantrip'),
    9: ('damage', V, '% of max HP; scales with the target by design'),
    10: ('status', V, 'Faith status'), 11: ('buff', V, 'Faith buff'),
    12: ('heal', C, 'healing magic in the core; Cure line Y set by heal_pass'),
    13: ('heal', V, 'revive, % of max HP'), 14: ('status', V, 'instant death'),
    15: ('drain', V, '% MP drain'), 16: ('drain', V, '% HP drain'),
    18: ('buff', V, 'Quick'), 20: ('buff', V, 'Golem'), 21: ('utility', V, 'Return'), 22: ('utility', V, 'MP to 0'),
    23: ('damage', V, 'to 1 HP'), 26: ('status', V, 'stat sap'), 27: ('drain', V, '% MP damage'),
    28: ('heal', H, 'songs: PerformerHooks (Seraph Song MA x 6, songs while dancing)'),
    29: ('damage', H, 'dances: PerformerHooks'),
    30: ('damage', 'unused', 'Heaven line moved to formula 78 (unique_core); HeavenNether strike rule'),
    31: ('damage', C, 'Nether line, inverse Faith, in the core; HeavenNether strikes x units/tiles'),
    32: ('damage', C, 'Draw Out, MA x Y no Faith (draw_out.py)'),
    33: ('damage', D, 'Bizen Osafune: MP damage MA x 2 (heal_pass); MP damage, not in the core'),
    34: ('buff', V, 'Draw Out buffs'), 35: ('heal', C, 'Murasame, MA x 10 in the core'),
    36: ('damage', C, 'GeomancyCore: (PA + MA) x 13/8 x 2; status chance per terrain'),
    37: ('utility', V, 'rend equipment'), 38: ('utility', H, 'steal: success marked for our steal rules'),
    39: ('utility', V, 'steal gil'), 40: ('utility', V, 'steal EXP'),
    41: ('status', H, 'Charm / Steal Heart work on any target'), 42: ('status', H, 'Speechcraft Brave talk uses MA'),
    43: ('status', V, 'rend stats'), 44: ('drain', V, 'rend MP %'),
    45: ('damage', C, 'Holy Sword PA x (WP + Y), Y lowered'), 46: ('damage', C, 'Crush'),
    47: ('damage', C, 'Duskblade, Infernal Strike; Mage Masher poison hook'), 48: ('damage', C, 'Shadowblade'),
    49: ('damage', H, 'MonkArts: Monk moves on the punch; monster physical specials 1.3/1.5 x their attack (N3)'),
    50: ('damage', H, 'Pummel: 2-4 half punches, each rolls to hit'),
    51: ('status', V, 'status by PA + X'), 52: ('heal', H, 'Chakra PA x 3, MP a quarter'), 53: ('heal', V, 'revive by PA'),
    54: ('buff', V, 'Focus'), 55: ('damage', C, 'Rush / Throw Stone PA x 1..Y in the core; Rush knockback hook'),
    56: ('status', D, 'status only; Oil Flask uses new inflict row 127, Antidote + Blind, Gold Needle + Silence'),
    57: ('buff', V, 'Tailwind'), 58: ('buff', H, 'Steel, Prayer, Inner Calm, Stand Fast; the four Brave/Faith items (BattleItems)'),
    59: ('buff', V, 'Shout'), 60: ('heal', V, 'Chant / Energize: user pays HP; Sanguine Sword gets the Dark Knight Brave multiplier'),
    61: ('status', V, 'magic status'), 62: ('damage', 'unused', 'to 1 HP, no user'),
    63: ('status', H, 'Leg / Arm Shot hit rule'), 64: ('status', V, 'Seal Evil'), 65: ('status', V, 'Celestial Stasis'),
    66: ('damage', C, 'constructs PA x Y, Y halved'),
    67: ('damage', V, 'by HP lost'), 68: ('damage', V, 'current MP'), 69: ('damage', V, 'by HP lost'),
    71: ('drain', V, '% HP drain'), 72: ('heal', H, 'Potion / Hi-Potion: flat + % max HP (PotionHooks)'),
    73: ('heal', H, 'Ether / Hi-Ether (PotionHooks)'), 74: ('heal', 'unused', 'Elixir slot is now the Saint\'s Candle (N1)'),
    75: ('heal', V, 'Phoenix Down'), 76: ('heal', H, 'Choco Cure, Life Nymph: MA x 5.5 x 1.05 (DamageCore.MonsterHeal, N3)'), 77: ('drain', V, '% drain'),
    78: ('damage', C, 'MA x Y in the core: Cloud, Reis, Heaven line, breaths; monster MA skills and Dark Whisper MA x 5.5 x 1.0/1.5 (N3)'),
    79: ('damage', V, 'by HP lost'), 80: ('status', V, 'physical status'), 81: ('status', V, 'monster status by MA'),
    82: ('damage', V, 'self-destruct by HP'), 83: ('damage', V, '% of HP'), 84: ('heal', H, 'Magick Nymph MP: a quarter of the monster heal (DamageCore.MonsterHeal, N3)'),
    85: ('status', V, 'PA down'), 86: ('status', V, 'MA down'), 87: ('utility', V, 'Bequeath Bacon'),
    88: ('status', V, 'Malboro Spores'), 89: ('status', V, 'Level Drain'), 90: ('status', V, 'Dragon\'s Charm'),
    91: ('heal', V, 'Dragon\'s Gift'), 92: ('buff', V, 'Dragon\'s Might'), 93: ('buff', V, 'Dragon\'s Speed'),
    94: ('damage', 'unused', 'Dark Whisper moved to formula 78 and the monster rule (N3)'),
    95: ('damage', 'unused', 'Nanoflare moved to formula 78'), 96: ('damage', 'unused', 'no user'),
    97: ('status', V, 'Brave change by MA'), 98: ('status', V, 'Brave change'),
    99: ('damage', C, 'Throw: PA x WP (ThrowAim) in the core; bombs by level'),
    100: ('damage', C, 'Jump: spear 1.5 x attack in the core'),
    101: ('drain', 'unused', 'no user (Infernal Strike moved to 47)'), 102: ('drain', 'unused', 'no user'),
    103: ('damage', C, 'Crushing Blow + Dark Knight Brave multiplier'), 104: ('damage', C, 'Abyssal Blade + Dark Knight multiplier'),
    105: ('damage', C, 'Unholy Sacrifice + Dark Knight multiplier, halved'),
    106: ('damage', V, 'Barrage: re-dispatch to another formula (the weapon\'s)'),
}
EXTRA = {99: ['Throw (Ninja, items)', 'Throw Bombs'], 100: ['Jump (Dragoon)'], 4: ['magic guns via WeaponHooks']}
with open(os.path.join(ROOT, 'balance', 'formula_audit.csv'), 'w', newline='', encoding='utf-8') as fh:
    w = csv.writer(fh)
    w.writerow(['formula', 'name', 'kind', 'status', 'in_use', 'user_count', 'monster_only', 'users', 'note'])
    for f in range(107):
        n = names.get(f, ('', ''))[0]
        kind, st, note = INFO.get(f, ('none', 'unused', 'no formula in the table'))
        us = [u[2] + (' (monster)' if u[3] == 'monster' else '') + (' [weapon]' if u[0] == 'weapon' else '') + (' [item]' if u[0] == 'item' else '') for u in users[f]] + EXTRA.get(f, [])
        inuse = bool(us)
        if not inuse and st not in ('unused',): st = st if f in EXTRA else 'unused'
        mon = inuse and all('(monster)' in u for u in us)
        w.writerow([f, n, kind, st, 'yes' if inuse else 'no', len(us), 'yes' if mon else 'no', '; '.join(us), note])
print('wrote balance/formula_audit.csv')
