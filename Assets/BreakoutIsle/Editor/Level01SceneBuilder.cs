using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;
using UnityEditor.Animations;

namespace BreakoutIsle.Editor
{
    public static class Level01SceneBuilder
    {
        public static string LastTileReport = string.Empty;
        private const string Root = "Assets/BreakoutIsle";
        private const string ScenePath = Root + "/Scenes/Level01_Prison.unity";
        private const string TileRoot = Root + "/Tiles/Prison";
        private const string ObjectivePath = Root + "/Data/Level01_Objectives.asset";
        private const string CampaignPath = Root + "/Data/CampaignLevel01.asset";
        private const string Props = Root + "/Art/Environment/Prison/Props/";
        private const string Level01Props = Props + "Level01/";
        private const int VentEntryX = 7;
        private const int VentOutletX = 18;
        private const int VentBendY = 11;
        private const int VentPortalTiles = 2;
        private const float VentClearWidth = 1.5f;
        private const int ExitGateX = 37;
        // Keep the cross-level service passage short so the shutter reads as the threshold.
        internal const int ExitTunnelEndX = 44;
        internal static readonly Vector2 ExitTriggerPosition = new Vector2(43f, 13.5f);

        [MenuItem("Breakout Isle/Scenes/Build Level 01 Prison")]
        public static void Build()
        {
            EnsureFolder(Root + "/Tiles");
            EnsureFolder(TileRoot);
            EnsureFolder(Root + "/Data");
            GetTile("floor_clean");
            GetTile("floor_cracked");
            GetTile("floor_dark");
            GetTile("floor_drain");
            GetTile("floor_warning");
            GetTile("wall_clean", true);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorClean = GetTile("floor_clean");
            var floorCracked = GetTile("floor_cracked");
            var floorDark = GetTile("floor_dark");
            var floorDrain = GetTile("floor_drain");
            var floorWarning = GetTile("floor_warning");
            var officeThreshold = GetTile("floor_office_threshold");
            var wall = GetTile("wall_clean", true);
            var cellDividerTile = GetTile("boundary_right", true);
            var globalLight = new GameObject("Global 2D Light", typeof(Light2D)).GetComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = Color.white;
            var gridObject = new GameObject("Prison Tile Grid", typeof(Grid));
            var grid = gridObject.GetComponent<Grid>();
            grid.cellSize = Vector3.one;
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
            var walkable = new HashSet<Vector3Int>();
            for (var y = 1; y <= 22; y++)
            for (var x = 1; x < ExitTunnelEndX; x++)
            {
                if (!IsFloor(x, y) || IsCellDivider(x, y)) continue;
                var p = new Vector3Int(x, y, 0);
                walkable.Add(p);
                var tile = floorClean;
                if ((x * 13 + y * 7) % 17 == 0) tile = floorCracked;
                if (x >= 9 && x <= 17 && y >= 2 && y <= 5) tile = floorDark;
                if (x >= 10 && x <= 11 && y >= 6 && y <= 7) tile = floorDark;
                if (x == 11 && y == 8 || x == 18 && y == 8) tile = floorDrain;
                if (x == 27 && y == 12) tile = floorWarning;
                if (x == 36 && y == 13) tile = floorWarning;
                if (x >= 23 && x <= 26 && y == 10) tile = officeThreshold;
                var inDuct = IsVentFloor(x, y);
                floorMap.SetTile(p, inDuct ? floorDark : tile);
                if (inDuct)
                {
                    floorMap.SetTileFlags(p, TileFlags.None);
                    floorMap.SetColor(p, new Color(0.39f, 0.52f, 0.64f));
                }
                else if (x >= ExitGateX)
                {
                    var depth = Mathf.InverseLerp(ExitGateX, ExitTunnelEndX - 1, x);
                    floorMap.SetTileFlags(p, TileFlags.None);
                    floorMap.SetColor(p, Color.Lerp(Color.white, new Color(0.59f, 0.65f, 0.73f), depth));
                }
            }

            LastTileReport = $"cells={walkable.Count}, renderedCells={floorMap.GetUsedTilesCount()}, tilePresent={floorClean != null}, spritePresent={(floorClean != null && floorClean.sprite != null)}";
            Debug.Log("Level01 tile fill: " + LastTileReport);

            foreach (var p in walkable)
            foreach (var offset in Cardinal)
            {
                var neighbour = p + offset;
                if (!walkable.Contains(neighbour) && neighbour.x >= 0 && neighbour.x <= ExitTunnelEndX && neighbour.y >= 0 && neighbour.y <= 23)
                    wallMap.SetTile(neighbour, wall);
            }
            for (var y = 2; y <= 9; y++)
            {
                if (IsCellDivider(9, y))
                    wallMap.SetTile(new Vector3Int(9, y, 0), cellDividerTile);
            }
            PrisonMapEdges.Apply(wallMap, walkable.Contains, wall);
            var dividerCell = wallMap.GetTile(new Vector3Int(9, 6, 0));
            LastTileReport += ", dividerTile=" + (cellDividerTile == null ? "NULL" : cellDividerTile.name) + ", dividerCell=" + (dividerCell == null ? "NULL" : dividerCell.name);
            Debug.Log("Level01 divider fill: " + LastTileReport);
            floorMap.RefreshAllTiles();
            wallMap.RefreshAllTiles();
            EditorUtility.SetDirty(floorMap);
            EditorUtility.SetDirty(wallMap);

            var objectives = CreateObjectives();
            RookLocomotionBuilder.Build();
            var guardController = GuardAnimationBuilder.Build();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/RookPlayer.prefab");
            if (playerPrefab == null) throw new System.InvalidOperationException("Build Rook locomotion prefab first.");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.name = "Rook - Player";
            player.transform.position = new Vector3(4.5f, 4.5f, 0);
            if (player.GetComponent<PlayerStealthState>() == null) player.AddComponent<PlayerStealthState>();
            if (player.GetComponent<PlayerStealthZone>() == null) player.AddComponent<PlayerStealthZone>();
            if (player.GetComponent<PlayerMovementModifiers>() == null) player.AddComponent<PlayerMovementModifiers>();
            var sessionObject = new GameObject("Level Session");
            var session = sessionObject.AddComponent<LevelSession>();
            var sessionSerialized = new SerializedObject(session);
            sessionSerialized.FindProperty("objectives").objectReferenceValue = objectives;
            sessionSerialized.ApplyModifiedPropertiesWithoutUndo();
            var interactor = player.AddComponent<PlayerInteractor>();
            var interactorSerialized = new SerializedObject(interactor);
            interactorSerialized.FindProperty("session").objectReferenceValue = session;
            interactorSerialized.FindProperty("interactionMask").intValue = ~0;
            interactorSerialized.ApplyModifiedPropertiesWithoutUndo();
            var actionAnimator = player.GetComponent<PlayerActionAnimator>();
            if (actionAnimator == null) throw new System.InvalidOperationException("Rook player action animator prefab was not rebuilt.");

            var safeSpawn = new GameObject("Safe Spawn - Cell");
            safeSpawn.transform.position = player.transform.position;
            var anchors = new[]
            {
                MakeCheckpoint("cell-start", safeSpawn.transform, player.transform.position),
                MakeCheckpoint("after-vent", null, new Vector2(VentOutletX + VentPortalTiles * 0.5f, VentBendY - 0.3f)),
                MakeCheckpoint("after-keycard", null, new Vector2(25f, 16f))
            };
            var coordinator = sessionObject.AddComponent<CheckpointSaveCoordinator>();
            var coordinatorSerialized = new SerializedObject(coordinator);
            coordinatorSerialized.FindProperty("levelId").stringValue = "prison-01";
            coordinatorSerialized.FindProperty("initialCheckpointId").stringValue = "cell-start";
            coordinatorSerialized.FindProperty("session").objectReferenceValue = session;
            coordinatorSerialized.FindProperty("playerAdapterComponent").objectReferenceValue = player.GetComponent<PlayerMotor>();
            coordinatorSerialized.FindProperty("checkpointAnchors").arraySize = anchors.Length;
            for (var i = 0; i < anchors.Length; i++)
                coordinatorSerialized.FindProperty("checkpointAnchors").GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];
            coordinatorSerialized.ApplyModifiedPropertiesWithoutUndo();
            var campaignLevel = AssetDatabase.LoadAssetAtPath<CampaignLevelDefinition>(CampaignPath);
            if (campaignLevel == null) throw new System.InvalidOperationException("Missing CampaignLevel01 definition.");
            var campaignTransition = sessionObject.AddComponent<CampaignTransitionService>();
            var campaignSerialized = new SerializedObject(campaignTransition);
            campaignSerialized.FindProperty("session").objectReferenceValue = session;
            campaignSerialized.FindProperty("saveCoordinator").objectReferenceValue = coordinator;
            campaignSerialized.FindProperty("currentLevel").objectReferenceValue = campaignLevel;
            campaignSerialized.ApplyModifiedPropertiesWithoutUndo();
            var checkpointRelay = sessionObject.AddComponent<ObjectiveCheckpointRelay>();
            var relaySerialized = new SerializedObject(checkpointRelay);
            relaySerialized.FindProperty("session").objectReferenceValue = session;
            relaySerialized.FindProperty("coordinator").objectReferenceValue = coordinator;
            var checkpoints = relaySerialized.FindProperty("checkpoints");
            checkpoints.arraySize = 2;
            checkpoints.GetArrayElementAtIndex(0).FindPropertyRelative("objectiveId").stringValue = "open-vent";
            checkpoints.GetArrayElementAtIndex(0).FindPropertyRelative("checkpointId").stringValue = "after-vent";
            checkpoints.GetArrayElementAtIndex(1).FindPropertyRelative("objectiveId").stringValue = "find-keycard";
            checkpoints.GetArrayElementAtIndex(1).FindPropertyRelative("checkpointId").stringValue = "after-keycard";
            relaySerialized.ApplyModifiedPropertiesWithoutUndo();

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(PixelCameraFollow));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(4.5f, 4.5f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.625f;
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.10f);
            var cameraFollow = new SerializedObject(cameraObject.GetComponent<PixelCameraFollow>());
            cameraFollow.FindProperty("target").objectReferenceValue = player.transform;
            cameraFollow.ApplyModifiedPropertiesWithoutUndo();
            var supportProjectile = SupportItemSceneBuilder.BuildProjectilePrefab();
            var supportItems = SupportItemSceneBuilder.ConfigurePlayer(player, session, camera,
                (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding")), supportProjectile);
            actionAnimator.BindGameplayEvents(interactor, session, player.GetComponent<PlayerStealthState>(), supportItems);

            MakeProp("Cell Bed", "bed", new Vector2(5.55f, 7.05f), true);
            var pillow = MakeProp("Hidden Spoon Pillow", "pillow", new Vector2(5.55f, 8.75f), false);
            var pillowSorting = new SerializedObject(pillow.GetComponent<YSortRenderer>());
            pillowSorting.FindProperty("orderOffset").intValue = 200;
            pillowSorting.ApplyModifiedPropertiesWithoutUndo();
            AddPickup(pillow, "pillow-spoon", "spoon", "find-spoon", "Kiểm tra gối", hideAfterPickup: false);
            BuildVentPassage(session);
            BuildLockedCellDoor();
            BuildVentCover();
            var locker = MakeProp("Cell Locker", "locker_closed", new Vector2(3.15f, 3.55f), true);
            AddHidingSpot(locker, "cell-locker", new Vector2(3.15f, 2.7f));
            MakeProp("Cell Desk", "desk", new Vector2(3.2f, 8.1f), true);
            MakeProp("Prisoner Bedding", "blanket_roll", new Vector2(3.55f, 6.15f), false);
            MakeProp("Cell Linen Bundle", "laundry_bundle", new Vector2(7.1f, 4.5f), false, Props + "Dressing/");
            MakeProp("Cell Utility Shelf", "cell_utility_shelf", new Vector2(7.75f, 5.55f), true, Level01Props);
            AddEnvironmentDressing(floorMap);

            var guardDesk = MakeProp("Guard Desk", "desk", new Vector2(30.0f, 15.0f), true);
            MakeProp("Office Service Laundry Bundle", "laundry_bundle", new Vector2(34.1f, 16.5f), false, Props + "Dressing/");
            var key = new GameObject("Office Keycard");
            AddPickup(key, "office-keycard", "keycard", "find-keycard", "Lấy thẻ từ");
            PlaceOfficeKeycard(guardDesk, key);
            var officeLocker = MakeProp("Office Locker", "locker_closed", new Vector2(32f, 16.2f), true);
            AddHidingSpot(officeLocker, "office-locker", new Vector2(32f, 15.3f));
            MakeExitGate(session);
            BuildExitThresholdAndSign();
            var campaignExit = new GameObject("Exit Passage - Continue Campaign");
            campaignExit.transform.position = ExitTriggerPosition;
            campaignExit.layer = LayerMask.NameToLayer("Interactable");
            var campaignExitCollider = campaignExit.AddComponent<BoxCollider2D>();
            campaignExitCollider.isTrigger = true;
            campaignExitCollider.size = new Vector2(0.8f, 3f);
            var campaignExitTrigger = campaignExit.AddComponent<CampaignExitTrigger>();
            var campaignExitSerialized = new SerializedObject(campaignExitTrigger);
            campaignExitSerialized.FindProperty("transitionService").objectReferenceValue = campaignTransition;
            campaignExitSerialized.ApplyModifiedPropertiesWithoutUndo();

            var obstacleMask = (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding"));
            var guards = new[]
            {
                CreateGuard("Guard Corridor", new Vector2(14f, 8.1f), new[] { new Vector2(13f, 8.1f), new Vector2(16.5f, 8.1f) }, obstacleMask, guardController),
                CreateGuard("Guard Office", new Vector2(29f, 11f), new[] { new Vector2(25f, 11f), new Vector2(33f, 11f) }, obstacleMask, guardController)
            };
            var chaseRelay = sessionObject.AddComponent<GuardChaseSaveRelay>();
            var chaseSerialized = new SerializedObject(chaseRelay);
            chaseSerialized.FindProperty("coordinator").objectReferenceValue = coordinator;
            chaseSerialized.FindProperty("guards").arraySize = guards.Length;
            for (var i = 0; i < guards.Length; i++)
                chaseSerialized.FindProperty("guards").GetArrayElementAtIndex(i).objectReferenceValue = guards[i];
            chaseSerialized.ApplyModifiedPropertiesWithoutUndo();
            CreateDarkZone("Dark Route", new Vector2(13.5f, 4f), new Vector2(9f, 4f));
            CreateDarkZone("Vent Outlet Shadow", new Vector2(19f, 9.6f), new Vector2(2f, 1.4f));
            BreakoutUiBuilder.BuildLevelHud(player, session, coordinator,
                mapLayout: BreakoutUiBuilder.CreateLevel01MapLayout(campaignExit.transform.position));

            PrisonGround.ApplyIndoor(floorMap, wallMap, 1);
            PrisonWallVisuals.Build(wallMap);
            PrisonGateMounts.Apply(1);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Built Level 01: cell, vent route, guarded corridor, dark alternate route, guard office, keycard, lockers, and exit.");
        }

        private static readonly Vector3Int[] Cardinal = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
        private static bool IsVentFloor(int x, int y) =>
            (y == VentBendY && x >= VentEntryX && x < VentOutletX + VentPortalTiles) ||
            (y == VentBendY - 1 && ((x >= VentEntryX && x < VentEntryX + VentPortalTiles) ||
                                   (x >= VentOutletX && x < VentOutletX + VentPortalTiles)));

        private static bool IsCellDivider(int x, int y) => x == 9 && y >= 2 && y <= 9 && y != 7;

        private static bool IsFloor(int x, int y) =>
            IsVentFloor(x, y) ||
            (x >= 2 && x <= 8 && y >= 2 && y <= 9) ||
            (x >= 8 && x <= 26 && y >= 7 && y <= 9) ||
            (x >= 9 && x <= 18 && y >= 2 && y <= 7) ||
            (x >= 20 && x <= 23 && y >= 6 && y <= 9) ||
            (x >= 23 && x <= 34 && y >= 10 && y <= 17) ||
            (x >= 33 && x < ExitTunnelEndX && y >= 12 && y <= 14);

        private static Tile GetTile(string name, bool wall = false)
        {
            var path = TileRoot + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            var source = SpriteAt("Assets/BreakoutIsle/Art/Environment/Prison/Tiles/" + name + ".png");
            if (source == null) throw new System.InvalidOperationException("Missing tile sprite " + name);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = source;
            tile.colliderType = wall ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        private static LevelObjectiveSet CreateObjectives()
        {
            var set = AssetDatabase.LoadAssetAtPath<LevelObjectiveSet>(ObjectivePath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<LevelObjectiveSet>();
                AssetDatabase.CreateAsset(set, ObjectivePath);
            }
            set.levelId = "prison-01";
            set.steps = new[]
            {
                new ObjectiveStepDefinition { id = "find-spoon", description = "Find the hidden spoon", rewardQuestItemId = "spoon" },
                new ObjectiveStepDefinition { id = "open-vent", description = "Pry open the vent", prerequisiteId = "find-spoon", requiredQuestItemId = "spoon", consumeRequiredItem = true },
                new ObjectiveStepDefinition { id = "find-keycard", description = "Take the guard's keycard", prerequisiteId = "open-vent", rewardQuestItemId = "keycard" },
                new ObjectiveStepDefinition { id = "escape", description = "Use the keycard at the exit", prerequisiteId = "find-keycard", requiredQuestItemId = "keycard", consumeRequiredItem = true }
            };
            EditorUtility.SetDirty(set);
            return set;
        }

        private static GameObject MakeProp(string name, string spriteName, Vector2 position, bool collider, string folder = null)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            if (collider) go.layer = LayerMask.NameToLayer("Vision");
            var renderer = go.AddComponent<SpriteRenderer>();
            folder ??= spriteName == "pillow" || spriteName == "blanket_roll" ? Props + "Dressing/" : Props;
            renderer.sprite = SpriteAt(folder + spriteName + ".png");
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            if (collider)
            {
                var solid = go.AddComponent<BoxCollider2D>();
                solid.size = new Vector2(0.9f, 0.7f);
                solid.offset = new Vector2(0f, 0.35f);
            }
            return go;
        }

        private static void AddEnvironmentDressing(Tilemap floor)
        {
            var dressing = new GameObject("Level 01 Environment Dressing").transform;
            PlaceFurniture("Cell Toilet and Basin", "cell_sanitary_unit", new Vector2(7.85f, 2.65f), new Vector2(1.2f, 0.55f));
            PlaceFurniture("Dark Route - Pipe Manifold", "service_pipe_manifold", new Vector2(10.65f, 3.15f), new Vector2(1.42f, 0.48f));
            PlaceFurniture("Utility Alcove - Pipe Manifold", "service_pipe_manifold", new Vector2(22.55f, 6.25f), new Vector2(1.42f, 0.48f));
            PlaceFurniture("Office Records Cabinet", "records_cabinet", new Vector2(26.25f, 16.45f), new Vector2(0.74f, 0.55f));
            PlaceFurniture("Office Waiting Bench", "waiting_bench", new Vector2(26.5f, 12.8f), new Vector2(1.59f, 0.65f));

            PlaceClutter("Utility Alcove - Pail", "bucket", new Vector2(21.18f, 6.47f));
            PlaceClutter("Cell - Cleaning Rag", "rag", new Vector2(7.1f, 3.6f));

            var scuffed = GetTile("floor_scuffed");
            foreach (var p in new[] { new Vector3Int(7, 2), new Vector3Int(7, 3), new Vector3Int(21, 7),
                new Vector3Int(24, 11), new Vector3Int(31, 12), new Vector3Int(38, 13), new Vector3Int(41, 13) })
                floor.SetTile(p, scuffed);

            var drain = GetTile("floor_dark_drain");
            foreach (var p in new[] { new Vector3Int(12, 4), new Vector3Int(16, 3) })
                floor.SetTile(p, drain);

            void PlaceFurniture(string name, string spriteName, Vector2 position, Vector2 footprint)
            {
                var prop = Place(name, spriteName, position, true, Level01Props);
                var solid = prop.GetComponent<BoxCollider2D>();
                solid.size = footprint;
                solid.offset = new Vector2(0f, footprint.y * 0.5f);
            }

            void PlaceClutter(string name, string spriteName, Vector2 position)
            {
                Place(name, spriteName, position, false, Props + "Dressing/");
            }

            GameObject Place(string name, string spriteName, Vector2 position, bool solid, string folder)
            {
                var prop = MakeProp(name, spriteName, position, solid, folder);
                prop.transform.SetParent(dressing, true);
                prop.GetComponent<SpriteRenderer>().sortingOrder = YSortRenderer.SortingOrderForY(position.y, 100);
                return prop;
            }
        }

        internal static void PlaceOfficeKeycard(GameObject desk, GameObject key)
        {
            key.transform.position = desk.transform.position + new Vector3(-0.125f, 1.03125f, 0f);
            var visual = new GameObject("Keycard Artwork");
            visual.transform.SetParent(key.transform, false);

            var deskRenderer = desk.GetComponent<SpriteRenderer>();
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(Props + "office_keycard.png");
            renderer.sharedMaterial = deskRenderer.sharedMaterial;
            renderer.sortingLayerID = deskRenderer.sortingLayerID;
            renderer.sortingOrder = deskRenderer.sortingOrder + 1;

            // Sort the artwork just above the desk, whose pivot sits at floor level.
            const int precision = 100;
            var sorting = new SerializedObject(visual.AddComponent<YSortRenderer>());
            sorting.FindProperty("precision").intValue = precision;
            sorting.FindProperty("orderOffset").intValue =
                YSortRenderer.SortingOrderForY(desk.transform.position.y, precision, 1) -
                YSortRenderer.SortingOrderForY(key.transform.position.y, precision);
            sorting.ApplyModifiedPropertiesWithoutUndo();

            var pickup = new SerializedObject(key.GetComponent<QuestPickup>());
            pickup.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            pickup.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddPickup(GameObject go, string stableId, string item, string objective, string prompt,
            bool hideAfterPickup = true)
        {
            go.layer = LayerMask.NameToLayer("Interactable");
            if (go.GetComponent<Collider2D>() == null)
                go.AddComponent<CircleCollider2D>().radius = 0.35f;
            var pickup = go.AddComponent<QuestPickup>();
            var so = new SerializedObject(pickup);
            so.FindProperty("persistentId").stringValue = stableId;
            so.FindProperty("itemId").stringValue = item;
            so.FindProperty("objectiveId").stringValue = objective;
            so.FindProperty("prompt").stringValue = prompt;
            so.FindProperty("hideSpriteWhenCollected").boolValue = hideAfterPickup;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddAction(GameObject go, string stableId, string objective, string prompt)
        {
            var action = go.AddComponent<QuestActionInteractable>();
            var so = new SerializedObject(action);
            so.FindProperty("persistentId").stringValue = stableId;
            so.FindProperty("objectiveId").stringValue = objective;
            so.FindProperty("prompt").stringValue = prompt;
            so.ApplyModifiedPropertiesWithoutUndo();
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.42f;
        }

        private static void AddHidingSpot(GameObject go, string stableId, Vector2 exitPosition, bool isLocker = true,
            float triggerSize = 1f)
        {
            go.layer = LayerMask.NameToLayer("Hiding");
            go.AddComponent<HidingSpot>();
            var so = new SerializedObject(go.GetComponent<HidingSpot>());
            so.FindProperty("persistentId").stringValue = stableId;
            if (isLocker)
                so.FindProperty("openSprite").objectReferenceValue = SpriteAt(Props + "locker_open.png");
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = Vector2.one * triggerSize;
            var exit = new GameObject("Safe Hiding Exit");
            exit.transform.SetParent(go.transform.parent, true);
            exit.transform.position = exitPosition;
            so.FindProperty("exitPoint").objectReferenceValue = exit.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildVentPassage(LevelSession session)
        {
            var ductLeft = VentEntryX;
            var ductRight = VentOutletX + VentPortalTiles;
            var midX = (ductLeft + ductRight) * 0.5f;
            var duct = new GameObject("Recessed Vent Channel");
            var rim = SpriteAt(Props + "vent_duct_rim.png");
            if (rim == null) throw new System.InvalidOperationException("Missing vent duct rim sprite.");
            var lip = rim.bounds.size.y;
            var halfLip = lip * 0.5f;
            var baseY = VentBendY - 1f;
            AddVentRim(duct.transform, rim, "North seam", new Vector2(midX, VentBendY + 1f - halfLip), ductRight - ductLeft, 0f);
            AddVentRim(duct.transform, rim, "South seam", new Vector2(midX, VentBendY + halfLip), ductRight - ductLeft - 2 * VentPortalTiles, 180f);
            AddVentRim(duct.transform, rim, "Entry outer seam", new Vector2(ductLeft + halfLip, baseY + 1f - halfLip), 2f - lip, 90f);
            AddVentRim(duct.transform, rim, "Outlet outer seam", new Vector2(ductRight - halfLip, baseY + 1f - halfLip), 2f - lip, -90f);
            AddVentRim(duct.transform, rim, "Entry inner seam", new Vector2(ductLeft + VentPortalTiles - halfLip, baseY + 0.5f + halfLip), 1f + lip, -90f);
            AddVentRim(duct.transform, rim, "Outlet inner seam", new Vector2(ductRight - VentPortalTiles + halfLip, baseY + 0.5f + halfLip), 1f + lip, 90f);
            var entryX = VentEntryX + VentPortalTiles * 0.5f;
            var outletX = VentOutletX + VentPortalTiles * 0.5f;
            var (blocker, hatch, entryApproach) = BuildVentPortal("Vent Route Gate", new Vector2(entryX, baseY + 0.5f));
            var (outletBlocker, outletGrille, outletApproach) = BuildVentPortal("Vent Outlet", new Vector2(outletX, baseY + 0.5f));

            // Keep interaction on the room side so the closed grille cannot occlude it.
            var entry = new GameObject("Vent Entry Hatch") { layer = LayerMask.NameToLayer("Interactable") };
            entry.transform.position = new Vector2(entryX, baseY - 0.06f);
            AddAction(entry, "vent-access", "open-vent", "Cạy nắp ống thông gió");
            var passage = blocker.gameObject;
            ConfigureGate(passage, session, blocker, hatch, "vent-route-gate", "open-vent", "", "vent_wall_grille",
                automatic: true, frameCount: 7, framesPerSecond: 10, linkedCollider: outletBlocker, linkedRenderer: outletGrille);

            var crawlArea = passage.AddComponent<BoxCollider2D>();
            crawlArea.isTrigger = true;
            crawlArea.size = new Vector2(ductRight - ductLeft, 2f);
            crawlArea.offset = new Vector2(midX, VentBendY) - (Vector2)passage.transform.position;
            var crawl = new SerializedObject(passage.AddComponent<VentCrawlTrigger>());
            crawl.FindProperty("crawlArea").objectReferenceValue = crawlArea;
            var approaches = crawl.FindProperty("approaches");
            approaches.arraySize = 2;
            approaches.GetArrayElementAtIndex(0).objectReferenceValue = entryApproach;
            approaches.GetArrayElementAtIndex(1).objectReferenceValue = outletApproach;
            crawl.ApplyModifiedPropertiesWithoutUndo();
            CreateDarkZone("Vent Interior Shadow", new Vector2(midX, VentBendY + 0.12f),
                new Vector2(ductRight - ductLeft, 1.76f));
        }

        private static (BoxCollider2D blocker, SpriteRenderer grille, BoxCollider2D approach) BuildVentPortal(string name, Vector2 position)
        {
            var portal = new GameObject(name) { layer = LayerMask.NameToLayer("Vision") };
            portal.transform.position = position;
            var blocker = portal.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(VentClearWidth, 0.3f);
            // Match the actors' foot sorting at the near edge of the grille's collision plane.
            var frontY = position.y - blocker.size.y * 0.5f;
            var frameOrder = YSortRenderer.SortingOrderForY(frontY, 100);
            VentWallSprite(portal.transform, "Masonry and steel frame", "vent_wall_portal", frameOrder);
            var grille = VentWallSprite(portal.transform, "Hinged grille", "vent_wall_grille_00", frameOrder + 1);

            // The 48-pixel opening in the 64-pixel frame leaves eight pixels for each jamb.
            var jambWidth = (VentPortalTiles - VentClearWidth) * 0.5f;
            for (var side = -1; side <= 1; side += 2)
            {
                var jamb = portal.AddComponent<BoxCollider2D>();
                jamb.size = new Vector2(jambWidth, 1f);
                jamb.offset = new Vector2(side * (VentClearWidth + jambWidth) * 0.5f, 0f);
            }
            var approach = portal.AddComponent<BoxCollider2D>();
            approach.isTrigger = true;
            approach.size = new Vector2(VentClearWidth, 1.62f);
            approach.offset = new Vector2(0f, -0.31f);
            return (blocker, grille, approach);
        }

        private static void AddVentRim(Transform parent, Sprite sprite, string name, Vector2 position, float length, float angle)
        {
            var seam = new GameObject(name, typeof(SpriteRenderer));
            seam.transform.SetParent(parent, false);
            seam.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            var renderer = seam.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(length, sprite.bounds.size.y);
            renderer.color = new Color(0.67f, 0.77f, 0.9f);
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 4;
        }

        private static void BuildLockedCellDoor()
        {
            var door = new GameObject("Locked Iron Cell Door", typeof(BoxCollider2D)) { layer = LayerMask.NameToLayer("Vision") };
            door.transform.position = new Vector2(9.5f, 7f);
            var solid = door.GetComponent<BoxCollider2D>();
            // The divider tile's cap runs along its eastern edge.
            solid.offset = new Vector2(0.375f, 0.5f);
            solid.size = new Vector2(0.375f, 1f);
            var bars = new GameObject("Cell Door Rail and Lock", typeof(SpriteRenderer));
            bars.transform.SetParent(door.transform, false);
            bars.transform.localPosition = solid.offset;
            var renderer = bars.GetComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(Props + "prison_cell_door_rail.png");
            renderer.sortingLayerName = "Props";
            renderer.sortingOrder = 1;
        }

        private static void BuildVentCover()
        {
            var crates = MakeProp("Vent Cover - Crate Stack", "service_crate_stack", new Vector2(17.05f, 9.22f),
                true, Level01Props);
            var solid = crates.GetComponent<BoxCollider2D>();
            solid.size = new Vector2(1.15f, 0.54f);
            solid.offset = new Vector2(0f, 0.276f);
            AddHidingSpot(crates, "vent-crate-cover", new Vector2(17.05f, 8.62f), isLocker: false, triggerSize: 0.69f);
            MakeProp("Vent Cover - Cloth Bundle", "laundry_bundle", new Vector2(15.95f, 9.18f), false, Props + "Dressing/");
            MakeProp("Vent Cover - Rolled Bedding", "blanket_roll", new Vector2(15.53f, 9.36f), false);
        }

        private static SpriteRenderer VentWallSprite(Transform parent, string name, string spriteName, int order)
        {
            var sprite = SpriteAt(Props + spriteName + ".png");
            if (sprite == null) throw new System.InvalidOperationException($"Missing sprite for {name}.");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = order;
            return renderer;
        }

        private static void MakeExitGate(LevelSession session)
        {
            var gateObject = new GameObject("Prison Exit Gate") { layer = LayerMask.NameToLayer("Vision") };
            gateObject.transform.position = new Vector2(ExitGateX, ExitTriggerPosition.y);
            var box = gateObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.75f, 2.9f);
            box.offset = new Vector2(0f, 0.35f);
            var artwork = new GameObject("Exit Gate Rail and Reader", typeof(SpriteRenderer));
            artwork.transform.SetParent(gateObject.transform, false);
            var renderer = artwork.GetComponent<SpriteRenderer>();
            renderer.sortingLayerName = "Props";
            renderer.sortingOrder = 1;
            renderer.sprite = SpriteAt(Props + "prison_exit_shutter_00.png");
            ConfigureGate(gateObject, session, box, renderer,
                "prison-exit-gate", "escape", "Quẹt thẻ từ mở cổng", "prison_exit_shutter");
        }

        private static void BuildExitThresholdAndSign()
        {
            var floor = GameObject.Find("Floor").GetComponent<Tilemap>();
            var threshold = GetTile("floor_warning");
            for (var y = 12; y <= 14; y++)
                floor.SetTile(new Vector3Int(ExitTunnelEndX, y, 0), threshold);

            // Leave the portal visibly open beyond the walkable tunnel instead of ending at brick.
            var walls = GameObject.Find("Walls and sight blockers").GetComponent<Tilemap>();
            for (var y = 12; y <= 14; y++) walls.SetTile(new Vector3Int(ExitTunnelEndX, y, 0), null);
            var openFrame = new GameObject("Open Exit Shutter Frame", typeof(SpriteRenderer));
            openFrame.transform.position = new Vector2(ExitTunnelEndX, 13.5f);
            var frameRenderer = openFrame.GetComponent<SpriteRenderer>();
            frameRenderer.sprite = SpriteAt(Props + "prison_exit_shutter_03.png");
            frameRenderer.sortingLayerName = "Props";
            frameRenderer.sortingOrder = -490;

            var sign = new GameObject("Exit Passage Sign", typeof(TextMesh));
            sign.transform.position = new Vector3(ExitGateX + 1.5f, 15.60f, 0f);
            var label = sign.GetComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = "TO LAUNDRY";
            label.fontSize = 28;
            label.characterSize = 0.18f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(0.91f, 0.78f, 0.48f);
            var renderer = sign.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = label.font.material;
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = YSortRenderer.SortingOrderForY(15.5f, 100, 2);
        }

        private static void ConfigureGate(GameObject go, LevelSession session, Collider2D collider,
            SpriteRenderer renderer, string stableId, string objective, string prompt, string framesPrefix, bool automatic = false,
            int frameCount = 4, int framesPerSecond = 8, Collider2D linkedCollider = null, SpriteRenderer linkedRenderer = null)
        {
            var serialized = new SerializedObject(go.AddComponent<GateInteractable>());
            serialized.FindProperty("persistentId").stringValue = stableId;
            serialized.FindProperty("objectiveId").stringValue = objective;
            serialized.FindProperty("prompt").stringValue = prompt;
            if (!automatic) serialized.FindProperty("lockedMessage").stringValue = "Cần lấy thẻ từ trong văn phòng cai ngục.";
            serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serialized.FindProperty("gateCollider").objectReferenceValue = collider;
            serialized.FindProperty("linkedGateCollider").objectReferenceValue = linkedCollider;
            serialized.FindProperty("linkedSpriteRenderer").objectReferenceValue = linkedRenderer;
            serialized.FindProperty("session").objectReferenceValue = session;
            serialized.FindProperty("openOnlyOnObjective").boolValue = automatic;
            serialized.FindProperty("framesPerSecond").intValue = framesPerSecond;
            var frames = serialized.FindProperty("openFrames");
            frames.arraySize = frameCount;
            for (var i = 0; i < frames.arraySize; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = SpriteAt($"{Root}/Art/Environment/Prison/Props/{framesPrefix}_{i:00}.png");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CheckpointAnchor MakeCheckpoint(string id, Transform safeSpawn, Vector2 position)
        {
            var checkpointObject = new GameObject("Checkpoint - " + id);
            checkpointObject.transform.position = position;
            if (safeSpawn == null)
            {
                safeSpawn = new GameObject("Safe Spawn - " + id).transform;
                safeSpawn.position = position;
            }
            var anchor = checkpointObject.AddComponent<CheckpointAnchor>();
            var serialized = new SerializedObject(anchor);
            serialized.FindProperty("checkpointId").stringValue = id;
            serialized.FindProperty("safeSpawn").objectReferenceValue = safeSpawn;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return anchor;
        }

        private static GuardBrain CreateGuard(string name, Vector2 position, Vector2[] route, int obstacleMask, AnimatorController controller)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Guard");
            var idle = "Assets/BreakoutIsle/Art/Characters/Guard/idle/idle.png";
            var sprite = FindSprite(idle, "idle_S_00");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            var collider = go.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.48f, 0.62f);
            collider.offset = new Vector2(0f, 0.32f);
            var brain = go.AddComponent<GuardBrain>();
            var vision = new GameObject("Vision and detection indicator");
            vision.transform.SetParent(go.transform, false);
            vision.layer = LayerMask.NameToLayer("Ignore Raycast");
            vision.AddComponent<MeshFilter>();
            vision.AddComponent<MeshRenderer>();
            var visionIndicator = vision.AddComponent<GuardVisionIndicator>();
            visionIndicator.SetObstacleMask(obstacleMask);
            var points = new Transform[route.Length];
            for (var i = 0; i < route.Length; i++)
            {
                var p = new GameObject(name + " Patrol " + i);
                p.transform.position = route[i];
                points[i] = p.transform;
            }
            var so = new SerializedObject(brain);
            so.FindProperty("patrolPoints").arraySize = points.Length;
            for (var i = 0; i < points.Length; i++) so.FindProperty("patrolPoints").GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            so.FindProperty("lineOfSightObstacles").intValue = obstacleMask;
            so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            so.FindProperty("animator").objectReferenceValue = animator;
            so.FindProperty("visionIndicator").objectReferenceValue = visionIndicator;
            so.ApplyModifiedPropertiesWithoutUndo();
            return brain;
        }

        private static void CreateDarkZone(string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.position = center;
            go.AddComponent<DarkZone>();
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
        }

        private static Sprite SpriteAt(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var item in all) if (item is Sprite s) return s;
            return null;
        }

        private static Sprite FindSprite(string path, string name)
        {
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path)) if (item is Sprite sprite && sprite.name == name) return sprite;
            throw new System.InvalidOperationException("Missing sprite " + name + " in " + path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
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
    }
}
