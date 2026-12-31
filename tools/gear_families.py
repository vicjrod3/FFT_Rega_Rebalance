"""Gear stat trims, the Gold family, Crystal Mail and Diamond Helm (Regabond 2026-12-30/31).

- Stacking trims (Regabond's card: "Trims only"):
  - Lordly Robe PA 0; Zeus Mace PA +1; Genji Gloves PA/MA +1/+1.
  - Brass Coronet MA +2; Dreamwaker and Crown Scepter MA +3; Acacia Hat Speed +1.
  - Hardscale Bag: no Speed (leaves row 11).
- Gold = Faith up, Dark (unholy) resist, Holy boost, each piece different:
  - Golden Shield: halves Dark (kept). Golden Staff: halves and boosts Holy, casts Holy (kept).
  - Golden Helm: Faith at battle start (row 54). Gold Hairpin: boosts Holy (row 2, with Holy Lance).
  - Golden Armor: boosts Holy and halves Dark (row 70). Golden Axe: Holy element.
- Crystal Mail: immune Stone and Doom (row 79, freed: Rod and Oak Staff move to the identical row 1).
- Diamond Helm: Protect at battle start (row 82, the Diamond family's row).

New rows set every field, because a free row may still hold the game's own values.

Idempotent. Usage: python -I -X utf8 tools/gear_families.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
TAB = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
TOOL, WORK = sys.argv[1], sys.argv[2]
def rd(p): return open(p, encoding='utf-8', newline='').read()
def wr(p, s): open(p, 'w', encoding='utf-8', newline='').write(s)

def set_fields(s, tag, key, fields, comment=None):
    nl = '\r\n' if '\r\n' in s else '\n'
    m = re.search(rf'<{tag}>\s*<Id>{key}</Id>.*?</{tag}>', s, re.S)
    if not m:
        c = f' <!-- {comment} -->' if comment else ''
        body = ''.join(f'{nl}      <{f}>{v}</{f}>' for f, v in fields)
        new = f'  <{tag}>{nl}      <Id>{key}</Id>{c}{body}{nl}    </{tag}>{nl}  '
        i = s.rindex('</Entries>'); return s[:i] + new + s[i:]
    b = m.group(0)
    for f, v in fields:
        if re.search(rf'<{f}>[^<]*</{f}>', b): b = re.sub(rf'<{f}>[^<]*</{f}>', f'<{f}>{v}</{f}>', b)
        else: b = re.sub(rf'(<Id>{key}</Id>[^\r\n]*)', rf'\1{nl}      <{f}>{v}</{f}>', b, count=1)
    if comment:
        b = re.sub(rf'(<Id>{key}</Id>)( <!--.*?-->)?', rf'\1 <!-- {comment} -->', b, count=1)
    return s[:m.start()] + b + s[m.end():]

def full(**kw):
    base = dict(PABonus=0, MABonus=0, SpeedBonus=0, MoveBonus=0, JumpBonus=0, InnateStatus='None', ImmuneStatus='None',
                StartingStatus='None', AbsorbElements='None', NullifyElements='None', HalveElements='None',
                WeakElements='None', StrongElements='None')
    base.update(kw); return list(base.items())

# 1. bonus rows
p = os.path.join(TAB, 'ItemEquipBonusData.xml'); s = rd(p)
s = set_fields(s, 'ItemEquipBonus', 17, [('PABonus', 0)])
s = set_fields(s, 'ItemEquipBonus', 16, [('PABonus', 1)])
s = set_fields(s, 'ItemEquipBonus', 18, [('PABonus', 1), ('MABonus', 1)])
# 2026-12-31 fix: rows 54 and 70 were NOT free - the White Staff and the Barrette point at them (their values came from
# the game's table, which our partial file didn't list). They get their game values back; the Gold pieces move to
# WotL Restoration's free rows 106/107 (its header: rows 106-254 are free for new bonuses).
s = set_fields(s, 'ItemEquipBonus', 54, full(ImmuneStatus='Doom, Sleep'), 'White Staff (game values)')
s = set_fields(s, 'ItemEquipBonus', 70, full(ImmuneStatus='KO, Stone, Traitor, Confuse, Vampire, Berserk, Stop, Charm, Sleep'), 'Barrette (game values)')
s = set_fields(s, 'ItemEquipBonus', 79, full(ImmuneStatus='Stone, Doom'), 'Crystal Mail')
s = set_fields(s, 'ItemEquipBonus', 2, [], 'Holy Lance, Gold Hairpin')
s = set_fields(s, 'ItemEquipBonus', 53, [], 'Black Cowl')
s = set_fields(s, 'ItemEquipBonus', 50, [], "Lamia's Harp")
s = set_fields(s, 'ItemEquipBonus', 84, [], 'Platinum Shield')
s = set_fields(s, 'ItemEquipBonus', 82, [], 'Kiyomori, Diamond Armor, Diamond Shield, Diamond Helm')
s = set_fields(s, 'ItemEquipBonus', 11, [], 'Green Beret, Lambent Hat, Akademy Blade')
s = set_fields(s, 'ItemEquipBonus', 81, [('SpeedBonus', 0)], 'Ninja Gear (Speed trimmed: Speed cap +3, 2026-12-31)')
s = s.replace('Wizard Clothing, Silken Robe, Luminous Robe, Mage\'s Cloak -->', 'Wizard Clothing, Silken Robe, Luminous Robe, Mage\'s Cloak, Rod, Oak Staff -->')
wr(p, s)
p = os.path.join(TAB, 'WotLItemEquipBonusData.xml'); s = rd(p)
for row, f, v, c in ((87, 'MABonus', 3, 'Dreamwaker'), (89, 'MABonus', 3, 'Crown Scepter'),
                     (92, 'SpeedBonus', 1, 'Acacia Hat'), (93, 'MABonus', 2, 'Brass Coronet'),
                     (97, 'SpeedBonus', 0, 'Mirage Vest')):
    s = set_fields(s, 'ItemEquipBonus', row, [(f, v)], f'{c} (stacking trim 2026-12-30)')
s = set_fields(s, 'ItemEquipBonus', 106, full(StartingStatus='Faith'), 'Golden Helm (Gold family)')
s = set_fields(s, 'ItemEquipBonus', 107, full(HalveElements='Dark', StrongElements='Holy'), 'Golden Armor (Gold family)')
wr(p, s)
p = os.path.join(TAB, 'WotLItemWeaponData.xml'); s = rd(p)
s = set_fields(s, 'ItemWeapon', 266, [('Elements', 'Holy')])
wr(p, s)
# MA cap +7 (Regabond 2026-12-31): Wizard's Robe and Magepower Gloves go from row 14 (MA +2) to row 1 (MA +1);
# the MA +2/+3 weapons can't be dual-wielded any more (TwoSwords dropped), so two of them can't stack.
NODUAL = {30: 'Throwable, TwoHands, Striking', 56: 'TwoHands, Striking', 63: 'TwoHands, Striking', 66: 'TwoHands, Striking'}
NODUAL_W = {269: 'TwoHands, Striking', 270: 'TwoHands, Striking', 271: 'TwoHands, Striking', 272: 'TwoHands, Striking'}
# Regabond 2026-12-31 (H1-H3, research/handedness.md): Materia Blades (row 32, shared with Materia Blade+) and knight
# swords lose dual wield (keep Doublehand); flails become two-handed only.
NODUAL[32] = 'Throwable, TwoHands, Striking'
# H2 (Regabond 2026-12-31, 'H1, H2, and H3'; Dec 28: 'knight swords become 2-handed weapons'): two-handed only
for k in (33, 34, 35, 36, 37): NODUAL[k] = 'ForcedTwoHands, Throwable, Striking'
for k in (67, 68, 69, 70): NODUAL[k] = 'ForcedTwoHands, Throwable, Striking'
NODUAL_W[275] = 'ForcedTwoHands, Throwable, Striking'  # Durandal (knight sword)
# knight swords WP 7 -> 8 (Regabond 2026-12-31): two-handed only, 'same as 1-handed + Doublehand, slightly higher' (sword 5 x1.5 = 7.5)
KS_WP8 = {33, 34, 35, 36, 37, 275}
NODUAL_W[273] = 'ForcedTwoHands, Throwable, Striking'  # Vesper (flail)
# Doublehand skips two-handed-only weapons (Regabond, relayed 2026-12-31): the game's Doublehand needs the weapon's
# "may be held in both hands" flag (TwoHands, 0x04), so two-handed-only weapons drop it. The grip itself comes from
# ForcedTwoHands (0x01) alone (Hands_IsTwoHandGrip), and the shield rule reads only 0x01: equipping is unchanged.
for k in (48, 49, 50): NODUAL[k] = 'ForcedTwoHands, Throwable, Striking'          # axes
for k in range(83, 92): NODUAL[k] = 'ForcedTwoHands, Arc'                         # bows
for k in (265, 266): NODUAL_W[k] = 'ForcedTwoHands, Throwable, Striking'          # Francisca, Golden Axe
NODUAL_W[274] = 'ForcedTwoHands, Arc'                                             # Sagittarius Bow
for k in range(278, 283): NODUAL_W[k] = 'ForcedTwoHands, Striking'                # fell swords
p = os.path.join(TAB, 'ItemWeaponData.xml'); s = rd(p)
for k, fl in NODUAL.items(): s = set_fields(s, 'ItemWeapon', k, [('AttackFlags', fl)] + ([('Power', 8)] if k in KS_WP8 else []))
wr(p, s)
p = os.path.join(TAB, 'WotLItemWeaponData.xml'); s = rd(p)
for k, fl in NODUAL_W.items(): s = set_fields(s, 'ItemWeapon', k, [('AttackFlags', fl)] + ([('Power', 8)] if k in KS_WP8 else []))
wr(p, s)
p = os.path.join(TAB, 'ItemEquipBonusData.xml'); s = rd(p)
s = set_fields(s, 'ItemEquipBonus', 14, [], "Runeblade, Wizard's Rod, Mage's Staff, Celebrant's Miter")
s = s.replace("Luminous Robe, Mage's Cloak, Rod, Oak Staff -->", "Luminous Robe, Mage's Cloak, Rod, Oak Staff, Wizard's Robe, Magepower Gloves -->")
wr(p, s)
EB = {118: 0, 149: 106, 166: 2, 178: 107, 182: 79, 151: 82, 202: 1, 217: 1}
for p in glob.glob(os.path.join(MOD, '**', 'ItemData.xml'), recursive=True):
    s = rd(p)
    s = re.sub(r'<EquipBonusId>79</EquipBonusId>', '<EquipBonusId>1</EquipBonusId>', s)  # Rod, Oak Staff -> row 1
    for k, row in EB.items(): s = set_fields(s, 'Item', k, [('EquipBonusId', row)])
    wr(p, s)

# 2. text
def tagl(k, v): return f'<color=151>{k}:</color> {v}'
def eq_edit(lines, fn):
    for i, l in enumerate(lines):
        if l.startswith('<color=151>Equipped:</color>'):
            parts = [x.strip() for x in l.split('</color>', 1)[1].split(',')]
            parts = [y for y in (fn(x) for x in parts) if y]
            if parts: lines[i] = tagl('Equipped', ', '.join(parts))
            else: del lines[i]
            return lines
    return lines
def replace_or_add(lines, old_prefix, new):
    if new in lines: return lines
    for i, l in enumerate(lines):
        if old_prefix and l.startswith(old_prefix): lines[i] = new; return lines
    tier = [i for i, l in enumerate(lines) if l.startswith('<color=151>Tier:') or l.startswith('<color=151>Scaling:')]
    lines.insert(tier[0] if tier else len(lines), new); return lines
EDITS = {
    202: lambda L: eq_edit(L, lambda x: 'MA +1' if x == 'MA +2' else x),
    217: lambda L: eq_edit(L, lambda x: 'MA +1' if x == 'MA +2' else x),
    197: lambda L: eq_edit(L, lambda x: None if x == 'Speed +1' else x),
    303: lambda L: [l.replace('raises speed and grants immunity', 'grants immunity') for l in L],
    65: lambda L: eq_edit(L, lambda x: 'PA +1' if x == 'PA +2' else x),
    118: lambda L: eq_edit(L, lambda x: None if x == 'Speed +1' else x),
    207: lambda L: eq_edit(L, lambda x: None if x == 'PA +2' else x),
    216: lambda L: eq_edit(L, lambda x: {'PA +2': 'PA +1', 'MA +2': 'MA +1'}.get(x, x)),
    149: lambda L: replace_or_add(L, '<color=151>Immune:</color> Doom', tagl('Grants', 'Faith (battle start)')),
    166: lambda L: replace_or_add(L, '<color=151>Immune:</color> Silence', tagl('Boosts', 'Holy')),
    178: lambda L: replace_or_add(L, None, tagl('Halves', 'Dark')),
    266: lambda L: replace_or_add(L, None, tagl('Element', 'Holy')),
    182: lambda L: replace_or_add(L, '<color=151>Grants:</color> Shell', tagl('Immune', 'Stone, Doom')),
    151: lambda L: replace_or_add(L, '<color=151>Immune:</color> Confuse', tagl('Grants', 'Protect (battle start)')),
}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
n = 0
for path in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); os.makedirs(d, exist_ok=True)
    for f in glob.glob(os.path.join(d, '*')): os.remove(f)
    shutil.copy(path, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    ch = 0
    for k, fn in EDITS.items():
        r = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not r or not r[0]: continue
        nd = '\n'.join(fn(r[0].split('\n')))
        if nd != r[0]: c.execute(f'update {t} set Description=? where Key=?', (nd, k)); ch += 1
    c.commit(); c.close()
    if ch:
        out = os.path.join(WORK, 'out'); os.makedirs(out, exist_ok=True)
        for f in glob.glob(os.path.join(out, '*')): os.remove(f)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, 'item.en.nxd'), path); n += 1
print('item.en.nxd copies changed:', n)
