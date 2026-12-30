"""2.41.x Guardian (Regabond 2026-12-30 picked A2) and Defend for every unit (D1 + E2).
- Ability 483 (the unused support row "A483") becomes Guardian: the unit and every ally directly next to it can't
  have equipment broken or stolen (SafeguardAura.cs lends the game's own Safeguard bit). Icon of Safeguard (475).
  The Squire learns it in Fundaments' RSM slot 4 (JobCommandData.xml), which held Evasive Stance.
- Evasive Stance (479): every unit now has the command (DefendAll.cs), so the support's text says what it still adds.
Sets the name, text, icon and JP cost in every ability.en.nxd copy. Idempotent.
Usage: python -I -X utf8 tools/guardian.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
ROWS = {
    483: dict(icon_from=475, Name='Guardian', JpCost1=250,
              Description='Keeps watch over the gear of those nearby. The unit and every ally directly next to it '
                          'can\'t have equipment destroyed or stolen.\n<color=151>Grants:</color> Safeguard (self and adjacent allies)'),
    479: dict(icon_from=None, Name='Evasive Stance', JpCost1=20,
              Description='Every unit has the Evasive Stance command: until its next turn it greatly raises parry and '
                          'evasion, and the unit takes 25% less damage. Equipped, this also lets the unit choose the '
                          'stance on its own under Auto-battle.'),
}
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
def text(c):
    t = '"Ability-en"'; n = 0
    for key, r in ROWS.items():
        icon = c.execute(f'select IconId from {t} where Key=?', (r['icon_from'] or key,)).fetchone()[0]
        want = (icon, r['Name'], r['Description'], r['JpCost1'] & 0xFF, r['JpCost1'] >> 8)  # cost = JpCost1 + 256 x JpCost2
        row = c.execute(f'select IconId, Name, Description, JpCost1, JpCost2 from {t} where Key=?', (key,)).fetchone()
        if row is not None and tuple(row) == want: continue
        c.execute(f'update {t} set IconId=?, Name=?, Description=?, JpCost1=?, JpCost2=? where Key=?', (*want, key)); n += 1
    return n
edit('ability.en.nxd', text)
