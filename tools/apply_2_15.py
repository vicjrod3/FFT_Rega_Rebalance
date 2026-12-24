"""2.15.0 data pass (Regabond, 2026-12-24): P2 option B (gear >= 60% of HP, today's totals kept) and P1 (WotL items in line).

P2 B: item HP = the round-2 target (k x the wearer's base HP at the item's tier x 1.2 if rare x feature factor, see
equipment_notes.py) x C, and every human job's HP multiplier x C, where C = 0.85 for jobs/items of heavy armor and 0.80
for the rest. So totals stay about where they were while gear becomes ~60-68% of a unit's HP. Monsters (no gear) and
gear-less story bosses keep their HP.
P1: WotL Restoration's items through our WotLItem*Data.xml overlays (read by WotL Restoration).

Idempotent only from the 2.14.0 tables (it scales job HP): run once. Run:
  /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/apply_2_15.py
"""
import os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import equipment_audit as A  # noqa: E402
import equipment_notes as N  # noqa: E402
from apply_2_14 import set_value, LIVE, BASE  # noqa: E402

C_HEAVY, C_LIGHT = 0.85, 0.80
HEAVY_ITEMS = {'Armor', 'Helmet'}

# P1 weapons: Legendary = raw stats near the line's late Masterwork (ceiling T), power from features. No-feature pieces
# T + 2, pieces with a feature T + 1; Onion gear x1.2 (all the Onion Knight has). Order inside a line kept.
WOTL_WP = {261: 11,   # Moonblade (always Haste); Sword T 10
           262: 14,   # Onion Sword (Onion Knight only)
           263: 7, 264: 8,    # Ras Algethi, Fomalhaut; Gun T 5
           265: 10, 266: 11,  # Francisca, Golden Axe; Axe T 8
           267: 9, 268: 10,   # Orochi (drains HP), Moonsilk Blade; Ninja blade T 8
           273: 12,   # Vesper; Flail T 10
           274: 10,   # Sagittarius Bow; Bow T 8
           275: 14,   # Durandal (Protect + Shell, Holy); knight swords: Save the Queen 12, Excalibur 14
           276: 10, 277: 11,  # Gae Bolg, Gungnir; Polearm T 8
           278: 11, 279: 12, 280: 13, 281: 14, 282: 15}   # Fell Swords (Dark Knight; procs)
VALHALLA, STOP_ROW = 282, 44    # KO proc -> Stop (Balmung's row)
WOTL_SHIELD = {288: (50, 40)}   # Onion Shield 80/75
WOTL_MP = {295: 60, 305: 60}    # Brass Coronet, Sage's Robe: MP 100 -> 60


def round2(x):
    return max(2, int(round(x / 2)) * 2)


def main():
    rows = [r for r in A.rows]
    for r in rows:
        N.annotate(r, A)
    # ---- item HP targets, computed from today's job HP before the job multipliers change
    hp = {}
    for r in rows:
        if r['kind'] in ('Head', 'Body') and r.get('hp_target'):
            c = C_HEAVY if r['cat'] in HEAVY_ITEMS else C_LIGHT
            hp[r['id']] = (round2(r['hp_target'] * c), r)
    # ---- vanilla items: ItemArmorData (sub-table id = AdditionalDataId)
    wa = _new(os.path.join(LIVE, 'WotLItemArmorData.xml'), 'ItemArmorTable')
    for i, (v, r) in hp.items():
        if r['source'] == 'WotL':
            set_value(wa, 'ItemArmor', i, 'HPBonus', v)
        else:
            sub = int(A.ITEMS[i].get('AdditionalDataId', 0))
            set_value(os.path.join(LIVE, 'ItemArmorData.xml'), 'ItemArmor', sub, 'HPBonus', v)
    for i, v in WOTL_MP.items():
        set_value(wa, 'ItemArmor', i, 'MPBonus', v)
    # ---- job HP multipliers (live + Options/Base)
    for d in (LIVE, BASE):
        f = os.path.join(d, 'JobData.xml')
        for jid, j in A.P.JOBS.items():
            if 94 <= jid < 160 or jid >= 169:
                continue
            eq = [x.strip() for x in (j.get('EquippableItems') or '').split(',')]
            mult = int(j.get('HPMultiplier', 0) or 0)
            if not mult or not ({'Armor', 'Clothing', 'Robe'} & set(eq)):
                continue
            c = C_HEAVY if 'Armor' in eq else C_LIGHT
            set_value(f, 'Job', jid, 'HPMultiplier', int(round(mult * c)))
    # ---- P1 weapons and shield
    wf = _new(os.path.join(LIVE, 'WotLItemWeaponData.xml'), 'ItemWeaponTable')
    for i, wp in WOTL_WP.items():
        set_value(wf, 'ItemWeapon', i, 'Power', wp)
    set_value(wf, 'ItemWeapon', VALHALLA, 'OptionsAbilityId', STOP_ROW)
    sf = _new(os.path.join(LIVE, 'WotLItemShieldData.xml'), 'ItemShieldTable')
    for i, (p, m) in WOTL_SHIELD.items():
        set_value(sf, 'ItemShield', i, 'PhysicalEvasion', p); set_value(sf, 'ItemShield', i, 'MagicalEvasion', m)
    print('items', len(hp))


def _new(path, table):
    if not os.path.exists(path):
        open(path, 'w', encoding='utf-8').write(
            f'<?xml version="1.0" encoding="utf-8"?>\n<!-- Regabond: WotL Restoration overrides (read by WotL Restoration; ignored '
            f'without it). Ids are item ids. 2.15.0 P1: WotL items brought in line with Regabond\'s numbers. -->\n<{table}>\n'
            f'  <Version>1</Version>\n  <Entries>\n  </Entries>\n</{table}>\n')
    return path


if __name__ == '__main__':
    main()
