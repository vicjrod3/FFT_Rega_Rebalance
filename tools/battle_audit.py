"""Battle audit numbers (research/battle_audit.md): every story battle's enemies, and each boss vanilla vs Regabond.

Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/battle_audit.py
Reads research/data/encounters.tsv (tools/encounter_dump.py), vanilla job / weapon / armor / item records from the
game exe (read-only; layouts from skeewirt's fft-tic-reference: JobTable 0x785E30, ItemWeaponRecords 0x80F690,
ItemArmorRecords 0x80FAB0, ItemRecords 0x80EA90), and our Options/Base tables (partial overrides on top).
Writes research/data/battle_audit_battles.tsv and research/data/battle_audit_bosses.tsv.

Model (per boss, against an on-level party):
- Stats by the game's growth rule: raw = base*16384, each level-up raw += raw // (growth + level); stat = raw*mult//1638400.
  Vanilla human bases: average of male 30/5/4 and female 28/4/5 (HP/PA/MA); Regabond 65/6/6. Monsters HP 35 -> 120.
- Party reference: a Knight at the party level with the best shop sword, helmet and armor its level allows.
  Party level = median fixed level of the battle's generic enemies (else the boss level).
- Physical hit = PA x WP (vanilla) or 0.65 x PA x WP (Regabond core). Boss weapon: its ENTD right hand, or for "auto"
  the best shop weapon of the party-reference kind at the boss level. Mages also get a spell line: MA x Q x 0.65 (ours)
  vs MA x Q (vanilla), Q = 18 (Fira-tier), Faith 70/70 for both sides.
Brave, evasion, reactions, abilities and status are left out: this compares raw numbers, as Regabond asked.
"""
import csv, os, re, statistics, struct, sys
import xml.etree.ElementTree as ET
sys.path.insert(0, 'E:/Dev/FFT/re')
from lib import img  # read-only exe image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASE = os.path.join(REPO, 'FFT.Regabonds.Rebalance', 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced')
LIVE = os.path.join(REPO, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'tables', 'enhanced')

def xml(name):
    for d in (BASE, LIVE):
        p = os.path.join(d, name)
        if os.path.exists(p):
            return {int(e.find('Id').text): {c.tag: (c.text or '').strip() for c in e if len(c) == 0}
                    for e in ET.parse(p).getroot().find('Entries')}
    return {}

def names(path):
    return {int(a): b.split(' / ')[0].strip() for a, b in re.findall(r'<Id>(\d+)</Id>\s*<!--\s*(.*?)\s*-->', open(path, encoding='utf-8').read())}
ITEMNAME = names(os.path.join(BASE, 'ItemData.xml'))
JOBNAME = names(os.path.join(BASE, 'JobData.xml'))

# vanilla records
JOBF = {'HPGrowth': 0xE, 'HPMultiplier': 0xF, 'MPGrowth': 0x10, 'MPMultiplier': 0x11, 'SpeedGrowth': 0x12, 'SpeedMultiplier': 0x13,
        'PAGrowth': 0x14, 'PAMultiplier': 0x15, 'MAGrowth': 0x16, 'MAMultiplier': 0x17, 'CharacterEvasion': 0x1A}
def vjob(j): r = img[0x785E30 + j * 49: 0x785E30 + j * 49 + 49]; return {k: r[o] for k, o in JOBF.items()}
OURJOB = xml('JobData.xml'); OURWPN = xml('ItemWeaponData.xml'); OURARM = xml('ItemArmorData.xml'); OURITEM = xml('ItemData.xml')
def job(j, ours):
    v = vjob(j)
    if ours:
        for k in JOBF:
            if OURJOB.get(j, {}).get(k): v[k] = int(OURJOB[j][k])
    return v
def wpower(i, ours):
    p = img[0x80F690 + i * 8 + 4] if i < 0x80 else 0
    if ours and OURWPN.get(i, {}).get('Power'): p = int(OURWPN[i]['Power'])
    return p
def armhp(i, ours):
    h = img[0x80FAB0 + (i - 0x90) * 2] if 0x90 <= i < 0xD0 else 0
    if ours and OURARM.get(i - 144, {}).get('HPBonus'): h = int(OURARM[i - 144]['HPBonus'])
    return h
def irec(i):
    r = img[0x80EA90 + i * 12: 0x80EA90 + i * 12 + 12]
    return {'level': r[2], 'slot': r[3], 'cat': r[5], 'shop': r[10]}
def ilevel(i, ours):
    lv = irec(i)['level']
    if ours and OURITEM.get(i, {}).get('RequiredLevel'): lv = int(OURITEM[i]['RequiredLevel'])
    return lv
SHOPPED = {i for i in range(1, 0x105) if irec(i)['shop'] < 16}
def best(cat, level, ours, kind):
    cands = [i for i in SHOPPED if irec(i)['cat'] == cat and ilevel(i, ours) <= level]
    if not cands: return None
    f = wpower if kind == 'w' else armhp
    return max(cands, key=lambda i: (f(i, ours), -i))
SWORD, HELM, ARMOR = irec(19)['cat'], irec(0x9A)['cat'], irec(0xB4)['cat']   # Broadsword, a helmet, an armor

def stat(base, g, m, level):
    raw = base * 16384
    for lv in range(1, level): raw += raw // (g + lv)
    return raw * m // 1638400
def unit(j, level, ours, monster):
    J = job(j, ours)
    if monster: bases = [(120 if ours else 35, 5, 5)]
    elif ours: bases = [(65, 6, 6)]
    else: bases = [(30, 5, 4), (28, 4, 5)]
    out = {}
    for n, k in ((0, 'HP'), (1, 'PA'), (2, 'MA')):
        out[k] = sum(stat(b[n], J[k + 'Growth'] or 1, J[k + 'Multiplier'], level) for b in bases) / len(bases)
    return out

KNIGHT = 76
def party(level, ours):
    u = unit(KNIGHT, level, ours, False)
    w = best(SWORD, level, ours, 'w'); h = best(HELM, level, ours, 'a'); a = best(ARMOR, level, ours, 'a')
    hp = u['HP'] + (armhp(h, ours) if h else 0) + (armhp(a, ours) if a else 0)
    hit = u['PA'] * (wpower(w, ours) if w else 4) * (0.65 if ours else 1)
    return hp, hit, w

R = list(csv.DictReader(open(os.path.join(REPO, 'research', 'data', 'encounters.tsv'), encoding='utf-8'), delimiter='\t'))
by = {}
for r in R:
    b = int(r['battle'])
    if 253 <= b <= 499 and r['team'] == 'enemy': by.setdefault(b, []).append(r)

def lvl(s, plv):
    if s == 'party': return plv
    if s.startswith('party+'): return plv + int(s[6:])
    return int(s)

bat_rows, boss_rows = [], []
for b, us in sorted(by.items()):
    gen = [u for u in us if u['unit_name'] in ('254', '255')]
    named = [u for u in us if u['unit_name'] not in ('254', '255')]
    fixed = [int(u['level']) for u in gen if u['level'].isdigit()] or [int(u['level']) for u in named if u['level'].isdigit()]
    plv = int(statistics.median(fixed)) if fixed else 20
    jobs = {}
    for u in gen: jobs[u['job_name'] or u['job']] = jobs.get(u['job_name'] or u['job'], 0) + 1
    bat_rows.append({'battle': b, 'name': us[0]['name'], 'party_level': plv, 'enemies': len(us), 'generic': len(gen),
                     'generic_jobs': ', '.join(f'{k} x{v}' for k, v in sorted(jobs.items(), key=lambda x: -x[1])),
                     'named': ', '.join(f"{u['job_name'] or u['job']} L{u['level']}" for u in named),
                     'trophies': ', '.join(u['trophy'].split(' / ')[0] for u in us if u['trophy'])})
    for u in named:
        j = int(u['job']); mon = u['monster'] == '1'; L = lvl(u['level'], plv)
        row = {'battle': b, 'name': us[0]['name'], 'boss': u['job_name'] or u['job'], 'job': j, 'level': L, 'party_level': plv}
        for ver, ours in (('van', False), ('reg', True)):
            s = unit(j, L, ours, mon)
            php, phit, pw = party(plv, ours)
            rh = u['right']
            if rh == 'auto' or rh == '':
                bw = best(SWORD, L, ours, 'w'); wp = wpower(bw, ours) if bw else 0
            else:
                iid = next((k for k, v in ITEMNAME.items() if v == rh.split(' / ')[0]), None); wp = wpower(iid, ours) if iid is not None and iid < 0x80 else 0
            bhit = s['PA'] * (wp or (s['PA'] if mon else 4)) * (0.65 if ours else 1)
            spell = s['MA'] * 18 * 0.7 * 0.7 * (0.65 if ours else 1)
            row[f'{ver}_hp'] = round(s['HP']); row[f'{ver}_pa'] = round(s['PA'], 1); row[f'{ver}_ma'] = round(s['MA'], 1)
            row[f'{ver}_party_hits_to_ko_boss'] = round(s['HP'] / max(phit, 1), 1)
            row[f'{ver}_boss_hits_to_ko_party'] = round(php / max(bhit, 1), 1)
            row[f'{ver}_boss_spells_to_ko_party'] = round(php / max(spell, 1), 1)
        row['durability_ratio'] = round(row['reg_party_hits_to_ko_boss'] / max(row['van_party_hits_to_ko_boss'], 0.1), 2)
        row['threat_ratio'] = round(row['van_boss_hits_to_ko_party'] / max(row['reg_boss_hits_to_ko_party'], 0.1), 2)
        boss_rows.append(row)

for fn, rows in (('battle_audit_battles.tsv', bat_rows), ('battle_audit_bosses.tsv', boss_rows)):
    with open(os.path.join(REPO, 'research', 'data', fn), 'w', newline='', encoding='utf-8') as fh:
        w = csv.DictWriter(fh, fieldnames=list(rows[0]), delimiter='\t'); w.writeheader(); w.writerows(rows)
print(len(bat_rows), 'battles,', len(boss_rows), 'named enemies')
# party reference check
for L in (10, 25, 40):
    print(L, 'van', [round(x, 1) if isinstance(x, float) else x for x in party(L, False)], 'reg', [round(x, 1) if isinstance(x, float) else x for x in party(L, True)])

# Boss premium: the boss against a generic enemy Knight of the same level, vanilla vs Regabond. A boss keeps vanilla's
# difficulty when its premium (HP and hit, relative to its own troops) stays where vanilla had it.
prem = []
for r in boss_rows:
    if not r['name'].startswith('Chapter') or r['van_hp'] == 0: continue
    L = int(r['level']); j = int(r['job'])
    row = dict(battle=r['battle'], name=r['name'], boss=r['boss'], job=j, level=L)
    for ver, ours in (('van', False), ('reg', True)):
        k = unit(KNIGHT, L, ours, False)
        row[f'{ver}_hp_premium'] = round(r[f'{ver}_hp'] / max(k['HP'], 1), 2)
        row[f'{ver}_pa_premium'] = round(r[f'{ver}_pa'] / max(k['PA'], 0.1), 2)
        row[f'{ver}_ma_premium'] = round(r[f'{ver}_ma'] / max(k['MA'], 0.1), 2)
    row['hp_premium_kept'] = round(row['reg_hp_premium'] / max(row['van_hp_premium'], 0.01), 2)
    row['pa_premium_kept'] = round(row['reg_pa_premium'] / max(row['van_pa_premium'], 0.01), 2)
    row['ma_premium_kept'] = round(row['reg_ma_premium'] / max(row['van_ma_premium'], 0.01), 2)
    J0, J1 = job(j, False), job(j, True)
    row['hp_mult'] = f"{J0['HPMultiplier']}->{J1['HPMultiplier']}"; row['pa_mult'] = f"{J0['PAMultiplier']}->{J1['PAMultiplier']}"
    row['ma_mult'] = f"{J0['MAMultiplier']}->{J1['MAMultiplier']}"
    prem.append(row)
with open(os.path.join(REPO, 'research', 'data', 'battle_audit_premium.tsv'), 'w', newline='', encoding='utf-8') as fh:
    w = csv.DictWriter(fh, fieldnames=list(prem[0]), delimiter='\t'); w.writeheader(); w.writerows(prem)
for r in prem:
    print(f"{r['battle']:>3} {r['name'][10:40]:30} {r['boss'][:18]:18} L{r['level']:>2} HPx {r['van_hp_premium']:>4}->{r['reg_hp_premium']:>4} ({r['hp_premium_kept']}) PAx {r['van_pa_premium']}->{r['reg_pa_premium']} ({r['pa_premium_kept']}) MAx ({r['ma_premium_kept']}) hp {r['hp_mult']} pa {r['pa_mult']}")

# BA fix for the HP premium: special job rows hit the HP multiplier byte cap (255), so the boss lost HP against its
# own troops. Lowering the row's HP growth constant (faster growth) gives the HP back without touching the cap.
def hp_with_growth(j, L, g):
    J = job(j, True); return stat(65, g, J['HPMultiplier'], L)
fix = {}
for r in prem:
    if r['hp_premium_kept'] >= 0.92 or r['job'] in fix or r['job'] >= 60: continue   # 60+: Lucavi / monsters (BA2, BA3)
    j, L = r['job'], r['level']; k = unit(KNIGHT, L, True, False)['HP']; want = r['van_hp_premium'] * k
    cands = [(abs(hp_with_growth(j, L, g) - want), g) for g in range(10, 31)]
    g = min(cands)[1]
    fix[j] = dict(job=j, boss=r['boss'], level=L, mult=job(j, True)['HPMultiplier'], growth_now=job(j, True)['HPGrowth'],
                  growth_new=g, hp_now=round(unit(j, L, True, False)['HP']), hp_new=hp_with_growth(j, L, g), van_premium=r['van_hp_premium'],
                  new_premium=round(hp_with_growth(j, L, g) / k, 2))
with open(os.path.join(REPO, 'research', 'data', 'battle_audit_hpfix.tsv'), 'w', newline='', encoding='utf-8') as fh:
    fields = ['job', 'boss', 'level', 'mult', 'growth_now', 'growth_new', 'hp_now', 'hp_new', 'van_premium', 'new_premium']
    w = csv.DictWriter(fh, fieldnames=fields, delimiter='\t'); w.writeheader(); w.writerows(fix.values())
print('HP growth fixes:')
for f in fix.values(): print(f)
