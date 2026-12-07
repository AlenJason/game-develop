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
    /// Level 5 — Swamp, room-and-corridor layout ringed by mangrove forest. Lower the water at the dam valve to drain the
    /// swamp bed, climb into the watchtower across the stream for the chest key, open the sunken chest for the skiff key
    /// and row away from the pier. Police dogs track scent (wade the stream or throw meat), mud slows you down.
    /// </summary>
    public static class Level05SceneBuilder
    {
        public static readonly Layout Map = new Layout(new Cells(0, 0, 55, 39), new[]
        {
            new Room("R0", "Swamp shore", "BỜ ĐẦM", new Cells(2, 2, 12, 9)),
            new Room("R1", "West fen", "BÃI LẦY TÂY", new Cells(2, 13, 10, 25)),
            new Room("R2", "Dam", "ĐẬP NƯỚC", new Cells(2, 29, 19, 37)),
            new Room("R3", "Swamp bed", "LÒNG ĐẦM", new Cells(15, 10, 34, 25)),
            new Room("R4", "Stream", "LẠCH NƯỚC", new Cells(38, 2, 41, 37)),
            new Room("R5", "Watchtower bank", "CHÒI CANH", new Cells(45, 23, 53, 37)),
            new Room("R6", "Mooring", "BẾN XUỒNG", new Cells(45, 12, 53, 19), new Cells(48, 8, 49, 11)),
        }, new[]
        {
            new Corridor("C1", "R0", "R1", new Cells(4, 10, 6, 12)),
            new Corridor("C2", "R1", "R2", new Cells(4, 26, 6, 28)),
            new Corridor("C3", "R1", "R3", new Cells(11, 21, 14, 23)),
            new Corridor("C4", "R2", "R3", new Cells(16, 26, 18, 28)),
            new Corridor("C5", "R0", "R4", new Cells(13, 3, 37, 5)),
            new Corridor("C6", "R3", "R4", new Cells(35, 16, 37, 18)),
            new Corridor("C7", "R2", "R4", new Cells(20, 33, 37, 34)),
            new Corridor("C8", "R4", "R5", new Cells(42, 29, 44, 31)),
            new Corridor("C9", "R4", "R6", new Cells(42, 14, 44, 16)),
        });

        /// <summary>Inside the watchtower cabin (off the map, east).</summary>
        public static readonly Cells Tower = new Cells(62, 2, 67, 6);
        public static readonly Vector2Int TowerDoor = new Vector2Int(49, 29);

        public static bool InBed(Vector2Int c) => Mathf.Pow((c.x - 24.5f) / 10.2f, 2f) + Mathf.Pow((c.y - 17.5f) / 7.8f, 2f) < 1f;
        private static bool IsPier(Vector2Int c) => c.x >= 48 && c.x <= 49 && c.y >= 8 && c.y <= 11;
        private static bool IsLake(Vector2Int c) => c.x >= 45 && c.x <= 54 && c.y >= 2 && c.y <= 11 && !IsPier(c);
        /// <summary>Reservoir behind the dam wall (row 34) across the north of R2.</summary>
        private static bool IsReservoir(Vector2Int c) => c.x >= 2 && c.x <= 19 && c.y >= 35 && c.y <= 38;
        /// <summary>Spillway: shallow water from the dam's sluice (cells 16–17) down C4 into the swamp bed.</summary>
        private static bool IsSpillway(Vector2Int c) => (c.x == 16 || c.x == 17) && c.y >= 23 && c.y <= 34;
        private static bool IsPath(Vector2Int c) =>
            c.y == 4 && c.x >= 3 && c.x <= 38 || c.x == 5 && c.y >= 5 && c.y <= 30 || c.y == 33 && c.x >= 18 && c.x <= 38 || c.x == 17 && c.y >= 25 && c.y <= 32 ||
            c.x == 46 && c.y >= 15 && c.y <= 30 || c.y == 15 && c.x >= 41 && c.x <= 49;

        [MenuItem("Breakout Isle/Scenes/Build Level 05 Swamp")]
        public static void Build()
        {
            var kit = new LevelKit("forest-05", "Level05_Swamp");
            kit.BeginScene(0.34f, new Color(0.56f, 0.70f, 0.78f), new Color(0.03f, 0.05f, 0.05f));

            var deep = LevelKit.Tile("Forest", "water_deep", true);
            var bridgeL = LevelKit.Tile("Forest", "bridge_planks_l");
            var bridgeR = LevelKit.Tile("Forest", "bridge_planks_r");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var planks = LevelKit.Tile("Forest", "plank_floor");
            var logWall = LevelKit.Tile("Forest", "log_wall", true);

            var walk = Carve(kit, Map);
            for (var y = 2; y <= 11; y++)
            for (var x = 45; x <= 54; x++)
                if (IsLake(new Vector2Int(x, y))) kit.WaterRect(x, y, x, y, deep);
            for (var y = 35; y <= 38; y++) kit.WaterRect(2, y, 19, y, deep);
            for (var y = 8; y <= 11; y++) { kit.Floor.SetTile(new Vector3Int(48, y, 0), bridgeL); kit.Floor.SetTile(new Vector3Int(49, y, 0), bridgeR); }
            kit.Room(Tower.Left, Tower.Bottom, Tower.Right, Tower.Top, (x, y) => planks);

            var area = new RectInt(0, 0, 56, 40);
            PaintGround(kit, area, c =>
            {
                if (c.x < 0 || c.y < 0 || c.x > 55 || c.y > 39 || IsLake(c) || IsPier(c) || IsReservoir(c)) return 0;
                if (IsSpillway(c)) return Shallow;
                var id = Map.AreaAt(c);
                if (id == null) return DarkGrass;
                if (id == "R4") return Shallow;
                if (id == "R3") return InBed(c) ? Mud : LevelKit.Patch(c.x, c.y, 51, 3f) > 0.55f ? Mud : DarkGrass;
                if (IsPath(c)) return id == "R2" || id == "C7" ? Moss : Path;
                switch (id)
                {
                    case "R2": return c.y >= 33 ? Moss : Patchy(c, Grass, 52);
                    case "R1": case "C3": return LevelKit.Patch(c.x, c.y, 53, 3f) > 0.6f ? Mud : DarkGrass;
                    case "R6": return LevelKit.Patch(c.x, c.y, 54, 3f) > 0.66f ? Mud : Grass;
                    default: return LevelKit.Patch(c.x, c.y, 55, 3f) > 0.72f ? Mud : Patchy(c, Grass, 56);
                }
            });
            PaintCanopy(kit, area, c => c.x >= 0 && c.y >= 0 && c.x <= 55 && c.y <= 39 && !walk.Contains(c) && !IsLake(c) && !IsReservoir(c));
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 72, 40));
            kit.HideWalls(boundary, grassDark);

            // Deep water over the bed until the dam is lowered.
            var highWater = kit.ExtraTilemap("Swamp High Water", "World", -94, true);
            foreach (var c in Map.Room("R3").Area.All())
                if (InBed(c)) highWater.SetTile(new Vector3Int(c.x, c.y, 0), deep);
            highWater.RefreshAllTiles();

            kit.Begin("Level05_Objectives", "CampaignLevel05", new[]
            {
                "Gạt cần cửa đập để hạ mực nước",
                "Lên chòi canh tìm chìa khóa hòm",
                "Mở hòm dưới lòng đầm lấy chìa khóa xuồng",
                "Lên xuồng thoát khỏi đầm lầy"
            }, new Vector2(4f, 4f), "forest-05-start");
            kit.Ambience("ambience.forest");
            kit.CameraBounds(new Rect(0f, 0f, 56f, 40f));

            // Dam (R2): the wall holds the reservoir back; its sluice spills into the spillway down to the bed. The valve
            // beside the sluice lowers the gate and drains the swamp bed.
            kit.Prop("Dam Wall", "Forest", "dam_wall", new Vector2(11f, 34f), true, new Vector2(18f, 1f), new Vector2(0f, 0.5f));
            kit.Surface("Spillway", new Vector2(17f, 29f), new Vector2(2f, 12f), true, 0.8f);
            var waterLevel = new GameObject("Swamp Water Level").AddComponent<WaterLevelController>();
            var sunkenChest = kit.Chest("Sunken Chest", new Vector2(24.5f, 17.5f), "sunken-chest", "skiff_key_found", "Mở hòm lấy chìa khóa xuồng");
            LevelKit.ReskinChest(sunkenChest, "Forest", "forest_chest_");
            var bedMud = kit.Surface("Drained bed mud", new Vector2(24.5f, 17.5f), new Vector2(20f, 15f), false, 0.6f).gameObject;
            var floating = new List<GameObject> { highWater.gameObject };
            foreach (var lily in new[] { new Vector2(18f, 14f), new Vector2(30f, 13f), new Vector2(19.5f, 22f), new Vector2(29.5f, 21.5f), new Vector2(23f, 12.4f), new Vector2(26.5f, 23.4f) })
                floating.Add(kit.Prop("Swamp Lily Pads", "Forest", "lily_pads", lily, false));
            LevelKit.SetArray(waterLevel, "highWater", floating.ToArray());
            LevelKit.SetArray(waterLevel, "lowWater", new[] { sunkenChest.gameObject, bedMud });
            kit.PowerSwitch("Dam Valve", "Forest", "dam_valve_00", "dam_valve_03", new Vector2(15.3f, 33.2f), "dam-valve", "dam_gate_lowered",
                "Gạt cần cửa đập", waterLevel);
            kit.PointLight("Dam lamp", new Vector2(13f, 33f), 4f, 0.7f, new Color(1f, 0.82f, 0.5f));

            // Watchtower on the east bank: climb in through the ladder door; the chest key is on the lookout's table.
            Building(kit, "Swamp Watchtower", "swamp_watchtower", TowerDoor, 3f, 1.2f, 1f);
            kit.PointLight("Watchtower lamp", new Vector2(49.5f, 32.5f), 5f, 0.8f, new Color(1f, 0.85f, 0.6f));
            kit.Prop("Tower Supply Crates", "Forest", "supply_crates", new Vector2(46.4f, 35.6f), false);
            kit.Prop("Tower Barrels", "Forest", "water_barrels", new Vector2(52.6f, 35.8f), false);
            Interior(kit, Tower, planks, logWall, 64, TowerDoor, "forest-05-tower", "Leo lên chòi canh", "Leo xuống");
            kit.Prop("Lookout Table", "Forest", "map_table", new Vector2(65f, 5f), true, new Vector2(2.6f, 0.6f), new Vector2(0f, 0.4f));
            kit.Prop("Lookout Cot", "Forest", "camp_cot", new Vector2(62.6f, 4f), true, new Vector2(1.2f, 2.4f), new Vector2(0f, 1.2f));
            kit.Prop("Lookout Stove", "Forest", "wood_stove", new Vector2(67.2f, 5.6f), true, new Vector2(1f, 0.5f), new Vector2(0f, 0.3f));
            kit.PointLight("Lookout lamp", new Vector2(64.5f, 4.5f), 4.5f, 1f, new Color(1f, 0.82f, 0.55f));
            var key = kit.QuestPickup("Watchtower Chest Key", "brass_key", new Vector2(66.2f, 4.2f), "watchtower-key", "swamp_chest_key",
                "watchtower_chest_key_found", "Lấy chìa khóa hòm");
            kit.Reveal("dam_gate_lowered", new[] { key.gameObject }, null, "watchtower_chest_key_found");

            // Fishing hut and the skiff tied at the end of the pier.
            Building(kit, "Fishing Hut", "fishing_hut", new Vector2Int(51, 16), 4f, 1.6f, 1.6f, enterable: false);
            // The skiff floats beside the pier; its rope is tied to the mooring post at the pier end (the interaction).
            kit.LowProp("Skiff", "Forest", "skiff", new Vector2(51.6f, 9.4f), new Vector2(2.6f, 0.6f), new Vector2(0f, -0.1f));
            var mooring = kit.Prop("Skiff Mooring Post", "Forest", "lantern_post", new Vector2(49.7f, 8.6f), false);
            kit.QuestAction(mooring, "swamp-skiff", "skiff_exit_opened", "Mở khóa xuồng và chèo đi", "interact", 1.2f);
            kit.AutoAdvance("skiff_exit_opened", 1.4f, "Đã lên xuồng! Chèo về phía trạm kiểm lâm…");
            kit.PointLight("Mooring lamp", new Vector2(48.6f, 11f), 3.4f, 0.8f, new Color(1f, 0.82f, 0.5f));

            // Mud, the scent-washing stream, reeds, logs, trees and bushes.
            kit.Surface("Stream", new Vector2(40f, 19.5f), new Vector2(4f, 36f), true, 0.75f);
            kit.Surface("Mud west", new Vector2(6f, 19f), new Vector2(8f, 12f), false, 0.7f);
            var reeds = new[] { new Vector2(16f, 11f), new Vector2(33.5f, 11.4f), new Vector2(16f, 24f), new Vector2(33f, 24.2f), new Vector2(37.5f, 3f),
                new Vector2(37.5f, 36f), new Vector2(42.6f, 9f), new Vector2(44.4f, 27f), new Vector2(3f, 9f) };
            foreach (var r in reeds) kit.Dressing("Reeds", "Forest", "reeds", r);
            Level04SceneBuilder.Bush(kit, "swamp-bush-w", new Vector2(9.2f, 14.6f));
            Level04SceneBuilder.Bush(kit, "swamp-bush-s", new Vector2(11f, 6.6f));
            Level04SceneBuilder.Bush(kit, "swamp-bush-dam", new Vector2(18.6f, 30.6f));
            Level04SceneBuilder.Bush(kit, "swamp-bush-tower", new Vector2(45.6f, 27f));
            Level04SceneBuilder.Bush(kit, "swamp-bush-mooring", new Vector2(45.6f, 18.4f));
            foreach (var t in new[] { new Vector2(8.5f, 3.6f), new Vector2(3f, 21f), new Vector2(52.6f, 25f), new Vector2(15.8f, 21.6f), new Vector2(33.6f, 15.6f) })
                kit.Prop("Swamp Tree", "Forest", "swamp_tree", t, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            kit.Prop("Swamp Dead Tree", "Forest", "dead_tree", new Vector2(3.2f, 30f), false);
            kit.Prop("Swamp Dead Tree", "Forest", "dead_tree", new Vector2(52.6f, 32f), false);
            kit.Prop("Rotting Log W", "Forest", "swamp_log", new Vector2(6f, 7.6f), false);
            kit.Prop("Rotting Log N", "Forest", "swamp_log", new Vector2(28f, 33.6f), false);
            foreach (var lily in new[] { new Vector2(46.5f, 4f), new Vector2(52f, 5f), new Vector2(53.4f, 3f), new Vector2(46.4f, 8.6f) })
                kit.Prop("Lake Lily Pads", "Forest", "lily_pads", lily, false);
            var dressing = new[] { "fern", "mushrooms", "pebbles", "fallen_branch", "moss_rock" };
            var rnd = new System.Random(5);
            for (var i = 0; i < 150; i++)
            {
                var p = new Vector2(1 + (float)rnd.NextDouble() * 54, 1 + (float)rnd.NextDouble() * 38);
                var c = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                var id = Map.AreaAt(c);
                if (!walk.Contains(c) || id == "R4" || InBed(c) || IsPath(c) || IsPier(c) || IsReservoir(c) || IsSpillway(c) || c.y == 34 && id == "R2") continue;
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }
            kit.DarkZone(new Vector2(6f, 19f), new Vector2(8f, 12f), "West fen fog");
            kit.DarkZone(new Vector2(36f, 17f), new Vector2(3f, 3f), "Stream fog");
            kit.DarkZone(new Vector2(4f, 32f), new Vector2(4f, 3f), "Dam shadow");
            kit.DarkZone(new Vector2(17f, 27f), new Vector2(3f, 3f), "Dam path shade");
            kit.DarkZone(new Vector2(45.6f, 25.6f), new Vector2(2f, 4f), "Tower shadow");

            kit.Guard("Dam Guard", new Vector2(4f, 31f), new[] { new Vector2(3.5f, 31f), new Vector2(9f, 31f) }, flashlight: true);
            kit.Guard("Rim Patrol", new Vector2(16f, 10.6f), new[] { new Vector2(16f, 10.6f), new Vector2(33.6f, 10.6f) }, flashlight: true);
            kit.Guard("Tower Guard", new Vector2(50f, 36.4f), new[] { new Vector2(45.6f, 36.4f), new Vector2(53f, 36.4f) }, flashlight: true);
            kit.Guard("Shore Guard", new Vector2(53f, 15f), new[] { new Vector2(53f, 14f), new Vector2(53f, 19f) }, flashlight: true, visionRange: 5.5f);
            kit.Dog("Swamp Dog", new Vector2(28f, 33.5f), new[] { new Vector2(21f, 33.5f), new Vector2(36.6f, 33.5f) });
            kit.Dog("Trail Dog", new Vector2(24f, 4f), new[] { new Vector2(15f, 4f), new Vector2(36f, 4f) });
            kit.SupportPickup("Swamp Meat", "meat", new Vector2(6f, 6f), "swamp-meat-1");
            kit.SupportPickup("Swamp Meat 2", "meat", new Vector2(9f, 32.6f), "swamp-meat-2");
            kit.SupportPickup("Swamp Stone", "stone", new Vector2(8f, 22f), "swamp-stone");
            kit.SupportPickup("Swamp Meat 3", "meat", new Vector2(40.4f, 28f), "swamp-meat-3");

            kit.Checkpoint("after-water", new Vector2(17f, 27f), "dam_gate_lowered");
            kit.Checkpoint("after-chest", new Vector2(36f, 17f), "skiff_key_found");

            var tints = new Dictionary<string, Color>
            {
                ["R2"] = new Color(0.52f, 0.56f, 0.48f), ["R3"] = new Color(0.28f, 0.44f, 0.46f), ["R4"] = new Color(0.3f, 0.5f, 0.62f),
                ["R5"] = new Color(0.66f, 0.56f, 0.36f), ["R6"] = new Color(0.5f, 0.5f, 0.42f),
            };
            var layout = Map.MapLayout("ĐẦM LẦY · MÀN 05/10", tints, new[]
            {
                new LevelMapMarker("Skiff marker", new Vector2(51.6f, 9.4f), new Color(1f, 0.48f, 0.27f), "XUỒNG", 10f),
                new LevelMapMarker("Valve marker", new Vector2(15.3f, 33.2f), new Color(1f, 0.85f, 0.3f), "VAN", 8f)
            });
            kit.Finish(layout, "room-and-corridor swamp: dam valve drains the bed, key inside the stilted watchtower, sunken chest, skiff at the pier, two dogs, four patrols, mud and scent-washing stream.");
        }
    }
}
