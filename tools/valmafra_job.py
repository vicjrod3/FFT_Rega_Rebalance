"""Valmafra's job (Regabond 2026-12-31 picked V1 "Sacred Blade"; research/valmafra_job.md). Text side: job 33's name,
description and job command (142) in every job.en.nxd copy, and skillset 142's name and description in every
jobcommand.en.nxd copy (icon and the other columns copied from Black Magicks, 11). The skillset itself is in
JobCommandData.xml, the stats in JobData.xml, and job 33's skillset byte is set at runtime (ValmafraJob.cs). Idempotent.
Usage: python -I -X utf8 tools/valmafra_job.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
JOB, CMD = 33, 142
JOB_NAME = 'Sacred Blade'
JOB_TEXT = ('A mage of the Church on the surface, an assassin underneath. The job command Sacred Rites lets the sacred '
            'blade strike from the shadows with forbidden rites of death and doubt.')
CMD_NAME = 'Sacred Rites'
CMD_TEXT = ('Sacred blade job command. Rites the Church teaches its hidden blades: death, poison, doubt and a stolen '
            'heart.')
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
    t = '"Job-en"'
    row = c.execute(f'select Name, Description, "jobcommand+Id" from {t} where Key=?', (JOB,)).fetchone()
    if row is None or tuple(row) == (JOB_NAME, JOB_TEXT, CMD): return 0
    c.execute(f'update {t} set Name=?, Description=?, "jobcommand+Id"=? where Key=?', (JOB_NAME, JOB_TEXT, CMD, JOB)); return 1
def cmd(c):
    t = '"JobCommand-en"'
    icon, u14 = c.execute(f'select IconId, Unknown14 from {t} where Key=11').fetchone()
    row = c.execute(f'select Name, Description, IconId from {t} where Key=?', (CMD,)).fetchone()
    if row is None:
        c.execute(f'insert into {t} (Key, DLCFlags, IconId, Name, Description, Unknown14, Unknown1C, UiDialogId) values (?,0,?,?,?,?,0,0)', (CMD, icon, CMD_NAME, CMD_TEXT, u14)); return 1
    if tuple(row) == (CMD_NAME, CMD_TEXT, icon): return 0
    c.execute(f'update {t} set Name=?, Description=?, IconId=?, Unknown14=? where Key=?', (CMD_NAME, CMD_TEXT, icon, u14, CMD)); return 1
edit('job.en.nxd', job)
edit('jobcommand.en.nxd', cmd)
