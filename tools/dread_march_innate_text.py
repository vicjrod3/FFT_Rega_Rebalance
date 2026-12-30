"""2.40.x Dread March as the Dark Knight's innate (Regabond 2026-12-30): the job text of job 160 (every job.en.nxd copy)
ends with "Innate: Dread March.", as other jobs' do, and the ability text of 511 (every ability.en.nxd copy) says it
stacks when a Dark Knight also equips it. Idempotent.
Usage: python -I -X utf8 tools/dread_march_innate_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
JOB_TAIL = ' Innate: Dread March.'
ABILITY = ('After moving, strikes fear into every foe within 2 tiles, lowering its bravery. Innate to Dark Knights; '
           'a Dark Knight that also equips it doubles the effect.\n<color=151>Inflicts:</color> Brave -3 (Shaken)')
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
def job(c):
    d = c.execute('select Description from "Job-en" where Key=160').fetchone()[0] or ''
    if d.endswith(JOB_TAIL): return 0
    c.execute('update "Job-en" set Description=? where Key=160', (d + JOB_TAIL,)); return 1
def ability(c):
    d = c.execute('select Description from "Ability-en" where Key=511').fetchone()[0]
    if d == ABILITY: return 0
    c.execute('update "Ability-en" set Description=? where Key=511', (ABILITY,)); return 1
edit('job.en.nxd', job)
edit('ability.en.nxd', ability)
