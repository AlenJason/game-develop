using System.Linq;
using BreakoutIsle.Audio;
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
            // Keep the far end of the landing trail open into the forest.
            kit.SurroundWithWalls(wall, new Rect(0, -5, 50, 27));
            for (var x = 8; x <= 42; x++)
                if (x < 29 || x > 31) kit.Walls.SetTile(new Vector3Int(x, 14, 0), fence);
            PrisonMapEdges.Apply(kit.Walls, kit.Floor.HasTile, wall);
            BuildRearServiceEntry(kit.Walls, kit.Floor, fence);
            kit.Walls.RefreshAllTiles();

            var arrival = PrisonYardPassage.Handoff(PrisonYardPassage.YardGate);
            kit.Begin("Level03_Objectives", "CampaignLevel03", new[]
            {
                "Lấy kìm cắt ở xưởng mộc",
                "Tắt đèn pha A ở nhà máy điện (tùy chọn)",
                "Tắt đèn pha B ở xưởng mộc (tùy chọn)",
                "Cắt hàng rào lưới",
                "Trèo tường ra bìa rừng"
            }, arrival, "prison-03-start");
            kit.Player.GetComponent<PlayerMotor>().ConfigureInitialSpawnFacing(arrival, Vector2.right);
            kit.Ambience("ambience.prison");

            // Workshop: wire cutters on the workbench, tower B breaker in the back.
            kit.Prop("Workshop Bench", "Yard", "workbench", new Vector2(4.5f, 10.6f), true, new Vector2(2.3f, 0.8f), new Vector2(0f, 0.65f));
            var cutters = kit.QuestPickup("Wire Cutters", "wire_cutters", new Vector2(4.1f, 11.83f), "yard-wire-cutters", "wire_cutters", "wirecutters_found", "Lấy kìm trên bàn thợ");
            cutters.transform.localScale = Vector3.one * 0.72f;
            LevelKit.PlacePickupContact(cutters, new Vector2(4.1f, 10.77f));
            LevelKit.Set(cutters.GetComponent<YSortRenderer>(), "orderOffset", 135);
            var workshopLocker = kit.Prop("Workshop Locker", "Prison", "locker_closed", new Vector2(2.6f, 4f), true);
            var lockerSpot = kit.Hiding(workshopLocker, "workshop-locker", new Vector2(2.85f, 3.10f), "Trốn vào tủ đồ");
            LevelKit.Set(lockerSpot, "openSprite", LevelKit.SpriteAt(LevelKit.PropPath("Prison", "locker_open")));
            SetHidingInterior(lockerSpot, new Vector2(2.65f, 4.20f));
            kit.LowProp("Workshop Timber Offcuts", "Yard", "lumber_rack", new Vector2(5.7f, 8.8f), new Vector2(1.68f, 0.55f), new Vector2(0f, 0.32f));
            kit.DarkZone(new Vector2(4f, 7f), new Vector2(4f, 5f), "Workshop shadows");

            // Watchtowers + sweeping searchlights.
            var spotA = Spotlight(kit, "Tower A", new Vector2(15f, 12.2f), new[] { new Vector2(16f, 10f), new Vector2(23f, 11f), new Vector2(25f, 4.5f), new Vector2(15f, 5f) }, 2.1f);
            var spotB = Spotlight(kit, "Tower B", new Vector2(36f, 12.2f), new[] { new Vector2(26f, 11f), new Vector2(40f, 3f), new Vector2(41f, 11f), new Vector2(30f, 4f) }, 2.4f);
            var breakerA = kit.PowerSwitch("Tower A Breaker", LevelKit.EarlyPrisonBreakerTheme, "breaker_00", "breaker_03", BreakerContact(TowerABreakerX), "tower-a-breaker",
                "tower_power_a_off", "Gạt cần tắt đèn pha A", spotA);
            var breakerB = kit.PowerSwitch("Tower B Breaker", LevelKit.EarlyPrisonBreakerTheme, "breaker_00", "breaker_03", BreakerContact(TowerBBreakerX), "tower-b-breaker",
                "tower_power_b_off", "Gạt cần tắt đèn pha B", spotB);
            MountYardBreaker(breakerA, InstallPlaque("Breaker A plaque", "A", Vector2.zero, TowerAColor), TowerABreakerX);
            MountYardBreaker(breakerB, InstallPlaque("Breaker B plaque", "B", Vector2.zero, TowerBColor), TowerBBreakerX);
            InstallPlaque("Watchtower A plaque", "A", new Vector2(14.50f, 14.74f), TowerAColor);
            InstallPlaque("Watchtower B plaque", "B", new Vector2(35.50f, 14.74f), TowerBColor);
            kit.LowProp("Generator unit", "Yard", "generator_unit", new Vector2(47.68f, 11.19f), new Vector2(2f, 0.55f), new Vector2(0f, 0.31f));
            PlaceServicePallet(kit, "Shed Service Supplies", new Vector2(47.8f, 8.1f));
            PlaceRadioGuard(new Vector2(46f, 8.6f));
            kit.Prop("Shed Linen Bundle", "Prison", "Dressing/laundry_bundle", new Vector2(44.9f, 12.65f), false);
            kit.LowProp("Workshop lumber crate", "Yard", "workshop_crates", new Vector2(5.62f, 4.17f), new Vector2(1.48f, 0.52f), new Vector2(0f, 0.30f));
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
            PrisonBarrierColliders.FitCutFence(cutFence.GetComponent<BoxCollider2D>());
            PrisonWayfinding.DressFence(cutFence);
            var crates = kit.Prop("Wall Climb Crates", "Yard", "climb_crates", new Vector2(38f, 17.6f), true, new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            var climb = kit.QuestAction(crates, "yard-wall-climb", "wall_climbed", "Trèo tường ra ngoài", "climb", 1.2f);
            LevelKit.Set(climb, "traversalApproach", Anchor(crates.transform, "Climb approach", new Vector2(37.92f, 17.08f)));
            LevelKit.Set(climb, "traversalCrest", Anchor(crates.transform, "Climb crest", new Vector2(38f, 18.46f)));
            LevelKit.Set(climb, "traversalLanding", Anchor(crates.transform, "Climb beyond the wall", new Vector2(38f, 20.06f)));
            kit.AutoAdvance("wall_climbed", 0f, "Đã thoát khỏi nhà tù! Tiến vào bìa rừng…");

            // Guards patrol in pairs across the yard and one along the fence; the generator shed is unguarded.
            kit.Guard("Yard Pair A1", new Vector2(24f, 6.5f), new[] { new Vector2(17f, 6.5f), new Vector2(29f, 6.5f) });
            kit.Guard("Yard Pair A2", new Vector2(24f, 8f), new[] { new Vector2(17f, 8f), new Vector2(29f, 8f) });
            // The south leg runs at y 3.3: the gym benches and dumbbell racks above it (y 4.0+) would block a body at 3.5.
            kit.Guard("Yard Pair B1", new Vector2(33f, 10f), new[] { new Vector2(33f, 10f), new Vector2(33f, 3.3f), new Vector2(38f, 3.3f) });
            kit.Guard("Fence Walker", new Vector2(20f, 16.5f), new[] { new Vector2(10f, 16.5f), new Vector2(41f, 16.5f) }, flashlight: true);

            kit.Checkpoint("after-tower-a", new Vector2(41f, 11f), "tower_power_a_off");
            kit.Checkpoint("after-tower-b", new Vector2(7f, 6.5f), "tower_power_b_off");
            kit.Checkpoint("after-fence", new Vector2(28.2f, FenceApproachY), "fence_cut");

            var layout = CreateYardMapLayout();
            Level03YardGround.Apply(kit.Floor, kit.Walls, kit.Decor, fence);
            PrisonYardPassage.ApplyArt(kit.Floor, kit.Walls, kit.Decor, PrisonYardPassage.YardGate);
            PrisonWallVisuals.Build(kit.Walls, PrisonYardPassage.FenceArt(PrisonYardPassage.YardGate));
            PrisonGateMounts.Apply(3);
            kit.Finish(layout, "workshop wire cutters, two searchlight towers with breakers, guard pairs, fence cut and wall climb.");
        }

        internal static LevelMapLayout CreateYardMapLayout()
        {
            var layout = LevelKit.Layout("NHÀ TÙ · MÀN 03/10", new Rect(1f, -5f, 49f, 29f), new[]
            {
                new LevelMapRegion("Workshop", new Rect(2, 2, 5, 12), new Color(0.84f, 0.62f, 0.34f), "XƯỞNG"),
                new LevelMapRegion("Yard", new Rect(8, 2, 35, 12), new Color(0.63f, 0.60f, 0.48f), "SÂN TÙ"),
                new LevelMapRegion("Shed", new Rect(44, 8, 5, 6), new Color(0.54f, 0.63f, 0.48f), "ĐIỆN"),
                new LevelMapRegion("Outer strip", new Rect(8, 15, 35, 4), new Color(0.42f, 0.58f, 0.40f), "NGOÀI RÀO"),
                new LevelMapRegion("Fence crossing", new Rect(29, 14, 3, 1), new Color(0.72f, 0.63f, 0.42f)),
                new LevelMapRegion("Forest climb trail", new Rect(35, 20, 7, 3), new Color(0.34f, 0.54f, 0.36f)),
                new LevelMapRegion("Rear service lane", new Rect(8, -3, 8, 3), new Color(0.52f, 0.58f, 0.50f)),
                new LevelMapRegion("Yard lane turn", new Rect(13, 0, 3, 2), new Color(0.58f, 0.62f, 0.48f)),
                new LevelMapRegion("Workshop threshold", new Rect(6, 6, 2, 2), new Color(0.78f, 0.65f, 0.42f)),
                new LevelMapRegion("Generator threshold", new Rect(42, 10, 2, 2), new Color(0.78f, 0.65f, 0.42f))
            }, new[]
            {
                new LevelMapMarker("Rear yard entry", new Vector2(9.5f, -1.5f), new Color(0.89f, 0.97f, 1f), "VÀO", 5f),
                new LevelMapMarker("Fence marker", new Vector2(30.5f, 14.5f), new Color(0.89f, 0.97f, 1f), "RÀO", 5f),
                new LevelMapMarker("Exit marker", new Vector2(38f, 20.06f), new Color(1f, 0.48f, 0.27f), "RA", 8f)
            });
            return layout;
        }

        internal static void DressYard(LevelKit kit)
        {
            var parent = new GameObject("Prison Yard Dressing").transform;

            // The low pallets block walking while leaving guard sight lines open.
            PlaceServicePallet(kit, "Workshop Yard Supplies", new Vector2(11.1f, 11.2f))
                .transform.SetParent(parent, true);
            var yardSupplies = PlaceServicePallet(kit, "South Maintenance Supplies", new Vector2(24.0f, 3.1f));
            yardSupplies.GetComponent<SpriteRenderer>().flipX = true;
            yardSupplies.transform.SetParent(parent, true);

            // Ground detail stays below actors and the moving searchlight pools.
            PlaceGroundDetails(kit, parent, "storm_drain", -75, new[]
            {
                (17.6f, 2.8f, 1f), (23.8f, 11.8f, 1f),
                (35.0f, 2.8f, 1f), (41.8f, 9.0f, 0.92f), (46.0f, 9.9f, 0.68f)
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

        /// <summary>The generator-shed guard stands absorbed in his walkie-talkie: a solid set piece with no sight or
        /// hearing (not a GuardBrain), looping radio static around him.</summary>
        private static void PlaceRadioGuard(Vector2 position)
        {
            var go = new GameObject("Radio Guard");
            go.transform.position = position;
            var frames = AssetDatabase.LoadAllAssetsAtPath(LevelKit.Root + "/Art/Characters/Guard/radio/radio.png")
                .OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
            if (frames.Length != 4) throw new System.InvalidOperationException("Radio guard sheet must hold 4 sliced frames; reimport it.");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var loop = go.AddComponent<LoopingSprite>();
            LevelKit.SetArray(loop, "frames", frames);
            LevelKit.Set(loop, "framesPerSecond", 6);
            var body = go.AddComponent<CapsuleCollider2D>();
            body.size = new Vector2(0.48f, 0.62f);
            body.offset = new Vector2(0f, 0.32f);
            go.AddComponent<AudioSource>();
            var radio = go.AddComponent<RadioChatter>();
            LevelKit.Set(radio, "clip", AssetDatabase.LoadAssetAtPath<AudioClip>(LevelKit.Root + "/Audio/Ambience/radio_static.wav"));
        }

        private static GameObject PlaceServicePallet(LevelKit kit, string name, Vector2 position)
        {
            return kit.LowProp(name, "Yard", "service_pallet", position, new Vector2(1.92f, 0.42f), new Vector2(0f, 0.28f));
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

        private const float FenceApproachY = 12.85f;

        /// <summary>Shared builder/scene-adapter setup for the fence route and its staggered spotlight sweeps.</summary>
        internal static void ConfigureFenceSequence(SweepingSpotlight spotA, SweepingSpotlight spotB, GateInteractable fence)
        {
            if (spotA == null || spotB == null || fence == null) throw new System.ArgumentNullException("Both yard searchlights and the fence gate are required.");
            var loop = new[]
            {
                new Vector2(30.5f, FenceApproachY),
                new Vector2(39.5f, 10.3f),
                new Vector2(30.5f, 7.3f),
                new Vector2(21.5f, 10.3f)
            };
            spotA.ConfigureSweep(loop, 4f, 1.55f, 0);
            spotB.ConfigureSweep(loop, 4f, 1.55f, 2);
            fence.ConfigureTimedCut(new[] { spotA, spotB }, 2.5f);
            var contact = fence.transform.Find("Fence Cut Contact");
            contact.position = new Vector2(fence.transform.position.x, FenceApproachY);
        }

        private static void BuildRearServiceEntry(Tilemap walls, Tilemap floor, Tile fence)
        {
            // The west mouth is the approach from the previous level. The rear gate closes the lane beyond it.
            for (var y = -3; y <= -1; y++)
            {
                walls.SetTile(new Vector3Int(7, y, 0), null);
                walls.SetTile(new Vector3Int(16, y, 0), fence);
            }
            for (var x = 8; x <= 16; x++) walls.SetTile(new Vector3Int(x, -4, 0), fence);
            PrisonYardPassage.InstallNorthFence(walls, fence, PrisonYardPassage.YardGate);
            walls.SetTile(new Vector3Int(7, 1), fence);
            for (var x = 9; x <= 12; x++) walls.SetTile(new Vector3Int(x, 1), null);
            walls.SetTile(new Vector3Int(12, 0), null);
            walls.SetTile(new Vector3Int(16, 0, 0), fence);
            walls.SetTile(new Vector3Int(16, 1, 0), fence);

            // Threshold strip gives the gate's transparent bars a continuous floor backing.
            for (var y = -3; y <= -1; y++)
                floor.SetTile(new Vector3Int(9, y, 0), LevelKit.Tile("Prison", "floor_warning"));

            var gate = new GameObject("Rear Yard Gate - Service Lane", typeof(SpriteRenderer), typeof(BoxCollider2D));
            gate.layer = LayerMask.NameToLayer("Vision");
            gate.transform.position = PrisonYardPassage.GateCenter(PrisonYardPassage.YardGate);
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

        internal const float TowerABreakerX = 46.5f;
        internal const float TowerBBreakerX = 3f;
        private static readonly Color32 TowerAColor = new Color32(243, 195, 101, 255);
        private static readonly Color32 TowerBColor = new Color32(119, 207, 216, 255);

        private static Vector2 BreakerContact(float x) => new Vector2(x, 13.25f);

        internal static void MountYardBreaker(PowerSwitchInteractable breaker, TextMesh plaque, float x)
        {
            // The interaction ray ends on the floor below the wall's collision cell.
            breaker.transform.position = BreakerContact(x);
            var floorSprite = breaker.GetComponent<SpriteRenderer>();
            var cabinet = new GameObject("Wall-mounted cabinet", typeof(SpriteRenderer)) { layer = breaker.gameObject.layer };
            cabinet.transform.SetParent(breaker.transform, false);
            cabinet.transform.localScale = Vector3.one * 0.5f;
            // All four 32 PPU frames share an off-center silhouette on their 64px canvases.
            const float faceCenter = 14f + 1f / 32f;
            cabinet.transform.position = new Vector2(x - 8.5f / 64f, faceCenter + 4.5f / 64f);
            var wallSprite = cabinet.GetComponent<SpriteRenderer>();
            EditorUtility.CopySerialized(floorSprite, wallSprite);
            wallSprite.sortingOrder = YSortRenderer.SortingOrderForY(14f - 9f / 32f, 100, 101);
            LevelKit.Set(breaker.GetComponent<PowerSwitchVisual>(), "spriteRenderer", wallSprite);
            Object.DestroyImmediate(breaker.GetComponent<YSortRenderer>());
            Object.DestroyImmediate(floorSprite);

            plaque.transform.SetParent(breaker.transform, false);
            plaque.transform.position = new Vector2(x + 0.48f, faceCenter);
            plaque.characterSize = 0.14f;
            plaque.GetComponent<MeshRenderer>().sortingOrder = wallSprite.sortingOrder + 1;
        }

        private static TextMesh InstallPlaque(string name, string letter, Vector2 position, Color color)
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
            return label;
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
