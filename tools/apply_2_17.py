"""2.17.0 data pass (Regabond, 2026-12-24 "yes to all 3"): Sage's Ring trim and the spell-less rods/staves.

- Sage's Ring (WotL row 105): no Absorb; Half and Boost all 8 elements.
- Rod (51): MA +1 (equip bonus row 79, which no item used).
- Wizard's Rod (56): weapon formula 2, casts Firaga / Thundaga / Blizzaga (WeaponHooks picks one per cast).
- Mage's Staff (63): weapon formula 2, casts Syphon (keeps MA +2).
- Oak Staff (59): MA +1 like the Rod (2.17.1, Regabond; weapons can't carry MP, equip bonus rows have no MP field).
Idempotent. Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/apply_2_17.py
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from apply_2_14 import set_value, LIVE, BASE  # noqa: E402

ALL = 'Dark, Holy, Water, Earth, Wind, Ice, Lightning, Fire'


def main():
    w = os.path.join(LIVE, 'WotLItemEquipBonusData.xml')
    set_value(w, 'ItemEquipBonus', 105, 'AbsorbElements', 'None')
    set_value(w, 'ItemEquipBonus', 105, 'HalveElements', ALL)
    set_value(w, 'ItemEquipBonus', 105, 'StrongElements', ALL)
    b = os.path.join(LIVE, 'ItemEquipBonusData.xml')
    set_value(b, 'ItemEquipBonus', 79, 'SpeedBonus', 0)
    set_value(b, 'ItemEquipBonus', 79, 'MABonus', 1)
    s = open(b, encoding='utf-8').read().replace('<Id>79</Id> <!-- unused -->', '<Id>79</Id> <!-- Rod, Oak Staff (2.17.x) -->')
    open(b, 'w', encoding='utf-8').write(s)
    for d in (LIVE, BASE):
        set_value(os.path.join(d, 'ItemData.xml'), 'Item', 51, 'EquipBonusId', 79)
        set_value(os.path.join(d, 'ItemData.xml'), 'Item', 59, 'EquipBonusId', 79)
        f = os.path.join(d, 'ItemWeaponData.xml')
        for i, spell in ((56, 18), (63, 235)):
            set_value(f, 'ItemWeapon', i, 'Formula', 2)
            set_value(f, 'ItemWeapon', i, 'OptionsAbilityId', spell)


if __name__ == '__main__':
    main()
