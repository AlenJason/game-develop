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
    /// Level 6 — Ranger station (Map 2 finale), room-and-corridor layout ringed by forest. Walk the west trail to the
    /// generator shed and cut the fence breaker inside, slip through the dead fence gap into the compound, take the gate
    /// key inside the log office, open the station gate and hide in the cargo truck bound for the port city.
    /// </summary>
    public static class Level06SceneBuilder
    {
        public static readonly Layout Map = new Layout(new Cells(0, 0, 55, 39), new[]
        {
            new Room("R0", "Forest road", "ĐƯỜNG RỪNG", new Cells(2, 2, 50, 7)),
            new Room("R1", "West trail", "LỐI MÒN TÂY", new Cells(3, 11, 9, 21)),
            new Room("R2", "Generator clearing", "NHÀ MÁY ĐIỆN", new Cells(2, 25, 15, 37)),
            new Room("R3", "Station compound", "SÂN TRẠM", new Cells(22, 13, 42, 26)),
            new Room("R4", "Truck yard", "BÃI XE", new Cells(22, 28, 42, 37)),
            new Room("R5", "Timber yard", "BÃI GỖ", new Cells(46, 20, 53, 34)),
        }, new[]
        {
            new Corridor("C1", "R0", "R1", new Cells(5, 8, 7, 10)),
            new Corridor("C2", "R1", "R2", new Cells(5, 22, 7, 24)),
            new Corridor("C3", "R0", "R3", new Cells(31, 8, 33, 12)),
            new Corridor("C4", "R3", "R4", new Cells(31, 27, 33, 27)),
            new Corridor("C5", "R0", "R5", new Cells(47, 8, 49, 19)),
        });

        public static readonly Cells Office = new Cells(62, 2, 71, 8);
        public static readonly Vector2Int OfficeDoor = new Vector2Int(32, 18);
        public static readonly Cells Shed = new Cells(62, 13, 68, 17);
        public static readonly Vector2Int ShedDoor = new Vector2Int(8, 30);
        private const int FenceW = 21, FenceE = 43, FenceS = 12, FenceMid = 27, FenceN = 38;

        private static bool IsFence(Vector2Int c) =>
            (c.x == FenceW || c.x == FenceE) && c.y >= FenceS && c.y <= FenceN ||
            (c.y == FenceS || c.y == FenceMid || c.y == FenceN) && c.x >= FenceW && c.x <= FenceE && !(c.x >= 31 && c.x <= 33 && c.y != FenceN);
        private static bool IsPath(Vector2Int c) =>
            (c.y == 4 || c.y == 5) && c.x >= 3 && c.x <= 50 || c.x == 6 && c.y >= 6 && c.y <= 29 || c.x == 32 && c.y >= 6 && c.y <= 17 ||
            c.x == 48 && c.y >= 6 && c.y <= 30 || (c.x == 31 || c.x == 33) && c.y >= 27 && c.y <= 37;

        [MenuItem("Breakout Isle/Scenes/Build Level 06 Ranger Station")]
        public static void Build()
        {
            var kit = new LevelKit("forest-06", "Level06_RangerStation");
            kit.BeginScene(0.38f, new Color(0.60f, 0.70f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var boundary = LevelKit.Tile("Forest", "grass_dark", true);
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var planks = LevelKit.Tile("Forest", "plank_floor");
            var planksWorn = LevelKit.Tile("Forest", "plank_floor_worn");
            var logWall = LevelKit.Tile("Forest", "log_wall", true);
            var fence = LevelKit.TileFromSprite("Forest", "wire_fence_tile", LevelKit.PropPath("Forest", "wire_fence_tile"), true);

            var walk = Carve(kit, Map);
            kit.Room(Office.Left, Office.Bottom, Office.Right, Office.Top, (x, y) => (x + y) % 4 == 0 ? planksWorn : planks);
            kit.Room(Shed.Left, Shed.Bottom, Shed.Right, Shed.Top, (x, y) => planksWorn);

            var area = new RectInt(0, 0, 56, 40);
            PaintGround(kit, area, c =>
            {
                if (c.x < 0 || c.y < 0 || c.x > 55 || c.y > 39) return 0;
                var id = Map.AreaAt(c);
                if (IsFence(c)) return Gravel;
                if (id == null) return DarkGrass;
                if (IsPath(c)) return Path;
                switch (id)
                {
                    case "R3": case "R4": case "C4": return LevelKit.Patch(c.x, c.y, 62, 3f) > 0.74f ? Leaf : Gravel;
                    case "R5": return LevelKit.Patch(c.x, c.y, 63, 3f) > 0.6f ? Mud : Gravel;
                    case "R1": return LevelKit.Patch(c.x, c.y, 64, 3f) < 0.4f ? DarkGrass : Leaf;
                    default: return Patchy(c, Grass, 61);
                }
            });
            PaintCanopy(kit, area, c => c.x >= 0 && c.y >= 0 && c.x <= 55 && c.y <= 39 && !walk.Contains(c) && !IsFence(c));
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 72, 40));
            kit.HideWalls(boundary, grassDark);
            for (var y = 0; y <= 39; y++)
            for (var x = 0; x <= 55; x++)
                if (IsFence(new Vector2Int(x, y))) kit.Walls.SetTile(new Vector3Int(x, y, 0), fence);
            kit.Walls.RefreshAllTiles();

            kit.Begin("Level06_Objectives", "CampaignLevel06", new[]
            {
                "Ngắt cầu dao hàng rào điện trong nhà máy",
                "Lấy chìa khóa cổng trong văn phòng trạm",
                "Mở cổng trạm kiểm lâm",
                "Trốn vào thùng xe tải chở hàng"
            }, new Vector2(4f, 4f), "forest-06-start");
            kit.Ambience("ambience.forest");
            kit.CameraBounds(new Rect(0f, 0f, 56f, 40f));

            // Electric fence section across the south gap (31..33, row 12).
            var fenceSection = new GameObject("Electric Fence Section");
            fenceSection.transform.position = new Vector2(32.5f, FenceS + 0.5f);
            var fenceOn = kit.Prop("Electric Fence (on)", "Forest", "electric_fence_on", new Vector2(32.5f, FenceS - 0.1f), false);
            var fenceOff = kit.Prop("Electric Fence (gap)", "Forest", "electric_fence_gap", new Vector2(32.5f, FenceS - 0.1f), false);
            fenceOn.transform.SetParent(fenceSection.transform, true);
            fenceOff.transform.SetParent(fenceSection.transform, true);
            fenceSection.layer = LayerMask.NameToLayer("Vision");
            var blocker = fenceSection.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(3f, 1f);
            blocker.offset = Vector2.zero;
            var sparks = new SpriteRenderer[3];
            for (var i = 0; i < sparks.Length; i++)
            {
                var spark = kit.Prop("Spark " + i, "Forest", "spark", new Vector2(31.6f + 0.9f * i, FenceS + 1.2f + 0.5f * (i % 2)), false);
                spark.transform.SetParent(fenceSection.transform, true);
                sparks[i] = spark.GetComponent<SpriteRenderer>();
                sparks[i].sortingOrder = 50;
            }
            var electric = fenceSection.AddComponent<ElectricFence>();
            LevelKit.Set(electric, "blocker", blocker);
            LevelKit.SetArray(electric, "sparks", sparks);
            LevelKit.SetArray(electric, "poweredOnly", new[] { fenceOn });
            LevelKit.SetArray(electric, "unpoweredOnly", new[] { fenceOff });
            kit.Prop("Ranger Sign", "Forest", "ranger_sign", new Vector2(29.6f, 9.4f), false);
            kit.Prop("Station Flag", "Forest", "flag_pole", new Vector2(35.4f, 9.4f), false);

            // Generator shed (R2): the fence breaker is inside, next to the generator.
            Building(kit, "Generator Shed", "generator_shed", ShedDoor, 4f, 3f, 2.2f);
            kit.PointLight("Shed lamp", new Vector2(8.5f, 29.4f), 4f, 0.8f, new Color(1f, 0.82f, 0.5f));
            kit.Prop("Shed Log Pile", "Forest", "log_pile", new Vector2(12.6f, 30.6f), false);
            kit.Prop("Shed Barrels", "Forest", "water_barrels", new Vector2(3.4f, 30.2f), false);
            Interior(kit, Shed, planksWorn, logWall, 65, ShedDoor, "forest-06-shed", "Vào nhà máy phát điện", "Ra ngoài");
            kit.Prop("Big Generator", "Forest", "big_generator", new Vector2(63.8f, 15.6f), true, new Vector2(3.2f, 0.8f), new Vector2(0f, 0.5f));
            kit.PowerSwitch("Fence Breaker", "Forest", "fence_breaker_00", "fence_breaker_03", new Vector2(67.4f, 16.2f), "fence-breaker",
                "electric_fence_disabled", "Ngắt cầu dao hàng rào điện", electric);
            kit.PointLight("Generator lamp", new Vector2(65.5f, 15f), 4.5f, 1f, new Color(1f, 0.82f, 0.5f));

            // Log office (R3) with the gate key inside.
            Building(kit, "Ranger Office", "ranger_office", OfficeDoor, 6f, 4.2f, 2.5f);
            kit.PointLight("Office porch lamp", new Vector2(32.5f, 17.4f), 3.6f, 0.9f, new Color(1f, 0.86f, 0.6f));
            Interior(kit, Office, planks, logWall, 66, OfficeDoor, "forest-06-office", "Vào văn phòng trạm", "Ra sân trạm");
            kit.Prop("Station Desk", "Forest", "ranger_desk", new Vector2(64f, 6.6f), true, new Vector2(2.2f, 0.6f), new Vector2(0f, 0.4f));
            kit.QuestPickup("Station Gate Key", "brass_key", new Vector2(64.6f, 5.6f), "station-gate-key", "station_gate_key", "station_gate_key_found", "Lấy chìa khóa cổng trạm");
            var cabinet = kit.Prop("Office Locker", "Forest", "ranger_cabinet_closed", new Vector2(70.6f, 6.4f), true);
            kit.Hiding(cabinet, "station-locker", new Vector2(70.6f, 5.5f), "Trốn vào tủ đồ");
            kit.Prop("Office Shelf", "Forest", "supply_shelf", new Vector2(67.6f, 7.4f), true, new Vector2(2.4f, 0.5f), new Vector2(0f, 0.3f));
            kit.Prop("Office Weapon Rack", "Forest", "weapon_rack", new Vector2(62.6f, 2.6f), true, new Vector2(1.4f, 0.5f), new Vector2(0f, 0.3f));
            kit.Prop("Office Stove", "Forest", "wood_stove", new Vector2(70.8f, 2.6f), true, new Vector2(1f, 0.5f), new Vector2(0f, 0.3f));
            kit.PointLight("Office lamp", new Vector2(66f, 5f), 5.5f, 1f, new Color(1f, 0.86f, 0.6f));

            // Station gate (north fence) to the truck yard, and the truck.
            kit.Gate("Station Gate", "Forest", "ranger_gate_", new Vector2(32.5f, FenceMid - 0.1f), "station-gate", "station_gate_opened",
                "Mở cổng trạm bằng chìa khóa", false, new Vector2(3f, 1f), new Vector2(0f, 0.6f));
            var truck = kit.Prop("Cargo Truck", "Forest", "truck", new Vector2(32f, 33f), true, new Vector2(3.6f, 1f), new Vector2(0f, 0.6f));
            kit.QuestAction(truck, "cargo-truck", "truck_escape_started", "Trốn vào thùng xe tải", "hide-enter", 2.2f);
            kit.AutoAdvance("truck_escape_started", 2f, "Xe tải nổ máy, chở Rook về thành phố cảng…");
            kit.PointLight("Yard flood light", new Vector2(38f, 34f), 5f, 0.8f, new Color(1f, 0.9f, 0.7f));
            kit.Prop("Yard Water Barrels", "Forest", "water_barrels", new Vector2(41.4f, 36.6f), false);
            kit.Prop("Yard Supply Crates", "Forest", "supply_crates", new Vector2(23.6f, 36.4f), false);
            kit.Prop("Yard Log Pile", "Forest", "log_pile", new Vector2(41f, 29.4f), false);

            // Timber yard (R5) with the rangers' bunkhouse.
            Building(kit, "Ranger Bunkhouse", "woodcutter_cabin", new Vector2Int(50, 30), 4f, 3.4f, 2.4f, enterable: false);
            foreach (var p in new[] { new Vector2(49f, 22f), new Vector2(52f, 23.6f), new Vector2(51.6f, 27f) })
                kit.LowProp("Timber Stack", "Forest", "log_pile", p, new Vector2(1.6f, 0.5f), new Vector2(0f, 0.25f));
            kit.Prop("Timber Lantern", "Forest", "lantern_post", new Vector2(47.6f, 28.4f), false);
            kit.PointLight("Timber lamp", new Vector2(48f, 28.8f), 3.6f, 0.8f, new Color(1f, 0.82f, 0.5f));

            // Tripwires on the approach paths, lone trees, bushes and shade.
            kit.Tripwire("wire-west", new Vector2(6f, 16f), true);
            kit.Tripwire("wire-road", new Vector2(20f, 3.6f), false);
            kit.Tripwire("wire-timber", new Vector2(48f, 12f), true);
            kit.Tripwire("wire-shed", new Vector2(13f, 33f), false);
            foreach (var t in new[] { new Vector2(13f, 6.6f), new Vector2(26f, 3f), new Vector2(42f, 6.6f), new Vector2(8.6f, 13f), new Vector2(3.6f, 35.6f), new Vector2(14.4f, 26.4f), new Vector2(52.6f, 32.6f) })
            {
                var pick = LevelKit.Hash01(Mathf.RoundToInt(t.x * 10f), Mathf.RoundToInt(t.y * 10f), 9);
                kit.Prop("Forest Tree", "Forest", pick < 0.5f ? "pine_tree" : "broadleaf_tree", t, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            }
            Level04SceneBuilder.Bush(kit, "station-bush-trail", new Vector2(8.4f, 18.6f));
            Level04SceneBuilder.Bush(kit, "station-bush-road", new Vector2(27f, 7.4f));
            Level04SceneBuilder.Bush(kit, "station-bush-yard", new Vector2(41.4f, 14.6f));
            Level04SceneBuilder.Bush(kit, "station-bush-truck", new Vector2(24f, 31f));
            Level04SceneBuilder.Bush(kit, "station-bush-shed", new Vector2(14f, 35.6f));
            Level04SceneBuilder.Bush(kit, "station-bush-timber", new Vector2(52.4f, 20.6f));
            var dressing = new[] { "fern", "mushrooms", "woodland_flowers", "pebbles", "fallen_branch", "stump" };
            var rnd = new System.Random(6);
            for (var i = 0; i < 150; i++)
            {
                var p = new Vector2(1 + (float)rnd.NextDouble() * 54, 1 + (float)rnd.NextDouble() * 38);
                var c = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                var id = Map.AreaAt(c);
                if (!walk.Contains(c) || id == "R3" || id == "R4" || IsPath(c)) continue;
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }
            kit.DarkZone(new Vector2(6f, 16f), new Vector2(7f, 11f), "West trail shade");
            kit.DarkZone(new Vector2(23.4f, 20f), new Vector2(2.8f, 13f), "Compound west shadow");
            kit.DarkZone(new Vector2(3.6f, 34f), new Vector2(3f, 6f), "Shed shadow");
            kit.DarkZone(new Vector2(48f, 14f), new Vector2(3f, 9f), "Timber track shade");

            kit.Guard("Forest Patrol", new Vector2(28f, 4f), new[] { new Vector2(12f, 4f), new Vector2(45f, 4f) }, flashlight: true);
            kit.Guard("Shed Guard", new Vector2(11.6f, 27f), new[] { new Vector2(11.6f, 26.4f), new Vector2(11.6f, 36.4f) }, flashlight: true);
            kit.Guard("Compound Patrol", new Vector2(37f, 14f), new[] { new Vector2(37f, 14f), new Vector2(41.6f, 14f), new Vector2(41.6f, 25.6f), new Vector2(37f, 25.6f) });
            kit.Guard("Truck Yard Guard", new Vector2(38f, 30f), new[] { new Vector2(38f, 29.6f), new Vector2(41.4f, 29.6f), new Vector2(41.4f, 36.4f) });
            kit.Guard("Timber Patrol", new Vector2(47f, 26f), new[] { new Vector2(47f, 20.6f), new Vector2(47f, 33.6f) }, flashlight: true);
            kit.Dog("Station Dog", new Vector2(39.4f, 17f), new[] { new Vector2(39.4f, 15f), new Vector2(39.4f, 25f) });
            kit.SupportPickup("Station Meat", "meat", new Vector2(18f, 5.6f), "station-meat");
            kit.SupportPickup("Station Firecracker", "firecracker", new Vector2(51f, 21f), "station-firecracker");
            kit.SupportPickup("Station Energy", "energy_drink", new Vector2(4f, 20f), "station-energy");
            kit.SupportPickup("Station Bottle", "glass_bottle", new Vector2(9f, 3.4f), "station-bottle");

            kit.Checkpoint("after-fence", new Vector2(3.4f, 33.6f), "electric_fence_disabled");
            kit.Checkpoint("after-key", new Vector2(23f, 21f), "station_gate_key_found");

            var tints = new Dictionary<string, Color>
            {
                ["R3"] = new Color(0.6f, 0.6f, 0.52f), ["R4"] = new Color(0.56f, 0.56f, 0.6f), ["R5"] = new Color(0.6f, 0.5f, 0.36f),
                ["R2"] = new Color(0.45f, 0.55f, 0.4f),
            };
            var layout = Map.MapLayout("TRẠM KIỂM LÂM · MÀN 06/10", tints, new[]
            {
                new LevelMapMarker("Breaker marker", new Vector2(8.5f, 31f), new Color(1f, 0.85f, 0.3f), "ĐIỆN", 8f),
                new LevelMapMarker("Office marker", new Vector2(32.5f, 20f), new Color(1f, 0.85f, 0.3f), "VĂN PHÒNG", 8f),
                new LevelMapMarker("Truck marker", new Vector2(32f, 33f), new Color(1f, 0.48f, 0.27f), "XE", 10f)
            });
            kit.Finish(layout, "room-and-corridor ranger station: breaker inside the generator shed, gate key inside the log office, electric fence gap, station gate, cargo-truck escape, tripwires, dog and five patrols.");
        }
    }
}
