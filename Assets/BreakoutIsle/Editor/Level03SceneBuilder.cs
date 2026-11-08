using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 3 — Prison yard and watchtowers. Get wire cutters from the carpentry workshop, kill both tower
    /// searchlights at their breakers, cut the fence and climb the outer wall into the forest.
    /// </summary>
    public static class Level03SceneBuilder
    {
        [MenuItem("Breakout Isle/Scenes/Build Level 03 Prison Yard")]
        public static void Build()
        {
            var kit = new LevelKit("prison-03", "Level03_PrisonYard");
            kit.BeginScene(0.42f, new Color(0.62f, 0.70f, 0.92f), new Color(0.05f, 0.06f, 0.09f));

            var dirt = LevelKit.Tile("Forest", "earth_path");
            var dirtLeaf = LevelKit.Tile("Forest", "leaf_earth");
            var grass = LevelKit.Tile("Forest", "grass_worn");
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var floor = LevelKit.Tile("Prison", "floor_utility");
            var floorClean = LevelKit.Tile("Prison", "floor_clean");
            var floorScuffed = LevelKit.Tile("Prison", "floor_scuffed");
            var wall = LevelKit.Tile("Prison", "wall_clean", true);
            var fence = LevelKit.TileFromSprite("Yard", "fence_tile", LevelKit.PropPath("Yard", "fence_tile"), true);

            // Walkable areas: workshop (west), yard, generator shed (east), fence gap, and the strip beyond the fence.
            kit.Room(2, 2, 6, 13, (x, y) => (x + y) % 5 == 0 ? floorScuffed : floor);
            kit.Room(7, 6, 7, 7, (x, y) => floorClean);
            kit.Room(8, 2, 42, 13, (x, y) => (x * 7 + y * 3) % 11 == 0 ? dirtLeaf : dirt);
            kit.Room(43, 10, 43, 11, (x, y) => floorClean);
            kit.Room(44, 8, 48, 13, (x, y) => (x + y) % 4 == 0 ? floorScuffed : floorClean);
            kit.Room(29, 14, 31, 14, (x, y) => grass);
            kit.Room(8, 15, 42, 18, (x, y) => (x * 13 + y * 7) % 17 == 0 ? grassDark : grass);
            kit.SurroundWithWalls(wall, new Rect(0, 0, 50, 21));
            for (var x = 8; x <= 42; x++)
                if (x < 29 || x > 31) kit.Walls.SetTile(new Vector3Int(x, 14, 0), fence);
            kit.Walls.RefreshAllTiles();

            kit.Begin("Level03_Objectives", "CampaignLevel03", new[]
            {
                "Lấy kìm cắt ở xưởng mộc",
                "Gạt cần điện tắt đèn pha tháp canh A",
                "Gạt cần điện tắt đèn pha tháp canh B",
                "Cắt hàng rào lưới",
                "Trèo tường ra bìa rừng"
            }, new Vector2(9.2f, 2.6f), "prison-03-start");
            kit.Ambience("ambience.prison");

            // Workshop: wire cutters on the workbench, tower B breaker in the back.
            kit.Prop("Workshop Bench", "Yard", "workbench", new Vector2(4.5f, 10.6f), true, new Vector2(2.2f, 0.6f), new Vector2(0f, 1.6f));
            kit.QuestPickup("Wire Cutters", "wire_cutters", new Vector2(4f, 9.4f), "yard-wire-cutters", "wire_cutters", "wirecutters_found", "Lấy kìm cắt");
            var workshopLocker = kit.Prop("Workshop Locker", "Prison", "locker_closed", new Vector2(2.6f, 4f), true);
            kit.Hiding(workshopLocker, "workshop-locker", new Vector2(3.8f, 4f), "Trốn vào tủ đồ");
            kit.DarkZone(new Vector2(4f, 7f), new Vector2(4f, 5f), "Workshop shadows");

            // Watchtowers + sweeping searchlights.
            var spotA = Spotlight(kit, "Tower A", new Vector2(15f, 12.2f), new[] { new Vector2(16f, 10f), new Vector2(23f, 11f), new Vector2(25f, 4.5f), new Vector2(15f, 5f) }, 2.1f);
            var spotB = Spotlight(kit, "Tower B", new Vector2(36f, 12.2f), new[] { new Vector2(26f, 11f), new Vector2(40f, 3f), new Vector2(41f, 11f), new Vector2(30f, 4f) }, 2.4f);
            kit.PowerSwitch("Tower A Breaker", "Prison", "breaker_00", "breaker_03", new Vector2(46f, 12.6f), "tower-a-breaker",
                "tower_power_a_off", "Gạt cần tắt đèn pha A", spotA);
            kit.PowerSwitch("Tower B Breaker", "Prison", "breaker_00", "breaker_03", new Vector2(2.8f, 12.6f), "tower-b-breaker",
                "tower_power_b_off", "Gạt cần tắt đèn pha B", spotB);
            kit.PointLight("Shed lamp", new Vector2(46f, 11f), 4f, 0.7f, new Color(1f, 0.85f, 0.55f));
            kit.PointLight("Workshop lamp", new Vector2(4f, 10f), 4f, 0.6f, new Color(1f, 0.85f, 0.55f));

            // Yard cover: laundry carts and shadow along buildings.
            var cart = kit.Prop("Yard Laundry Cart", "Prison", "laundry_cart_00", new Vector2(21f, 7.5f), true, new Vector2(1.6f, 0.7f), new Vector2(0f, 0.4f));
            kit.Hiding(cart, "yard-cart", new Vector2(21f, 6.4f));
            var cart2 = kit.Prop("Shed Cart", "Prison", "laundry_cart_00", new Vector2(39.5f, 6.5f), true, new Vector2(1.6f, 0.7f), new Vector2(0f, 0.4f));
            kit.Hiding(cart2, "shed-cart", new Vector2(39.5f, 5.4f));
            kit.DarkZone(new Vector2(25f, 2.7f), new Vector2(34f, 1.4f), "South wall shadow");
            kit.DarkZone(new Vector2(41f, 9f), new Vector2(2f, 8f), "East wall shadow");
            kit.SupportPickup("Yard Stone", "stone", new Vector2(11f, 8f), "yard-stone-1");
            kit.SupportPickup("Yard Bottle", "glass_bottle", new Vector2(33f, 3f), "yard-bottle");
            kit.SupportPickup("Shed Stone", "stone", new Vector2(45f, 9f), "yard-stone-2");

            // Fence section to cut and the outer wall climb.
            kit.Gate("Yard Fence Section", "Yard", "fence_cut_", new Vector2(30.5f, 14.5f), "yard-fence", "fence_cut",
                "Cắt hàng rào bằng kìm", false, new Vector2(3f, 1f), Vector2.zero);
            var crates = kit.Prop("Wall Climb Crates", "Yard", "climb_crates", new Vector2(38f, 17.1f), true, new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            kit.QuestAction(crates, "yard-wall-climb", "wall_climbed", "Trèo tường ra ngoài", "climb", 1.2f);
            kit.AutoAdvance("wall_climbed", 1.3f, "Đã thoát khỏi nhà tù! Tiến vào bìa rừng…");

            // Guards patrol in pairs across the yard, one inside the shed and one along the fence.
            kit.Guard("Yard Pair A1", new Vector2(24f, 6.5f), new[] { new Vector2(17f, 6.5f), new Vector2(29f, 6.5f) });
            kit.Guard("Yard Pair A2", new Vector2(24f, 8f), new[] { new Vector2(17f, 8f), new Vector2(29f, 8f) });
            kit.Guard("Yard Pair B1", new Vector2(33f, 10f), new[] { new Vector2(33f, 10f), new Vector2(33f, 3.5f), new Vector2(38f, 3.5f) });
            kit.Guard("Shed Guard", new Vector2(46f, 8.6f), new[] { new Vector2(44.6f, 8.6f), new Vector2(47.8f, 8.6f) }, visionRange: 5f);
            kit.Guard("Fence Walker", new Vector2(20f, 16.5f), new[] { new Vector2(10f, 16.5f), new Vector2(41f, 16.5f) }, flashlight: true);

            kit.Checkpoint("after-tower-a", new Vector2(41f, 11f), "tower_power_a_off");
            kit.Checkpoint("after-tower-b", new Vector2(7f, 6.5f), "tower_power_b_off");
            kit.Checkpoint("after-fence", new Vector2(28.2f, 13.3f), "fence_cut");

            var layout = LevelKit.Layout("NHÀ TÙ · MÀN 03/10", new Rect(1f, 1f, 49f, 19f), new[]
            {
                new LevelMapRegion("Workshop", new Rect(2, 2, 5, 12), new Color(0.84f, 0.62f, 0.34f), "XƯỞNG"),
                new LevelMapRegion("Yard", new Rect(8, 2, 35, 12), new Color(0.63f, 0.60f, 0.48f), "SÂN TÙ"),
                new LevelMapRegion("Shed", new Rect(44, 8, 5, 6), new Color(0.54f, 0.63f, 0.48f), "MÁY ĐIỆN"),
                new LevelMapRegion("Outer strip", new Rect(8, 15, 35, 4), new Color(0.42f, 0.58f, 0.40f), "NGOÀI RÀO")
            }, new[]
            {
                new LevelMapMarker("Fence marker", new Vector2(30.5f, 14.5f), new Color(1f, 0.85f, 0.3f), "RÀO", 8f),
                new LevelMapMarker("Exit marker", new Vector2(38f, 18f), new Color(1f, 0.48f, 0.27f), "RA", 10f)
            });
            kit.Finish(layout, "workshop wire cutters, two searchlight towers with breakers, guard pairs, fence cut and wall climb.");
        }

        private static SweepingSpotlight Spotlight(LevelKit kit, string name, Vector2 towerFeet, Vector2[] sweep, float speed)
        {
            kit.Prop(name + " Watchtower", "Yard", "watchtower", towerFeet, true, new Vector2(1.8f, 0.6f), new Vector2(0f, 0.3f));
            var root = new GameObject(name + " Searchlight");
            root.transform.position = towerFeet + new Vector2(0f, 2.6f);
            var beam = new GameObject("Beam");
            beam.transform.SetParent(root.transform, false);
            beam.transform.position = sweep[0];
            var sprite = beam.AddComponent<SpriteRenderer>();
            sprite.sprite = LevelKit.SpriteAt(LevelKit.PropPath("Yard", "spotlight_pool"));
            sprite.sortingLayerName = "Ground";
            sprite.sortingOrder = 40;
            var light = kit.PointLight("Beam light", sweep[0], 2.4f, 1.6f, new Color(1f, 0.96f, 0.8f));
            light.transform.SetParent(beam.transform, true);
            var points = new Transform[sweep.Length];
            for (var i = 0; i < sweep.Length; i++)
            {
                points[i] = new GameObject(name + " Sweep " + i).transform;
                points[i].position = sweep[i];
                points[i].SetParent(root.transform, true);
            }
            var line = root.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.08f;
            line.endWidth = 0.5f;
            line.useWorldSpace = true;
            line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            line.startColor = new Color(1f, 0.97f, 0.8f, 0.35f);
            line.endColor = new Color(1f, 0.97f, 0.8f, 0.05f);
            line.sortingLayerName = "Actors";
            line.sortingOrder = 200;
            line.SetPosition(0, root.transform.position);
            line.SetPosition(1, sweep[0]);
            var spot = root.AddComponent<SweepingSpotlight>();
            LevelKit.SetArray(spot, "sweepPoints", points);
            LevelKit.Set(spot, "speed", speed);
            LevelKit.Set(spot, "radius", 1.5f);
            LevelKit.Set(spot, "beam", beam.transform);
            LevelKit.Set(spot, "beamLight", light);
            LevelKit.Set(spot, "beamSprite", sprite);
            LevelKit.Set(spot, "beamLine", line);
            return spot;
        }
    }
}
