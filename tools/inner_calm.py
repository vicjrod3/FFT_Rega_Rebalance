"""2.40.x Inner Calm (Regabond 2026-12-30: "Steal EXP can be used for Inner Calm"): ability 115 (was the Thief's Steal
EXP) becomes a Monk Martial Arts ability: self, Brave +10 and Faith -10 for the battle (PrayerHooks adds the Faith loss).
Same shape as tools/stand_fast.py: self target, formula 58 (Brave + Y), Steel's icon and voice. Sets row 115 in every
overrideabilityactiondata.nxd copy and the name, text, icon and JP cost in every ability.en.nxd copy. The Monk slot
(skillset 9, slot 9) and the Thief's removal (skillset 14, slot 8) are in JobCommandData.xml. Idempotent.
Usage: python -I -X utf8 tools/inner_calm.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
ID, JP = 115, 200
NAME = 'Inner Calm'
TEXT = ('Calms its mind, steadying its courage while letting go of faith, for the duration of battle.\n'
        '<color=151>Grants:</color> Brave +10\n<color=151>Lowers:</color> Faith -10')
ACTION = dict(Range=0, EffectArea=0, Vertical=0, Flags12='[2,16]', Flags34='[16,0]', Element=0, Formula=0x3A, X=0, Y=10,
              InflictStatus=0, CT=0, MPCost=0)
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def edit(pattern, fn):
    for p in sorted(glob.glob(os.path.join(MOD, '**', pattern), recursive=True)):
        d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
        db = os.path.join(WORK, 'db.sqlite')
        if os.path.exists(db): os.remove(db)
        run('nxd-to-sqlite', '-i', d, '-o', db)
        c = sqlite3.connect(db); n = fn(c); c.commit(); c.close()
        if n:
            out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
            run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
        print(f'{n} row(s): {os.path.relpath(p, MOD)}')
def action(c):
    t = 'OverrideAbilityActionData'
    row = c.execute(f'select {",".join(ACTION)} from {t} where Key=?', (ID,)).fetchone()
    if row is None:
        c.execute(f'insert into {t} (Key, unused, {",".join(ACTION)}) values (?, 0, {",".join("?" * len(ACTION))})',
                  (ID, *ACTION.values())); return 1
    if list(row) == list(ACTION.values()): return 0
    c.execute(f'update {t} set {",".join(k + "=?" for k in ACTION)} where Key=?', (*ACTION.values(), ID)); return 1
def text(c):
    t = '"Ability-en"'
    icon, voices = c.execute(f'select IconId, BattleVoiceIds from {t} where Key=151').fetchone()  # Steel's look
    want = (icon, NAME, TEXT, voices, JP)
    row = c.execute(f'select IconId, Name, Description, BattleVoiceIds, JpCost1 from {t} where Key=?', (ID,)).fetchone()
    if row is not None and tuple(row) == want: return 0
    c.execute(f'update {t} set IconId=?, Name=?, Description=?, BattleVoiceIds=?, JpCost1=? where Key=?', (*want, ID)); return 1
edit('overrideabilityactiondata.nxd', action)
edit('ability.en.nxd', text)
