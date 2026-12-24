"""2.21.0 price pass (Regabond, 2026-12-24 "Currency plan. Let's bring the prices down and start low. Keep in mind the
in-game price limit."; research/currency_plan.md).

Rules:
- Target tier price P(L) = 100 * 150 ** ((L - 1) / 47): Lv1 100, Lv12 ~320, Lv24 ~1,160, Lv36 ~4,170, Lv48 15,000.
- Each shop item keeps its place inside its tier: new = old * P(L) / (the tier's 2.20 median price), so the 2.17
  squash's price lever (premium pieces cost more) and the feature premiums carry over. The ratio to P(L) is kept
  between 0.4 and 2.0 (this trims the Genji 60,000s and the bags, proposals 3-4).
- Price lever (proposal 2): a Ch1/Ch2 weapon doing at least 85% of its line's top Lv50 damage costs at least 35% of
  the top piece's new price, at most 3x its own tier's P(L). Mythril Sword costs what Iron Sword costs (proposal 3).
- Rare items (not sold): 0.55x, at most 20,000 (proposal 5: their half-price sale is the biggest pile-up risk).
- Consumables (item 6): explicit list below.
- Price field limit: 65,535 (16-bit); everything here stays far below.
- Items priced 10 or less are left alone (story freebies).
Rounding: under 1,000 to 10, under 10,000 to 50, above to 500.
The 2.20 prices are snapshotted in balance/prices_2_20.json on the first run, so the pass is idempotent.
Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/apply_2_21.py
"""
import contextlib, io, json, os, re, statistics, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from apply_2_14 import set_value, LIVE, BASE, MODDIR  # noqa: E402
with contextlib.redirect_stdout(io.StringIO()):
    import equipment_audit as A  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SNAP = os.path.join(ROOT, 'balance', 'prices_2_20.json')
WOTL_OPTS = [os.path.join(MODDIR, 'Options', 'WotLShops', o, 'FFTIVC', 'tables', 'enhanced', 'WotLItemData.xml')
             for o in ('Always', 'LateGame')]

CONSUMABLES = {  # id: price (2.20 / vanilla in the comment)
    240: 30,    # Potion 50
    241: 120,   # Hi-Potion 200
    242: 400,   # X-Potion 700
    243: 100,   # Ether 150
    244: 300,   # Hi-Ether 400
    245: 2500,  # Elixir 5,000
    246: 20, 247: 20,           # Antidote, Eye Drops 50
    248: 30, 249: 30,           # Echo Herbs, Maiden's Kiss 50
    250: 60,    # Gold Needle 100
    251: 600,   # Holy Water 2,000
    252: 200,   # Remedy 350
    253: 150,   # Phoenix Down 300
}


def P(L):
    return 100 * 150 ** ((L - 1) / 47)


def nice(x):
    x = max(10, x)
    step = 10 if x < 1000 else 50 if x < 10000 else 500
    return int(round(x / step) * step)


def snapshot():
    if os.path.exists(SNAP):
        return {int(k): v for k, v in json.load(open(SNAP, encoding='utf-8')).items()}
    snap = {}
    for i, it in A.ITEMS.items():
        if isinstance(i, int) and it.get('_name'):
            snap[i] = dict(name=it['_name'], price=int(it.get('Price', 0) or 0), shop=it.get('ShopAvailability', 'Blank'),
                           cat=it.get('ItemCategory', 'None'), wotl=bool(it.get('_wotl')))
    for f in WOTL_OPTS:  # the WotLShops options' own prices and tiers
        tag = os.path.basename(os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(f)))))
        for m in re.finditer(r'<Item>\s*<Id>(\d+)</Id>.*?<Price>(\d+)</Price>\s*<ShopAvailability>(\w+)</ShopAvailability>',
                             open(f, encoding='utf-8-sig').read(), re.S):
            snap.setdefault(int(m.group(1)), dict(name='?', price=0, shop='Blank', cat='?', wotl=True))[f'opt_{tag}'] = \
                [int(m.group(2)), m.group(3)]
    os.makedirs(os.path.dirname(SNAP), exist_ok=True)
    json.dump({str(k): v for k, v in sorted(snap.items())}, open(SNAP, 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    return snap


def main():
    snap = snapshot()
    gear = {i: s for i, s in snap.items() if not s['wotl'] and s['cat'] not in ('Item', 'None') and s['price'] > 10}
    tiers = {}
    for i, s in gear.items():
        if s['shop'] in A.SHOP:
            tiers.setdefault(A.SHOP[s['shop']], []).append(s['price'])
    med = {L: statistics.median(v) for L, v in tiers.items()}
    new = {}
    for i, s in gear.items():
        if s['shop'] in A.SHOP:
            L = A.SHOP[s['shop']]
            r = min(2.0, max(0.4, s['price'] / med[L]))
            new[i] = nice(P(L) * r)
        else:
            new[i] = nice(min(20000, s['price'] * 0.55))
    # price lever: cheap early pieces that hit like their line's top piece (wiki damage at Lv50)
    d = json.load(open(os.path.join(ROOT, 'wiki', 'data.json'), encoding='utf-8'))
    lines = {}
    for it in d['items']:
        if it['kind'] == 'Weapon' and it['id'] in new and it['chapter'] != 'rare' and it.get('damage') \
                and it['family'] not in ('Throwing', 'Bomb', 'Rod'):
            lines.setdefault(it['family'], []).append(it)
    lever = []
    for fam, v in lines.items():
        top = max(v, key=lambda it: (it['damage']['lv50'], new[it['id']]))
        for it in v:
            if it is not top and it['chapter'] in ('Ch1', 'Ch2') and it['damage']['lv50'] >= 0.85 * top['damage']['lv50']:
                floor = nice(min(0.35 * new[top['id']], 3 * P(it['unlock_level'])))  # at most 3x its tier
                if new[it['id']] < floor:
                    lever.append((it['name'], new[it['id']], floor)); new[it['id']] = floor
    names = {s['name']: i for i, s in snap.items()}
    new[names['Mythril Sword']] = new[names['Iron Sword']]
    new.update(CONSUMABLES)
    for path in (os.path.join(LIVE, 'ItemData.xml'), os.path.join(BASE, 'ItemData.xml')):
        for i, p in sorted(new.items()):
            set_value(path, 'Item', i, 'Price', p)
    # WotLShops options: same curve by their own tier; not-sold rows like rares
    wnew = {}
    for f in WOTL_OPTS:
        tag = os.path.basename(os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(f)))))
        for i, s in snap.items():
            o = s.get(f'opt_{tag}')
            if not o:
                continue
            old, shop = o
            if shop in A.SHOP:
                L = A.SHOP[shop]
                p = nice(P(L) * min(2.0, max(0.4, old / med[L])))
            else:
                p = nice(min(20000, old * 0.55))
            set_value(f, 'Item', i, 'Price', p); wnew[(tag, i)] = (s['name'], old, p, shop)
    # report
    out = ['# 2.21.0 prices (tools/apply_2_21.py)', '',
           '| Tier (level) | Target P(L) | 2.20 median | Factor |', '|---|---|---|---|']
    for L in sorted(med):
        out.append(f'| {L} | {nice(P(L)):,} | {med[L]:,.0f} | {P(L) / med[L]:.2f} |')
    out += ['', '## Price lever floors', ''] + [f'- {n}: {a:,} -> {b:,}' for n, a, b in lever]
    out += ['', '## All changed items', '', '| Id | Item | Tier | 2.20 | 2.21 |', '|---|---|---|---|---|']
    for i in sorted(new):
        s = snap[i]
        out.append(f"| {i} | {s['name']} | {A.SHOP.get(s['shop'], 'rare' if s['cat'] != 'Item' else s['shop'])} | {s['price']:,} | {new[i]:,} |")
    out += ['', '## WotLShops option prices', '', '| Option | Id | Item | Tier | Old | New |', '|---|---|---|---|---|---|']
    for (tag, i), (n, a, b, shop) in sorted(wnew.items()):
        out.append(f'| {tag} | {i} | {n} | {shop} | {a:,} | {b:,} |')
    open(os.path.join(ROOT, 'balance', 'prices_2_21.md'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
    print(f'{len(new)} items, {len(wnew)} WotL option rows; lever {len(lever)}')


if __name__ == '__main__':
    main()
