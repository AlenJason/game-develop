using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 6 — Ranger station (Map 2 finale). Cut the breaker at the generator shed to kill the electric fence, slip
    /// into the compound, take the gate key from the log office, open the yard gate and hide in the cargo truck bound
    /// for the port city. Woods split the approach into a west trail, the shed clearing and an east timber yard;
    /// bell tripwires on the approach paths and coordinated dog + guard patrols.
    /// </summary>
    public static class Level06SceneBuilder
    {
        private static readonly string[] Woods = { "pine_tree", "pine_tree", "broadleaf_tree", "broadleaf_tree", "dead_tree" };

        // Compound (fenced) x 26..44, y 14..27 with the office inside; truck yard x 26..44, y 29..37 behind the station gate.
        private const int FenceW = 25, FenceE = 45, FenceS = 13, FenceN = 28, YardTop = 37;

        [MenuItem("Breakout Isle/Scenes/Build Level 06 Ranger Station")]
        public static void Build()
        {
            var kit = new LevelKit("forest-06", "Level06_RangerStation");
            kit.BeginScene(0.38f, new Color(0.60f, 0.70f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var grass = LevelKit.Tile("Forest", "grass_worn");
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var leaf = LevelKit.Tile("Forest", "leaf_earth");
            var path = LevelKit.Tile("Forest", "earth_path");
            var gravel = LevelKit.Tile("Forest", "gravel");
            var floor = LevelKit.Tile("Forest", "plank_floor");
            var floorWorn = LevelKit.Tile("Forest", "plank_floor_worn");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);
            var wall = LevelKit.Tile("Forest", "log_wall", true);
            var fence = LevelKit.TileFromSprite("Forest", "wire_fence_tile", LevelKit.PropPath("Forest", "wire_fence_tile"), true);

            kit.Room(2, 2, 54, 37, (x, y) =>
            {
                if (y == 7 && x <= 50 || x == 34 && y <= 12 || x == 10 && y >= 7 && y <= 30 || y == 30 && x <= 10) return path;
                var n = LevelKit.Patch(x, y, 6, 5f);
                if (n < 0.3f) return grassDark;
                if (n > 0.7f) return leaf;
                return LevelKit.Hash01(x, y, 61) < 0.05f ? leaf : grass;
            });
            kit.PaintFloor(FenceW + 1, FenceS + 1, FenceE - 1, FenceN - 1, (x, y) => LevelKit.Patch(x, y, 62, 3f) > 0.72f ? leaf : gravel);
            kit.PaintFloor(FenceW + 1, FenceN + 1, FenceE - 1, YardTop, (x, y) => x == 34 || x == 36 ? path : gravel);

            // Woods that split the approach.
            kit.Thicket(14, 10, 21, 18, grassDark, 601, Woods);    // west wood (trail at x 10, gap north of it)
            kit.Thicket(14, 23, 21, 30, grassDark, 602, Woods);    // north-west wood
            kit.Thicket(48, 13, 53, 22, grassDark, 603, Woods);    // east wood beside the timber yard
            kit.Thicket(3, 13, 6, 22, grassDark, 604, Woods);      // far west strip (shed clearing above)
            kit.Thicket(46, 2, 54, 4, grassDark, 605, Woods);      // south-east corner
            kit.Thicket(2, 34, 8, 37, grassDark, 606, Woods);      // behind the shed
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 57, 40));
            kit.HideWalls(boundary, grassDark);

            for (var y = FenceS; y <= YardTop; y++) { kit.Walls.SetTile(new Vector3Int(FenceW, y, 0), fence); kit.Walls.SetTile(new Vector3Int(FenceE, y, 0), fence); }
            for (var x = FenceW; x <= FenceE; x++)
            {
                if (x < 33 || x > 35) kit.Walls.SetTile(new Vector3Int(x, FenceS, 0), fence);   // south fence, electric gap 33..35
                if (x < 34 || x > 36) kit.Walls.SetTile(new Vector3Int(x, FenceN, 0), fence);   // north fence, station gate 34..36
            }
            // Log office inside the compound (door on the south wall at x=34).
            for (var x = 30; x <= 38; x++) { if (x != 34) kit.Walls.SetTile(new Vector3Int(x, 17, 0), wall); kit.Walls.SetTile(new Vector3Int(x, 24, 0), wall); }
            for (var y = 17; y <= 24; y++) { kit.Walls.SetTile(new Vector3Int(30, y, 0), wall); kit.Walls.SetTile(new Vector3Int(38, y, 0), wall); }
            for (var y = 18; y <= 23; y++) for (var x = 31; x <= 37; x++) kit.Floor.SetTile(new Vector3Int(x, y, 0), (x + y) % 4 == 0 ? floorWorn : floor);
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();

            kit.Begin("Level06_Objectives", "CampaignLevel06", new[]
            {
                "Ngắt cầu dao hàng rào điện",
                "Lấy chìa khóa cổng trong văn phòng trạm",
                "Mở cổng trạm kiểm lâm",
                "Trốn vào thùng xe tải chở hàng"
            }, new Vector2(4f, 4f), "forest-06-start");
            kit.Ambience("ambience.forest");

            // Generator shed with the fence breaker (north-west clearing).
            kit.Prop("Generator Shed", "Forest", "generator_shed", new Vector2(5.4f, 30.6f), true, new Vector2(3.6f, 0.8f), new Vector2(0f, 0.45f));
            kit.Prop("Shed Log Pile", "Forest", "log_pile", new Vector2(9.4f, 32.8f), false);
            kit.Prop("Shed Barrels", "Forest", "water_barrels", new Vector2(2.9f, 29.4f), false);
            var fenceSection = new GameObject("Electric Fence Section");
            fenceSection.transform.position = new Vector2(34.5f, FenceS + 0.5f);
            var fenceOn = kit.Prop("Electric Fence (on)", "Forest", "electric_fence_on", new Vector2(34.5f, FenceS - 0.1f), false);
            var fenceOff = kit.Prop("Electric Fence (gap)", "Forest", "electric_fence_gap", new Vector2(34.5f, FenceS - 0.1f), false);
            fenceOn.transform.SetParent(fenceSection.transform, true);
            fenceOff.transform.SetParent(fenceSection.transform, true);
            fenceSection.layer = LayerMask.NameToLayer("Vision");
            var blocker = fenceSection.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(3f, 1f);
            blocker.offset = Vector2.zero;
            var sparks = new SpriteRenderer[3];
            for (var i = 0; i < sparks.Length; i++)
            {
                var spark = kit.Prop("Spark " + i, "Forest", "spark", new Vector2(33.6f + 0.9f * i, FenceS + 1.2f + 0.5f * (i % 2)), false);
                spark.transform.SetParent(fenceSection.transform, true);
                sparks[i] = spark.GetComponent<SpriteRenderer>();
                sparks[i].sortingOrder = 50;
            }
            var electric = fenceSection.AddComponent<ElectricFence>();
            LevelKit.Set(electric, "blocker", blocker);
            LevelKit.SetArray(electric, "sparks", sparks);
            LevelKit.SetArray(electric, "poweredOnly", new[] { fenceOn });
            LevelKit.SetArray(electric, "unpoweredOnly", new[] { fenceOff });
            kit.PowerSwitch("Fence Breaker", "Forest", "fence_breaker_00", "fence_breaker_03", new Vector2(8f, 29.6f), "fence-breaker",
                "electric_fence_disabled", "Ngắt cầu dao hàng rào điện", electric);
            kit.PointLight("Shed lamp", new Vector2(6.5f, 29f), 4f, 0.8f, new Color(1f, 0.82f, 0.5f));

            // Station office: the gate key on the desk.
            kit.Prop("Station Desk", "Forest", "ranger_desk", new Vector2(34f, 21f), true, new Vector2(2.2f, 0.6f), new Vector2(0f, 0.4f));
            kit.QuestPickup("Station Gate Key", "brass_key", new Vector2(35.2f, 20.2f), "station-gate-key", "station_gate_key", "station_gate_key_found", "Lấy chìa khóa cổng trạm");
            var officeLocker = kit.Prop("Office Locker", "Forest", "ranger_cabinet_closed", new Vector2(31.6f, 18.2f), true);
            kit.Hiding(officeLocker, "station-locker", new Vector2(32.6f, 18.6f), "Trốn vào tủ đồ");
            kit.PointLight("Office lamp", new Vector2(34f, 20.5f), 4.5f, 0.85f, new Color(1f, 0.86f, 0.6f));
            kit.Prop("Ranger Sign", "Forest", "ranger_sign", new Vector2(31f, 11.4f), false);
            kit.Prop("Station Flag", "Forest", "flag_pole", new Vector2(37.6f, 11.4f), false);

            // Station gate (north fence) to the truck yard, and the truck.
            kit.Gate("Station Gate", "Forest", "ranger_gate_", new Vector2(35.5f, FenceN - 0.1f), "station-gate", "station_gate_opened",
                "Mở cổng trạm bằng chìa khóa", false, new Vector2(3f, 1f), new Vector2(0f, 0.6f));
            var truck = kit.Prop("Cargo Truck", "Forest", "truck", new Vector2(35f, 32.6f), true, new Vector2(3.6f, 1f), new Vector2(0f, 0.6f));
            kit.QuestAction(truck, "cargo-truck", "truck_escape_started", "Trốn vào thùng xe tải", "hide-enter", 2.2f);
            kit.AutoAdvance("truck_escape_started", 2f, "Xe tải nổ máy, chở Rook về thành phố cảng…");
            kit.PointLight("Yard flood light", new Vector2(40f, 34f), 5f, 0.8f, new Color(1f, 0.9f, 0.7f));
            kit.Prop("Yard Water Barrels", "Forest", "water_barrels", new Vector2(43.4f, 36.6f), false);
            kit.Prop("Yard Supply Crates", "Forest", "supply_crates", new Vector2(27.4f, 36.4f), false);
            kit.Prop("Yard Log Pile", "Forest", "log_pile", new Vector2(43f, 29.8f), false);

            // East timber yard outside the fence.
            foreach (var p in new[] { new Vector2(48.5f, 26f), new Vector2(51.5f, 26.6f), new Vector2(48.6f, 31f), new Vector2(52f, 33.4f) })
                kit.LowProp("Timber Stack", "Forest", "log_pile", p, new Vector2(1.6f, 0.5f), new Vector2(0f, 0.25f));
            kit.Prop("Timber Crates", "Forest", "supply_crates", new Vector2(51f, 30f), false);
            kit.PointLight("Timber lamp", new Vector2(50f, 28.5f), 3.5f, 0.7f, new Color(1f, 0.82f, 0.5f));
            kit.Prop("Timber Lantern", "Forest", "lantern_post", new Vector2(50f, 28.2f), false);

            // Tripwires on the approach paths, forest cover, and coordinated patrols.
            kit.Tripwire("wire-west", new Vector2(10f, 21f), false);
            kit.Tripwire("wire-south", new Vector2(24f, 7f), false);
            kit.Tripwire("wire-east", new Vector2(42f, 7.5f), true);
            kit.Tripwire("wire-shed", new Vector2(12f, 26f), true);
            kit.Tripwire("wire-timber", new Vector2(47f, 24.5f), true);
            foreach (var t in new[] { new Vector2(7f, 9.5f), new Vector2(23f, 21f), new Vector2(13f, 3.6f), new Vector2(28f, 4f), new Vector2(43f, 9.2f), new Vector2(52f, 9f), new Vector2(22.5f, 34f), new Vector2(48f, 36f) })
                Tree(kit, t);
            for (var x = 3; x <= 53; x += 3) kit.Prop("Edge Tree S", "Forest", x % 2 == 0 ? "pine_tree" : "broadleaf_tree", new Vector2(x, 1.6f), false);
            Bush(kit, "station-bush-w", new Vector2(12.4f, 20.6f));
            Bush(kit, "station-bush-s", new Vector2(30f, 9.6f));
            Bush(kit, "station-bush-yard", new Vector2(43f, 15.6f));
            Bush(kit, "station-bush-truck", new Vector2(28f, 33f));
            Bush(kit, "station-bush-east", new Vector2(47.2f, 11.4f));
            Bush(kit, "station-bush-shed", new Vector2(12.6f, 33.6f));
            var dressing = new[] { "fern", "mushrooms", "woodland_flowers", "pebbles", "fallen_branch", "stump" };
            var rnd = new System.Random(6);
            for (var i = 0; i < 170; i++)
            {
                var p = new Vector2(3 + (float)rnd.NextDouble() * 51, 3 + (float)rnd.NextDouble() * 34);
                var c = new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), 0);
                if (!kit.Walkable.Contains(c) || c.x >= FenceW - 1 && c.x <= FenceE + 1 && c.y >= FenceS - 1) continue;
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }
            kit.DarkZone(new Vector2(11.5f, 22f), new Vector2(3f, 8f), "Forest shadow");
            kit.DarkZone(new Vector2(27.5f, 21f), new Vector2(2.6f, 12f), "Compound west shadow");
            kit.DarkZone(new Vector2(4.5f, 26.5f), new Vector2(4f, 4f), "Shed shadow");
            kit.DarkZone(new Vector2(46.8f, 12f), new Vector2(2.6f, 5f), "East wood shadow");

            kit.Guard("Shed Guard", new Vector2(13f, 32f), new[] { new Vector2(13f, 32f), new Vector2(13f, 36f), new Vector2(17.5f, 36f), new Vector2(17.5f, 32f) }, flashlight: true);
            kit.Guard("Forest Patrol", new Vector2(30f, 5f), new[] { new Vector2(22f, 5f), new Vector2(44f, 5f) }, flashlight: true);
            kit.Guard("Compound Patrol", new Vector2(42f, 15.5f), new[] { new Vector2(42f, 15.5f), new Vector2(42f, 26.5f), new Vector2(39.6f, 26.5f), new Vector2(39.6f, 15.5f) });
            kit.Guard("Truck Yard Guard", new Vector2(41f, 31f), new[] { new Vector2(41f, 31f), new Vector2(41f, 36f), new Vector2(38f, 36f) });
            kit.Guard("Timber Patrol", new Vector2(46.6f, 28f), new[] { new Vector2(46.6f, 23.5f), new Vector2(46.6f, 35.5f) }, flashlight: true);
            kit.Dog("Station Dog", new Vector2(43.4f, 17f), new[] { new Vector2(43.4f, 15f), new Vector2(43.4f, 26f) });
            kit.SupportPickup("Station Meat", "meat", new Vector2(18f, 5f), "station-meat");
            kit.SupportPickup("Station Firecracker", "firecracker", new Vector2(22.5f, 31.5f), "station-firecracker");
            kit.SupportPickup("Station Energy", "energy_drink", new Vector2(3.5f, 24f), "station-energy");
            kit.SupportPickup("Station Bottle", "glass_bottle", new Vector2(9f, 5f), "station-bottle");

            kit.Checkpoint("after-fence", new Vector2(4.5f, 26f), "electric_fence_disabled");
            kit.Checkpoint("after-key", new Vector2(27.5f, 22f), "station_gate_key_found");

            var layout = LevelKit.Layout("TRẠM KIỂM LÂM · MÀN 06/10", new Rect(1f, 1f, 55f, 37f), new[]
            {
                new LevelMapRegion("Forest", new Rect(2, 2, 53, 10), new Color(0.33f, 0.52f, 0.35f), "RỪNG"),
                new LevelMapRegion("Compound", new Rect(26, 14, 19, 14), new Color(0.6f, 0.6f, 0.52f), "TRẠM"),
                new LevelMapRegion("Office", new Rect(31, 18, 7, 6), new Color(0.78f, 0.62f, 0.38f), "VĂN PHÒNG"),
                new LevelMapRegion("Truck yard", new Rect(26, 29, 19, 9), new Color(0.56f, 0.56f, 0.6f), "BÃI XE"),
                new LevelMapRegion("Timber yard", new Rect(46, 24, 9, 13), new Color(0.6f, 0.5f, 0.36f), "BÃI GỖ")
            }, new[]
            {
                new LevelMapMarker("Breaker marker", new Vector2(8f, 29.6f), new Color(1f, 0.85f, 0.3f), "ĐIỆN", 8f),
                new LevelMapMarker("Truck marker", new Vector2(35f, 32.6f), new Color(1f, 0.48f, 0.27f), "XE", 10f)
            });
            kit.Finish(layout, "breaker at the generator shed kills the electric fence, log-office gate key, station gate, cargo-truck escape, five tripwires, timber yard, dog and five patrols.");
        }

        private static void Tree(LevelKit kit, Vector2 at)
        {
            var pick = LevelKit.Hash01(Mathf.RoundToInt(at.x * 10f), Mathf.RoundToInt(at.y * 10f), 9);
            kit.Prop("Forest Tree", "Forest", pick < 0.5f ? "pine_tree" : "broadleaf_tree", at, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
        }

        private static void Bush(LevelKit kit, string id, Vector2 at)
        {
            var bush = kit.Prop("Thick Bush " + id, "Forest", "hiding_bush", at, true, new Vector2(1f, 0.6f), new Vector2(0f, 0.3f));
            kit.Hiding(bush, id, at + new Vector2(0f, -0.9f), "Chui vào bụi cây");
        }
    }
}
