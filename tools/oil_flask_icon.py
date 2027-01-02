"""P3 (Regabond 2027-01-02): Oil Flask (item 248) gets a black bomb icon: the game's Flameburst Bomb icon (item 125),
darkened to black with its highlights kept. The game finds an item's icons by id (ui/ffto/icon/equip_item/texture/
ei_<id>_uitx.tex, 100x100, and equip_item_s/texture/ei_s_<id>_uitx.tex, 48x48; the stock part files stay).
Made from game art, so the output is local only (git-ignored). Needs Pillow (the .re-venv has it).
Usage: <python with Pillow> -I tools/oil_flask_icon.py <FF16Tools.CLI.exe> <UnpackedGame dir> <work dir>"""
import os, shutil, subprocess, sys
from PIL import Image
TOOL, GAME, WORK = sys.argv[1:4]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
for sub, src, dst in (('equip_item', 'ei_125_uitx', 'ei_248_uitx'), ('equip_item_s', 'ei_s_125_uitx', 'ei_s_248_uitx')):
    w = os.path.join(WORK, sub); shutil.rmtree(w, ignore_errors=True); os.makedirs(w)
    shutil.copy(os.path.join(GAME, 'ui', 'ffto', 'icon', sub, 'texture', src + '.tex'), w)
    subprocess.run([TOOL, 'tex-conv', '-i', os.path.join(w, src + '.tex')], check=True, stdout=subprocess.DEVNULL)
    im = Image.open(os.path.join(w, src + '.dds')).convert('RGBA'); px = im.load()
    for y in range(im.size[1]):
        for x in range(im.size[0]):
            r, g, b, a = px[x, y]
            v = ((0.3 * r + 0.59 * g + 0.11 * b) / 255) ** 1.3 * 0.62   # dark, keeps the highlights
            px[x, y] = (int(255 * v * 0.92), int(255 * v * 0.92), int(255 * v), a)
    o = os.path.join(w, 'out'); os.makedirs(o)
    im.save(os.path.join(o, dst + '.tga'))
    subprocess.run([TOOL, 'img-conv', '-i', os.path.join(o, dst + '.tga')], check=True, stdout=subprocess.DEVNULL)
    out = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'ui', 'ffto', 'icon', sub, 'texture'); os.makedirs(out, exist_ok=True)
    shutil.copy(os.path.join(o, dst + '.tex'), out)
    print('wrote', os.path.relpath(os.path.join(out, dst + '.tex'), MOD))
