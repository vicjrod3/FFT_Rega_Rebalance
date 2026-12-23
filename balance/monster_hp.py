"""Monster HP model: proposal for raising monster HP without anything reaching 999 before Lv99.

Run: python -I -X utf8 balance/monster_hp.py   (from the repo root)
Writes balance/monster_hp.csv and prints the markdown tables used in research/monster_hp_proposal.md.

Model (matches the game closely: a Lv11 Red Panther computes to 78, the game showed 81 with spawn randomness):
  raw = base * 16384; each level up adds raw // (growth + level); max HP = raw * multiplier // 1638400.
Monster spawn base HP is 35 with variance 3 (35..37), so the worst case uses 37 (or proposed base + 2).
"""
import csv, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VAN = os.path.join(ROOT, '..', 'Tools', 'The-Ivalice-Chronicles-Mod-Studio-0.13.1', 'data')
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')

CAP = 990               # Lv99 ceiling for the worst-case spawn
BASE_NOW, VAR = 35, 3   # monster spawn HP base and variance (exclusive upper bound)
BASE_NEW = 70           # proposed monster spawn base (2x)
EARLY_X = 2.0           # proposed Lv10 HP vs now
SOFT = 975              # soft ceiling for the Lv99 targets (rank-preserving compression)
LEVELS = (10, 30, 50, 99)


def load(path, tag):
    s = open(path, encoding='utf-8').read()
    out = {}
    for m in re.finditer(rf'<{tag}>(.*?)</{tag}>', s, re.S):
        b = m.group(1)
        i = int(re.search(r'<Id>(\d+)</Id>', b).group(1))
        d = {k: v for k, v in re.findall(r'<(\w+)>([^<]*)</\1>', b)}
        nm = re.search(r'<!-- (.*?) -->', b)
        d['_name'] = nm.group(1).split(' / ')[0] if nm else ''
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


def hp(base, mult, growth, level):
    raw = base * 16384
    for lv in range(1, level):
        raw += raw // (growth + lv)
    return raw * mult // 1638400


def player_hit(level):
    """Assumed typical on-level normal hit: 30 at Lv10 (play-test), growing with PA and gear."""
    return 30 * (level + 20) / 30


def hits(h, level):
    import math
    return math.ceil(h / player_hit(level))


def solve(t10, t99):
    """Multiplier/growth for BASE_NEW that best meet a Lv10 and a Lv99 target, worst case <= CAP."""
    best = None
    for g in range(1, 41):
        for mlt in range(40, 256):
            if hp(BASE_NEW + VAR - 1, mlt, g, 99) > CAP:
                break
            a, b = hp(BASE_NEW, mlt, g, 10), hp(BASE_NEW, mlt, g, 99)
            err = ((a - t10) / t10) ** 2 + ((b - t99) / t99) ** 2
            if best is None or err < best[0]:
                best = (err, mlt, g)
    return best[1], best[2]


def main():
    import math
    jobs = merged('Job', 'JobData.xml')
    rows = []
    for i in range(94, 174):
        j = jobs.get(i)
        if not j or int(j.get('HPMultiplier', 0) or 0) == 0:
            continue
        m, g = int(j['HPMultiplier']), int(j['HPGrowth'])
        if (m, g) == (100, 11) and i in range(142, 160):
            continue  # placeholder/unused monster rows (vanilla 100/11)
        name = j['_name'] or f'job {i}'
        now = [hp(BASE_NOW, m, g, L) for L in LEVELS]
        worst_now = hp(BASE_NOW + VAR - 1, m, g, 99)
        cap_lv = next((L for L in range(1, 100) if hp(BASE_NOW + VAR - 1, m, g, L) > CAP), None)
        t10 = now[0] * EARLY_X
        t99 = SOFT * math.tanh(2 * now[-1] / SOFT)
        nm, ng = solve(t10, t99)
        new = [hp(BASE_NEW, nm, ng, L) for L in LEVELS]
        rows.append(dict(id=i, name=name, mult=m, growth=g, now=now, worst99=worst_now, cap_lv=cap_lv,
                         new_mult=nm, new_growth=ng, new=new, new_worst99=hp(BASE_NEW + VAR - 1, nm, ng, 99)))

    # Uniform-only check: largest base (worst case base+2) keeping every family <= CAP at Lv99 with today's mult/growth.
    uni = max(b for b in range(5, 200) if all(hp(b + VAR - 1, r['mult'], r['growth'], 99) <= CAP for r in rows))

    with open(os.path.join(ROOT, 'balance', 'monster_hp.csv'), 'w', newline='', encoding='utf-8') as f:
        w = csv.writer(f)
        w.writerow(['id', 'name', 'mult', 'growth'] + [f'now_L{L}' for L in LEVELS] + ['now_worst_L99', 'now_reaches_990_at',
                   'new_mult', 'new_growth'] + [f'new_L{L}' for L in LEVELS] + ['new_worst_L99'])
        for r in rows:
            w.writerow([r['id'], r['name'], r['mult'], r['growth']] + r['now'] + [r['worst99'], r['cap_lv'] or '',
                       r['new_mult'], r['new_growth']] + r['new'] + [r['new_worst99']])

    print(f'Uniform-only: largest monster base HP with today\'s multipliers/growth = {uni} (now {BASE_NOW}).\n')
    print('| Job | Family | Now mult/growth | Now Lv10/30/50/99 | Reaches 990 now | Proposed mult/growth | Proposed Lv10/30/50/99 | Hits Lv10 now→new | Hits Lv30 now→new |')
    print('|---|---|---|---|---|---|---|---|---|')
    for r in sorted(rows, key=lambda r: -r['now'][-1]):
        print(f"| {r['id']} | {r['name']} | {r['mult']}/{r['growth']} | {'/'.join(map(str, r['now']))} | "
              f"{('Lv' + str(r['cap_lv'])) if r['cap_lv'] else '-'} | {r['new_mult']}/{r['new_growth']} | "
              f"{'/'.join(map(str, r['new']))} | {hits(r['now'][0], 10)}→{hits(r['new'][0], 10)} | "
              f"{hits(r['now'][1], 30)}→{hits(r['new'][1], 30)} |")

    # Humans: best case Lv99 with top armor + helmet.
    armor = merged('ItemArmor', 'ItemArmorData.xml')
    hb = sorted(((int(a.get('HPBonus', 0) or 0), i, a['_name']) for i, a in armor.items()), reverse=True)
    body = next(x for x in hb if x[1] >= 0 and 'helm' not in x[2].lower() and 'hat' not in x[2].lower())
    helm = next(x for x in hb if 'helm' in x[2].lower() or 'hat' in x[2].lower() or 'crown' in x[2].lower())
    print(f'\nHumans: best body {body[2]} +{body[0]}, best head {helm[2]} +{helm[0]}')
    for i in range(1, 94):
        j = jobs.get(i)
        if not j or int(j.get('HPMultiplier', 0) or 0) < 150:
            continue
        m, g = int(j['HPMultiplier']), int(j['HPGrowth'])
        for scale, base in (('x1.0', 30), ('x2.0', 60)):
            top = hp(base, m, g, 99) + body[0] + helm[0]
            print(f"  job {i} {j['_name']} {m}/{g} HP scale {scale}: Lv99 {hp(base, m, g, 99)} + gear = {top}")


if __name__ == '__main__':
    sys.exit(main())
