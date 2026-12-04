using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using static BreakoutIsle.Editor.Map2Terrain;
using Cells = BreakoutIsle.Editor.Level07Layout.Cells;
using Corridor = BreakoutIsle.Editor.Level07Layout.Corridor;
using Room = BreakoutIsle.Editor.Level07Layout.Room;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 4 — Forest edge (night), room-and-corridor layout ringed by solid forest. Collect the three torn map
    /// fragments (pine stand, east meadow, woodcutter's clearing), which reveals the burial site in the west clearing;
    /// take the shovel from inside the command tent, dig up the chest for the rope-bridge key and cross the river.
    /// </summary>
    public static class Level04SceneBuilder
    {
        public static readonly Layout Map = new Layout(new Cells(0, 0, 55, 39), new[]
        {
            new Room("R0", "Forest edge", "BÌA RỪNG", new Cells(2, 2, 13, 9)),
            new Room("R1", "West clearing", "TRẢNG CỎ", new Cells(2, 14, 14, 25)),
            new Room("R2", "Pine stand", "RỪNG THÔNG", new Cells(19, 11, 31, 22)),
            new Room("R3", "Police camp", "TRẠI", new Cells(36, 13, 51, 25)),
            new Room("R4", "East meadow", "ĐỒNG CỎ", new Cells(40, 2, 53, 8)),
            new Room("R5", "River bank", "BỜ SÔNG", new Cells(12, 28, 47, 31)),
            new Room("R6", "Far bank", "BỜ BẮC", new Cells(16, 35, 28, 38)),
            new Room("R7", "Woodcutter's clearing", "LÁN TIỀU PHU", new Cells(2, 29, 9, 37)),
        }, new[]
        {
            new Corridor("C1", "R0", "R1", new Cells(5, 10, 7, 13)),
            new Corridor("C2", "R0", "R4", new Cells(14, 3, 39, 6)),
            new Corridor("C3", "C2", "R2", new Cells(24, 7, 26, 10)),
            new Corridor("C4", "R1", "R2", new Cells(15, 17, 18, 19)),
            new Corridor("C5", "R2", "R3", new Cells(32, 16, 35, 18)),
            new Corridor("C6", "R4", "R3", new Cells(45, 9, 47, 12)),
            new Corridor("C7", "R2", "R5", new Cells(24, 23, 26, 27)),
            new Corridor("C8", "R3", "R5", new Cells(39, 26, 41, 27)),
            new Corridor("C9", "R1", "R7", new Cells(4, 26, 6, 28)),
            new Corridor("C10", "R7", "R5", new Cells(10, 29, 11, 30)),
            new Corridor("Bridge", "R5", "R6", new Cells(21, 32, 23, 34)),
        });

        /// <summary>Command tent interior (off the map, east).</summary>
        public static readonly Cells Tent = new Cells(62, 2, 70, 7);
        public static readonly Vector2Int TentDoor = new Vector2Int(43, 21);

        private static bool IsPath(Vector2Int c) =>
            (c.y == 4 || c.y == 5) && c.x >= 3 && c.x <= 41 || c.x == 25 && c.y >= 6 && c.y <= 27 || c.y == 29 && c.x >= 11 && c.x <= 46 ||
            c.x == 22 && c.y >= 28 || c.x == 46 && c.y >= 6 && c.y <= 14 || c.y == 17 && c.x >= 15 && c.x <= 43 || c.x == 40 && c.y >= 18 && c.y <= 29;

        [MenuItem("Breakout Isle/Scenes/Build Level 04 Forest Edge")]
        public static void Build()
        {
            var kit = new LevelKit("forest-04", "Level04_ForestEdge");
            kit.BeginScene(0.36f, new Color(0.55f, 0.68f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var water = LevelKit.Tile("Forest", "water_deep", true);
            var bridgeL = LevelKit.Tile("Forest", "bridge_planks_l");
            var bridgeM = LevelKit.Tile("Forest", "bridge_planks_m");
            var bridgeR = LevelKit.Tile("Forest", "bridge_planks_r");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var tentFloor = LevelKit.Tile("Forest", "tent_floor");
            var canvasWall = LevelKit.Tile("Forest", "canvas_wall", true);

            var walk = Carve(kit, Map);
            kit.WaterRect(10, 32, 20, 34, water);
            kit.WaterRect(24, 32, 54, 34, water);
            foreach (var c in Map.Corridors[10].Parts[0].All())
                kit.Floor.SetTile(new Vector3Int(c.x, c.y, 0), c.x == 21 ? bridgeL : c.x == 23 ? bridgeR : bridgeM);
            kit.Room(Tent.Left, Tent.Bottom, Tent.Right, Tent.Top, (x, y) => tentFloor);

            var area = new RectInt(0, 0, 56, 40);
            bool IsWater(Vector2Int c) => c.y >= 32 && c.y <= 34 && c.x >= 10 && (c.x < 21 || c.x > 23);
            PaintGround(kit, area, c =>
            {
                if (c.x < 0 || c.y < 0 || c.x > 55 || c.y > 39 || IsWater(c)) return 0;
                if (c.y >= 32 && c.y <= 34 && c.x >= 21 && c.x <= 23) return 0;   // bridge planks on the floor tilemap
                var id = Map.AreaAt(c);
                if (id == null) return DarkGrass;                          // under the canopy
                if (IsPath(c)) return Path;
                switch (id)
                {
                    case "R2": case "C7": return LevelKit.Patch(c.x, c.y, 42, 3.5f) < 0.4f ? DarkGrass : Leaf;
                    case "R3": case "C8": return LevelKit.Patch(c.x, c.y, 43, 3f) > 0.62f ? Mud : Grass;
                    case "R5": return c.y == 31 ? Mud : Patchy(c, Grass, 44);
                    case "R7": case "C10": return LevelKit.Patch(c.x, c.y, 45, 3f) < 0.35f ? DarkGrass : Leaf;
                    default: return Patchy(c, Grass, 41);
                }
            });
            PaintCanopy(kit, area, c => c.x >= 0 && c.y >= 0 && c.x <= 55 && c.y <= 39 && !walk.Contains(c) && !IsWater(c));
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 72, 40));
            kit.HideWalls(boundary, grassDark);

            kit.Begin("Level04_Objectives", "CampaignLevel04", new[]
            {
                "Nhặt mảnh bản đồ A",
                "Nhặt mảnh bản đồ B",
                "Nhặt mảnh bản đồ C",
                "Ghép bản đồ tìm vị trí hòm chôn",
                "Lấy xẻng trong lều chỉ huy",
                "Đào hòm bị chôn",
                "Mở hòm lấy chìa khóa cầu treo",
                "Mở cổng cầu treo"
            }, new Vector2(4.5f, 4.5f), "forest-04-start");
            kit.Ambience("ambience.forest");
            kit.CameraBounds(new Rect(0f, 0f, 56f, 40f));

            // R2 pine stand: trees inside the room give cover; other rooms get a few lone trees.
            foreach (var t in new[] { new Vector2(21f, 13f), new Vector2(29.5f, 12.6f), new Vector2(22.5f, 19f), new Vector2(29f, 20.5f), new Vector2(27f, 15.5f),
                         new Vector2(20.4f, 16.4f), new Vector2(9.6f, 8f), new Vector2(12.2f, 15f), new Vector2(8.8f, 23.2f), new Vector2(52.4f, 7.6f),
                         new Vector2(44f, 30.6f), new Vector2(17.5f, 30.6f) })
                Tree(kit, t);
            Dress(kit, walk, 210, 4);

            Bush(kit, "bush-edge", new Vector2(11.5f, 6.6f));
            Bush(kit, "bush-clearing", new Vector2(8.2f, 15.2f));
            Bush(kit, "bush-pine-s", new Vector2(27.6f, 12.8f));
            Bush(kit, "bush-pine-w", new Vector2(20.4f, 21.2f));
            Bush(kit, "bush-camp", new Vector2(37f, 24.2f));
            Bush(kit, "bush-meadow", new Vector2(48.6f, 7.4f));
            Bush(kit, "bush-river", new Vector2(35f, 30.8f));
            Bush(kit, "bush-woodcutter", new Vector2(3f, 36.2f));
            kit.DarkZone(new Vector2(25f, 16.5f), new Vector2(11f, 10f), "Pine stand shade");
            kit.DarkZone(new Vector2(5.5f, 33f), new Vector2(7f, 8f), "Woodcutter's clearing shade");
            kit.DarkZone(new Vector2(3.8f, 20f), new Vector2(3.6f, 11f), "Clearing west shade");
            kit.DarkZone(new Vector2(46f, 10.5f), new Vector2(3f, 4f), "Camp track shade");
            kit.DarkZone(new Vector2(46.5f, 7.3f), new Vector2(13.6f, 2.2f), "Meadow hedge shade");
            kit.DarkZone(new Vector2(33.6f, 17f), new Vector2(4f, 3f), "Camp trail shade");

            // Map fragments.
            kit.QuestPickup("Map Fragment B", "map_fragment", new Vector2(25f, 15.4f), "map-fragment-b", "map_fragment_b", "map_piece_b_found", "Nhặt mảnh bản đồ B");
            kit.QuestPickup("Map Fragment C", "map_fragment", new Vector2(51.8f, 5.2f), "map-fragment-c", "map_fragment_c", "map_piece_c_found", "Nhặt mảnh bản đồ C");
            kit.QuestPickup("Map Fragment A", "map_fragment", new Vector2(8.6f, 30.6f), "map-fragment-a", "map_fragment_a", "map_piece_a_found", "Nhặt mảnh bản đồ A");
            kit.AutoComplete("burial_site_revealed", "Đã ghép bản đồ! Hòm được chôn ở trảng cỏ phía tây.");

            // Woodcutter's cabin (decor) with its log pile.
            Building(kit, "Woodcutter Cabin", "woodcutter_cabin", new Vector2Int(7, 33), 4f, 3.4f, 2.4f, enterable: false);
            kit.Prop("Woodcutter Log Pile", "Forest", "log_pile", new Vector2(3.6f, 32.2f), false);
            kit.Prop("Woodcutter Stump", "Forest", "stump", new Vector2(8.6f, 31.2f), false);

            // Police camp: the command tent (enterable), sleeping tents, fire, crates.
            Building(kit, "Command Tent", "command_tent", TentDoor, 5f, 3.6f, 2f);
            kit.Prop("Sleeping Tent W", "Forest", "tent", new Vector2(38f, 20.6f), true, new Vector2(2.4f, 0.8f), new Vector2(0f, 0.4f));
            kit.Prop("Sleeping Tent E", "Forest", "tent", new Vector2(49.2f, 21.4f), true, new Vector2(2.4f, 0.8f), new Vector2(0f, 0.4f));
            kit.Prop("Campfire", "Forest", "campfire", new Vector2(44f, 16.2f), false);
            kit.PointLight("Campfire glow", new Vector2(44f, 16.6f), 3.6f, 1.1f, new Color(1f, 0.6f, 0.3f));
            kit.Prop("Camp Supply Crates", "Forest", "supply_crates", new Vector2(50f, 15f), false);
            kit.Prop("Camp Log Pile", "Forest", "log_pile", new Vector2(37.6f, 14.6f), false);
            kit.Prop("Camp Lantern Post", "Forest", "lantern_post", new Vector2(45.6f, 20.6f), false);
            kit.PointLight("Tent lantern", new Vector2(45.6f, 21.4f), 4f, 0.9f, new Color(1f, 0.78f, 0.45f));

            // Command tent interior: the shovel leans by the map table.
            Interior(kit, Tent, tentFloor, canvasWall, 66, TentDoor, "forest-04-tent", "Vào lều chỉ huy", "Ra khỏi lều");
            kit.Prop("Tent Map Table", "Forest", "map_table", new Vector2(65.5f, 5.4f), true, new Vector2(2.6f, 0.6f), new Vector2(0f, 0.4f));
            kit.Prop("Tent Cot", "Forest", "camp_cot", new Vector2(62.8f, 4.6f), true, new Vector2(1.2f, 2.4f), new Vector2(0f, 1.2f));
            kit.Prop("Tent Weapon Rack", "Forest", "weapon_rack", new Vector2(69.6f, 6.4f), true, new Vector2(1.4f, 0.5f), new Vector2(0f, 0.3f));
            kit.Prop("Tent Crates", "Forest", "supply_crates", new Vector2(69.4f, 2.6f), false);
            kit.Prop("Tent Lantern", "Forest", "lantern_post", new Vector2(63.4f, 7.2f), false);
            kit.PointLight("Tent lamp", new Vector2(66f, 5f), 5f, 1f, new Color(1f, 0.82f, 0.55f));
            var shovel = kit.QuestPickup("Shovel", "shovel", new Vector2(68.2f, 4.2f), "camp-shovel", "shovel", "shovel_found", "Lấy xẻng").gameObject;

            // Burial site in the west clearing: marked after the map is assembled, the chest appears after digging.
            var dig = kit.Prop("Burial Site", "Forest", "dig_marked", new Vector2(4.4f, 19.5f), false);
            kit.QuestAction(dig, "burial-dig", "buried_chest_dug", "Đào hòm lên", "interact", 0.8f);
            var chest = kit.Chest("Buried Chest", new Vector2(4.4f, 19.5f), "buried-chest", "bridge_key_found", "Mở hòm lấy chìa khóa cầu");
            LevelKit.ReskinChest(chest, "Forest", "forest_chest_");
            kit.Reveal("burial_site_revealed", new[] { shovel }, null, "shovel_found");
            kit.Reveal("burial_site_revealed", new[] { dig }, null, "buried_chest_dug");
            kit.Reveal("buried_chest_dug", new[] { chest.gameObject });

            // Rope bridge gate and the far bank.
            kit.Gate("Rope Bridge Gate", "Forest", "rope_bridge_gate_", new Vector2(22.5f, 31f), "rope-bridge-gate", "bridge_exit_opened",
                "Mở khóa cổng cầu treo", false, new Vector2(3f, 0.9f), new Vector2(0f, 0.45f));
            kit.ExitTrigger(new Vector2(22.5f, 37.6f), new Vector2(8f, 1.2f));
            kit.PointLight("Bridge lantern", new Vector2(25.4f, 30.6f), 3.5f, 0.8f, new Color(1f, 0.8f, 0.5f));
            kit.Prop("Bridge Lantern Post", "Forest", "lantern_post", new Vector2(25.4f, 30.2f), false);
            kit.Prop("Far Bank Sign", "Forest", "path_sign_up", new Vector2(19.6f, 35.4f), false);
            foreach (var lily in new[] { new Vector2(12f, 33f), new Vector2(15f, 33.6f), new Vector2(30f, 33.4f), new Vector2(39f, 32.6f), new Vector2(47.5f, 33.2f) })
                kit.Prop("Lily Pads", "Forest", "lily_pads", lily, false);

            // Hazards and threats.
            var traps = new[]
            {
                new Vector2(19f, 4.6f), new Vector2(33f, 5.2f), new Vector2(22.6f, 14f), new Vector2(28f, 18.4f), new Vector2(11f, 21f),
                new Vector2(45.4f, 5.6f), new Vector2(30f, 30.4f), new Vector2(15.4f, 29.4f), new Vector2(39f, 17.6f), new Vector2(9.5f, 12f)
            };
            for (var i = 0; i < traps.Length; i++) kit.BearTrap("forest-trap-" + i, traps[i]);
            kit.Guard("Clearing Patrol", new Vector2(12f, 15f), new[] { new Vector2(12f, 14.6f), new Vector2(12f, 24.6f) }, flashlight: true);
            kit.Guard("Pine Patrol", new Vector2(20f, 12f), new[] { new Vector2(20f, 12f), new Vector2(30.6f, 12f), new Vector2(30.6f, 21.6f), new Vector2(20f, 21.6f) }, flashlight: true);
            kit.Guard("Camp Patrol", new Vector2(37f, 14f), new[] { new Vector2(37f, 14f), new Vector2(50.6f, 14f), new Vector2(50.6f, 19f), new Vector2(37f, 19f) }, flashlight: true);
            kit.Guard("Meadow Patrol", new Vector2(44f, 3.6f), new[] { new Vector2(44f, 3.6f), new Vector2(52.6f, 3.6f) }, flashlight: true);
            kit.Guard("River Patrol", new Vector2(30f, 29.5f), new[] { new Vector2(13f, 29.5f), new Vector2(46.4f, 29.5f) }, flashlight: true);
            kit.SupportPickup("Forest Stone", "stone", new Vector2(6f, 6f), "forest-stone-1");
            kit.SupportPickup("Forest Stone 2", "stone", new Vector2(24.2f, 8.4f), "forest-stone-2");
            kit.SupportPickup("Forest Bottle", "glass_bottle", new Vector2(36f, 3.6f), "forest-bottle");
            kit.SupportPickup("Forest Stone 3", "stone", new Vector2(4f, 35f), "forest-stone-3");

            kit.Checkpoint("after-map", new Vector2(46f, 10.6f), "burial_site_revealed");
            kit.Checkpoint("after-chest", new Vector2(3.6f, 24f), "bridge_key_found");

            var tints = new Dictionary<string, Color>
            {
                ["R2"] = new Color(0.28f, 0.44f, 0.32f), ["R3"] = new Color(0.72f, 0.62f, 0.36f), ["R5"] = new Color(0.36f, 0.5f, 0.42f),
                ["R6"] = new Color(0.45f, 0.6f, 0.4f), ["R7"] = new Color(0.5f, 0.46f, 0.34f),
            };
            var layout = Map.MapLayout("BÌA RỪNG · MÀN 04/10", tints, new[]
            {
                new LevelMapMarker("Bridge marker", new Vector2(22.5f, 33f), new Color(1f, 0.48f, 0.27f), "CẦU", 10f),
                new LevelMapMarker("Tent marker", new Vector2(43.5f, 23f), new Color(1f, 0.85f, 0.3f), "LỀU", 8f)
            });
            kit.Finish(layout, "room-and-corridor forest edge: three map fragments, burial reveal, shovel inside the command tent, dig and chest, bear traps, five flashlight patrols, rope bridge exit.");
        }

        internal static void Dress(LevelKit kit, HashSet<Vector2Int> walk, int count, int seed)
        {
            var dressing = new[] { "fern", "mushrooms", "woodland_flowers", "pebbles", "fallen_branch", "stump", "moss_rock" };
            var rnd = new System.Random(seed);
            for (var i = 0; i < count; i++)
            {
                var p = new Vector2(1 + (float)rnd.NextDouble() * 54, 1 + (float)rnd.NextDouble() * 38);
                var c = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                if (!walk.Contains(c) || IsPath(c)) continue;
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }
        }

        private static void Tree(LevelKit kit, Vector2 at)
        {
            var pick = LevelKit.Hash01(Mathf.RoundToInt(at.x * 10f), Mathf.RoundToInt(at.y * 10f), 7);
            var sprite = pick < 0.6f ? "pine_tree" : pick < 0.92f ? "broadleaf_tree" : "dead_tree";
            kit.Prop("Forest Tree", "Forest", sprite, at, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
        }

        internal static void Bush(LevelKit kit, string id, Vector2 at)
        {
            var bush = kit.Prop("Thick Bush " + id, "Forest", "hiding_bush", at, true, new Vector2(1f, 0.6f), new Vector2(0f, 0.3f));
            kit.Hiding(bush, id, at + new Vector2(0f, -0.9f), "Chui vào bụi cây");
        }
    }
}
