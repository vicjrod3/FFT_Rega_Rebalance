"""Item tiers (Regabond 2026-12-23; 2026-12-26: "drop the stars on masterwork gear and actually drop that naming
entirely"): only Legendary items are marked, "★ " before the name and a "Tier: Legendary" description line. Common
and the former Masterwork tier carry no label. Usage: python -I -X utf8 item_tiers.py <db.sqlite>... (FF16Tools sqlite of item.en) [--list]

Rule: Legendary = WotL items 261+ and the unsold uniques in LEGENDARY_UNSOLD; Common = sold from Chapter 1;
Masterwork = sold from Chapter 2 on, and everything else unsold. Consumables (Item, Bomb, Throwing) get no tier.
Idempotent: an old marker or Tier: line is removed first."""
import re, sys, sqlite3

STUDIO = 'E:/Dev/FFT/Tools/The-Ivalice-Chronicles-Mod-Studio-0.13.1/data/ItemData.xml'
MOD = 'E:/Dev/FFT/Regabonds Rebalance/FFT.Regabonds.Rebalance/FFTIVC/tables/enhanced/ItemData.xml'
NO_TIER = {'Item', 'Bomb', 'Throwing', 'None', ''}
# Unsold uniques proposed as Legendary (Regabond to confirm); the rest of the unsold gear is Masterwork.
LEGENDARY_UNSOLD = {'Excalibur', 'Ragnarok', 'Chaos Blade', 'Save the Queen', 'Masamune', 'Chirijiraden',
                    'Maximillian', 'Grand Helm', 'Kaiser Shield', 'Venetian Shield', 'Lordly Robe', 'Zeus Mace',
                    'Staff of the Magi', 'Yoichi Bow', 'Perseus Bow', "Sasuke's Blade", 'Iga Blade', 'Koga Blade',
                    'Materia Blade', 'Invisibility Cloak'}
MARK = {'Legendary': '★ '}
LABELLED = {'Legendary'}
# 2026-12-26 (Regabond): Unique = at most twice per playthrough, no repeatable source (research/legendary_sources.md).
# Independent of Legendary; no marker, only the tier line. 2026-12-26 (Regabond): replayable Tavern Rendezvous spoils and
# Rendezvous enemies' stealable gear count as repeatable (research/wotl_item_acquisition.md). WotL items: only
# Tynar Rouge (birthday) and the 9 placed by our MapTrapFormationData.xml.
UNIQUE = {18, 47, 58, 66, 222,  # Koga Blade, Chirijiraden, Rod of Faith, Staff of the Magi, Cursed Ring
          312,  # Tynar Rouge
          264, 270, 272, 274, 277, 282, 292, 300, 313}  # routed WotL items (Move-Find)
def tags(i, t):
    out = [t] if t in LABELLED else []
    if i in UNIQUE: out.append('Unique')
    return ', '.join(out)
TIER_LINE = '\n<color=151>Tier:</color> '

def items():
    d = {}
    for p in (STUDIO, MOD):
        x = open(p, encoding='utf-8-sig').read()
        for m in re.finditer(r'<Id>(\d+)</Id>(.*?)</Item>', x, re.S):
            e = d.setdefault(int(m.group(1)), {})
            for k, v in re.findall(r'<(ItemCategory|ShopAvailability|Price)>([^<]*)<', m.group(2)): e[k] = v
    return d

def clean_name(n):
    return re.sub(r'^[☆★]\s?', '', n or '')

def clean_desc(t):
    return re.sub(r'\n<color=151>Tier:</color> [A-Za-z, ]+(?=\n|$)', '', t or '')

def tier(i, name, data):
    e = data.get(i, {})
    cat, shop = e.get('ItemCategory', ''), e.get('ShopAvailability', 'None')
    if i >= 261: return 'Legendary'
    if not name or cat in NO_TIER: return None
    if shop.startswith('Chapter1'): return 'Common'
    if shop.startswith('Chapter'): return 'Masterwork'
    if name in LEGENDARY_UNSOLD: return 'Legendary'
    for j, f in data.items():  # an unsold copy of a sold item (second Javelin, Escutcheon) takes the sold one's tier
        if j != i and f.get('_name') == name and f.get('ShopAvailability', 'None').startswith('Chapter'):
            return 'Common' if f['ShopAvailability'].startswith('Chapter1') else 'Masterwork'
    return 'Masterwork'  # unsold

def main():
    data = items()
    dbs = [a for a in sys.argv[1:] if not a.startswith('--')]
    listing = '--list' in sys.argv
    for p in dbs:
        c = sqlite3.connect(p)
        rows = list(c.execute('select Key, Name, Description from "Item-en" order by Key'))
        for k, n, _ in rows: data.setdefault(k, {})['_name'] = clean_name(n)
        out = []
        for k, n, dsc in rows:
            base = clean_name(n)
            t = tier(k, base, data) if n else None
            tg = tags(k, t) if n else ''
            if not tg:
                newn, newd = (base if n else n), clean_desc(dsc) if dsc else dsc
            else:
                newn = MARK.get(t, '') + base
                newd = dsc if len(re.findall(re.escape(TIER_LINE + tg) + r'(?=\n|$)', dsc or '')) == 1 and (dsc or '').count('Tier:') == 1 else clean_desc(dsc) + TIER_LINE + tg
            if (newn, newd) != (n, dsc): c.execute('update "Item-en" set Name=?, Description=? where Key=?', (newn, newd, k))
            out.append((k, base, t, data.get(k, {}).get('ShopAvailability', ''), data.get(k, {}).get('ItemCategory', ''), len(newn or '')))
        c.commit()
    if listing:
        for row in out: print('\t'.join(map(str, row)))

main()
