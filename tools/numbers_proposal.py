"""Proposed from-scratch numbers on custom formulas (Regabond, 2026-12-28: "if we can make our own formulas for
everything, that opens things up"; research/custom_formulas.md): gear gives options, not progression; a typical attack against a
same-level target KOs a Knight in about 8 hits, a Squire in 6, a Black Mage in 4, at every level.

Levers (all allowed: the mod is unreleased and Regabond restarts):
- Base stats and growth: humans spawn with HP base HP_BASE and PA/MA base STAT_BASE; HP grows with growth HP_GROWTH,
  PA and MA with STAT_GROWTH (Speed unchanged). HP and PA then grow at nearly the same rate, so hits-to-kill stay
  flat over the levels; the slightly faster HP growth makes up for armor HP being flat.
- Job HP multipliers fitted to the 8 / 6 / 4 targets with each job's typical armor; the other jobs placed between
  those three by their current multipliers (their relative order is kept).
- One baseline WP per weapon family, fitted so the family's natural user deals the reference attack
  (PA of a multiplier-100 job x REF_WP), then +-10% per item for its role.
- Armor: one baseline HP per slot kind, +-10% per item for its role. No chapter tiers.

Used by tools/numbers_sheet.py (which writes the workbook). Nothing here changes the mod.
"""
import re

HP_BASE, STAT_BASE, HP_GROWTH, STAT_GROWTH, REF_WP = 65, 6, 30, 40, 6
SCALE = 0.65          # global damage scale (custom formulas): HP drops by the same factor, leaving room under 999
BRAVE_ADD = 130       # Brave weapons: x (Brave + 130) / 200 -> x1.0 at Brave 70, -10% / +10% at Brave 50 / 90
SPEED_ADD, SPEED_DIV = 24, 32   # Speed weapons: PA x (Speed + 24) / 32
GUN_BASE, GUN_PER_LV = 5, 0.15  # guns: 5 + 0.15 x Lv in place of PA
# One damage core: damage = 0.65 x Stat x Power x Spread. Spread is a true random roll from the game's own RNG
# (Battle_Rand15), average 1.0; the preview and the AI get the average because the RNG is fixed at its midpoint then.
SPREAD = {'default': (90, 110), 'Flail': (60, 140), 'Bag': (60, 140)}
# Axes (Regabond, 2026-12-28, DECIDED): no roll; their niche is the cleave (front tile + both sides, allies too).
# WP 7, main target at full damage, the side tiles at AXE_SIDE of it.
AXE_SIDE = 0.5
LV = (10, 25, 40, 50)
CHECK = (1, 10, 25, 40, 50, 70, 99)
TARGETS = {'Knight': 8, 'Squire': 6, 'Black Mage': 4}
ANCHOR = {'Knight': 76, 'Squire': 74, 'Black Mage': 80}
# Armor baselines (flat, every chapter). Shields give evasion, no HP.
ARMOR_BASE = {'Armor': 36, 'Helmet': 16, 'Clothing': 23, 'Hat': 10, 'HairAdornment': 10, 'Robe': 16}
TYPICAL = {'Knight': ('Armor', 'Helmet'), 'Squire': ('Clothing', 'Hat'), 'Black Mage': ('Robe', 'Hat')}
# DRAFT grouping (Regabond, 2026-12-28; his to adjust): offensive families hit the 8 / 6 / 4 targets; utility/defense
# families hit for about 65% of that on purpose and carry a benefit instead.
UTILITY_SHARE = 0.65
ROD_HIT_SHARE, CANTRIP_POWER = 0.25, 0.75   # rods: the hit, and the cantrip as a share of a tier-1 spell
UTILITY = {
    'Rod': 'Cantrip (Regabond, 2026-12-28): the hit is a flat 1 and every Attack casts the lowest tier of its element spell (always). All its damage is the cantrip (see the rod cantrip tab)',
    'Staff': 'MA +1..2 and MP +10..20; heals or buffs on hit (Healing Staff heals, others Protect/Shell/Regen procs)',
    'Pole': 'Reach 2 (hit over a front line); MA-based damage; Faith/MA status procs',
    'Book': 'Range 3, MA-based damage; magic evasion +10..15; status procs (Silence, Slow...)',
    'Instrument': 'Range 3 that ignores height; MA +1..2 for the Bard; song-friendly status procs',
    'Cloth': 'Physical + magic evasion +15..20 (parry); range 2; charm/stop procs',
    'Bag': 'Evasion +10 or HP/MP +20; item-style effects (Potion/Ether on hit, Poison, Slow)',
}
SPELLS = {'Fire': (18, 1.0), 'Fira': (23, 1.5), 'Firaga': (31, 2.0)}   # live Y (x1.3), proposed tier factor
FAITH = 65
# ---- Regabond's review, 2026-12-28 (13:55): whole-number WP; knives WP 3 or 4 (+1 Speed and Poison make up for it);
# knight swords two-handed only (about 1-hand + Doublehand, a bit higher); ninja blades WP 3; Dual Wield takes a
# per-hit penalty; crossbows shorter range / more power / level scaling like guns; bows longer range / less power;
# ranged hits softer than melee; Speed out of the damage formulas.
DW_PENALTY = 0.8            # per hit with Dual Wield (0.75 also modelled)
TWO_HAND_BONUS = 1.6        # knight swords: one-hand sword x 1.5 (Doublehand) x about 1.07
RANGED_SHARE = {'Gun': 0.85, 'Crossbow': 0.9, 'Bow': 0.8}   # of the melee reference
RANGES = {'Crossbow': '3 (now 4)', 'Bow': '5 plus the arc height bonus (now 5); longbows 6', 'Gun': '7 (now 8)'}
FIXED_WP = {'NinjaBlade': 3}
KNIFE_OPTIONS = (3, 4)
CB_BASE, CB_PER_LV = 5, 0.15   # crossbows: like guns, 5 + 0.15 x Lv in place of PA
# Evasion (research/equipment_audit.md P3; the game's rules): class evasion from the front only, shields front and
# sides, the accessory slot (mantles + our item evasion) from every side, weapon parry front only and only with Parry
# (Knights have it innate). Each layer rolls separately. Our job table: class evasion Knight 30, Squire 25, Black Mage 20.
# On-level gear for the "options" set (proposed flat): shield 25 phys / 5 magic, clothing 8 phys, robe 10 magic,
# a common knight sword's parry 10. Facing mix of incoming attacks (assumed): front 50%, side 30%, back 20%.
EVA = {  # class, shield (phys, magic), accessory slot (phys, magic), parry
    'Knight': dict(cev=30, sh=(25, 5), acc=(0, 0), parry=10),
    'Squire': dict(cev=25, sh=(0, 0), acc=(8, 0), parry=0),
    'Black Mage': dict(cev=20, sh=(0, 0), acc=(0, 10), parry=0),
}
FACING = {'front': 0.5, 'side': 0.3, 'back': 0.2}
# Spell target (dropped 2026-12-28 for option A; kept for the B/C comparison rows): a tier-1 single-target spell at average Faith takes about
# Knight 5 / Squire 4 / Black Mage 3 casts. One flat Y can't do that (it keeps the 8:6:4 HP ratio), so the proposal is
# Y plus a share of the target's max HP per cast (SPELL_PCT), both scaled by the tier factor.
SPELL_CASTS = {'Knight': 5, 'Squire': 4, 'Black Mage': 3}
SHELL = 2 / 3


def run(N):
    P, E = N.P, N.E

    def st(base, mult, g, L):
        return P.grow(base, g, L) * mult // 1638400

    def ref(L):
        return st(STAT_BASE, 100, STAT_GROWTH, L) * REF_WP * SCALE

    def npa(j, L): return max(1, st(STAT_BASE, P.job(j)['PAMultiplier'], STAT_GROWTH, L))
    def nma(j, L): return max(1, st(STAT_BASE, P.job(j)['MAMultiplier'], STAT_GROWTH, L))
    def nsp(j, L): return P.sp(j, L)                      # Speed unchanged

    typ_armor = {t: sum(ARMOR_BASE[c] for c in TYPICAL[t]) for t in TARGETS}

    # ---- job HP multipliers for the three anchors (the byte limit is 255)
    mult = {}
    for t, goal in TARGETS.items():
        best = None
        for m in range(20, 256):
            e = max(abs((st(HP_BASE, m, HP_GROWTH, L) + typ_armor[t]) / ref(L) - goal) / goal for L in LV)
            if best is None or e < best[0]: best = (e, m)
        mult[t] = best[1]
    cur = {t: P.job(ANCHOR[t])['HPMultiplier'] for t in TARGETS}
    pts = sorted((cur[t], mult[t]) for t in TARGETS)

    def map_mult(c):
        (x0, y0), (x1, y1), (x2, y2) = pts
        if c <= x1: y = y0 + (c - x0) * (y1 - y0) / (x1 - x0)
        else: y = y1 + (c - x1) * (y2 - y1) / (x2 - x1)
        return int(max(20, min(255, round(y))))

    def hp(t, L): return st(HP_BASE, mult[t], HP_GROWTH, L) + typ_armor[t]

    # ---- jobs
    jobs = []
    for jid in range(74, 93):
        j = P.job(jid); name = E.JOBN[jid]
        anchor = next((t for t, a in ANCHOR.items() if a == jid), None)
        m = mult[anchor] if anchor else map_mult(j['HPMultiplier'])
        eq = P.JOBS[jid].get('EquippableItems', '')
        body = next((c for c in ('Armor', 'Clothing', 'Robe') if c in eq), None)
        head = next((c for c in ('Helmet', 'Hat', 'HairAdornment') if c in eq), None)
        arm = (ARMOR_BASE.get(body, 0) if body else 0) + (ARMOR_BASE.get(head, 0) if head else 0)
        row = {'Id': jid, 'Job': name, 'HP mult now': j['HPMultiplier'], 'HP mult proposed': m, 'HP growth now': j['HPGrowth'],
               'HP growth proposed': HP_GROWTH, 'PA mult': j['PAMultiplier'], 'MA mult': j['MAMultiplier'],
               'PA/MA growth now': f"{j['PAGrowth']}/{j['MAGrowth']}", 'PA/MA growth proposed': STAT_GROWTH,
               'Typical armor': f"{body or '-'} + {head or '-'} = {arm} HP"}
        for L in CHECK:
            bare = st(HP_BASE, m, HP_GROWTH, L)
            row[f'HP Lv{L}'] = bare + arm
            row[f'HP Lv{L} now'] = P.hp(30, j['HPMultiplier'], j['HPGrowth'], L)
            row[f'PA/MA/Sp Lv{L}'] = f'{npa(jid, L)}/{nma(jid, L)}/{nsp(jid, L)}'
            row[f'Hits Lv{L}'] = round((bare + arm) / ref(L), 1)
        jobs.append(row)

    # ---- weapon families
    def per_hit_unit(cat, uid, L, wp=1, item=None, dw=DW_PENALTY):
        pa, ma, sp = npa(uid, L), nma(uid, L), nsp(uid, L)
        if item in N.SPELLBLADES: x = (pa + ma) / 2
        elif cat == 'Gun' or item in N.MAGIC_GUNS: x = GUN_BASE + GUN_PER_LV * L
        elif cat == 'Crossbow': x = CB_BASE + CB_PER_LV * L
        elif cat in ('Knife', 'NinjaBlade', 'Bow'): x = pa      # Speed out of damage (Regabond 2026-12-28)
        elif cat in ('KnightSword', 'Katana', 'FellSword'): x = pa * (70 + BRAVE_ADD) / 200
        elif cat in ('Staff', 'Pole'): x = ma
        elif cat in ('Instrument', 'Book', 'Cloth'): x = (pa + ma) / 2
        else: x = pa
        d = x * wp * SCALE
        if uid == N.THIEF and cat == 'Knife': d *= 4 / 3
        if cat == 'Katana': d *= 1.5
        if cat == 'NinjaBlade': d *= 2 * dw
        return d

    fams = {}
    for r in N.weapons:
        fams.setdefault(r['cat'], []).append(r)
    FAM = []
    base_wp = {}
    for cat, items in fams.items():
        uid = E.USER[cat]
        share = ROD_HIT_SHARE if cat == 'Rod' else UTILITY_SHARE if cat in UTILITY else RANGED_SHARE.get(cat, 1.0)
        ideal = [ref(L) * share / per_hit_unit(cat, uid, L) for L in LV]
        w = sum(ideal) / len(ideal)
        W = max(1, round(w))              # whole numbers (Regabond 2026-12-28)
        W = FIXED_WP.get(cat, W)
        base_wp[cat] = W
        row = {'Family': cat, 'Group (draft)': 'Utility/defense' if cat in UTILITY else 'Offensive', 'Proposed benefit': UTILITY.get(cat, ''), 'Natural user': E.JOBN[uid], 'Spread': '{}-{}%'.format(*SPREAD.get(cat, SPREAD['default'])), 'Share of reference': share, 'Ideal WP': round(w, 2),
               'Baseline WP': W, 'WP now (range)': f"{min(i['wp'] for i in items)}-{max(i['wp'] for i in items)}"}
        for L in LV:
            d = per_hit_unit(cat, uid, L, W)
            row[f'Dmg Lv{L}'] = round(d)
            row[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS:
                row[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
        if cat == 'Axe':
            row['Cleave'] = f'main target 100%, side tiles {AXE_SIDE:.0%}; one swing on 3 enemies = {1 + 2 * AXE_SIDE:.0%} of a sword swing ({round(per_hit_unit(cat, uid, 25, W) * (1 + 2 * AXE_SIDE))} at Lv25), on 2 = {1 + AXE_SIDE:.0%}'
        drift = per_hit_unit(cat, uid, 50, W) / ref(50) / (per_hit_unit(cat, uid, 10, W) / ref(10))
        row['Lv50 vs Lv10 drift'] = f'{drift - 1:+.0%}'
        FAM.append(row)

    sw = next(f for f in FAM if f['Family'] == 'Sword')['Baseline WP']
    ks = next((f for f in FAM if f['Family'] == 'KnightSword'), None)
    if ks:
        W = round(sw * TWO_HAND_BONUS); base_wp['KnightSword'] = W
        ks['Baseline WP'] = W; ks['Ideal WP'] = round(sw * TWO_HAND_BONUS, 2); ks['Proposed benefit'] = 'Two-handed only (no shield, no Dual Wield, no Doublehand on top): about a sword with Doublehand, a little higher'
        for L in LV:
            d = per_hit_unit('KnightSword', E.USER['KnightSword'], L, W) * 70 / (70)  # Brave rule kept
            ks[f'Dmg Lv{L}'] = round(d); ks[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS: ks[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
    # knives: both options, with +1 Speed (turns) noted
    KNIFE = []
    for wpk in KNIFE_OPTIONS:
        row = {'Knife WP': wpk}
        for L in LV:
            d = per_hit_unit('Knife', E.USER['Knife'], L, wpk)
            row[f'Dmg Lv{L}'] = round(d); row[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS: row[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
        sp25 = nsp(E.USER['Knife'], 25)
        row['With +1 Speed (Lv25)'] = f"{(sp25 + 1) / sp25:.0%} turns -> {d / ref(L) * (sp25 + 1) / sp25:.0%} of reference per tick"
        KNIFE.append(row)
    # Dual Wield penalty: ninja blades at WP 3, both penalties
    DW = []
    for pen in (1.0, 0.8, 0.75):
        row = {'Dual Wield per hit': f'{pen:.0%}', 'Ninja blade WP': base_wp.get('NinjaBlade')}
        for L in LV:
            d = per_hit_unit('NinjaBlade', E.USER['NinjaBlade'], L, base_wp['NinjaBlade'], dw=pen)
            row[f'Two hits Lv{L}'] = round(d); row[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS: row[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
        DW.append(row)

    # Monk fists: PA x (Brave + 130) / 200 x fist power, Brawler folded into the fist power for the Monk
    fp = sum(ref(L) / (npa(78, L) * (70 + BRAVE_ADD) / 200 * SCALE) for L in LV) / len(LV)
    FP = round(fp * 2) / 2
    m = {'Family': 'Fists', 'Group (draft)': 'Offensive', 'Proposed benefit': '', 'Natural user': 'Monk', 'Share of reference': 1.0,
         'Baseline WP': f'fist power {FP}', 'WP now (range)': '-', 'Ideal WP': round(fp, 2)}
    for L in LV:
        d = npa(78, L) * (70 + BRAVE_ADD) / 200 * FP * SCALE
        m[f'Dmg Lv{L}'] = round(d); m[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
        for t in TARGETS: m[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
    m['Lv50 vs Lv10 drift'] = f"{(npa(78, 50) / ref(50)) / (npa(78, 10) / ref(10)) - 1:+.0%}"
    FAM.append(m)

    # ---- items: baseline x role factor
    legendary = set()
    try:
        import item_tiers as IT
        legendary = set(IT.LEGENDARY_UNSOLD)
    except Exception:
        pass

    def factor(r, featured):
        f = 0.9 if featured else 1.1
        if r['source'] == 'WotL' or r['name'] in legendary: f = min(1.1, f + 0.1)
        return f

    WITEMS = []
    for cat, items in fams.items():
        for r in items:
            feat = bool(r.get('proc')) or bool(r.get('bonus')) or (r.get('element') not in (None, '', 'None')) or (r.get('wev') or 0) >= 30
            f = factor(r, feat)
            wp = base_wp[cat]   # whole number; the role factor is a hidden power % in the core (Weapons.txt)
            WITEMS.append({'Family': cat, 'Id': r['id'], 'Name': r['name'], 'Chapter': r['chapter'], 'WP now': r['wp'],
                           'WP proposed': wp, 'Power % (core)': f'{f:.0%}', 'Role factor': f, 'Why': ('has an effect: ' if feat else 'plain: ') +
                           '; '.join(x for x in (r.get('proc'), r.get('bonus'),
                                                 f"element {r['element']}" if r.get('element') not in (None, '', 'None') else '',
                                                 f"parry {r['wev']}" if (r.get('wev') or 0) >= 30 else '') if x),
                           'Hits now (tier)': next((w['Hits at tier'] for w in N.WROWS if w.get('Id') == r['id']), None),
                           'Hits proposed Lv25 (avg)': round(sum(hp(t, 25) for t in TARGETS) / 3 / per_hit_unit(cat, E.USER[cat], 25, wp * f, r['id']), 1)})
    AITEMS = []
    for r in E.rows:
        if r.get('kind') not in ('Head', 'Body'): continue
        b = ARMOR_BASE.get(r['cat'])
        if b is None: continue
        feat = bool(r.get('bonus')) or bool(r.get('pev')) or bool(r.get('mev')) or bool(r.get('mpb'))
        f = factor(r, feat)
        AITEMS.append({'Id': r['id'], 'Name': r['name'], 'Category': r['cat'], 'Chapter': r['chapter'], 'HP now': r.get('hpb'),
                       'HP proposed': round(b * f), 'MP now': r.get('mpb'), 'Role factor': f,
                       'Why': ('has an effect: ' if feat else 'plain: ') + (r.get('bonus') or '') +
                       (f"; MP {r['mpb']}" if r.get('mpb') else '') + (f"; evasion {r.get('pev')}/{r.get('mev')}" if r.get('pev') or r.get('mev') else '')})

    # ---- magic (Black Mage, Magick Boost x4/3, both Faiths 65)
    MAG = []
    y_ref = sum(ref(L) / (nma(80, L) * FAITH / 100 * FAITH / 100 * 4 / 3 * SCALE) for L in LV) / len(LV)
    Y1 = round(y_ref)
    for s, (y, tier) in SPELLS.items():
        yp = round(Y1 * tier)
        row = {'Spell': s, 'Y now': y, 'Y proposed': yp, 'Tier factor': tier}
        for L in LV:
            d = nma(80, L) * yp * FAITH / 100 * FAITH / 100 * 4 / 3 * SCALE
            row[f'Dmg Lv{L}'] = round(d); row[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS: row[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
        MAG.append(row)

    # ---- rod cantrip (Regabond, 2026-12-28: always casts, lowest tier only; the rod's own hit is a flat 1)
    unit_spell = lambda L, tf=FAITH: nma(80, L) * FAITH / 100 * tf / 100 * 4 / 3 * SCALE   # damage per point of Y
    CY_FULL = round(sum((ref(L) - 1) / unit_spell(L) for L in LV) / len(LV))
    CY_UTIL = round(sum((ref(L) * UTILITY_SHARE - 1) / unit_spell(L) for L in LV) / len(LV))
    CY = CY_FULL   # DECIDED (Regabond, 2026-12-28): about a real tier-1 spell on one target
    ROD = []
    for budget, cy in (('one typical attack (decided)', CY_FULL),):
        for L in LV:
            for tf, label in ((FAITH, 'Faith 65 target'), (80, 'Faith 80 target')):
                cant = unit_spell(L, tf) * cy
                fire = unit_spell(L, tf) * Y1
                row = {'Budget': budget, 'Cantrip Y': cy, 'Level': L, 'Target Faith': label, 'Rod hit': 1, 'Cantrip': round(cant),
                       'Rod Attack total': round(1 + cant), 'vs typical attack': f'{(1 + cant) / ref(L):.0%}',
                       'Black Mage casting Fire (Y %d)' % Y1: round(fire)}
                for t in TARGETS: row[f'{t} hits (rod)'] = round(hp(t, L) / (1 + cant), 1)
                ROD.append(row)

    # ---- evasion: attempts to land the target hits
    def hit_chance(t, side, magic=False):
        e = EVA[t]; k = 1 if magic else 0
        c = 1.0
        if side == 'front' and not magic: c *= 1 - e['cev'] / 100
        if side in ('front', 'side'): c *= 1 - e['sh'][k] / 100
        c *= 1 - e['acc'][k] / 100
        if side == 'front' and not magic: c *= 1 - e['parry'] / 100
        return c
    def mix(t, magic=False): return sum(w * hit_chance(t, f, magic) for f, w in FACING.items())
    EVAROWS = []
    for t, goal in TARGETS.items():
        row = {'Target': t, 'Hits to KO (landed)': goal}
        for f in FACING: row[f'Hit chance {f}'] = f'{hit_chance(t, f):.0%}'
        row['Hit chance (mix 50/30/20)'] = f'{mix(t):.0%}'
        row['Attempts (mix)'] = round(goal / mix(t), 1); row['Attempts (all from front)'] = round(goal / hit_chance(t, 'front'), 1)
        row['Gear'] = f"class {EVA[t]['cev']}, shield {EVA[t]['sh'][0]}/{EVA[t]['sh'][1]}, item ev {EVA[t]['acc'][0]}/{EVA[t]['acc'][1]}, parry {EVA[t]['parry']}"
        EVAROWS.append(row)

    # ---- spell options (Regabond, 2026-12-28: no scaling on target HP). DECIDED: option A (spells' edge is skipping Parry/evasion).
    # A: one Y (the 8:6:4 HP ratio stays); B: a job magic-resistance multiplier to reach 5/4/3 (Squire = 1);
    # C: a higher Y so a Knight falls in 5 casts.
    avg = lambda f: sum(f(L) for L in LV) / len(LV)
    YA = Y1
    YB = round(avg(lambda L: hp('Squire', L) / SPELL_CASTS['Squire'] / unit_spell(L)))
    RES = {t: round(avg(lambda L, t=t: hp(t, L) / SPELL_CASTS[t] / (unit_spell(L) * YB)), 2) for t in TARGETS}
    YC = round(avg(lambda L: hp('Knight', L) / SPELL_CASTS['Knight'] / unit_spell(L)))
    SPELLT = []
    for opt, y, res, note in (('A', YA, {t: 1 for t in TARGETS}, 'one Y, ratio kept'),
                              ('B', YB, RES, 'job magic damage taken: ' + ', '.join(f'{t} x{v}' for t, v in RES.items())),
                              ('C', YC, {t: 1 for t in TARGETS}, 'higher Y (Knight 5 casts)')):
        for L in LV:
            row = {'Option': opt, 'How': note, 'Tier-1 Y': y, 'Level': L}
            for t in TARGETS:
                d = unit_spell(L) * y * res[t]
                row[f'{t} dmg'] = round(d); row[f'{t} casts'] = round(hp(t, L) / d, 1)
                row[f'{t} casts (Shell)'] = round(hp(t, L) / (d * SHELL), 1)
            for t in TARGETS: row[f'{t} physical attempts'] = round(TARGETS[t] / mix(t), 1)
            row['Rod cantrip Y (8/9 of tier 1)'] = round(y * CY / Y1)
            SPELLT.append(row)
    SPELL_PCT = 0; SY1 = Y1

    # ---- rod cantrip: flat, no target-HP part (Regabond 2026-12-28 dropped the max-HP idea). Not decided; under
    # option B or C it scales with the tier-1 Y (CY/Y1 of it). Rows below are option A.
    ROD_PCT = 0
    ROD = []
    for L in LV:
        for tf, label in ((FAITH, 'Faith 65 target'), (80, 'Faith 80 target')):
            row = {'Level': L, 'Target Faith': label, 'Cantrip Y (option A)': CY, 'Rod hit': 1}
            for t in TARGETS:
                d = 1 + unit_spell(L, tf) * CY
                row[f'{t} dmg'] = round(d); row[f'{t} swings'] = round(hp(t, L) / d, 1)
                row[f'{t} physical attempts'] = round(TARGETS[t] / mix(t), 1)
            ROD.append(row)

    TGT = [{'Level': L, 'Reference attack': round(ref(L), 1), **{f'{t} HP': hp(t, L) for t in TARGETS},
            **{f'{t} hits': round(hp(t, L) / ref(L), 1) for t in TARGETS}} for L in CHECK]

    PARAMS = [
        ('Human spawn HP base', '30', str(HP_BASE)), ('Human spawn PA / MA base', '4 / 3', f'{STAT_BASE} / {STAT_BASE}'),
        ('HP growth (all jobs)', '11', str(HP_GROWTH)), ('PA / MA growth (all jobs)', '50 / 50', f'{STAT_GROWTH} / {STAT_GROWTH}'),
        ('Speed', 'base 6, growth 100', 'unchanged'),
        ('Damage scale (every damage formula)', '1', str(SCALE)),
        ('Reference attack', '-', f'PA of a multiplier-100 job x {REF_WP} x {SCALE}'),
        ('Knight / Squire / Black Mage HP mult', f"{cur['Knight']} / {cur['Squire']} / {cur['Black Mage']}",
         f"{mult['Knight']} / {mult['Squire']} / {mult['Black Mage']}"),
        ('Armor baselines (HP)', 'tiers by chapter', ', '.join(f'{k} {v}' for k, v in ARMOR_BASE.items()) + '; shields 0'),
        ('Item variation', 'chapter tiers', 'plain x1.1, with an effect x0.9, Legendary +0.1 (at most x1.1); WP in half steps'),
        ('Tier-1 / 2 / 3 spell Y (Black Mage)', '18 / 23 / 31', f'{Y1} / {round(Y1 * 1.5)} / {round(Y1 * 2)}'),
    ]
    FORMULAS = [
        ('THE CORE (every damage and every heal)', 'result = round(0.65 x Stat x Power x Spread), clamp 999'),
        ('Axe cleave (DECIDED)', f'WP 7; main target 100%, the two side tiles {AXE_SIDE:.0%} each (allies too): 3 enemies = {1 + 2 * AXE_SIDE:.0%} of a single hit'),
        ('Spread', 'a random 90-110% (flails and bags 60-140%), from the game RNG; the preview and the AI use the average (100%)'),
        ('Power', 'weapon attacks: the weapon WP (half steps); spells and heals: the ability Y; fists: 4.5'),
        ('Stat: swords, spears, crossbows, rods, axes, flails, bags', 'PA'),
        ('Stat: knight swords, katanas, fell swords, fists', 'PA x (Brave + 130) / 200   (Brave 50: -10%, 70: x1, 90: +10%)'),
        ('Stat: knives, bows, ninja blades', 'PA x (Speed + 24) / 32   (each Speed point about +3%)'),
        ('Stat: staves, poles', 'MA'),
        ('Stat: books, instruments, cloths', '(PA + MA) / 2'),
        ('Stat: guns', '5 + 0.15 x Lv'),
        ('Stat: spells and heals', 'MA x CasterFaith/100 x TargetFaith/100'),
        ('Rod cantrip (DECIDED: always casts, lowest tier)', f'the rod hit is a flat 1; every rod Attack also casts its element tier-1 spell with the normal spell rules (MA x both Faiths, Magick Boost, element boosts): cantrip Y {CY_FULL} (DECIDED; about a real tier-1 spell on one target)'),
        ('Spell / heal Y by tier', f'tier 1 = {Y1}, tier 2 = {round(Y1 * 1.5)}, tier 3 = {round(Y1 * 2)}; Cure about 1.2 x tier-1'),
        ('Kept from the game', 'Doublehand x1.5, Dual Wield two hits, Attack Boost / Magick Boost x4/3, Protect/Shell x2/3, zodiac, critical, elements'),
        ('HP', 'max HP = job HP (base 65, growth 30, job multiplier) + armor HP (flat)'),
    ]
    FIGHTS = [
        'Preview: the game fixes its RNG at the midpoint while it previews or the AI plans (Battle_Rand15 returns 16384 of 32768), so the spread shows its average there. A range (e.g. 45-55) needs our own preview text: a later, optional UI piece.',
        'Integer PA still steps (a PA 7 -> 8 step is +14%), so per-level hits wobble by about +-0.5; WP half steps fix the item side only.',
        'Thief Attack Boost (x4/3) is folded into the knife baseline, so a non-Thief with a knife lands about 25% under the reference.',
        'Ninja Dual Wield: the baseline is per blade (two hits per attack); one blade in one hand is half an attack.',
        'Rods (cantrip, always casts): the hit is 1, the cantrip carries the damage, so Faith on both sides swings rods like spells (Faith 80 target: about +20%).',
        'Faith stays vanilla (Faith 65 vs 65 = x0.42); high-Faith mages still hit much harder with spells and take more from them.',
    ]
    OPEN = [
        ('Early items slightly weaker?', 'DECIDED (Regabond, 2026-12-28): no, the same baseline as later items for now.'),
        ('Legendary items: stronger or just unique?', 'DECIDED (Regabond, 2026-12-28): unique effect plus at most +10% (a featured Legendary lands at the baseline).'),
        ('How magic fits', f'Black Mage tier-1 spell = one typical attack (Y {Y1}); tier 2 x1.5, tier 3 x2 with longer charge. Magic evasion/Shell as the defence side.'),
        ('Offensive vs utility grouping (DRAFT; revisit later, Regabond 2026-12-28)', 'Offensive: swords, knight swords, fell swords, katanas, axes, spears, ninja blades, knives, flails, bows, crossbows, guns, fists. Utility/defense at 65%: rods, staves, poles, books, instruments, cloths, bags, each with the benefit listed in Proposed families.'),
        ('Monsters', 'Separate pass later (out of scope here).'),
        ('Enemy levels / story bosses', 'Same targets apply; bosses get HP from their own multipliers.'),
        ('Save-sensitive', 'Base stats and growth change: a new game is needed (Regabond restarts).'),
    ]
    return dict(KNIFE=KNIFE, DW=DW, YB=YB, YC=YC, RES=RES, ROD_PCT=ROD_PCT, EVAROWS=EVAROWS, SPELLT=SPELLT, SPELL_PCT=SPELL_PCT, SY1=SY1, ROD=ROD, CY=CY, CY_FULL=CY_FULL, CY_UTIL=CY_UTIL, FORMULAS=FORMULAS, FP=FP, Y1=Y1, PARAMS=PARAMS, TGT=TGT, JOBS=jobs, FAM=FAM, WITEMS=WITEMS, AITEMS=AITEMS, MAG=MAG, FIGHTS=FIGHTS, OPEN=OPEN,
                mult=mult, base_wp=base_wp, y_ref=y_ref, ref=ref, hp=hp)
