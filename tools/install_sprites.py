"""Copies the prestige jobs' own sprites (B4 stage 2) from art/ into the mod folder, for the local install only.

The art is third-party (FFHacktics, see art/CREDITS.md). Since 2027-01-01 (used with credit, Regabond) the converted
files ship with the mod; only the face part files (copies of a game file) stay git-ignored (the mod makes them itself
from the player's game at the first encounter since 2027-01-01, src/RegabondMod/GameFiles.cs):
  FFT.Regabonds.Rebalance/Sprites/pal_<sprite>.bin            the set's 16 palettes (first 0x200 bytes of its .spr)
  FFT.Regabonds.Rebalance/FFTIVC/data/enhanced/system/ffto/g2d/tex_<N>.bin   the HD sheet pair: the .bmp's 256x488
      sheet at 2x with Scale2xSFX (Regabond 2027-01-01, was Scale2x), colour numbers kept (also written to art/hd)
  FFT.Regabonds.Rebalance/FFTIVC/data/enhanced/ui/ffto/common/face/texture/wldface_<sprite>_<08..12>_uitx.tex
      B6 faces: the set's small classic portrait (32x48, lying sideways at (80,456) in the .bmp), turned upright,
      Scale2xSFX twice to 128x192, one file per portrait palette row 8..12 (the game picks the row by team colour).
      Made with FF16Tools.CLI img-conv (Nenkai, part of Mod Studio), from a 32-bit TGA.
Sprite numbers and HD entries follow research/sprite_spec.md and PrestigeLooks.Own.
Run: python tools/install_sprites.py
"""
import os, shutil, struct, subprocess, sys, tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, 'art')
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
G2D = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'system', 'ffto', 'g2d')
PAL = os.path.join(MOD, 'Sprites')
FACE = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'ui', 'ffto', 'common', 'face', 'texture')
PARTS = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'ui', 'ffto', 'common', 'face', 'textureparts')
# The stock face part file (game data, read from Mod Studio's unpacked copy at install time, never committed): a 520x388
# atlas of eight 128x192 cells, Eye00-02 at (1,1), (131,1), (261,1); Mouth00-03 at (1,195) .. (391,195); All at (391,1).
STOCK_PARTS = os.path.join(os.path.dirname(ROOT), 'Tools', 'The-Ivalice-Chronicles-Mod-Studio-0.13.1', 'local_data',
                           'UnpackedGame', 'ui', 'ffto', 'common', 'face', 'textureparts', 'wldface_115_08_uitx.utexpt')
CELLS_EYE = [(1, 1), (131, 1), (261, 1)]
CELLS_MOUTH = [(1, 195), (131, 195), (261, 195), (391, 195)]
CELL_ALL = (391, 1)
FF16 = os.path.join(os.path.dirname(ROOT), 'Tools', 'The-Ivalice-Chronicles-Mod-Studio-0.13.1', 'tools', 'FF16Tools',
                    'win-x64', 'FF16Tools.CLI.exe')


def read_bmp8(path):
    """8-bit uncompressed BMP -> (width, height, rows top-down of colour indices)."""
    d = open(path, 'rb').read()
    off, = struct.unpack_from('<I', d, 10)
    w, h, _, bpp, comp = struct.unpack_from('<iiHHI', d, 18)
    assert bpp == 8 and comp == 0, path
    stride = (w + 3) & ~3
    rows = [d[off + y * stride: off + y * stride + w] for y in range(abs(h))]
    return w, abs(h), rows[::-1] if h > 0 else rows


def scale2x(img):
    h, w = len(img), len(img[0])
    out = [[0] * (2 * w) for _ in range(2 * h)]
    for y in range(h):
        for x in range(w):
            p = img[y][x]
            a = img[y - 1][x] if y else p; b = img[y][x + 1] if x < w - 1 else p
            c = img[y][x - 1] if x else p; d = img[y + 1][x] if y < h - 1 else p
            e0 = c if c == a and c != d and a != b else p
            e1 = a if a == b and a != c and b != d else p
            e2 = c if d == c and d != b and c != a else p
            e3 = b if b == d and b != a and d != c else p
            out[2 * y][2 * x], out[2 * y][2 * x + 1], out[2 * y + 1][2 * x], out[2 * y + 1][2 * x + 1] = e0, e1, e2, e3
    return out


def scale2x_sfx(img):
    """Scale2xSFX (Sp00kyFox's refinement of Scale2x): like Scale2x, but a corner also checks one pixel further along the
    edge, so single-pixel details (eyes, buckles) survive and stair-steps come out cleaner. Picks only existing colour
    numbers, so palettes and the transparent colour 0 stay exact."""
    h, w = len(img), len(img[0])
    def g(y, x):
        return img[min(max(y, 0), h - 1)][min(max(x, 0), w - 1)]
    out = [[0] * (2 * w) for _ in range(2 * h)]
    for y in range(h):
        for x in range(w):
            E = g(y, x); B = g(y - 1, x); D = g(y, x - 1); F = g(y, x + 1); H = g(y + 1, x)
            A = g(y - 1, x - 1); C = g(y - 1, x + 1); G = g(y + 1, x - 1); I = g(y + 1, x + 1)
            J = g(y - 2, x); K = g(y, x - 2); L = g(y, x + 2); M = g(y + 2, x)
            e0 = D if (B == D and B != F and D != H and (E != A or E == C or E == G or A == J or A == K)) else E
            e1 = F if (B == F and B != D and F != H and (E != C or E == A or E == I or C == J or C == L)) else E
            e2 = D if (H == D and H != F and D != B and (E != G or E == A or E == I or G == K or G == M)) else E
            e3 = F if (H == F and H != D and F != B and (E != I or E == C or E == G or I == L or I == M)) else E
            o, o2 = out[2 * y], out[2 * y + 1]
            o[2 * x], o[2 * x + 1], o2[2 * x], o2[2 * x + 1] = e0, e1, e2, e3
    return out


def hd_sheets(bmp):
    """The .bmp's 256x488 sheet (colour numbers 0-15) at 2x: the two g2d entries, 4 bpp, left pixel in the low nibble."""
    w, h, rows = read_bmp8(bmp)
    assert (w, h) == (256, 488), bmp
    big = scale2x_sfx([[v & 15 for v in r] for r in rows])
    px = [v for r in big for v in r]
    raw = bytes(px[i] | (px[i + 1] << 4) for i in range(0, len(px), 2))
    return raw[:131072], raw[131072:]


def atlas(face, clear):
    """The 128x192 face in the stock part layout: whole in All, its top rows (0..123) in each eye cell and its bottom
    rows (117..191) in each mouth cell, like the stock faces; the rest of the atlas is the clear colour."""
    out = [[clear] * 520 for _ in range(388)]
    def put(cx, cy, y0, y1):
        for y in range(y0, y1):
            out[cy + y][cx:cx + 128] = face[y]
    put(*CELL_ALL, 0, 192)
    for c in CELLS_EYE: put(*c, 0, 124)
    for c in CELLS_MOUTH: put(*c, 117, 192)
    return out


def write_tga(path, img, pal, clear=0):
    h, w = len(img), len(img[0])
    with open(path, 'wb') as f:
        f.write(struct.pack('<BBBHHBHHHHBB', 0, 0, 2, 0, 0, 0, 0, 0, w, h, 32, 0x28))   # top-left origin, 8 alpha bits
        for row in img:
            for i in row:
                r, g, b = pal[i]
                f.write(bytes((b, g, r, 0 if i == clear else 255)))


def faces(sprite, bmp, spr):
    w, h, rows = read_bmp8(bmp)
    crop = [[rows[456 + y][80 + x] & 15 for x in range(48)] for y in range(32)]
    upright = [[crop[y][47 - x] for y in range(32)] for x in range(48)]     # rotate 90 degrees counter-clockwise
    big = scale2x_sfx(scale2x_sfx(upright))                                  # 128 x 192
    data = open(spr, 'rb').read(0x200)
    tmp = tempfile.mkdtemp(prefix='regaface_')
    for row in range(8, 13):
        pal = []
        for c in range(16):
            v, = struct.unpack_from('<H', data, row * 32 + c * 2)
            pal.append(((v & 31) * 255 // 31, ((v >> 5) & 31) * 255 // 31, ((v >> 10) & 31) * 255 // 31))
        tga = os.path.join(tmp, f'wldface_{sprite:03d}_{row:02d}_uitx.tga')
        clear = upright[0][0]                     # the background is the corner colour (not always 0)
        write_tga(tga, atlas(big, clear), pal, clear)
        if os.path.exists(STOCK_PARTS):
            parts = open(STOCK_PARTS, 'rb').read().replace(b'wldface_115_08', f'wldface_{sprite:03d}_{row:02d}'.encode())
            with open(os.path.join(PARTS, f'wldface_{sprite:03d}_{row:02d}_uitx.utexpt'), 'wb') as f: f.write(parts)
        subprocess.run([FF16, 'img-conv', '-i', tga], check=True, stdout=subprocess.DEVNULL)   # one file at a time
    n = 0
    for name in os.listdir(tmp):
        if name.endswith('.tex'):
            shutil.copyfile(os.path.join(tmp, name), os.path.join(FACE, name)); n += 1
    shutil.rmtree(tmp, ignore_errors=True)
    return n

# sprite, .spr name in art/, HD sheet prefix in art/hd/, first HD entry
SETS = [
    (88, 'paladin_m.spr', 'paladin_m', 982), (89, 'paladin_f.spr', 'paladin_f', 984),
    (90, 'Guardian Male.spr', 'Guardian_Male', 986), (91, 'Guardian Female.spr', 'Guardian_Female', 988),
    (92, 'Gambler_m.spr', 'Gambler_m', 990), (93, 'Gambler_w.spr', 'Gambler_w', 980),
    (94, 'Rogue_M.spr', 'Rogue_M', 2450), (95, 'Rogue_W.spr', 'Rogue_W', 2452),
    (156, 'Enchanter-M.spr', 'Enchanter-M', 2454), (157, 'Enchanter-F.spr', 'Enchanter-F', 2456),
]

def main():
    os.makedirs(G2D, exist_ok=True); os.makedirs(PAL, exist_ok=True); os.makedirs(FACE, exist_ok=True); os.makedirs(PARTS, exist_ok=True)
    done = 0
    for sprite, spr, hd, entry in SETS:
        sp = os.path.join(ART, spr)
        bmp = sp[:-4] + '.bmp'
        if not all(os.path.exists(p) for p in (sp, bmp)):
            print(f'sprite {sprite}: missing art, skipped'); continue
        sheets = hd_sheets(bmp)
        os.makedirs(os.path.join(ART, 'hd'), exist_ok=True)
        for i, data in enumerate(sheets):
            for path in (os.path.join(ART, 'hd', f'{hd}_sheet{i + 1}.bin'), os.path.join(G2D, f'tex_{entry + i}.bin')):
                with open(path, 'wb') as f: f.write(data)
        with open(sp, 'rb') as f: pal = f.read(0x200)
        with open(os.path.join(PAL, f'pal_{sprite:03d}.bin'), 'wb') as f: f.write(pal)
        if os.path.exists(FF16):
            if faces(sprite, bmp, sp) != 5: print(f'sprite {sprite}: faces incomplete')
        else:
            print(f'sprite {sprite}: no faces (missing .bmp or FF16Tools)')
        done += 1
    print(f'{done} of {len(SETS)} sprites written')
    return 0 if done else 1

if __name__ == '__main__':
    sys.exit(main())
