# Art credits

Sprite files in this folder stay on the developer's PC (git-ignored) until their terms are confirmed to allow
redistribution. Only this file is published.

| Files | Use | Credit | Source |
|---|---|---|---|
| paladin_m.spr / .bmp, paladin_f.spr / .bmp | Holy Knight (planned, B4) | Sprites and palettes: **Lijj**. Male portrait: **Lijj**. Female portrait: **Twinees**. | FFHacktics sprite repository (Internet Archive copy), posted 2012-03-20, type 1 (standard human layout) |

Checked 2026-12-31:
- Both .spr files are the game's own classic layout, padded to 65,536 bytes: 16 palettes, rows 0–255, rows 456–487 at
  +0x8200, then the run-length stream.
- Rows 0–255 and 456–487 match the .bmp pixel for pixel.
- The .bmp files are 256×488 and use colours 0–15 (body) and 128–143 (portrait).
