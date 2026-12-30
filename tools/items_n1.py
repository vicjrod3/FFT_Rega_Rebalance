"""N1 item plan (Regabond 2026-12-30; research/new_items.md). Text and table data for the five changed slots and the two
merged cures (the effects themselves are in src/RegabondMod/BattleItems.cs):
  X-Potion 242 -> Lion's Heart (Brave +6, 800)      Elixir 245 -> Saint's Candle (Faith +6, 800)
  Maiden's Kiss 249 -> Hare's Foot (Brave -6, 300)   Eye Drops 247 -> Ash of Doubt (Faith -6, 300)
  Echo Herbs 248 -> Oil Flask (Oil, area 1, 150)     Antidote 246 + Blind (30), Gold Needle 250 + Silence (80)
- item.en.nxd (every copy): names, singular, plural, descriptions.
- ability.en.nxd (every copy): the paired Item abilities 370, 373-378 (name, description, JP).
- jobcommand.en.nxd (every copy): the Items command text.
- poachitem.en.nxd: copied from the unpacked game data, the same swaps as Move-Find (X-Potion -> Hi-Potion,
  Elixir -> Phoenix Down, Maiden's Kiss -> Remedy, Eye Drops -> Antidote, Echo Herbs -> Gold Needle).
- ItemData.xml / AbilityData.xml (both copies): prices, shop chapter, JP.
- ItemNames.txt (log names).
Idempotent. Usage: python -I -X utf8 tools/items_n1.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
GAME_POACH = r'E:\Dev\FFT\Tools\The-Ivalice-Chronicles-Mod-Studio-0.13.1\local_data\UnpackedGame\nxd\poachitem.en.nxd'

def tag(k, v): return f'\n<color=151>{k}:</color> {v}'
ITEMS = {  # id: (Name, singular, plural, description)
    242: ("Lion's Heart", "lion's heart", "lion's hearts",
          "Battle item. Steels the target's nerve for the rest of the battle. Works once per unit each battle; a hare's foot undoes it."
          + tag('Grants', 'Brave +6 (this battle)')),
    245: ("Saint's Candle", "saint's candle", "saint's candles",
          "Battle item. Kindles the target's faith for the rest of the battle. Works once per unit each battle; ash of doubt undoes it."
          + tag('Grants', 'Faith +6 (this battle)')),
    249: ("Hare's Foot", "hare's foot", "hare's feet",
          "Battle item. Shakes the target's nerve for the rest of the battle. Works once per unit each battle; a lion's heart undoes it."
          + tag('Inflicts', 'Brave -6 (this battle)')),
    247: ("Ash of Doubt", "pinch of ash of doubt", "pinches of ash of doubt",
          "Battle item. Clouds the target's faith for the rest of the battle. Works once per unit each battle; a saint's candle undoes it."
          + tag('Inflicts', 'Faith -6 (this battle)')),
    248: ("Oil Flask", "oil flask", "oil flasks",
          "Battle item. Splashes oil over the target and the units next to it, but not the user. Oiled units are weak to Fire."
          + tag('Inflicts', 'Oil (area 1)')),
    246: ("Antidote", "antidote", "antidotes", "Healing item." + tag('Cures', 'Poison, Blind')),
    250: ("Gold Needle", "gold needle", "gold needles", "Healing item." + tag('Cures', 'Stone, Silence')),
}
ABILITIES = {  # id: (Name, description, JP)
    370: ("Lion's Heart", "Uses a lion's heart. The Brave lasts the battle; once per unit." + tag('Grants', 'Brave +6 (this battle)'), 200),
    373: ("Saint's Candle", "Uses a saint's candle. The Faith lasts the battle; once per unit." + tag('Grants', 'Faith +6 (this battle)'), 200),
    377: ("Hare's Foot", "Uses a hare's foot. The loss lasts the battle; once per unit." + tag('Inflicts', 'Brave -6 (this battle)'), 150),
    375: ("Ash of Doubt", "Uses ash of doubt. The loss lasts the battle; once per unit." + tag('Inflicts', 'Faith -6 (this battle)'), 150),
    376: ("Oil Flask", "Throws an oil flask over the target and the units next to it, but not the user." + tag('Inflicts', 'Oil (area 1)'), 100),
    374: ("Antidote", "Uses an antidote." + tag('Cures', 'Poison, Blindness'), 30),
    378: ("Gold Needle", "Uses a gold needle." + tag('Cures', 'Stone, Silence'), 100),
}
ITEMS_CMD = ('Chemist job command. Uses items in battle: healing, cures, Brave and Faith items and the Oil Flask. '
             'Chemists can use items on units up to 4 tiles away.')
PRICES = {242: 800, 245: 800, 249: 300, 247: 300, 248: 150, 246: 30, 250: 80}
SHOP = {242: 'Chapter2_Start', 245: 'Chapter2_Start', 249: 'Chapter2_Start', 247: 'Chapter2_Start', 248: 'Chapter1_Start'}
SWAP = {242: 241, 245: 253, 249: 252, 247: 246, 248: 250}

def plain(s):
    """The plain-text option set (Options/Text) has no colour tags: 'Text.\n<color=151>Key:</color> v' -> 'Text. Key: v.'"""
    m = re.match(r'(.*)\n<color=151>(.*?):</color> (.*)$', s, re.S)
    return f'{m.group(1)} {m.group(2)}: {m.group(3)}.' if m else s

def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def nxd(path, fn, dest=None):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(path, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = fn(c, t, os.sep + 'Text' + os.sep in (dest or path)); c.commit(); c.close()
    if n or dest:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        os.makedirs(os.path.dirname(dest or path), exist_ok=True); shutil.copy(os.path.join(out, os.path.basename(path)), dest or path)
    print(f'{n} row(s): {os.path.relpath(dest or path, ROOT)}')
def each(pattern, fn):
    for p in sorted(glob.glob(os.path.join(MOD, '**', pattern), recursive=True)): nxd(p, fn)

def items(c, t, pl):
    n = 0
    for k, (name, one, many, desc) in ITEMS.items():
        want = (name, one, many, plain(desc) if pl else desc, name)
        if tuple(c.execute(f'select Name, NameSingular, NamePlural, Description, Name2 from {t} where Key=?', (k,)).fetchone()) != want:
            c.execute(f'update {t} set Name=?, NameSingular=?, NamePlural=?, Description=?, Name2=? where Key=?', (*want, k)); n += 1
    return n
def abilities(c, t, pl):
    n = 0
    for k, (name, desc, jp) in ABILITIES.items():
        want = (name, plain(desc) if pl else desc, jp)
        if tuple(c.execute(f'select Name, Description, JpCost1 from {t} where Key=?', (k,)).fetchone()) != want:
            c.execute(f'update {t} set Name=?, Description=?, JpCost1=? where Key=?', (*want, k)); n += 1
    return n
def command(c, t, pl):
    if c.execute(f'select Description from {t} where Key=6').fetchone()[0] == ITEMS_CMD: return 0
    c.execute(f'update {t} set Description=? where Key=6', (ITEMS_CMD,)); return 1
NAMES = {241: 'high potion', 246: 'antidote', 250: 'gold needle', 252: 'remedy', 253: 'tuft of phoenix down'}
COST = {241: (100, 50), 246: (25, 13), 250: (50, 25), 252: (175, 88), 253: (150, 75)}
def poach(c, t, pl):
    n = 0
    for k, item, desc in list(c.execute(f'select Key, Unknown2C, Unknown18 from {t}')):
        if item not in SWAP: continue
        to = SWAP[item]; art = 'an' if NAMES[to][0] in 'aeiou' else 'a'
        nd = re.sub(r'Used to produce .*\.$', f'Used to produce {art} {NAMES[to]}.', desc)
        c.execute(f'update {t} set Unknown2C=?, Unknown18=?, Cost=?, SellPrice=? where Key=?', (to, nd, *COST[to], k)); n += 1
    return n

each('item.en.nxd', items)
each('ability.en.nxd', abilities)
each('jobcommand.en.nxd', command)
nxd(GAME_POACH, poach, os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'nxd', 'poachitem.en.nxd'))

def xml_item(s, k, price, shop):
    m = re.search(rf'<Item>\s*<Id>{k}</Id>.*?</Item>', s, re.S)
    if not m: raise SystemExit(f'item {k} not found')
    blk = m.group(0)
    nb = re.sub(r'<Price>\d+</Price>', f'<Price>{price}</Price>', blk) if '<Price>' in blk else blk.replace('</Item>', f'  <Price>{price}</Price>\n    </Item>')
    if shop:
        nb = re.sub(r'<ShopAvailability>\w+</ShopAvailability>', f'<ShopAvailability>{shop}</ShopAvailability>', nb) if '<ShopAvailability>' in nb \
            else nb.replace('</Item>', f'  <ShopAvailability>{shop}</ShopAvailability>\n    </Item>')
    return s.replace(blk, nb)
def xml_ability(s, k, jp):
    m = re.search(rf'<Ability>\s*<Id>{k}</Id>.*?</Ability>', s, re.S)
    blk = m.group(0); return s.replace(blk, re.sub(r'<JPCost>\d+</JPCost>', f'<JPCost>{jp}</JPCost>', blk))
for p in glob.glob(os.path.join(MOD, '**', 'ItemData.xml'), recursive=True):
    s0 = s = open(p, encoding='utf-8', newline='').read()
    for k, price in PRICES.items(): s = xml_item(s, k, price, SHOP.get(k))
    s = s.replace('<!-- X-Potion / えくすほーしょん / maxi potion / ubertrank -->', "<!-- Lion's Heart (was X-Potion; N1) -->")
    s = s.replace('<!-- Elixir / えりくさー / elixir / elixier -->', "<!-- Saint's Candle (was Elixir; N1) -->")
    if s != s0: open(p, 'w', encoding='utf-8', newline='').write(s)
    print(('changed: ' if s != s0 else 'same: ') + os.path.relpath(p, ROOT))
for p in glob.glob(os.path.join(MOD, '**', 'AbilityData.xml'), recursive=True):
    if 'WotL' in p: continue
    s0 = s = open(p, encoding='utf-8', newline='').read()
    for k, (_, _, jp) in ABILITIES.items(): s = xml_ability(s, k, jp)
    if s != s0: open(p, 'w', encoding='utf-8', newline='').write(s)
    print(('changed: ' if s != s0 else 'same: ') + os.path.relpath(p, ROOT))
p = os.path.join(MOD, 'ItemNames.txt'); s0 = s = open(p, encoding='utf-8', newline='').read()
for k, (name, *_ ) in ITEMS.items(): s = re.sub(rf'(?m)^{k}\t.*$', f'{k}\t{name}', s)
if s != s0: open(p, 'w', encoding='utf-8', newline='').write(s)
# battle spoils in our ENTD copies (unit byte +30, 40-byte units): the same swaps
for p in sorted(glob.glob(os.path.join(MOD, 'Options', 'Encounters', '**', '*_ent.bin'), recursive=True)):
    b = bytearray(open(p, 'rb').read()); n = 0
    for i in range(0, len(b) - 39, 40):
        if b[i + 30] in SWAP: b[i + 30] = SWAP[b[i + 30]]; n += 1
    if n: open(p, 'wb').write(b)
    print(f'{n} spoils: {os.path.relpath(p, ROOT)}')
