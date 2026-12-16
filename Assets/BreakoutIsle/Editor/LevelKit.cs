using System;
using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Audio;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Shared scene-building toolkit for campaign levels 3+. It assembles the same runtime wiring as the
    /// hand-written Level 1/2 builders (session, checkpoints, transition, relays, HUD, support items) so each level
    /// builder only describes its layout and objective props.
    /// </summary>
    public sealed class LevelKit
    {
        public const string Root = "Assets/BreakoutIsle";
        private const string Art = Root + "/Art/Environment/";
        private static readonly Vector3Int[] Cardinal = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };

        public readonly string LevelId;
        public readonly string ScenePath;
        public Scene Scene { get; private set; }
        public Tilemap Floor { get; private set; }
        public Tilemap Walls { get; private set; }
        public Tilemap Water { get; private set; }
        public Tilemap Decor { get; private set; }
        public GameObject Player { get; private set; }
        public LevelSession Session { get; private set; }
        public CheckpointSaveCoordinator Coordinator { get; private set; }
        public CampaignTransitionService Transition { get; private set; }
        public Camera Camera { get; private set; }
        public readonly HashSet<Vector3Int> Walkable = new HashSet<Vector3Int>();
        public readonly List<GuardBrain> Guards = new List<GuardBrain>();
        private readonly List<CheckpointAnchor> _anchors = new List<CheckpointAnchor>();
        private readonly List<ObjectiveCheckpoint> _checkpointObjectives = new List<ObjectiveCheckpoint>();
        private GameObject _sessionObject;
        private AnimatorController _guardController;
        private AnimatorController _dogController;
        private string _initialCheckpoint;

        public static int VisionMask => (1 << LayerMask.NameToLayer("Vision")) | (1 << LayerMask.NameToLayer("Hiding"));
        public static int WaterMask => 1 << LayerMask.NameToLayer("World");

        public LevelKit(string levelId, string sceneName)
        {
            LevelId = levelId;
            ScenePath = Root + "/Scenes/" + sceneName + ".unity";
        }

        // ------------------------------------------------------------------ scene + tiles
        public void BeginScene(float lightIntensity, Color lightColor, Color background)
        {
            EnsureFolder(Root + "/Tiles/Forest");
            EnsureFolder(Root + "/Tiles/Yard");
            Scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = new GameObject("Global 2D Light", typeof(Light2D)).GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = lightIntensity;
            light.color = lightColor;
            var grid = new GameObject(LevelId + " Tile Grid", typeof(Grid));
            Floor = MakeTilemap(grid, "Floor", "World", "Ground", -100, false);
            Decor = MakeTilemap(grid, "Ground Detail", "World", "Ground", -90, false);
            Water = MakeTilemap(grid, "Deep Water", "World", "Ground", -95, true);
            Walls = MakeTilemap(grid, "Walls and sight blockers", "Vision", "Props", -500, true);
            _backgroundColor = background;
        }

        private Color _backgroundColor;

        private static Tilemap MakeTilemap(GameObject grid, string name, string layer, string sorting, int order, bool collider)
        {
            var go = collider
                ? new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D))
                : new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform, false);
            go.layer = LayerMask.NameToLayer(layer);
            var renderer = go.GetComponent<TilemapRenderer>();
            renderer.sortingLayerName = sorting;
            renderer.sortingOrder = order;
            return go.GetComponent<Tilemap>();
        }

        public static Tile Tile(string theme, string name, bool solid = false)
        {
            var folder = theme == "Prison" ? Root + "/Tiles/Prison" : Root + "/Tiles/" + theme;
            EnsureFolder(folder);
            var path = folder + "/" + name + (solid && theme != "Prison" ? "_solid" : "") + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            var spriteTheme = theme == "Yard" ? "Prison" : theme;
            var sprite = SpriteAt(Art + spriteTheme + "/Tiles/" + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing tile sprite: " + theme + "/" + name);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = solid ? UnityEngine.Tilemaps.Tile.ColliderType.Grid : UnityEngine.Tilemaps.Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        public static Tile TileFromSprite(string folder, string assetName, string spritePath, bool solid)
        {
            EnsureFolder(Root + "/Tiles/" + folder);
            var path = Root + "/Tiles/" + folder + "/" + assetName + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            var sprite = SpriteAt(spritePath);
            if (sprite == null) throw new InvalidOperationException("Missing sprite for tile " + spritePath);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = solid ? UnityEngine.Tilemaps.Tile.ColliderType.Grid : UnityEngine.Tilemaps.Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        /// <summary>Paints a walkable rectangle (inclusive) using a tile chooser.</summary>
        public void Room(int left, int bottom, int right, int top, Func<int, int, Tile> chooser)
        {
            for (var y = bottom; y <= top; y++)
            for (var x = left; x <= right; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                Walkable.Add(cell);
                Floor.SetTile(cell, chooser(x, y));
            }
        }

        public void PaintFloor(int left, int bottom, int right, int top, Func<int, int, Tile> chooser)
        {
            for (var y = bottom; y <= top; y++)
            for (var x = left; x <= right; x++)
                if (Walkable.Contains(new Vector3Int(x, y, 0))) Floor.SetTile(new Vector3Int(x, y, 0), chooser(x, y));
        }

        /// <summary>Deep water: rendered on the floor but blocks movement (not sight).</summary>
        public void WaterRect(int left, int bottom, int right, int top, Tile tile, Tilemap target = null)
        {
            target = target != null ? target : Water;
            for (var y = bottom; y <= top; y++)
            for (var x = left; x <= right; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                Walkable.Remove(cell);
                Floor.SetTile(cell, null);
                target.SetTile(cell, tile);
            }
        }

        public void SurroundWithWalls(Tile wall, Rect bounds)
        {
            var blocked = new HashSet<Vector3Int>();
            foreach (var pos in Water.cellBounds.allPositionsWithin)
                if (Water.HasTile(pos)) blocked.Add(pos);
            foreach (var cell in Walkable)
            foreach (var offset in Cardinal)
            {
                var n = cell + offset;
                if (Walkable.Contains(n) || blocked.Contains(n)) continue;
                if (n.x < bounds.xMin || n.x > bounds.xMax || n.y < bounds.yMin || n.y > bounds.yMax) continue;
                Walls.SetTile(n, wall);
            }
            foreach (var map in new[] { Floor, Walls, Water, Decor })
            {
                map.CompressBounds();
                map.RefreshAllTiles();
                EditorUtility.SetDirty(map);
            }
        }

        public Tilemap ExtraTilemap(string name, string layer, int order, bool collider)
        {
            return MakeTilemap(Floor.transform.parent.gameObject, name, layer, layer == "Vision" ? "Actors" : "Ground", order, collider);
        }

        // ------------------------------------------------------------------ actors + session
        public void Begin(string objectivesAsset, string campaignAsset, string[] vietnameseDescriptions, Vector2 spawn,
            string initialCheckpoint)
        {
            var objectives = AssetDatabase.LoadAssetAtPath<LevelObjectiveSet>(Root + "/Data/" + objectivesAsset + ".asset");
            if (objectives == null) throw new InvalidOperationException("Missing objectives " + objectivesAsset);
            if (objectives.levelId != LevelId) throw new InvalidOperationException("Objective set level mismatch for " + LevelId);
            if (objectives.steps.Length != vietnameseDescriptions.Length)
                throw new InvalidOperationException(LevelId + " has " + objectives.steps.Length + " steps but " + vietnameseDescriptions.Length + " descriptions.");
            for (var i = 0; i < objectives.steps.Length; i++) objectives.steps[i].description = vietnameseDescriptions[i];
            EditorUtility.SetDirty(objectives);

            RookLocomotionBuilder.Build();
            _guardController = GuardAnimationBuilder.Build();
            _dogController = PoliceDogAnimationBuilder.Build();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/RookPlayer.prefab");
            Player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
            Player.name = "Rook - Player";
            Player.transform.position = spawn;
            GetOrAdd<PlayerStealthState>(Player);
            GetOrAdd<PlayerStealthZone>(Player);
            GetOrAdd<PlayerMovementModifiers>(Player);

            _sessionObject = new GameObject("Level Session");
            Session = _sessionObject.AddComponent<LevelSession>();
            Set(Session, "objectives", objectives);
            var interactor = Player.AddComponent<PlayerInteractor>();
            Set(interactor, "session", Session);
            Set(interactor, "interactionMask", ~0);

            _initialCheckpoint = initialCheckpoint;
            var safeSpawn = new GameObject("Safe Spawn - " + initialCheckpoint);
            safeSpawn.transform.position = spawn;
            _anchors.Add(MakeCheckpoint(initialCheckpoint, safeSpawn.transform, spawn));
            Coordinator = _sessionObject.AddComponent<CheckpointSaveCoordinator>();
            Set(Coordinator, "levelId", LevelId);
            Set(Coordinator, "initialCheckpointId", initialCheckpoint);
            Set(Coordinator, "session", Session);
            Set(Coordinator, "playerAdapterComponent", Player.GetComponent<PlayerMotor>());

            var campaign = AssetDatabase.LoadAssetAtPath<CampaignLevelDefinition>(Root + "/Data/" + campaignAsset + ".asset");
            if (campaign == null) throw new InvalidOperationException("Missing campaign definition " + campaignAsset);
            Transition = _sessionObject.AddComponent<CampaignTransitionService>();
            Set(Transition, "session", Session);
            Set(Transition, "saveCoordinator", Coordinator);
            Set(Transition, "currentLevel", campaign);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(PixelCameraFollow));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(spawn.x, spawn.y, -10f);
            Camera = cameraObject.GetComponent<Camera>();
            Camera.orthographic = true;
            Camera.orthographicSize = 5.625f;
            Camera.backgroundColor = _backgroundColor;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Set(cameraObject.GetComponent<PixelCameraFollow>(), "target", Player.transform);
        }

        public void Checkpoint(string id, Vector2 position, string afterObjective)
        {
            _anchors.Add(MakeCheckpoint(id, null, position));
            if (!string.IsNullOrEmpty(afterObjective))
                _checkpointObjectives.Add(new ObjectiveCheckpoint { objectiveId = afterObjective, checkpointId = id });
        }

        public void Ambience(string ambience, string music = "music.stealth")
        {
            var go = new GameObject("Scene Ambience");
            var component = go.AddComponent<SceneAmbience>();
            Set(component, "ambienceEventId", ambience);
            Set(component, "musicEventId", music);
        }

        public GuardBrain Guard(string name, Vector2 position, Vector2[] route, bool flashlight = false, float visionRange = 4.5f, float patrolSpeed = 2.5f,
            float waypointPause = 0f)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Guard");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = FindSprite(Root + "/Art/Characters/Guard/idle/idle.png", "idle_S_00");
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = _guardController;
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
            indicator.SetObstacleMask(VisionMask);
            var points = new Transform[route.Length];
            for (var i = 0; i < route.Length; i++)
            {
                var point = new GameObject(name + " Patrol " + i);
                point.transform.position = route[i];
                points[i] = point.transform;
            }
            SetArray(brain, "patrolPoints", points);
            Set(brain, "lineOfSightObstacles", VisionMask);
            Set(brain, "movementObstacles", WaterMask);
            Set(brain, "spriteRenderer", renderer);
            Set(brain, "animator", animator);
            Set(brain, "visionIndicator", indicator);
            Set(brain, "visionRange", visionRange);
            Set(brain, "patrolSpeed", patrolSpeed);
            Set(brain, "waypointPauseSeconds", waypointPause);   // posted guards stand and turn instead of jiggling
            if (flashlight)
            {
                var torch = new GameObject("Flashlight", typeof(Light2D));
                torch.transform.SetParent(go.transform, false);
                torch.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                var l = torch.GetComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.pointLightInnerAngle = 40f;
                l.pointLightOuterAngle = 80f;
                l.pointLightOuterRadius = visionRange;
                l.pointLightInnerRadius = 0.5f;
                l.intensity = 1.15f;
                l.color = new Color(1f, 0.93f, 0.72f);
                torch.AddComponent<GuardFlashlight>();
            }
            Guards.Add(brain);
            return brain;
        }

        /// <summary>Bystander with its own idle/walk sprites (Art/Characters/&lt;look&gt;), plus a "!" while it is suspicious.</summary>
        public CivilianWitness Civilian(string name, Vector2 position, string look, Vector2[] lookDirections)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            // the first look direction already in the scene, so they face the right way before the animator runs
            var facing = lookDirections != null && lookDirections.Length > 0 ? lookDirections[0] : Vector2.down;
            renderer.sprite = FindSprite(Root + "/Art/Characters/" + look + "/idle/idle.png",
                "idle_" + PlayerActionAnimator.DirectionName(facing) + "_00");
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = YSortRenderer.SortingOrderForY(position.y, 100);   // correct before the first LateUpdate too
            go.AddComponent<YSortRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = CivilianAnimationBuilder.Get(look);
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.48f, 0.62f);
            capsule.offset = new Vector2(0f, 0.32f);
            var icon = new GameObject("Alert", typeof(SpriteRenderer));
            icon.transform.SetParent(go.transform, false);
            icon.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            var iconRenderer = icon.GetComponent<SpriteRenderer>();
            iconRenderer.sprite = SpriteAt(Root + "/Art/UI/Icons/alert.png");
            iconRenderer.sortingLayerName = "Actors";
            iconRenderer.sortingOrder = 500;
            icon.SetActive(false);
            var witness = go.AddComponent<CivilianWitness>();
            Set(witness, "lineOfSightObstacles", VisionMask);
            Set(witness, "alertIcon", icon);
            Set(witness, "animator", animator);
            SetVectors(witness, "lookDirections", lookDirections);
            return witness;
        }

        /// <summary>Bystander cluster: a moving trigger shadow with witnesses around it; nothing in it blocks movement.</summary>
        public CrowdCluster Crowd(string name, Vector2 center, string[] looks, Vector2[] route = null, float radius = 2f, float walkSpeed = 0.6f,
            Rect wanderArea = default, int seed = 0)
        {
            var go = new GameObject(name);
            go.transform.position = center;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<DarkZone>();
            var zone = go.AddComponent<CircleCollider2D>();
            zone.isTrigger = true;
            zone.radius = radius;
            var crowd = go.AddComponent<CrowdCluster>();
            Set(crowd, "radius", radius);
            Set(crowd, "walkSpeed", walkSpeed);
            SetVectors(crowd, "route", route ?? System.Array.Empty<Vector2>());
            var crowdSo = new SerializedObject(crowd);
            crowdSo.FindProperty("wanderArea").rectValue = wanderArea;
            crowdSo.FindProperty("seed").intValue = seed;
            crowdSo.ApplyModifiedPropertiesWithoutUndo();
            for (var i = 0; i < looks.Length; i++)
            {
                var angle = i * Mathf.PI * 2f / looks.Length;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * 0.55f;
                var member = Civilian(name + " " + (i + 1), center + offset, looks[i], new[] { -offset.normalized, Vector2.down });
                member.GetComponent<CapsuleCollider2D>().isTrigger = true;
                member.transform.SetParent(go.transform, true);
            }
            return crowd;
        }

        /// <summary>Bystanders — alone, or a couple when <paramref name="groupAt"/> returns two looks — strolling to random
        /// spots inside <paramref name="area"/>. Spread along it at the start, each with its own pace and seed so no two
        /// walk in step; seeded, so a checkpoint retry replays the same walk. Trigger crowds: they never block.</summary>
        public void Wanderers(string name, Rect area, int count, int seed, Func<int, string[]> groupAt)
        {
            for (var i = 0; i < count; i++)
            {
                var group = groupAt(i);
                var start = new Vector2(area.xMin + (i + 0.5f) * area.width / count, area.yMin + (i * 3 % 5) * area.height / 4f);
                Crowd(name + " " + (i + 1), start, group, radius: group.Length > 1 ? 0.8f : 0.6f, walkSpeed: 0.5f + (i * 3 % 5) * 0.1f,
                    wanderArea: area, seed: seed + i);
            }
        }

        public PoliceDogBrain Dog(string name, Vector2 position, Vector2[] route)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Guard");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = FindSprite(Root + "/Art/Characters/PoliceDog/idle/idle.png", "idle_S_00");
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = _dogController;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Horizontal;
            capsule.size = new Vector2(0.6f, 0.4f);
            capsule.offset = new Vector2(0f, 0.2f);
            var vision = new GameObject("Vision indicator", typeof(MeshFilter), typeof(MeshRenderer));
            vision.transform.SetParent(go.transform, false);
            vision.layer = LayerMask.NameToLayer("Ignore Raycast");
            var indicator = vision.AddComponent<GuardVisionIndicator>();
            indicator.SetObstacleMask(VisionMask);
            var dog = go.AddComponent<PoliceDogBrain>();
            Set(dog, "obstacleMask", VisionMask | WaterMask);
            Set(dog, "sightObstacles", VisionMask);   // the dog sees across water it cannot walk through
            Set(dog, "visionIndicator", indicator);
            Set(dog, "animator", animator);
            var points = new Transform[route.Length];
            for (var i = 0; i < route.Length; i++)
            {
                var point = new GameObject(name + " Patrol " + i);
                point.transform.position = route[i];
                points[i] = point.transform;
            }
            SetArray(dog, "patrolPoints", points);
            return dog;
        }

        // ------------------------------------------------------------------ props + interactables
        /// <summary>Grid-shaped collider with no sprite (Tile.ColliderType.Grid uses the cell outline): a wall you
        /// cannot see, for edges drawn by props (forest, house rows) instead of wall tiles.</summary>
        public static UnityEngine.Tilemaps.Tile InvisibleSolidTile()
        {
            const string path = Root + "/Tiles/Forest/invisible_solid.asset";
            var tile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(path);
            if (tile != null) return tile;
            tile = ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>();
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        public static string PropPath(string theme, string name) => Art + theme + "/Props/" + name + ".png";

        public GameObject Prop(string name, string theme, string sprite, Vector2 position, bool solid, Vector2? colliderSize = null, Vector2? colliderOffset = null)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(PropPath(theme, sprite));
            if (renderer.sprite == null) throw new InvalidOperationException("Missing prop sprite " + theme + "/" + sprite);
            renderer.sortingLayerName = "Actors";
            renderer.sortingOrder = YSortRenderer.SortingOrderForY(position.y, 100); // right before the first LateUpdate too
            go.AddComponent<YSortRenderer>();
            if (solid)
            {
                go.layer = LayerMask.NameToLayer("Vision");
                var box = go.AddComponent<BoxCollider2D>();
                box.size = colliderSize ?? new Vector2(0.8f, 0.65f);
                box.offset = colliderOffset ?? new Vector2(0f, 0.32f);
            }
            return go;
        }

        /// <summary>Solid prop that blocks walking but not guard sight (e.g. a low bench or boat).</summary>
        public GameObject LowProp(string name, string theme, string sprite, Vector2 position, Vector2 colliderSize, Vector2 colliderOffset)
        {
            var go = Prop(name, theme, sprite, position, false);
            go.layer = LayerMask.NameToLayer("World");
            var box = go.AddComponent<BoxCollider2D>();
            box.size = colliderSize;
            box.offset = colliderOffset;
            return go;
        }

        public GameObject Dressing(string name, string theme, string sprite, Vector2 position, int order = -10)
        {
            var go = Prop(name, theme, sprite, position, false);
            var r = go.GetComponent<SpriteRenderer>();
            Object.DestroyImmediate(go.GetComponent<YSortRenderer>());
            r.sortingLayerName = "Ground";
            r.sortingOrder = order;
            return go;
        }

        public GameObject Icon(string name, string icon, Vector2 position)
        {
            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Interactable");
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(Root + "/Art/UI/Icons/" + icon + ".png");
            if (renderer.sprite == null) throw new InvalidOperationException("Missing icon " + icon);
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = 0.35f;
            c.isTrigger = true;
            return go;
        }

        public QuestPickup QuestPickup(string name, string icon, Vector2 position, string stableId, string itemId, string objectiveId, string prompt,
            string outfitId = null)
        {
            var go = Icon(name, icon, position);
            var pickup = go.AddComponent<QuestPickup>();
            Set(pickup, "persistentId", stableId);
            Set(pickup, "itemId", itemId);
            Set(pickup, "objectiveId", objectiveId);
            Set(pickup, "prompt", prompt);
            if (!string.IsNullOrEmpty(outfitId)) Set(pickup, "outfitId", outfitId);
            return pickup;
        }

        internal static void PlacePickupContact(QuestPickup pickup, Vector2 worldContact)
        {
            // Put the query and its sight ray on the reachable side of the furniture.
            var offset = (Vector2)pickup.transform.InverseTransformPoint(worldContact);
            pickup.GetComponent<CircleCollider2D>().offset = offset;
            var serialized = new SerializedObject(pickup);
            serialized.FindProperty("interactionOffset").vector2Value = offset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public SupportItemPickup SupportPickup(string name, string itemId, Vector2 position, string stableId)
        {
            var go = Icon(name, itemId, position);
            var pickup = go.AddComponent<SupportItemPickup>();
            Set(pickup, "persistentId", stableId);
            Set(pickup, "itemId", itemId);
            Set(pickup, "prompt", "Nhặt " + SupportName(itemId));
            return pickup;
        }

        private static string SupportName(string itemId)
        {
            switch (itemId)
            {
                case "stone": return "hòn đá";
                case "tin_can": return "lon rỗng";
                case "glass_bottle": return "chai thủy tinh";
                case "firecracker": return "pháo nổ";
                case "meat": return "miếng thịt";
                case "energy_drink": return "nước tăng lực";
                default: return itemId;
            }
        }

        public QuestActionInteractable QuestAction(GameObject go, string stableId, string objectiveId, string prompt, string playerAction = null, float radius = 0.7f)
        {
            if (go.layer == 0) go.layer = LayerMask.NameToLayer("Interactable");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = radius;
            var action = go.AddComponent<QuestActionInteractable>();
            Set(action, "persistentId", stableId);
            Set(action, "objectiveId", objectiveId);
            Set(action, "prompt", prompt);
            Set(action, "session", Session);
            Set(action, "interactionCollider", trigger);
            if (!string.IsNullOrEmpty(playerAction)) Set(action, "playerAction", playerAction);
            return action;
        }

        public GateInteractable Gate(string name, string theme, string framePrefix, Vector2 position, string stableId, string objectiveId,
            string prompt, bool objectiveControlled, Vector2 colliderSize, Vector2 colliderOffset)
        {
            var go = Prop(name, theme, framePrefix + "00", position, true, colliderSize, colliderOffset);
            var gate = go.AddComponent<GateInteractable>();
            Set(gate, "persistentId", stableId);
            Set(gate, "objectiveId", objectiveId);
            Set(gate, "prompt", prompt);
            Set(gate, "spriteRenderer", go.GetComponent<SpriteRenderer>());
            Set(gate, "gateCollider", go.GetComponent<Collider2D>());
            Set(gate, "session", Session);
            Set(gate, "openOnlyOnObjective", objectiveControlled);
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++)
            {
                frames[i] = SpriteAt(PropPath(theme, framePrefix + i.ToString("00")));
                if (frames[i] == null) throw new InvalidOperationException("Missing gate frame " + framePrefix + i);
            }
            SetArray(gate, "openFrames", frames);
            return gate;
        }

        public AnimatedQuestChest Chest(string name, Vector2 position, string stableId, string objectiveId, string prompt)
        {
            var go = Prop(name, "Prison", "chest_00", position, false);
            go.layer = LayerMask.NameToLayer("Interactable");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.radius = 0.6f;
            trigger.isTrigger = true;
            var chest = go.AddComponent<AnimatedQuestChest>();
            Set(chest, "persistentId", stableId);
            Set(chest, "objectiveId", objectiveId);
            Set(chest, "prompt", prompt);
            Set(chest, "session", Session);
            Set(chest, "spriteRenderer", go.GetComponent<SpriteRenderer>());
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++) frames[i] = SpriteAt(PropPath("Prison", "chest_" + i.ToString("00")));
            SetArray(chest, "openFrames", frames);
            return chest;
        }

        public const string EarlyPrisonBreakerTheme = "Prison/EarlyLevels";

        /// <summary>
        /// Dense, impassable woodland over the inclusive cell rectangle: the cells leave <see cref="Walkable"/> (so
        /// <see cref="SurroundWithWalls"/> rings them with solid, sight-blocking tiles) and are planted with jittered,
        /// non-solid tree props so the block reads as forest rather than a wall. Call after <see cref="Room"/>.
        /// </summary>
        public void Thicket(int left, int bottom, int right, int top, Tile ground, int seed, string[] sprites, string theme = "Forest", float spacing = 1.7f)
        {
            for (var y = bottom; y <= top; y++)
            for (var x = left; x <= right; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                Walkable.Remove(cell);
                Floor.SetTile(cell, ground);
            }
            var rnd = new System.Random(seed);
            var row = 0;
            // Trees stand on their feet and their canopies rise ~3 cells, so plant only up to two cells below the top
            // edge: the canopy then fills the block without spilling over the walkable ground north of it.
            var lastRow = Mathf.Max(bottom + 0.2f, top - 1.1f);
            for (var y = bottom + 0.2f; y <= lastRow + 0.01f; y += spacing * 0.7f, row++)
            for (var x = left + 0.5f + (row % 2) * spacing * 0.5f; x <= right + 0.6f; x += spacing)
            {
                var p = new Vector2(x + (float)(rnd.NextDouble() - 0.5) * 0.7f, y + (float)(rnd.NextDouble() - 0.5) * 0.5f);
                Prop("Thicket Tree", theme, sprites[rnd.Next(sprites.Length)], p, false);
            }
        }

        /// <summary>
        /// Swaps every <paramref name="wallTile"/> cell on <see cref="Walls"/> for an invisible solid tile and paints
        /// <paramref name="ground"/> under it. The walls tilemap sorts above y-sorted props, so visible boundary tiles
        /// would cut tree canopies standing near a thicket or the map edge; invisible ones still block movement and sight.
        /// </summary>
        public void HideWalls(Tile wallTile, Tile ground)
        {
            var invisible = InvisibleSolidTile();
            foreach (var pos in Walls.cellBounds.allPositionsWithin)
            {
                if (Walls.GetTile(pos) != wallTile) continue;
                Walls.SetTile(pos, invisible);
                if (Floor.GetTile(pos) == null) Floor.SetTile(pos, ground);
            }
            Walls.RefreshAllTiles();
            Floor.RefreshAllTiles();
        }

        /// <summary>Swaps a chest's closed sprite and open animation for a themed set (prefix_00..03).</summary>
        public static void ReskinChest(AnimatedQuestChest chest, string theme, string framePrefix)
        {
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++)
            {
                frames[i] = SpriteAt(PropPath(theme, framePrefix + i.ToString("00")));
                if (frames[i] == null) throw new InvalidOperationException("Missing chest frame " + framePrefix + i);
            }
            chest.GetComponent<SpriteRenderer>().sprite = frames[0];
            SetArray(chest, "openFrames", frames);
        }

        /// <summary>Smooth value noise in [0,1] for painting ground in natural patches instead of per-cell speckle.</summary>
        public static float Patch(int x, int y, int seed, float scale = 4f)
        {
            var fx = x / scale;
            var fy = y / scale;
            var x0 = Mathf.FloorToInt(fx);
            var y0 = Mathf.FloorToInt(fy);
            var tx = Mathf.SmoothStep(0f, 1f, fx - x0);
            var ty = Mathf.SmoothStep(0f, 1f, fy - y0);
            var a = Mathf.Lerp(Hash01(x0, y0, seed), Hash01(x0 + 1, y0, seed), tx);
            var b = Mathf.Lerp(Hash01(x0, y0 + 1, seed), Hash01(x0 + 1, y0 + 1, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        /// <summary>Well-mixed per-cell hash in [0,1] (no diagonal banding).</summary>
        public static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 144269504);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        public PowerSwitchInteractable PowerSwitch(string name, string theme, string poweredSprite, string unpoweredSprite, Vector2 position,
            string stableId, string objectiveId, string prompt, params MonoBehaviour[] consumers)
        {
            var go = Prop(name, theme, poweredSprite, position, false);
            go.layer = LayerMask.NameToLayer("Interactable");
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.radius = 0.6f;
            trigger.isTrigger = true;
            var visual = go.AddComponent<PowerSwitchVisual>();
            Set(visual, "spriteRenderer", go.GetComponent<SpriteRenderer>());
            Set(visual, "poweredSprite", SpriteAt(PropPath(theme, poweredSprite)));
            Set(visual, "unpoweredSprite", SpriteAt(PropPath(theme, unpoweredSprite)));
            if ((theme == "Prison" || theme == EarlyPrisonBreakerTheme) &&
                poweredSprite == "breaker_00" && unpoweredSprite == "breaker_03")
                ConfigurePrisonBreakerFrames(visual, theme);
            var power = go.AddComponent<PowerSwitchInteractable>();
            Set(power, "persistentId", stableId);
            Set(power, "objectiveId", objectiveId);
            Set(power, "prompt", prompt);
            Set(power, "session", Session);
            var all = new List<MonoBehaviour> { visual };
            all.AddRange(consumers);
            SetArray(power, "linkedConsumers", all.ToArray());
            Set(power, "baselinePowered", true);
            return power;
        }

        public static void ConfigurePrisonBreakerFrames(PowerSwitchVisual visual, string theme)
        {
            Set(visual, "transitionEarly", SpriteAt(PropPath(theme, "breaker_01")));
            Set(visual, "transitionLate", SpriteAt(PropPath(theme, "breaker_02")));
        }

        /// <summary>Wall-mounted security camera (Prison camera sprite) that sweeps and reports the player to guards.
        /// zRotation 0 looks north, 180 south. Static so hand-written builders (Level 2) share it.</summary>
        public static SecurityCamera SecurityCameraAt(string name, Vector2 position, float zRotation, LayerMask obstacleMask,
            PlayerStealthState player, float range = 6f, float fieldOfView = 60f)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            go.transform.rotation = Quaternion.Euler(0f, 0f, zRotation);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(PropPath("Prison", "camera_00"));
            renderer.sortingLayerName = "Actors";
            go.AddComponent<YSortRenderer>();
            var camera = go.AddComponent<SecurityCamera>();
            Set(camera, "player", player);
            Set(camera, "obstacleMask", obstacleMask);
            Set(camera, "fieldOfViewDegrees", fieldOfView);
            Set(camera, "detectionRange", range);
            Set(camera, "guardReportRadius", 15f);
            var cone = new GameObject("Clipped view cone", typeof(MeshFilter), typeof(MeshRenderer), typeof(SecurityCameraCone));
            cone.transform.SetParent(go.transform, false);
            cone.transform.localPosition = Vector3.zero;
            cone.GetComponent<SecurityCameraCone>().Configure(camera, obstacleMask);
            return camera;
        }

        public SecurityCamera SecurityCameraAt(string name, Vector2 position, float zRotation) =>
            SecurityCameraAt(name, position, zRotation, VisionMask, Player.GetComponent<PlayerStealthState>());

        private const int WallSortPrecision = 100;   // YSortRenderer's default precision

        /// <summary>
        /// A security camera mounted on a wall: the camera itself (vision origin, sweep pivot, view cone) stands on the floor
        /// cell under the wall, so its sight never starts inside the wall collider; its sprite becomes a static, smaller
        /// bracket camera on the wall at <paramref name="mountY"/>, lens turned towards the view (the sprite looks west).
        /// </summary>
        public SecurityCamera WallCameraAt(string name, Vector2 origin, float zRotation, float mountY)
        {
            var camera = SecurityCameraAt(name, origin, zRotation);
            var source = camera.GetComponent<SpriteRenderer>();
            var mount = new GameObject(name + " (wall mount)");
            mount.transform.position = new Vector3(origin.x, mountY, 0f);
            mount.transform.localScale = Vector3.one * 0.6f;
            var sprite = mount.AddComponent<SpriteRenderer>();
            sprite.sprite = source.sprite;
            sprite.sharedMaterial = source.sharedMaterial;
            sprite.sortingLayerName = source.sortingLayerName;
            sprite.flipX = zRotation > 180f;
            // Sort as if it stood just in front of the wall's foot (origin is 0.1 below it), not up at mountY behind the
            // house: otherwise the facade it hangs on draws over it once play starts and only the view cone shows.
            Set(mount.AddComponent<YSortRenderer>(), "orderOffset", Mathf.RoundToInt((mountY - origin.y) * WallSortPrecision) - 5);
            UnityEngine.Object.DestroyImmediate(camera.GetComponent<YSortRenderer>());
            UnityEngine.Object.DestroyImmediate(source);
            return camera;
        }

        public HidingSpot Hiding(GameObject go, string stableId, Vector2 exitPosition, string prompt = "Ẩn nấp")
        {
            go.layer = LayerMask.NameToLayer("Hiding");
            var hiding = go.AddComponent<HidingSpot>();
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 1f);
            trigger.offset = new Vector2(0f, 0.4f);
            var exit = new GameObject("Safe Hiding Exit");
            exit.transform.position = exitPosition;
            Set(hiding, "persistentId", stableId);
            Set(hiding, "exitPoint", exit.transform);
            Set(hiding, "prompt", prompt);
            return hiding;
        }

        public void DarkZone(Vector2 center, Vector2 size, string name = "Shadow - reduced visibility")
        {
            var go = new GameObject(name);
            go.transform.position = center;
            go.AddComponent<DarkZone>();
            var c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.size = size;
        }

        public MovementSurfaceZone Surface(string name, Vector2 center, Vector2 size, bool water, float speed)
        {
            var go = new GameObject(name);
            go.transform.position = center;
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            var c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.size = size;
            var zone = go.AddComponent<MovementSurfaceZone>();
            Set(zone, "zoneCollider", c);
            Set(zone, "water", water);
            Set(zone, "speedMultiplier", speed);
            return zone;
        }

        public BearTrapHazard BearTrap(string stableId, Vector2 position)
        {
            var go = new GameObject("Bear Trap " + stableId);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(PropPath("Forest", "bear_trap_00"));
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = -5;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.32f;
            var hazard = go.AddComponent<BearTrapHazard>();
            Set(hazard, "persistentId", stableId);
            Set(hazard, "hiddenTrapSprite", renderer);
            Set(hazard, "trapTrigger", trigger);
            SetArray(hazard, "frames", new[] { "bear_trap_00", "bear_trap_01", "bear_trap_02", "bear_trap_03" }
                .Select(frame => SpriteAt(PropPath("Forest", frame))).ToArray());
            var t = go.AddComponent<BearTrapTrigger>();
            Set(t, "hazard", hazard);
            Set(t, "trapCollider", trigger);
            var sensorObject = new GameObject("Reveal sensor");
            sensorObject.transform.SetParent(go.transform, false);
            sensorObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            var sensor = sensorObject.AddComponent<CircleCollider2D>();
            sensor.isTrigger = true;
            sensor.radius = 2f;
            var reveal = sensorObject.AddComponent<BearTrapRevealSensor>();
            Set(reveal, "hazard", hazard);
            Set(reveal, "revealRadius", 2f);
            Set(reveal, "sensor", sensor);
            return hazard;
        }

        public TripwireHazard Tripwire(string stableId, Vector2 position, bool horizontal)
        {
            var go = new GameObject("Tripwire " + stableId);
            go.transform.position = position;
            if (!horizontal) go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteAt(PropPath("Forest", "tripwire"));
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = -4;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.8f, 0.3f);
            var hazard = go.AddComponent<TripwireHazard>();
            Set(hazard, "persistentId", stableId);
            Set(hazard, "trigger", trigger);
            return hazard;
        }

        public ObjectiveRevealGroup Reveal(string objectiveId, GameObject[] show, GameObject[] hide = null, string untilObjectiveId = null)
        {
            var go = new GameObject("Reveal on " + objectiveId);
            var reveal = go.AddComponent<ObjectiveRevealGroup>();
            Set(reveal, "session", Session);
            Set(reveal, "objectiveId", objectiveId);
            SetArray(reveal, "showWhenComplete", show ?? Array.Empty<GameObject>());
            SetArray(reveal, "hideWhenComplete", hide ?? Array.Empty<GameObject>());
            if (!string.IsNullOrEmpty(untilObjectiveId)) Set(reveal, "untilObjectiveId", untilObjectiveId);
            return reveal;
        }

        public void AutoComplete(string objectiveId, string message)
        {
            var c = _sessionObject.AddComponent<ObjectiveAutoCompleter>();
            Set(c, "session", Session);
            Set(c, "objectiveId", objectiveId);
            Set(c, "completionMessage", message);
        }

        public void AutoAdvance(string objectiveId, float delay, string message)
        {
            var c = _sessionObject.AddComponent<CampaignAutoAdvance>();
            Set(c, "session", Session);
            Set(c, "transition", Transition);
            Set(c, "objectiveId", objectiveId);
            Set(c, "delaySeconds", delay);
            Set(c, "message", message);
        }

        public CampaignExitTrigger ExitTrigger(Vector2 position, Vector2 size)
        {
            var exit = new GameObject("Exit Passage");
            exit.layer = LayerMask.NameToLayer("Interactable");
            exit.transform.position = position;
            var c = exit.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.size = size;
            var trigger = exit.AddComponent<CampaignExitTrigger>();
            Set(trigger, "transitionService", Transition);
            return trigger;
        }

        /// <summary>Keeps the follow camera's view inside <paramref name="area"/> so the void past the map never shows.</summary>
        public void CameraBounds(Rect area)
        {
            var so = new SerializedObject(Camera.GetComponent<PixelCameraFollow>());
            so.FindProperty("bounds").rectValue = area;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A separate view area (an interior placed away from the map): the camera keeps to it while Rook is inside.</summary>
        public void CameraRoom(Rect area)
        {
            var so = new SerializedObject(Camera.GetComponent<PixelCameraFollow>());
            var rooms = so.FindProperty("rooms");
            rooms.arraySize++;
            rooms.GetArrayElementAtIndex(rooms.arraySize - 1).rectValue = area;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// A door on wall cell <paramref name="cell"/>: interact (E) to walk through to <paramref name="destination"/>. The
        /// wall tile there is swapped for the door's own 1×1 solid collider so the interact ray is not blocked by the wall.
        /// </summary>
        public DoorPortal Door(string name, Vector2Int cell, Vector2 destination, string stableId, string prompt)
        {
            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Interactable");
            go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
            Walls.SetTile(new Vector3Int(cell.x, cell.y, 0), null);
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            var door = go.AddComponent<DoorPortal>();
            Set(door, "persistentId", stableId);
            Set(door, "prompt", prompt);
            var so = new SerializedObject(door);
            so.FindProperty("destination").vector2Value = destination;
            so.ApplyModifiedPropertiesWithoutUndo();
            return door;
        }

        public Light2D PointLight(string name, Vector2 position, float radius, float intensity, Color color)
        {
            var go = new GameObject(name, typeof(Light2D));
            go.transform.position = position;
            var l = go.GetComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.pointLightOuterRadius = radius;
            l.intensity = intensity;
            l.color = color;
            return l;
        }

        // ------------------------------------------------------------------ finish
        public void Finish(LevelMapLayout layout, string summary)
        {
            SetArray(Coordinator, "checkpointAnchors", _anchors.ToArray());
            var relay = _sessionObject.AddComponent<ObjectiveCheckpointRelay>();
            Set(relay, "session", Session);
            Set(relay, "coordinator", Coordinator);
            var so = new SerializedObject(relay);
            var arr = so.FindProperty("checkpoints");
            arr.arraySize = _checkpointObjectives.Count;
            for (var i = 0; i < _checkpointObjectives.Count; i++)
            {
                arr.GetArrayElementAtIndex(i).FindPropertyRelative("objectiveId").stringValue = _checkpointObjectives[i].objectiveId;
                arr.GetArrayElementAtIndex(i).FindPropertyRelative("checkpointId").stringValue = _checkpointObjectives[i].checkpointId;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var chase = _sessionObject.AddComponent<GuardChaseSaveRelay>();
            Set(chase, "coordinator", Coordinator);
            SetArray(chase, "guards", Guards.ToArray());

            var projectile = SupportItemSceneBuilder.BuildProjectilePrefab();
            var supportItems = SupportItemSceneBuilder.ConfigurePlayer(Player, Session, Camera, VisionMask, projectile);
            Player.GetComponent<PlayerActionAnimator>().BindGameplayEvents(Player.GetComponent<PlayerInteractor>(), Session,
                Player.GetComponent<PlayerStealthState>(), supportItems);
            BreakoutUiBuilder.BuildLevelHud(Player, Session, Coordinator, layout);
            LevelPropDressing.Add(System.IO.Path.GetFileNameWithoutExtension(ScenePath));
            EditorSceneManager.MarkSceneDirty(Scene);
            EditorSceneManager.SaveScene(Scene, ScenePath);
            EnsureBuildScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Built " + LevelId + ": " + summary);
        }

        public static LevelMapLayout Layout(string title, Rect bounds, LevelMapRegion[] regions, LevelMapMarker[] markers)
        {
            // Every level shares one map style and fits its floorplan into the same boxes, centred.
            var aspect = bounds.width / bounds.height;
            var mini = new Vector2(Mathf.Min(121f, 61f * aspect), Mathf.Min(61f, 121f / aspect));
            var full = new Vector2(Mathf.Min(154f, 130f * aspect), Mathf.Min(130f, 154f / aspect));
            return new LevelMapLayout
            {
                levelTitle = title,
                miniMapTitle = "SƠ ĐỒ KHU VỰC",
                mapTitle = "SƠ ĐỒ " + title,
                worldBounds = bounds,
                miniMapContentPosition = new Vector2(8f, 14f) + (new Vector2(121f, 61f) - mini) * 0.5f,
                miniMapContentSize = mini,
                fullMapContentPosition = new Vector2(10f, 13f) + (new Vector2(154f, 130f) - full) * 0.5f,
                fullMapContentSize = full,
                regions = regions,
                markers = markers
            };
        }

        // ------------------------------------------------------------------ helpers
        private CheckpointAnchor MakeCheckpoint(string id, Transform safeSpawn, Vector2 position)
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

        public static Sprite SpriteAt(string path)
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
            throw new InvalidOperationException("Missing sprite " + name + " at " + path);
        }

        public static void EnsureBuildScene(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var scene in scenes)
                if (scene.path == path && scene.enabled) return;
            scenes.RemoveAll(scene => scene.path == path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static SerializedProperty Find(SerializedObject so, Object target, string property)
        {
            var p = so.FindProperty(property);
            if (p == null) throw new InvalidOperationException("Missing serialized field " + property + " on " + target.GetType().Name);
            return p;
        }

        public static void Set(Object target, string property, Object value) { var so = new SerializedObject(target); Find(so, target, property).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        public static void Set(Object target, string property, string value) { var so = new SerializedObject(target); Find(so, target, property).stringValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        public static void Set(Object target, string property, int value) { var so = new SerializedObject(target); Find(so, target, property).intValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        public static void Set(Object target, string property, float value) { var so = new SerializedObject(target); Find(so, target, property).floatValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        public static void Set(Object target, string property, bool value) { var so = new SerializedObject(target); Find(so, target, property).boolValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }

        public static void SetVectors(Object target, string property, Vector2[] values)
        {
            var so = new SerializedObject(target);
            var arr = Find(so, target, property);
            arr.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).vector2Value = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray<T>(Object target, string property, T[] values) where T : Object
        {
            var so = new SerializedObject(target);
            var arr = Find(so, target, property);
            arr.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
