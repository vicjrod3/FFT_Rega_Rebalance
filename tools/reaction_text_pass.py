"""Reaction description pass (Regabond, 2026-12-22; 2.9.7): each Brave-rolled reaction gets a terse trigger line,
"Trigger: Low Brave." for the defensive ones (ReactionHooks.Defensive, chance 100 - Brave) or "Trigger: High Brave."
for the rest. First Strike's text says the attacker still acts. Idempotent: an old Trigger line is replaced.

Usage: python -I -X utf8 tools/reaction_text_pass.py <FF16Tools.CLI.exe> <work dir>
Edits Options/Text/Regabond/.../ability.en.nxd and the FFTIVC copy (each on its own); rerun gen_formula_text.py after.
"""
import os, re, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
MOD = 'FFT.Regabonds.Rebalance'
NXD = 'FFTIVC/data/enhanced/nxd'
FILES = [f'{MOD}/Options/Text/Regabond/{NXD}/ability.en.nxd', f'{MOD}/{NXD}/ability.en.nxd']
LIMIT = 212
LOW = {425, 426, 427, 428, 431, 432, 433, 438, 441, 444, 445}            # must match ReactionHooks.Defensive (id - 0x1A6 + 422)
HIGH = {422, 423, 424, 429, 430, 434, 435, 436, 437, 439, 442, 446, 451, 452, 453}
CAP = {425, 426, 427, 431, 433, 445, 451, 452}                         # must match ReactionHooks.Capped: "(max 80%)"
SHIRAHADORI = "When receiving a physical attack, the unit's parry rate is 80% of its bravery value."
FIRST_STRIKE = ('When about to receive certain attacks from a human unit within standard attack range, strikes '
                'preemptively. If the attacker survives and can still act, its attack goes ahead.')


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def visible(s): return len(re.sub(r'<[^>]+>', '', s))


def one(path, tag):
    d = os.path.join(WORK, tag); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(path, d)
    db = os.path.join(WORK, tag + '.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db)
    done, over = 0, []
    for k in sorted(LOW | HIGH):
        row = c.execute('select Description from "Ability-en" where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        desc = FIRST_STRIKE if k == 453 else SHIRAHADORI if k == 451 else row[0]
        desc = re.sub(r'\n?Trigger: (Low|High) Brave( \(max \d+%\))?\.', '', desc).rstrip()
        new = desc + '\n' + ('Trigger: Low Brave' if k in LOW else 'Trigger: High Brave') + (' (max 80%).' if k in CAP else '.')
        if visible(new) > LIMIT: over.append(k); continue
        if new != row[0]:
            c.execute('update "Ability-en" set Description=? where Key=?', (new, k)); done += 1
    c.commit()
    out = os.path.join(WORK, tag + '-out'); shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
    run('sqlite-to-nxd', '-i', db, '-o', out)
    shutil.copy(os.path.join(out, 'ability.en.nxd'), path)
    print(f'{path}: updated {done}; too long (skipped): {over}')


for i, f in enumerate(FILES): one(f, f'rt{i}')
