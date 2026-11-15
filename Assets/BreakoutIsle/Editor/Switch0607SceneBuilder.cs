using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Switch Scene Map 2 → Map 3: after the truck escape Rook walks a stone road through the forest to the edge of the
    /// port city. No threats. The road goes straight, meets a T-junction (west branch is a dead end), turns right, left,
    /// left, right and opens onto a cobbled square ringed by houses; wooden arrow signs on the verge point the way.
    /// The forest road is one continuous sprite (Tools/draw_switch_road.py) over grass, so its flagstones span tile
    /// boundaries; the square and alley are autotiled with the path_cobble_* tiles (Tools/generate_city_extra_tiles.py).
    /// </summary>
    public static class Switch0607SceneBuilder
    {
        // Stone road (inclusive cell rects, 4 tiles wide) in walking order. Keep ROAD in Tools/draw_switch_road.py in sync.
        private static readonly RectInt[] Road =
        {
            Cells(6, 0, 9, 13),    // A: straight north from the forest
            Cells(1, 10, 22, 13),  // B: T-junction — west dead end, east is the way on
            Cells(19, 10, 22, 25), // C: north
            Cells(11, 22, 22, 25), // D: west
            Cells(11, 28, 14, 28), // E: river bank between the bridge and the tunnel
        };
        // Forest edge: a river (rows 26–27) crossed by a short wooden bridge, then a rock cliff (rows 29–31) with a
        // half-collapsed tunnel propped up by a log; its narrow passage leads onto the square (Tools/draw_switch_tunnel.py).
        private const int RiverBottom = 26, RiverTop = 27, CliffBottom = 29, CliffTop = 31;
        private static readonly RectInt Bridge = Cells(12, 26, 13, 27);
        private static readonly RectInt Tunnel = Cells(12, 29, 13, 31);
        private static readonly RectInt Square = Cells(6, 32, 25, 37);
        private static readonly RectInt Alley = Cells(13, 38, 18, 42);
        // Houses: wall outline + plank floor, not walkable. They enclose the square and the alley.
        private static readonly (RectInt area, string wall)[] Houses =
        {
            (Cells(1, 32, 5, 37), "brick_wall"), (Cells(26, 32, 30, 37), "corrugated_wall"),
            (Cells(1, 38, 12, 42), "brick_wall"), (Cells(19, 38, 30, 42), "warehouse_wall"),
        };

        private static readonly (string sprite, Vector2 at)[] Signs =
        {
            ("path_sign_up", new Vector2(5.3f, 3.2f)),     // start: straight on
            ("path_sign_right", new Vector2(8f, 14.3f)),   // T-junction: right (left is a dead end)
            ("path_sign_up", new Vector2(23.6f, 11.4f)),   // heading east, road turns north (left turn)
            ("path_sign_left", new Vector2(23.5f, 23.3f)), // heading north, road turns west (left turn)
            ("path_sign_up", new Vector2(10.4f, 23.4f)),   // heading west, road turns north (right turn)
            ("path_sign_up", new Vector2(15.5f, 28.1f)),   // over the bridge, through the tunnel
        };

        private static RectInt Cells(int left, int bottom, int right, int top) => new RectInt(left, bottom, right - left + 1, top - bottom + 1);
        private static bool In(RectInt r, int x, int y) => x >= r.xMin && x < r.xMax && y >= r.yMin && y < r.yMax;

        private static bool IsRoad(int x, int y)
        {
            foreach (var r in Road) if (In(r, x, y)) return true;
            return false;
        }

        private static bool IsCity(int x, int y) => In(Square, x, y) || In(Alley, x, y);

        private static bool IsHouse(int x, int y)
        {
            foreach (var h in Houses) if (In(h.area, x, y)) return true;
            return false;
        }

        /// <summary>Neighbours that do not get a grass fringe: stone, houses, and the forest edge the road comes from.</summary>
        private static bool Open(int x, int y) =>
            (y < 0 && IsRoad(x, 0)) || IsRoad(x, y) || IsCity(x, y) || IsHouse(x, y) || y >= CliffBottom && y <= CliffTop;

        [MenuItem("Breakout Isle/Scenes/Build Switch 06-07 Forest To City")]
        public static void Build()
        {
            var kit = new LevelKit("switch-06-07", "Switch0607_ForestToCity");
            kit.BeginScene(0.42f, new Color(0.62f, 0.72f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var grass = LevelKit.Tile("Forest", "grass_dark");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);
            var planks = LevelKit.Tile("City", "wood_planks");

            var bounds = new RectInt(-1, -1, 34, 45);
            for (var y = bounds.yMin; y < bounds.yMax; y++)
            for (var x = bounds.xMin; x < bounds.xMax; x++)
                kit.Floor.SetTile(new Vector3Int(x, y, 0), grass);
            for (var y = 0; y < bounds.yMax; y++)
            for (var x = 0; x < bounds.xMax; x++)
                if (IsCity(x, y)) kit.Room(x, y, x, y, AutoTile);
                else if (IsRoad(x, y)) kit.Room(x, y, x, y, (_, _) => grass); // walkable; the road sprite draws the stones
            var bank = LevelKit.Tile("Forest", "earth_path");
            for (var x = bounds.xMin; x < bounds.xMax; x++) kit.Floor.SetTile(new Vector3Int(x, RiverTop + 1, 0), bank);
            var water = LevelKit.Tile("Forest", "water_deep");
            kit.Room(Bridge.xMin, Bridge.yMin, Bridge.xMax - 1, Bridge.yMax - 1, (_, _) => water); // walkable water under the planks
            kit.Room(Tunnel.xMin, Tunnel.yMin, Tunnel.xMax - 1, Tunnel.yMax - 1, (_, _) => LevelKit.Tile("Forest", "earth_path"));
            foreach (var (from, to) in new[] { (bounds.xMin, Bridge.xMin - 1), (Bridge.xMax, bounds.xMax - 1) })
            {
                kit.WaterRect(from, RiverBottom, to, RiverBottom, LevelKit.Tile("Forest", "shore_bottom"));
                kit.WaterRect(from, RiverTop, to, RiverTop, LevelKit.Tile("Forest", "shore_top"));
            }
            kit.SurroundWithWalls(boundary, new Rect(bounds.xMin, bounds.yMin, bounds.width, bounds.height));
            // Walls draw above the road sprite: beside the road they would hide its dirt verge, so make them invisible.
            var invisible = InvisibleSolidTile();
            for (var y = 0; y < bounds.yMax; y++)
            for (var x = 0; x < bounds.xMax; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (kit.Walls.GetTile(cell) == boundary && NearRoad(x, y)) kit.Walls.SetTile(cell, invisible);
            }
            // The cliff is one sprite; its cells are solid except the tunnel, and the log + rubble narrow the passage.
            for (var y = CliffBottom; y <= CliffTop; y++)
            for (var x = bounds.xMin; x < bounds.xMax; x++)
                if (!In(Tunnel, x, y)) kit.Walls.SetTile(new Vector3Int(x, y, 0), invisible);
            kit.Prop("Forest Edge Cliff", "Forest", "switch0607_cliff", new Vector2(-1f, 28.5f), false);
            var rubble = new GameObject("Tunnel Prop And Rubble", typeof(BoxCollider2D));
            rubble.layer = LayerMask.NameToLayer("World");
            rubble.transform.position = new Vector2(14f, 30f);
            rubble.GetComponent<BoxCollider2D>().size = new Vector2(1.3f, 3f);
            kit.Dressing("River Bridge", "Forest", "switch0607_bridge", new Vector2(11.75f, 25.6f), -85);
            // The road runs on off the south edge (drawn by the road sprite, blocked by an invisible collider) and the
            // alley off the north edge (solid cobbles).
            for (var x = 6; x <= 9; x++) kit.Walls.SetTile(new Vector3Int(x, -1, 0), null);
            var southEdge = new GameObject("Road South Edge", typeof(BoxCollider2D));
            southEdge.layer = LayerMask.NameToLayer("World");
            southEdge.transform.position = new Vector2(8f, -0.5f);
            southEdge.GetComponent<BoxCollider2D>().size = new Vector2(4f, 1f);
            kit.Dressing("Stone Road", "Forest", "switch0607_road", new Vector2(0f, -1f), -97); // under the river's water
            var cobbleSolid = LevelKit.Tile("City", "cobblestone", true);
            for (var x = Alley.xMin; x < Alley.xMax; x++) kit.Walls.SetTile(new Vector3Int(x, Alley.yMax, 0), cobbleSolid);
            foreach (var (area, wallName) in Houses)
            {
                var wall = LevelKit.Tile("City", wallName, true);
                for (var y = area.yMin; y < area.yMax; y++)
                for (var x = area.xMin; x < area.xMax; x++)
                {
                    var edge = x == area.xMin || x == area.xMax - 1 || y == area.yMin || y == area.yMax - 1;
                    var cell = new Vector3Int(x, y, 0);
                    kit.Walls.SetTile(cell, edge ? wall : null);
                    kit.Floor.SetTile(cell, planks);
                }
            }
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();

            var spawn = new Vector2(8f, 1.5f);
            kit.Begin("Switch0607_Objectives", "CampaignSwitch0607", new[] { "Đi theo con đường đá tới rìa thành phố" },
                spawn, "switch-06-07-start");
            kit.Ambience("ambience.forest");

            foreach (var (sprite, at) in Signs) kit.Prop("Sign " + sprite, "Forest", sprite, at, false);
            PlaceTrees(kit);
            // Dead end of the west branch: a fallen trunk across the slabs.
            kit.Dressing("Dead End Branch", "Forest", "fallen_branch", new Vector2(2.2f, 11.4f), -80);
            kit.Dressing("Dead End Rock", "Forest", "moss_rock", new Vector2(1.6f, 12.6f), -80);
            foreach (var (sprite, at) in new[]
                     {
                         ("fern", new Vector2(10.6f, 5.4f)), ("mushrooms", new Vector2(5.3f, 8.2f)), ("pebbles", new Vector2(16f, 9.4f)),
                         ("fern", new Vector2(18.3f, 18.5f)), ("woodland_flowers", new Vector2(23.5f, 20f)), ("pebbles", new Vector2(17.2f, 28.3f)),
                     })
                kit.Dressing("Verge " + sprite, "Forest", sprite, at, -80);

            // City edge: lamps, clutter by the houses, and the alley that leads into the shanty town.
            Level07SceneBuilder.Lamp(kit, "Square Lamp W", new Vector2(7.2f, 36.4f));
            Level07SceneBuilder.Lamp(kit, "Square Lamp E", new Vector2(24.6f, 36.4f));
            Level07SceneBuilder.Lamp(kit, "Alley Lamp", new Vector2(13.6f, 41.6f));
            kit.Prop("Square Crates", "City", "crate_stack", new Vector2(24f, 33.2f), true);
            kit.Prop("Square Drum", "City", "oil_drum_00", new Vector2(6.8f, 33f), true, new Vector2(0.6f, 0.4f), new Vector2(0f, 0.2f));
            kit.Prop("Square Dumpster", "City", "dumpster", new Vector2(9.5f, 37.3f), true, new Vector2(2.2f, 0.8f), new Vector2(0f, 0.4f));

            var gate = new GameObject("City Gate - alley entrance");
            gate.transform.position = new Vector2(16f, 41.6f);
            kit.QuestAction(gate, "switch-06-07-city-gate", "city_edge_reached", "Đi vào khu ổ chuột", radius: 1.4f);
            kit.AutoAdvance("city_edge_reached", 0.6f, "Rook lẩn vào khu ổ chuột của thành phố cảng…");

            var layout = LevelKit.Layout("ĐƯỜNG VÀO PHỐ · MAP 2 → MAP 3", new Rect(0f, 0f, 32f, 44f), new[]
            {
                new LevelMapRegion("Forest road", new Rect(0, 0, 32, 31), new Color(0.33f, 0.52f, 0.35f), "RỪNG"),
                new LevelMapRegion("City edge", new Rect(1, 32, 30, 11), new Color(0.55f, 0.52f, 0.48f), "RÌA PHỐ"),
            }, new[]
            {
                new LevelMapMarker("City gate marker", new Vector2(16f, 41f), new Color(1f, 0.48f, 0.27f), "PHỐ", 10f),
            });
            kit.Finish(layout, "stone road through the forest with a T-junction, four turns and arrow signs, ending at the city square.");
        }

        private static bool NearRoad(int x, int y)
        {
            for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
                if (IsRoad(x + dx, y + dy)) return true;
            return false;
        }

        /// <summary>Grid-shaped collider with no sprite (Tile.ColliderType.Grid uses the cell outline).</summary>
        private static Tile InvisibleSolidTile()
        {
            const string path = LevelKit.Root + "/Tiles/Forest/invisible_solid.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        /// <summary>Square/alley cobbles: grass fringe along the bottom edge, plain cobbles where the road comes in.</summary>
        private static Tile AutoTile(int x, int y)
        {
            bool O(int dx, int dy) => Open(x + dx, y + dy);
            if (!O(0, -1)) return LevelKit.Tile("City", "path_cobble_edge_bottom");
            if (!O(-1, -1)) return LevelKit.Tile("City", "path_cobble_inner_bl");
            if (!O(1, -1)) return LevelKit.Tile("City", "path_cobble_inner_br");
            return LevelKit.Tile("City", "cobblestone");
        }

        /// <summary>Dense staggered rows of trees so both sides of the road read as a solid wall of forest. A tree's
        /// canopy rises ~2.7 tiles above its feet, so trees south of the road keep further back; signs stay clear.</summary>
        private static void PlaceTrees(LevelKit kit)
        {
            const float stepX = 1.5f, stepY = 1.15f;
            var row = 0;
            for (var fy = -1f; fy <= RiverBottom - 0.7f; fy += stepY, row++) // no trees on the river bank or the cliff
            for (var fx = -1.5f + (row % 2) * stepX * 0.5f; fx <= 33f; fx += stepX)
            {
                var h = Hash(Mathf.RoundToInt(fx * 10), Mathf.RoundToInt(fy * 10));
                var at = new Vector2(fx + (h % 7 - 3) * 0.05f, fy + (h / 7 % 5 - 2) * 0.04f);
                if (TooCloseToOpen(at)) continue;
                var clear = true;
                foreach (var (_, sign) in Signs) if ((sign - at).sqrMagnitude < 1.6f * 1.6f) { clear = false; break; }
                if (clear) kit.Prop("Road Tree", "Forest", "broadleaf_tree", at, false);
            }
        }

        /// <summary>Trunk must sit beside the road (≥0.55 tile from it) and not just below it, where the canopy would cover it.</summary>
        private static bool TooCloseToOpen(Vector2 at)
        {
            int x0 = Mathf.FloorToInt(at.x), y0 = Mathf.FloorToInt(at.y);
            for (var cy = y0 - 1; cy <= y0 + 2; cy++)
            for (var cx = x0 - 1; cx <= x0 + 1; cx++)
            {
                if (!Open(cx, cy)) continue;
                var dx = Mathf.Max(cx - at.x, at.x - (cx + 1), 0f);
                if (dx < 0.55f && cy + 1 > at.y - 0.45f && cy < at.y + 1.6f) return true;
            }
            return false;
        }

        private static int Hash(int x, int y) => ((x * 7349) ^ (y * 9151)) >> 2 & 1023;
    }
}
