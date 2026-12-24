"""Role / flag / proposal text per item for tools/equipment_audit.py (research/equipment_audit.md).
Rule-based notes first, then hand-written ones (MANUAL) that win. Proposal numbers (P1...) match the audit."""

# body-slot HP as a share of the wearer's own base HP at the item's tier (proposal P2)
HP_K = {'Armor': 1.0, 'Helmet': 0.4, 'Clothing': 0.75, 'Hat': 0.3, 'Robe': 0.45, 'HairAdornment': 0.15}
RARE_X = 1.2
# evasion tiers (P3): Ch1 / Ch2 / Ch3 / Ch4 / rare
EV_TIER = {'Ch1': 5, 'Ch2': 8, 'Ch3': 10, 'Ch4': 12, 'rare': 15}

ROLE = {
    'Knife': 'fast striker weapon, (PA+Sp)/2', 'NinjaBlade': 'Ninja dual-wield blade, (PA+Sp)/2', 'Sword': 'plain PA weapon, the baseline',
    'KnightSword': 'Brave-scaled relic sword; powers Holy Sword skills', 'FellSword': 'WotL Dark Knight sword, Brave-scaled',
    'Katana': 'Brave-scaled, Draw Out fuel', 'Axe': 'high-roll PA weapon (75-100%), 50% Ashura proc', 'Rod': 'caster weapon: MA/element bonus, spell procs',
    'Staff': 'healer weapon, MA x WP', 'Flail': 'swingy PA weapon (50-100%), 50% Rush proc', 'Gun': 'stat-free ranged, WP x (6 + Lv/20)',
    'Crossbow': 'PA ranged', 'Bow': 'arc ranged, (PA+Sp)/2', 'Instrument': 'hybrid (PA+MA)/2', 'Book': 'hybrid (PA+MA)/2 with spell procs',
    'Polearm': 'Jump weapon, range 2', 'Pole': 'MA melee, range 2-3', 'Bag': 'swingy PA (50-100%), female only', 'Cloth': 'hybrid (PA+MA)/2, high parry',
    'Throwing': 'Throw fuel, Sp x WP', 'Bomb': 'Throw fuel, elemental', 'Shield': 'front/side evasion', 'Helmet': 'heavy head: HP',
    'Hat': 'light head: HP + a utility bonus', 'HairAdornment': 'status-immunity head slot', 'Armor': 'heavy body: HP', 'Clothing': 'light body: HP + dodge',
    'Robe': 'mage body: MP + magic dodge', 'Shoes': 'mobility accessory', 'Armguard': 'stat accessory', 'Ring': 'status accessory', 'Armlet': 'immunity accessory',
    'Cloak': 'all-direction evasion accessory', 'Perfume': 'female-only status accessory',
}

MANUAL = {
    1: ('', 'Item data comment still says "+1 Speed (2.4.6)" but the bonus was removed (EquipBonusId 0)', 'P12: fix the comment'),
    2: ('', 'Same proc (Poison) as Dagger, one tier later, WP 3 = Dagger', 'P8: proc Slow (cheap early control) or Silence'),
    22: ('Mythril magic bonus item (MA +1)', 'WP 4 at Lv12 is below Iron Sword WP 5 at Lv8', 'P5: WP 5 (keep MA +1)'),
    24: ('', 'WP 8 at Lv18: 3.7 hits, best sword until Ch3', 'P5: WP 6, or round-2 option B (spellblade) at WP 8'),
    27: ('Knight who fears mages (M-Ev 10)', 'Same WP as Diamond Sword one shop earlier', 'P5: keep WP 9; Diamond Sword WP 8'),
    28: ('', 'WP 9 = later Platinum Sword', 'P5: WP 8'),
    29: ('Ch4 ice sword, Boost Ice', '3.8 hits at Lv40 (Regabond set WP 10 in 2.10)', 'P5 (optional): WP 9'),
    31: ('Joke sword: Toad proc, parry 50', 'WP 4: ~10 hits; only a parry stick for Knights', 'Keep as a joke/parry item; or P8: Toad stays'),
    33: ('Regen relic, parry 60', 'Parry 60 + Knight innate Parry + shield + mantle: front hits land ~8-11%', 'P3: parry 60 -> 45'),
    37: ('Top relic sword, Stone proc', 'WP 20: 3 hits at Lv50; Holy Sword skills scale with WP', 'P7: WP 16 (= Ragnarok); keep Stone'),
    47: ('Top katana, casts Fira', 'WP 22: 3.2 hits', 'P7: WP 19'),
    48: ('First axe', 'WP 3: 10.7 hits at Lv12', 'P6: WP 5'),
    50: ('', '', 'P10: axes Ashura proc scales with MA (mage axe) - see Antidote idea (Rend procs)'),
    56: ('Pure MA +2 rod', 'WP 2 at Lv33: not a weapon', 'Fine for mages; P13 idea: rods cast their element (Medicine)'),
    65: ('PA/lightning staff', '', ''),
    67: ('', '6.9 hits at Lv24 (Geomancer)', 'P6: WP 8'),
    73: ('', 'Rare gun WP 6: 7.4 hits at Lv50', 'P6: WP 8'), 74: ('', 'Rare gun WP 6', 'P6: WP 8'), 75: ('', 'Rare gun WP 6', 'P6: WP 8'), 76: ('', 'Rare gun WP 6', 'P6: WP 8'),
    95: ('', '8 hits', 'P6: WP 6'), 96: ('', '8.1 hits', 'P6: WP 7'), 97: ('', '7.3 hits', 'P6: WP 7'),
    105: ('', 'WP 12: 3.3 Jump-free hits', 'P7: WP 11'),
    106: ('Ultimate Jump spear', 'WP 16: 2.5 hits, Jump x1.5', 'P7: WP 12'),
    114: ('', 'WP 12: 3 hits', 'P7: WP 10'),
    115: ('', '8.7 hits', 'P6: WP 9'), 117: ('', '7.3 hits', 'P6: WP 10'), 118: ('', '7 hits', 'P6: WP 11'),
    143: ('Escutcheon II (rare)', '50/40: strongest shield, the evasion-stack centerpiece', 'P3: 45/35'),
    185: ('', '', 'P2'),
    197: ('Ninja set body', 'HP 18 at its tier (13%): dead item', 'P9: HP ~100, keep Sp +1 / Invisible start, P-Ev 15'),
    222: ('Risk/reward ring (Undead)', '', 'Keep (vanilla stats restored per review)'),
    256: ('DLC bonus sword', 'WP 8 + MA +3 from Lv1: 2.3 hits in Ch1', 'P7: WP 5, MA +2'),
    257: ('DLC bonus sword, Sp +1', '', 'Keep'),
    258: ('DLC bonus hat', 'HP 20 at Lv1 (74% of base)', 'P7: HP 8'),
    259: ('DLC bonus clothing', 'HP 64 + Shell at Lv1 (237% of base)', 'P7: HP 20, Shell -> start with Shell'),
}


def annotate(r, E):
    cat, src = r['cat'], r['source']
    rare = r['chapter'] == 'rare'
    role = ROLE.get(cat, cat)
    extras = [x for x in (r.get('element') if r.get('element') not in (None, 'None') else '', r.get('proc'), r.get('bonus')) if x]
    r['role'] = f"{r['chapter']} {role}" + (f"; {'; '.join(extras)}" if extras else '')
    flags, props = [], []
    if r['kind'] == 'Weapon' and 'htk_tier' in r:
        h = r['htk_tier']
        if src == 'WotL':
            flags.append(f'WotL numbers unscaled: {h} hits at Lv50'); props.append('P1')
        elif h < 3.5:
            flags.append(f'strong: {h} hits at its tier')
        elif h > 8 and cat not in ('Rod',):
            flags.append(f'weak: {h} hits at its tier')
    if r['kind'] in ('Head', 'Body') and cat in HP_K:
        k = HP_K[cat] * (RARE_X if rare else 1)
        t = max(2, round(k * r['basehp_tier'] / 2) * 2)
        r['hp_target'] = t
        if abs(r['hpb'] - t) > max(6, 0.2 * t):
            flags.append(f"HP {r['hpb']} vs target {t}")
            props.append('P1' if src == 'WotL' else 'P2')
    if cat in ('Clothing', 'Robe'):
        want = EV_TIER[r['chapter']]
        have = r['pev'] if cat == 'Clothing' else r['mev']
        if have != want:
            props.append(f"P3: {'P' if cat == 'Clothing' else 'M'}-Ev {have} -> {want}")
    if src == 'WotL' and r['kind'] in ('Shield', 'Accessory') and (r.get('pev_sh', 0) or 0) > 50:
        flags.append('WotL shield above every vanilla shield'); props.append('P1')
    m = MANUAL.get(r['id'])
    if m:
        if m[0]: r['role'] = f"{r['chapter']} {m[0]}"
        if m[1]: flags.append(m[1])
        if m[2]: props.append(m[2])
    r['flag'] = '; '.join(dict.fromkeys(flags))
    r['proposal'] = '; '.join(dict.fromkeys(props))
