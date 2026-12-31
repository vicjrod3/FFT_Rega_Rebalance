"""Story battle start positions for the lesson-unit rule (research/battle_audit.md): each ENTD unit's real starting tile
and height. Story battles place their units with the battle event's WarpUnit (0x5F: unit id, x, y, level, facing); the
ENTD x/y is only a parking column. Reads through Mod Studio (GPL-3, as a library: battle_maps, event_scripts, entd,
map_classic) from its UnpackedGame copy.
Run: python -I -X utf8 tools/battle_positions.py <battle> [<battle> ...]
"""
import glob, os, sys
STUDIO = os.environ.get('STUDIO', 'E:/Dev/FFT/Tools/The-Ivalice-Chronicles-Mod-Studio-0.13.1')
sys.path.insert(0, STUDIO)
from pathlib import Path
from mod_studio import battle_maps as bm, event_scripts as es, map_classic as mc
G = os.path.join(STUDIO, 'local_data', 'UnpackedGame')
L = es.lengths_from_game(G)
maps = bm.read_battle_maps(G)

def terrain(number):
    for p in sorted(glob.glob(os.path.join(G, 'fftpack', 'map', f'map_map{number:03d}_*.bin'))):
        try:
            m = mc.read_mesh(open(p, 'rb').read())
        except Exception:
            continue
        if m.terrain is not None: return m.terrain

for b in map(int, sys.argv[1:]):
    units = {u.values['unit_id']: u for u in es.battle_units(G, b)}
    for sc in [s for s in maps.scenarios if s.battle == b]:
        p = Path(G) / es.script_relative(sc.number)
        if not p.exists(): continue
        warps = [es.operands(i) for i in es.read_script(p.read_bytes(), L).instructions if i.opcode == 0x5F]
        if not warps: continue
        T = terrain(sc.map)
        print(f'battle {b}, event {sc.number}, map {sc.map}' + (f' ({T.size_x}x{T.size_z})' if T else ''))
        for w in warps:
            u = units.get(w['unit'])
            if u is None: continue
            t = T.tile(w['x'], w['y'], w['level']) if T else None
            h = f"h {t.get('height') + t.get('slope_height') / 2:g}" if t else ''
            print(f"  slot {u.slot:2} job {u.values['main_job']:3} team {u.values['team']} lv {u.values['level']:3} "
                  f"at ({w['x']},{w['y']}) level {w['level']} {h}")
        break
