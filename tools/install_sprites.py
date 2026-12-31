"""Copies the prestige jobs' own sprites (B4 stage 2) from art/ into the mod folder, for the local install only.

The art is third-party (FFHacktics, see art/CREDITS.md) and stays out of the repo until its terms are read, so every
file written here is git-ignored:
  FFT.Regabonds.Rebalance/Sprites/pal_<sprite>.bin            the set's 16 palettes (first 0x200 bytes of its .spr)
  FFT.Regabonds.Rebalance/FFTIVC/data/enhanced/system/ffto/g2d/tex_<N>.bin   the Scale2x HD sheet pair (art/hd)
Sprite numbers and HD entries follow research/sprite_spec.md and PrestigeLooks.Own.
Run: python tools/install_sprites.py
"""
import os, shutil, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, 'art')
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
G2D = os.path.join(MOD, 'FFTIVC', 'data', 'enhanced', 'system', 'ffto', 'g2d')
PAL = os.path.join(MOD, 'Sprites')

# sprite, .spr name in art/, HD sheet prefix in art/hd/, first HD entry
SETS = [
    (88, 'paladin_m.spr', 'paladin_m', 982), (89, 'paladin_f.spr', 'paladin_f', 984),
    (90, 'Guardian Male.spr', 'Guardian_Male', 986), (91, 'Guardian Female.spr', 'Guardian_Female', 988),
    (92, 'Gambler_m.spr', 'Gambler_m', 990), (93, 'Gambler_w.spr', 'Gambler_w', 980),
    (94, 'Rogue_M.spr', 'Rogue_M', 2450), (95, 'Rogue_W.spr', 'Rogue_W', 2452),
    (156, 'Enchanter-M.spr', 'Enchanter-M', 2454), (157, 'Enchanter-F.spr', 'Enchanter-F', 2456),
]

def main():
    os.makedirs(G2D, exist_ok=True); os.makedirs(PAL, exist_ok=True)
    done = 0
    for sprite, spr, hd, entry in SETS:
        sp = os.path.join(ART, spr)
        s1, s2 = (os.path.join(ART, 'hd', f'{hd}_sheet{i}.bin') for i in (1, 2))
        if not all(os.path.exists(p) for p in (sp, s1, s2)):
            print(f'sprite {sprite}: missing art, skipped'); continue
        if os.path.getsize(s1) != 131072 or os.path.getsize(s2) != 118784:
            print(f'sprite {sprite}: HD sheet has the wrong size, skipped'); continue
        with open(sp, 'rb') as f: pal = f.read(0x200)
        with open(os.path.join(PAL, f'pal_{sprite:03d}.bin'), 'wb') as f: f.write(pal)
        shutil.copyfile(s1, os.path.join(G2D, f'tex_{entry}.bin'))
        shutil.copyfile(s2, os.path.join(G2D, f'tex_{entry + 1}.bin'))
        done += 1
    print(f'{done} of {len(SETS)} sprites written')
    return 0 if done else 1

if __name__ == '__main__':
    sys.exit(main())
