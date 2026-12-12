using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    public static class Level02SceneBuilder
    {
        private const string Root = "Assets/BreakoutIsle";
        private const string ScenePath = Root + "/Scenes/Level02_DiningLaundry.unity";
        private const string TileRoot = Root + "/Tiles/Prison";
        private const string ObjectivePath = Root + "/Data/Level02_Objectives.asset";
        private const string CampaignPath = Root + "/Data/CampaignLevel02.asset";
        private const string LevelProps = Root + "/Art/Environment/Prison/Props/Level02/";
        private static readonly Vector2 YardGatePosition = PrisonYardPassage.GateCenter(PrisonYardPassage.LaundryGate);
        private static readonly Vector2 YardExitPosition = PrisonYardPassage.Handoff(PrisonYardPassage.LaundryGate);
        private static readonly Vector2 IntakeSpawnPosition = new Vector2(4.5f, 6f);
        private static readonly Vector3Int[] Cardinal = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };

        [MenuItem("Breakout Isle/Scenes/Build Level 02 Dining and Laundry")]
        public static void Build()
        {
            EnsureFolder(Root + "/Tiles");
            EnsureFolder(TileRoot);
            EnsureFolder(Root + "/Prefabs/Gameplay");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorClean = GetTile("floor_clean");
            var floorScuffed = GetTile("floor_scuffed");
            var floorDamp = GetTile("floor_damp");
            var floorDrain = GetTile("floor_drain");
            var floorWarning = GetTile("floor_warning");
            var wall = GetTile("wall_clean", true);

            var globalLight = new GameObject("Global 2D Light", typeof(Light2D)).GetComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.58f;
            globalLight.color = new Color(0.78f, 0.83f, 0.94f);
            var gridObject = new GameObject("Level 02 Tile Grid", typeof(Grid));
            var floorObject = new GameObject("Floor", typeof(Tilemap), typeof(TilemapRenderer));
            floorObject.transform.SetParent(gridObject.transform, false);
            floorObject.layer = LayerMask.NameToLayer("World");
            var floorMap = floorObject.GetComponent<Tilemap>();
            var floorRenderer = floorObject.GetComponent<TilemapRenderer>();
            floorRenderer.sortingLayerName = "Ground";
            floorRenderer.sortingOrder = -100;
            var wallObject = new GameObject("Walls and sight blockers", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
            wallObject.transform.SetParent(gridObject.transform, false);
            wallObject.layer = LayerMask.NameToLayer("Vision");
            var wallMap = wallObject.GetComponent<Tilemap>();
            wallMap.GetComponent<TilemapRenderer>().sortingLayerName = "Props";
            wallMap.GetComponent<TilemapRenderer>().sortingOrder = -500;

            var yardFence = AssetDatabase.LoadAssetAtPath<Tile>(Root + "/Tiles/Yard/fence_tile.asset");
            var walkable = BuildFloor(floorMap, floorClean, floorScuffed, floorDamp, floorDrain, floorWarning);
            foreach (var cell in walkable)
            foreach (var offset in Cardinal)
            {
                var neighbour = cell + offset;
                if (!walkable.Contains(neighbour) && neighbour.x >= 0 && neighbour.x <= 48 && neighbour.y >= 0 && neighbour.y <= 29)
                    wallMap.SetTile(neighbour, neighbour.x >= 38 ? yardFence : wall);
            }
            PrisonMapEdges.Apply(wallMap, walkable.Contains, wall);
            var passageFloor = AssetDatabase.LoadAssetAtPath<Tile>(Root + "/Tiles/City/concrete.asset");
            PrisonYardPassage.LayLaundryApproach(floorMap, wallMap, passageFloor, yardFence, wall);
            floorMap.RefreshAllTiles();
            wallMap.RefreshAllTiles();
            EditorUtility.SetDirty(floorMap);
            EditorUtility.SetDirty(wallMap);
            BuildWestIntake(wallMap, floorMap);

            var objectives = PrepareObjectives();
            RookLocomotionBuilder.Build();
            var guardController = GuardAnimationBuilder.Build();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/RookPlayer.prefab");
            if (playerPrefab == null) throw new System.InvalidOperationException("Build Rook locomotion prefab first.");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.name = "Rook - Player";
            player.transform.position = IntakeSpawnPosition;
            player.GetComponent<PlayerMotor>().ConfigureInitialSpawnFacing(IntakeSpawnPosition, Vector2.right);
            var stealth = GetOrAdd<PlayerStealthState>(player);
            GetOrAdd<PlayerStealthZone>(player);

            var sessionObject = new GameObject("Level Session");
            var session = sessionObject.AddComponent<LevelSession>();
            Set(session, "objectives", objectives);
            var interactor = player.AddComponent<PlayerInteractor>();
            Set(interactor, "session", session);
            Set(interactor, "interactionMask", ~0);
            var actionAnimator = player.GetComponent<PlayerActionAnimator>();
            if (actionAnimator == null) throw new System.InvalidOperationException("Rook player action animator prefab was not rebuilt.");

            var safeSpawn = new GameObject("Safe Spawn - Level 02 Intake");
            safeSpawn.transform.position = player.transform.position;
            var anchors = new[]
            {
                MakeCheckpoint("prison-02-start", safeSpawn.transform, player.transform.position),
                MakeCheckpoint("after-power", null, new Vector2(5f, 17f)),
                MakeCheckpoint("after-chest", null, new Vector2(17.2f, 3.4f))
            };
            var coordinator = sessionObject.AddComponent<CheckpointSaveCoordinator>();
            Set(coordinator, "levelId", "prison-02");
            Set(coordinator, "initialCheckpointId", "prison-02-start");
            Set(coordinator, "session", session);
            Set(coordinator, "playerAdapterComponent", player.GetComponent<PlayerMotor>());
            SetArray(coordinator, "checkpointAnchors", anchors);

            var campaignLevel = AssetDatabase.LoadAssetAtPath<CampaignLevelDefinition>(CampaignPath);
            if (campaignLevel == null) throw new System.InvalidOperationException("Missing CampaignLevel02 definition.");
            var transition = sessionObject.AddComponent<CampaignTransitionService>();
            Set(transition, "session", session);
            Set(transition, "saveCoordinator", coordinator);
            Set(transition, "currentLevel", campaignLevel);
            var checkpointRelay = sessionObject.AddComponent<ObjectiveCheckpointRelay>();
            Set(checkpointRelay, "session", session);
            Set(checkpointRelay, "coordinator", coordinator);
            SetCheckpoints(checkpointRelay, new[]
            {
                new ObjectiveCheckpoint { objectiveId = "power_cut", checkpointId = "after-power" },
                new ObjectiveCheckpoint { objectiveId = "yard_gate_key_found", checkpointId = "after-chest" }
            });

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(PixelCameraFollow));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(4.5f, 6f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.625f;
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.10f);
            Set(cameraObject.GetComponent<PixelCameraFollow>(), "target", player.transform);

            var guards = BuildCafeteriaAndLaundry(session, transition, guardController, out var chestReveal);
            BuildPowerAndCameras(session, player, chestReveal);
            BuildEnvironmentDressing();
            var chaseRelay = sessionObject.AddComponent<GuardChaseSaveRelay>();
            Set(chaseRelay, "coordinator", coordinator);
            SetArray(chaseRelay, "guards", guards);

            var projectile = SupportItemSceneBuilder.BuildProjectilePrefab();
            var supportItems = SupportItemSceneBuilder.ConfigurePlayer(player, session, camera,
                (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding")), projectile);
            actionAnimator.BindGameplayEvents(interactor, session, stealth, supportItems);

            BreakoutUiBuilder.BuildLevelHud(player, session, coordinator,
                BreakoutUiBuilder.CreateLevel02MapLayout(YardExitPosition));
            PrisonGround.ApplyIndoor(floorMap, wallMap, 2);
            PrisonYardPassage.ApplyArt(floorMap, wallMap, gridObject.transform.Find("Ground Detail").GetComponent<Tilemap>(),
                PrisonYardPassage.LaundryGate);
            PrisonWallVisuals.Build(wallMap, PrisonYardPassage.FenceArt(PrisonYardPassage.LaundryGate));
            PrisonGateMounts.Apply(2);
            PrisonWayfinding.DressLaundryRoute();
            LevelPropDressing.Add("Level02_DiningLaundry");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Built Level 02 with cafeteria, engineering power switch, revealed chest, laundry key, security cameras, hiding cart, patrols, checkpoints, and yard gate.");
        }

        private static GuardBrain[] BuildCafeteriaAndLaundry(LevelSession session,
            CampaignTransitionService transition, AnimatorController guardController, out ChestPowerReveal chestReveal)
        {
            var tableFootprint = new Vector2(2.65f, 0.9f);
            MakeLevelProp("Cafeteria Table A", "dining_table", new Vector2(7f, 9.5f), tableFootprint);
            MakeLevelProp("Cafeteria Table B", "dining_table", new Vector2(11.5f, 9.5f), tableFootprint);
            MakeLevelProp("Cafeteria Table C", "dining_table", new Vector2(16f, 9.5f), tableFootprint);
            var storageLocker = MakeProp("Cafeteria Storage Locker", "locker_closed", new Vector2(4f, 11.4f), true);
            AddHidingSpot(storageLocker, "cafeteria-locker", new Vector2(4f, 10.55f),
                new[] { SpriteAt(PropPath("locker_closed")), SpriteAt(PropPath("locker_open")) });

            MakeLevelProp("Laundry Washer West", "washer", new Vector2(25.3f, 12.3f), new Vector2(1.1f, 0.6f));
            MakeLevelProp("Folded Linen Shelf", "linen_shelf", new Vector2(27.85f, 12.3f), new Vector2(1.55f, 0.6f));
            MakeLevelProp("Laundry Washer East", "washer", new Vector2(30.4f, 12.3f), new Vector2(1.1f, 0.6f));
            LayThreshold("Engineering Hall Threshold", new Vector2(10.5f, 15.5f), 5);
            LayThreshold("Laundry Threshold", new Vector2(22.25f, 8f), 4, vertical: true);

            var chestRoot = MakeProp("Power Revealed Chest", "chest_00", new Vector2(10.5f, 5.5f), false);
            var chestCollider = chestRoot.AddComponent<CircleCollider2D>();
            chestCollider.isTrigger = true;
            chestCollider.radius = 0.6f;
            var chest = chestRoot.AddComponent<AnimatedQuestChest>();
            Set(chest, "persistentId", "laundry-yard-key-chest");
            Set(chest, "objectiveId", "yard_gate_key_found");
            Set(chest, "prompt", "Mở hòm bằng chìa khóa giặt");
            Set(chest, "session", session);
            Set(chest, "spriteRenderer", chestRoot.GetComponent<SpriteRenderer>());
            SetArray(chest, "openFrames", LoadPropFrames("chest_"));
            var recess = MakeLevelProp("Cafeteria Storage Recess", "chest_recess", new Vector2(10.5f, 5.38f),
                new Vector2(2.05f, 0.86f));
            // The front lip leaves room to reach the chest without offering a path through its base.
            recess.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.57f);
            Set(recess.GetComponent<YSortRenderer>(), "orderOffset", -16);
            recess.GetComponent<SpriteRenderer>().sortingOrder = YSortRenderer.SortingOrderForY(5.38f, 100, -16);
            var lockedChest = MakeProp("Chest Behind Locked Recess", "chest_00", chestRoot.transform.position, false);
            lockedChest.GetComponent<SpriteRenderer>().color = new Color(0.37f, 0.44f, 0.56f);
            var recessLight = MakePracticalLight("Unlocked Recess Indicator", new Vector2(11.14f, 6.48f), 0.49f,
                0.8f, new Color(0.43f, 0.94f, 0.77f));
            recessLight.gameObject.SetActive(false);
            chestReveal = recess.AddComponent<ChestPowerReveal>();
            SetArray(chestReveal, "objectsRevealedWhenUnpowered", new[] { chestRoot });
            SetArray(chestReveal, "objectsHiddenWhenUnpowered", new[] { lockedChest });
            Set(chestReveal, "revealIndicator", recessLight.gameObject);

            var laundryCart = MakeProp("Laundry Hiding Cart", "laundry_cart_00", new Vector2(29.5f, 8.7f), true);
            laundryCart.GetComponent<BoxCollider2D>().size = new Vector2(1.65f, 0.7f);
            AddHidingSpot(laundryCart, "laundry-cart-hide", new Vector2(29.5f, 7.72f), LoadPropFrames("laundry_cart_"));
            var laundryKey = MakeIconObject("Laundry Chest Key", SpriteAt(Root + "/Art/UI/Icons/brass_key.png"), new Vector2(27f, 5f));
            AddQuestPickup(laundryKey, "laundry-chest-key", "laundry_chest_key", "laundry_chest_key_found", "Nhặt chìa khóa hòm");

            AddSupportPickup(MakeIconObject("Cafeteria Stone", SpriteAt(Root + "/Art/UI/Icons/stone.png"), new Vector2(5f, 5f)), "cafeteria-stone", "stone");
            AddSupportPickup(MakeIconObject("Laundry Tin Can", SpriteAt(Root + "/Art/UI/Icons/tin_can.png"), new Vector2(34f, 4f)), "laundry-tin-can", "tin_can");

            MakeGate("Yard Gate - Key Required", YardGatePosition, session);
            var exit = new GameObject("Exit Passage - Level 03 Yard");
            exit.layer = LayerMask.NameToLayer("Interactable");
            exit.transform.position = YardExitPosition;
            var exitCollider = exit.AddComponent<BoxCollider2D>();
            exitCollider.isTrigger = true;
            exitCollider.size = new Vector2(0.8f, 3.2f);
            var exitTrigger = exit.AddComponent<CampaignExitTrigger>();
            Set(exitTrigger, "transitionService", transition);

            var obstacleMask = (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding"));
            // The yard watch paces up and down beside the laundry key, standing 1.5 s at each end: slip past while he
            // waits facing the south wall.
            var yardWatch = CreateGuard("Yard Watch", new Vector2(25.2f, 2.4f),
                new[] { new Vector2(25.2f, 2.4f), new Vector2(25.2f, 4.4f) }, obstacleMask, guardController);
            Set(yardWatch, "waypointPauseSeconds", 1.5f);
            Set(yardWatch, "visionRange", 3f);
            var laundryGuard = CreateGuard("Laundry Guard", new Vector2(25f, 5.5f),
                new[] { new Vector2(24f, 5.5f), new Vector2(32.5f, 5.5f), new Vector2(32.5f, 11.5f), new Vector2(24f, 11.5f) },
                obstacleMask, guardController);
            Set(laundryGuard, "visionRange", 3.5f);
            var guards = new[]
            {
                CreateGuard("Cafeteria Guard", new Vector2(14f, 8f), new[] { new Vector2(14f, 4.2f), new Vector2(14f, 11.2f) }, obstacleMask, guardController),
                laundryGuard,
                yardWatch
            };
            var sign = MakeLevelProp("Yard Exit Sign", "yard_exit_sign", new Vector2(36.25f, 14.35f));
            sign.GetComponent<YSortRenderer>().enabled = false;
            var marker = sign.GetComponent<SpriteRenderer>();
            marker.sortingLayerName = "Ground";
            marker.sortingOrder = 28;
            return guards;
        }

        private static void BuildEnvironmentDressing()
        {
            var dressing = new GameObject("Level 02 Room Dressing").transform;

            Place("Cafeteria Serving Counter", "serving_counter", 6.5f, 12.15f, 2.2f, 0.7f);
            Place("Cafeteria Tray Return", "tray_return", 16.6f, 12.35f, 1.25f, 0.65f);

            Place("Engineering West Boiler", "utility_boiler", 3.65f, 25.35f, 1.25f, 0.8f);
            Place("Engineering East Boiler", "utility_boiler", 5.55f, 25.35f, 1.25f, 0.8f);
            Place("Engineering Boiler Connector", "boiler_connector", 4.6f, 27.23f);
            Place("Engineering Service Bench", "maintenance_bench", 9.55f, 25.65f, 2.05f, 0.75f);
            Place("Engineering Intake Bench", "maintenance_bench", 3.45f, 18.45f, 2.05f, 0.75f);

            Place("Laundry Folding Table", "folding_table", 29.2f, 3.0f, 2.05f, 0.75f);
            Place("Laundry Detergent Cabinet", "detergent_cabinet", 34.8f, 8.75f, 1.45f, 0.65f);

            void Place(string name, string sprite, float x, float y, float width = 0f, float depth = 0f)
            {
                var prop = MakeLevelProp(name, sprite, new Vector2(x, y), new Vector2(width, depth));
                prop.transform.SetParent(dressing, true);
                prop.GetComponent<SpriteRenderer>().sortingOrder = YSortRenderer.SortingOrderForY(y, 100);
            }
        }

        private static void BuildPowerAndCameras(LevelSession session, GameObject player, ChestPowerReveal chestReveal)
        {
            var obstacleMask = (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding"));
            var mainLightObject = new GameObject("Cafeteria Power Light", typeof(Light2D));
            mainLightObject.transform.position = new Vector3(12f, 7.5f, 0f);
            var roomLight = mainLightObject.GetComponent<Light2D>();
            roomLight.lightType = Light2D.LightType.Point;
            roomLight.intensity = 0.85f;
            roomLight.pointLightOuterRadius = 8f;
            roomLight.color = new Color(1f, 0.83f, 0.52f);
            var lightConsumer = mainLightObject.AddComponent<LightPowerConsumer>();
            Set(lightConsumer, "targetLight", roomLight);

            var cabinet = MakeLevelProp("Engineering Power Cabinet", "power_cabinet", new Vector2(5.25f, 21.2f),
                new Vector2(2.05f, 0.65f));
            var breaker = new GameObject("Engineering Main Breaker");
            breaker.transform.position = new Vector2(5f, 21f);
            breaker.layer = LayerMask.NameToLayer("Interactable");
            var powerTrigger = breaker.AddComponent<CircleCollider2D>();
            powerTrigger.isTrigger = true;
            powerTrigger.radius = 0.58f;
            const string breakerTheme = LevelKit.EarlyPrisonBreakerTheme;
            var poweredSprite = SpriteAt(LevelKit.PropPath(breakerTheme, "breaker_00"));
            var unpoweredSprite = SpriteAt(LevelKit.PropPath(breakerTheme, "breaker_03"));
            var face = MakeProp("Breaker Face", poweredSprite, new Vector2(4.84f, 22.68f), Vector2.zero);
            face.transform.SetParent(breaker.transform, true);
            face.transform.localScale = Vector3.one * 0.875f;
            var powerFace = face.GetComponent<SpriteRenderer>();
            powerFace.sortingOrder = 2;
            // Account for the face's higher pivot so it sorts just ahead of the cabinet.
            Set(face.GetComponent<YSortRenderer>(), "orderOffset", 150);
            cabinet.GetComponent<SpriteRenderer>().color = new Color(0.83f, 0.91f, 1f);
            var breakerVisual = breaker.AddComponent<PowerSwitchVisual>();
            Set(breakerVisual, "spriteRenderer", powerFace);
            Set(breakerVisual, "poweredSprite", poweredSprite);
            Set(breakerVisual, "unpoweredSprite", unpoweredSprite);
            LevelKit.ConfigurePrisonBreakerFrames(breakerVisual, breakerTheme);
            var powerSwitch = breaker.AddComponent<PowerSwitchInteractable>();
            Set(powerSwitch, "persistentId", "engineering-breaker");
            Set(powerSwitch, "objectiveId", "power_cut");
            Set(powerSwitch, "prompt", "Gạt cần điện");
            Set(powerSwitch, "session", session);
            SetArray(powerSwitch, "linkedConsumers", new MonoBehaviour[] { breakerVisual, lightConsumer, chestReveal });
            Set(powerSwitch, "baselinePowered", true);

            var stealth = player.GetComponent<PlayerStealthState>();
            var cameraA = CreateSecurityCamera("Cafeteria Security Camera", new Vector2(13.5f, 14.03f), obstacleMask, stealth);
            var cameraB = CreateSecurityCamera("Laundry Security Camera", new Vector2(33.5f, 14.03f), obstacleMask, stealth);
            Set(cameraB, "detectionRange", 3f);
            var cameraBreaker = MakeProp("Security Camera Cutoff", poweredSprite, new Vector2(32f, 3.5f), Vector2.zero);
            cameraBreaker.layer = LayerMask.NameToLayer("Interactable");
            var cameraTrigger = cameraBreaker.AddComponent<CircleCollider2D>();
            cameraTrigger.isTrigger = true;
            cameraTrigger.radius = 0.55f;
            var cameraBreakerVisual = cameraBreaker.AddComponent<PowerSwitchVisual>();
            BuildCameraCutoffHousing(cameraBreaker, cameraBreakerVisual);
            Set(cameraBreakerVisual, "poweredSprite", poweredSprite);
            Set(cameraBreakerVisual, "unpoweredSprite", unpoweredSprite);
            LevelKit.ConfigurePrisonBreakerFrames(cameraBreakerVisual, breakerTheme);
            var cameraSwitch = cameraBreaker.AddComponent<PowerSwitchInteractable>();
            Set(cameraSwitch, "persistentId", "camera-cutoff");
            Set(cameraSwitch, "prompt", "Ngắt camera an ninh");
            Set(cameraSwitch, "session", session);
            SetArray(cameraSwitch, "linkedConsumers", new MonoBehaviour[] { cameraBreakerVisual, cameraA, cameraB });
            Set(cameraSwitch, "baselinePowered", true);
        }

        private static void BuildCameraCutoffHousing(GameObject breaker, PowerSwitchVisual visual)
        {
            var housing = breaker.GetComponent<SpriteRenderer>();
            var face = MakeProp("Camera Switch Face", housing.sprite, breaker.transform.position, Vector2.zero);
            face.transform.SetParent(breaker.transform, false);
            face.transform.localPosition = new Vector3(-0.16f, 0.65f, 0f);
            face.transform.localScale = Vector3.one * 0.6f;
            Set(face.GetComponent<YSortRenderer>(), "orderOffset", 67);
            var faceRenderer = face.GetComponent<SpriteRenderer>();
            faceRenderer.sortingOrder = YSortRenderer.SortingOrderForY(face.transform.position.y, 100, 67);
            Set(visual, "spriteRenderer", faceRenderer);

            housing.sprite = LevelSprite("camera_cutoff_housing");
            housing.sortingOrder = YSortRenderer.SortingOrderForY(breaker.transform.position.y, 100);
            var baseCollider = breaker.AddComponent<BoxCollider2D>();
            baseCollider.size = new Vector2(1.15f, 0.46f);
            baseCollider.offset = new Vector2(0f, 0.28f);
        }

        private static SecurityCamera CreateSecurityCamera(string name, Vector2 position,
            LayerMask obstacleMask, PlayerStealthState player)
        {
            var camera = LevelKit.SecurityCameraAt(name, position, 180f, obstacleMask, player);
            camera.GetComponent<SpriteRenderer>().enabled = false;
            var mount = MakeLevelProp(name + " Fixed Mount", "camera_mount", position);
            var mountRenderer = mount.GetComponent<SpriteRenderer>();
            mountRenderer.sortingOrder = -15;
            mountRenderer.flipY = true;
            mount.GetComponent<YSortRenderer>().enabled = false;
            var head = new GameObject("Camera Head").AddComponent<SpriteRenderer>();
            ConfigureSecurityCameraRig(camera, mount.transform, head);
            var status = MakePracticalLight(name + " Status Light", position, 0.24f, 0.48f, new Color(0.9f, 0.44f, 0.18f));
            status.transform.SetParent(camera.transform, false);
            status.transform.localPosition = Vector3.zero;
            Set(camera, "statusLight", status);
            return camera;
        }

        internal static void ConfigureSecurityCameraRig(SecurityCamera camera, Transform mount, SpriteRenderer head)
        {
            camera.transform.SetParent(mount, true);
            head.gameObject.name = "Camera Head";
            head.transform.SetParent(mount, false);
            head.transform.localPosition = new Vector3(-0.15f, -0.47f, 0f);
            head.transform.localRotation = Quaternion.identity;
            head.transform.localScale = Vector3.one * 0.72f;
            head.sortingLayerName = "Actors";
            head.sortingOrder = 100;

            head.sprite = LevelSprite("camera_head");
            Set(camera, "sweepArcDegrees", 90f);
            // The lens center is 13.5 pixels left and 2 pixels above the head pivot.
            // Project the wall-mounted lens onto the room floor in front of the wall foot.
            camera.ConfigureSweepVisual(head.transform, new Vector2(-13.5f, 2f) / 32f, 33f, Vector2.down * .5f);
        }

        private static LevelObjectiveSet PrepareObjectives()
        {
            var set = AssetDatabase.LoadAssetAtPath<LevelObjectiveSet>(ObjectivePath);
            if (set == null) throw new System.InvalidOperationException("Missing Level02_Objectives.asset.");
            set.levelId = "prison-02";
            if (set.steps == null || set.steps.Length != 4) throw new System.InvalidOperationException("Level 02 objective chain must contain four steps.");
            set.steps[0].description = "Tắt điện ở phòng kỹ thuật";
            set.steps[1].description = "Tìm chìa khóa hòm trong phòng giặt";
            set.steps[2].description = "Mở hòm lấy chìa khóa cổng sân";
            set.steps[2].completedMessage = "Đã lấy chìa cổng sân. Qua phòng giặt, men tường phải tới cổng.";
            set.steps[3].description = "Qua phòng giặt, mở cổng sân";
            EditorUtility.SetDirty(set);
            return set;
        }

        private static HashSet<Vector3Int> BuildFloor(Tilemap map, Tile clean, Tile scuffed, Tile damp, Tile drain, Tile warning)
        {
            var cells = new HashSet<Vector3Int>();
            AddRoom(2, 2, 18, 13);
            AddRoom(18, 6, 22, 9);
            AddRoom(22, 2, 36, 13);
            AddRoom(8, 13, 12, 16);
            AddRoom(2, 16, 12, 27);
            // A three-tile opening in the dividing wall matches the sliding gate.
            AddRoom(36, 12, 37, 14);
            AddRoom(38, 12, 43, 14);
            var concrete = AssetDatabase.LoadAssetAtPath<Tile>(Root + "/Tiles/City/concrete.asset");
            var wornConcrete = AssetDatabase.LoadAssetAtPath<Tile>(Root + "/Tiles/City/concrete_cracked.asset");
            foreach (var cell in cells)
            {
                var x = cell.x;
                var y = cell.y;
                var tile = ((x * 11 + y * 5) % 13 == 0) ? scuffed : clean;
                if (x >= 22 && x <= 36 && (y <= 6 || x <= 23 && y <= 9)) tile = damp;
                if (x >= 8 && x <= 12 && y >= 13 && y <= 15) tile = scuffed;
                if ((x == 25 || x == 34) && y == 7) tile = drain;
                if (x == 5 && y == 20) tile = warning;
                if (x >= 38) tile = (x + y * 3) % 11 == 0 ? wornConcrete : concrete;
                map.SetTile(cell, tile);
            }
            map.CompressBounds();
            return cells;

            void AddRoom(int left, int bottom, int right, int top)
            {
                for (var y = bottom; y <= top; y++)
                    for (var x = left; x <= right; x++)
                        cells.Add(new Vector3Int(x, y, 0));
            }
        }

        private static void BuildWestIntake(Tilemap walls, Tilemap floor)
        {
            // Replace the west perimeter tiles with a real shutter opening and its closed rear door.
            for (var y = 5; y <= 7; y++) walls.SetTile(new Vector3Int(1, y, 0), null);
            var thresholdTile = GetTile("floor_warning");
            for (var y = 5; y <= 7; y++) floor.SetTile(new Vector3Int(2, y, 0), thresholdTile);
            LayThreshold("West Intake Threshold", new Vector2(2.1f, 6.5f), 3, vertical: true);
            var shutter = new GameObject("West Intake Rear Shutter", typeof(SpriteRenderer), typeof(BoxCollider2D));
            shutter.layer = LayerMask.NameToLayer("Vision");
            shutter.transform.position = new Vector2(1.5f, 6.5f);
            var shutterRenderer = shutter.GetComponent<SpriteRenderer>();
            shutterRenderer.sprite = SpriteAt(Root + "/Art/Environment/Prison/Props/prison_exit_shutter_00.png");
            shutterRenderer.sortingLayerName = "Props";
            shutterRenderer.sortingOrder = -490;
            var shutterCollider = shutter.GetComponent<BoxCollider2D>();
            shutterCollider.size = new Vector2(0.75f, 3.2f);
            var intakeThreshold = GetTile("floor_warning");
            for (var y = 5; y <= 7; y++) floor.SetTile(new Vector3Int(1, y, 0), intakeThreshold);

            floor.SetTile(new Vector3Int(8, 14, 0), thresholdTile);
            floor.SetTile(new Vector3Int(12, 14, 0), thresholdTile);
            var laundryDrain = GetTile("floor_drain");
            floor.SetTile(new Vector3Int(28, 9, 0), laundryDrain);
            floor.SetTile(new Vector3Int(31, 9, 0), laundryDrain);
            LayThreshold("Yard Service Track", new Vector2(34.3f, 13.1f), 4, vertical: true);

            var linenBundle = SpriteAt(Root + "/Art/Environment/Prison/Props/Dressing/laundry_bundle.png");
            MakeProp("Laundry Bundle West", linenBundle, new Vector2(23.1f, 11.3f), Vector2.zero);
            MakeProp("Laundry Bundle East", linenBundle, new Vector2(32.6f, 11.2f), Vector2.zero);
        }

        private static GameObject MakeProp(string name, string spriteName, Vector2 position, bool collider)
        {
            return MakeProp(name, SpriteAt(PropPath(spriteName)), position, collider ? new Vector2(0.8f, 0.65f) : Vector2.zero);
        }

        private static GameObject MakeLevelProp(string name, string spriteName, Vector2 position, Vector2 footprint = default)
        {
            return MakeProp(name, LevelSprite(spriteName), position, footprint);
        }

        private static Sprite LevelSprite(string name)
        {
            var sprite = SpriteAt(LevelProps + name + ".png");
            if (sprite == null) throw new System.InvalidOperationException("Missing Level 02 prop: " + name);
            return sprite;
        }

        private static GameObject MakeProp(string name, Sprite sprite, Vector2 position, Vector2 footprint)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            if (footprint != Vector2.zero)
            {
                go.layer = LayerMask.NameToLayer("Vision");
                var solid = go.AddComponent<BoxCollider2D>();
                solid.size = footprint;
                solid.offset = Vector2.up * (footprint.y * 0.5f);
            }
            return go;
        }

        private static void LayThreshold(string name, Vector2 center, int tileCount, bool vertical = false)
        {
            var root = new GameObject(name);
            root.transform.position = center;
            var sprite = LevelSprite("lintel_strip");
            for (var i = 0; i < tileCount; i++)
            {
                var strip = new GameObject("Metal threshold segment", typeof(SpriteRenderer));
                strip.transform.SetParent(root.transform, false);
                var offset = i - (tileCount - 1) * 0.5f;
                strip.transform.localPosition = (vertical ? Vector3.up : Vector3.right) * offset;
                if (vertical) strip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var renderer = strip.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingLayerName = "Ground";
                renderer.sortingOrder = 20;
            }
        }

        private static Light2D MakePracticalLight(string name, Vector2 position, float range, float intensity, Color color)
        {
            var go = new GameObject(name, typeof(Light2D));
            go.transform.position = position;
            var light = go.GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightOuterRadius = range;
            light.intensity = intensity;
            light.color = color;
            return light;
        }

        private static GameObject MakeIconObject(string name, Sprite sprite, Vector2 position)
        {
            if (sprite == null) throw new System.InvalidOperationException("Missing icon for " + name);
            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Interactable");
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.radius = 0.35f;
            trigger.isTrigger = true;
            return go;
        }

        private static void AddQuestPickup(GameObject go, string stableId, string itemId, string objectiveId, string prompt)
        {
            var pickup = go.AddComponent<QuestPickup>();
            Set(pickup, "persistentId", stableId);
            Set(pickup, "itemId", itemId);
            Set(pickup, "objectiveId", objectiveId);
            Set(pickup, "prompt", prompt);
        }

        private static void AddSupportPickup(GameObject go, string stableId, string itemId)
        {
            var pickup = go.AddComponent<SupportItemPickup>();
            Set(pickup, "persistentId", stableId);
            Set(pickup, "itemId", itemId);
            Set(pickup, "prompt", "Nhặt " + (itemId == "stone" ? "hòn đá" : "lon rỗng"));
        }

        private static void AddHidingSpot(GameObject go, string stableId, Vector2 exitPosition, Sprite[] transitionFrames)
        {
            go.layer = LayerMask.NameToLayer("Hiding");
            var hiding = go.AddComponent<HidingSpot>();
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 1f);
            var exit = new GameObject("Safe Hiding Exit");
            exit.transform.SetParent(go.transform, false);
            exit.transform.position = exitPosition;
            var serialized = new SerializedObject(hiding);
            serialized.FindProperty("persistentId").stringValue = stableId;
            serialized.FindProperty("exitPoint").objectReferenceValue = exit.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetArray(hiding, "transitionFrames", transitionFrames);
        }

        private static GateInteractable MakeGate(string name, Vector2 position, LevelSession session)
        {
            var frames = new[]
            {
                LevelSprite("yard_gate_00"), LevelSprite("yard_gate_01"),
                LevelSprite("yard_gate_02"), LevelSprite("yard_gate_03")
            };
            var go = MakeProp(name, frames[0], position, new Vector2(0.78f, 4.35f));
            var renderer = go.GetComponent<SpriteRenderer>();
            go.GetComponent<YSortRenderer>().enabled = false;
            renderer.sortingLayerName = "Props";
            renderer.sortingOrder = -490;
            var collider = go.GetComponent<BoxCollider2D>();
            collider.offset = Vector2.zero;
            var gate = go.AddComponent<GateInteractable>();
            Set(gate, "persistentId", "prison-02-yard-gate");
            Set(gate, "objectiveId", "yard_gate_opened");
            Set(gate, "prompt", "Dùng chìa khóa mở cổng sân");
            Set(gate, "lockedMessage", "Cần chìa khóa cổng sân trong hòm nhà ăn.");
            Set(gate, "spriteRenderer", renderer);
            Set(gate, "gateCollider", collider);
            Set(gate, "session", session);
            SetArray(gate, "openFrames", frames);
            return gate;
        }

        private static GuardBrain CreateGuard(string name, Vector2 position, Vector2[] route, int obstacleMask, AnimatorController controller)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Guard");
            var spritePath = Root + "/Art/Characters/Guard/idle/idle.png";
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = FindSprite(spritePath, "idle_S_00");
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.48f, 0.62f);
            capsule.offset = new Vector2(0f, 0.32f);
            var brain = go.AddComponent<GuardBrain>();
            var vision = new GameObject("Vision and detection indicator", typeof(MeshFilter), typeof(MeshRenderer));
            vision.transform.SetParent(go.transform, false);
            vision.layer = LayerMask.NameToLayer("Ignore Raycast");
            var indicator = vision.AddComponent<GuardVisionIndicator>();
            indicator.SetObstacleMask(obstacleMask);
            var points = new Transform[route.Length];
            for (var i = 0; i < route.Length; i++)
            {
                var point = new GameObject(name + " Patrol " + i);
                point.transform.position = route[i];
                points[i] = point.transform;
            }
            var serialized = new SerializedObject(brain);
            serialized.FindProperty("patrolPoints").arraySize = points.Length;
            for (var i = 0; i < points.Length; i++) serialized.FindProperty("patrolPoints").GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            serialized.FindProperty("lineOfSightObstacles").intValue = obstacleMask;
            serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serialized.FindProperty("animator").objectReferenceValue = animator;
            serialized.FindProperty("visionIndicator").objectReferenceValue = indicator;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return brain;
        }

        private static CheckpointAnchor MakeCheckpoint(string id, Transform safeSpawn, Vector2 position)
        {
            var go = new GameObject("Checkpoint - " + id);
            go.transform.position = position;
            if (safeSpawn == null)
            {
                safeSpawn = new GameObject("Safe Spawn - " + id).transform;
                safeSpawn.position = position;
            }
            var anchor = go.AddComponent<CheckpointAnchor>();
            Set(anchor, "checkpointId", id);
            Set(anchor, "safeSpawn", safeSpawn);
            return anchor;
        }

        private static Tile GetTile(string name, bool solid = false)
        {
            var tilePath = TileRoot + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile != null) return tile;
            var sprite = SpriteAt(Root + "/Art/Environment/Prison/Tiles/" + name + ".png");
            if (sprite == null) throw new System.InvalidOperationException("Missing prison tile sprite: " + name);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, tilePath);
            return tile;
        }

        private static Sprite[] LoadPropFrames(string prefix)
        {
            var frames = new List<Sprite>();
            for (var i = 0; i < 4; i++)
            {
                var sprite = SpriteAt(PropPath(prefix + i.ToString("00")));
                if (sprite == null) throw new System.InvalidOperationException("Missing generated prop frame: " + prefix + i.ToString("00"));
                frames.Add(sprite);
            }
            return frames.ToArray();
        }

        private static string PropPath(string name) => Root + "/Art/Environment/Prison/Props/" + name + ".png";

        private static Sprite SpriteAt(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path))
                if (item is Sprite loaded) return loaded;
            return null;
        }

        private static Sprite FindSprite(string path, string name)
        {
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path))
                if (item is Sprite sprite && sprite.name == name) return sprite;
            throw new System.InvalidOperationException("Missing directional guard sprite " + name + " at " + path);
        }

        private static void EnsureBuildScene(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var scene in scenes)
                if (scene.path == path && scene.enabled) return;
            scenes.RemoveAll(scene => scene.path == path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void Set(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new System.InvalidOperationException("Missing serialized field " + property + " on " + target.GetType().Name);
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, string value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new System.InvalidOperationException("Missing serialized field " + property + " on " + target.GetType().Name);
            field.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new System.InvalidOperationException("Missing serialized field " + property + " on " + target.GetType().Name);
            field.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new System.InvalidOperationException("Missing serialized field " + property + " on " + target.GetType().Name);
            field.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string property, bool value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new System.InvalidOperationException("Missing serialized field " + property + " on " + target.GetType().Name);
            field.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(Object target, string property, T[] values) where T : Object
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(property);
            if (array == null) throw new System.InvalidOperationException("Missing serialized array " + property + " on " + target.GetType().Name);
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCheckpoints(ObjectiveCheckpointRelay relay, ObjectiveCheckpoint[] values)
        {
            var serialized = new SerializedObject(relay);
            var array = serialized.FindProperty("checkpoints");
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).FindPropertyRelative("objectiveId").stringValue = values[i].objectiveId;
                array.GetArrayElementAtIndex(i).FindPropertyRelative("checkpointId").stringValue = values[i].checkpointId;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

    }
}
