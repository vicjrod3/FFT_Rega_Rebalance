"""Firestorm flakes (Regabond 2026-12-30): from the game's bg/textures/weather.tga (256x256 RGBA; top row = small, medium and
large flake in 64-px cells, then the rain splash frames), writes bg/textures/weather_fire.tga: the small flake becomes a bright
ember (hot yellow-white core, bright red edge), the medium and large flakes become dark grey ash. Everything else is unchanged.
Usage: python -I -X utf8 tools/firestorm_flakes.py <weather.tga from the game> <output weather_fire.tga>"""
import sys
from PIL import Image
src, dst = sys.argv[1:3]
im = Image.open(src).convert('RGBA'); px = im.load()
for y in range(64):
    for x in range(192):
        r, g, b, a = px[x, y]
        if a == 0: continue
        if x < 64:   # small flake -> ember: hotter where it is more opaque
            t = a / 255
            na = min(255, int(a * 1.6))   # Regabond 2026-12-30: burning bright red - saturated red edge, hot yellow-white core
            px[x, y] = (255, int(40 + 170 * t ** 2.5), int(12 + 110 * t ** 3), na)
        else:        # medium / large flake -> ash
            px[x, y] = (68, 64, 60, int(a * 0.85))
im.save(dst)
print('wrote', dst)
