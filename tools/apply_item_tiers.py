"""Runs item_tiers.py on all four item.en.nxd copies of the mod (round trip through FF16Tools' sqlite).
Usage: python -I -X utf8 tools/apply_item_tiers.py <FF16Tools.CLI.exe> <work dir>"""
import os, shutil, subprocess, sys
MOD = 'E:/Dev/FFT/Regabonds Rebalance/FFT.Regabonds.Rebalance'
NXD = 'FFTIVC/data/enhanced/nxd'
COPIES = [f'{MOD}/{NXD}', f'{MOD}/Options/Text/Regabond/{NXD}',
          f'{MOD}/Options/FormulaText/Items/Regabond/{NXD}', f'{MOD}/Options/FormulaText/Items/Vanilla/{NXD}']
tool, work = sys.argv[1], sys.argv[2]
here = os.path.dirname(os.path.abspath(__file__))
def run(*a): subprocess.run([tool, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for n, d in enumerate(COPIES):
    src = os.path.join(work, f'in{n}'); shutil.rmtree(src, ignore_errors=True); os.makedirs(src)
    shutil.copy(os.path.join(d, 'item.en.nxd'), src)
    db = os.path.join(work, f'item{n}.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', src, '-o', db)
    subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.join(here, 'item_tiers.py'), db], check=True)
    out = os.path.join(work, f'out{n}'); shutil.rmtree(out, ignore_errors=True); os.makedirs(out)
    run('sqlite-to-nxd', '-i', db, '-o', out)
    made = [f for f in os.listdir(out) if f.lower() == 'item.en.nxd']
    if not made: sys.exit(f'no item.en.nxd made for {d}: {os.listdir(out)}')
    shutil.copy(os.path.join(out, made[0]), os.path.join(d, 'item.en.nxd'))
    print('updated', d)
