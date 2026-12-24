"""Masterwork squash (research/equipment_audit.md, round 3 section 4; Regabond approved 2026-12-24, applied in 2.17.0).

Rule per weapon line (Masterwork tier only, Common and Legendary untouched):
  anchor = round((median WP of the line's shop-sold Masterwork + WP that kills a typical Lv33 target in 5 hits) / 2)
  band = [floor(0.9 x anchor), ceil(1.1 x anchor)]; unsold (rare) Masterwork may go 1 above the band
  a piece above the band with a strong feature (feature score >= 2.5) keeps its WP: a price-lever candidate for the
  currency pass (marked "price")
With --apply it writes the new WP into ItemWeaponData.xml (live and Options/Base).
Rods and staves are left out (they are judged by the spell they cast every hit), as are throwing items and bombs.
Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/masterwork_squash.py
"""
import json, math, os, re, sys
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import equipment_audit as A  # noqa: E402

d = json.load(open(os.path.join(os.path.dirname(HERE), 'wiki', 'data.json'), encoding='utf-8'))
TIER = {i['id']: (re.search(r'Tier:\s*(\w+)', i['description'] or '') or [None, '?'])[1] for i in d['items']}
SKIP = {'Rod', 'Staff', 'Throwing', 'Bomb'}
# identity ideas for Masterwork pieces with no feature (family roles: damage type, range, status, spell)
IDEA = {
    'Ninja Blade': 'Speed +1 (the plain fast blade)', 'Kodachi': 'keep parry 20 as its identity; add "immune Slow"',
    'Diamond Sword': 'half Earth (stone-hard blade)', 'Platinum Sword': 'keeps M-Ev 10; add Holy element',
    'Ashura': 'Fire element', 'Kiku-ichimonji': 'Wind element + boosts Wind', 'Gastrophetes': 'range 5 (siege bow: longest crossbow)',
    'Artemis Bow': 'Holy element', 'Javelin': 'Throw-able ammo already; add Wind element', 'Spear': 'Immobilize proc moves here from Obelisk',
    'Cypress Pole': 'Water element', "Gokuu's Pole": 'range 3 is its identity (keep)', 'Romandan Pistol': 'range 8 (sniper pistol)',
    'Dragon Whisker': 'Dragon-slayer: Disable proc', 'Whale Whisker': 'Water element + casts Torrent (Geomancy)',
    'Fallingstar Bag': 'casts Meteor-lite? or Speed +1', 'Wyrmweave Silk': 'parry 50 + reach 2 (keep)', 'Mythril Spear': 'MA +1 (Mythril rule)',
    'Ice Bow': 'Ice + Slow proc', 'Lightning Bow': 'Lightning + Immobilize proc', 'Windslash Bow': 'Wind + boosts Wind',
}

lines = defaultdict(list)
for r in A.rows:
    if r['kind'] == 'Weapon' and r['source'] == 'vanilla' and r['cat'] in A.USER and r['cat'] not in SKIP and TIER[r['id']] == 'Masterwork':
        lines[r['cat']].append(r)
import statistics
APPLY = '--apply' in sys.argv
changes = {}


def wp_for_hits(fam, lv, hits):
    t = A.typical(lv) / hits
    w = 1
    while A.weapon_damage(fam, w, {}, lv) < t and w < 40:
        w += 1
    return w


print('| Line (anchor, band) | Item (tier) | WP now → new | Hits at its tier | Features / identity |')
print('|---|---|---|---|---|')
for fam, its in lines.items():
    sold = [r for r in its if r['chapter'] != 'rare']
    med = statistics.median(r['wp'] for r in (sold or its))
    anchor = round((med + wp_for_hits(fam, 33, 5)) / 2)
    lo, hi = math.floor(0.9 * anchor), math.ceil(1.1 * anchor)
    first = True
    for r in sorted(its, key=lambda r: (r['lv'], r['wp'])):
        top = hi + 1 if r['chapter'] == 'rare' else hi
        new = min(max(r['wp'], lo), top)
        price = r['wp'] > top and r['feat_score'] >= 2.5
        if price:
            new = r['wp']
        if new != r['wp']:
            changes[r['id']] = new
        h1 = round(A.typical(r['lv']) / max(1, A.weapon_damage(fam, new, r['nums'], r['lv'])), 1)
        feat = r['abilities'].split('; range')[0] if '; range' in r['abilities'] else ('' if r['abilities'].startswith('range') else r['abilities'])
        feat = re.sub(r' \((?:19|50|100)%[^)]*\)', '', feat.replace('on hit: AllOrNothing: ', 'inflicts ').replace('on hit: ', ''))
        idea = IDEA.get(r['name'], '')
        if price:
            feat = (feat + '; ' if feat else '') + '**price** (above the band for its feature)'
        wp = f"{r['wp']} → **{new}**" if new != r['wp'] else f"{r['wp']}"
        h = f"{r['htk_tier']} → {h1}" if new != r['wp'] else f"{r['htk_tier']}"
        print(f"| {fam + f' ({anchor}, {lo}-{hi})' if first else ''} | {r['name']} ({r['chapter']}) | {wp} | {h} | {feat}{(' / idea: ' if feat else 'idea: ') + idea if idea else ''} |")
        first = False
if APPLY:
    from apply_2_14 import set_value, LIVE, BASE
    for d_ in (LIVE, BASE):
        for i, v in changes.items():
            sub = int(A.ITEMS[i].get('AdditionalDataId', i))
            set_value(os.path.join(d_, 'ItemWeaponData.xml'), 'ItemWeapon', sub, 'Power', v)
    print(f'applied {len(changes)} WP changes')
