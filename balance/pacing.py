"""Pacing model: proposed monster HP (no one reaches 999 before Lv99) against typical player damage by level.

Run: python -I -X utf8 balance/pacing.py   (from anywhere)
Prints the markdown used in research/pacing_proposal.md and writes balance/pacing_monsters.csv.

Assumptions (all editable below):
- Stats use the game's growth rule (raw += raw // (growth + level); stat = raw * multiplier / 1638400 for HP,
  / 1638400 * 16384 for PA/MA/Speed), our JobData merged over vanilla, spawn bases HP 30, PA 4, MA 4-5, Speed 6.
- Gear: the best weapon/armor of each kind whose shop unlock is at or below the level (table SHOP_LEVEL). Lv70/99
  also allow unsold vanilla gear (ids under 256; WotL gear has its own tables and isn't modelled). No PA/MA gear bonuses.
- Brave 70, Faith 65 on both sides. No zodiac, no evasion, no support abilities except where named.
- Monster HP: proposed spawn base BASE_NEW with per-family multiplier/growth fitted to (a) about 2x today's HP early,
  (b) today's ranking, (c) Lv99 worst case <= 990 (log-scaled targets, see fit()).
"""
import csv, math, os, re
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VAN = os.path.normpath(os.path.join(ROOT, '..', 'Tools', 'The-Ivalice-Chronicles-Mod-Studio-0.13.1', 'data'))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')
LEVELS = (10, 20, 30, 50, 70, 99)
BASE_NOW, VAR, BASE_NEW, CAP = 35, 3, 120, 990
BRAVE, FAITH = 70, 65
SHOP_LEVEL = {'Chapter1_Start': 1, 'Chapter1_EnterIgros': 5, 'Chapter1_SaveElmdor': 8, 'Chapter1_KillMiluda': 12,
              'Chapter2_Start': 15, 'Chapter2_SaveOvelia': 18, 'Chapter2_MeetDraclau': 21, 'Chapter2_SaveAgrias': 24,
              'Chapter3_Start': 27, 'Chapter3_Zalmo': 30, 'Chapter3_MeetVelius': 33, 'Chapter3_SaveRafa': 36,
              'Chapter4_Start': 40, 'Chapter4_Bethla': 44, 'Chapter4_KillElmdor': 48}
UNSOLD_FROM = 70
SPELLS = {'Fira': 23, 'Firaga': 31}   # live Q (Y) values, x1.3 spell power


def load(path, tag):
    s = open(path, encoding='utf-8-sig').read()
    out = {}
    for m in re.finditer(rf'<{tag}>(.*?)</{tag}>', s, re.S):
        b = m.group(1)
        i = int(re.search(r'<Id>(\d+)</Id>', b).group(1))
        d = {k: v for k, v in re.findall(r'<(\w+)>([^<]*)</\1>', b)}
        nm = re.search(r'<!-- (.*?) -->', b)
        d['_name'] = nm.group(1).split(' / ')[0].split(':')[0] if nm else ''
        out[i] = d
    return out


def merged(tag, file):
    v, m = load(os.path.join(VAN, file), tag), load(os.path.join(MOD, file), tag)
    res = {}
    for i in set(v) | set(m):
        d = dict(v.get(i, {}))
        d.update({k: x for k, x in m.get(i, {}).items() if k != '_name' or x})
        res[i] = d
    return res


def grow(base, growth, level):
    raw = base * 16384
    for lv in range(1, level):
        raw += raw // (growth + lv)
    return raw


def hp(base, mult, growth, level):
    return grow(base, growth, level) * mult // 1638400


def stat(base, mult, growth, level):
    return grow(base, growth, level) * mult // 1638400


JOBS = merged('Job', 'JobData.xml')
ITEMS = merged('Item', 'ItemData.xml')
WEAP = merged('ItemWeapon', 'ItemWeaponData.xml')
ARM = merged('ItemArmor', 'ItemArmorData.xml')

GEAR = defaultdict(list)   # category -> (unlock level, value, name)
for i, it in ITEMS.items():
    if i >= 256 or 'Akademy' in it['_name'] or 'Materia Blade' in it['_name']:
        continue
    c, sa = it.get('ItemCategory'), it.get('ShopAvailability', '')
    aid = int(it.get('AdditionalDataId', 0) or 0)
    lv = SHOP_LEVEL.get(sa, UNSOLD_FROM)
    if 'Weapon' in it.get('TypeFlags', '') and aid in WEAP:
        GEAR[c].append((lv, int(WEAP[aid].get('Power', 0)), it['_name']))
    elif c in ('Armor', 'Helmet', 'Clothing', 'Robe', 'Hat') and aid in ARM:
        GEAR[c].append((lv, int(ARM[aid].get('HPBonus', 0)), it['_name']))


def best(cat, level):
    ok = [g for g in GEAR[cat] if g[0] <= level]
    return max(ok, key=lambda g: g[1]) if ok else (0, 0, '-')


def job(jid):
    j = JOBS[jid]
    return {k: int(j[k]) for k in ('HPMultiplier', 'HPGrowth', 'PAMultiplier', 'PAGrowth', 'MAMultiplier', 'MAGrowth',
                                   'SpeedMultiplier', 'SpeedGrowth')}


def pa(jid, L): j = job(jid); return max(1, stat(4, j['PAMultiplier'], j['PAGrowth'], L))
def ma(jid, L): j = job(jid); return max(1, stat(5, j['MAMultiplier'], j['MAGrowth'], L))
def sp(jid, L): j = job(jid); return max(1, stat(6, j['SpeedMultiplier'], j['SpeedGrowth'], L))


KNIGHT, ARCHER, MONK, BLACKMAGE, THIEF, DRAGOON, SAMURAI, NINJA = 76, 77, 78, 80, 83, 87, 88, 89


def attacks(L):
    """Typical damage of one action at level L, with the weapon used."""
    out = {}
    w = best('Sword', L); out['Knight, sword'] = (pa(KNIGHT, L) * w[1], w[2])
    out['Knight, sword + Doublehand'] = (pa(KNIGHT, L) * w[1] * 2, w[2])
    w = best('Knife', L); out['Thief, knife'] = ((pa(THIEF, L) + sp(THIEF, L)) // 2 * w[1], w[2])
    w = best('Bow', L); out['Archer, bow'] = ((pa(ARCHER, L) + sp(ARCHER, L)) // 2 * w[1], w[2])
    w = best('Katana', L)
    out['Samurai, katana'] = (pa(SAMURAI, L) * BRAVE // 100 * w[1], w[2]) if w[1] else (0, '-')
    p = pa(MONK, L); out['Monk, fists + Martial Arts'] = ((p * (BRAVE + 40) // 60) * 3 // 2 * 2, 'bare hands')
    w = best('Polearm', L); out['Dragoon, Jump (spear)'] = (pa(DRAGOON, L) * w[1] * 3 // 2, w[2]) if w[1] else (0, '-')
    w = best('Throwing', L); out['Ninja, Throw shuriken'] = (sp(NINJA, L) * w[1], w[2]) if w[1] else (0, '-')
    m = ma(BLACKMAGE, L)
    for s, q in SPELLS.items():
        out[f'Black Mage, {s}'] = (m * q * FAITH // 100 * FAITH // 100, f'Q {q}')
    return out


def human_hp(L):
    heavy = hp(30, job(KNIGHT)['HPMultiplier'], job(KNIGHT)['HPGrowth'], L) + best('Armor', L)[1] + best('Helmet', L)[1]
    light = hp(30, job(THIEF)['HPMultiplier'], job(THIEF)['HPGrowth'], L) + best('Clothing', L)[1] + best('Hat', L)[1]
    mage = hp(30, job(BLACKMAGE)['HPMultiplier'], job(BLACKMAGE)['HPGrowth'], L) + best('Robe', L)[1] + best('Hat', L)[1]
    return {'Knight (armor+helm)': heavy, 'Thief (clothing+hat)': light, 'Black Mage (robe+hat)': mage}


def monster_rows():
    fam = []
    for i in range(94, 174):
        j = JOBS.get(i)
        if not j or int(j.get('HPMultiplier', 0) or 0) == 0:
            continue
        m, g = int(j['HPMultiplier']), int(j['HPGrowth'])
        if (m, g) == (100, 11) and 142 <= i < 160:
            continue
        fam.append((i, j['_name'] or f'job {i}', m, g))
    return fam


def fit(c10, c30, c99):
    def lg(c, lo, hi, a, b):
        return a + (b - a) * (math.log(c) - math.log(lo)) / (math.log(hi) - math.log(lo))
    t10, t30, t99 = lg(c10, 46, 216, 92, 330), lg(c30, 86, 548, 172, 620), lg(c99, 224, 1695, 450, 975)
    bestv = None
    for g in range(1, 41):
        for m in range(30, 256):
            if hp(BASE_NEW + VAR - 1, m, g, 99) > CAP:
                break
            a, b, c = hp(BASE_NEW, m, g, 30), hp(BASE_NEW, m, g, 99), hp(BASE_NEW, m, g, 10)
            e = ((a - t30) / t30) ** 2 + ((b - t99) / t99) ** 2 + 0.5 * ((c - t10) / t10) ** 2
            if bestv is None or e < bestv[0]:
                bestv = (e, m, g)
    return bestv[1], bestv[2]


def main():
    rows = []
    for i, name, m, g in monster_rows():
        now = {L: hp(BASE_NOW, m, g, L) for L in LEVELS}
        nm, ng = fit(now[10], now[30], now[99])
        new = {L: hp(BASE_NEW, nm, ng, L) for L in LEVELS}
        reach = next((L for L in range(1, 100) if hp(BASE_NOW + VAR - 1, m, g, L) > CAP), None)
        rows.append(dict(id=i, name=name, m=m, g=g, nm=nm, ng=ng, now=now, new=new, reach=reach,
                         worst=hp(BASE_NEW + VAR - 1, nm, ng, 99)))
    rows.sort(key=lambda r: -r['now'][99])
    with open(os.path.join(ROOT, 'balance', 'pacing_monsters.csv'), 'w', newline='', encoding='utf-8') as f:
        w = csv.writer(f)
        w.writerow(['id', 'name', 'mult', 'growth', 'new_mult', 'new_growth'] + [f'now_L{L}' for L in LEVELS] +
                   [f'new_L{L}' for L in LEVELS] + ['now_reaches_990', 'new_worst_L99'])
        for r in rows:
            w.writerow([r['id'], r['name'], r['m'], r['g'], r['nm'], r['ng']] + [r['now'][L] for L in LEVELS] +
                       [r['new'][L] for L in LEVELS] + [r['reach'] or '', r['worst']])

    print('## Monster HP: today vs proposed (spawn base 35 -> %d)\n' % BASE_NEW)
    print('| Job | Family | Today mult/growth | Today Lv10/30/50/99 | Today reaches 990 | Proposed mult/growth | Proposed Lv10/30/50/99 |')
    print('|---|---|---|---|---|---|---|')
    for r in rows:
        print(f"| {r['id']} | {r['name']} | {r['m']}/{r['g']} | {r['now'][10]}/{r['now'][30]}/{r['now'][50]}/{r['now'][99]} | "
              f"{'Lv%d' % r['reach'] if r['reach'] else '-'} | {r['nm']}/{r['ng']} | "
              f"{r['new'][10]}/{r['new'][30]}/{r['new'][50]}/{r['new'][99]} |")

    print('\n## Player damage per action by level\n')
    atk = {L: attacks(L) for L in LEVELS}
    names = list(atk[10])
    print('| Action | ' + ' | '.join(f'Lv{L}' for L in LEVELS) + ' |')
    print('|---|' + '---|' * len(LEVELS))
    for n in names:
        print(f'| {n} | ' + ' | '.join(f"{atk[L][n][0]} ({atk[L][n][1]})" for L in LEVELS) + ' |')
    print('\nStats used: ' + '; '.join(f"Lv{L} Knight PA {pa(KNIGHT, L)}, Monk PA {pa(MONK, L)}, Thief Sp {sp(THIEF, L)}, "
                                       f"BM MA {ma(BLACKMAGE, L)}" for L in LEVELS))

    reps = [r for r in rows if r['name'] in ('Red Panther', 'Goblin', 'Dragon', 'Behemoth', 'Automaton', 'Bomb', 'Minotaur')]
    seen, picks = set(), []
    for r in sorted(reps, key=lambda r: r['id']):
        if r['name'] not in seen:
            seen.add(r['name']); picks.append(r)
    print('\n## Hits to kill (sword Knight / Monk fists / Firaga) - target about 5-6\n')
    print('| Target | ' + ' | '.join(f'Lv{L}' for L in LEVELS) + ' |')
    print('|---|' + '---|' * len(LEVELS))

    def htk(h, L):
        a = atk[L]
        return '/'.join(str(math.ceil(h / max(1, a[k][0]))) for k in ('Knight, sword', 'Monk, fists + Martial Arts', 'Black Mage, Firaga'))
    for r in picks:
        print(f"| {r['name']} today | " + ' | '.join(htk(r['now'][L], L) for L in LEVELS) + ' |')
        print(f"| {r['name']} proposed | " + ' | '.join(htk(r['new'][L], L) for L in LEVELS) + ' |')
    hh = {L: human_hp(L) for L in LEVELS}
    for n in hh[10]:
        print(f"| {n} | " + ' | '.join(f"{htk(hh[L][n], L)} ({hh[L][n]} HP)" for L in LEVELS) + ' |')

    print('\n## Humans at Lv99 (HP scale x1.0 / x2.0) with Maximillian + Grand Helm\n')
    for i in range(1, 94):
        j = JOBS.get(i)
        if not j or int(j.get('HPMultiplier', 0) or 0) < 140:
            continue
        m, g = int(j['HPMultiplier']), int(j['HPGrowth'])
        a, b = hp(30, m, g, 99) + 320, hp(60, m, g, 99) + 320
        print(f"- job {i} {j['_name']} ({m}/{g}): {a} / {b}{'  <- over 999' if max(a, b) > 999 else ''}")


if __name__ == '__main__':
    main()
