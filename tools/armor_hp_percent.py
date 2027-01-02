"""Armor HP as a percent (option B, Regabond 2027-01-02). Idempotent.
Sets every armor piece's HP byte (ItemArmorData / WotLItemArmorData HPBonus) to its percent of the wearer's pre-gear HP
(ArmorHp.cs applies it), and puts "Max HP +N%" first on the item's Equipped line in every item.en.nxd copy.
Percent = band x legendary x perk factor, rounded:
  bands: Helmet 56, Hat 40, Hair adornment 40, Armor 130, Clothing 110, Robe 82 (heavy set 186% = gear 65% of max HP,
         clothing + hat 150% = 60%, robe + hat 122% = 55%)
  legendary x1.2; perk factor = max(0.6, 1 - 0.08 x perk score) (PERKS below; scoring in research/gear_rules.md)
MP (same day): each piece's MPBonus is a percent of pre-gear MP: robe 100, clothing 10, others 0, legendary x1.2;
  MP-themed pieces in MPTHEME. Text: "Max HP +N%, Max MP +M%".
Usage: python -I -X utf8 tools/armor_hp_percent.py <FF16Tools.CLI.exe> <work dir>   (no args: tables only, prints the list)"""
import glob, os, re, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
T = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
BAND = {'Helmet': 56, 'Hat': 40, 'Hair': 40, 'Armor': 150, 'Clothing': 110, 'Robe': 82}
# P14 (Regabond 2027-01-02): body armor 130 -> 150 to pay for its -1 Move (GearEffects/ArmorHp); no HP progression by
# tier, but each category's Chapter 1 starter is worse: x0.8 and no perks (STARTER).
STARTER = {144: 'Leather Helm', 157: 'Leather Cap', 172: 'Leather Armor', 186: 'Clothing', 200: 'Hempen Robe'}
STARTER_FACTOR = 0.8
# item id: (category, perk score, legendary)
PERKS = {
    144: ('Helmet', 0, 0), 145: ('Helmet', 0, 0), 146: ('Helmet', .5, 0), 147: ('Helmet', .5, 0), 148: ('Helmet', 1, 0),
    149: ('Helmet', 1, 0), 150: ('Helmet', .5, 0), 151: ('Helmet', .5, 0), 152: ('Helmet', .5, 0), 153: ('Helmet', 1.5, 0),
    154: ('Helmet', .5, 0), 155: ('Helmet', 3, 1), 156: ('Helmet', 1, 1),
    157: ('Hat', 0, 0), 158: ('Hat', .5, 0), 159: ('Hat', .5, 0), 160: ('Hat', 1, 0), 161: ('Hat', 1.5, 0), 162: ('Hat', 2, 0),
    163: ('Hat', 1.5, 0), 164: ('Hat', 2.5, 0), 165: ('Hat', 1, 0), 166: ('Hat', .5, 0), 167: ('Hat', 2.5, 0), 168: ('Hat', 3.5, 0),
    169: ('Hair', 2, 0), 170: ('Hair', 2.5, 0), 171: ('Hair', 5, 0),
    172: ('Armor', 0, 0), 173: ('Armor', 1, 0), 174: ('Armor', 0, 0), 175: ('Armor', .5, 0), 176: ('Armor', .5, 0),
    177: ('Armor', .5, 0), 178: ('Armor', 1, 0), 179: ('Armor', .5, 0), 180: ('Armor', 1, 0), 181: ('Armor', 1, 0),
    182: ('Armor', 1, 0), 183: ('Armor', 3.5, 1), 184: ('Armor', 1.5, 0), 185: ('Armor', 2.5, 1),
    186: ('Clothing', 0, 0), 187: ('Clothing', .5, 0), 188: ('Clothing', .5, 0), 189: ('Clothing', .5, 0), 190: ('Clothing', 1, 0),
    191: ('Clothing', .5, 0), 192: ('Clothing', .5, 0), 193: ('Clothing', .5, 0), 194: ('Clothing', 1, 0), 195: ('Clothing', 2, 0),
    196: ('Clothing', 1.5, 0), 197: ('Clothing', 1, 0), 198: ('Clothing', .5, 0), 199: ('Clothing', 1, 0),
    200: ('Robe', 0, 0), 201: ('Robe', .5, 0), 202: ('Robe', 1.5, 0), 203: ('Robe', 1, 0), 204: ('Robe', 2.5, 0),
    205: ('Robe', 2.5, 0), 206: ('Robe', 1, 0), 207: ('Robe', 4, 1),
    292: ('Helmet', 2, 1), 293: ('Helmet', 0, 1), 294: ('Hat', 3.5, 1), 295: ('Hat', 2.5, 1),
    300: ('Armor', 3, 1), 301: ('Armor', 6, 1), 302: ('Clothing', 6, 1), 303: ('Clothing', 1.5, 1), 304: ('Clothing', 3, 1),
    305: ('Robe', 4, 1),
}
# MP as a percent of pre-gear MP (Regabond 2027-01-02, "MP needs the same treatment"): bands reversed from HP.
MPBAND = {'Helmet': 0, 'Hat': 0, 'Hair': 0, 'Armor': 0, 'Clothing': 10, 'Robe': 100}
# MP-themed pieces: today's flat MP / 40 (a caster's pre-gear MP around Lv20), rounded to 5
MPTHEME = {148: 25, 156: 50, 167: 25, 176: 25, 183: 50, 185: 75, 190: 25, 192: 50, 196: 25, 199: 75,
           292: 50, 294: 50, 295: 150, 304: 100}
def mpct(i):
    if i in MPTHEME: return MPTHEME[i]
    c, s, leg = PERKS[i]
    return round(MPBAND[c] * (1.2 if leg else 1))

def pct(i):
    c, s, leg = PERKS[i]
    return round(BAND[c] * (1.2 if leg else 1) * max(0.6, 1 - 0.08 * s) * (STARTER_FACTOR if i in STARTER else 1))

def set_table(path, key_of, tag='ItemArmor'):
    t = open(path, encoding='utf-8').read(); n = 0
    want = {key_of(i): (pct(i), mpct(i)) for i in PERKS if key_of(i) is not None}
    def entry(m):
        nonlocal n
        b = m.group(0); k = int(re.search(r'<Id>(\d+)</Id>', b).group(1))
        if k not in want: return b
        v, mv = want.pop(k)
        nb = re.sub(r'\s*<MPBonus>\d+</MPBonus>(?: <!--[^>]*-->)?', '', b)
        nb, c = re.subn(r'<HPBonus>\d+</HPBonus>(?: <!-- B:[^>]*-->)?', f'<HPBonus>{v}</HPBonus> <!-- B: percent of pre-gear HP -->', nb)
        if not c: nb = nb.replace('\n    </' + tag + '>', f'\n      <HPBonus>{v}</HPBonus> <!-- B: percent of pre-gear HP -->\n    </{tag}>')
        nb = nb.replace('\n    </' + tag + '>', f'\n      <MPBonus>{mv}</MPBonus> <!-- percent of pre-gear MP -->\n    </{tag}>')
        n += nb != b; return nb
    t = re.sub(r'<' + tag + r'>.*?</' + tag + '>', entry, t, flags=re.S)
    if want:  # rows the file didn't have yet
        add = ''.join(f'    <{tag}>\n      <Id>{k}</Id>\n      <HPBonus>{v}</HPBonus> <!-- B: percent of pre-gear HP -->\n      <MPBonus>{mv}</MPBonus> <!-- percent of pre-gear MP -->\n    </{tag}>\n' for k, (v, mv) in sorted(want.items()))
        t = t.replace('  </Entries>', add + '  </Entries>', 1); n += len(want)
    open(path, 'w', encoding='utf-8', newline='').write(t)
    return n

n1 = set_table(os.path.join(T, 'ItemArmorData.xml'), lambda i: i - 144 if 144 <= i < 208 else None)
n2 = set_table(os.path.join(T, 'WotLItemArmorData.xml'), lambda i: i if i >= 292 else None)
print(f'tables: {n1} + {n2} row(s) changed')
if len(sys.argv) < 3:
    for i in PERKS: print(i, PERKS[i][0], pct(i), mpct(i))
    sys.exit(0)

TOOL, WORK = sys.argv[1:3]
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
EQ = '<color=151>Equipped:</color> '
def text(desc, v, mv=0):
    lines = desc.split('\n'); tag = f'Max HP +{v}%' + (f', Max MP +{mv}%' if mv else '')
    lines = [re.sub(r'Max MP \+\d+%(, )?', '', re.sub(r'Max HP \+\d+%(, )?', '', l)) if l.startswith(EQ) else l for l in lines]
    lines = [l for l in lines if l != EQ.rstrip() and l != EQ]
    for k, l in enumerate(lines):
        if l.startswith(EQ):
            rest = l[len(EQ):]; lines[k] = EQ + tag + (', ' + rest if rest else ''); break
    else: lines.insert(1, EQ + tag)
    return '\n'.join(lines)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k in PERKS:
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        new = text(row[0], pct(k), mpct(k))
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
