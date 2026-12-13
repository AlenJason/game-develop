using System;
using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 7 — Shanty town (first level of Map 3). Eight rooms joined by corridors (see <see cref="Level07Layout"/>):
    /// take civilian clothes from the laundry line, distract the pawnshop owner, take the safe key, open the safe in
    /// the back store for the cipher note, then climb down the manhole to the sewer. Spec:
    /// Docs/_specs/level07-shanty-town.md.
    /// </summary>
    public static class Level07SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 07 Shanty Town")]
        public static void Build()
        {
            var kit = new LevelKit("city-07", "Level07_ShantyTown");
            kit.BeginScene(0.48f, new Color(0.58f, 0.66f, 0.84f), new Color(0.03f, 0.04f, 0.05f));
            PaintTiles(kit);

            kit.Begin("Level07_Objectives", "CampaignLevel07", new[]
            {
                "Lấy bộ quần áo thường trên dây phơi",
                "Đánh lạc hướng chủ tiệm cầm đồ",
                "Lấy chìa khóa két sau quầy",
                "Mở két lấy tờ ghi chú mật mã",
                "Mang tờ mật mã xuống nắp cống"
            }, new Vector2(4.5f, 4.5f), "city-07-start");
            kit.Ambience("ambience.city");
            PlaceRoomContent(kit);
            PlaceSlumHouses(kit);
            DressTinFence(kit, HouseRects, HouseSprites);
            CheckFenceClearOfHouses(kit, HouseSprites);
            PlaceDoors(kit);
            PlaceZoneLights(kit);
            PlaceGuards(kit);
            PlaceCivilians(kit);
            AddShadows(kit);

            kit.Finish(MapLayout(), "8 rooms + 9 corridors: clothes, pawnshop distraction, safe key, cipher safe, manhole exit.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            // Only the built floors of the pawnshop interior (wood shop R4 + door C8, concrete store R5) stay on Floor,
            // square-edged; every outdoor surface is drawn by PaintGround on blend layers.
            var wood = LevelKit.Tile(Theme, "wood_planks");
            var storeFloor = Mix("ground_concrete", "ground_concrete", "ground_concrete_cracked");
            foreach (var area in Level07Layout.Rooms.SelectMany(r => r.Parts.Select(p => (r.Id, p)))
                         .Concat(Level07Layout.Corridors.SelectMany(c => c.Parts.Select(p => (c.Id, p)))))
                kit.Room(area.p.Left, area.p.Bottom, area.p.Right, area.p.Top,
                    (x, y) => GroundOf[area.Id] == Wood ? wood : GroundOf[area.Id] == StoreConcrete ? storeFloor(x, y) : null);

            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var b = Level07Layout.Bounds;
            kit.SurroundWithWalls(brick, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            var ib = Level07Layout.InteriorBounds;
            kit.SurroundWithWalls(brick, new Rect(ib.Left, ib.Bottom, ib.Right - ib.Left, ib.Top - ib.Bottom));
            // SurroundWithWalls only fills cardinal neighbours; close the diagonal corner notches too.
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d)) kit.Walls.SetTile(cell + d, brick);

            // Docs/Nguyên tắc tạo map.md §3: brick only where a real wall exists (inside the pawnshop). Outdoor edges are a
            // corrugated tin fence; PlaceSlumHouses then turns every wall cell a house stands on into an invisible wall, so
            // most outdoor edges read as house fronts / backs.
            var tin = LevelKit.Tile(Theme, "corrugated_wall", true);
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
                if (kit.Walls.HasTile(pos) && !(pos.x >= ib.Left && pos.x <= ib.Right && pos.y >= ib.Bottom && pos.y <= ib.Top))
                    kit.Walls.SetTile(pos, tin);
            // Ground everywhere between and around the rooms: no black gaps (§3), houses stand on it. It sits on its own
            // darker tilemap so the lots read as "not a path" next to the lit walkable floor (§3 soft boundary by ground).
            var lotsGo = new GameObject("Lots (not walkable)", typeof(Tilemap), typeof(TilemapRenderer));
            lotsGo.transform.SetParent(kit.Floor.transform.parent, false);
            var lotsRenderer = lotsGo.GetComponent<TilemapRenderer>();
            lotsRenderer.sortingLayerName = "Ground";
            lotsRenderer.sortingOrder = -106;
            var lots = _lots = lotsGo.GetComponent<Tilemap>();
            // A pale concrete apron reaching at most 4 tiles out of the rooms (houses stand on it), darker than the walkable
            // ground; beyond that the map ends in the dark background. It also runs under the paths: it is the lowest
            // ground the blend layers spill onto.
            lots.color = new Color(0.72f, 0.72f, 0.76f);
            var concrete = BlendTile("ground_concrete");
            const int apron = 4;
            foreach (var w in kit.Walkable.Where(c => !Level07Layout.IsInterior(Level07Layout.AreaAt(new Vector2Int(c.x, c.y)))))
                for (var dx = -apron; dx <= apron; dx++)
                    for (var dy = -apron; dy <= apron; dy++)
                        lots.SetTile(new Vector3Int(w.x + dx, w.y + dy, 0), concrete);
            // The houses north of the market street are gone: close the dark gap between the street's apron and R7's.
            for (var y = 25; y <= 33; y++)
                for (var x = 12; x <= 42; x++)
                    lots.SetTile(new Vector3Int(x, y, 0), concrete);
            PaintGround(kit);
            kit.Walls.color = new Color(0.82f, 0.82f, 0.86f);
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        // Ground by function (map review §2): asphalt = streets a truck could use (R0, R7, C9), cobblestone = the market and
        // its shop street (R3, C5), dirt = alleys and yards, concrete = the store and the abandoned forecourt, wood = the
        // shop interior. The value is the blend priority: a higher ground spills over a lower one (dirt and stones over
        // concrete, Docs/_specs/level07-ground-blend.md); 0 is the concrete lot under everything.
        private const int Wood = 5, StoreConcrete = 6;
        private static readonly string[] GroundNames = { null, "concrete", "asphalt", "cobble", "dirt" };
        private static readonly Dictionary<string, int> GroundOf = new Dictionary<string, int>
        {
            ["R6"] = 1,
            ["R0"] = 2, ["R7"] = 2, ["C9"] = 2,
            ["R3"] = 3, ["C5"] = 3, ["R8"] = 3,
            ["R1"] = 4, ["R2"] = 4, ["C1"] = 4, ["C2"] = 4, ["C3"] = 4, ["C4"] = 4, ["C6"] = 4, ["C7"] = 4,
            ["R4"] = Wood, ["C8"] = Wood, ["R5"] = StoreConcrete,
        };

        internal static Tile BlendTile(string name) =>
            LevelKit.TileFromSprite("City/Blend", name, LevelKit.Root + "/Art/Environment/City/Tiles/Blend/" + name + ".png", false);

        /// <summary>
        /// Dual-grid ground: one tilemap per ground, shifted half a tile so each tile's corners sit on four cell centres and
        /// a boundary falls inside a tile and runs on into the next one (no 32 px grid edge). Corner state for ground k:
        /// 0 = lower ground (shows through, gets k's spill), 1 = k, 2 = higher ground (k drawn underneath, covered).
        /// Tiles come from Tools/generate_ground_blend_tiles.py, four noise variants by cell parity.
        /// </summary>
        private static void PaintGround(LevelKit kit)
        {
            var walk = Level07Layout.WalkableCells().Where(c => !Level07Layout.IsInterior(Level07Layout.AreaAt(c))).ToList();
            PaintBlendGround(kit, walk, c => GroundOf[Level07Layout.AreaAt(c)]);
        }

        /// <summary>Blend ground over <paramref name="cells"/>; <paramref name="groundOf"/> gives each cell's index in
        /// <see cref="GroundNames"/> (1 concrete, 2 asphalt, 3 cobble, 4 dirt), every other cell is the lot (0).</summary>
        internal static void PaintBlendGround(LevelKit kit, ICollection<Vector2Int> cells, Func<Vector2Int, int> groundOf)
        {
            var ground = cells.ToDictionary(c => c, groundOf);
            var walk = ground.Keys;
            int GroundAt(int x, int y) => ground.TryGetValue(new Vector2Int(x, y), out var g) ? g : 0;

            // Inside one ground only same-material variants (no puddle tile dropped into a dirt yard).
            var full = new Func<int, int, Tile>[]
            {
                null,
                Mix("ground_concrete", "ground_concrete_cracked", "ground_concrete_oil_stain"),
                Mix("ground_asphalt", "ground_asphalt_cracked", "ground_asphalt_puddle"),
                Mix("ground_cobblestone", "ground_cobblestone", "ground_cobblestone_puddle"),
                Mix("ground_dirt_alley", "ground_dirt_alley", "ground_dirt_alley"),
            };
            var minX = walk.Min(c => c.x) - 1; var maxX = walk.Max(c => c.x);
            var minY = walk.Min(c => c.y) - 1; var maxY = walk.Max(c => c.y);
            for (var k = 1; k < GroundNames.Length; k++)
            {
                var layer = kit.ExtraTilemap("Ground " + GroundNames[k], "World", -106 + k, false);
                layer.transform.localPosition = new Vector3(0.5f, 0.5f, 0f);
                for (var y = minY; y <= maxY; y++)
                for (var x = minX; x <= maxX; x++)
                {
                    // Image order TL, TR, BL, BR = cells (x, y+1), (x+1, y+1), (x, y), (x+1, y).
                    var corners = new[] { GroundAt(x, y + 1), GroundAt(x + 1, y + 1), GroundAt(x, y), GroundAt(x + 1, y) };
                    var states = corners.Select(g => g < k ? 0 : g == k ? 1 : 2).ToArray();
                    if (!states.Contains(1)) continue;
                    var tile = !states.Contains(0)
                        ? full[k](x, y)
                        : BlendTile("blend_" + GroundNames[k] + "_" + string.Concat(states) + "_" + (x & 1) + (y & 1));
                    layer.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }
        }

        private static uint Hash(int x, int y)
        {
            var h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
            return unchecked((h ^ (h >> 13)) * 1274126177u) >> 8;
        }

        /// <summary>Mostly the base tile, with sparse deterministic variants so floors do not look tiled.</summary>
        internal static Func<int, int, Tile> Mix(string baseTile, string variantA, string variantB) =>
            Mix(BlendTile(baseTile), BlendTile(variantA), BlendTile(variantB));

        internal static Func<int, int, Tile> Mix(Tile t0, Tile t1, Tile t2)
        {
            return (x, y) =>
            {
                var h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
                h = unchecked((h ^ (h >> 13)) * 1274126177u) >> 27; // 0..31, no row/column banding
                return h < 2 ? t2 : h < 6 ? t1 : t0;
            };
        }

        // ------------------------------------------------------------------ slum house rows
        // Houses replace the tin walls. They stand in straight ROWS on one shared foot line, shoulder to shoulder (no house
        // stacked above another), each row on a common strip of ground; where a corridor crosses a row the slot is left as
        // a path. Front houses face south (into the room / onto the ground strip in front). South of a room the row shows
        // house BACKS whose roof edge sits exactly on the room edge. No house ever covers a walkable cell (a sprite is drawn
        // over anything standing north of its foot). Sprites: Tools/draw_slum_houses.py, pivot = the house's front foot.

        /// <summary>Roof extent left / right of the pivot and roof height above it, in tiles (from the sprite pixels).</summary>
        private static readonly Dictionary<string, (float Left, float Right, float Height)> HouseExtent = new Dictionary<string, (float, float, float)>
        {
            ["slum_shack_tin"] = (2.31f, 2.31f, 4.81f), ["slum_hut_stilts"] = (2.375f, 2.375f, 5.31f),
            ["slum_house_twostorey"] = (2.31f, 2.5f, 6.75f), ["slum_shack_collapsed"] = (2.81f, 2.875f, 4.19f),
            ["slum_back_tin"] = (2.375f, 2.34f, 4.19f), ["slum_back_plank"] = (2.375f, 2.34f, 4.19f),
            // Side houses (ridge north–south, gable to the camera); the awning sticks out on the side they face.
            ["slum_side_tin_r"] = (1.375f, 1.47f, 5.63f), ["slum_side_plank_r"] = (1.375f, 1.47f, 5.63f),
            ["slum_side_tin_l"] = (1.5f, 1.34f, 5.63f), ["slum_side_plank_l"] = (1.5f, 1.34f, 5.63f),
            ["slum_tenement_narrow"] = (1.72f, 1.75f, 6.28f), ["slum_container_home"] = (2.125f, 2.156f, 3.03f),
            ["slum_noodle_stall"] = (2.094f, 2.125f, 4.34f), ["slum_stacked_shack"] = (2.375f, 2.469f, 4.41f),
            ["slum_repair_shop"] = (2.812f, 2.844f, 3.47f), ["slum_tarp_shelter"] = (2.312f, 2.344f, 2.34f),
            ["slum_water_house"] = (2.156f, 2.188f, 4.09f), ["slum_pigeon_loft"] = (2.031f, 2.062f, 5.34f),
            ["slum_shrine_house"] = (1.875f, 1.906f, 3.41f), ["slum_ladder_stilt"] = (1.75f, 1.781f, 5.41f),
            ["slum_back_brick"] = (2.875f, 2.875f, 4.69f), ["slum_back_tall"] = (1.875f, 1.875f, 5.69f),
            ["slum_back_narrow"] = (1.375f, 1.5f, 3.69f),
            ["slum_low_house"] = (2.25f, 2.281f, 2.594f),
            // The pawnshop seen from outside (better off than the slum) and its back store door on C7.
            ["pawn_house"] = (3.25f, 3.281f, 6.531f), ["pawn_backdoor"] = (1.719f, 2f, 2.781f),
        };

        private static readonly List<Rect> HouseRects = new List<Rect>();
        private static Tilemap _lots;
        /// <summary>The part of each back-row roof above its street edge: any wall cell it touches ends the fence there.</summary>
        private static readonly List<Rect> BackRoofs = new List<Rect>();
        /// <summary>The map ends here at the bottom: the back rows reach down to it and nothing is drawn below.</summary>
        private const int LotBottom = 1;
        /// <summary>Whole drawn sprite of each house (a back row's roof included), for the fence overlap check.</summary>
        private static readonly List<(string Name, Rect Rect)> HouseSprites = new List<(string, Rect)>();

        /// <summary>Subtle per-house tints (map review §5): warm, cool, neutral, so repeated models do not match exactly.</summary>
        private static readonly Color[] HouseTints =
        {
            Color.white, new Color(0.9f, 0.94f, 1f), new Color(1f, 0.93f, 0.86f), new Color(0.94f, 0.94f, 0.9f),
        };

        /// <summary>Flat 2-step ground shadow (map review §8), cast down-right from the top-left light, under actors.</summary>
        private static void Shadow(LevelKit kit, Transform parent, Vector2 at, float width, float depth = 1f)
        {
            var shadow = kit.Dressing("Shadow", Theme, "shadow_blob", at, -5);
            shadow.transform.localScale = new Vector3(width / 2f, depth, 1f);
            shadow.transform.SetParent(parent, true);
        }

        /// <summary>Shadows under every solid prop, junk pile and character (houses get theirs in RowCore).</summary>
        private static void AddShadows(LevelKit kit)
        {
            var root = new GameObject("Prop Shadows").transform;
            foreach (var go in kit.Scene.GetRootGameObjects())
            foreach (var r in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.sprite == null || r.sortingLayerName != "Actors" || r.name.StartsWith("House ")) continue;
                var t = r.transform;
                var character = r.GetComponentInParent<Animator>() != null;
                if (character)
                {
                    if (r.GetComponent<Animator>() == null) continue;         // one shadow per character, on its root sprite
                    var s = kit.Dressing("Shadow", Theme, "shadow_blob", t.position + new Vector3(0f, 0.04f), -4);
                    s.transform.localScale = new Vector3(0.42f, 0.7f, 1f);
                    s.transform.SetParent(t, true);                            // follows the character
                }
                else if (r.GetComponent<Collider2D>() != null || r.name.StartsWith("Junk ") || r.name == "Pawnshop Sign")
                    Shadow(kit, root, (Vector2)t.position + new Vector2(0.12f, -0.02f), r.sprite.bounds.size.x * 0.9f, 0.9f);
            }
        }

        // Houses are the walls of the outdoor rooms (Docs/Nguyên tắc tạo map.md §3, §5) and follow
        // Docs/"Nguyên tắc sắp xếp nhà phố – phong cách Eastward.md": rows face a path, neighbours differ in at least two
        // of height / width / colour / material, a pattern repeats at most twice before an alley or odd house breaks it,
        // and each frame has one lit landmark off-centre. A roof may never cover a walkable cell (checked at the end), so
        // house heights are limited by the next room north of them.
        private static void PlaceSlumHouses(LevelKit kit)
        {
            HouseRects.Clear();
            HouseSprites.Clear();
            BackRoofs.Clear();
            var root = new GameObject("Slum Houses").transform;

            // Every house stands flush on a path: its front (or, in a back row, its roof edge; for a side house, its side)
            // touches walkable floor with no gap, and a house that touches no path is left out (checked below) — the dark
            // lots behind the rows read as the backs of the blocks, never as the ground in front of a door.

            // R0 Truck yard (start). Landmark: the lit noodle stall at the C1 mouth, seen from the spawn.
            Row(kit, root, 1.32f, 10f, "slum_noodle_stall");
            Row(kit, root, 8.05f, 10f, "slum_side_tin_l", "slum_stacked_shack");
            Row(kit, root, -0.9f, 4f, "slum_side_tin_r");                               // west side, awning onto the yard
            // Back rows: roof edges on the rooms' south edge (y = 2), each row only as wide as its room.
            BackRow(kit, root, 1.6f, 2f, "slum_back_brick", "slum_back_narrow", "slum_back_tall");          // under R0
            BackRow(kit, root, 17.8f, 2f, "slum_back_plank", "!slum_back_brick");                          // under R2
            BackRow(kit, root, 35.6f, 2f, "slum_back_tin", "slum_back_narrow", "slum_back_tall");          // under R6
            kit.CameraBounds(new Rect(0f, LotBottom, 52f, 39f - LotBottom));

            // R1 Laundry yard: front row on the north edge, side houses along the west edge.
            Row(kit, root, -1f, 26f, "slum_water_house", "slum_pigeon_loft", "1", "slum_shack_tin");   // gap = one fence tile
            Row(kit, root, -0.875f, 16f, "slum_side_tin_r");
            Row(kit, root, -0.875f, 21f, "slum_side_plank_r");
            // C3 alley between R1 and the square: no houses, just tin roofs either side.

            // R2 Trash alley north side, either side of C4.
            Row(kit, root, 17.3f, 9f, "slum_shack_tin");
            Row(kit, root, 24.05f, 9f, "slum_container_home");

            // R3 market street: no houses around it, just the fence and the open night sky over the stalls. R7 north of it.
            Row(kit, root, 18.6f, 35f, "slum_shack_tin", "slum_hut_stilts", "slum_container_home");

            // R6 Abandoned house. Landmark: the lit two-storey shop on the left third, against the collapsed shack.
            Row(kit, root, 28.4f, 10f, "slum_low_house", "0.125", "slum_house_twostorey", "slum_shack_collapsed", "slum_side_plank_r");

            // C7 back alley (27 tiles long, §4): side houses facing it with uneven spacing and a junk lot between them.
            Row(kit, root, 49f, 1f, "slum_side_plank_l");
            Row(kit, root, 49f, 7f, "slum_side_tin_l");
            Row(kit, root, 49f, 12.4f, "slum_side_plank_l");
            Row(kit, root, 49f, 21.2f, "slum_side_tin_l");
            Row(kit, root, 49f, 27f, "slum_side_plank_l");

            // The pawnshop house on R8: its door (sprite x +0.19 from the pivot) on the front door cell (41, 21). The shop
            // inside lies away from the map; the doors are placed in PlaceDoors. Its back store door closes the end of C7.
            Row(kit, root, 41.5f - 0.1875f - 3.25f, 21f, "pawn_house");
            Row(kit, root, 47.5f + 0.0625f - 1.719f, 32f, "pawn_backdoor");
            // Pawnshop sign beside the door (§6: the enterable door stands out), lit by its own lantern light.
            kit.Prop("Pawnshop Sign", Theme, "pawn_sign", new Vector2(44.6f, 20.85f), true, new Vector2(0.4f, 0.2f), new Vector2(0f, 0.1f)).transform.SetParent(root, true);

            // A tall house can reach past the 4-tile lot apron: the lot runs under every house so no roof stands on the void.
            var lot = BlendTile("ground_concrete");
            foreach (var (_, r) in HouseSprites)
                for (var y = Mathf.FloorToInt(r.yMin) - 1; y <= Mathf.CeilToInt(r.yMax); y++)
                    for (var x = Mathf.FloorToInt(r.xMin) - 1; x <= Mathf.CeilToInt(r.xMax); x++)
                        _lots.SetTile(new Vector3Int(x, y, 0), lot);

            // No lot below the map's bottom edge: the back rows' walls end the map there (taller ones hang past it, unseen).
            var lb = _lots.cellBounds;
            for (var y = lb.yMin; y < LotBottom; y++)
                for (var x = lb.xMin; x < lb.xMax; x++)
                    _lots.SetTile(new Vector3Int(x, y, 0), null);

            // Houses are the walls: any wall cell a house touches is hidden, so the fence ends at the house's side instead of
            // running across it. A roof never hides a walkable cell.
            var invisible = LevelKit.InvisibleSolidTile();
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
                if (kit.Walls.HasTile(pos) && HouseRects.Concat(BackRoofs).Any(r => r.Overlaps(new Rect(pos.x + 0.05f, pos.y + 0.05f, 0.9f, 0.9f))))
                    kit.Walls.SetTile(pos, invisible);
            kit.Walls.RefreshAllTiles();
            foreach (var cell in Level07Layout.WalkableCells())
            foreach (var r in HouseRects)
                if (r.Overlaps(new Rect(cell.x + 0.1f, cell.y + 0.1f, 0.8f, 0.8f)))
                    throw new InvalidOperationException("House " + r + " covers walkable cell " + cell);
            foreach (var r in HouseRects)                               // no house standing alone on a lot
            {
                var near = new Rect(r.xMin - 0.6f, r.yMin - 0.6f, r.width + 1.2f, r.height + 1.2f);
                if (!Level07Layout.WalkableCells().Any(c => near.Overlaps(new Rect(c.x, c.y, 1f, 1f))))
                    throw new InvalidOperationException("House " + r + " touches no path");
            }
        }

        /// <summary>
        /// Slum tin fence, 2 tiles tall (32×64 sprites, pivot 0.25), following the edge of every room and corridor so it
        /// runs unbroken to the end of each path and branches with it.
        /// - Path north or south of a fence cell: the face (3 scavenged-sheet strips of 8 tiles; a row takes one strip at a
        ///   random offset and consecutive x take consecutive tiles).
        /// - Path east or west, or only a diagonal (outer corner): a side run (4-tile strip, consecutive y) hugging the
        ///   path-side edge of the cell, so it lines up with the end of the face run and with the house next to it.
        /// - Side runs sit on their own tilemap drawn above the faces, and the face cell where a side run ends continues the
        ///   strip up to the face's top: the side fence stands in front of the face it joins, they read as one fence.
        /// - A face run with a house at both ends is the gap between two houses: centred in the gap, on the houses' foot line.
        /// - Wall cells under a house: the house is the boundary (its front faces the street), no fence — unless the house
        ///   stops more than 0.4 tile short of the path, then the side run closes that gap. Cells touching no path keep
        ///   only the collider.
        /// </summary>
        internal static void DressTinFence(LevelKit kit, List<Rect> houseRects, List<(string Name, Rect Rect)> houseSprites)
        {
            var tin = LevelKit.Tile(Theme, "corrugated_wall", true);
            var hidden = LevelKit.InvisibleSolidTile();
            var cells = new HashSet<Vector3Int>();
            var houseCells = new HashSet<Vector3Int>();
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                var t = kit.Walls.GetTile(pos);
                if (t == tin) cells.Add(pos);
                else if (t == hidden) houseCells.Add(pos);
            }
            var faces = new Tile[3, 8];
            for (var s = 0; s < 3; s++)
                for (var i = 0; i < 8; i++)
                    faces[s, i] = LevelKit.Tile(Theme, "tin_fence_h" + s + "_" + i, true);
            var sides = new[] { "v", "vl", "vr" }.Select(k => Enumerable.Range(0, 4).Select(i => LevelKit.Tile(Theme, "tin_fence_" + k + "_" + i)).ToArray()).ToArray();
            var overlay = kit.ExtraTilemap("Tin fence side runs", "Vision", -499, false);
            overlay.color = kit.Walls.color;

            bool Path(Vector3Int c) => kit.Walkable.Contains(c);
            bool Face(Vector3Int c) => cells.Contains(c) && (Path(c + Vector3Int.up) || Path(c + Vector3Int.down));
            bool Diagonal(Vector3Int c, int dx) => Path(c + new Vector3Int(dx, 1, 0)) || Path(c + new Vector3Int(dx, -1, 0));
            bool Side(Vector3Int c)
            {
                if (houseCells.Contains(c)) return Path(c + Vector3Int.left) && HouseGap(c, false) || Path(c + Vector3Int.right) && HouseGap(c, true);
                return cells.Contains(c) && !Face(c) && (Path(c + Vector3Int.left) || Path(c + Vector3Int.right) || Diagonal(c, -1) || Diagonal(c, 1));
            }
            // A house is the boundary when its sprite reaches within 0.4 tile of the path (most houses: ≤ 0.3); a wider gap
            // (the awning shop beside C1: 0.46) gets the fence.
            bool HouseGap(Vector3Int c, bool pathEast)
            {
                var y = c.y + 0.5f;
                var row = houseRects.Where(r => r.yMin <= y && r.yMax >= y && r.xMax > c.x && r.xMin < c.x + 1).ToList();
                if (row.Count == 0) return true;
                var gap = pathEast ? c.x + 1 - row.Max(r => r.xMax) : row.Min(r => r.xMin) - c.x;
                return gap > 0.4f;
            }
            Tile SideTile(Vector3Int c)
            {
                bool west = Path(c + Vector3Int.left), east = Path(c + Vector3Int.right);
                if (!west && !east) { west = Diagonal(c, -1); east = Diagonal(c, 1); }
                return sides[west == east ? 0 : west ? 1 : 2][(int)((Hash(c.x, 7) % 4 + 400 - c.y) % 4)];
            }

            // A face run squeezed between two houses (both ends are house cells) fills the gap between them: drawn on its
            // own tilemap shifted so it is centred in the gap and stands on the houses' foot line instead of the grid.
            var gapFill = new HashSet<Vector3Int>();
            foreach (var c in cells.Where(c => Face(c) && !Face(c + Vector3Int.left)))
            {
                var end = c;
                while (Face(end + Vector3Int.right)) end += Vector3Int.right;
                var l = c + Vector3Int.left;
                var r = end + Vector3Int.right;
                bool InHouse(Vector3Int h) => houseRects.Exists(q => q.Contains(new Vector2(h.x + 0.5f, h.y + 0.5f)));
                if (!InHouse(l) || !InHouse(r)) continue;                   // a back-row roof end is not a gap between two houses
                var lr = houseRects.First(h => h.Contains(new Vector2(l.x + 0.5f, l.y + 0.5f)));
                var rr = houseRects.First(h => h.Contains(new Vector2(r.x + 0.5f, r.y + 0.5f)));
                if (Mathf.Abs(lr.yMin - rr.yMin) > 0.5f) continue;          // two rows meeting, not a gap within one row
                var run = end.x - c.x + 1;
                var map = kit.ExtraTilemap("Tin fence gap " + c.x + "," + c.y, "Vision", -500, false);
                map.color = kit.Walls.color;
                map.transform.localPosition = new Vector3(lr.xMax + (rr.xMin - lr.xMax - run) / 2f - c.x, Mathf.Min(lr.yMin, rr.yMin) - c.y, 0f);
                for (var x = c.x; x <= end.x; x++)
                {
                    var cell = new Vector3Int(x, c.y, 0);
                    map.SetTile(cell, faces[Hash(0, c.y) % 3, (int)((x + 800 + Hash(1, c.y) % 8) % 8)]);
                    gapFill.Add(cell);
                }
            }

            foreach (var c in cells.Concat(houseCells))
            {
                if (gapFill.Contains(c))
                {
                    kit.Walls.SetTile(c, hidden);
                    continue;
                }
                if (Face(c))
                {
                    kit.Walls.SetTile(c, faces[Hash(0, c.y) % 3, (int)((c.x + 800 + Hash(1, c.y) % 8) % 8)]);
                    if (Side(c + Vector3Int.down)) SetSide(c, StripAbove(SideTile(c + Vector3Int.down)));
                }
                else if (Side(c))
                    SetSide(c, SideTile(c));
                if (cells.Contains(c) && !Face(c)) kit.Walls.SetTile(c, hidden);
            }

            // A side tile rises 1.5 tiles over its cell, so at the foot of a house it would stick up across the house front;
            // leave it out there — the tile below already reaches the top of this cell.
            void SetSide(Vector3Int c, Tile t)
            {
                if (t != null && FenceOverHouse(t.sprite.name, new Vector2(c.x, c.y), houseSprites) == null) overlay.SetTile(c, t);
            }

            // The side run's next strip tile, placed on the face cell it runs into (same column, one row up).
            Tile StripAbove(Tile below)
            {
                foreach (var set in sides)
                {
                    var i = Array.IndexOf(set, below);
                    if (i >= 0) return set[(i + 3) % 4];
                }
                return null;
            }
        }

        /// <summary>
        /// The pawnshop doors (E): shop front on R8 ↔ shop floor, store back door at the end of C7 ↔ back store. The interior
        /// lies off the map, so the camera gets it as a separate view area; each inner door cell shows the floor as a doorway.
        /// </summary>
        private static void PlaceDoors(LevelKit kit)
        {
            var ib = Level07Layout.InteriorBounds;
            kit.CameraRoom(new Rect(ib.Left, ib.Bottom, ib.Right - ib.Left + 1, ib.Top - ib.Bottom + 1));
            var floorAt = new Dictionary<string, Tile>
            {
                ["R4"] = LevelKit.Tile(Theme, "wood_planks"), ["R5"] = BlendTile("ground_concrete"),
            };
            var prompts = new Dictionary<string, (string In, string Out)>
            {
                ["front"] = ("Vào tiệm cầm đồ", "Ra phố"), ["back"] = ("Vào kho bằng cửa sau", "Ra hẻm sau"),
            };
            foreach (var d in Level07Layout.Doors)
            {
                Vector2 Stand(Vector2Int cell, Vector2Int wall) => new Vector2(cell.x + 0.5f, cell.y + 0.5f) - 0.2f * (Vector2)(wall - cell);
                kit.Door("Door " + d.Id + " (outside)", d.OutsideWall, Stand(d.Inside, d.InsideWall), "city-07-door-" + d.Id + "-in", prompts[d.Id].In);
                kit.Door("Door " + d.Id + " (inside)", d.InsideWall, Stand(d.Outside, d.OutsideWall), "city-07-door-" + d.Id + "-out", prompts[d.Id].Out);
                kit.Floor.SetTile(new Vector3Int(d.InsideWall.x, d.InsideWall.y, 0), floorAt[d.InsideArea]);
            }
            kit.Walls.RefreshAllTiles();
        }

        /// <summary>
        /// The tin fence is drawn above every house (Walls / side-run tilemaps sort at -500, houses at -100·y), so a fence
        /// sprite overlapping a house cuts straight across its roof or front. Opaque part of each fence sprite (32×64,
        /// pivot 16 px up): face rows 5–64 → 1.84 tiles tall from the cell bottom; side runs 1.5 tiles from y + 0.5.
        /// </summary>
        internal static void CheckFenceClearOfHouses(LevelKit kit, List<(string Name, Rect Rect)> houseSprites)
        {
            var problems = new List<string>();
            var vision = LayerMask.NameToLayer("Vision");
            foreach (var map in kit.Floor.transform.parent.GetComponentsInChildren<Tilemap>())
            {
                if (map.gameObject.layer != vision) continue;
                var offset = (Vector2)map.transform.localPosition;
                foreach (var pos in map.cellBounds.allPositionsWithin)
                {
                    var sprite = map.GetSprite(pos);
                    if (sprite == null || !sprite.name.StartsWith("tin_fence_")) continue;
                    var hit = FenceOverHouse(sprite.name, new Vector2(pos.x, pos.y) + offset, houseSprites);
                    if (hit != null) problems.Add(hit + " under " + sprite.name + " at " + pos);
                }
            }
            if (problems.Count > 0)
                throw new InvalidOperationException("Tin fence cuts across houses:\n" + string.Join("\n", problems));
        }

        /// <summary>The house a fence sprite placed at cell origin <paramref name="at"/> would overlap, or null.</summary>
        private static string FenceOverHouse(string sprite, Vector2 at, List<(string Name, Rect Rect)> houseSprites)
        {
            var r = sprite.StartsWith("tin_fence_h") ? new Rect(0f, 0f, 1f, 1.84f)
                : sprite.StartsWith("tin_fence_vl") ? new Rect(0f, 0.5f, 0.28f, 1.5f)
                : sprite.StartsWith("tin_fence_vr") ? new Rect(0.66f, 0.5f, 0.28f, 1.5f)
                : new Rect(0.34f, 0.5f, 0.29f, 1.5f);
            r.position += at;
            foreach (var h in houseSprites)
            {
                var w = Mathf.Min(r.xMax, h.Rect.xMax) - Mathf.Max(r.xMin, h.Rect.xMin);
                var t = Mathf.Min(r.yMax, h.Rect.yMax) - Mathf.Max(r.yMin, h.Rect.yMin);
                if (w > 0.05f && t > 0.05f) return h.Name + " " + h.Rect;
            }
            return null;
        }

        /// <summary>
        /// Places a row left to right from <paramref name="x"/>, each roof touching the previous one. A number entry is an
        /// alley gap of that width; a leading '!' mirrors the house (copy-paste variation).
        /// </summary>
        private static void Row(LevelKit kit, Transform root, float x, float foot, params string[] entries) =>
            RowCore(kit, root, x, h => foot, entries);

        /// <summary>How far a south row's roofs reach over the street (tiles): the player walks behind them and is hidden.</summary>
        private const float BackOverlap = 2.4f;

        /// <summary>
        /// A row south of a street, seen from behind: every roof edge sits <see cref="BackOverlap"/> tiles over the street
        /// edge <paramref name="edge"/>, so the houses cover the edge of the road (and the player walking there) instead of
        /// hanging below it. Only the part south of the edge counts as solid / for the cover check.
        /// </summary>
        private static void BackRow(LevelKit kit, Transform root, float x, float edge, params string[] entries) =>
            RowCore(kit, root, x, h => edge + BackOverlap - h, entries, edge);

        private static void RowCore(LevelKit kit, Transform root, float x, Func<float, float> footFor, string[] entries, float clipTop = float.MaxValue)
        {
            foreach (var entry in entries)
            {
                if (float.TryParse(entry, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gap))
                {
                    x += gap;
                    continue;
                }
                var flip = entry[0] == '!';
                var name = flip ? entry.Substring(1) : entry;
                var at = name.IndexOf('@');                 // "house@0.5": set back (or forward, negative) from the row line
                var offset = at < 0 ? 0f : float.Parse(name.Substring(at + 1), System.Globalization.CultureInfo.InvariantCulture);
                var sprite = at < 0 ? name : name.Substring(0, at);
                var (left, right, height) = HouseExtent[sprite];
                if (flip) (left, right) = (right, left);
                var foot = footFor(height) + offset;
                x += left;
                var house = kit.Prop("House " + sprite, Theme, sprite, new Vector2(x, foot), false);
                var renderer = house.GetComponent<SpriteRenderer>();
                renderer.flipX = flip;
                renderer.color = HouseTints[HouseRects.Count % HouseTints.Length];   // same model never twice in one shade
                Shadow(kit, root, new Vector2(x + 0.3f, foot + 0.05f), left + right, 1.3f);
                house.transform.SetParent(root, true);
                HouseRects.Add(Rect.MinMaxRect(x - left, foot, x + right, Mathf.Min(foot + height, clipTop)));
                if (foot + height > clipTop) BackRoofs.Add(Rect.MinMaxRect(x - left, clipTop, x + right, foot + height));
                HouseSprites.Add((sprite, Rect.MinMaxRect(x - left, foot, x + right, foot + height)));
                x += right - 0.03f;
            }
        }

        /// <summary>Docs/Nguyên tắc tạo map.md §6: each zone gets its own light colour; the night stays dark between them.</summary>
        private static void PlaceZoneLights(LevelKit kit)
        {
            var window = new Color(1f, 0.86f, 0.5f);
            var market = new Color(1f, 0.62f, 0.32f);
            var sewer = new Color(0.55f, 0.72f, 1f);
            kit.PointLight("Noodle Stall light", new Vector2(3.4f, 10.8f), 3.5f, 0.85f, market);           // R0 landmark
            kit.PointLight("Two-storey Shop light", new Vector2(35.3f, 10.6f), 3f, 0.7f, market);          // R6 landmark
            kit.PointLight("Laundry windows", new Vector2(5.8f, 26.6f), 3f, 0.55f, window);                // R1 residential
            kit.PointLight("Laundry side window", new Vector2(1.6f, 19f), 2.5f, 0.45f, window);
            foreach (var (name, at, _) in MarketStalls)                                                         // R3 market
                kit.PointLight(name + " lantern", at + new Vector2(0f, 1.2f), 3f, 0.7f, market);
            kit.PointLight("Pawnshop sign lantern", new Vector2(43.4f, 22.2f), 3.5f, 0.9f, market);           // R8 shop door
            kit.PointLight("Sewer cold light", new Vector2(24.5f, 32.8f), 3.5f, 0.8f, sewer);              // R7 exit
            foreach (var y in new[] { 10f, 20f, 28f })
                kit.PointLight("Back alley light", new Vector2(49.4f, y), 3f, 0.5f, window);               // C7
        }

        // ------------------------------------------------------------------ room content (spec "Nội dung từng room")
        internal static readonly Color LampColor = new Color(1f, 0.82f, 0.52f);

        private static void PlaceRoomContent(LevelKit kit)
        {
            // R0 Truck yard — start, one dumpster to hide in.
            Solid(kit, "Yard Crates", "crate_stack", new Vector2(3.2f, 8.2f));
            Solid(kit, "Yard Drum", "oil_drum_00", new Vector2(10.4f, 4.8f), new Vector2(0.6f, 0.5f));
            Solid(kit, "Yard Tires", "tire_stack", new Vector2(9.2f, 4.7f), new Vector2(1f, 0.4f), new Vector2(0f, 0.2f));
            Lamp(kit, "Yard Lamp", new Vector2(7.6f, 8.6f));
            Dumpster(kit, "city-07-dumpster-yard", new Vector2(9.6f, 7.6f), new Vector2(9.6f, 6.4f));

            // R1 Laundry yard — civilian clothes on the line (objective 1, switches the outfit).
            var lineFull = kit.Prop("Clothesline (full)", Theme, "clothesline_00", new Vector2(6.8f, 22.4f), false);
            var lineEmpty = kit.Prop("Clothesline (taken)", Theme, "clothesline_01", new Vector2(6.8f, 22.4f), false);
            lineEmpty.SetActive(false);
            kit.QuestPickup("Civilian Clothes", "civilian_clothes", new Vector2(6.8f, 21.6f), "city-07-clothes", "civilian_clothes",
                "civilian_clothes_found", "Lấy quần áo thường và mặc vào", "civilian");
            kit.Reveal("civilian_clothes_found", new[] { lineEmpty }, new[] { lineFull });
            kit.SupportPickup("Laundry Can", "tin_can", new Vector2(3.5f, 17.5f), "city-07-can-laundry");
            kit.DarkZone(new Vector2(4f, 24.5f), new Vector2(4f, 3f), "Laundry yard shadow");
            Solid(kit, "Laundry Crates", "crate_stack", new Vector2(2.7f, 22.4f));            // cluster against the west houses
            Solid(kit, "Laundry Drum", "oil_drum_01", new Vector2(2.6f, 23.6f), new Vector2(0.6f, 0.5f));
            Solid(kit, "Laundry Crates SE", "crate_stack", new Vector2(12.3f, 16.8f));          // second cluster by the C3 houses
            Solid(kit, "Laundry Drum SE", "oil_drum_00", new Vector2(11.3f, 16.5f), new Vector2(0.6f, 0.5f));
            kit.Prop("Spare Clothesline", Theme, "clothesline_01", new Vector2(9.6f, 21.8f), false);       // empty line, decor
            Solid(kit, "Laundry Trash", "trash_pile", new Vector2(11.9f, 25.05f), new Vector2(1.3f, 0.3f), new Vector2(0f, 0.15f));

            // R2 Trash alley — two dumpsters, throwables, shadow along the south wall.
            Dumpster(kit, "city-07-dumpster-alley-a", new Vector2(20.2f, 6.6f), new Vector2(20.2f, 5.4f));
            Dumpster(kit, "city-07-dumpster-alley-b", new Vector2(25.6f, 6.6f), new Vector2(25.6f, 5.4f));
            Solid(kit, "Alley Drum", "oil_drum_01", new Vector2(18.8f, 4.8f), new Vector2(0.6f, 0.5f));
            kit.SupportPickup("Alley Can", "tin_can", new Vector2(23f, 4.9f), "city-07-can-alley");
            kit.SupportPickup("Alley Stone", "stone", new Vector2(26.6f, 4.8f), "city-07-stone-alley");
            kit.DarkZone(new Vector2(23f, 3.6f), new Vector2(10f, 2f), "Trash alley shadow");

            // R3 Market street — stalls on both curbs face each other across the road (y 18.8..22.4), C3 to the shop street.
            // North curb uses the front sprite, south curb the back view (counter towards the road). Low props: they block
            // walking but not sight, so vendors behind their counters watch the road. Gap x 20.9..25.1 keeps C4 and C9 open.
            foreach (var (name, at, sprite) in MarketStalls)
                kit.LowProp(name, Theme, sprite, at, new Vector2(2.6f, 0.9f), new Vector2(0f, 0.45f));
            Lamp(kit, "Square Lamp NW", new Vector2(21.6f, 23.6f));
            Lamp(kit, "Square Lamp SE", new Vector2(21.4f, 17.4f));
            kit.SupportPickup("Square Bottle", "glass_bottle", new Vector2(24.4f, 23.4f), "city-07-bottle-square");

            // R4 Pawnshop (interior, In = shifted off the map) — counter, the owner (a thrown item on the shop floor pulls them away), safe key.
            Solid(kit, "Pawn Counter", "pawn_counter", In(42f, 20.2f), new Vector2(2.6f, 0.7f), new Vector2(0f, 0.35f));
            Solid(kit, "Shop Crates", "crate_stack", In(44.6f, 17.2f));
            Solid(kit, "Shop Shelf", "pawn_shelf", In(45.05f, 23.15f), new Vector2(1.6f, 0.4f), new Vector2(0f, 0.2f));
            PlaceOwner(kit);
            var key = kit.QuestPickup("Safe Key", "brass_key", In(42.2f, 21.7f), "city-07-safe-key", "pawnshop_safe_key",
                "pawnshop_safe_key_found", "Lấy chìa khóa két");
            key.gameObject.SetActive(false);
            kit.Reveal("pawnshop_owner_distracted", new[] { key.gameObject }, null, "pawnshop_safe_key_found");
            kit.PointLight("Shop Lamp", In(42f, 21.5f), 4.5f, 0.85f, LampColor);

            // R5 Back store — the safe with the cipher note (objective 4) and the level's checkpoint.
            var safe = kit.Chest("Pawnshop Safe", In(42f, 32.6f), "city-07-safe", "cipher_note_found", "Mở két lấy tờ mật mã");
            var safeClosed = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "pawn_safe_00"));
            safe.GetComponent<SpriteRenderer>().sprite = safeClosed;
            LevelKit.SetArray(safe, "openFrames", new[] { safeClosed, LevelKit.SpriteAt(LevelKit.PropPath(Theme, "pawn_safe_01")) });
            Solid(kit, "Store Crates A", "crate_stack", In(39f, 32.6f));
            Solid(kit, "Store Crates B", "crate_stack", In(44.8f, 28.9f));
            Solid(kit, "Store Shelf A", "pawn_shelf", In(38.95f, 29.1f), new Vector2(1.6f, 0.4f), new Vector2(0f, 0.2f));
            Solid(kit, "Store Shelf B", "pawn_shelf", In(44.95f, 32.3f), new Vector2(1.6f, 0.4f), new Vector2(0f, 0.2f));
            kit.PointLight("Store Bulb", In(42f, 31f), 3.5f, 0.7f, LampColor);
            kit.Checkpoint("after-cipher", In(41.5f, 29.4f), "cipher_note_found");

            // R6 Abandoned house — empty, dark, an energy drink for taking the long way round.
            Solid(kit, "House Crates", "crate_stack", new Vector2(37.2f, 8.2f));
            Solid(kit, "House Drum", "oil_drum_00", new Vector2(44.4f, 4.8f), new Vector2(0.6f, 0.5f));
            Solid(kit, "House Debris Crates", "crate_stack", new Vector2(40.4f, 7.8f));       // cover in the empty room
            Solid(kit, "House Debris Drum", "oil_drum_01", new Vector2(41.5f, 7.4f), new Vector2(0.6f, 0.5f));
            Solid(kit, "Forecourt Crates", "crate_stack", new Vector2(30.8f, 8.6f));            // corner of the shop forecourt
            Solid(kit, "Forecourt Drum", "oil_drum_00", new Vector2(31.9f, 8.4f), new Vector2(0.6f, 0.5f));
            Solid(kit, "House Tires", "tire_stack", new Vector2(38.4f, 4.7f), new Vector2(1f, 0.4f), new Vector2(0f, 0.2f));
            Solid(kit, "House Trash", "trash_pile", new Vector2(43.6f, 8.7f), new Vector2(1.3f, 0.3f), new Vector2(0f, 0.15f));
            kit.SupportPickup("House Energy", "energy_drink", new Vector2(40.5f, 4.5f), "city-07-energy-house");
            kit.DarkZone(new Vector2(41f, 6f), new Vector2(10f, 8f), "Abandoned house darkness");

            // R7 Sewer access — the manhole exit (objective 5) and a dumpster beside it.
            var manholeClosed = kit.Dressing("Manhole (closed)", Theme, "manhole_00", new Vector2(24.5f, 32.6f), -8);
            var manholeOpen = kit.Dressing("Manhole (open)", Theme, "manhole_03", new Vector2(24.5f, 32.6f), -8);
            manholeOpen.SetActive(false);
            kit.QuestAction(manholeClosed, "city-07-manhole", "city_transition_opened", "Mở nắp cống và chui xuống", "interact", 1.1f);
            kit.Reveal("city_transition_opened", new[] { manholeOpen }, new[] { manholeClosed });
            kit.AutoAdvance("city_transition_opened", 1.4f, "Rook chui xuống cống ngầm…");
            Lamp(kit, "Sewer Lamp", new Vector2(20.8f, 34.2f));
            Solid(kit, "Sewer Trash", "trash_pile", new Vector2(28.4f, 30.3f), new Vector2(1.3f, 0.3f), new Vector2(0f, 0.15f));
            Dumpster(kit, "city-07-dumpster-sewer", new Vector2(27.2f, 33.2f), new Vector2(27.2f, 32f));
        }

        /// <summary>Four police patrols; every waypoint sits on a walkable room cell.</summary>
        private static void PlaceCivilians(LevelKit kit)
        {
            // Bystanders: the eight slum looks from Tools/draw_civilians.py, dealt from a seeded shuffled deck so neighbours
            // never share a look (and a rebuild deals the same market).
            var rng = new System.Random(707);
            var deck = new List<string>();
            string last = null;
            string NextLook()
            {
                if (deck.Count == 0)
                {
                    deck.AddRange(SlumLooks.OrderBy(_ => rng.Next()));
                    if (deck[0] == last) { deck.Add(deck[0]); deck.RemoveAt(0); }
                }
                last = deck[0];
                deck.RemoveAt(0);
                return last;
            }

            // R1: washer by the west wall, glancing west/north — away from the C1 → clothes line path.
            kit.Civilian("Laundry Washer", new Vector2(3.2f, 19.5f), "Slum03", new[] { Vector2.left, Vector2.up });
            // R3: a vendor behind every counter watching the road, and one or two buyers in front of it facing the counter.
            // South-row vendors stand tight behind their stall: the tin fence covers the first floor row below it.
            // Buyers are triggers so they never wall off the road.
            for (var i = 0; i < MarketStalls.Length; i++)
            {
                var (stall, at, sprite) = MarketStalls[i];
                var south = sprite.StartsWith("market_stall_back");
                var name = stall == "Market Stall N1" ? "Stall Vendor West" : stall == "Market Stall N6" ? "Stall Vendor East" : stall.Replace("Market Stall", "Stall Vendor");
                kit.Civilian(name, at + new Vector2(0f, south ? -0.15f : 0.7f), NextLook(),
                    new[] { south ? Vector2.up : Vector2.down, i % 2 == 0 ? Vector2.left : Vector2.right });
                var toCounter = south ? Vector2.down : Vector2.up;
                var front = at.y + (south ? 1.85f : -0.55f);   // south buyers stand back far enough to show over the awning
                var offsets = i % 2 == 0 ? new[] { -0.6f, 0.6f } : new[] { i % 4 < 2 ? -0.4f : 0.4f };
                for (var b = 0; b < offsets.Length; b++)
                {
                    var buyer = kit.Civilian(stall.Replace("Market Stall", "Stall Buyer") + " " + (char)('a' + b),
                        new Vector2(at.x + offsets[b], front), NextLook(), new[] { toCounter });
                    buyer.GetComponent<CapsuleCollider2D>().isTrigger = true;
                }
            }
            // Festival-goers (alone or in pairs) wander the road at random — each picks a random spot, strolls there,
            // lingers, moves on (seeded: retries replay the same walk). Trigger crowds: they never block, Rook can blend in.
            var road = Rect.MinMaxRect(15f, 19.2f, 37f, 21.9f);
            for (var i = 0; i < 12; i++)
            {
                var pair = i % 6 == 0;   // two of them stroll as a couple
                var group = pair ? new[] { NextLook(), NextLook() } : new[] { NextLook() };
                var start = new Vector2(road.xMin + (i + 0.5f) * road.width / 12f, road.yMin + (i * 7 % 5) * road.height / 4f);
                kit.Crowd("Festival Goer " + (i + 1), start, group, radius: pair ? 0.8f : 0.6f, walkSpeed: 0.5f + (i * 3 % 5) * 0.1f,
                    wanderArea: road, seed: 701 + i);
            }
        }

        private static void PlaceGuards(LevelKit kit)
        {
            // R1: paces along the north wall, looking east/west — sneak to the clothes line below its gaze.
            kit.Guard("Laundry Patrol", new Vector2(10.4f, 24.6f), new[] { new Vector2(10.4f, 24.6f), new Vector2(3.4f, 24.6f) });
            // R2: paces the north band behind the dumpsters; corridor walls hide C2/C6 from it, but it watches C4.
            kit.Guard("Alley Patrol", new Vector2(26.8f, 8.1f), new[] { new Vector2(26.8f, 8.1f), new Vector2(19.2f, 8.1f) });
            // R3: paces north-south across the road through the gap between the stall columns (C4 mouth ↔ C9 mouth).
            kit.Guard("Square Patrol", new Vector2(22.4f, 17.6f), new[] { new Vector2(22.4f, 17.6f), new Vector2(22.4f, 23.9f) });
            // R7: slow beat in front of the manhole.
            kit.Guard("Sewer Watch", new Vector2(21.4f, 31.2f), new[] { new Vector2(21.4f, 31.2f), new Vector2(26.2f, 31.2f) },
                patrolSpeed: 1.8f);
        }

        /// <summary>R3 market street: south curb (foot y 17.9, back view) and north curb (foot y 22.4), face to face.
        /// Two stalls west of the C4/C9 gap (x 20.9..25.1), four east of it.</summary>
        private static readonly string[] SlumLooks = { "Slum01", "Slum02", "Slum03", "Slum04", "Slum05", "Slum06", "Slum07", "Slum08" };

        private static readonly (string name, Vector2 at, string sprite)[] MarketStalls = BuildMarketStalls();

        private static (string, Vector2, string)[] BuildMarketStalls()
        {
            var xs = new[] { 16.8f, 19.6f, 26.4f, 29.2f, 32f, 34.8f };
            var stalls = new List<(string, Vector2, string)>();
            for (var i = 0; i < xs.Length; i++)
                stalls.Add(("Market Stall S" + (i + 1), new Vector2(xs[i], 17.9f), "market_stall_back_0" + (i % 2)));
            for (var i = 0; i < xs.Length; i++)
                stalls.Add(("Market Stall N" + (i + 1), new Vector2(xs[i], 22.4f), "market_stall_0" + ((i + 1) % 2)));
            return stalls.ToArray();
        }

        /// <summary>A position inside the pawnshop, given in the old on-map coordinates and moved to the interior.</summary>
        private static Vector2 In(float x, float y) => new Vector2(x + Level07Layout.InteriorShift, y);

        private static void PlaceOwner(LevelKit kit)
        {
            var post = In(41.2f, 21.5f);
            var witness = kit.Civilian("Pawnshop Owner", post, "PawnOwner", new[] { Vector2.down });
            witness.gameObject.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var owner = witness.gameObject.AddComponent<Gameplay.PawnshopOwner>();
            var so = new UnityEditor.SerializedObject(owner);
            so.FindProperty("post").vector2Value = post;
            var aisle = so.FindProperty("aisle");
            aisle.arraySize = 2;
            aisle.GetArrayElementAtIndex(0).vector2Value = In(44.4f, 21.5f);
            aisle.GetArrayElementAtIndex(1).vector2Value = In(44.4f, 19.2f);
            so.FindProperty("hearingArea").rectValue = Rect.MinMaxRect(38.3f + Level07Layout.InteriorShift, 16.3f, 45.7f + Level07Layout.InteriorShift, 19.8f);
            so.FindProperty("shopArea").rectValue = Level07Layout.RoomById("R4").Area.WorldRect;   // any noise inside the shop
            so.FindProperty("animator").objectReferenceValue = witness.GetComponent<Animator>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject Solid(LevelKit kit, string name, string sprite, Vector2 at, Vector2? size = null, Vector2? offset = null) =>
            kit.Prop(name, Theme, sprite, at, true, size, offset);

        internal static void Lamp(LevelKit kit, string name, Vector2 at)
        {
            Solid(kit, name, "street_lamp", at, new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            kit.PointLight(name + " light", at + new Vector2(0f, 1.6f), 4f, 0.85f, LampColor);
        }

        internal static void Dumpster(LevelKit kit, string id, Vector2 at, Vector2 exit)
        {
            var dumpster = Solid(kit, "Dumpster " + id, "dumpster", at, new Vector2(2.2f, 0.8f), new Vector2(0f, 0.4f));
            kit.Hiding(dumpster, id, exit, "Trốn vào thùng rác");
        }

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.45f, 0.47f, 0.5f), ["R1"] = new Color(0.55f, 0.5f, 0.4f), ["R2"] = new Color(0.42f, 0.4f, 0.36f),
                ["R3"] = new Color(0.58f, 0.56f, 0.5f), ["R4"] = new Color(0.78f, 0.6f, 0.38f), ["R5"] = new Color(0.66f, 0.52f, 0.36f),
                ["R6"] = new Color(0.4f, 0.42f, 0.44f), ["R7"] = new Color(0.36f, 0.5f, 0.56f), ["R8"] = new Color(0.78f, 0.6f, 0.38f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level07Layout.Rooms.Where(r => !Level07Layout.IsInterior(r.Id)))     // the interior is off the map
                for (var i = 0; i < room.Parts.Length; i++)
                    regions.Add(new LevelMapRegion(room.Name, room.Parts[i].WorldRect, tints[room.Id], i == 0 ? room.MapLabel : ""));
            foreach (var k in Level07Layout.Corridors)
                foreach (var p in k.Parts)
                    regions.Add(new LevelMapRegion(k.Id, p.WorldRect, new Color(0.4f, 0.42f, 0.45f), null));
            var b = Level07Layout.Bounds;
            return LevelKit.Layout("KHU Ổ CHUỘT · MÀN 07/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Clothes marker", Level07Layout.RoomById("R1").Area.Center, new Color(1f, 0.85f, 0.3f), "ĐỒ", 8f),
                    new LevelMapMarker("Safe marker", new Vector2(41.5f, 23.5f), new Color(1f, 0.7f, 0.3f), "KÉT", 8f),
                    new LevelMapMarker("Manhole marker", Level07Layout.RoomById("R7").Area.Center, new Color(1f, 0.48f, 0.27f), "RA", 10f)
                });
        }
    }
}
