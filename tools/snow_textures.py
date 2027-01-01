"""Snowy ground textures for random battlegrounds (Regabond 2027-01-01, research/snow_maps.md route B).

Reads the game's own colour texture of each chosen random map (an unpacked copy, read-only) and writes a snow-covered
copy next to where the mod's files go: grass and light paths turn white, rock, wood and dark soil stay. The mod's DLL
(Weather.cs) makes the map load ask for the _snow copy when the battle's weather roll is Snow.

The output is derived from game art, so it stays local (ignored by git). Since 2027-01-01 the mod makes the same files
itself from the player's game (src/RegabondMod/GameFiles.cs, byte-identical output); this tool is for development.

Run: python -I tools/snow_textures.py [unpacked bg/textures folder [map ids...]]
"""
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
SRC = sys.argv[1] if len(sys.argv) > 1 else \
    'E:/Dev/FFT/Tools/The-Ivalice-Chronicles-Mod-Studio-0.13.1/local_data/UnpackedGame/bg/textures'
OUT = os.path.join(ROOT, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'data', 'enhanced', 'bg', 'textures')

# Every random battleground that can snow: with seasons (2027-01-01) winter turns rain weight into snow, so all but
# Mount Bervenia (75) and the deserts Zeklaus (76) and Beddha (82), which have no rain or snow weight.
MAPS = [71, 72, 74, 77, 78, 79, 80, 81, 83, 84, 85, 86, 87, 88, 89, 90]


def snow_amount(r, g, b):
    """0..1: how much of this texel becomes snow."""
    if g > r * 1.02 and g > b * 1.1:                      # grass: green leads
        k = min(1.0, (g - max(r, b * 1.1)) / 18 + 0.55)
    elif r > g > b and r - b > 50 and r + g + b > 330:    # light sandy paths
        k = 0.6
    else:
        return 0.0
    return k * 0.92


def build_lut():
    """The filter depends only on the colour, so it is computed once per distinct texel (dictionary cache)."""
    return {}


def convert(m):
    name = f'gt_0_map{m:03d}_map_color.tga'
    d = bytearray(open(os.path.join(SRC, f'{m:03d}', name), 'rb').read())
    idl, cmap, itype = d[0], d[1], d[2]
    w, h, bpp, desc = struct.unpack_from('<HHBB', d, 12)
    if itype != 2 or cmap != 0 or bpp not in (24, 32):
        raise SystemExit(f'{name}: not an uncompressed true-colour TGA (type {itype}, {bpp} bpp)')
    off, bp = 18 + idl, bpp // 8
    cache = {}
    changed = 0
    for p in range(off, off + w * h * bp, bp):
        key = (d[p], d[p + 1], d[p + 2])
        v = cache.get(key)
        if v is None:
            b, g, r = key
            k = snow_amount(r, g, b)
            v = None if k == 0 else (int(b * (1 - k) + (246 + b * .04) * k), int(g * (1 - k) + (234 + g * .08) * k),
                                     int(r * (1 - k) + (228 + r * .1) * k))
            cache[key] = v if v is not None else False
        if v:
            d[p], d[p + 1], d[p + 2] = v
            changed += 1
    os.makedirs(os.path.join(OUT, f'{m:03d}'), exist_ok=True)
    dst = os.path.join(OUT, f'{m:03d}', name.replace('_map_color.tga', '_map_color_snow.tga'))
    open(dst, 'wb').write(d)
    print(f'map {m}: {w}x{h} {bpp} bpp, {changed * 100 // (w * h)}% of texels snowed -> {os.path.relpath(dst, ROOT)}')


for m in ([int(a) for a in sys.argv[2:]] or MAPS):
    convert(m)
