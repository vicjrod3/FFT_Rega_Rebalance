"""Dump every ENTD battle's units (vanilla files) to research/data/encounters.tsv for the N6 / missions / audit docs.

Usage: python -I -X utf8 tools/encounter_dump.py <Mod Studio dir>
Reads: the vanilla ENTD copies we ship (Options/Encounters/Vanilla) through the Mod Studio's GPL-3 ENTD reader (library
only), its EncounterNames.txt and battle_maps (which map and scenario a battle uses), and our own tables for job and item
names. Writes one row per occupied unit slot.
"""
import csv, os, re, sys
STUDIO = sys.argv[1]
sys.path.insert(0, STUDIO)
from mod_studio.entd import EntdTables, read_unit
from mod_studio import battle_maps as bm

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(REPO, 'FFT.Regabonds.Rebalance')
TAB = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
VAN = os.path.join(MOD, 'Options', 'Encounters', 'Vanilla', 'FFTIVC', 'data', 'enhanced', 'fftpack')
UNP = os.path.join(STUDIO, 'local_data', 'UnpackedGame')

def names(path):
    out = {}
    for m in re.finditer(r'<Id>(\d+)</Id>\s*<!--\s*(.*?)\s*-->', open(path, encoding='utf-8').read()):
        out.setdefault(int(m.group(1)), m.group(2))
    return out
JOBS = names(os.path.join(TAB, 'JobData.xml'))
ITEMS = names(os.path.join(TAB, 'ItemData.xml'))
ENC = {}
for line in open(os.path.join(STUDIO, 'data', 'EncounterNames.txt'), encoding='utf-8'):
    if '|' in line and not line.startswith('#'):
        k, v = line.rstrip('\n').split('|', 1); ENC[int(k)] = v

maps = {}
try:
    m = bm.read_battle_maps(UNP)
    for b in range(0, 600):
        ms = m.of(b)
        if ms: maps[b] = ms[0]
except Exception as e:
    print('battle maps unavailable:', e)

def gear(v):
    if v == 0xFE: return 'auto'
    if v in (0, 0xFF): return ''
    return ITEMS.get(v, str(v))

rows = []
for f in range(1, 5):
    data = open(os.path.join(VAN, f'battle_entd{f}_ent.bin'), 'rb').read()
    for e in range(len(data) // 640):
        b = (f - 1) * 128 + e
        for s in range(16):
            blk = data[e * 640 + s * 40: e * 640 + s * 40 + 40]
            u = read_unit(blk, b, s).values
            if not (u['sprite_set'] or u['main_job'] or u['unit_name']): continue
            lv = u['level']
            lvs = 'party' if lv == 254 else (f'party+{lv-100}' if lv > 100 else str(lv))
            rows.append({
                'battle': b, 'name': ENC.get(b, ''), 'map': maps.get(b, ''), 'slot': s,
                'team': ('player', 'enemy', 'guest', 'neutral')[u['team']], 'random_present': int(u['randomly_present']),
                'unit_name': u['unit_name'], 'job': u['main_job'], 'job_name': JOBS.get(u['main_job'], ''),
                'monster': int(u['monster']), 'level': lvs,
                'brave': u['bravery'], 'faith': u['faith'],
                'secondary': u['secondary_command'], 'reaction': u['reaction'], 'support': u['support'], 'movement': u['movement'],
                'head': gear(u['head']), 'body': gear(u['body']), 'acc': gear(u['accessory']),
                'right': gear(u['right_hand']), 'left': gear(u['left_hand']),
                'trophy': gear(u['war_trophy']), 'gil': u['bonus_money'],
                'ai': f"{u['ai_flags']:02X}", 'focus': int(u['focus_unit']), 'immortal': int(u['immortal']),
            })
out = os.path.join(REPO, 'research', 'data', 'encounters.tsv')
with open(out, 'w', newline='', encoding='utf-8') as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows[0]), delimiter='\t'); w.writeheader(); w.writerows(rows)
print(len(rows), 'units ->', out)
