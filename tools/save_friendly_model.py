"""Model for balance/save_friendly.md: current v2.4.1 vs a save-friendly variant (vanilla spawn stats, rescaled job
multipliers), for fresh units and for units carried over from an existing save (vanilla base and vanilla growth).

Stat formula (FFT): raw starts at base * 16384, each level-up adds raw // (growth + level), displayed = raw * mult // 1638400.
Run: python -I tools/save_friendly_model.py <vanilla TableData dir> <mod tables dir>
"""
import sys
import xml.etree.ElementTree as ET

VAN_DIR, MOD_DIR = sys.argv[1], sys.argv[2]


def load(path):
    return {int(e.find('Id').text): {c.tag: c.text for c in e} for e in ET.parse(path).getroot().find('Entries')}


van = load(VAN_DIR + '/JobData.xml')
mod = load(MOD_DIR + '/JobData.xml')
STATS = ('HP', 'MP', 'PA', 'MA')


def job(i, regabond):
    row = dict(van[i])
    if regabond:
        row.update(mod.get(i, {}))
    return {s: (int(row[s + 'Growth']), int(row[s + 'Multiplier'])) for s in STATS}


def raw_at(base, growths, level):
    """growths: list of growth constants used at each level-up 1..level-1."""
    raw = base * 16384
    for lv in range(1, level):
        raw += raw // (growths[lv - 1] + lv)
    return raw


def shown(raw, mult):
    return raw * mult // 1638400


# Base raw stats (SpawnData). Regabond: everyone 30/16/4/3. Vanilla: male 30/14/5/4, female 28/15/4/5.
BASE = {
    'regabond': {'HP': 30, 'MP': 16, 'PA': 4, 'MA': 3},
    'van_m': {'HP': 30, 'MP': 14, 'PA': 5, 'MA': 4},
    'van_f': {'HP': 28, 'MP': 15, 'PA': 4, 'MA': 5},
}
# Save-friendly multiplier scale: Regabond base / average vanilla base (male and female).
SCALE = {s: BASE['regabond'][s] / ((BASE['van_m'][s] + BASE['van_f'][s]) / 2) for s in STATS}


def unit(i, level, base_key, growth_regabond, mult_mode):
    """mult_mode: 'regabond' (current), 'scaled' (save-friendly)."""
    g_job = job(i, growth_regabond)
    m_job = job(i, True)
    out = {}
    for s in STATS:
        raw = raw_at(BASE[base_key][s], [g_job[s][0]] * level, level)
        mult = m_job[s][1]
        if mult_mode == 'scaled':
            mult = min(255, round(mult * SCALE[s]))
        out[s] = shown(raw, mult)
    return out


def hits_to_kill(att, dfn, wp):
    dmg = max(1, att['PA'] * wp)
    return round(dfn['HP'] / dmg, 1)


KNIGHT, BLACK_MAGE, MONK, SQUIRE = 76, 80, 78, 74
STAGES = ((10, 4), (25, 6), (45, 9))  # level, weapon power of a typical sword at that point

print('Multiplier scale for save-friendly variant:', {s: round(v, 3) for s, v in SCALE.items()})
print()
rows = []
for level, wp in STAGES:
    def u(i, base, growth_reg, mode):
        return unit(i, level, base, growth_reg, mode)
    cur_enemy_knight = u(KNIGHT, 'regabond', True, 'regabond')
    cur_enemy_bm = u(BLACK_MAGE, 'regabond', True, 'regabond')
    sf_enemy_knight_m = u(KNIGHT, 'van_m', True, 'scaled')
    sf_enemy_bm_m = u(BLACK_MAGE, 'van_m', True, 'scaled')
    for label, att in (
        ('current: fresh party Knight', u(KNIGHT, 'regabond', True, 'regabond')),
        ('current: OLD-SAVE Knight (male)', u(KNIGHT, 'van_m', False, 'regabond')),
        ('current: OLD-SAVE Knight (female)', u(KNIGHT, 'van_f', False, 'regabond')),
        ('save-friendly: fresh Knight (male)', u(KNIGHT, 'van_m', True, 'scaled')),
        ('save-friendly: fresh Knight (female)', u(KNIGHT, 'van_f', True, 'scaled')),
        ('save-friendly: OLD-SAVE Knight (male)', u(KNIGHT, 'van_m', False, 'scaled')),
        ('save-friendly: OLD-SAVE Knight (female)', u(KNIGHT, 'van_f', False, 'scaled')),
    ):
        enemy_k = sf_enemy_knight_m if label.startswith('save') else cur_enemy_knight
        enemy_b = sf_enemy_bm_m if label.startswith('save') else cur_enemy_bm
        rows.append((level, label, att['HP'], att['PA'], hits_to_kill(att, enemy_k, wp), hits_to_kill(att, enemy_b, wp)))
    bm_rows = (
        ('current: fresh Black Mage MA', u(BLACK_MAGE, 'regabond', True, 'regabond')['MA']),
        ('current: OLD-SAVE Black Mage MA (male/female)',
         f"{u(BLACK_MAGE, 'van_m', False, 'regabond')['MA']}/{u(BLACK_MAGE, 'van_f', False, 'regabond')['MA']}"),
        ('save-friendly: fresh Black Mage MA (male/female)',
         f"{u(BLACK_MAGE, 'van_m', True, 'scaled')['MA']}/{u(BLACK_MAGE, 'van_f', True, 'scaled')['MA']}"),
        ('save-friendly: OLD-SAVE Black Mage MA (male/female)',
         f"{u(BLACK_MAGE, 'van_m', False, 'scaled')['MA']}/{u(BLACK_MAGE, 'van_f', False, 'scaled')['MA']}"),
    )
    print(f'== Level {level} (weapon power {wp})')
    print('enemy Knight HP: current', cur_enemy_knight['HP'], '| save-friendly', sf_enemy_knight_m['HP'])
    for r in rows:
        if r[0] == level:
            print(f'  {r[1]:42s} HP {r[2]:4d}  PA {r[3]:3d}  hits to kill enemy Knight {r[4]:5}  Black Mage {r[5]:5}')
    for label, val in bm_rows:
        print(f'  {label:52s} {val}')
    print()

# HP scale through job HP multipliers (humans): how many human rows would pass the 255 cap?
MONSTER = set(range(94, 160)) | set(range(169, 174))
human = {i: job(i, True)['HP'][1] for i in mod if i not in MONSTER and i in van}
human.update({i: job(i, True)['HP'][1] for i in van if i not in MONSTER and i not in human})
print('Human HP multipliers: max', max(human.values()))
for f in (1.3, 1.5, 2.0):
    over = sorted(i for i, m in human.items() if m * f > 255)
    print(f'  x{f}: {len(over)} human rows would exceed 255: {over[:12]}{"..." if len(over) > 12 else ""}')
