"""2.40.x Stand Fast (Regabond 2026-12-30 picked "Bomblet only"): ability 226 (the Exploder's copy of Bomblet; the Exploder
now uses 225) becomes a Knight Arts of War ability: self; until its next turn no knockback, and Brave +10 to it and adjacent allies (aura)
(StandFast.cs). The action row copies Shout's self-target shape with Steel's formula 58 (Brave + Y, always lands).
Sets row 226 in every overrideabilityactiondata.nxd copy and the name, text, icon and JP cost in every ability.en.nxd
copy. The Arts of War slot (skillset 7, slot 9) and the Exploder's skillset are in JobCommandData.xml /
MonsterJobCommandData.xml, the JP cost and learn chance in AbilityData.xml. Idempotent.
Usage: python -I -X utf8 tools/stand_fast.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
ID, JP = 226, 200
NAME = 'Stand Fast'
TEXT = ('Plants its feet and rallies those beside it. Until its next turn it can\'t be knocked back, and it and every '
        'ally directly next to it fight bravely; an ally that steps away loses the bonus.\n<color=151>Grants:</color> Brave +10 (adjacent, until its next turn)')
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
