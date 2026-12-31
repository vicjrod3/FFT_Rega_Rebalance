"""Gear stacking audit: PA, MA and Speed (Regabond 2026-12-30).

Regabond: "We don't want much stacking in PA, MA, or Speed". Stacking should reward fun combinations and trade-offs
without becoming the best answer.

Three data sets:
- base: the game's tables as the v2.3 full dump had them (original-v2.3, our own files) plus WotL Restoration's WotL
  tables. It stands in for vanilla.
- before: the base with our overrides as of commit 470c981 (before the trims).
- now: the base with our current overrides.

Fields our tables leave out inherit the base, as the modloader does.

Writes research/stat_stacking.md. Rerun after every gear change. Usage: python -I -X utf8 tools/stacking_audit.py"""
import os, re, subprocess
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REL = 'FFT.Regabonds.Rebalance/FFTIVC/tables/enhanced/'
BASE = os.path.join(ROOT, 'original-v2.3', 'FFT.Regabonds.Rebalance-v2', 'FFTIVC', 'tables', 'enhanced')
WOTL = r'C:\Reloaded-II\Mods\WotLCharacters\TableData'
BEFORE = '470c981'

def rd(p): return open(p, encoding='utf-8').read() if os.path.exists(p) else ''
def at(commit, name):
    if commit is None: return rd(os.path.join(ROOT, REL + name))
    r = subprocess.run(['git', '-C', ROOT, 'show', f'{commit}:{REL}{name}'], capture_output=True)
    return r.stdout.decode('utf-8') if r.returncode == 0 else ''
def blocks(s, tag): return re.findall(rf'<{tag}>(.*?)</{tag}>', s, re.S)
def fields(b): return {k: v for k, v in re.findall(r'<(\w+)>([^<]*)</\1>', b)}
def merge(*srcs, tag):
    out = {}
    for s in srcs:
        for b in blocks(s, tag):
            f = fields(b)
            if f.get('Id', '').isdigit(): out.setdefault(int(f['Id']), {}).update(f)
    return out

NAMES = {}
for s in (rd(os.path.join(BASE, 'ItemData.xml')), rd(os.path.join(WOTL, 'WotLItemData.xml')), at(None, 'ItemData.xml')):
    for b in blocks(s, 'Item'):
        m = re.search(r'<Id>(\d+)</Id>\s*<!--\s*([^/>(]+?)\s*(?:/|\(|-->)', b)
        if m: NAMES.setdefault(int(m.group(1)), m.group(2).strip())
SLOT = {'shield': 'shield', 'helmet': 'head', 'hat': 'head', 'hairadornment': 'head', 'armor': 'body',
        'clothing': 'body', 'robe': 'body'}
ACC = ('shoes', 'armguard', 'ring', 'armlet', 'cloak', 'perfume')
def slot(i, cat):
    c = (cat or '').lower()
    if c: return SLOT.get(c, 'accessory' if c in ACC else 'weapon')
    return 'weapon' if i < 128 else 'shield' if i < 144 else 'head' if i < 172 else 'body' if i < 208 else 'accessory'

def dataset(commit, ours=True):
    rows = merge(rd(os.path.join(BASE, 'ItemEquipBonusData.xml')), at(commit, 'ItemEquipBonusData.xml') if ours else '', tag='ItemEquipBonus')
    wrows = merge(rd(os.path.join(WOTL, 'WotLItemEquipBonusData.xml')), at(commit, 'WotLItemEquipBonusData.xml') if ours else '', tag='ItemEquipBonus')
    items = merge(rd(os.path.join(BASE, 'ItemData.xml')), at(commit, 'ItemData.xml') if ours else '', tag='Item')
    witems = merge(rd(os.path.join(WOTL, 'WotLItemData.xml')), at(commit, 'WotLItemData.xml') if ours else '', tag='Item')
    gear = []
    for src in (items, witems):
        for i, it in src.items():
            eb = int(it.get('EquipBonusId', 0) or 0)
            rws = wrows if eb >= 85 else rows   # rows 85-254 are WotL Restoration's, for any item
            if not eb or eb not in rws: continue
            r = rws[eb]
            v = tuple(int(r.get(k, 0) or 0) for k in ('PABonus', 'MABonus', 'SpeedBonus'))
            if any(v): gear.append((NAMES.get(i, f'item {i}'), slot(i, it.get('ItemCategory')), *v))
    if ours: gear.append(('any knife (+1 once)', 'weapon', 0, 0, 1))  # our code: knives give Speed +1 once
    return gear

NODUAL_NAMES = set()
def maxima(gear):
    res = {}
    for k, idx in (('PA', 2), ('MA', 3), ('Speed', 4)):
        best = {}
        for g in gear:
            if g[idx] > 0: best.setdefault(g[1], []).append((g[idx], g[0]))
        for s in best: best[s] = sorted(set(best[s]), reverse=True)
        w = best.get('weapon', [])
        one = sum(best[s][0][0] for s in best)
        dw = sorted([(g[idx], g[0]) for g in gear if g[1] == 'weapon' and g[idx] > 0 and g[0] not in NODUAL_NAMES], reverse=True)
        pair = (dw[0][0] + dw[1][0]) if len(dw) > 1 and k != 'Speed' else (dw[0][0] if dw else 0)
        dual = one - (best['shield'][0][0] if 'shield' in best else 0) - (w[0][0] if w else 0) + pair
        res[k] = (one, max(one, dual), best)
    return res

SETS = [('Base (≈ vanilla)', dataset(None, ours=False)), ('Ours before trims', dataset(BEFORE)), ('Ours now', dataset(None))]
M = []
for n, g in SETS:
    NODUAL_NAMES.clear()
    if n == 'Ours now': NODUAL_NAMES.update({'Runeblade', "Wizard's Rod", "Mage's Staff", 'Staff of the Magi', 'Nirvana', 'Dreamwaker', 'Stardust Rod', 'Crown Scepter', 'Materia Blade', 'Materia Blade Plus', 'Iron Sword', "Giant's Axe"})
    M.append((n, maxima(g)))
# Lv50 stat for scale: our growth (raw 6, C 40, x100%) gives 13; vanilla research (formula_map.md) uses raw 10.3
OURS50, VAN50 = 13, 10.3
def hits(base_hits, stat, plus): return base_hits * stat / (stat + plus)

out = ['# Gear stacking: PA, MA and Speed', '', '*(tools/stacking_audit.py; rerun after every gear change)*', '',
       'Regabond: "We don\'t want much stacking in PA, MA, or Speed." Stacking should make finding fun combinations',
       'rewarding, but never be the best answer.', '',
       'The figures are the most one unit can stack from gear: weapon, shield, head, body and accessory. Dual wield',
       'swaps the shield for a second weapon. Support abilities and statuses (Haste) aren\'t counted.', '',
       '"Base" is the game\'s own table from the v2.3 dump plus WotL Restoration\'s WotL items. It stands in for vanilla.', '',
       '## Standing rule (Regabond 2026-12-31)', '',
       '- **Soft caps for the best gear combination:** PA +5, MA +7, Speed +3.',
       '- Every gear change reruns this script, and its maxima must stay at or under the caps.',
       '- **Dual wield:** the MA +2 and +3 weapons (Runeblade, Wizard\'s Rod, Mage\'s Staff, Staff of the Magi, Nirvana,',
       '  Dreamwaker, Stardust Rod, Crown Scepter) can\'t be dual-wielded. Their TwoSwords flag is off, so two of them',
       '  can\'t stack.',
       '- **Materia Blades** can\'t be dual-wielded either (H1), so MA +7 is the cap everywhere.',
       '- **Knives** give Speed +1 once (code), even with two.', '',
       '## Max from gear', '', '| Stat | ' + ' | '.join(n for n, _ in M) + ' |', '|---|' + '---|' * len(M)]
for k in ('PA', 'MA', 'Speed'):
    out.append(f'| {k} | ' + ' | '.join(f'+{m[k][0]}' + (f' (dual +{m[k][1]})' if m[k][1] != m[k][0] else '') for _, m in M) + ' |')
out += ['', '## Relative size (Lv50)', '',
        f'- A typical Lv50 PA or MA is about {OURS50} in ours (raw 6, growth C 40) and about {VAN50} in vanilla (formula_map.md).',
        '- So +1 is about 8% for us and 10% in vanilla: the two scales are close.',
        '- Physical damage grows with PA, and magic with MA. Hits to KO therefore shrink by stat / (stat + bonus).',
        '- A same-level KO takes 6 hits in our pacing.', '',
        '| Stat | Set | Max | % of a Lv50 stat | Hits to KO (balanced 6) |', '|---|---|---|---|---|']
for k in ('PA', 'MA'):
    for n, m in M:
        mx = m[k][1]; base = VAN50 if n.startswith('Base') else OURS50
        out.append(f'| {k} | {n} | +{mx} | {100 * mx / base:.0f}% | {hits(6, base, mx):.1f} |')
out += ['', '## Best piece per slot (ours now)', '']
for k in ('PA', 'MA', 'Speed'):
    best = M[2][1][k][2]
    out += [f'**{k}:**', '']
    for s in ('weapon', 'shield', 'head', 'body', 'accessory'):
        if s in best: out.append(f'- {s}: ' + ', '.join(f'{n} +{v}' for v, n in best[s][:6]))
    out.append('')
out += ['## Base (vanilla) best per slot', '']
for k in ('PA', 'MA', 'Speed'):
    best = M[0][1][k][2]
    out.append(f'- **{k}:** ' + '; '.join(f'{s} {best[s][0][1]} +{best[s][0][0]}' for s in ('weapon', 'shield', 'head', 'body', 'accessory') if s in best))
open(os.path.join(ROOT, 'research', 'stat_stacking.md'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
print('\n'.join(out))
