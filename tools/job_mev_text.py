"""Job magick evasion in the job descriptions (Regabond 2027-01-02): appends " Magick evasion N%." for every job whose
value in JobMagickEvasion.txt is above 0, in job.en.nxd and the Regabond job-text copies (the Vanilla copies keep the
game's text). Running it again changes nothing; a changed value replaces the old sentence.
Usage: python tools/job_mev_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, re, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
V = {}
for l in open(os.path.join(MOD, 'JobMagickEvasion.txt'), encoding='utf-8'):
    t = l.split('#')[0].split()
    if len(t) >= 2 and t[0].isdigit(): V[int(t[0])] = int(t[1])
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
os.makedirs(WORK, exist_ok=True)
files = [p for p in glob.glob(os.path.join(MOD, '**', 'job.en.nxd'), recursive=True) if 'Vanilla' not in p]
for p in sorted(files):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k, desc in c.execute(f'select Key, Description from {t}').fetchall():
        if not desc: continue
        base = re.sub(r' Magick evasion \d+%\.$', '', desc)
        new = base + (f' Magick evasion {V[k]}%.' if V.get(k, 0) > 0 else '')
        if new != desc: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
