using System;
using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static BreakoutIsle.Editor.Level07SceneBuilder;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 9 — Night market and centre (Map 3). Nine rooms joined by corridors (see <see cref="Level09Layout"/>): cut
    /// the market cameras at the breaker in the power alley, take the harbor pass from the police records room (reach the
    /// station house through the square crowd, or round the back past the dog; its door (E) leads inside, laid out off
    /// the map), then badge out through the harbor gate.
    /// Spec: Docs/_specs/level09-night-market.md.
    /// </summary>
    public static class Level09SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 09 Night Market")]
        public static void Build()
        {
            var kit = new LevelKit("city-09", "Level09_NightMarket");
            kit.BeginScene(1f, new Color(1f, 0.98f, 0.96f), new Color(0.03f, 0.03f, 0.06f));
            PaintTiles(kit);

            kit.Begin("Level09_Objectives", "CampaignLevel09", new[]
            {
                "Gạt cầu dao ở hẻm điện để tắt camera khu chợ",
                "Lấy thẻ ra vào bến cảng trong phòng hồ sơ",
                "Dùng thẻ mở cổng ra bến cảng"
            }, new Vector2(5.5f, 4.5f), "city-09-start");
            kit.Ambience("ambience.city");
            PlaceCamerasAndBreaker(kit);
            PlaceRoomContent(kit);
            PlaceHouses(kit);
            PlaceGuards(kit);
            PlaceCivilians(kit);

            kit.Finish(MapLayout(), "12 rooms + 12 corridors: power plant breaker, records room pass, harbor gate at the end of the road.");
        }

        // ------------------------------------------------------------------ tiles
        /// <summary>Square floor tiles from City/Tiles (the blend ground comes in a later pass).</summary>
        private static Func<int, int, Tile> Mix(string baseTile, string variantA, string variantB) =>
            Level07SceneBuilder.Mix(LevelKit.Tile(Theme, baseTile), LevelKit.Tile(Theme, variantA), LevelKit.Tile(Theme, variantB));

        /// <summary>The station's square floor tiles (Tools/kitbash_station_interior.py).</summary>
        private static Tile StationFloor(string name) =>
            LevelKit.TileFromSprite("City/Sewer", name, LevelKit.Root + "/Art/Environment/City/Tiles/Sewer/" + name + ".png", false);

        private static void PaintTiles(LevelKit kit)
        {
            // Only the police station (concrete) and its records room + door (wood) keep square floors; every outdoor
            // surface is blend ground (PaintGround) and leaves Floor empty for the painted markings.
            var tiled = StationFloor("station_floor");
            var station = Level07SceneBuilder.Mix(tiled, tiled, StationFloor("station_floor_worn"));
            var wood = LevelKit.Tile(Theme, "wood_planks");
            var plant = Mix("concrete", "concrete_oil_stain", "concrete");
            Tile Indoor(string id, int x, int y) => id == "R5" ? station(x, y) : id == "R11" ? plant(x, y) : id == "R6" || id == "C8" ? wood : null;
            foreach (var room in Level09Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, (x, y) => Indoor(room.Id, x, y));
            }
            foreach (var c in Level09Layout.Corridors)
                foreach (var p in c.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => Indoor(c.Id, x, y));

            // Painted markings: crosswalks at the square exits, parking bays, the hazard strip before the harbor gate.
            var crossH = LevelKit.Tile(Theme, "crosswalk_h");
            var crossV = LevelKit.Tile(Theme, "crosswalk_v");
            kit.PaintFloor(19, 19, 19, 20, (x, y) => crossV);  // C3 mouth
            kit.PaintFloor(33, 19, 33, 20, (x, y) => crossV);  // C6 mouth
            kit.PaintFloor(22, 14, 23, 14, (x, y) => crossH);  // C4 mouth
            kit.PaintFloor(25, 25, 26, 25, (x, y) => crossH);  // C10 mouth
            var bay = LevelKit.Tile(Theme, "concrete_bay_line");
            for (var x = 20; x <= 29; x += 3) kit.PaintFloor(x, 36, x, 38, (cx, cy) => bay);
            var road = LevelKit.Tile(Theme, "road_line_h");
            kit.PaintFloor(39, 36, 47, 36, (x, y) => road);
            var hazard = LevelKit.Tile(Theme, "concrete_hazard");
            kit.PaintFloor(43, 53, 45, 53, (x, y) => hazard);
            var roadLine = LevelKit.Tile(Theme, "road_line_v");
            kit.PaintFloor(44, 41, 44, 52, (x, y) => roadLine);

            // Outdoors the houses are the walls (PlaceHouses); what is left becomes the low tin fence. Only the police
            // station and its records room keep real walls.
            var tin = LevelKit.Tile(Theme, "corrugated_wall", true);
            var b = Level09Layout.Bounds;
            kit.SurroundWithWalls(tin, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            var ib = Level09Layout.InteriorBounds;
            kit.SurroundWithWalls(tin, new Rect(ib.Left, ib.Bottom, ib.Right - ib.Left, ib.Top - ib.Bottom));
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d)) kit.Walls.SetTile(cell + d, tin);

            PaintStationWalls(kit);
            PaintGround(kit);
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        /// <summary>
        /// Inside the station: tall north walls (two brick face rows) and wall-top slabs elsewhere, auto-joined by which
        /// sides face the floor; the tiles are Level 8's (Tools/draw_sewer_walls.py, Docs/_specs/level08-sewer-walls.md).
        /// Walls keeps an invisible solid cell under each; the visuals sit on Ground so every actor draws in front of them.
        /// The inner door cell stays open (PlaceDoors shows the floor there).
        /// </summary>
        private static void PaintStationWalls(LevelKit kit)
        {
            const int faceHeight = 2;
            var open = new HashSet<Vector2Int>(Level09Layout.WalkableCells().Where(c => Level09Layout.IsInterior(Level09Layout.AreaAt(c))));
            var doors = new HashSet<Vector2Int>(Level09Layout.Doors.Select(d => d.InsideWall));
            var faces = new Dictionary<Vector2Int, int>();
            // C8 is a doorway frame: the wall over it stays a top slab, so faces rise only above room cells.
            foreach (var c in open.Where(c => !open.Contains(c + Vector2Int.up) && Level09Layout.AreaAt(c) != "C8"))
                for (var d = 1; d <= faceHeight && !open.Contains(c + Vector2Int.up * d); d++)
                    faces[c + Vector2Int.up * d] = d;
            var tops = new HashSet<Vector2Int>();
            foreach (var c in open.Concat(faces.Keys))
                for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!open.Contains(n) && !faces.ContainsKey(n) && !doors.Contains(n)) tops.Add(n);
                    }

            // The power plant (R11) gets cast concrete panels with a hazard strip (Tools/draw_power_walls.py); the station
            // cream paint over a teal wainscot with a wood rail (Tools/kitbash_station_interior.py), brick-capped.
            bool Plant(Vector2Int c) => c.x >= Level09Layout.PowerView.Left;
            string Kind(Vector2Int c) => Plant(c) ? "plant" : "paint";
            var look = kit.ExtraTilemap("Station walls", "World", -90, false);
            var solid = LevelKit.InvisibleSolidTile();
            void Paint(Vector2Int c, string name)
            {
                kit.Walls.SetTile(new Vector3Int(c.x, c.y, 0), solid);
                look.SetTile(new Vector3Int(c.x, c.y, 0),
                    LevelKit.TileFromSprite("City/Sewer", name, LevelKit.Root + "/Art/Environment/City/Tiles/Sewer/" + name + ".png", false));
            }
            foreach (var f in faces)
            {
                var edge = (open.Contains(f.Key + Vector2Int.left) ? 1 : 0) | (open.Contains(f.Key + Vector2Int.right) ? 2 : 0);
                Paint(f.Key, $"face_{Kind(f.Key)}_{(f.Value == 1 ? "lower" : "upper")}_{edge}");
            }
            foreach (var t in tops)
            {
                var mask = (tops.Contains(t + Vector2Int.up) ? 0 : 1) | (tops.Contains(t + Vector2Int.right) ? 0 : 2) |
                           (tops.Contains(t + Vector2Int.down) ? 0 : 4) | (tops.Contains(t + Vector2Int.left) ? 0 : 8);
                Paint(t, $"walltop_{(Plant(t) ? "sewer" : "brick")}_{mask:00}");
            }
        }

        private const int Sidewalk = 1, Road = 2, Plaza = 3, Dirt = 4;   // Level07SceneBuilder.GroundNames: concrete, asphalt, cobble, dirt
        private const int ForestBottom = 40;                              // the trees fill every row from here up to the fence
        private const float GateFoot = 54f;                               // harbor gate and fence feet, at the end of R10

        /// <summary>
        /// Outdoor ground (Docs/_specs/level09-houses.md): a one-tile sidewalk along every room edge that meets a house or
        /// fence (it breaks at alley mouths so the road runs in), asphalt road in the rest of the rooms and in the alleys,
        /// and the central square paved with stone inside its sidewalk. Road and plaza blend softly; the sidewalk is square
        /// pale concrete on Floor with a curb (Tools/draw_curb_edges.py) wherever it meets them, so streets read clearly.
        /// </summary>
        private static void PaintGround(LevelKit kit)
        {
            var walk = Level09Layout.WalkableCells();
            var outdoor = walk.Where(c => !Level09Layout.IsInterior(Level09Layout.AreaAt(c))).ToList();
            bool Edge(Vector2Int c) => !walk.Contains(c + Vector2Int.up) || !walk.Contains(c + Vector2Int.down) ||
                                       !walk.Contains(c + Vector2Int.left) || !walk.Contains(c + Vector2Int.right);
            int GroundOf(Vector2Int c)
            {
                var id = Level09Layout.AreaAt(c);
                if (c.y > GateFoot) return Sidewalk;                 // past the gate: one seamless harbor concrete (blend, no slabs)
                if (id == null) return Dirt;                         // forest floor along the harbor road
                if (id[0] == 'C' || id == "R10") return Road;
                return Edge(c) ? Sidewalk : id == "R2" || id == "R9" ? Plaza : Road;
            }
            var b = Level09Layout.Bounds;
            var forest = new List<Vector2Int>();
            for (var y = ForestBottom; y <= b.Top; y++)
                for (var x = b.Left; x <= b.Right; x++)
                    if (!walk.Contains(new Vector2Int(x, y))) forest.Add(new Vector2Int(x, y));
            PaintBlendGround(kit, outdoor.Concat(forest).ToList(), GroundOf);

            var slab = Level07SceneBuilder.Mix("ground_concrete", "ground_concrete", "ground_concrete_cracked");
            var sides = new[] { ("n", Vector2Int.up), ("s", Vector2Int.down), ("e", Vector2Int.right), ("w", Vector2Int.left) };
            var curbs = sides.Select(d => (d.Item2, LevelKit.Tile(Theme, "curb_edge_" + d.Item1), kit.ExtraTilemap("Curb " + d.Item1, "World", -98, false))).ToArray();
            foreach (var c in outdoor.Where(c => GroundOf(c) == Sidewalk && c.y <= GateFoot))
            {
                var cell = new Vector3Int(c.x, c.y, 0);
                kit.Floor.SetTile(cell, slab(c.x, c.y));
                foreach (var (dir, tile, map) in curbs)
                    if (outdoor.Contains(c + dir) && GroundOf(c + dir) != Sidewalk) map.SetTile(cell, tile);
            }
        }

        // ------------------------------------------------------------------ houses (Docs/_specs/level09-houses.md)
        // Houses are the walls of the outdoor rooms. Each gap between room bands holds one front row facing the room
        // south of it (the room north of it sees the roofs); the map's south edge shows house backs whose roofs reach a
        // tile over the street; side houses (gable to the camera) close the east / west gaps. The police station is a house
        // on R9 whose door (E) leads to its inside off the map (R5 / R6 keep their walls there).
        private static void PlaceHouses(LevelKit kit)
        {
            var houses = new HouseRows(kit, Theme);
            // south edge of the map: house backs, roofs 1 tile over the room edge
            houses.BackRow(1.6f, 2f, 1f, "ew_back_tin", "ew_back_flat");  // under R0
            houses.BackRow(10.9f, 4f, 1f, "ew_back_tile");  // under C2
            houses.BackRow(15.9f, 2f, 1f, "ew_back_flat", "ew_back_tin", "0.3");  // under R3
            houses.BackRow(28.3f, 4f, 1f, "ew_back_flat");  // under C5
            houses.BackRow(33.0f, 2f, 1f, "ew_back_tile", "ew_back_tin");  // under R4
            houses.Row(-0.875f, 2f, "ew_side_wood_r");  // R0 west
            houses.Row(43.0f, 2f, "ew_side_plaster_l");  // R4 east
            // between the bottom and middle bands: fronts facing the bottom rooms, roofs to the middle rooms
            houses.Row(-0.95f, 8f, "ew_ramen_machiya");  // R0 north, west of C1
            houses.Row(7.0f, 8f, "ew_narrow_tenement");  // R0 north, east of C1
            houses.Row(11.05f, 6f, "ew_izakaya_bar");  // C2 north
            houses.Row(16.0f, 7f, "ew_butcher_shop");  // R3 north, west of C4: the meat comes from its stall
            houses.Row(24.0f, 7f, "ew_power_plant");  // R3 north, east of C4: door (26, 7) on the pivot, the breaker inside
            houses.Row(28.5f, 6f, "ew_narrow_tenement");  // C5 north
            houses.Row(33.6f, 8f, "ew_garage");  // R4 north, west of C7
            houses.Row(42.0f, 8f, "ew_izakaya_bar");  // R4 north, east of C7
            houses.Row(14.0f, 13.37f, "ew_side_plaster_l");  // below C3, faces R1
            houses.Row(34.0f, 13.37f, "ew_side_wood_l");  // below C6, faces R2
            // between the middle and top bands
            houses.Row(-0.875f, 15f, "ew_side_plaster_r");  // R1 west
            houses.Row(-0.875f, 20.35f, "ew_side_wood_r");
            houses.Row(-0.6f, 26f, "ew_stacked_patchwork", "ew_family_house", "ew_clock_shop");  // R1 north
            houses.Row(14.06f, 21f, "ew_side_wood_l");  // above C3, faces R1
            houses.Row(17.03f, 26f, "ew_cinema");  // R2 north, landmark on the left third
            houses.Row(27.0f, 26f, "ew_clock_shop", "ew_corner_grocery", "ew_narrow_tenement");  // R2 north, east of C10
            houses.Row(38.406f, 21f, "ew_police_station");  // R9 north, door cell (42, 21) on the pivot
            houses.Row(49.0f, 16f, "ew_side_plaster_l");  // R9 east
            houses.Row(49.0f, 22f, "ew_side_wood_l");  // C9 east
            houses.BackRow(31.6f, 35f, 0.5f, "ew_back_flat");  // under C11
            houses.Row(15.875f, 33f, "ew_side_plaster_r");  // R8 west
            houses.Row(49.0f, 33f, "ew_side_wood_l");  // R7 east
            // north edge of the map: fronts facing the top rooms
            houses.Row(18.4f, 40f, "ew_bathhouse", "ew_corner_grocery");  // R8 north
            houses.Row(31.1f, 37f, "ew_family_house");  // C11 north
            houses.Row(37.6f, 40f, "ew_stacked_patchwork", "4.2", "ew_garage");  // R7 north, gap for the harbor gate road
            houses.Finish(Level09Layout.WalkableCells());
            // The harbor road runs between trees, not a fence: its wall cells (and those behind the gate) stay solid but unseen.
            var hidden = LevelKit.InvisibleSolidTile();
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
                if (kit.Walls.HasTile(pos) && pos.y >= ForestBottom) kit.Walls.SetTile(pos, hidden);
            DressTinFence(kit, houses.Rects, houses.Sprites);
            PlaceHarborRoad(kit);
            // The fence takes the invisible wall cells of the station and the harbor road for house walls and runs side
            // fences along them: clear those.
            var sideRuns = kit.Floor.transform.parent.Find("Tin fence side runs").GetComponent<Tilemap>();
            foreach (var pos in sideRuns.cellBounds.allPositionsWithin)
                if (pos.y >= ForestBottom || pos.x >= Level09Layout.InteriorBounds.Left) sideRuns.SetTile(pos, null);
            CheckFenceClearOfHouses(kit, houses.Sprites);

            // Pale concrete lots 4 tiles around every path and under every house, darker than the walkable floor, so no
            // roof stands on the void; the camera keeps inside them.
            var lots = kit.ExtraTilemap("Lots (not walkable)", "World", -106, false);
            lots.color = new Color(0.55f, 0.55f, 0.6f);
            var concrete = BlendTile("ground_concrete");
            void Lot(int x, int y)
            {
                if (y >= 0 && y <= Level09Layout.Bounds.Top) lots.SetTile(new Vector3Int(x, y, 0), concrete);
            }
            foreach (var w in kit.Walkable)
                for (var dx = -4; dx <= 4; dx++)
                    for (var dy = -4; dy <= 4; dy++)
                        Lot(w.x + dx, w.y + dy);
            foreach (var (_, r) in houses.Sprites)
                for (var y = Mathf.FloorToInt(r.yMin) - 1; y <= Mathf.CeilToInt(r.yMax); y++)
                    for (var x = Mathf.FloorToInt(r.xMin) - 1; x <= Mathf.CeilToInt(r.xMax); x++)
                        Lot(x, y);
            kit.CameraBounds(new Rect(0f, 0f, 56f, 58f));
            PlaceDoors(kit);
        }

        /// <summary>
        /// The harbor road (Docs/_specs/level09-harbor-road.md): the steel fence with barbed wire runs the whole width of
        /// the map on the gate's foot line, its two gate pieces clamped to the gate posts (Tools/draw_harbor_fence.py);
        /// below it the switch scene's forest (staggered rows, Switch0607SceneBuilder.PlaceTrees) fills both sides of the
        /// road. Trees stand behind the houses north of R7 / R8 (their feet are higher), so none is skipped for them.
        /// </summary>
        private static void PlaceHarborRoad(LevelKit kit)
        {
            var road = Level09Layout.RoomById("R10").Area;
            var b = Level09Layout.Bounds;
            var gateX = (road.Left + road.Right) / 2;
            for (var x = b.Left; x <= b.Right; x++)
            {
                if (x >= road.Left && x <= road.Right) continue;
                var name = x == road.Left - 1 ? "harbor_fence_gate_l" : x == road.Right + 1 ? "harbor_fence_gate_r" :
                    x == b.Left || x == b.Right || Mathf.Abs(x - gateX) % 5 == 0 ? "harbor_fence_post" : "harbor_fence_" + (x % 2);
                kit.Prop("Harbor Fence", Theme, name, new Vector2(x + 0.5f, GateFoot), false);
            }
            const float stepX = 1.5f, stepY = 1.15f;
            var row = 0;
            for (var fy = ForestBottom + 0.6f; fy <= GateFoot - 0.8f; fy += stepY, row++)
                for (var fx = b.Left - 0.5f + (row % 2) * stepX * 0.5f; fx <= b.Right + 1.5f; fx += stepX)
                {
                    var h = (int)(((uint)Mathf.RoundToInt(fx * 10) * 73856093u ^ (uint)Mathf.RoundToInt(fy * 10) * 19349663u) % 10007u);
                    var at = new Vector2(fx + (h % 7 - 3) * 0.05f, fy + (h / 7 % 5 - 2) * 0.04f);
                    if (at.x > road.Left - 0.55f && at.x < road.Right + 1.55f) continue;     // trunk keeps off the road
                    kit.Prop("Road Tree", "Forest", "broadleaf_tree", at, false);
                }
        }

        /// <summary>The house doors (E), as Level 7's pawnshop: station house on R9 ↔ the middle of R5's south wall, power plant on R3 ↔
        /// the south wall of R11. Both insides lie off the map, each its own camera view area; the inner door cell shows the
        /// floor as a doorway.</summary>
        private static void PlaceDoors(LevelKit kit)
        {
            foreach (var v in new[] { Level09Layout.StationView, Level09Layout.PowerView })
                kit.CameraRoom(new Rect(v.Left, v.Bottom, v.Right - v.Left + 1, v.Top - v.Bottom + 1));
            var prompts = new Dictionary<string, (string In, string Out)> { ["station"] = ("Vào đồn", "Ra phố"), ["power"] = ("Vào trạm điện", "Ra hẻm") };
            foreach (var d in Level09Layout.Doors)
            {
                Vector2 Stand(Vector2Int cell, Vector2Int wall) => new Vector2(cell.x + 0.5f, cell.y + 0.5f) - 0.2f * (Vector2)(wall - cell);
                kit.Door("Door " + d.Id + " (outside)", d.OutsideWall, Stand(d.Inside, d.InsideWall), "city-09-door-" + d.Id + "-in", prompts[d.Id].In);
                kit.Door("Door " + d.Id + " (inside)", d.InsideWall, Stand(d.Outside, d.OutsideWall), "city-09-door-" + d.Id + "-out", prompts[d.Id].Out);
                kit.Floor.SetTile(new Vector3Int(d.InsideWall.x, d.InsideWall.y, 0),
                    d.Id == "station" ? StationFloor("station_floor") : LevelKit.Tile(Theme, "concrete"));
            }
            kit.Walls.RefreshAllTiles();
        }

        // ------------------------------------------------------------------ cameras (objective 1)
        private static void PlaceCamerasAndBreaker(LevelKit kit)
        {
            // zRotation: 0 looks north, 90 west, 180 south, 270 east.
            var cameras = new MonoBehaviour[]
            {
                // Each on the house front (or the station's tall north wall) above the room's top row.
                WallCamera(kit, "Camera Stalls North", new Vector2(4.5f, 25.9f), 180f, 27.2f),
                WallCamera(kit, "Camera Stalls East", new Vector2(13.4f, 25.9f), 135f, 27.2f),
                WallCamera(kit, "Camera Square North-West", new Vector2(19.6f, 25.9f), 225f, 27.2f),
                WallCamera(kit, "Camera Square North-East", new Vector2(33.4f, 25.9f), 135f, 27.2f),
                // Either side of the station house door, both aimed at its step: no way in while they are powered.
                DoorCamera(WallCamera(kit, "Camera Station Door West", new Vector2(40.4f, 20.9f), 250f, 22.4f)),
                DoorCamera(WallCamera(kit, "Camera Station Door East", new Vector2(44.6f, 20.9f), 110f, 22.4f)),
            };
            // The breaker box hangs on the power plant's tall north wall: its foot on R11's top row, the box drawn on the
            // panel face on a steel backplate with conduits up to the wall top (Tools/draw_power_walls.py).
            var breaker = kit.PowerSwitch("Market Breaker", Theme, "plant_breaker_on", "plant_breaker_off", new Vector2(93.5f, 8.9f),
                "city-09-breaker", "market_cameras_disabled", "Ngắt cầu dao camera khu chợ", cameras);
            // The trigger auto-centres on the tall wall sprite (up in the wall); keep it at the box foot, in reach from the floor.
            breaker.GetComponent<CircleCollider2D>().offset = new Vector2(0f, 0.5f);
        }

        /// <summary>A door camera sweeps only a little, so the door step never leaves its view.</summary>
        private static SecurityCamera DoorCamera(SecurityCamera camera)
        {
            LevelKit.Set(camera, "sweepArcDegrees", 20f);
            return camera;
        }

        /// <summary>
        /// A security camera mounted on a wall: the camera itself (vision origin, sweep pivot, view cone) stands on the floor
        /// cell under the wall, so its sight never starts inside the wall collider; its sprite becomes a static, smaller
        /// bracket camera on the wall at <paramref name="mountY"/>, lens turned towards the view (the sprite looks west).
        /// </summary>
        private const int WallSortPrecision = 100;   // YSortRenderer's default precision

        private static SecurityCamera WallCamera(LevelKit kit, string name, Vector2 origin, float zRotation, float mountY)
        {
            var camera = kit.SecurityCameraAt(name, origin, zRotation);
            var source = camera.GetComponent<SpriteRenderer>();
            var mount = new GameObject(name + " (wall mount)");
            mount.transform.position = new Vector3(origin.x, mountY, 0f);
            mount.transform.localScale = Vector3.one * 0.6f;
            var sprite = mount.AddComponent<SpriteRenderer>();
            sprite.sprite = source.sprite;
            sprite.sharedMaterial = source.sharedMaterial;
            sprite.sortingLayerName = source.sortingLayerName;
            sprite.flipX = zRotation > 180f;
            // Sort as if it stood just in front of the wall's foot (origin is 0.1 below it), not up at mountY behind the
            // house: otherwise the facade it hangs on draws over it once play starts and only the view cone shows.
            LevelKit.Set(mount.AddComponent<YSortRenderer>(), "orderOffset", Mathf.RoundToInt((mountY - origin.y) * WallSortPrecision) - 5);
            UnityEngine.Object.DestroyImmediate(camera.GetComponent<YSortRenderer>());
            UnityEngine.Object.DestroyImmediate(source);
            return camera;
        }

        // ------------------------------------------------------------------ room content (spec "Nội dung từng room")
        private static void PlaceRoomContent(LevelKit kit)
        {
            // R0 Sewer exit — Rook climbs out of the open manhole; a dumpster to hide in.
            kit.Dressing("Manhole below (open)", Theme, "manhole_03", new Vector2(5.5f, 5.1f), -8);
            Lamp(kit, "Exit Lamp", new Vector2(2.8f, 6.6f));
            Lamp(kit, "Exit Lamp South", new Vector2(2.6f, 3.8f));
            Dumpster(kit, "city-09-dumpster-exit", new Vector2(7.6f, 6.0f), new Vector2(7.6f, 5.0f));

            // R1 West street — crowd A stands in the road, throwables, lamps on the four sidewalks.
            Lamp(kit, "Street Lamp SW", new Vector2(2.6f, 15.6f));
            Lamp(kit, "Street Lamp SE", new Vector2(13.4f, 15.6f));
            Lamp(kit, "Street Lamp N", new Vector2(8.2f, 25.4f));
            Lamp(kit, "Street Lamp NW", new Vector2(2.4f, 24.6f));
            kit.SupportPickup("Stalls Firecracker", "firecracker", new Vector2(12.5f, 19.5f), "city-09-firecracker-stalls");
            kit.SupportPickup("Stalls Can", "tin_can", new Vector2(2.8f, 19.5f), "city-09-can-stalls");

            // R2 Central square — a paved plaza: four lamps, bollards; crowd B circles the centre.
            Lamp(kit, "Square Lamp NW", new Vector2(19.8f, 24.6f));
            Lamp(kit, "Square Lamp NE", new Vector2(33.2f, 24.6f));
            Lamp(kit, "Square Lamp SW", new Vector2(19.8f, 14.4f));
            Lamp(kit, "Square Lamp SE", new Vector2(31.6f, 14.4f));
            Lamp(kit, "Square Lamp N1", new Vector2(23f, 25.4f));
            Lamp(kit, "Square Lamp N2", new Vector2(29.5f, 25.4f));
            Lamp(kit, "Square Lamp S", new Vector2(26.5f, 14.4f));
            Bollard(kit, "Square Bollard A", new Vector2(25f, 15.4f));
            Bollard(kit, "Square Bollard B", new Vector2(28f, 15.4f));
            kit.SupportPickup("Square Bottle", "glass_bottle", new Vector2(32.6f, 16f), "city-09-bottle-square");

            // R3 Power alley — breaker (placed with the cameras), a dumpster, shadow along the north wall, meat for the dog.
            Dumpster(kit, "city-09-dumpster-alley", new Vector2(20.6f, 3.4f), new Vector2(20.6f, 2.5f));
            // R11 Power plant (inside, off the map) — the breaker (placed with the cameras), drums and crates, a work light.
            Solid(kit, "Plant Crates", "crate_stack", new Vector2(90.9f, 3.4f));
            Solid(kit, "Plant Drum A", "oil_drum_00", new Vector2(95.4f, 3.4f), new Vector2(0.6f, 0.5f));
            Solid(kit, "Plant Drum B", "oil_drum_01", new Vector2(96.1f, 4.6f), new Vector2(0.6f, 0.5f));
            kit.PointLight("Power plant light", new Vector2(93.5f, 6.5f), 4.5f, 0.8f, new Color(0.85f, 0.9f, 1f));
            kit.DarkZone(new Vector2(21.5f, 5.5f), new Vector2(11f, 2f), "Power alley north shadow");
            // The meat for the dog lies on the butcher's outdoor stall, in front of the shop window.
            Solid(kit, "Butcher Stall", "meat_display", new Vector2(17.4f, 6.15f), new Vector2(1.5f, 0.5f), new Vector2(0f, 0.25f));
            // The pickup stands at the stall's front edge (the stall's collider would hide it from the interactor's line of
            // sight); its sprite sits up on the stall top.
            var meat = kit.SupportPickup("Alley Meat", "meat", new Vector2(17.4f, 6.05f), "city-09-meat-alley");
            LevelKit.Set(meat, "requiresSneak", true);                            // stolen from under the butcher's nose: sneak (Ctrl) to take it
            LevelKit.Set(meat, "prompt", "Lén lấy miếng thịt (đi nhẹ)");
            ShowOnTop(meat, "Meat on stall", 0.7f);
            kit.Civilian("Butcher", new Vector2(19.6f, 6.5f), "Civilian02", new[] { Vector2.down, Vector2.left, Vector2.right });
            Lamp(kit, "Alley Lamp", new Vector2(26.8f, 3.6f));          // east end, outside the shadow

            // R4 Station yard — crates and drums by the back door, a dumpster.
            Solid(kit, "Yard Crates", "crate_stack", new Vector2(34f, 6.4f));
            Solid(kit, "Yard Drum", "oil_drum_00", new Vector2(35.2f, 6.4f), new Vector2(0.6f, 0.5f));
            Dumpster(kit, "city-09-dumpster-yard", new Vector2(37.6f, 3.4f), new Vector2(37.6f, 5.2f));
            kit.SupportPickup("Yard Stone", "stone", new Vector2(41.6f, 3.6f), "city-09-stone-yard");
            Lamp(kit, "Yard Lamp", new Vector2(42.6f, 4.6f));

            // R5 Police station (Docs/_specs/level09-houses.md, Nội thất đồn; sprites Tools/kitbash_station_interior.py), no
            // hiding. The front counter stands before the south door (walk round either side); bench, plant and water
            // cooler flank the door; along the north wall: lockers, the duty desk, a filing cabinet and the holding cell.
            Furnish(kit, "Station Counter", "station_counter", new Vector2(72.5f, 18.6f), new Vector2(3.5f, 0.5f));
            Furnish(kit, "Station Bench", "station_bench", new Vector2(70.3f, 16.3f), new Vector2(2.5f, 0.4f));
            Furnish(kit, "Station Plant", "potted_plant", new Vector2(68.5f, 16.3f), new Vector2(0.6f, 0.3f));
            Furnish(kit, "Water Cooler", "water_cooler", new Vector2(76.4f, 16.3f), new Vector2(0.7f, 0.3f));
            Furnish(kit, "Staff Lockers", "staff_locker", new Vector2(69.1f, 25.1f), new Vector2(1.4f, 0.4f));
            Furnish(kit, "Duty Desk", "pc_desk", new Vector2(71.4f, 25.05f), new Vector2(2.7f, 0.45f));
            Furnish(kit, "Duty Bin", "waste_bin", new Vector2(73.0f, 24.5f));
            Furnish(kit, "Station Files", "filing_cabinet", new Vector2(73.6f, 25.1f), new Vector2(1.0f, 0.4f));
            Furnish(kit, "Holding Cell Bars", "holding_cell_bars", new Vector2(75.55f, 23.0f), new Vector2(2.95f, 0.3f));
            Furnish(kit, "Holding Cell Cot", "cell_cot", new Vector2(76.0f, 23.45f));
            // West side bars run from the front corner back to the north wall, so the cell is closed on every side.
            Solid(kit, "Holding Cell Side", "holding_cell_side", new Vector2(74.15f, 23.0f), new Vector2(0.25f, 2.1f), new Vector2(0f, 1.05f));
            kit.Prop("Notice Board", Theme, "notice_board", new Vector2(70.6f, 25.9f), false);
            kit.Prop("Wall Clock", Theme, "wall_clock", new Vector2(75.5f, 25.9f), false);
            kit.PointLight("Station lights", In(42f, 21f), 6f, 0.8f, new Color(0.85f, 0.9f, 1f));

            // R6 Records room — the harbor pass on the desk (objective 2) and the level's checkpoint.
            Furnish(kit, "Records Desk", "pc_desk", In(50.5f, 22.8f), new Vector2(2.7f, 0.45f));
            Furnish(kit, "Records Chair", "office_chair", new Vector2(79.0f, 22.3f));
            Furnish(kit, "Archive Shelf West", "archive_shelf", new Vector2(79.0f, 24.9f), new Vector2(1.6f, 0.4f));
            Furnish(kit, "Archive Shelf East", "archive_shelf", new Vector2(81.0f, 24.9f), new Vector2(1.6f, 0.4f));
            Furnish(kit, "Evidence Cage", "evidence_cage", new Vector2(81.4f, 17.2f), new Vector2(2.6f, 0.4f));
            // The pass lies on the desk top; it is taken (E) from the desk's front edge, where nothing blocks the reach.
            var pass = kit.QuestPickup("Harbor Pass", "port_pass", new Vector2(79.75f, 22.55f), "city-09-port-pass", "port_pass",
                "port_pass_found", "Lấy thẻ ra vào bến cảng");
            ShowOnTop(pass, "Pass on desk", 1.45f, 0.6f);
            kit.Checkpoint("after-pass", In(49.5f, 19.5f), "port_pass_found");
            kit.PointLight("Records lamp", In(50.5f, 22f), 3.5f, 0.7f, LampColor);

            // R9 Station front — the forecourt before the station house; lamps either side of the door.
            Lamp(kit, "Station Lamp West", new Vector2(38.6f, 16.4f));
            Lamp(kit, "Station Lamp East", new Vector2(47.6f, 16.4f));

            // R10 Harbor road — at the end of the straight road: badge out with the pass (objective 3, not consumed).
            kit.Gate("Harbor Gate", Theme, "harbor_gate_", new Vector2(44.5f, GateFoot), "city-09-harbor-gate", "harbor_gate_opened",
                "Quẹt thẻ mở cổng cảng", false, new Vector2(3f, 0.9f), new Vector2(0f, 0.45f));
            kit.AutoAdvance("harbor_gate_opened", 1.4f, "Rook ra tới bến cảng…");
            Solid(kit, "Gate Alarm West", "alarm_light_00", new Vector2(43.3f, 55.2f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            Solid(kit, "Gate Alarm East", "alarm_light_01", new Vector2(45.7f, 55.2f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            Lamp(kit, "Gate Lamp West", new Vector2(42.4f, 53.2f));
            Lamp(kit, "Gate Lamp East", new Vector2(46.6f, 53.2f));
            Lamp(kit, "Road Lamp 1", new Vector2(42.4f, 45.2f));
            Lamp(kit, "Road Lamp 2", new Vector2(46.6f, 49.2f));

            // R7 Harbor yard — before the road: lamps at the corners.
            Lamp(kit, "Yard Lamp SW", new Vector2(38.8f, 33.6f));
            Lamp(kit, "Yard Lamp NW", new Vector2(38.6f, 38.6f));
            Lamp(kit, "Yard Lamp NE", new Vector2(48.4f, 38.6f));

            // R8 Car park — the safe way round to the gate: bollards, a drum, a large shadow, an energy drink.
            Bollard(kit, "Car Park Bollard A", new Vector2(22f, 35.4f));
            Bollard(kit, "Car Park Bollard B", new Vector2(27f, 35.4f));
            Solid(kit, "Car Park Drum", "oil_drum_01", new Vector2(29.6f, 38.6f), new Vector2(0.6f, 0.5f));
            kit.DarkZone(new Vector2(25f, 36f), new Vector2(12f, 7f), "Car park darkness");
            kit.SupportPickup("Car Park Energy", "energy_drink", new Vector2(20.5f, 38.2f), "city-09-energy-carpark");
            Lamp(kit, "Car Park Lamp", new Vector2(19.6f, 33.6f));      // at the entrance; the bays stay dark
        }

        /// <summary>Six police (plus two station reserves) and one dog; every waypoint sits on a room cell, on the 0.5 m guard pathfinding grid.</summary>
        private static void PlaceGuards(LevelKit kit)
        {
            // R1: slow beat at the west head of the stall aisle, looking down it.
            kit.Guard("Stalls Watch", new Vector2(3f, 20f), new[] { new Vector2(3f, 20f), new Vector2(3f, 18.5f) }, patrolSpeed: 1.2f);
            // R2: circles the centre of the square around crowd B.
            kit.Guard("Square Patrol", new Vector2(22.5f, 17f), new[]
            {
                new Vector2(22.5f, 17f), new Vector2(30.5f, 17f), new Vector2(30.5f, 21f), new Vector2(22.5f, 21f)
            });
            // R4: flashlight patrol across the station yard, under the back door.
            kit.Guard("Yard Patrol", new Vector2(36f, 6.5f), new[] { new Vector2(36f, 6.5f), new Vector2(41.5f, 6.5f) }, flashlight: true);
            // R5: the desk officer turns between the desk and the wall; the patrol walks the west side, clear of the door.
            kit.Guard("Desk Officer", In(41.5f, 24f), new[] { In(41.5f, 24f), In(41.5f, 24.5f) }, patrolSpeed: 0.5f);
            kit.Guard("Station Patrol", In(39.5f, 17.5f), new[] { In(39.5f, 17.5f), In(39.5f, 23f) });
            // R5 / R6 reserves: unless a firecracker goes off outside, two more police hold the station — one paces behind
            // the counter, one crosses the records room before the pass desk (Docs/_specs/level09-houses.md, Lính dự bị).
            var reserves = new[]
            {
                kit.Guard("Station Reserve Counter", new Vector2(71.5f, 20f), new[] { new Vector2(71.5f, 20f), new Vector2(73.5f, 20f) }, patrolSpeed: 0.8f).gameObject,
                kit.Guard("Station Reserve Records", new Vector2(78.5f, 20.5f), new[] { new Vector2(78.5f, 20.5f), new Vector2(82f, 20.5f) }, patrolSpeed: 1.2f).gameObject,
            };
            var callOut = new GameObject("Station Reserves Call-Out").AddComponent<FirecrackerCallOut>();
            LevelKit.Set(callOut, "persistentId", "city-09-station-reserves");
            LevelKit.SetArray(callOut, "reserves", reserves);
            var ib = Level09Layout.InteriorBounds;
            var so = new SerializedObject(callOut);
            so.FindProperty("ignoredArea").rectValue = new Rect(ib.Left, ib.Bottom, ib.Right - ib.Left + 1, ib.Top - ib.Bottom + 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            // R7: paces the yard in front of the gate.
            kit.Guard("Gate Watch", new Vector2(40f, 34f), new[] { new Vector2(40f, 34f), new Vector2(48f, 34f) }, patrolSpeed: 1.2f);
            // R3 ↔ R4: the dog sniffs the east end of the power alley and the yard through C5, clear of the breaker.
            kit.Dog("Alley Dog", new Vector2(27f, 5f), new[] { new Vector2(27f, 5f), new Vector2(39f, 5f) });
        }

        /// <summary>Five standing bystanders and two crowds: stall vendors and a shopper in R1, two in R2.</summary>
        private static void PlaceCivilians(LevelKit kit)
        {
            kit.Civilian("Vendor South Row", new Vector2(10.5f, 15.6f), "Civilian02", new[] { Vector2.up, Vector2.left });
            kit.Civilian("Vendor North Row", new Vector2(4.5f, 24.2f), "Civilian01", new[] { Vector2.down, Vector2.right });
            kit.Civilian("Stall Shopper", new Vector2(8f, 19.5f), "Civilian03", new[] { Vector2.left, Vector2.right });
            kit.Civilian("Square Onlooker West", new Vector2(20.5f, 21.8f), "Civilian04", new[] { Vector2.down, Vector2.right });
            kit.Civilian("Square Onlooker East", new Vector2(32.5f, 21.8f), "Civilian05", new[] { Vector2.down, Vector2.left });
            // Crowd A stands between the stall rows; crowd B strolls a loop round the centre of the square.
            kit.Crowd("Crowd A", new Vector2(7.5f, 20f), new[] { "Civilian01", "Civilian04", "Civilian05", "Civilian02" });
            kit.Crowd("Crowd B", new Vector2(24.5f, 19f), new[] { "Civilian03", "Civilian05", "Civilian01", "Civilian04" }, new[]
            {
                new Vector2(24.5f, 19f), new Vector2(28.5f, 19f), new Vector2(28.5f, 22f), new Vector2(24.5f, 22f)
            });
        }

        /// <summary>Moves a pickup's look onto the top of the furniture behind it (the meat on the stall, the pass on the desk):
        /// the pickup stays at the furniture's front edge so the interaction reach is not blocked by its collider.</summary>
        private static void ShowOnTop(Component pickup, string name, float lift, float scale = 1f)
        {
            var look = pickup.GetComponent<SpriteRenderer>();
            var onTop = new GameObject(name);
            onTop.transform.SetParent(pickup.transform, false);
            onTop.transform.localPosition = new Vector3(0f, lift, 0f);
            onTop.transform.localScale = Vector3.one * scale;
            var sprite = onTop.AddComponent<SpriteRenderer>();
            sprite.sprite = look.sprite;
            sprite.sortingLayerName = look.sortingLayerName;
            LevelKit.Set(onTop.AddComponent<YSortRenderer>(), "orderOffset", 100);   // drawn on the top, in front of it
            UnityEngine.Object.DestroyImmediate(pickup.GetComponent<YSortRenderer>());
            UnityEngine.Object.DestroyImmediate(look);
            LevelKit.Set(pickup, "spriteRenderer", sprite);
        }

        /// <summary>A station furnishing on its foot, with a soft contact shadow offset to the lower right (as the houses);
        /// solid when given a collider size (its box sits on the foot line).</summary>
        private static void Furnish(LevelKit kit, string name, string sprite, Vector2 at, Vector2? size = null)
        {
            var go = size is Vector2 sz
                ? Solid(kit, name, sprite, at, sz, new Vector2(0f, sz.y / 2f))
                : kit.Prop(name, Theme, sprite, at, false);
            var width = go.GetComponent<SpriteRenderer>().sprite.bounds.size.x * 0.8f;
            var shadow = kit.Dressing("Shadow", Theme, "shadow_blob", at + new Vector2(0.12f, 0.02f), -5);
            shadow.transform.localScale = new Vector3(width / 2f, 1f, 1f);
            shadow.transform.SetParent(go.transform, true);
        }

        /// <summary>A point inside the police station, given in its old on-map coordinates (the inside lies off the map).</summary>
        private static Vector2 In(float x, float y) => new Vector2(x + Level09Layout.InteriorShift, y);

        private static void Bollard(LevelKit kit, string name, Vector2 at) =>
            Solid(kit, name, "bollard", at, new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.42f, 0.44f, 0.48f), ["R1"] = new Color(0.62f, 0.5f, 0.38f), ["R2"] = new Color(0.6f, 0.56f, 0.48f),
                ["R3"] = new Color(0.46f, 0.42f, 0.34f), ["R4"] = new Color(0.48f, 0.48f, 0.5f), ["R5"] = new Color(0.36f, 0.42f, 0.6f),
                ["R6"] = new Color(0.66f, 0.52f, 0.36f), ["R7"] = new Color(0.36f, 0.5f, 0.58f), ["R8"] = new Color(0.4f, 0.42f, 0.44f), ["R9"] = new Color(0.5f, 0.52f, 0.56f), ["R10"] = new Color(0.32f, 0.42f, 0.34f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level09Layout.Rooms.Where(r => !Level09Layout.IsInterior(r.Id)))     // the inside is off the map
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            regions.Add(new LevelMapRegion("Police station", Rect.MinMaxRect(38.4f, 21f, 47f, 27.2f), tints["R5"], "ĐỒN"));
            var b = Level09Layout.Bounds;
            return LevelKit.Layout("CHỢ ĐÊM · MÀN 09/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Breaker marker", new Vector2(26.5f, 8.5f), new Color(1f, 0.85f, 0.3f), "CẦU DAO", 8f),
                    new LevelMapMarker("Pass marker", new Vector2(42.5f, 24.5f), new Color(1f, 0.7f, 0.3f), "THẺ", 8f),
                    new LevelMapMarker("Gate marker", new Vector2(44.5f, GateFoot + 0.5f), new Color(1f, 0.48f, 0.27f), "CỔNG", 10f)
                });
        }
    }
}
