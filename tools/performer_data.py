"""Performer rework data (Regabond, 2026-12-29; research/performer_rework.md). Idempotent.
- Songs (86 Seraph Song, 89 Battle Chant, 91 Nameless Song): instant (CT 0, not a performance: flag byte 3 bit 0x04
  cleared), radius 4 around the performer.
- Finale (92): instant, one ally within 4 (a tile is chosen: byte 1 cleared).
- Dances: radius 6; Magick Melody (96, was Polka) radius 8 on the performer's side (area byte 0x80, was 0x40 enemies).
- Status rows (ItemOptionsData 29-31, empty before): 29 Distracting Dance (98), 30 Slow Dance (95), 31 Last Waltz (99).
Writes every overrideabilityactiondata.nxd (base + the four Options/Spells copies).
Usage: python -I -X utf8 tools/performer_data.py <FF16Tools.CLI.exe> <work dir>
"""
import glob, os, shutil, sqlite3, subprocess, sys

TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
T = 'OverrideAbilityActionData'
SONG = dict(Range=0, EffectArea=4, Flags34='[0,-1]', CT=0)
SURE = dict(SONG, X=100)  # 2.39.1: seen live, Battle Chant's vanilla hit chance missed 4 of 5 allies
ROWS = {86: SONG, 89: SURE, 91: SURE,
        92: dict(Range=4, EffectArea=0, Vertical=3, X=100, Flags12='[0,-1]', Flags34='[0,-1]', CT=0),
        93: dict(EffectArea=6), 94: dict(EffectArea=6), 95: dict(EffectArea=6, InflictStatus=30),
        96: dict(EffectArea=8, Flags12='[-1,128]', X=100), 97: dict(EffectArea=6),
        98: dict(EffectArea=6, InflictStatus=29), 99: dict(EffectArea=6, InflictStatus=31)}


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


for p in sorted(glob.glob(os.path.join(MOD, '**', 'overrideabilityactiondata.nxd'), recursive=True)):
    d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
    db = os.path.join(WORK, 'db.sqlite')
    if os.path.exists(db): os.remove(db)
    run('nxd-to-sqlite', '-i', d, '-o', db)
    c = sqlite3.connect(db); n = 0
    for k, f in ROWS.items():
        if c.execute(f'select 1 from {T} where Key=?', (k,)).fetchone() is None:
            c.execute(f"insert into {T} (Key,unused,Flags12,Flags34,Range,EffectArea,Vertical,Element,Formula,X,Y,InflictStatus,CT,MPCost) "
                      "values (?,0,'[]','[]',-1,-1,-1,-1,-1,-1,-1,-1,-1,-1)", (k,))
        for col, v in f.items():
            if c.execute(f'select {col} from {T} where Key=?', (k,)).fetchone()[0] != v:
                c.execute(f'update {T} set {col}=? where Key=?', (v, k)); n += 1
    c.commit(); c.close()
    if n:
        out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
        run('sqlite-to-nxd', '-i', db, '-o', out)
        shutil.copy(os.path.join(out, os.path.basename(p)), p)
    print(f'{n} value(s): {os.path.relpath(p, MOD)}')
