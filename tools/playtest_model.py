"""Playtest 1 model (balance/playtest_1.md): normal-attack damage and hits-to-kill, current 2.4.2 vs proposal.

Stat at level L (FFT growth telescopes): raw = base*16384, each level-up adds raw // (growth + level).
Displayed = raw * mult // 1638400. Checked against play: Lv11 Mediator PA 3 x Knightslayer 4 = 12 (seen: 12).
Run: python -I tools/playtest_model.py <vanilla TableData dir>
"""
import sys
import xml.etree.ElementTree as ET

VAN = sys.argv[1]
MOD = 'FFT.Regabonds.Rebalance/Options/Base/FFTIVC/tables/enhanced/'


def load(p):
    return {int(e.find('Id').text): {c.tag: c.text for c in e} for e in ET.parse(p).getroot().find('Entries')}


vj, rj = load(VAN + '/JobData.xml'), load(MOD + 'JobData.xml')


def jv(i, k):
    return int(rj.get(i, {}).get(k, vj[i][k]))


def stat(base, growth, mult, level):
    raw = base * 16384
    for lv in range(1, level):
        raw += raw // (growth + lv)
    return raw * mult // 1638400


HP_SCALE = {'human': 1.0}
MONSTER = set(range(94, 160)) | set(range(169, 174))


def unit(job, level, base, mon_pa_scale=1.0):
    hpm = jv(job, 'HPMultiplier')
    if job not in MONSTER:
        hpm = min(255, round(hpm * HP_SCALE['human']))
    return {
        'HP': stat(base['HP'], jv(job, 'HPGrowth'), hpm, level),
        'PA': stat(base['PA'], jv(job, 'PAGrowth'), round(jv(job, 'PAMultiplier') * mon_pa_scale), level),
        'SP': stat(base['SP'], jv(job, 'SpeedGrowth'), jv(job, 'SpeedMultiplier'), level),
    }


BRAVE = 70
KNIGHT, ARCHER, MONK, ORATOR, BLACK_MAGE = 76, 77, 78, 84, 80
SKELETON, BOMB, GOBLIN, PANTHER = 109, 100, 97, 103
# Typical shop weapon power by stage (current 2.4.2 values; see ItemWeaponData)
WEAPONS = {  # stage level: (sword, bow, crossbow)
    10: (5, 4, 4),   # Longsword/Iron Sword, Silver Bow, Knightslayer
    25: (7, 6, 5),   # Coral/Mythril Sword, Mythril/Ice Bow, Crossbow/Poison
    45: (9, 8, 8),   # Diamond/Platinum Sword, Windslash, Gastrophetes
}


def scenario(name, human_hp, monster_hp, wp_bonus, mon_pa):
    human = {'HP': human_hp, 'PA': 4, 'SP': 6}
    monster = {'HP': monster_hp, 'PA': 5, 'SP': 5}
    print(f'### {name}')
    print('| Lv | Knight sword | Archer bow | Mediator crossbow | Monk fists | Enemy HP: Knight / Skeleton / Bomb |'
          ' Skeleton hit / Bomb hit | Party HP: Knight / Mediator | Hits for monsters to KO Knight / Mediator |')
    print('|---|---|---|---|---|---|---|---|---|')
    for lv, (sw, bow, xb) in WEAPONS.items():
        k, a, o, m = (unit(j, lv, human) for j in (KNIGHT, ARCHER, ORATOR, MONK))
        sk, bo = unit(SKELETON, lv, monster, mon_pa), unit(BOMB, lv, monster, mon_pa)
        ek = unit(KNIGHT, lv, human)
        d_k = k['PA'] * (sw + wp_bonus[0])
        d_a = (a['PA'] + a['SP']) // 2 * (bow + wp_bonus[1])
        d_o = o['PA'] * (xb + wp_bonus[2])
        d_m = m['PA'] * (m['PA'] * BRAVE // 100)
        mon = [x['PA'] * (x['PA'] * BRAVE // 100) for x in (sk, bo)]
        avg = (d_k + d_a + d_o + d_m) / 4
        hk = [round(hp / avg, 1) for hp in (ek['HP'], sk['HP'], bo['HP'])]
        hm = sum(mon) / 2
        print(f'| {lv} | {d_k} | {d_a} | {d_o} | {d_m} | {ek["HP"]} / {sk["HP"]} / {bo["HP"]} (avg hit {avg:.0f}: '
              f'{hk[0]} / {hk[1]} / {hk[2]} hits) | {mon[0]} / {mon[1]} | {k["HP"]} / {o["HP"]} | '
              f'{k["HP"] / hm:.1f} / {o["HP"] / hm:.1f} |')
    print()


scenario('Current 2.4.2', 30, 35, (0, 0, 0), 1.0)
scenario('Proposal: human HP 30->50, monster HP 35->45, bows/crossbows +1 WP, monster PA x0.7', 50, 45, (0, 1, 1), 0.7)

HP_SCALE['human'] = 1.6
scenario('Variant B: human job HP multipliers x1.6 (base HP stays 30), monster HP 35->45, bows/crossbows +1 WP, '
         'monster PA x0.7', 30, 45, (0, 1, 1), 0.7)
rows = sorted(i for i in vj if i not in MONSTER)
over = [(i, jv(i, 'HPMultiplier'), round(jv(i, 'HPMultiplier') * 1.6)) for i in rows if jv(i, 'HPMultiplier') * 1.6 > 255]
print('Human/unique job rows:', len(rows), '| over 255 at x1.6 (clamped):', len(over))
for i, a, b in over:
    print(f'  row {i}: {a} -> {b}, clamped to 255 ({255 / a:.2f}x)')
