# Snow-covered random battles: research 2027-01-01

**Regabond picked route B (5); built and seen in game 2027-01-01, see [weather_plan.md](weather_plan.md).**

Regabond: "we also need to get snow tiles into some of the random encounters", and the idea "replacing a random
node's map with a snowy map from the story". Sources: skeewirt/fft-tic-reference (CC BY 4.0), the game's own
textures (unpacked copy, read-only).

## What the game has
- **No random battleground ships a snow look.** Each of the 19 random maps (71-72, 74-90) has one colour texture
  (`gt_0_mapNNN_map_color.tga`, the painted ground) and six lighting textures `_ra.._rf` (day/night x clear, light
  weather, heavy weather). The random-battle branch of the map load (MapRow_SelectVariation) picks a lighting set by
  the weather level only; none of them is snow. Our Snow roll gives falling flakes and the Ice/Fire rule, not white
  ground.
- **The snowy ground the game has is on story maps 27, 28, 29, 30 and 49** (their map blocks set the snow bit). Their
  colour textures are snow-covered, with wooden and stone buildings: fortress / town scenery, not open mountains.
  28 has the most open snowy ground, 49 the most castle wall.

## Route A: swap the map (Regabond's idea)
On a Snow roll (or always) for chosen nodes, the encounter's map id (the byte the roll reads, `RollMapSig` in
Weather.cs) becomes a snowy story map. What must also change:
1. **Black map in random mode.** Story maps have no `_ra.._rf` lighting set, and in random-battle mode the loader asks
   for those names only, so a story map draws as a black void with the deployment tiles floating (seen live in the
   reference with maps 10 and 20). The reference also saw the fix: with the mode global (0x141853C08) at 0 when the
   map loads, map 10 drew normally. What that global does later in the battle (rewards, the victory page, items) isn't
   known, so it would have to be put back to 1 right after the load, and tested.
2. **Deployment.** A random battle's deployment row comes from the encounter row (0x200 + its byte 1), laid out for
   the random map. It would point at the story battle's own row instead (scene variable 53).
3. **Enemy tiles.** Random formations carry tile x/y for the random map; on another map they'd stand in walls or off
   the grid, and the game drops units on bad tiles. They'd take the story battle's enemy positions (its ENTD entries).
4. Move-Find items and traps follow the map id (the story map's row); fine.

Cost: medium-large, three live checks (draws, deploys, enemies stand). Look: the game's own snow art.

## Route B: a snow texture for the random map itself
Ship a snow-covered copy of the chosen random map's colour texture, and when the roll says Snow, have the loader
request that copy instead of the normal one (a hook on the texture-name step of MapMesh_Load, or a swap of the
name in its RefinedBgTexture row for that battle). Formations, deployment and the map stay the random ones.
- A first pass of the texture can be made by a filter: grass and light paths go white, rock and wood stay. Tried on
  Mount Germinas (90): the ground and grass tufts turn to snow, cliffs stay brown. It reads as snow-covered, though
  hand touch-ups would look better.
- Cost: medium (one name hook, one texture per map, one live check). Look: filtered, not hand-painted.

## Recommendation
Route B is safer: nothing about the battle changes but the ground's paint, so formations and deployment can't break.
Route A gives the game's own snow art, but three things have to be re-aimed at load and the mode-global change is
unknown ground.

## Pairings for Regabond's picks (numbered)
Route A (story map for a random node):
1. Dugeura Pass (86) -> map 28 (the most open snowy ground).
2. Mount Germinas (90) -> map 30.
3. Grogh Heights (81) -> map 29.
4. On a Snow roll only (Snow weight in Weather.txt: 86 = 35, 90 = 45, 81 = 20), or always.

Route B (snow texture for the node's own map):

5. Mount Germinas (90), Dugeura Pass (86), Grogh Heights (81), Lenalian Plateau (77), on a Snow roll.

Maps 27 and 49 are walled fortress/castle scenery; not proposed for open battlegrounds.
