# Art credits

The prestige jobs' sprites and portraits are community sprites from the FFHacktics sprite repository
(https://ffhacktics.com, archived copies on the Internet Archive, https://web.archive.org/web/*/ffhacktics.com*). Regabond
confirmed on 2027-01-01 that they may be used with credit to their creators. The mod ships them converted for the HD
game (Scale2xSFX since 2027-01-01, was Scale2x; tools/install_sprites.py):
- `FFT.Regabonds.Rebalance/FFTIVC/data/enhanced/system/ffto/g2d/tex_980-991.bin, tex_2450-2457.bin` (HD sheets);
- `FFT.Regabonds.Rebalance/Sprites/pal_088-095.bin, pal_156-157.bin` (their palettes);
- `FFT.Regabonds.Rebalance/FFTIVC/data/enhanced/ui/ffto/common/face/texture/wldface_088-095, 156-157_*.tex` (portraits).

The original .spr / .bmp files and the preview PNGs in this folder stay on the developer's PC, as do files made from the
game's own data.

| Files | Use | Credit | Source |
|---|---|---|---|
| paladin_m.spr / .bmp, paladin_f.spr / .bmp | Holy Knight | Sprites and palettes: **Lijj**. Male portrait: **Lijj**. Female portrait: **Twinees**. | FFHacktics sprite repository (Internet Archive copy), posted 2012-03-20, type 1 (standard human layout) |
| Rogue_M / Rogue_W (.spr, .bmp) | Sacred Blade | Sprites: **R999**. Portraits and palettes: **Lijj**. | FFHacktics (IA archive), 2012-02-24, type 2 (robed layout) |
| Guardian Male / Guardian Female (.spr, .bmp) | Divine Knight | Sprites: **Kagebunji**. Male portrait and palettes: **Mav**. Female portrait: **Twinees**; female palettes: **Kagebunji**. | FFHacktics, 2011-11-02, type 1 |
| Enchanter-M / Enchanter-F (.spr, .bmp) | Seer | Sprites: **R999**. Portraits: **Celdia, RavenOfRazgriz, Square-Enix**. Palettes: **Celdia, RavenOfRazgriz**. | FFHacktics, 2011-11-02, type 2 |
| Gambler_m / Gambler_w (.spr, .bmp) | Machinist | Male: sprite **MiKeMiTchi, Mando**, portrait **MiKeMiTchi**. Female: sprite **R999**, portrait **Mav, Mando**. No palette credit listed. | FFHacktics, 2012-07-25; male type 1, female type 2 |

Checked 2026-12-31:
- Both .spr files are the game's own classic layout, padded to 65,536 bytes: 16 palettes, rows 0–255, rows 456–487 at
  +0x8200, then the run-length stream.
- Rows 0–255 and 456–487 match the .bmp pixel for pixel.
- The .bmp files are 256×488 and use colours 0–15 (body) and 128–143 (portrait).

Checked 2026-12-31 (Rogue, Guardian, Enchanter):
- Same classic layout as the Paladin, with 5 body and 5 portrait palettes each.
- Rogue_M.bmp has a few stray colour numbers (174, 193, 205) in its small portrait corner. The .spr is correct, and
  the game doesn't draw that corner in HD.
- Rogue is type 2 while its parent Thief is type 1. The body type follows the sprite number (sprite attribute table,
  0x673300, byte 1 = 1 for robed), so Sacred Blade's own sprite rows will be set to type 2.
- Guardian (type 1) matches Monk; Enchanter (type 2) matches Arithmetician.
- All HD sheets are in art/hd/ (Scale2xSFX).

Checked 2026-12-31 (Gambler):
- Classic layout. The male has 8 body and 8 portrait palettes, the female 6 + 6.
- The male is type 1 and the female type 2, so each gets its own body type through its own sprite row, the same way
  as Rogue.
- HD sheets are in art/hd/ (Scale2xSFX).
