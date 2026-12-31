"""BA1-BA3 (research/battle_audit.md, 2026-12-31): keep each story boss's premium over its own troops at vanilla's.

Premium = the boss's HP (or PA) / a generic enemy Knight's of the same level. Vanilla's premium is what makes a boss a
boss; the 3.0 core raised every HP multiplier by the Squire's step, which the one-byte cap (255) cut short for the
tough human bosses, and which made the small-multiplier Lucavi tankier than vanilla.
- BA1, human boss rows (enemy-only): HP growth constant solved so the HP premium matches vanilla (the cap stays).
- BA2, Lucavi rows: HP multiplier solved to vanilla's HP premium.
- BA3, Lucavi and Ultima Demon rows: PA multiplier solved to vanilla's PA premium.
Each solve averages over every story battle the row fights in. Edits both JobData copies (live and Options/Base),
only the fields it solves, with a comment. Idempotent: it solves from the vanilla premium each run.
Run: /e/Dev/FFT/.re-venv/Scripts/python.exe -I -X utf8 tools/boss_premium.py [--write]
"""
import csv, io, os, re, sys, contextlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
with contextlib.redirect_stdout(io.StringIO()):
    import battle_audit as BA

HUMAN = [8, 9, 27, 36, 40, 43, 45, 46, 51]
LUCAVI_HP = [62, 64, 65, 67]                 # Zalera, Hashmal, Ultima, Cúchulainn
LUCAVI_PA = [60, 62, 65, 69, 73, 154]        # Belias, Zalera, Ultima, Adrammelech, Ultima 2nd form, Ultima Demon
TAG = 'BA boss premium 2026-12-31'

# every story appearance (level) of each row, and whether it spawns as a monster
apps = {}
for r in BA.R:
    b = int(r['battle'])
    if 253 <= b <= 499 and r['team'] == 'enemy' and BA.by.get(b) and BA.by[b][0]['name'].startswith('Chapter'):
        j = int(r['job'])
        plv = next((x['party_level'] for x in BA.bat_rows if x['battle'] == b), 20)
        L = BA.lvl(r['level'], plv)
        if L >= 5: apps.setdefault(j, []).append((L, r['monster'] == '1'))   # level 1-4 rows are scene actors

def prem(j, L, mon, key, ours):
    return BA.unit(j, L, ours, mon)[key] / max(BA.unit(BA.KNIGHT, L, ours, False)[key], 0.01)

def err(j, key):
    return sum(abs(prem(j, L, m, key, True) / prem(j, L, m, key, False) - 1) for L, m in apps[j]) / len(apps[j])

def solve(j, field, rng, key):
    BA.OURJOB.setdefault(j, {})
    best = None
    for v in rng:
        BA.OURJOB[j][field] = str(v)
        e = err(j, key)
        if best is None or e < best[0] - 1e-9: best = (e, v)
    BA.OURJOB[j][field] = str(best[1])
    return best[1], best[0]

changes = {}
for j in HUMAN:
    if j not in apps: continue
    before = err(j, 'HP'); old = BA.job(j, True)['HPGrowth']
    v, e = solve(j, 'HPGrowth', range(10, 31), 'HP'); changes.setdefault(j, {})['HPGrowth'] = (old, v, before, e)
for j in LUCAVI_HP:
    if j not in apps: continue
    before = err(j, 'HP'); old = BA.job(j, True)['HPMultiplier']
    v, e = solve(j, 'HPMultiplier', range(20, 256), 'HP'); changes.setdefault(j, {})['HPMultiplier'] = (old, v, before, e)
for j in LUCAVI_PA:
    if j not in apps: continue
    before = err(j, 'PA'); old = BA.job(j, True)['PAMultiplier']
    v, e = solve(j, 'PAMultiplier', range(50, 256), 'PA'); changes.setdefault(j, {})['PAMultiplier'] = (old, v, before, e)

for j, c in changes.items():
    for f, (old, new, b, e) in c.items():
        print(f'job {j:>3} {BA.JOBNAME.get(j, ""):24} {f:14} {old:>3} -> {new:>3}   premium off by {b:.1%} -> {e:.1%}')

# BA5 check: every boss appearance within 5%
bad = []
for j in set(HUMAN + LUCAVI_HP + LUCAVI_PA):
    for L, m in apps.get(j, []):
        for key in ('HP', 'PA'):
            k = prem(j, L, m, key, True) / prem(j, L, m, key, False)
            if j in HUMAN and key == 'PA': continue   # human bosses' PA premium was not changed (kept or higher)
            if j in LUCAVI_HP + LUCAVI_PA and key == 'HP' and j not in LUCAVI_HP: continue
            if abs(k - 1) > 0.05: bad.append((j, L, key, round(k, 2)))
print('BA5: outside 5%:', bad or 'none')

if '--write' in sys.argv:
    for path in (os.path.join(BA.LIVE, 'JobData.xml'), os.path.join(BA.BASE, 'JobData.xml')):
        raw = open(path, 'rb').read(); bom = raw.startswith(b'\xef\xbb\xbf'); s = raw.decode('utf-8-sig')
        nl = '\r\n' if '\r\n' in s else '\n'
        for j, c in changes.items():
            m = re.search(r'(<Job>\s*<Id>%d</Id>.*?)(\s*</Job>)' % j, s, re.S)
            block = m.group(1)
            for f, (old, new, b, e) in c.items():
                prev = re.search(r'<%s>\d+</%s> <!-- %s: was (\d+)' % (f, f, re.escape(TAG)), block)
                line = f'<{f}>{new}</{f}> <!-- {TAG}: was {prev.group(1) if prev else old} -->'
                if re.search(r'<%s>' % f, block):
                    block = re.sub(r'<%s>\d+</%s>[^\r\n]*' % (f, f), line, block, count=1)
                else:
                    indent = re.search(r'([ \t]*)<Id>', block).group(1)
                    block = block + nl + indent + line
            s = s[:m.start()] + block + m.group(2) + s[m.end():]
        open(path, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
        print('wrote', path)
