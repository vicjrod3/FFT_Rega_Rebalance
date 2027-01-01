"""Bland-list build (Regabond 2026-12-31: blank response = approved; research/bland_items.md, research/bland_build.md).

Run after tools/shields_cloaks.py and tools/gear_families.py (idempotent):
  python -I -X utf8 tools/bland_build.py <FF16Tools.CLI.exe> <scratch dir>

Tables only; the code parts (Speed rules, Francisca, Vesper, Morning Star, Ras Algethi, Gae Bolg, Dragon Whisker,
Silver Bow, Linen Cuirass) are in src/RegabondMod (GearEffects, WeaponHooks, DamageCore).

Bonus rows: an item reuses an existing row only when the row's whole content matches; otherwise it gets a new row in
WotL Restoration's free range (106-254, its WotLItemEquipBonusData header). Shared rows are never edited here.
"""
import glob, os, re, shutil, sqlite3, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
TAB = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
BASE = os.path.join(ROOT, 'original-v2.3', 'FFT.Regabonds.Rebalance-v2', 'FFTIVC', 'tables', 'enhanced')
WOTL = r'C:\Reloaded-II\Mods\WotLCharacters\TableData'
TOOL, WORK = sys.argv[1], sys.argv[2]

def rd(p): return open(p, encoding='utf-8-sig', newline='').read() if os.path.exists(p) else ''
def wr(p, s): open(p, 'w', encoding='utf-8', newline='').write(s)
def set_fields(s, tag, key, fields, comment=None):
    nl = '\r\n' if '\r\n' in s else '\n'
    m = re.search(rf'<{tag}>\s*<Id>{key}</Id>.*?</{tag}>', s, re.S)
    if not m:
        c = f' <!-- {comment} -->' if comment else ''
        body = ''.join(f'{nl}      <{f}>{v}</{f}>' for f, v in fields)
        i = s.rindex('</Entries>')
        return s[:i] + f'  <{tag}>{nl}      <Id>{key}</Id>{c}{body}{nl}    </{tag}>{nl}  ' + s[i:]
    b = m.group(0)
    for f, v in fields:
        if re.search(rf'<{f}>[^<]*</{f}>', b): b = re.sub(rf'<{f}>[^<]*</{f}>', f'<{f}>{v}</{f}>', b)
        else: b = re.sub(rf'(<Id>{key}</Id>[^\r\n]*)', rf'\1{nl}      <{f}>{v}</{f}>', b, count=1)
    if comment: b = re.sub(rf'(<Id>{key}</Id>)( <!--.*?-->)?', rf'\1 <!-- {comment} -->', b, count=1)
    return s[:m.start()] + b + s[m.end():]
def merge(tag, *srcs):
    out = {}
    for s in srcs:
        for b in re.findall(rf'<{tag}>(.*?)</{tag}>', s, re.S):
            f = dict(re.findall(r'<(\w+)>([^<]*)</\1>', b))
            if f.get('Id', '').isdigit(): out.setdefault(int(f['Id']), {}).update(f)
    return out

FIELDS = ['PABonus', 'MABonus', 'SpeedBonus', 'MoveBonus', 'JumpBonus', 'InnateStatus', 'ImmuneStatus', 'StartingStatus',
          'AbsorbElements', 'NullifyElements', 'HalveElements', 'WeakElements', 'StrongElements']
def norm(v): return ', '.join(sorted(x.strip() for x in v.replace('\xa0', ' ').split(','))) if v and v != 'None' else ''
def key(d): return tuple((f, norm(str(d.get(f, ''))) if f.endswith(('Status', 'Elements')) else str(d.get(f, 0) or 0)) for f in FIELDS)
def full(**kw):
    base = dict(PABonus=0, MABonus=0, SpeedBonus=0, MoveBonus=0, JumpBonus=0, InnateStatus='None', ImmuneStatus='None',
                StartingStatus='None', AbsorbElements='None', NullifyElements='None', HalveElements='None',
                WeakElements='None', StrongElements='None')
    base.update(kw); return base

# ---- the plan: item -> wanted bonus content (None = keep), weapon / armour fields, evasion, text --------------------
ROWS = {  # item id: (name, wanted row content)
    32: ('Materia Blade', full(MABonus=1)),                       # B1a (MP +30 needs code: not built yet)
    277: ('Gungnir', full(InnateStatus='Protect')),               # B1j
    49: ("Giant's Axe", full(PABonus=1)),                         # B7 (Speed -1 in code)
    21: ('Iron Sword', full(PABonus=1)),                          # B14 (Speed -1 in code)
    28: ('Diamond Sword', full(HalveElements='Earth')),           # B17
    27: ('Platinum Sword', full(ImmuneStatus='Silence')),         # B18
    45: ('Kiku-ichimonji', full(StrongElements='Wind')),          # B19
    146: ('Iron Helm', full(ImmuneStatus='Sleep')),               # B5b
    148: ('Mythril Helm', full(MABonus=1)),                       # B5d (Mythril plan: MA +1)
    152: ('Platinum Helm', full(HalveElements='Holy')),           # B5e
    # Genji pieces (Regabond 2026-12-31: a themed bonus per piece, no set bonus). Theme: Elmdor, the undying vampire lord
    # (the set is sold after Kill Elmdor, chapter 4). Regabond 2026-12-31: the Gloves grant Dual Wield (code, GearEffects)
    # and their PA +2 / MA +2 is split over the Helm and the Armor (the Shield can't take any: the caps).
    140: ('Genji Shield', full(ImmuneStatus='Vampire')),          # the master can't be bitten (1 point, evasion 38/6 kept)
    155: ('Genji Helm', full(PABonus=1, MABonus=1, ImmuneStatus='Confuse, Berserk')),  # G1 (Regabond 2027-01-01): samurai focus
    183: ('Genji Armor', full(PABonus=1, MABonus=1, StartingStatus='Regen', ImmuneStatus='Doom')),  # undying: Regen at battle start, immune Doom
    216: ('Genji Gloves', full()),                                # no table bonus: Dual Wield comes from code
    292: ('Vanguard Helm', full(InnateStatus='Protect', ImmuneStatus='Stop')),  # B5g
    163: ('Headband', full(PABonus=1, ImmuneStatus='Confuse')),   # B8a
    167: ('Lambent Hat', full(SpeedBonus=1, ImmuneStatus='Blind')),  # B8b
    169: ('Hairband', full(ImmuneStatus='Confuse, Charm, Berserk, Sleep')),  # B3 (mind)
    170: ('Barrette', full(ImmuneStatus='Poison, Blind, Silence, Toad, Stone')),  # B3 (body)
    165: ('Black Cowl', full(ImmuneStatus='Doom, Undead')),       # B28 (Golden Helm keeps Faith: Gold family)
    177: ('Plate Mail', full(HalveElements='Earth')),             # B4d
    185: ('Maximillian', full(InnateStatus='Protect', ImmuneStatus='Stop, Slow')),  # B2
    187: ('Leather Clothing', full(JumpBonus=1)),                 # B29
    195: ('Power Garb', full(PABonus=2)),                         # B8c
    192: ('Wizard Clothing', full(ImmuneStatus='Silence')),       # B8d (keeps its MP +20; drops MA +1)
    201: ('Silken Robe', full(ImmuneStatus='Sleep')),             # B8e (drops MA +1)
    206: ('Luminous Robe', full(HalveElements='Holy, Dark')),     # B30 (drops MA +1)
    218: ('Bracers', full(PABonus=1, ImmuneStatus='Disable')),    # stacking cap: PA +2 -> +1; B31 (2027-01-01): immune Disable
    # research/shop_audit.md (Regabond 2027-01-01: "All")
    159: ('Red Hood', full(HalveElements='Fire')),                # S2: Vampire is a Ch3 threat; Fire is Ch1
    153: ('Circlet', full(MABonus=1, ImmuneStatus='Charm')),      # B32
    161: ("Wizard's Hat", full(MABonus=1, ImmuneStatus='Toad')),  # B33
    202: ("Wizard's Robe", full(MABonus=1, ImmuneStatus='Berserk')),  # B34 (robe budget: 3 points, evasion 1/9 -> 1/6)
    217: ('Magepower Gloves', full(MABonus=1, ImmuneStatus='Silence')),  # B35
    164: ("Celebrant's Miter", full(MABonus=2, ImmuneStatus='Undead')),  # B36
    224: ('Diamond Bracelet', full(HalveElements='Earth')),       # B37 then PS1 (Regabond 2027-01-01, "Ps1, yes"): halves Earth, no Protect
    # Less Protect/Shell (research/enemy_gear_audit.md section 6, Regabond 2027-01-01: PS2, PS3, PS4, PS7, PS8)
    28: ('Diamond Sword', full()),                                # PS8: Earth element instead of halves Earth
    43: ('Kiyomori', full()),                                     # PS3: no Protect (its Draw Out has it)
    151: ('Diamond Helm', full(ImmuneStatus='Confuse')),          # PS2: its vanilla trait
    137: ('Diamond Shield', full(HalveElements='Earth')),         # PS2
    179: ('Diamond Armor', full(StrongElements='Earth')),         # PS8: boosts Earth instead of Protect
    220: ('Protect Ring', full(StartingStatus='Protect', ImmuneStatus='Sleep')),  # PS4: battle start, not always
    136: ('Aegis Shield', full(StartingStatus='Shell')),          # PS4
    180: ('Platinum Armor', full(StartingStatus='Shell')),        # PS4
    221: ('Magick Ring', full(ImmuneStatus='Silence, Berserk')),  # PS7: no Shell
}
# research/shop_audit.md S3-S7, S9 (Regabond 2027-01-01): shop step moves
SHOP = {220: 'Chapter3_SaveRafa', 154: 'Chapter3_SaveRafa', 74: 'Chapter3_SaveRafa', 75: 'Chapter4_Start',
        76: 'Chapter4_Bethla', 94: 'Chapter4_Bethla', 11: 'Chapter2_SaveAgrias', 57: 'Chapter4_Bethla'}
# Prices (Regabond 2027-01-01: "prices and descriptions have been updated?"): the guns newly sold by S4-S6 had the
# unsold placeholder 10 gil; Optimize sorts accessories by price now (OE2), so the Float cloak and the Shell-less Magick
# Ring come down.
PRICE = {74: 9000, 75: 11500, 76: 14000,                          # Glacial Gun (Ch3 Save Rafa), Blaze Gun (Ch4), Blaster (Ch4 Bethla)
         234: 1500,                                               # Featherweave Cloak: Float like Winged Boots (800), 9800 -> 1500
         221: 2600,                                               # Magick Ring: no Shell (PS7), 3800 -> 2600
         235: 3000}                                               # Invisibility Cloak: 10 -> 3000 so Optimize can pick it
WEAP = {  # ItemWeaponData (id < 256) or WotLItemWeaponData (id >= 261): fields
    28: [('Elements', 'Earth')],                                  # PS8 Diamond Sword
    2: [('OptionsAbilityId', 10)],                                # B16 via the Mythril plan: 19% Silence (was Poison)
    21: [('AttackFlags', 'Throwable, TwoHands, Striking')],      # B14 Iron Sword: heavy, no dual wield (else two give PA +6)
    38: [('Elements', 'Fire')],                                   # B19 Ashura
    45: [('Elements', 'Wind')],                                   # B19 Kiku-ichimonji
    50: [('Formula', 1), ('OptionsAbilityId', 13)],               # B7 Slasher: 19% Disable (inflict row 13, below)
    69: [('Formula', 1), ('OptionsAbilityId', 14)],               # B13 Morning Star: Immobilize (flail roll, code)
    82: [('Range', 5)],                                           # B23 Gastrophetes
    89: [('Elements', 'Holy')],                                   # B24 Artemis Bow
    91: [('OptionsAbilityId', 17)],                               # B11 Perseus Bow: 19% Stone
    103: [('OptionsAbilityId', 17)],                              # B20 Obelisk: 19% Stone (was Immobilize)
    114: [('Elements', 'Water'), ('Formula', 2), ('OptionsAbilityId', 127)],  # B25 Whale Whisker: casts Torrent (ability 127)
    121: [('OptionsAbilityId', 18)],                              # B26 Wyrmweave Silk: 19% Slow
    263: [('OptionsAbilityId', 18)],                              # B1g Ras Algethi: Slow (gun proc, code)
    264: [('Elements', 'Fire'), ('Formula', 2), ('OptionsAbilityId', 18)],  # B1h Fomalhaut: Faith/3% casts Firaga
    267: [('Formula', 1), ('Elements', 'Water'), ('OptionsAbilityId', 22)],  # B1e Orochi: Water, 19% Poison
    277: [('Elements', 'Holy')],                                  # B1j Gungnir
}
ARMOR = {3: [('HPBonus', 18)],                                    # B5c Barbut: HP +10% (16 -> 18)
         11: [('HPBonus', 20)], 39: [('HPBonus', 44)]}             # Genji Helm / Armor: Legendary, like the Onion set
# Genji set: Legendary (Regabond 2026-12-31), not sold; won from Elmdor at Limberry Castle Keep (DenReturns.GenjiAward)
LEGENDARY = {140: 'Rare, Shield', 155: 'Rare, Headgear', 183: 'Rare, Armor', 216: 'Rare, Accessory'}
EVASION = {20: (5, 0, 'Longsword'), 100: (5, 0, 'Spear'), 268: (15, 0, 'Moonsilk Blade'),
           175: (5, 0, 'Chainmail'), 176: (0, 8, 'Mythril Armor')}  # B14, B21, B1f, B4b, B4c via the Mythril plan
RENAME = {106: 'Pike'}                                            # B27: the second Javelin

# ---- 1. bonus rows ---------------------------------------------------------------------------------------------------
pb, pw = os.path.join(TAB, 'ItemEquipBonusData.xml'), os.path.join(TAB, 'WotLItemEquipBonusData.xml')
sb, sw = rd(pb), rd(pw)
bon = merge('ItemEquipBonus', rd(os.path.join(BASE, 'ItemEquipBonusData.xml')), sb)
wbon = merge('ItemEquipBonus', rd(os.path.join(WOTL, 'WotLItemEquipBonusData.xml')), sw)
allrows = {**bon, **wbon}
mine = set(int(i) for i in re.findall(r'<Id>(\d+)</Id> <!-- bland_build', sw))
assign = {}
for item, (name, want) in ROWS.items():
    k = key(want)
    if k == key(full()): assign[item] = 0; continue
    hit = next((r for r in sorted(allrows) if r and key(allrows[r]) == k), None)
    if hit is None:
        hit = next(r for r in range(106, 255) if r not in allrows or (r in mine and r not in assign.values()))
        sw = set_fields(sw, 'ItemEquipBonus', hit, list(want.items()), f'bland_build: {name}')
        allrows[hit] = {f: str(v) for f, v in want.items()}
    elif hit in mine:
        sw = set_fields(sw, 'ItemEquipBonus', hit, [], f'bland_build: ' + ', '.join(
            n for i, (n, w) in ROWS.items() if assign.get(i) == hit or i == item))
    assign[item] = hit
wr(pb, sb); wr(pw, sw)

# ---- 2. item -> row (ItemData copies; WotL items through WotLItemData) ---------------------------------------------
for p in glob.glob(os.path.join(MOD, '**', 'ItemData.xml'), recursive=True):
    if os.path.basename(p) != 'ItemData.xml': continue
    s = rd(p)
    for item, row in assign.items():
        if item < 256: s = set_fields(s, 'Item', item, [('EquipBonusId', row)], None if re.search(rf'<Item>\s*<Id>{item}</Id> <!--', s) else ROWS[item][0])
    for item, flags in LEGENDARY.items():
        s = set_fields(s, 'Item', item, [('TypeFlags', flags), ('ShopAvailability', 'Unknown20')])
    for item, step in SHOP.items():
        s = set_fields(s, 'Item', item, [('ShopAvailability', step)])
    for item, price in PRICE.items():
        s = set_fields(s, 'Item', item, [('Price', price)])
    wr(p, s)
pi = os.path.join(TAB, 'WotLItemData.xml')
s = rd(pi) or ('<?xml version="1.0" encoding="utf-8"?>\n<!-- Regabond: WotL Restoration item overrides (only the edited elements). -->\n'
               '<ItemTable>\n  <Version>1</Version>\n  <Entries>\n  </Entries>\n</ItemTable>\n')
for item, row in assign.items():
    if item >= 256: s = set_fields(s, 'Item', item, [('EquipBonusId', row)], ROWS[item][0])
wr(pi, s)

# ---- 2b. row comments list every item that points at the row ------------------------------------------------------
names, users = {}, {}
for src in (rd(os.path.join(BASE, 'ItemData.xml')), rd(os.path.join(WOTL, 'WotLItemData.xml')), rd(os.path.join(TAB, 'ItemData.xml'))):
    for i, n in re.findall(r'<Id>(\d+)</Id>\s*<!--\s*([^/(>]+?)\s*(?:/|\(|-->)', src): names.setdefault(int(i), n.strip())
for i, (n, _) in ROWS.items(): names.setdefault(i, n)
items = merge('Item', rd(os.path.join(BASE, 'ItemData.xml')), rd(os.path.join(WOTL, 'WotLItemData.xml')),
              rd(os.path.join(TAB, 'ItemData.xml')), rd(pi))
for i, it in items.items():
    e = int(it.get('EquipBonusId', 0) or 0)
    if e: users.setdefault(e, []).append(names.get(i, f'item {i}'))
sb, sw = rd(pb), rd(pw)
for row in sorted(set(assign.values())):
    c = ', '.join(users.get(row, []))
    if row < 85:
        old = re.search(rf'<Id>{row}</Id>\s*<!--(.*?)-->', sb)
        sb = set_fields(sb, 'ItemEquipBonus', row, [] if old or row in bon and re.search(rf'<Id>{row}</Id>', sb) else list(full(**{k: v for k, v in allrows[row].items() if k in FIELDS}).items()), c)
    else:
        sw = set_fields(sw, 'ItemEquipBonus', row, [], ('bland_build: ' if row in mine or row >= 106 else '') + c)
wr(pb, sb); wr(pw, sw)

# ---- 3. weapons, armour, the Disable inflict row -------------------------------------------------------------------
for fn, pick in (('ItemWeaponData.xml', lambda k: k < 256), ('WotLItemWeaponData.xml', lambda k: k >= 256)):
    p = os.path.join(TAB, fn); s = rd(p)
    for k, f in WEAP.items():
        if pick(k): s = set_fields(s, 'ItemWeapon', k, f)
    wr(p, s)
# The mod rebuilds its option tables from Options/Base at every start (OptionFiles.PatchTable), so the Base copy
# must carry the same weapon edits; gear_families and the grips edits wrote only the live copy (fixed 2026-12-31).
shutil.copyfile(os.path.join(TAB, 'ItemWeaponData.xml'), os.path.join(MOD, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced', 'ItemWeaponData.xml'))
p = os.path.join(TAB, 'ItemArmorData.xml'); s = rd(p)
for k, f in ARMOR.items(): s = set_fields(s, 'ItemArmor', k, f)
wr(p, s)
p = os.path.join(TAB, 'ItemOptionsData.xml'); s = rd(p)
s = set_fields(s, 'ItemOptions', 13, [('OptionType', 'AllOrNothing'), ('Effects', 'Disable')],
               "Slasher's Disable (bland_build 2026-12-31; row 13 was filled but unused, research/free_slots.md)")
wr(p, s)

# ---- 4. ItemEvasion.txt ----------------------------------------------------------------------------------------------
p = os.path.join(MOD, 'ItemEvasion.txt'); s = rd(p); nl = '\r\n' if '\r\n' in s else '\n'
for k, (ph, mg, n) in EVASION.items():
    line = f'{k} {ph} {mg}  # {n}'
    if re.search(rf'(?m)^{k} \d+ \d+ .*$', s): s = re.sub(rf'(?m)^{k} \d+ \d+ .*$', line, s)
    else: s = s.rstrip('\r\n') + nl + line + nl
wr(p, s)

# ---- 5. text -----------------------------------------------------------------------------------------------------------
def tag(k, v): return f'<color=151>{k}:</color> {v}'
def put(L, k, v):
    t = tag(k, v)
    for i, l in enumerate(L):
        if l.startswith(f'<color=151>{k}:</color>'): L[i] = t; return L
    at = [i for i, l in enumerate(L) if l.startswith(('<color=151>Scaling:', '<color=151>Range:', '<color=151>Tier:'))]
    L.insert(at[0] if at else len(L), t); return L
def drop(L, k): return [l for l in L if not l.startswith(f'<color=151>{k}:</color>')]
def eq(L, add=(), remove=()):
    i = next((j for j, l in enumerate(L) if l.startswith('<color=151>Equipped:</color>')), None)
    parts = [x.strip() for x in L[i].split('</color>', 1)[1].split(',')] if i is not None else []
    parts = [x for x in parts if x not in remove and not any(x.split(' ')[0] == a.split(' ')[0] and x.split(' ')[0] in ('PA', 'MA', 'Speed', 'Jump') for a in add)]
    parts = [a for a in add] + [x for x in parts if x not in add]   # added traits first, in the given order
    if i is None:
        if parts: L.insert(1, tag('Equipped', ', '.join(parts)))
    elif parts: L[i] = tag('Equipped', ', '.join(parts))
    else: del L[i]
    return L
EV = lambda ph, mg: [x for x in ((f'Evasion +{ph}%' if ph else ''), (f'Magic evasion +{mg}%' if mg else '')) if x]
TEXT = {
    265: lambda L: put(L, 'On hit', 'strikes the front tile and both side tiles at full damage (allies too); no cleave when thrown'),
    267: lambda L: put(put(L, 'Element', 'Water'), 'On hit', '19% Poison'),
    268: lambda L: eq(L, EV(15, 0)),
    263: lambda L: put(L, 'On hit', '19% Slow'),
    264: lambda L: put(put(L, 'Element', 'Fire'), 'On hit', 'Faith/3% casts Firaga'),
    276: lambda L: eq(L, ['Jump damage +50%']),
    277: lambda L: put(put(L, 'Element', 'Holy'), 'Grants', 'Protect'),
    91: lambda L: put(L, 'On hit', '19% Stone'),
    273: lambda L: put(L, 'On hit', '80% knockback'),
    49: lambda L: eq(L, ['PA +1', 'Speed -1']),
    50: lambda L: put(L, 'On hit', 'strikes the front tile, and both side tiles for half (allies too); 19% Disable'),
    69: lambda L: put(L, 'On hit', '40% knockback; 50% Immobilize'),
    20: lambda L: eq(L, EV(5, 0)),
    21: lambda L: eq(L, ['PA +1', 'Speed -1']),
    11: lambda L: eq(L, ['Speed +1']),
    2: lambda L: put(L, 'On hit', '19% Silence'),
    28: lambda L: put(L, 'Halves', 'Earth'),
    27: lambda L: put(L, 'Immune', 'Silence'),
    38: lambda L: put(L, 'Element', 'Fire'),
    45: lambda L: put(put(L, 'Element', 'Wind'), 'Boosts', 'Wind'),
    103: lambda L: put(L, 'On hit', '19% Stone'),
    100: lambda L: eq(L, EV(5, 0)),
    105: lambda L: put(L, 'On hit', 'double damage to dragons and hydras'),
    82: lambda L: put(L, 'Range', '5'),
    84: lambda L: put(L, 'On hit', 'double damage to the undead'),
    89: lambda L: put(L, 'Element', 'Holy'),
    114: lambda L: put(put(L, 'Element', 'Water'), 'On hit', '19% casts Torrent'),
    121: lambda L: put(L, 'On hit', '19% Slow'),
    146: lambda L: put(L, 'Immune', 'Sleep'),
    148: lambda L: eq(L, ['MA +1']),
    152: lambda L: put(L, 'Halves', 'Holy'),
    140: lambda L: put(drop(L, 'Halves'), 'Immune', 'Vampire'),
    155: lambda L: put(eq(L, ['PA +1', 'MA +1']), 'Immune', 'Confuse, Berserk'),   # G1
    216: lambda L: eq(L, ['Dual Wield'], remove=('PA +1', 'MA +1')),
    183: lambda L: put(put(eq(L, ['PA +1', 'MA +1']), 'Grants', 'Regen (battle start)'), 'Immune', 'Doom'),
    32: lambda L: eq(L, ['MA +1', 'MP +30']),
    274: lambda L: put(L, 'On hit', 'the arrow pierces: a unit on the tile behind the target takes half (allies too)'),
    292: lambda L: put(put(L, 'Grants', 'Protect'), 'Immune', 'Stop'),
    163: lambda L: put(eq(L, ['PA +1']), 'Immune', 'Confuse'),
    167: lambda L: put(eq(L, ['Speed +1']), 'Immune', 'Blind'),
    169: lambda L: put(L, 'Immune', 'Confuse, Charm, Berserk, Sleep'),
    170: lambda L: put(L, 'Immune', 'Poison, Blind, Silence, Toad, Stone'),
    165: lambda L: put(L, 'Immune', 'Doom, Undead'),
    173: lambda L: eq(L, remove=('Move -1',)),
    175: lambda L: eq(L, EV(5, 0)),
    176: lambda L: eq(L, EV(0, 8)),
    177: lambda L: put(L, 'Halves', 'Earth'),
    185: lambda L: put(put(L, 'Grants', 'Protect'), 'Immune', 'Stop, Slow'),
    187: lambda L: eq(L, ['Jump +1']),
    195: lambda L: eq(L, ['PA +2']),
    192: lambda L: put(eq(L, remove=('MA +1',)), 'Immune', 'Silence'),
    201: lambda L: put(eq(L, remove=('MA +1',)), 'Immune', 'Sleep'),
    206: lambda L: put(eq(L, remove=('MA +1',)), 'Halves', 'Holy, Dark'),
    218: lambda L: put(eq(L, ['PA +1']), 'Immune', 'Disable'),
    159: lambda L: put(drop(L, 'Immune'), 'Halves', 'Fire'),
    153: lambda L: put(eq(L, ['MA +1'], remove=('PA +1',)), 'Immune', 'Charm'),
    161: lambda L: put(eq(L, ['MA +1']), 'Immune', 'Toad'),
    202: lambda L: put(eq(L, ['MA +1', 'Evasion +1%', 'Magic evasion +6%'], remove=('Magic evasion +9%',)), 'Immune', 'Berserk'),
    217: lambda L: put(eq(L, ['MA +1']), 'Immune', 'Silence'),
    164: lambda L: put(eq(L, ['MA +2']), 'Immune', 'Undead'),
    224: lambda L: put(drop(eq(L, remove=('PA +1', 'MA +1')), 'Grants'), 'Halves', 'Earth'),
    181: lambda L: put(L, 'Grants', "can't be knocked back"),
    28: lambda L: put(drop(L, 'Halves'), 'Element', 'Earth'),
    43: lambda L: drop(L, 'Grants'),
    151: lambda L: put(drop(L, 'Grants'), 'Immune', 'Confuse'),
    137: lambda L: put(drop(L, 'Grants'), 'Halves', 'Earth'),
    179: lambda L: put(drop(L, 'Grants'), 'Boosts', 'Earth'),
    220: lambda L: put(L, 'Grants', 'Protect (battle start)'),
    136: lambda L: put(L, 'Grants', 'Shell (battle start)'),
    180: lambda L: put(L, 'Grants', 'Shell (battle start)'),
    221: lambda L: drop(L, 'Grants'),
}
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
n = 0
for path in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    shutil.copy(path, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    ch = 0
    for k, fn in TEXT.items():
        r = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not r or not r[0]: continue
        nd = '\n'.join(fn(r[0].split('\n')))
        if nd != r[0]: c.execute(f'update {t} set Description=? where Key=?', (nd, k)); ch += 1
    for k, nm in RENAME.items():
        r = c.execute(f'select Name from {t} where Key=?', (k,)).fetchone()
        if r and r[0] != nm: c.execute(f'update {t} set Name=? where Key=?', (nm, k)); ch += 1
    for k in LEGENDARY:   # Legendary: the star in the name and the tier line, like the other Legendary items
        r = c.execute(f'select Name, Description from {t} where Key=?', (k,)).fetchone()
        if not r: continue
        nm = r[0] if r[0].startswith('★ ') else '★ ' + r[0]
        L = r[1].split('\n'); L = drop(L, 'Tier') + [tag('Tier', 'Legendary')]
        nd = '\n'.join(L)
        if (nm, nd) != (r[0], r[1]): c.execute(f'update {t} set Name=?, Description=? where Key=?', (nm, nd, k)); ch += 1
    c.commit(); c.close()
    if ch:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, 'item.en.nxd'), path); n += 1
print('rows:', ', '.join(f'{ROWS[i][0]} {r}' for i, r in assign.items()))
print('item.en.nxd copies changed:', n)
