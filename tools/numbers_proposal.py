"""Proposed from-scratch numbers (Regabond, 2026-12-28): gear gives options, not progression; a typical attack against a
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

HP_BASE, STAT_BASE, HP_GROWTH, STAT_GROWTH, REF_WP = 100, 6, 30, 40, 6
LV = (10, 25, 40, 50)
CHECK = (1, 10, 25, 40, 50, 70, 99)
TARGETS = {'Knight': 8, 'Squire': 6, 'Black Mage': 4}
ANCHOR = {'Knight': 76, 'Squire': 74, 'Black Mage': 80}
# Armor baselines (flat, every chapter). Shields give evasion, no HP.
ARMOR_BASE = {'Armor': 55, 'Helmet': 25, 'Clothing': 35, 'Hat': 15, 'HairAdornment': 15, 'Robe': 25}
TYPICAL = {'Knight': ('Armor', 'Helmet'), 'Squire': ('Clothing', 'Hat'), 'Black Mage': ('Robe', 'Hat')}
# DRAFT grouping (Regabond, 2026-12-28; his to adjust): offensive families hit the 8 / 6 / 4 targets; utility/defense
# families hit for about 65% of that on purpose and carry a benefit instead.
UTILITY_SHARE = 0.65
UTILITY = {
    'Rod': 'MA +1 on most; casts its tier-1 element spell (proposed 25%, was 100%); element boost on elemental rods',
    'Staff': 'MA +1..2 and MP +10..20; heals or buffs on hit (Healing Staff heals, others Protect/Shell/Regen procs)',
    'Pole': 'Reach 2 (hit over a front line); MA-based damage; Faith/MA status procs',
    'Book': 'Range 3, MA-based damage; magic evasion +10..15; status procs (Silence, Slow...)',
    'Instrument': 'Range 3 that ignores height; MA +1..2 for the Bard; song-friendly status procs',
    'Cloth': 'Physical + magic evasion +15..20 (parry); range 2; charm/stop procs',
    'Bag': 'Evasion +10 or HP/MP +20; item-style effects (Potion/Ether on hit, Poison, Slow)',
}
SPELLS = {'Fire': 18, 'Fira': 23, 'Firaga': 31}   # live Y (x1.3)
FAITH = 65


def run(N):
    P, E = N.P, N.E

    def st(base, mult, g, L):
        return P.grow(base, g, L) * mult // 1638400

    def ref(L):
        return st(STAT_BASE, 100, STAT_GROWTH, L) * REF_WP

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
    def per_hit_unit(cat, uid, L, wp=1, item=None):
        pa, ma, sp = npa(uid, L), nma(uid, L), nsp(uid, L)
        if item in N.SPELLBLADES: x = (pa + ma) / 2
        elif cat == 'Gun' or item in N.MAGIC_GUNS: x = 5 + L // 7          # proposed gun rule, see FIGHTS
        elif cat in ('Knife', 'NinjaBlade', 'Bow'): x = (pa + sp) / 2
        elif cat in ('KnightSword', 'Katana', 'FellSword'): x = pa * 70 / 100
        elif cat == 'Axe': x = pa * 0.875
        elif cat in ('Flail', 'Bag'): x = pa * 0.75
        elif cat in ('Staff', 'Pole'): x = ma
        elif cat in ('Instrument', 'Book', 'Cloth'): x = (pa + ma) / 2
        else: x = pa
        d = x * wp
        if uid == N.THIEF and cat == 'Knife': d *= 4 / 3
        if cat == 'Katana': d *= 1.5
        if cat == 'NinjaBlade': d *= 2
        return d

    fams = {}
    for r in N.weapons:
        fams.setdefault(r['cat'], []).append(r)
    FAM = []
    base_wp = {}
    for cat, items in fams.items():
        uid = E.USER[cat]
        share = UTILITY_SHARE if cat in UTILITY else 1.0
        ideal = [ref(L) * share / per_hit_unit(cat, uid, L) for L in LV]
        w = sum(ideal) / len(ideal)
        W = max(1, round(w))
        base_wp[cat] = W
        row = {'Family': cat, 'Group (draft)': 'Utility/defense' if cat in UTILITY else 'Offensive', 'Proposed benefit': UTILITY.get(cat, ''), 'Natural user': E.JOBN[uid], 'Share of reference': share, 'Ideal WP': round(w, 2),
               'Baseline WP': W, 'WP now (range)': f"{min(i['wp'] for i in items)}-{max(i['wp'] for i in items)}"}
        for L in LV:
            d = per_hit_unit(cat, uid, L, W)
            row[f'Dmg Lv{L}'] = round(d)
            row[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS:
                row[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
        drift = per_hit_unit(cat, uid, 50, W) / ref(50) / (per_hit_unit(cat, uid, 10, W) / ref(10))
        row['Lv50 vs Lv10 drift'] = f'{drift - 1:+.0%}'
        FAM.append(row)

    # Monk fists (proposed: Brawler a flat x1.25 so fists match the reference and don't outgrow flat gear)
    m = {'Family': 'Fists', 'Group (draft)': 'Offensive', 'Proposed benefit': '', 'Natural user': 'Monk', 'Share of reference': 1.0, 'Baseline WP': '-',
         'WP now (range)': '-', 'Ideal WP': '-'}
    for L in LV:
        d = npa(78, L) * (70 + 40) / 30 * 1.25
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
            wp = max(1, round(base_wp[cat] * f))
            WITEMS.append({'Family': cat, 'Id': r['id'], 'Name': r['name'], 'Chapter': r['chapter'], 'WP now': r['wp'],
                           'WP proposed': wp, 'Role factor': f, 'Why': ('has an effect: ' if feat else 'plain: ') +
                           '; '.join(x for x in (r.get('proc'), r.get('bonus'),
                                                 f"element {r['element']}" if r.get('element') not in (None, '', 'None') else '',
                                                 f"parry {r['wev']}" if (r.get('wev') or 0) >= 30 else '') if x),
                           'Hits now (tier)': next((w['Hits at tier'] for w in N.WROWS if w.get('Id') == r['id']), None),
                           'Hits proposed Lv25 (avg)': round(sum(hp(t, 25) for t in TARGETS) / 3 / per_hit_unit(cat, E.USER[cat], 25, wp, r['id']), 1)})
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
    for s, y in SPELLS.items():
        row = {'Spell': s, 'Y now': y}
        for L in LV:
            d = nma(80, L) * y * FAITH // 100 * FAITH // 100 * 4 / 3
            row[f'Dmg Lv{L}'] = round(d); row[f'vs ref Lv{L}'] = f'{d / ref(L):.0%}'
            for t in TARGETS: row[f'{t} Lv{L}'] = round(hp(t, L) / d, 1)
        MAG.append(row)
    y_ref = sum(ref(L) / (nma(80, L) * FAITH / 100 * FAITH / 100 * 4 / 3) for L in LV) / len(LV)

    TGT = [{'Level': L, 'Reference attack': ref(L), **{f'{t} HP': hp(t, L) for t in TARGETS},
            **{f'{t} hits': round(hp(t, L) / ref(L), 1) for t in TARGETS}} for L in CHECK]

    PARAMS = [
        ('Human spawn HP base', '30', str(HP_BASE)), ('Human spawn PA / MA base', '4 / 3 (model 4 / 5)', f'{STAT_BASE} / {STAT_BASE}'),
        ('HP growth (all jobs)', '11', str(HP_GROWTH)), ('PA / MA growth (all jobs)', '50 / 50', f'{STAT_GROWTH} / {STAT_GROWTH}'),
        ('Speed', 'base 6, growth 100', 'unchanged'), ('Reference attack', '-', f'PA of a multiplier-100 job x WP {REF_WP}'),
        ('Knight / Squire / Black Mage HP mult', f"{cur['Knight']} / {cur['Squire']} / {cur['Black Mage']}",
         f"{mult['Knight']} / {mult['Squire']} / {mult['Black Mage']}"),
        ('Armor baselines (HP)', 'tiers by chapter', ', '.join(f'{k} {v}' for k, v in ARMOR_BASE.items()) + '; shields 0'),
        ('Item variation', 'chapter tiers', 'plain x1.1, with an effect x0.9, Legendary +0.1 (at most x1.1)'),
        ('Gun rule', 'WP x (6 + Lv/20)', 'WP x (5 + Lv/7): grows with level like PA'),
        ('Brawler (Monk fists)', 'x(1.5 + Lv/100)', 'x1.25 flat (fists = one typical attack)'),
        ('Tier-1 spell Y for a typical attack (BM)', '18', f'{y_ref:.0f}'),
    ]
    FIGHTS = [
        'Knives, bows and ninja blades use (PA + Speed) / 2: Speed hardly grows, so these families slip a little behind with level (see the drift column).',
        'Guns: WP x (6 + Lv/20) grows far slower than PA (6 -> 8.5 from Lv10 to Lv50 while PA nearly doubles). Proposed WP x (5 + Lv/7) tracks it.',
        'Monk Brawler grows to x2.5 by Lv99: with flat gear, fists would outgrow every weapon. Proposed flat x1.25 (x1.5 still lands at 120%).',
        'Knight swords, katanas, fell swords use PA x Brave/100: flat in level, but Brave swings them (Brave 50 = -29%, Brave 90 = +29%).',
        'Staves and poles use MA: fine when MA grows like PA (proposed same growth).',
        'Thief Attack Boost (x4/3) is folded into the knife baseline, so a non-Thief with a knife lands about 25% under the reference.',
        'Ninja Dual Wield: the baseline is per blade (two hits per attack); a ninja blade in one hand is half an attack.',
        'Rods casting their tier-1 spell on every hit add about a whole extra attack: the draft sets the cast chance to 25% (now 100%).',
        'WP is an integer: at a baseline of 6, the +-10% variation rounds to +-1 WP (about +-17%).',
        'PA is an integer too: a PA 7 -> 8 step is +14%, so per-level hits wobble by about +-0.5.',
    ]
    OPEN = [
        ('Early items slightly weaker?', 'No: same baseline from Chapter 1 (options, not progression). Starting gear could be the "plain" version.'),
        ('Legendary items: stronger or just unique?', 'Unique effect plus at most +10% (a featured Legendary lands at the baseline).'),
        ('How magic fits', f'Black Mage tier-1 spell = one typical attack (Y about {y_ref:.0f}); tier 2 about x1.5, tier 3 about x2 with longer charge. Magic evasion/Shell as the defence side.'),
        ('Offensive vs utility grouping (DRAFT)', 'Offensive: swords, knight swords, fell swords, katanas, axes, spears, ninja blades, knives, flails, bows, crossbows, guns, fists. Utility/defense at 65%: rods, staves, poles, books, instruments, cloths, bags, each with the benefit listed in Proposed families.'),
        ('Monsters', 'Separate pass later (out of scope here).'),
        ('Enemy levels / story bosses', 'Same targets apply; bosses get HP from their own multipliers.'),
        ('Save-sensitive', 'Base stats and growth change: a new game is needed (Regabond restarts).'),
    ]
    return dict(PARAMS=PARAMS, TGT=TGT, JOBS=jobs, FAM=FAM, WITEMS=WITEMS, AITEMS=AITEMS, MAG=MAG, FIGHTS=FIGHTS, OPEN=OPEN,
                mult=mult, base_wp=base_wp, y_ref=y_ref, ref=ref, hp=hp)
