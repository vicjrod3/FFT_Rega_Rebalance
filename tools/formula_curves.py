"""Formula curves (2026-12-30): before/after damage and heal numbers per level for every ability family the formula pass
touched, from one stat model. Writes balance/formula_curves.csv and balance/formula_curves_assumptions.md, and prints a
Lv30 / Lv50 table for research/formula_map.md. Old = the mod before the 2026-12-30 formula pass; new = after it.
Usage: python -I -X utf8 tools/formula_curves.py"""
import csv, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'balance')
LEVELS = [1] + list(range(5, 100, 5)) + [99]
CORE = 0.65            # DamageCore x0.65 (spread averages to 1)
BRAVE, FAITH = 70, 65
FAITH_F = FAITH * FAITH / 10000


def grow(base, c, l):
    """The game's growth rule: raw (x16384) += raw // (C + level) at each level-up."""
    raw = base * 16384
    for lv in range(1, l):
        raw += raw // (c + lv)
    return raw


def stat(base, c, mult, l): return grow(base, c, l) * mult // 1638400   # stat = raw x multiplier% >> 14, whole number
def hp_of(mult, l): return stat(65, 30, mult, l)                            # spawn HP base 65, growth C 30 (core 3.0)
def squire_hp(l): return hp_of(158, l) + 23 + 10                            # target: a same-level Squire, Clothing 23 + hat 10 (flat armour)


# users: PA%, MA% (our JobData over vanilla; uniques and monsters are estimates). PA / MA base 6, growth C 40.
U = {
    'Squire': (90, 80), 'Knight': (115, 75), 'Monk': (130, 80), 'Samurai': (110, 90), 'Geomancer': (85, 85),
    'Black Mage': (70, 125), 'White Mage': (80, 120), 'Summoner': (80, 120), 'Bard': (95, 95), 'Dragoon': (120, 75),
    'Agrias': (120, 110), 'Meliadoul': (130, 100), 'Dark Knight': (120, 100), 'Cloud': (115, 115), 'Reis': (140, 140),
    'Heaven/Nether user': (110, 110), 'Construct': (130, 80), 'Monster': (100, 100), 'Monster (rough)': (100, 100), 'Hydra line': (100, 130),
    'Archer': (110, 80), 'Ninja': (110, 75), 'Chemist': (70, 75), 'Thief': (100, 60),
}
# flat weapon power by family (the mod's tables): sword 5, knight sword 8 (Regabond 2026-12-31, two-handed only), spear 5, fell sword 5
WPU = {'Squire': 5, 'Knight': 8, 'Agrias': 8, 'Meliadoul': 8, 'Dark Knight': 5, 'Dragoon': 5}


def pa(u, l): return stat(6, 40, U[u][0], l)
def ma(u, l): return stat(6, 40, U[u][1], l)
def punch_xa(p, brawler=True): return p * (BRAVE + 130) * 3 / 400 * (1.5 if brawler else 1)
def punch(p): return punch_xa(p) * 2 * CORE
def attack(u, l): return pa(u, l) * WPU[u] * CORE     # a normal attack with the user's weapon (knight swords: Brave 70 = x1)


ROWS = []  # (ability, user, category, formula_old, formula_new, old(l), new(l), kind)


def add(name, user, cat, fo, fn, old, new, kind='damage'):
    ROWS.append((name, user, cat, fo, fn, old, new, kind))


# reference rows (unchanged)
for u in ('Squire', 'Knight', 'Agrias'):
    add('Attack (sword)' if u == 'Squire' else 'Attack (knight sword)', u, 'physical', f'PA x {WPU[u]} x 0.65', 'same', lambda l, u=u: attack(u, l), lambda l, u=u: attack(u, l))
add('Attack (fists)', 'Monk', 'physical', 'punch (PA, Brave, Brawler) x 0.65', 'same', lambda l: punch(pa('Monk', l)), lambda l: punch(pa('Monk', l)))
for nm, y in (('Fire', 12), ('Fira', 17), ('Firaga', 20), ('Firaja', 25)):
    add(nm, 'Black Mage', 'magic', f'MA x {y} x Faith x 0.65', 'same', lambda l, y=y: ma('Black Mage', l) * y * FAITH_F * CORE,
        lambda l, y=y: ma('Black Mage', l) * y * FAITH_F * CORE)

# Monk
for nm, yo, pct in (('Cyclone', 0, 0.8), ('Aurablast', 2, 0.9), ('Shockwave', 0, 0.8)):
    add(nm, 'Monk', 'physical', f'1.5PA x (PA + {yo}) / 2', f'{pct} punch', lambda l, yo=yo: 1.5 * pa('Monk', l) * (pa('Monk', l) + yo) / 2,
        lambda l, pct=pct: punch(pa('Monk', l)) * pct)
add('Pummel (average)', 'Monk', 'physical', '(1.5PA + PA / 2) x 1..9 hits', '2-4 blows of half a punch',
    lambda l: (1.5 * pa('Monk', l) + pa('Monk', l) / 2) * 5, lambda l: punch(pa('Monk', l)) * 0.5 * 3)
add('Ashura (Iaido)', 'Samurai', 'physical', 'PA x (PA + 2) / 2', '1.2 punch stat, no Brawler',
    lambda l: pa('Samurai', l) * (pa('Samurai', l) + 2) / 2, lambda l: punch_xa(pa('Samurai', l), False) * 1.2 * 2 * CORE)
add('Chakra (HP)', 'Monk', 'heal', 'PA x 5 x 1.5', 'PA x 3 x 1.5', lambda l: pa('Monk', l) * 7.5, lambda l: pa('Monk', l) * 4.5, 'heal')

# Squire
add('Rush (average)', 'Squire', 'physical', 'PA x 1..4', 'PA x 1..4 x 0.65', lambda l: pa('Squire', l) * 2.5, lambda l: pa('Squire', l) * 2.5 * CORE)
add('Throw Stone (average)', 'Squire', 'physical', 'PA x 1..2', 'PA x 1..2 x 0.65', lambda l: pa('Squire', l) * 1.5, lambda l: pa('Squire', l) * 1.5 * CORE)

# Samurai
for nm, yo, yn in (('Kotetsu', 12, 5), ('Ame-no-Murakumo', 14, 4), ('Muramasa', 18, 6), ('Kiku-ichimonji', 16, 8), ('Chirijiraden', 30, 10)):
    add(nm, 'Samurai', 'magic', f'MA x {yo}', f'MA x {yn} x 0.65', lambda l, y=yo: ma('Samurai', l) * y, lambda l, y=yn: ma('Samurai', l) * y * CORE)
add('Murasame', 'Samurai', 'heal', 'MA x 12', 'MA x 10 x 0.65', lambda l: ma('Samurai', l) * 12, lambda l: ma('Samurai', l) * 10 * CORE, 'heal')

# Geomancer
for u in ('Geomancer', 'Knight', 'Black Mage'):
    add('Geomancy', u, 'magic', 'MA x (PA + 2) / 2', '(PA + MA) x 13/8 x 2 x 0.65',
        lambda l, u=u: ma(u, l) * (pa(u, l) + 2) / 2, lambda l, u=u: (pa(u, l) + ma(u, l)) * 13 / 8 * 2 * CORE)

# Dragoon
add('Jump (spear)', 'Dragoon', 'physical', '1.5PA x WP', '1.5PA x WP x 0.65', lambda l: 1.5 * pa('Dragoon', l) * WPU['Dragoon'],
    lambda l: 1.5 * pa('Dragoon', l) * WPU['Dragoon'] * CORE)

# heals
for nm, yo, yn in (('Cure', 11, 19), ('Cura', 17, 17), ('Curaga', 22, 20), ('Curaja', 29, 23)):
    add(nm, 'White Mage', 'heal', f'MA x {yo} x Faith x 0.65', f'MA x {yn} x Faith x 0.65', lambda l, y=yo: ma('White Mage', l) * y * FAITH_F * CORE,
        lambda l, y=yn: ma('White Mage', l) * y * FAITH_F * CORE, 'heal')
add('Moogle', 'Summoner', 'heal', 'MA x 8 x Faith x 0.65', 'MA x 15 x Faith x 0.65', lambda l: ma('Summoner', l) * 8 * FAITH_F * CORE,
    lambda l: ma('Summoner', l) * 15 * FAITH_F * CORE, 'heal')
for nm, o, n in (('Potion', (20, 10), (25, 15)), ('Hi-Potion', (40, 20), (30, 18)), ('X-Potion', (80, 30), (40, 22))):
    add(nm, 'item', 'item', f'{o[0]} + {o[1]}% max HP', f'{n[0]} + {n[1]}% max HP', lambda l, o=o: o[0] + squire_hp(l) * o[1] / 100,
        lambda l, n=n: n[0] + squire_hp(l) * n[1] / 100, 'heal')
add('Seraph Song (HP)', 'Bard', 'heal', 'MA + 20', 'MA x 6', lambda l: ma('Bard', l) + 20, lambda l: ma('Bard', l) * 6, 'heal')

# uniques
for nm, yo, yn in (('Judgment Blade (area)', 3, 0), ('Cleansing Strike', 4, 3), ("Northswain's Strike", 3, 2), ('Hallowed Bolt (area)', 5, 1),
                   ('Divine Ruination (area)', 6, 1)):
    add(nm, 'Agrias', 'unique', f'PA x (WP + {yo})', f'PA x (WP + {yn}) x 0.65', lambda l, y=yo: pa('Agrias', l) * (WPU['Agrias'] + y),
        lambda l, y=yn: pa('Agrias', l) * (WPU['Agrias'] + y) * CORE)
add('Crush / Duskblade / Shadowblade', 'Meliadoul', 'unique', 'PA x WP', 'PA x WP x 0.65', lambda l: pa('Meliadoul', l) * WPU['Meliadoul'],
    lambda l: pa('Meliadoul', l) * WPU['Meliadoul'] * CORE)
dk = lambda l: pa('Dark Knight', l)
dk_hp = lambda l: hp_of(186, l)
add('Infernal Strike', 'Dark Knight', 'unique', 'PA x WP x 0.8', 'PA x WP x 0.65 (formula 47)', lambda l: dk(l) * WPU['Dark Knight'] * 0.8, lambda l: dk(l) * WPU['Dark Knight'] * CORE)
add('Crushing Blow', 'Dark Knight', 'unique', 'PA x (WP + 3) x 0.65', 'PA x (WP + 2) x 0.65', lambda l: dk(l) * (WPU['Dark Knight'] + 3) * CORE, lambda l: dk(l) * (WPU['Dark Knight'] + 2) * CORE)
add('Abyssal Blade (adjacent)', 'Dark Knight', 'unique', 'PA x (WP + 2) x 0.65', 'PA x (WP + 1) x 0.65', lambda l: dk(l) * (WPU['Dark Knight'] + 2) * CORE, lambda l: dk(l) * (WPU['Dark Knight'] + 1) * CORE)
add('Unholy Sacrifice', 'Dark Knight', 'unique', 'MA x (PA + 0.3 max HP / MA) x 0.65', 'same x 0.65 x 0.5',
    lambda l: (ma('Dark Knight', l) * dk(l) + 0.3 * dk_hp(l)) * CORE, lambda l: (ma('Dark Knight', l) * dk(l) + 0.3 * dk_hp(l)) * CORE * 0.5)
for nm, yo, yn in (('Braver', 8, 4), ('Cross Slash', 12, 6), ('Meteorain', 20, 8), ('Omnislash', 30, 9), ('Cherry Blossom', 42, 11)):
    add(nm, 'Cloud', 'unique', f'MA x {yo}', f'MA x {yn} x 0.65', lambda l, y=yo: ma('Cloud', l) * y, lambda l, y=yn: ma('Cloud', l) * y * CORE)
add('Ice / Fire / Thunder Breath', 'Reis', 'unique', 'MA x 12', 'MA x 5 x 0.65', lambda l: ma('Reis', l) * 12, lambda l: ma('Reis', l) * 5 * CORE)
add('Holy Breath', 'Reis', 'unique', 'MA x (MA + 20) / 2', 'MA x 10 x 0.65', lambda l: ma('Reis', l) * (ma('Reis', l) + 20) / 2,
    lambda l: ma('Reis', l) * 10 * CORE)
for nm, yo, yn in (('Celestial Void', 8, 9), ("Heaven's Wrath", 10, 10), ('Ashura (Heaven)', 11, 11), ('Adamantine Blade', 12, 11),
                   ('Maelstrom', 14, 12), ('Divinity', 22, 16)):
    add(nm, 'Heaven/Nether user', 'unique', f'MA x (MA + {yo}) / 2', f'MA x {yn} x 0.65',
        lambda l, y=yo: ma('Heaven/Nether user', l) * (ma('Heaven/Nether user', l) + y) / 2, lambda l, y=yn: ma('Heaven/Nether user', l) * y * CORE)
inv = (100 - 35) * (100 - FAITH) / 10000  # a 35-Faith caster against a 65-Faith target
for nm, y in (("Hell's Wrath", 34), ('Nether Ashura', 37), ('Nether Blade', 40), ('Nether Maelstrom', 46), ('Corporeal Void', 27), ('Impiety', 75)):
    add(nm, 'Heaven/Nether user', 'unique', f'MA x {y} x inverse Faith', 'same x 0.65', lambda l, y=y: ma('Heaven/Nether user', l) * y * inv,
        lambda l, y=y: ma('Heaven/Nether user', l) * y * inv * CORE)

# monsters
for nm, yo, yn in (('Destroy', 10, 5), ('Compress', 12, 6), ('Pulverize', 16, 8)):
    add(nm, 'Construct', 'monster', f'PA x {yo}', f'PA x {yn} x 0.65', lambda l, y=yo: pa('Construct', l) * y, lambda l, y=yn: pa('Construct', l) * y * CORE)
add('Cat Scratch (average)', 'Monster (rough)', 'monster', 'PA x 1..8', 'PA x 1..8 x 0.65', lambda l: pa('Monster', l) * 4.5, lambda l: pa('Monster', l) * 4.5 * CORE)
add('Tail Sweep (average)', 'Monster (rough)', 'monster', 'PA x 1..15', 'PA x 1..15 x 0.65', lambda l: pa('Monster', l) * 8, lambda l: pa('Monster', l) * 8 * CORE)
add('Spin Punch / Bomblet / Heave', 'Monster (rough)', 'monster', 'PA x (PA + Y) / 2', 'same x 0.65', lambda l: pa('Monster', l) * (pa('Monster', l) + 1) / 2,
    lambda l: pa('Monster', l) * (pa('Monster', l) + 1) / 2 * CORE)
add('Tri-Flame', 'Hydra line', 'monster', 'MA x (MA + 24) / 2', 'MA x 9 x 0.65', lambda l: ma('Hydra line', l) * (ma('Hydra line', l) + 24) / 2,
    lambda l: ma('Hydra line', l) * 9 * CORE)
add('Tri-Thunder', 'Hydra line', 'monster', 'MA x (MA + 12) / 2', 'MA x 6 x 0.65', lambda l: ma('Hydra line', l) * (ma('Hydra line', l) + 12) / 2,
    lambda l: ma('Hydra line', l) * 6 * CORE)

# N2 (2026-12-30): Aim / Charge, Throw, bombs (research/aim_throw.md)
add('Attack (bow)', 'Archer', 'physical', 'PA x 4 x 0.65', 'same (AT1: kept)', lambda l: pa('Archer', l) * 4 * CORE, lambda l: pa('Archer', l) * 4 * CORE)
add('Charge +10 (bow)', 'Archer', 'physical', '(PA + 10) x 4 x 0.65', 'PA x 2 x 4 x 0.65 (+10%/point)',
    lambda l: (pa('Archer', l) + 10) * 4 * CORE, lambda l: pa('Archer', l) * 2 * 4 * CORE)
add('Throw shuriken (WP 6)', 'Ninja', 'physical', 'PA x 6 x 0.65', 'same', lambda l: pa('Ninja', l) * 6 * CORE, lambda l: pa('Ninja', l) * 6 * CORE)
def bomb_stat(l): return stat(6, 40, 95, l)  # ThrowAim.BombStat: PA of a 95% unit at that level, whoever throws
for u in ('Ninja', 'Chemist'):
    add('Throw bomb (WP 6)', u, 'physical', 'PA x 6 x 0.65', 'level stat x 6 x 0.65 (AT3)', lambda l, u=u: pa(u, l) * 6 * CORE, lambda l: bomb_stat(l) * 6 * CORE)

# N3 monster pass (2026-12-30, research/monster_pass.md): real monster stats (spawn raw PA / MA 5.5, HP 121.5, the job's own C
# and M%, Brave 60). Old = before N3 (fist power 3, the 2.4 PA cut); new = built (M1 PA x1.335 / MA x1.092, natural power
# 5.5; M4b physical specials 1.3 attacks; M4 monster MA skills MA x 5.5 x 1.0 / 1.5).
MON = {'Goblin': (37, 92, 123, 25, 85, 95), 'Red Panther': (39, 89, 119, 37, 91, 114), 'Skeleton': (36, 92, 123, 25, 90, 98),
       'Behemoth': (35, 79, 111, 27, 105, 111), 'Red Dragon': (35, 82, 111, 26, 100, 109)}
def mpa(m, l, new=False): return stat(5.5, MON[m][0], MON[m][2 if new else 1], l)
def mma(m, l, new=False): return stat(5.5, MON[m][3], MON[m][5 if new else 4], l)
def mxa(m, l, new): return max(1, int(mpa(m, l, new) * 190 * (55 if new else 30) / 4000))
def mattack(m, l, new=False): return mxa(m, l, new) * 2 * CORE
for m in MON:
    add('Attack (monster)', m, 'monster', 'PA x (Brave+130)/200 x 3 x 0.65', 'M1: PA ~110% of a human, power 5.5', lambda l, m=m: mattack(m, l), lambda l, m=m: mattack(m, l, True))
add('Cat Scratch (average)', 'Red Panther', 'monster', 'PA x 1..8 x 0.65', 'M4b: 1.3 x the attack', lambda l: mpa('Red Panther', l) * 4.5 * CORE, lambda l: mxa('Red Panther', l, True) * 13 // 10 * 2 * CORE)
add('Water Anima', 'Skeleton', 'monster', 'MA x 2 x 0.65', 'M4: MA x 5.5', lambda l: mma('Skeleton', l) * 2 * CORE, lambda l: mma('Skeleton', l, True) * 5.5 * CORE)
add('Gigaflare', 'Behemoth', 'monster', 'MA x 11 x 0.65', 'M4: MA x 5.5 x 1.5', lambda l: mma('Behemoth', l) * 11 * CORE, lambda l: mma('Behemoth', l, True) * 8.25 * CORE)
add('Fire Breath', 'Red Dragon', 'monster', 'MA x 8 x 0.65', 'M4: MA x 5.5 x 1.5', lambda l: mma('Red Dragon', l) * 8 * CORE, lambda l: mma('Red Dragon', l, True) * 8.25 * CORE)

# knives WP 4 -> 3 (Regabond 2026-12-30: partly utility); Ninja Throw of a knife uses the same WP
add('Attack (knife)', 'Thief', 'physical', 'PA x 4 x 0.65', 'PA x 3 x 0.65', lambda l: pa('Thief', l) * 4 * CORE, lambda l: pa('Thief', l) * 3 * CORE)
add('Throw (knife)', 'Ninja', 'physical', 'PA x 4 x 0.65', 'PA x 3 x 0.65', lambda l: pa('Ninja', l) * 4 * CORE, lambda l: pa('Ninja', l) * 3 * CORE)

# traps (Steel Needle: max HP / 5, unchanged; the status traps have no damage curve - see research/formula_map.md)
add('Steel Needle (trap)', 'map trap', 'trap', 'max HP / 5', 'same', lambda l: squire_hp(l) / 5, lambda l: squire_hp(l) / 5)


def main():
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, 'formula_curves.csv'), 'w', newline='', encoding='utf-8') as f:
        w = csv.writer(f)
        w.writerow(['ability', 'user', 'category', 'kind', 'formula_old', 'formula_new', 'level', 'old', 'new', 'target_hp',
                    'old_hits', 'new_hits', 'normal_attack', 'old_ratio_vs_attack', 'new_ratio_vs_attack'])
        for nm, u, cat, fo, fn, old, new, kind in ROWS:
            for l in LEVELS:
                hp = squire_hp(l); o, n = old(l), new(l); atk = attack('Squire', l)
                hit = hp / 6  # one "hit" of the 6-hit pacing
                oh = (o / hit) if kind == 'heal' else (hp / o)
                nh = (n / hit) if kind == 'heal' else (hp / n)
                w.writerow([nm, u, cat, kind, fo, fn, l, round(o, 1), round(n, 1), round(hp, 1), round(oh, 2), round(nh, 2),
                            round(atk, 1), round(o / atk, 2), round(n / atk, 2)])
    print('| Ability | User | Old -> new | Lv30 old / new | Lv50 old / new |')
    print('|---|---|---|---|---|')
    for nm, u, cat, fo, fn, old, new, kind in ROWS:
        print(f'| {nm} | {u} | {fo} -> {fn} | {old(30):.0f} / {new(30):.0f} | {old(50):.0f} / {new(50):.0f} |')


if __name__ == '__main__':
    main()
