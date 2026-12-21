"""Ability description pass (Regabond text): adds missing statuses and one short line naming any TARGET stat the ability
reads, so players know whom to aim at (Regabond, 2026-12-21). Idempotent: a line already present isn't added again.

Usage: python -I -X utf8 tools/ability_text_pass.py <FF16Tools.CLI.exe> <ModStudio data dir> <work dir>
Edits FFT.Regabonds.Rebalance/Options/Text/Regabond/.../ability.en.nxd and the FFTIVC copy; rerun gen_formula_text.py after.
"""
import os, re, shutil, sqlite3, subprocess, sys

TOOL, STUDIO, WORK = sys.argv[1:4]
MOD = 'FFT.Regabonds.Rebalance'
NXD = 'FFTIVC/data/enhanced/nxd'
TEXT = f'{MOD}/Options/Text/Regabond/{NXD}/ability.en.nxd'
LIVE = f'{MOD}/{NXD}/ability.en.nxd'
OVERRIDE = f'{MOD}/Options/Spells/x1.3_Regabond/{NXD}/overrideabilityactiondata.nxd'
LIMIT = 212

# Statuses the text never mentioned (from the audit, 2026-12-21).
ADD_STATUS = {
    61: 'May inflict Slow.',            # Shiva
    219: 'May inflict Stop.',           # Crushing Blow
    276: 'May cover the target in Oil.',  # Bomblet
    310: 'May inflict Confuse.',        # Reckless Charge
    357: 'May inflict Slow.',           # Unholy Sacrifice
    360: 'May inflict Charm.',          # Plunder Heart
}
# The battle-code hook's target-Brave groups (WeaponHooks.cs).
RISES = {53, 55, 82, 104, 122, 124, 130, 133, 156, 159, 192, 227, 241, 243, 288, 304, 310}
FALLS = {58, 109, 116, 125, 132, 201, 228, 246, 251, 297, 311, 360}
BRAVE_TALK = {122: "Better with a brave caster.", 124: "Better with a brave caster.", 116: "Better with a timid caster."}


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def to_sqlite(path, name):
    d = os.path.join(WORK, name)
    shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    shutil.copy(path, d)
    db = os.path.join(WORK, name + '.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    return db


def formulas():
    cols, f = None, {}
    for line in open(os.path.join(STUDIO, 'AbilityActionDefaults.txt'), encoding='utf-8'):
        if line.startswith('#columns:'):
            cols = line.split(':', 1)[1].strip().split('|')
        elif line.strip() and not line.startswith('#'):
            p = dict(zip(cols, line.strip().split('|')))
            f[int(p['id'])] = int(p['Formula'])
    c = sqlite3.connect(to_sqlite(OVERRIDE, 'ov'))
    for k, v in c.execute('select Key, Formula from OverrideAbilityActionData'):
        if v is not None and v >= 0: f[k] = v
    return f


def target_line(k, f):
    if f == 36: return None  # Geomancy procs are exempt from the target-Brave rule
    if k in FALLS: return 'Less likely to land on brave targets.'
    if k in RISES: return 'More likely to land on brave targets.'
    if f == 31: return 'Stronger against low-Faith targets.'
    if f in (8, 10, 11, 12, 13, 14, 15, 16, 18, 21, 22, 23, 26, 27, 97): return "Uses the caster's and target's Faith."
    if f in (9, 14, 15, 16, 71, 77, 83): return "Based on the target's max HP."
    if f in (62, 23): return 'Leaves the target at 1 HP.'
    if f == 69: return "Deals the target's missing HP."
    if f in (22, 68): return "Based on the target's current MP."
    if f == 41: return 'Only works on the opposite sex.'
    return None


def visible(s): return len(re.sub(r'<[^>]+>', '', s))


def main():
    fs = formulas()
    db = to_sqlite(TEXT, 'txt')
    c = sqlite3.connect(db)
    added, over = 0, []
    for k, name, desc in c.execute('select Key, Name, Description from "Ability-en"').fetchall():
        if not desc or re.fullmatch(r'(A\d+|UNUSED|\s*)', desc.strip()): continue
        lines = []
        for extra in (ADD_STATUS.get(k), BRAVE_TALK.get(k), target_line(k, fs.get(k, -1))):
            if extra and extra.lower() not in desc.lower() and extra not in lines: lines.append(extra)
        if k in (41,) or 'opposite sex' in desc.lower():
            lines = [l for l in lines if l != 'Only works on the opposite sex.']
        if not lines: continue
        new = desc.rstrip() + '\n' + ' '.join(lines)
        if visible(new) > LIMIT: over.append((k, name, visible(new))); continue
        c.execute('update "Ability-en" set Description=? where Key=?', (new, k)); added += 1
    c.commit()
    out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
    run('sqlite-to-nxd', '-i', db, '-o', out)
    for dst in (TEXT, LIVE): shutil.copy(os.path.join(out, 'ability.en.nxd'), dst)
    print(f'updated {added} descriptions; too long (skipped): {over}')


main()
