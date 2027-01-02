"""P14 armor pass text (Regabond 2027-01-02, research/armor_pass.md): the Chapter 1 starters Clothing and Hempen Robe
lose their evasion, the Barbut gains Immune: Blind; the Iron Helm's Sleep becomes Confuse; Ringmail, Adamant Vest, Brigandine and Silken Robe get their round-2 perks; Plate Mail trades Halves Earth for Evasion +5%. Exact-text edits in every item.en.nxd copy; running it again
changes nothing. HP / MP percents come from tools/armor_hp_percent.py.
Usage: python tools/p14_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
TOOL, WORK = sys.argv[1], sys.argv[2]
C = '<color=151>'
EDITS = {
    186: [(', Evasion +10%, Magic evasion +6%', '')],
    200: [(', Magic evasion +16%', '')],
    147: [('Immune:</color> Poison', 'Immune:</color> Blind')],  # Barbut: Poison -> Blind (Regabond 2027-01-02)
    146: [('Immune:</color> Sleep', 'Immune:</color> Confuse')],  # Iron Helm: Sleep -> Confuse (Regabond 2027-01-02)
    189: [('\n<color=151>Immune:</color> Oil', '')],  # Ringmail: no perk (Regabond 2027-01-02)
    191: [('Immune:</color> Immobilize', 'Halves:</color> Earth')],  # Adamant Vest (Regabond 2027-01-02)
    193: [('Evasion +7%', 'Evasion +11%'), ('\n<color=151>Immune:</color> Disable', '')],  # Brigandine (Regabond 2027-01-02)
    201: [('Magic evasion +9%', 'Magic evasion +14%'), ('\n<color=151>Immune:</color> Sleep', '')],  # Silken Robe (Regabond 2027-01-02)
    177: [('Max HP +144%, Move -1\n<color=151>Halves:</color> Earth', 'Max HP +144%, Evasion +5%, Move -1')],  # Plate Mail: Halves Earth -> Evasion +5%
}
ADD = {147: f'\n{C}Immune:</color> Blind'}  # appended once
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
os.makedirs(WORK, exist_ok=True)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'item.en.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); t = '"' + [r[0] for r in c.execute("select name from sqlite_master where type='table'") if not r[0].startswith('_')][0] + '"'
    n = 0
    for k in set(EDITS) | set(ADD):
        row = c.execute(f'select Description from {t} where Key=?', (k,)).fetchone()
        if not row or not row[0]: continue
        new = row[0]
        for a, b in EDITS.get(k, []): new = new.replace(a, b, 1)
        if k in ADD and 'Immune:' not in new: new += ADD[k]
        if new != row[0]: c.execute(f'update {t} set Description=? where Key=?', (new, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
