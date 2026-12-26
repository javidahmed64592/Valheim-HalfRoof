# Half Roof: Design

## Aim

Smaller versions of the game's roofs that look as if they had always been there: the same thickness, whole shingles and tiles, and no visible seams. They fit the game's own roofs without gaps.

## How It Works

`Pieces/RoofRegistry.cs` lists every roof, and is the only file to change to add one. When the game's pieces are loaded, `RoofFactory` copies each source piece and makes it smaller:

| Roofs | Way | Why |
|---|---|---|
| Slopes and ridges | Cut a slab out and close the gap (`MeshCutter`), across the width, down the slope or both | Straw, shingles, tiles and beams keep their size |
| Corners | Scale everything by half | A cut breaks up the beam where the two slopes meet |

1. `SlopeFrame` finds the middle, the width and the direction of the slope from the snap points, and says where each point goes. The middle moves towards the root by as much as the roof gets smaller, so snap points stay on the game's 0.5 m grid.
2. `MeshReader` gets the mesh. The shingle roofs' meshes can't be read by mods, as the game only keeps them on the graphics card, so they are copied back from there.
3. `MeshCutter` cuts the new, worn and broken looks. `Seam` moves the two sides together and evens out the shading where they meet.
4. Everything else, such as colliders, snow and debris, goes under a scaled node. Its thickness stays.
5. `RoofIcon` takes a picture for the hammer.

## Saved Data

Worlds are saved with the prefab names, so they can never change. They are the game's name without `piece_`, after `half_width_`, `half_height_`, `half_` (ridges) or `quarter_`.

## Decisions

- **Half height keeps the angle.** It's half the rise and half the run, so two of them make one full slope.
- **Ridges only get narrower.** They have no slope of their own to halve.
- **Cuts take out whole shingles or tiles.** One of three shingles is less than half, so the other two are squashed by a quarter, which shows less than a cut shingle. Grausten loses two of its five tiles. Thatch has no pattern across it and loses exactly half.
- **The 26° shingle slope is squashed to half its height, not cut.** It has three rows of shingles, each half a shingle to the side of the last, so no part can be taken out without a step in the pattern. Its shingles are half as long, like those of the quarter corners.
- **A roof whose mesh can't be read is squashed instead**, with a warning in the log, so it's still there.
- **Names and descriptions are the game's own**, with the size after them, so they work in every language.
- **The price is the share of the original, rounded up.** Half a thatch roof costs 1 wood, but so does a quarter.
- **Everyone needs the mod**, as the roofs are new pieces.
- **No settings and no patches**, so there is no SafePatcher here.

## Good to Know

- Shingles, straw and beams aren't equally thick everywhere, so the two sides of a cut are up to a few centimetres apart. Without `Seam` that shows as a line you can see through. Corners more than 5 cm apart belong to different shingles or layers of straw, so they stay.
- The game's steps between light and dark are hard. The planks under the 67° roofs are shaded as if they were bent, so without `Seam` a cut shows there as a dark band.
- A dedicated server has no meshes to cut and no icons to make. It only needs the colliders and snap points.
- Jotunn's pictures have jagged edges and are darker than the game's icons. `RoofIcon` takes them eight times as large, shrinks them to the game's 64 pixels and brightens them.
