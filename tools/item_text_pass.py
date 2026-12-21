"""Item description pass (Regabond, 2026-12-21): every item's text states what it really does, from the tables.

Rebuilds the effect sentences of each item description (ids 1-260) from Regabond's merged tables:
  - weapons: the on-hit proc ("19% on hit: casts Rush." / "19% on hit: inflicts Poison.") and the weapon's element;
  - everything: the equip bonus ("Equipped: MA +1, MP +10. Grants Protect. Immune to Sleep, Doom. Halves Fire.").
The flavour line, range/attack-power lines and other sentences (e.g. "When attacking, absorbs the target's HP.") stay.
Idempotent. Edits Options/Text/Regabond/.../item.en.nxd and the FFTIVC copy; rerun gen_formula_text.py after.

Usage: python -I -X utf8 tools/item_text_pass.py <FF16Tools.CLI.exe> <vanilla TableData dir> <work dir> [--dry]
"""
import os, re, shutil, sqlite3, subprocess, sys
import xml.etree.ElementTree as ET

TOOL, VAN, WORK = sys.argv[1:4]
DRY = '--dry' in sys.argv
MOD = 'FFT.Regabonds.Rebalance'
NXD = 'FFTIVC/data/enhanced/nxd'
TEXT = f'{MOD}/Options/Text/Regabond/{NXD}/item.en.nxd'
LIVE = f'{MOD}/{NXD}/item.en.nxd'
ABIL = f'{MOD}/Options/Text/Regabond/{NXD}/ability.en.nxd'
REG = f'{MOD}/FFTIVC/tables/enhanced'
LIMIT = 243
PROC = 19  # the game's fixed weapon proc chance (0x306C10)
PROC_BY_CATEGORY = {'Axe': 50, 'Flail': 50}  # Regabond's battle-code hook (WeaponHooks.AxeFlailProc)
BUFFS = {'Faith', 'Haste', 'Protect', 'Shell', 'Regen', 'Reraise', 'Float', 'Reflect', 'Invisible'}

ELEM = ['Fire', 'Ice', 'Lightning', 'Wind', 'Earth', 'Water', 'Holy', 'Dark']
STATUS_WORD = {'Charm': 'Charm', 'Undead': 'Undead'}
NOT_SHOWN = {'Float'}  # never needs a callout? (kept: shown when granted)


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def to_sqlite(path, name):
    d = os.path.join(WORK, name); shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    shutil.copy(path, d)
    db = os.path.join(WORK, name + '.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    return db


def load(p):
    try: r = ET.parse(p).getroot().find('Entries')
    except FileNotFoundError: return {}
    return {int(e.find('Id').text): {c.tag: (c.text or '').strip() for c in e if c.tag != 'Id'} for e in r}


def merged(n):
    v = load(os.path.join(VAN, n + '.xml'))
    for k, x in load(os.path.join(REG, n + '.xml')).items(): v.setdefault(k, {}).update(x)
    return v


def items_of(v):
    return [x.strip() for x in (v or '').split(',') if x.strip() and x.strip() != 'None']


def lst(xs):
    return ', '.join(xs[:-1]) + ' and ' + xs[-1] if len(xs) > 1 else xs[0]


def elems(v):
    xs = items_of(v)
    return [e for e in ELEM if e in xs]


def load_evasion():
    """ItemEvasion.txt (the battle-code evasion hook): item id -> (physical, magical)."""
    ev = {}
    path = os.path.join(MOD, 'ItemEvasion.txt')
    if os.path.exists(path):
        for line in open(path, encoding='utf-8'):
            t = line.split('#')[0].split()
            if len(t) >= 3 and t[0].isdigit() and (int(t[1]) or int(t[2])): ev[int(t[0])] = (int(t[1]), int(t[2]))
    return ev


def equip_sentences(bonus, mp, ev=(0, 0)):
    out = []
    stats = [f'{lab} +{bonus.get(f)}' for f, lab in (('PABonus', 'PA'), ('MABonus', 'MA'), ('SpeedBonus', 'Speed'),
                                                       ('MoveBonus', 'Move'), ('JumpBonus', 'Jump'))
             if bonus.get(f) not in (None, '', '0')]
    if mp: stats.append(f'MP +{mp}')
    if ev[0]: stats.append(f'Evasion +{ev[0]}%')
    if ev[1]: stats.append(f'Magic evasion +{ev[1]}%')
    if bonus.get('BoostJP') == 'true': stats.append('more JP')
    if stats: out.append('Equipped: ' + ', '.join(stats) + '.')
    grant = items_of(bonus.get('InnateStatus'))
    start = [s for s in items_of(bonus.get('StartingStatus')) if s not in grant]
    if grant: out.append('Grants ' + lst(grant) + '.')
    if start: out.append('Starts battle with ' + lst(start) + '.')
    imm = items_of(bonus.get('ImmuneStatus'))
    if imm: out.append('Immune to ' + (lst(imm) if len(imm) <= 5 else 'most status ailments') + '.')
    for f, verb in (('AbsorbElements', 'Absorbs'), ('NullifyElements', 'Nullifies'), ('HalveElements', 'Halves'),
                    ('WeakElements', 'Weak to'), ('StrongElements', 'Boosts')):
        es = elems(bonus.get(f))
        if es: out.append(f'{verb} ' + ('all elements' if len(es) >= 7 else lst(es)) + '.')
    return out


STRIP = [r'Has high attacking power, but inflicts Stone upon the wielder at the start of battle\.\s*', r'While equipped,[^.\n]*(?:\.|$)', r'Also grants [^.]*\.', r'When (?:attacking|used to perform a standard attack), has a chance (?:of|to) (?:inflicting|inflict|casting|cast|removing|granting)[^.]*\.',
         r'Boosts (?:the )?[A-Za-z]+(?: and [A-Za-z]+)? damage\.', r'\d+% on hit:[^.]*\.', r'Equipped:[^.]*\.',
         r'Grants [^.]*\.', r'Starts battle with [^.]*\.', r'Immune to [^.]*\.', r'(?:Absorbs|Nullifies|Halves|Weak to|Boosts) (?:all elements|(?:Fire|Ice|Lightning|Wind|Earth|Water|Holy|Dark)[^.]*)\.',
         r'(?:Fire|Ice|Lightning|Wind|Earth|Water|Holy|Dark) element\.']


def visible(s): return len(re.sub(r'<[^>]+>', '', s))


EVASION = {}


def main():
    global EVASION
    EVASION = load_evasion()
    os.makedirs(WORK, exist_ok=True)
    item, bonus, weap, armor = merged('ItemData'), merged('ItemEquipBonusData'), merged('ItemWeaponData'), merged('ItemArmorData')
    opts = merged('ItemOptionsData')
    abil = dict(sqlite3.connect(to_sqlite(ABIL, 'ab')).execute('select Key, Name from "Ability-en"'))
    db = to_sqlite(TEXT, 'it'); c = sqlite3.connect(db)
    changed, over = [], []
    for k, name, desc in c.execute('select Key, Name, Description from "Item-en"').fetchall():
        if not desc or k not in item or k > 260 or k == 0: continue
        it = item[k]; flags = it.get('TypeFlags', ''); add = int(it.get('AdditionalDataId', '0') or 0)
        lines = desc.split('\n')
        head, rest = lines[0], lines[1:]
        kept = []
        for line in rest:
            s = line
            for p in STRIP: s = re.sub(p, '', s)
            s = re.sub(r'\s{2,}', ' ', s).strip()
            if s: kept.append(s)
        head2 = head
        for p in STRIP: head2 = re.sub(p, '', head2)
        head2 = re.sub(r'\s{2,}', ' ', head2).rstrip()
        new = []
        if 'Weapon' in flags and add in weap:
            w = weap[add]; o = int(w.get('OptionsAbilityId', '0') or 0); f = int(w.get('Formula', '0') or 0)
            pc = PROC_BY_CATEGORY.get(it.get('ItemCategory'), PROC)
            if o:
                if f == 2: new.append(f'{pc}% on hit: casts {abil.get(o, "?")}.')
                elif o in opts and items_of(opts[o].get('Effects')):
                    ot = opts[o].get('OptionType'); st = items_of(opts[o].get('Effects'))
                    verb = 'removes' if ot == 'Cancel' else ('gives the target' if all(x in BUFFS for x in st) else 'inflicts')
                    what = lst(st) if ot != 'Random' else 'one of ' + lst(st)
                    new.append(f'{pc}% on hit: {verb} {what}.')
            es = elems(w.get('Elements'))
            if es: new.append(lst(es) + ' element.')
        mp = 0
        if ('Armor' in flags or 'Headgear' in flags) and add in armor:
            mp = int(armor[add].get('MPBonus', '0') or 0)
        b = int(it.get('EquipBonusId', '0') or 0)
        new += equip_sentences(bonus.get(b, {}) if b else {}, mp, EVASION.get(k, (0, 0)))
        effect = ' '.join(new)
        # Sentences we keep from the old effect line (e.g. "When attacking, absorbs the target's HP.") go first.
        tail = [l for l in kept if l.startswith('<color') or l.startswith('(')]
        body = [l for l in kept if l not in tail]
        line2 = ' '.join(body + ([effect] if effect else []))
        out = '\n'.join([head2] + ([line2] if line2 else []) + tail)
        if out == desc: continue
        if visible(out) > LIMIT: over.append((k, name, visible(out))); continue
        changed.append((k, name, desc, out))
        if not DRY: c.execute('update "Item-en" set Description=? where Key=?', (out, k))
    c.commit()
    for k, n, a, b in changed:
        print(f'{k} {n}\n   - {a!r}\n   + {b!r}')
    print(f'{len(changed)} changed; too long (unchanged): {over}')
    if DRY: return
    out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
    run('sqlite-to-nxd', '-i', db, '-o', out)
    for dst in (TEXT, LIVE): shutil.copy(os.path.join(out, 'item.en.nxd'), dst)


main()
