"""2.40.x: Throw (ThrowAim.cs) uses PA x WP, not Speed. Rewrites "Scaling:</color> Speed" to "Scaling:</color> PA"
in the shuriken and bomb rows (122-127) of every item.en.nxd copy. Idempotent. Usage: python -I -X utf8 tools/throw_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k, desc in c.execute('select Key, Description from "Item-en" where Key between 122 and 127').fetchall():
        new = desc.replace('Scaling:</color> Speed', 'Scaling:</color> PA')
        if new != desc: c.execute('update "Item-en" set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
