"""P18 (Regabond 2027-01-02): every job ability description = one lore sentence + short highlighted mechanics lines
(<color=151>Label:</color> value), at most 4 lines. Built from our own files only: the ability text copies, the
overrideabilityactiondata of each Spells option, and the game's own ability action table in the exe (read-only, for the
fields our overrides leave at -1). No Mod Studio files.

- Damage magic (formula 8) and healing magic (formula 12): the Scaling/Hit line gets the spell's power and element,
  from the copy's matching Spells option (power is the game's Y; the core deals 0.65 x MA x power, times Faith).
- Throws, jump ranges, Aim, Arithmeticks, reactions, supports and movement abilities: the lore sentence is kept, and
  the mechanics move to labelled lines (MECH below, written from the game's rules and our code).
Idempotent (a description is rebuilt from its lore sentence each run).
Usage: python -I -X utf8 tools/ability_mechanics.py <FF16Tools.CLI.exe> <work dir> <FFT_enhanced.exe>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
TOOL, WORK, EXE = sys.argv[1:4]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
L = lambda label, value: f'<color=151>{label}:</color> {value}'
ELEM = [(0x80, 'fire'), (0x40, 'lightning'), (0x20, 'ice'), (0x10, 'wind'), (0x08, 'earth'), (0x04, 'water'), (0x02, 'holy'), (0x01, 'dark')]

# The game's ability action table (20 bytes per id, ids 0-367): range, area, vertical, ?, ?, flags, flags, element,
# formula, X, Y, inflict, CT, MP. Found by the Fire/Thunder/Blizzard rows; file offset = RVA (the image is read flat).
def exe_table():
    import struct
    d = open(EXE, 'rb').read()
    pe = struct.unpack_from('<I', d, 0x3C)[0]; nsec = struct.unpack_from('<H', d, pe + 6)[0]; opt = struct.unpack_from('<H', d, pe + 20)[0]
    secs = []
    for i in range(nsec):
        o = pe + 24 + opt + 40 * i
        vsize, va, rsize, raw = struct.unpack_from('<IIII', d, o + 8)
        secs.append((va, max(vsize, rsize), raw))
    def at(rva, n):
        for va, sz, raw in secs:
            if va <= rva < va + sz: return d[raw + rva - va: raw + rva - va + n]
    base = 0x789620
    rows = {i: at(base + 20 * i, 20) for i in range(368)}
    assert rows[16][7] == 0x80 and rows[16][8] == 8 and rows[16][10] == 14, 'exe ability table not where expected'
    return rows

def sqlite_of(nxd):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(nxd, d)
    db = os.path.join(WORK, 'db_' + os.path.basename(nxd) + '.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db)
    t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    return c, t, db

def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

def spells(variant, base):
    p = os.path.join(MOD, 'Options', 'Spells', variant, 'FFTIVC', 'data', 'enhanced', 'nxd', 'overrideabilityactiondata.nxd')
    c, t, _ = sqlite_of(p)
    out = {}
    for k, el, f, y in c.execute(f'select Key, Element, Formula, Y from {t}'):
        b = base.get(k)
        if b is None: continue
        out[k] = (b[7] if el == -1 else el, b[8] if f == -1 else f, b[10] if y == -1 else y)
    for k, b in base.items(): out.setdefault(k, (b[7], b[8], b[10]))
    c.close()
    return out

# Hand-written mechanics (the game's rules; our code's changes where it has them).
THROW = L('Scaling', "Speed and the thrown weapon's power") + '\n' + L('Uses', 'one from the inventory')
MECH = {k: THROW for k in range(382, 393)}
for k, n in zip(range(394, 399), (2, 3, 4, 5, 8)): MECH[k] = L('Jump range', f'{n} tiles across') + '\n' + L('Stacking', 'only the highest counts')
for k, n in zip(range(399, 406), range(2, 9)): MECH[k] = L('Jump range', f'{n} tiles up or down') + '\n' + L('Stacking', 'only the highest counts')
for k, n in zip(range(406, 414), (1, 2, 3, 4, 5, 7, 10, 20)): MECH[k] = L('Potency', f'+{n}') + '\n' + L('Cost', 'longer charge time')
for k, n in zip(range(414, 418), ('CT', 'level', 'EXP', 'elevation')): MECH[k] = L('Sets', f'target stat: {n}') + '\n' + L('Needs', 'a trigger value')
for k, n in zip(range(418, 422), ('prime numbers', 'multiples of 5', 'multiples of 4', 'multiples of 3')): MECH[k] = L('Sets', f'trigger: {n}')
MECH.update({
    447: L('Blocks', 'physical attacks from the front or side (weapon parry)'),
    448: L('Grants', 'much higher evasion against Speechcraft'),
    449: L('Grants', 'higher parry and evasion when attacked'),
    450: L('Grants', 'catches thrown items: no damage, the item is kept'),
    452: L('Grants', 'higher evasion against arrows and bolts'),
    453: L('Grants', 'strikes first against attacks from within weapon range'),
    454: L('Equips', 'heavy helms and armor'), 455: L('Equips', 'shields'), 456: L('Equips', 'swords'), 457: L('Equips', 'katana'),
    458: L('Equips', 'crossbows'), 459: L('Equips', 'polearms'), 460: L('Equips', 'axes'), 461: L('Equips', 'guns'),
    462: L('Grants', 'magick MP cost halved'),
    463: L('Grants', 'JP and Job EXP x1.5'),
    464: L('Grants', 'EXP x1.5'),
    465: L('Grants', 'physical damage dealt x4/3'),
    466: L('Grants', 'physical damage taken x2/3'),
    467: L('Grants', 'magick damage dealt x4/3'),
    468: L('Grants', 'magick damage taken x2/3'),
    469: L('Grants', 'physical attacks ignore evasion'),
    470: L('Target', 'a critically wounded enemy creature'),
    471: L('Grants', "a creature slain by Attack leaves its carcass (a shop item)"),
    473: L('Grants', 'Speechcraft works on creatures'),
    474: L('Grants', 'Items can be thrown up to 4 tiles'),
    475: L('Grants', "equipment can't be destroyed or stolen"),
    476: L('Grants', 'one-handed weapon in both hands: weapon power x1.5'),
    477: L('Grants', 'a weapon in each hand: two attacks a turn'),
    478: L('Grants', 'a hidden ability for allied creatures next to the unit (height up to 3)'),
    480: L('Grants', 'the Reequip command'),
    482: L('Grants', 'shorter spell charge time'),
    484: L('Grants', 'max HP +20%'),
    485: L('Grants', 'damage dealt x1.5, damage taken x1.5'),
    486: L('Grants', 'Move +1'), 487: L('Grants', 'Move +2'),
    488: L('Grants', 'allies within 2 tiles: Move +1 on their turn'),
    489: L('Grants', 'Jump +1'), 490: L('Grants', 'Jump +2'), 491: L('Grants', 'Jump +3'),
    492: L('Grants', 'any height can be climbed'),
    493: L('Grants', 'HP restored on each move'), 494: L('Grants', 'MP restored on each move'),
    495: L('Grants', 'EXP on each move'), 496: L('Grants', 'JP and Job EXP on each move'),
    498: L('Grants', 'warps to the tile; may fail past Move and Jump'),
    499: L('Grants', 'warps to the tile; never fails'),
    500: L('Grants', 'no slowdown in marshes, swamps and fens'),
    501: L('Grants', 'no slowdown in rivers, lakes and the sea'),
    502: L('Grants', 'walks and stops on water'), 503: L('Grants', 'swims and stops in deep water'),
    504: L('Grants', 'walks and stops on lava'),
    506: L('Grants', 'permanent Float'),
    507: L('Grants', 'flies over units and obstacles'),
    508: L('Grants', 'after moving: allies within 2 tiles regain 5% of max HP'),
    509: L('Grants', 'finds hidden items on tiles (rare ones more often for Chemists)'),
})
# 479 (Evasive Stance), 441 (Auto-Potion) and 451/422-446 keep their own sentences; only the trigger moves to a line.

def lore(d):
    """The first sentence of the text (before any labelled line, ' / ' or <br>)."""
    d = d.split('\n<color=151>')[0]
    d = re.split(r'\s*/\s*Trigger:|<br>|\n', d)[0].strip()
    return d

def rebuild(k, d, sp):
    if '<color=151>' not in d and (k in MECH or ' / Trigger:' in d or '\nTrigger:' in d):
        trig = re.search(r'Trigger:\s*([^\n<]+)', d)
        lines = [lore(d)]
        if k in MECH: lines.append(MECH[k])
        if trig: lines.append(L('Trigger', trig.group(1).strip()))
        return '\n'.join(lines)
    if k in MECH and d.split('\n')[0] != lore(d) and k >= 382:
        return lore(d) + '\n' + MECH[k]
    if k < 368 and k in sp:
        el, f, y = sp[k]
        if f in (8, 12) and y and '<color=151>' in d:
            word = 'power' if f == 8 else 'healing power'
            elem = ', '.join(n for b, n in ELEM if el & b)
            tag = f'{word} {y}' + (f' ({elem})' if elem and f == 8 else '')
            out = []
            done = False
            for line in d.split('\n'):
                if not done and re.match(r'<color=151>(Scaling|Hit):</color>', line):
                    line = re.sub(r';? ?(healing )?power \d+( \([a-z, ]+\))?$', '', line.rstrip())
                    line = line + '; ' + tag; done = True
                out.append(line)
            return '\n'.join(out)
    return d

def main():
    base = exe_table()
    cache = {}
    for p in sorted(glob.glob(os.path.join(MOD, '**', 'ability.en.nxd'), recursive=True)):
        rel = os.path.relpath(p, MOD)
        m = re.search(r'Abilities[\\/]([^\\/]+)[\\/]', rel)
        variant = m.group(1) if m and m.group(1) != 'TestFreeJp' else 'x1.3_Regabond'   # the default Spell power/economy
        if variant not in cache: cache[variant] = spells(variant, base)
        sp = cache[variant]
        c, t, db = sqlite_of(p)
        n = 0
        for k, d in list(c.execute(f'select Key, Description from {t}')):
            if not d or not d.strip(): continue
            nd = rebuild(k, d, sp)
            if nd != d:
                if nd.count('\n') > 3: print(f'  {rel}: {k} would be {nd.count(chr(10)) + 1} lines, kept')
                else: c.execute(f'update {t} set Description=? where Key=?', (nd, k)); n += 1
        c.commit(); c.close()
        if n:
            out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
            run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
        print(f'{n} row(s): {rel}')

main()
