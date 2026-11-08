using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 6 — Ranger station (Map 2 finale). Cut the breaker to kill the electric fence, slip into the compound,
    /// take the gate key from the station office, open the yard gate and hide in the cargo truck bound for the port
    /// city. Bell tripwires on the approach paths and coordinated dog + guard patrols.
    /// </summary>
    public static class Level06SceneBuilder
    {
        [MenuItem("Breakout Isle/Scenes/Build Level 06 Ranger Station")]
        public static void Build()
        {
            var kit = new LevelKit("forest-06", "Level06_RangerStation");
            kit.BeginScene(0.38f, new Color(0.60f, 0.70f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var grass = LevelKit.Tile("Forest", "grass_worn");
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var leaf = LevelKit.Tile("Forest", "leaf_earth");
            var path = LevelKit.Tile("Forest", "earth_path");
            var gravel = LevelKit.Tile("Forest", "moss_paving");
            var floor = LevelKit.Tile("Prison", "floor_clean");
            var floorWorn = LevelKit.Tile("Prison", "floor_scuffed");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);
            var wall = LevelKit.Tile("Prison", "wall_scuffed", true);
            var fence = LevelKit.TileFromSprite("Yard", "fence_tile", LevelKit.PropPath("Yard", "fence_tile"), true);

            // Forest all around; a fenced compound (x 22..38, y 12..22) with the station office inside, and the
            // truck yard north of it (x 22..38, y 24..30) reachable only through the station gate.
            kit.Room(2, 2, 46, 30, (x, y) =>
            {
                if (y == 6 && x <= 40 || x == 29 && y <= 11) return path;
                var h = ((x * 7349) ^ (y * 9151)) >> 2 & 31;
                return h < 1 ? grassDark : h < 3 ? leaf : grass;
            });
            kit.PaintFloor(22, 12, 38, 22, (x, y) => (x + y) % 6 == 0 ? leaf : gravel);
            kit.PaintFloor(22, 24, 38, 30, (x, y) => gravel);
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 48, 32));
            for (var y = 11; y <= 30; y++) { kit.Walls.SetTile(new Vector3Int(21, y, 0), fence); kit.Walls.SetTile(new Vector3Int(39, y, 0), fence); }
            for (var x = 21; x <= 39; x++)
            {
                if (x < 28 || x > 30) kit.Walls.SetTile(new Vector3Int(x, 11, 0), fence);   // south fence, electric gap 28..30
                if (x < 29 || x > 31) kit.Walls.SetTile(new Vector3Int(x, 23, 0), fence);   // north fence, station gate 29..31
            }
            // Station office building inside the compound (door on the south wall at x=29).
            for (var x = 25; x <= 33; x++) { if (x != 29) kit.Walls.SetTile(new Vector3Int(x, 15, 0), wall); kit.Walls.SetTile(new Vector3Int(x, 21, 0), wall); }
            for (var y = 15; y <= 21; y++) { kit.Walls.SetTile(new Vector3Int(25, y, 0), wall); kit.Walls.SetTile(new Vector3Int(33, y, 0), wall); }
            for (var y = 16; y <= 20; y++) for (var x = 26; x <= 32; x++) kit.Floor.SetTile(new Vector3Int(x, y, 0), (x + y) % 4 == 0 ? floorWorn : floor);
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

            // Generator shed with the fence breaker (west).
            kit.Prop("Generator Shed Wall", "Prison", "locker_closed", new Vector2(5.5f, 24.4f), true);
            var fenceSection = new GameObject("Electric Fence Section");
            fenceSection.transform.position = new Vector2(29.5f, 11.5f);
            var fenceOn = kit.Prop("Electric Fence (on)", "Forest", "electric_fence_on", new Vector2(29.5f, 10.9f), false);
            var fenceOff = kit.Prop("Electric Fence (gap)", "Forest", "electric_fence_gap", new Vector2(29.5f, 10.9f), false);
            fenceOn.transform.SetParent(fenceSection.transform, true);
            fenceOff.transform.SetParent(fenceSection.transform, true);
            fenceSection.layer = LayerMask.NameToLayer("Vision");
            var blocker = fenceSection.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(3f, 1f);
            blocker.offset = Vector2.zero;
            var sparks = new SpriteRenderer[3];
            for (var i = 0; i < sparks.Length; i++)
            {
                var spark = kit.Prop("Spark " + i, "Forest", "spark", new Vector2(28.6f + 0.9f * i, 12.2f + 0.5f * (i % 2)), false);
                spark.transform.SetParent(fenceSection.transform, true);
                sparks[i] = spark.GetComponent<SpriteRenderer>();
                sparks[i].sortingOrder = 50;
            }
            var electric = fenceSection.AddComponent<ElectricFence>();
            LevelKit.Set(electric, "blocker", blocker);
            LevelKit.SetArray(electric, "sparks", sparks);
            LevelKit.SetArray(electric, "poweredOnly", new[] { fenceOn });
            LevelKit.SetArray(electric, "unpoweredOnly", new[] { fenceOff });
            kit.PowerSwitch("Fence Breaker", "Prison", "breaker_00", "breaker_03", new Vector2(7f, 24.2f), "fence-breaker",
                "electric_fence_disabled", "Ngắt cầu dao hàng rào điện", electric);
            kit.PointLight("Shed lamp", new Vector2(6f, 23f), 4f, 0.8f, new Color(1f, 0.82f, 0.5f));

            // Station office: the gate key on the desk.
            kit.Prop("Station Desk", "Prison", "desk", new Vector2(29f, 19f), true, new Vector2(2.2f, 0.6f), new Vector2(0f, 0.4f));
            kit.QuestPickup("Station Gate Key", "brass_key", new Vector2(30.2f, 18.2f), "station-gate-key", "station_gate_key", "station_gate_key_found", "Lấy chìa khóa cổng trạm");
            var officeLocker = kit.Prop("Office Locker", "Prison", "locker_closed", new Vector2(26.6f, 16.2f), true);
            kit.Hiding(officeLocker, "station-locker", new Vector2(27.6f, 16.6f), "Trốn vào tủ đồ");
            kit.PointLight("Office lamp", new Vector2(29f, 18.5f), 4.5f, 0.85f, new Color(1f, 0.86f, 0.6f));
            kit.Prop("Ranger Sign", "Forest", "ranger_sign", new Vector2(26f, 9.4f), false);

            // Station gate (north fence) to the truck yard, and the truck.
            kit.Gate("Station Gate", "Prison", "gate_", new Vector2(30.5f, 22.9f), "station-gate", "station_gate_opened",
                "Mở cổng trạm bằng chìa khóa", false, new Vector2(3f, 1f), new Vector2(0f, 0.6f));
            var truck = kit.Prop("Cargo Truck", "Forest", "truck", new Vector2(30f, 26.6f), true, new Vector2(3.6f, 1f), new Vector2(0f, 0.6f));
            kit.QuestAction(truck, "cargo-truck", "truck_escape_started", "Trốn vào thùng xe tải", "hide-enter", 2.2f);
            kit.AutoAdvance("truck_escape_started", 2f, "Xe tải nổ máy, chở Rook về thành phố cảng…");
            kit.PointLight("Yard flood light", new Vector2(34f, 28f), 5f, 0.8f, new Color(1f, 0.9f, 0.7f));

            // Tripwires on the approach paths, forest cover, and coordinated patrols.
            kit.Tripwire("wire-west", new Vector2(12f, 9f), true);
            kit.Tripwire("wire-south", new Vector2(24f, 6f), false);
            kit.Tripwire("wire-east", new Vector2(35f, 7.5f), true);
            foreach (var t in new[] { new Vector2(5f, 13f), new Vector2(14f, 18f), new Vector2(17f, 25f), new Vector2(13f, 4f), new Vector2(19f, 9f), new Vector2(36f, 4f), new Vector2(43f, 7f), new Vector2(5f, 28f), new Vector2(43f, 18f), new Vector2(43f, 26f) })
                kit.Prop("Forest Tree", "Forest", "broadleaf_tree", t, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            Bush(kit, "station-bush-w", new Vector2(15f, 14f));
            Bush(kit, "station-bush-s", new Vector2(25f, 8.6f));
            Bush(kit, "station-bush-yard", new Vector2(36.5f, 14f));
            Bush(kit, "station-bush-truck", new Vector2(24f, 27f));
            kit.DarkZone(new Vector2(16f, 20f), new Vector2(8f, 8f), "Forest shadow");
            kit.DarkZone(new Vector2(23.5f, 17.5f), new Vector2(2.6f, 10f), "Compound west shadow");

            kit.Guard("Shed Guard", new Vector2(8f, 21f), new[] { new Vector2(4f, 20.5f), new Vector2(12f, 20.5f) }, flashlight: true);
            kit.Guard("Forest Patrol", new Vector2(26f, 4f), new[] { new Vector2(22f, 4f), new Vector2(38f, 4f) }, flashlight: true);
            kit.Guard("Compound Patrol", new Vector2(37f, 13.5f), new[] { new Vector2(37f, 13.5f), new Vector2(37f, 22f), new Vector2(34.5f, 22f), new Vector2(34.5f, 13.5f) });
            kit.Guard("Office Guard", new Vector2(31.5f, 17f), new[] { new Vector2(31.5f, 16.5f), new Vector2(31.5f, 20f) }, visionRange: 4.5f);
            kit.Guard("Truck Yard Guard", new Vector2(36f, 25f), new[] { new Vector2(36f, 25f), new Vector2(36f, 29.5f), new Vector2(33f, 29.5f) });
            kit.Dog("Station Dog", new Vector2(30f, 13f), new[] { new Vector2(23f, 13f), new Vector2(33f, 13f) });
            kit.SupportPickup("Station Meat", "meat", new Vector2(18f, 4f), "station-meat");
            kit.SupportPickup("Station Firecracker", "firecracker", new Vector2(18f, 28f), "station-firecracker");
            kit.SupportPickup("Station Energy", "energy_drink", new Vector2(3.5f, 16f), "station-energy");
            kit.SupportPickup("Station Bottle", "glass_bottle", new Vector2(9f, 6f), "station-bottle");

            kit.Checkpoint("after-fence", new Vector2(12f, 22f), "electric_fence_disabled");
            kit.Checkpoint("after-key", new Vector2(23.5f, 20f), "station_gate_key_found");

            var layout = LevelKit.Layout("TRẠM KIỂM LÂM · MÀN 06/10", new Rect(1f, 1f, 47f, 31f), new[]
            {
                new LevelMapRegion("Forest", new Rect(2, 2, 45, 9), new Color(0.33f, 0.52f, 0.35f), "RỪNG"),
                new LevelMapRegion("Compound", new Rect(22, 12, 17, 11), new Color(0.6f, 0.6f, 0.52f), "TRẠM"),
                new LevelMapRegion("Office", new Rect(26, 16, 7, 5), new Color(0.78f, 0.62f, 0.38f), "VĂN PHÒNG"),
                new LevelMapRegion("Truck yard", new Rect(22, 24, 17, 7), new Color(0.56f, 0.56f, 0.6f), "BÃI XE")
            }, new[]
            {
                new LevelMapMarker("Breaker marker", new Vector2(7f, 24f), new Color(1f, 0.85f, 0.3f), "ĐIỆN", 8f),
                new LevelMapMarker("Truck marker", new Vector2(30f, 26.6f), new Color(1f, 0.48f, 0.27f), "XE", 10f)
            });
            kit.Finish(layout, "breaker kills the electric fence, office gate key, station gate, cargo-truck escape, tripwires, dog and guard patrols.");
        }

        private static void Bush(LevelKit kit, string id, Vector2 at)
        {
            var bush = kit.Prop("Thick Bush " + id, "Forest", "hiding_bush", at, true, new Vector2(1f, 0.6f), new Vector2(0f, 0.3f));
            kit.Hiding(bush, id, at + new Vector2(0f, -0.9f), "Chui vào bụi cây");
        }
    }
}
