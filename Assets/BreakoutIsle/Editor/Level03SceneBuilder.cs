using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 3 — Prison yard and watchtowers. Get wire cutters from the carpentry workshop, kill both tower
    /// searchlights (or time their sweep), cut the fence and climb the outer wall into the forest.
    /// </summary>
    public static class Level03SceneBuilder
    {
        internal const float WatchtowerLampHeight = 2.31f;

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
            var threshold = LevelKit.Tile("Prison", "floor_warning");
            var wall = LevelKit.Tile("Prison", "wall_clean", true);
            var fence = LevelKit.TileFromSprite("Yard", "fence_tile", LevelKit.PropPath("Yard", "fence_tile"), true);

            // Walkable areas: workshop (west), yard, generator shed (east), rear service lane, fence gap, and the strip beyond the fence.
            kit.Room(2, 2, 6, 13, (x, y) => (x + y) % 5 == 0 ? floorScuffed : floor);
            kit.Room(7, 6, 7, 7, (x, y) => threshold);
            kit.Room(8, 2, 42, 13, (x, y) => (x * 7 + y * 3) % 11 == 0 ? dirtLeaf : dirt);
            kit.Room(8, -3, 15, -1, (x, y) => x <= 9 ? threshold : dirt);
            kit.Room(13, 0, 15, 1, (x, y) => x == 13 ? threshold : dirt);
            kit.Room(43, 10, 43, 11, (x, y) => threshold);
            kit.Room(44, 8, 48, 13, (x, y) => (x + y) % 4 == 0 ? floorScuffed : floorClean);
            kit.Room(29, 14, 31, 14, (x, y) => dirtLeaf);
            kit.Room(8, 15, 42, 18, (x, y) => (x * 13 + y * 7) % 17 == 0 ? grassDark : grass);
            // A worn forest trail catches the climb landing immediately beyond the outer wall.
            kit.Room(35, 20, 41, 22, (x, y) => x >= 37 && x <= 39 ? dirt : ((x + y) % 4 == 0 ? dirtLeaf : grass));
            kit.SurroundWithWalls(wall, new Rect(0, -5, 50, 29));
            for (var x = 8; x <= 42; x++)
                if (x < 29 || x > 31) kit.Walls.SetTile(new Vector3Int(x, 14, 0), fence);
            PrisonMapEdges.Apply(kit.Walls, kit.Floor.HasTile, wall);
            BuildRearServiceEntry(kit.Walls, kit.Floor, fence);
            kit.Walls.RefreshAllTiles();

            kit.Begin("Level03_Objectives", "CampaignLevel03", new[]
            {
                "Lấy kìm cắt ở xưởng mộc",
                "Tắt đèn pha A ở nhà máy điện (tùy chọn)",
                "Tắt đèn pha B ở xưởng mộc (tùy chọn)",
                "Cắt hàng rào lưới",
                "Trèo tường ra bìa rừng"
            }, new Vector2(11.5f, -1.5f), "prison-03-start");
            kit.Player.GetComponent<PlayerMotor>().ConfigureInitialSpawnFacing(new Vector2(11.5f, -1.5f), Vector2.right);
            kit.Ambience("ambience.prison");

            // Workshop: wire cutters on the workbench, tower B breaker in the back.
            kit.Prop("Workshop Bench", "Yard", "workbench", new Vector2(4.5f, 10.6f), true, new Vector2(2.2f, 0.6f), new Vector2(0f, 1.6f));
            var cutters = kit.QuestPickup("Wire Cutters", "wire_cutters", new Vector2(4.1f, 11.83f), "yard-wire-cutters", "wire_cutters", "wirecutters_found", "Lấy kìm trên bàn thợ");
            cutters.transform.localScale = Vector3.one * 0.72f;
            LevelKit.Set(cutters.GetComponent<YSortRenderer>(), "orderOffset", 135);
            var workshopLocker = kit.Prop("Workshop Locker", "Prison", "locker_closed", new Vector2(2.6f, 4f), true);
            var lockerSpot = kit.Hiding(workshopLocker, "workshop-locker", new Vector2(2.85f, 3.10f), "Trốn vào tủ đồ");
            LevelKit.Set(lockerSpot, "openSprite", LevelKit.SpriteAt(LevelKit.PropPath("Prison", "locker_open")));
            SetHidingInterior(lockerSpot, new Vector2(2.65f, 4.20f));
            kit.Prop("Workshop Timber Offcuts", "Yard", "lumber_rack", new Vector2(5.7f, 8.8f), false);
            kit.DarkZone(new Vector2(4f, 7f), new Vector2(4f, 5f), "Workshop shadows");

            // Watchtowers + sweeping searchlights.
            var spotA = Spotlight(kit, "Tower A", new Vector2(15f, 12.2f), new[] { new Vector2(16f, 10f), new Vector2(23f, 11f), new Vector2(25f, 4.5f), new Vector2(15f, 5f) }, 2.1f);
            var spotB = Spotlight(kit, "Tower B", new Vector2(36f, 12.2f), new[] { new Vector2(26f, 11f), new Vector2(40f, 3f), new Vector2(41f, 11f), new Vector2(30f, 4f) }, 2.4f);
            kit.PowerSwitch("Tower A Breaker", "Prison", "breaker_00", "breaker_03", new Vector2(46f, 12.6f), "tower-a-breaker",
                "tower_power_a_off", "Gạt cần tắt đèn pha A", spotA);
            kit.PowerSwitch("Tower B Breaker", "Prison", "breaker_00", "breaker_03", new Vector2(2.8f, 12.6f), "tower-b-breaker",
                "tower_power_b_off", "Gạt cần tắt đèn pha B", spotB);
            var towerAColor = new Color32(243, 195, 101, 255);
            var towerBColor = new Color32(119, 207, 216, 255);
            InstallPlaque("Breaker A plaque", "A", new Vector2(46.72f, 13.45f), towerAColor);
            InstallPlaque("Breaker B plaque", "B", new Vector2(3.50f, 13.45f), towerBColor);
            InstallPlaque("Watchtower A plaque", "A", new Vector2(14.50f, 14.74f), towerAColor);
            InstallPlaque("Watchtower B plaque", "B", new Vector2(35.50f, 14.74f), towerBColor);
            kit.LowProp("Generator unit", "Yard", "generator_unit", new Vector2(47.68f, 11.19f), new Vector2(1.58f, 0.50f), new Vector2(0f, 0.31f));
            kit.Prop("Shed Service Supplies", "Yard", "service_pallet", new Vector2(47.8f, 8.1f), false);
            kit.Prop("Shed Linen Bundle", "Prison", "Dressing/laundry_bundle", new Vector2(44.9f, 12.65f), false);
            kit.LowProp("Workshop lumber crate", "Yard", "workshop_crates", new Vector2(5.62f, 4.17f), new Vector2(1f, 0.52f), new Vector2(0f, 0.30f));
            kit.PointLight("Shed lamp", new Vector2(46f, 11f), 4f, 0.7f, new Color(1f, 0.85f, 0.55f));
            kit.PointLight("Workshop lamp", new Vector2(4f, 10f), 4f, 0.6f, new Color(1f, 0.85f, 0.55f));
            kit.Dressing("Forest silhouette west", "Forest", "broadleaf_tree", new Vector2(36.25f, 21.8f), -30);
            kit.Dressing("Forest silhouette east", "Forest", "broadleaf_tree", new Vector2(41f, 21.8f), -30);
            kit.Dressing("Trailside moss rock", "Forest", "moss_rock", new Vector2(35.75f, 20.45f), -20);
            DressYard(kit);

            // Yard cover: laundry carts and shadow along buildings.
            var cart = kit.Prop("Yard Laundry Cart", "Prison", "laundry_cart_00", new Vector2(21f, 7.5f), true, new Vector2(1.6f, 0.7f), new Vector2(0f, 0.4f));
            var cartFrames = new Sprite[4];
            for (var frame = 0; frame < cartFrames.Length; frame++)
                cartFrames[frame] = LevelKit.SpriteAt(LevelKit.PropPath("Prison", $"laundry_cart_{frame:00}"));
            var yardCart = kit.Hiding(cart, "yard-cart", new Vector2(21f, 6.4f));
            LevelKit.SetArray(yardCart, "transitionFrames", cartFrames);
            SetHidingInterior(yardCart, new Vector2(21f, 7.68f));
            var cart2 = kit.Prop("Shed Cart", "Prison", "laundry_cart_00", new Vector2(39.5f, 6.5f), true, new Vector2(1.6f, 0.7f), new Vector2(0f, 0.4f));
            var shedCart = kit.Hiding(cart2, "shed-cart", new Vector2(39.5f, 5.4f));
            LevelKit.SetArray(shedCart, "transitionFrames", cartFrames);
            SetHidingInterior(shedCart, new Vector2(39.5f, 6.68f));
            kit.DarkZone(new Vector2(25f, 2.7f), new Vector2(34f, 1.4f), "South wall shadow");
            kit.DarkZone(new Vector2(41f, 9f), new Vector2(2f, 8f), "East wall shadow");
            for (var x = 8; x < 42; x++)
                TintShadow(kit.Floor, x, 2);
            for (var y = 5; y < 13; y++)
                for (var x = 40; x < 42; x++)
                    TintShadow(kit.Floor, x, y);
            kit.SupportPickup("Yard Stone", "stone", new Vector2(11f, 8f), "yard-stone-1");
            kit.SupportPickup("Yard Bottle", "glass_bottle", new Vector2(33f, 3f), "yard-bottle");
            kit.SupportPickup("Shed Stone", "stone", new Vector2(45f, 9f), "yard-stone-2");

            // Fence section to cut and the outer wall climb.
            var cutFence = kit.Gate("Yard Fence Section", "Yard", "fence_cut_", new Vector2(30.5f, 14.5f), "yard-fence", "fence_cut",
                "Cắt hàng rào bằng kìm", false, new Vector2(3f, 1f), Vector2.zero);
            ConfigureFenceSequence(spotA, spotB, cutFence);
            spotA.GetComponent<LineRenderer>().SetPosition(1, spotA.BeamPosition);
            spotB.GetComponent<LineRenderer>().SetPosition(1, spotB.BeamPosition);
            var fenceSprite = cutFence.GetComponent<SpriteRenderer>();
            var wallRenderer = kit.Walls.GetComponent<TilemapRenderer>();
            fenceSprite.sortingLayerID = wallRenderer.sortingLayerID;
            fenceSprite.sortingOrder = wallRenderer.sortingOrder + 1;
            Object.DestroyImmediate(cutFence.GetComponent<YSortRenderer>());
            InstallFenceStub(cutFence.transform, "West fence stub", -1.25f);
            InstallFenceStub(cutFence.transform, "East fence stub", 1.25f);
            var crates = kit.Prop("Wall Climb Crates", "Yard", "climb_crates", new Vector2(38f, 17.6f), true, new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            var climb = kit.QuestAction(crates, "yard-wall-climb", "wall_climbed", "Trèo tường ra ngoài", "climb", 1.2f);
            LevelKit.Set(climb, "traversalApproach", Anchor(crates.transform, "Climb approach", new Vector2(37.92f, 17.08f)));
            LevelKit.Set(climb, "traversalCrest", Anchor(crates.transform, "Climb crest", new Vector2(38f, 18.46f)));
            LevelKit.Set(climb, "traversalLanding", Anchor(crates.transform, "Climb beyond the wall", new Vector2(38f, 20.06f)));
            kit.AutoAdvance("wall_climbed", 0f, "Đã thoát khỏi nhà tù! Tiến vào bìa rừng…");

            // Guards patrol in pairs across the yard, one inside the shed and one along the fence.
            kit.Guard("Yard Pair A1", new Vector2(24f, 6.5f), new[] { new Vector2(17f, 6.5f), new Vector2(29f, 6.5f) });
            kit.Guard("Yard Pair A2", new Vector2(24f, 8f), new[] { new Vector2(17f, 8f), new Vector2(29f, 8f) });
            kit.Guard("Yard Pair B1", new Vector2(33f, 10f), new[] { new Vector2(33f, 10f), new Vector2(33f, 3.5f), new Vector2(38f, 3.5f) });
            kit.Guard("Shed Guard", new Vector2(46f, 8.6f), new[] { new Vector2(44.6f, 8.6f), new Vector2(47.8f, 8.6f) }, visionRange: 5f);
            kit.Guard("Fence Walker", new Vector2(20f, 16.5f), new[] { new Vector2(10f, 16.5f), new Vector2(41f, 16.5f) }, flashlight: true);

            kit.Checkpoint("after-tower-a", new Vector2(41f, 11f), "tower_power_a_off");
            kit.Checkpoint("after-tower-b", new Vector2(7f, 6.5f), "tower_power_b_off");
            kit.Checkpoint("after-fence", new Vector2(28.2f, 13.3f), "fence_cut");

            var layout = LevelKit.Layout("NHÀ TÙ · MÀN 03/10", new Rect(1f, -5f, 49f, 29f), new[]
            {
                new LevelMapRegion("Workshop", new Rect(2, 2, 5, 12), new Color(0.84f, 0.62f, 0.34f), "XƯỞNG"),
                new LevelMapRegion("Yard", new Rect(8, 2, 35, 12), new Color(0.63f, 0.60f, 0.48f), "SÂN TÙ"),
                new LevelMapRegion("Shed", new Rect(44, 8, 5, 6), new Color(0.54f, 0.63f, 0.48f), "MÁY ĐIỆN"),
                new LevelMapRegion("Outer strip", new Rect(8, 15, 35, 4), new Color(0.42f, 0.58f, 0.40f), "NGOÀI RÀO"),
                new LevelMapRegion("Forest climb trail", new Rect(35, 20, 7, 3), new Color(0.34f, 0.54f, 0.36f), "BÌA RỪNG"),
                new LevelMapRegion("Rear service lane", new Rect(8, -3, 8, 3), new Color(0.52f, 0.58f, 0.50f), "LỐI DỊCH VỤ"),
                new LevelMapRegion("Yard lane turn", new Rect(13, 0, 3, 2), new Color(0.58f, 0.62f, 0.48f)),
                new LevelMapRegion("Workshop threshold", new Rect(6, 6, 2, 2), new Color(0.78f, 0.65f, 0.42f)),
                new LevelMapRegion("Generator threshold", new Rect(42, 10, 2, 2), new Color(0.78f, 0.65f, 0.42f))
            }, new[]
            {
                new LevelMapMarker("Rear yard entry", new Vector2(9.5f, -1.5f), new Color(0.95f, 0.78f, 0.37f), "VÀO", 9f),
                new LevelMapMarker("Fence marker", new Vector2(30.5f, 14.5f), new Color(1f, 0.85f, 0.3f), "RÀO", 8f),
                new LevelMapMarker("Exit marker", new Vector2(38f, 20.06f), new Color(1f, 0.48f, 0.27f), "RA", 10f)
            });
            kit.Finish(layout, "workshop wire cutters, two searchlight towers with breakers, guard pairs, fence cut and wall climb.");
        }

        internal static void DressYard(LevelKit kit)
        {
            var parent = new GameObject("Prison Yard Dressing").transform;

            // Group the raised equipment near yard edges. Paths and guard sight lines use the existing layout.
            kit.Prop("Workshop Yard Supplies", "Yard", "service_pallet", new Vector2(11.1f, 11.2f), false)
                .transform.SetParent(parent, true);
            var yardSupplies = kit.Prop("South Maintenance Supplies", "Yard", "service_pallet", new Vector2(24.0f, 3.1f), false);
            yardSupplies.GetComponent<SpriteRenderer>().flipX = true;
            yardSupplies.transform.SetParent(parent, true);

            // Ground detail stays below actors and the moving searchlight pools.
            PlaceGroundDetails(kit, parent, "storm_drain", -75, new[]
            {
                (10.6f, -2.45f, 0.82f), (17.6f, 2.8f, 1f), (23.8f, 11.8f, 1f),
                (35.0f, 2.8f, 1f), (41.8f, 9.0f, 0.92f), (46.0f, 9.9f, 0.68f)
            });
            PlaceGroundDetails(kit, parent, "tire_ruts", -85, new[]
            {
                (12.95f, -1.75f, 0.80f), (14.55f, 0.75f, 0.65f),
                (16.2f, 3.5f, 1.08f), (19.1f, 5.05f, 0.94f), (25.65f, 4.65f, 0.86f),
                (30.2f, 6.0f, 1.05f), (34.6f, 7.25f, 0.86f), (39.8f, 9.7f, 0.80f)
            });
            PlaceGroundDetails(kit, parent, "verge_scrub", -70, new[]
            {
                (9.0f, 2.55f, 0.78f), (28.9f, 2.65f, 0.80f), (38.0f, 2.5f, 1f),
                (18.4f, 13.45f, 0.88f), (25.75f, 13.55f, 0.70f), (39.3f, 13.45f, 0.85f),
                (9.3f, 17.9f, 1f), (13.6f, 15.5f, 0.88f), (18.1f, 18.25f, 1.15f),
                (23.2f, 15.6f, 0.83f), (27.0f, 18.3f, 1.1f), (33.9f, 17.85f, 0.94f),
                (41.6f, 18.25f, 1.08f), (36.3f, 20.5f, 0.95f), (40.4f, 20.65f, 0.90f)
            });
        }

        private static void PlaceGroundDetails(LevelKit kit, Transform parent, string sprite, int order,
            (float x, float y, float scale)[] placements)
        {
            foreach (var (x, y, scale) in placements)
            {
                var detail = kit.Dressing(sprite, "Yard", sprite, new Vector2(x, y), order);
                detail.transform.SetParent(parent, true);
                detail.transform.localScale = Vector3.one * scale;
            }
        }

        /// <summary>Shared builder/scene-adapter setup for the fence route and its staggered spotlight sweeps.</summary>
        internal static void ConfigureFenceSequence(SweepingSpotlight spotA, SweepingSpotlight spotB, GateInteractable fence)
        {
            if (spotA == null || spotB == null || fence == null) throw new System.ArgumentNullException("Both yard searchlights and the fence gate are required.");
            var loop = new[]
            {
                new Vector2(30.5f, 13.3f),
                new Vector2(39.5f, 10.3f),
                new Vector2(30.5f, 7.3f),
                new Vector2(21.5f, 10.3f)
            };
            spotA.ConfigureSweep(loop, 4f, 1.55f, 0);
            spotB.ConfigureSweep(loop, 4f, 1.55f, 2);
            fence.ConfigureTimedCut(new[] { spotA, spotB }, 2.5f);
        }

        private static void TintShadow(Tilemap floor, int x, int y)
        {
            var cell = new Vector3Int(x, y);
            floor.SetTileFlags(cell, floor.GetTileFlags(cell) & ~TileFlags.LockColor);
            floor.SetColor(cell, new Color(0.62f, 0.70f, 0.80f));
        }

        private static void BuildRearServiceEntry(Tilemap walls, Tilemap floor, Tile fence)
        {
            // Fence the added three-cell lane on every side; only its north-east elbow joins the yard.
            for (var y = -3; y <= -1; y++)
            {
                walls.SetTile(new Vector3Int(7, y, 0), fence);
                walls.SetTile(new Vector3Int(16, y, 0), fence);
            }
            for (var x = 7; x <= 16; x++) walls.SetTile(new Vector3Int(x, -4, 0), fence);
            for (var x = 8; x <= 12; x++)
            {
                walls.SetTile(new Vector3Int(x, 0, 0), fence);
                walls.SetTile(new Vector3Int(x, 1, 0), fence);
            }
            walls.SetTile(new Vector3Int(7, 0, 0), fence);
            walls.SetTile(new Vector3Int(7, 1, 0), fence);
            walls.SetTile(new Vector3Int(16, 0, 0), fence);
            walls.SetTile(new Vector3Int(16, 1, 0), fence);

            // Threshold strip gives the gate's transparent bars a continuous floor backing.
            for (var y = -3; y <= -1; y++)
                floor.SetTile(new Vector3Int(9, y, 0), LevelKit.Tile("Prison", "floor_warning"));

            var gate = new GameObject("Rear Yard Gate - Service Lane", typeof(SpriteRenderer), typeof(BoxCollider2D));
            gate.layer = LayerMask.NameToLayer("Vision");
            gate.transform.position = new Vector2(9.5f, -1.5f);
            var sprite = gate.GetComponent<SpriteRenderer>();
            sprite.sprite = LevelKit.SpriteAt(LevelKit.PropPath("Prison", "Level02/yard_gate_00"));
            sprite.sortingLayerName = "Props";
            sprite.sortingOrder = -490;
            gate.GetComponent<BoxCollider2D>().size = new Vector2(0.78f, 3.2f);
        }

        private static void SetHidingInterior(HidingSpot spot, Vector2 interior)
        {
            LevelKit.Set(spot, "interiorPoint", Anchor(spot.transform, "Hiding interior", interior));
        }

        private static Transform Anchor(Transform parent, string name, Vector2 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.position = position;
            return point;
        }

        private static void InstallFenceStub(Transform fence, string name, float xOffset)
        {
            var stub = new GameObject(name) { layer = fence.gameObject.layer };
            stub.transform.SetParent(fence, false);
            stub.transform.localPosition = new Vector3(xOffset, 0f, 0f);
            stub.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 1f);
        }

        private static void InstallPlaque(string name, string letter, Vector2 position, Color color)
        {
            var plaque = new GameObject(name);
            plaque.transform.position = position;
            var label = plaque.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = letter;
            label.fontSize = 36;
            label.characterSize = 0.27f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            var renderer = plaque.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = label.font.material;
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = 220;
        }

        private static SweepingSpotlight Spotlight(LevelKit kit, string name, Vector2 towerFeet, Vector2[] sweep, float speed)
        {
            kit.Prop(name + " Watchtower", "Yard", "watchtower_level03", towerFeet, true, new Vector2(1.8f, 0.6f), new Vector2(0f, 0.3f));
            var root = new GameObject(name + " Searchlight");
            root.transform.position = towerFeet + new Vector2(0f, WatchtowerLampHeight);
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
