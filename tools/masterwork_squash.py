"""Masterwork squash draft (research/equipment_audit.md, round 2 section 8). Prints the proposal table; changes nothing.

Rule per weapon line (Masterwork tier only, Common and Legendary untouched):
  T = the highest WP among the line's shop-sold Masterwork pieces (the late-game ceiling, unchanged)
  band = [ceil(0.85 x T), T]; unsold (rare) Masterwork may go to T + 1
  in lines with T >= 10, a piece with a strong feature (feature score >= 2.5) sits 1 WP lower (floor - 1 at least)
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
print('| Line (ceiling) | Item (tier) | WP now → proposed | Hits at its tier | Features / identity |')
print('|---|---|---|---|---|')
for fam, its in lines.items():
    sold = [r for r in its if r['chapter'] != 'rare']
    T = max(r['wp'] for r in (sold or its))
    floor = math.ceil(0.85 * T)
    first = True
    for r in sorted(its, key=lambda r: (r['lv'], r['wp'])):
        top = T + 1 if r['chapter'] == 'rare' and sold else T
        new = min(max(r['wp'], floor), top)
        if r['feat_score'] >= 2.5 and T >= 10 and sold:
            new = max(floor - 1, min(new, top - 1))
        h1 = round(A.typical(r['lv']) / max(1, A.weapon_damage(fam, new, r['nums'], r['lv'])), 1)
        feat = r['abilities'].split('; range')[0] if '; range' in r['abilities'] else ('' if r['abilities'].startswith('range') else r['abilities'])
        feat = re.sub(r' \((?:19|50|100)%[^)]*\)', '', feat.replace('on hit: AllOrNothing: ', 'inflicts ').replace('on hit: ', ''))
        idea = IDEA.get(r['name'], '')
        if not feat and not idea:
            idea = 'needs an identity'
        wp = f"{r['wp']} → **{new}**" if new != r['wp'] else f"{r['wp']}"
        h = f"{r['htk_tier']} → {h1}" if new != r['wp'] else f"{r['htk_tier']}"
        print(f"| {fam + f' ({T})' if first else ''} | {r['name']} ({r['chapter']}) | {wp} | {h} | {feat}{(' / idea: ' if feat else 'idea: ') + idea if idea else ''} |")
        first = False
