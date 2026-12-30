"""2.40.x the unique units' skills in the damage core (Regabond 2026-12-30, audit items 3 and 5; research/ability_audit.md):
Holy Sword (45), Crushing Blow (103), the Dark Sword Crush / Duskblade / Shadowblade (46-48) and MA x Y skills
(formula 78: Cloud's Limits, the breaths) are scaled by the core (x0.65, spread; DamageCore.cs). Powers here keep each
line's order: Holy Sword about 1.3-1.6x a normal attack, Crushing Blow 1.3x before the Dark Knight Brave multiplier,
Cloud's Limits on spell tiers (Braver tier 1 .. Cherry Blossom a -ja), Reis's breaths tier 2, Holy Breath top (moved to
formula 78), monster breaths about as before. Sets Y (and Holy Breath's formula) in every overrideabilityactiondata.nxd
copy. Idempotent.
Usage: python -I -X utf8 tools/unique_core.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
# Regabond 2026-12-30 (F2, F3, Judgment Blade): Holy Sword on flat knight swords (WP 8): single-target x2/3 (Cleansing 3,
# Northswain 2); the area ones at or near Agrias's own attack (Judgment Blade 0 = 1.0x, Hallowed Bolt and Divine
# Ruination 1 = 1.125x); Crushing Blow 2, Abyssal Blade 1.
POWER = {155: 0, 156: 3, 157: 2, 158: 1, 159: 1, 219: 2, 220: 1,   # Holy Sword (formula 45) +1 each; Crushing Blow (103)
         257: 4, 258: 6, 261: 8, 263: 9, 264: 11,         # Cloud: Braver, Cross Slash, Meteorain, Omnislash, Cherry Blossom (78)
         248: 5, 249: 5, 250: 5, 255: 10,                 # Reis: Ice/Fire/Thunder Breath (78), Holy Breath (now 78)
         337: 8, 338: 8, 339: 8, 334: 11, 347: 12,
         # formula map (research/formula_map.md): Heaven's line moved to formula 78 on spell tiers, constructs halved
         # (formula 66, now in the core), the Hydra line's Tri-Thunder / Tri-Flame and Nanoflare moved to formula 78
         # Heaven's line Y set so the ratio to a normal attack matches vanilla's at Lv30/50 (Regabond 2026-12-30)
         173: 9, 169: 10, 170: 11, 171: 11, 172: 12, 174: 16,
         351: 5, 352: 6, 353: 5, 354: 8,
         342: 6, 343: 9, 349: 10}       # monster breaths and Gigaflare kept about as before; Midgardsormr a top summon
# MP costs on Cloud's pattern (Regabond's: Braver / Cross Slash 5, Meteorain / Omnislash / Cherry Blossom 10): the lower
# tiers 5, the top tiers 10. Holy Sword already had 5 each; the Dark Knight's swords had none.
MP = {158: 10, 159: 10, 45: 5, 184: 5, 219: 5, 220: 10, 357: 10}
FORMULA = {255: 78,   # Holy Breath: formula 30 (MA x (MA + Y) / 2) -> 78 (MA x Y)
           184: 47,
           169: 78, 170: 78, 171: 78, 172: 78, 173: 78, 174: 78,   # Heaven's line: formula 30 (MA x (MA + Y) / 2)
           342: 78, 343: 78, 349: 78}                              # Tri-Thunder, Tri-Flame (94), Nanoflare (95): re-dispatched to 30   # Infernal Strike: formula 102 (PA x WP x 0.8, MP drain) -> 47 (Duskblade: PA x WP, MP drain), in the core
def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
for p in sorted(glob.glob(os.path.join(MOD, '**', 'overrideabilityactiondata.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0; t = 'OverrideAbilityActionData'
    for k, y in POWER.items():
        row = c.execute(f'select Y from {t} where Key=?', (k,)).fetchone()
        if row is None:
            c.execute(f'insert into {t} (Key, unused, Flags12, Flags34, Range, EffectArea, Vertical, Element, Formula, X, Y, '
                      'InflictStatus, CT, MPCost) values (?, 0, "[]", "[]", -1, -1, -1, -1, -1, -1, ?, -1, -1, -1)', (k, y)); n += 1
        elif row[0] != y:
            c.execute(f'update {t} set Y=? where Key=?', (y, k)); n += 1
    for k, m in MP.items():
        if c.execute(f'select MPCost from {t} where Key=?', (k,)).fetchone()[0] != m:
            c.execute(f'update {t} set MPCost=? where Key=?', (m, k)); n += 1
    for k, f in FORMULA.items():
        if c.execute(f'select Formula from {t} where Key=?', (k,)).fetchone()[0] != f:
            c.execute(f'update {t} set Formula=? where Key=?', (f, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} row(s): {os.path.relpath(p, MOD)}')
