# Firestorm visuals: where the snowflakes live (2026-12-29, research only, nothing shipped)

Firestorm effect (decided by Regabond 2026-12-29): Fire +25%, Ice -25%. The look Regabond asked for is the snow
flakes recoloured as embers. This note records where the flakes come from and how a per-battle swap could work.

## The file
- **bg/textures/weather.tga** in data/enhanced/0000.pac (found with FF16Tools list-files/unpack, read-only).
- Plain TGA, uncompressed, 256 x 256, 32-bit RGBA (type 2, alpha 8 bits). Not palettized.
- Contents: the top row holds three soft round flakes (small, medium, large), grey (102,102,102) with soft alpha.
  The second row holds four frames of the rain splash. The bottom half is empty. Rain streaks are not in the
  texture (they are drawn without it).
- Drafts (outside the repo, game art is not committed): E:\Dev\FFT\weather-draft\ (original copy, an ember
  version with the flake row set to orange (255,120,30) and alpha kept, and side-by-side previews).

## Who loads it
- The only code reference is in CharaRenderer_Init (0x1400D4648, see the skeewirt reference): it loads
  bg/textures/weather.tga by name (loader 0x1403CAC84) and keeps the texture object at
  [[0x143CC96B8] + 0x24278] + 0xC5F0 (RVA of the global 0x3CC96B8).
- The texture binder at 0x14041E900 hands that object to the draw for texture ids 0x1E and 0x20 (falls back to
  the LUT texture at +0xC5E0 when the slot is empty). It reads the slot every time it binds, so a changed pointer
  takes effect on the next draw.

## Ways to ship it
1. **Plain file override** (FFTIVC/data/enhanced/bg/textures/weather.tga in the mod): easy, but it recolours
   every snowfall, so it only works if firestorm replaces snow. Not what Regabond wants.
2. **Second texture + pointer swap (recommended):** ship an extra file (e.g. bg/textures/weather_fire.tga), load
   it once with the game's own loader, and at a firestorm battle's map load put its object in the +0xC5F0 slot;
   put the original back at battle end. One write per battle, no per-frame work, the game's own draw path.
   Open point: whether the modloader serves a new path that isn't in any pac. If it doesn't, fallback 3.
3. **One texture, two sets:** put the ember flakes in the empty bottom half of weather.tga (snow unchanged) and
   point the flake draw at those cells in firestorm battles. Needs the flake UVs found in the drawing code
   (EventCmd_Weather's helper sub_14024C310 and its callees; not traced yet).
- The flakes themselves are started by the weather command 0x8B (the snow drops need the map's snow bit, which
  Weather.cs already sets), so a firestorm would reuse the snow drops with the ember texture plus the orange tint
  the weather probe already showed.

## Next steps (no launch until Regabond says)
- Check whether the modloader accepts a new file path (its docs, not its source).
- Find who calls CharaRenderer_Init (sub_140188FA4, sub_14025712C) to know if the renderer is built once per boot
  or per battle (decides when to load the second texture).
- Then build behind a test switch: firestorm roll on Bervenia Volcano, Fire +25% / Ice -25% through the existing
  element hook, snow drops with the ember texture, orange tint.
