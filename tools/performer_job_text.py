"""2.39.0: Performer job description (jobs 91 and 92) in every job.en.nxd: instant songs, dances, innate (2.39.1: instant actions keep a dance going, was Defense Boost).
Idempotent. Usage: python -I -X utf8 tools/performer_job_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
DESC = ("A warrior whose voice and movements are a weapon. Songs are sung in an instant to aid nearby allies; dances go "
        "on each turn to hinder nearby foes. Innate: instant actions, songs included, keep a dance going.")
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'job.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k in (91, 92):
        old = c.execute('select Description from "Job-en" where Key=?', (k,)).fetchone()[0]
        if old is not None and 'Performance' in (old or '') and old != DESC or old and 'Innate' in old and old != DESC and k in (91, 92):
            c.execute('update "Job-en" set Name=?, Description=? where Key=?', ('Performer', DESC, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
