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
PROC_BY_ITEM = {74: 'Faith/3', 75: 'Faith/3', 76: 'Faith/3', 64: 25}  # 64 Golden Staff: Holy at 25% (2.15.0)  # magic guns (WeaponHooks.MagicGunFaithDivisor)
PROC_BY_CATEGORY = {'Flail': 50}  # Regabond's battle-code hook (WeaponHooks.AxeFlailProc)
CATEGORY_HIT = {'Axe': 'strikes the front and both side tiles; allies are spared'}  # AxeCleave (2.19.0)
SPELL_TEXT = {56: 'Firaga, Thundaga or Blizzaga'}  # Wizard's Rod picks one per cast (WeaponHooks, 2.17.0)
ALWAYS_CAST = {'Rod', 'Staff'}  # spell casts (formula 2) on every hit (WeaponHooks.RodStaffCast, 2.14.0)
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


# One vocabulary for every mechanics line (Regabond, 2026-12-21): lore first, then "<color=151>Label:</color> value" lines,
# like the potions' "HP: 30". gen_formula_text.py adds Scaling/Range/Hit with the same tag.
LABELS = ('On hit', 'Element', 'Equipped', 'Grants', 'Immune', 'Absorbs', 'Nullifies', 'Halves', 'Weak', 'Boosts', 'Cures')
COLOR = '<color=151>{}:</color> '
OURS = re.compile(r'^<color=151>(?:%s):</color>' % '|'.join(LABELS))


PACK_WIDTH = 0  # one labeled bit per line (Regabond, 2026-12-21: side-by-side bits wrapped mid-label in game)


def pack(labeled):
    """Puts short labeled bits side by side ("Element: Fire  Boosts: Fire") so a description stays 3-4 lines."""
    out = []
    for b in labeled:
        vis = lambda t: len(re.sub(r'<[^>]+>', '', t))
        if out and vis(out[-1]) + 2 + vis(b) <= PACK_WIDTH: out[-1] += '  ' + b
        else: out.append(b)
    return out


def lab(name, value):
    return COLOR.format(name) + value


def csv(xs):
    return ', '.join(xs)


def equip_sentences(bonus, mp, ev=(0, 0)):
    out = []
    stats = [f'{lb} +{bonus.get(f)}' for f, lb in (('PABonus', 'PA'), ('MABonus', 'MA'), ('SpeedBonus', 'Speed'),
                                                     ('MoveBonus', 'Move'), ('JumpBonus', 'Jump'))
             if bonus.get(f) not in (None, '', '0')]
    if mp: stats.append(f'MP +{mp}')
    if ev[0]: stats.append(f'Evasion +{ev[0]}%')
    if ev[1]: stats.append(f'Magic evasion +{ev[1]}%')
    if bonus.get('BoostJP') == 'true': stats.append('more JP')
    if stats: out.append(lab('Equipped', csv(stats)))
    grant = items_of(bonus.get('InnateStatus'))
    start = [s for s in items_of(bonus.get('StartingStatus')) if s not in grant]
    g = grant + [f'{s} (battle start)' for s in start]
    if g: out.append(lab('Grants', csv(g)))
    imm = items_of(bonus.get('ImmuneStatus'))
    if imm: out.append(lab('Immune', csv(imm) if len(imm) <= 5 else 'most status ailments'))
    for f, word in (('AbsorbElements', 'Absorbs'), ('NullifyElements', 'Nullifies'), ('HalveElements', 'Halves'),
                    ('WeakElements', 'Weak'), ('StrongElements', 'Boosts')):
        es = elems(bonus.get(f))
        if es: out.append(lab(word, 'all elements' if len(es) >= 7 else csv(es)))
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
        old_cures = [x for l in desc.split('\n') for x in l.split('  ') if x.startswith('<color=151>Cures:</color>')]
        lines = [l for l in desc.split('\n') if not OURS.match(l)]
        head, rest = lines[0], lines[1:]
        kept = []
        for line in rest:
            s = line
            if not s.startswith('<color'):
                for p in STRIP: s = re.sub(p, '', s)
            s = re.sub(r'\s{2,}', ' ', s).strip()
            if s: kept.append(s)
        head2 = head
        for p in STRIP: head2 = re.sub(p, '', head2)
        head2 = re.sub(r'\s{2,}', ' ', head2).rstrip()
        new = []
        cures = re.search(r'(?:Cures|Removes) (?:the )?([A-Z][^.]*?)(?: status)?\.', head2 + ' ' + ' '.join(kept))
        if cures and k >= 240:
            head2 = re.sub(r'\s*(?:Cures|Removes) [^.]*\.', '', head2).strip()
            kept = [re.sub(r'\s*(?:Cures|Removes) [^.]*\.', '', l).strip() for l in kept]; kept = [l for l in kept if l]
            what = re.sub(r',? and ', ', ', cures.group(1)).replace('Blindness', 'Blind').replace('Confusion', 'Confuse')
            new.append(lab('Cures', 'Poison, Blind, Silence, Toad, Stone, Sleep, Confuse, Oil' if 'various' in what else what))
        if not cures and old_cures: new += old_cures  # this text was made by an earlier run
        if 'Weapon' in flags and add in weap:
            w = weap[add]; o = int(w.get('OptionsAbilityId', '0') or 0); f = int(w.get('Formula', '0') or 0)
            pc = PROC_BY_ITEM.get(k, PROC_BY_CATEGORY.get(it.get('ItemCategory'), PROC))
            if o:
                if f == 2 and it.get('ItemCategory') in ALWAYS_CAST and k not in PROC_BY_ITEM: new.append(lab('On hit', f'always casts {SPELL_TEXT.get(k) or abil.get(o, "?")}'))
                elif f == 2: new.append(lab('On hit', f'{pc}% casts {abil.get(o, "?")}'))
                elif o in opts and items_of(opts[o].get('Effects')):
                    ot = opts[o].get('OptionType'); st = items_of(opts[o].get('Effects'))
                    what = csv(st) if ot != 'Random' else 'one of ' + csv(st)
                    what = ('removes ' + what) if ot == 'Cancel' else (('gives ' + what) if all(x in BUFFS for x in st) else what)
                    new.append(lab('On hit', f'{pc}% {what}'))
            if it.get('ItemCategory') in CATEGORY_HIT: new.append(lab('On hit', CATEGORY_HIT[it.get('ItemCategory')]))
            es = elems(w.get('Elements'))
            if es: new.append(lab('Element', csv(es)))
        mp = 0  # armor and headgear MP shows in the item panel's own HP/MP boxes (Regabond, 2026-12-21)
        b = int(it.get('EquipBonusId', '0') or 0)
        new += equip_sentences(bonus.get(b, {}) if b else {}, mp, EVASION.get(k, (0, 0)))
        # Lore stays on top; leftover mechanics sentences from the old text stay next to it, then our labeled lines,
        # then the other colored lines (HP:, Scaling:, Range:).
        tail = [l for l in kept if l.startswith('<color') or l.startswith('(')]
        body = [l for l in kept if l not in tail]
        lore = ' '.join([head2] + body).strip()
        mech = pack(new + [x for t in tail for x in t.split('  ')]) if tail and all(t.startswith('<color') for t in tail) else pack(new) + tail
        out = '\n'.join(([lore] if lore else []) + mech)
        while visible(out) > LIMIT and lore:  # drop trailing lore sentences until it fits
            cut = lore.rfind('. ', 0, len(lore) - 1)
            lore = lore[:cut + 1] if cut > 0 else ''
            out = '\n'.join(([lore] if lore else []) + mech)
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
