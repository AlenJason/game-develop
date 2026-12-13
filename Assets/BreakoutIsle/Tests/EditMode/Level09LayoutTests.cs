using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Editor;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 9 layout contract from Docs/_specs/level09-night-market.md: rooms joined only by their corridors.</summary>
    public sealed class Level09LayoutTests
    {
        private static readonly Vector2Int[] Cardinal = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        [Test]
        public void Layout_HasTwelveRoomsAndTwelveCorridors()
        {
            Assert.That(Level09Layout.Rooms.Length, Is.EqualTo(12));
            Assert.That(Level09Layout.Corridors.Length, Is.EqualTo(12));
        }

        [Test]
        public void Areas_DoNotOverlap_AndStayInsideBoundaryRing()
        {
            var owner = new Dictionary<Vector2Int, string>();
            foreach (var (id, cells) in AllAreas())
            foreach (var c in cells)
            {
                Assert.That(owner.ContainsKey(c), Is.False, $"{id} overlaps {(owner.TryGetValue(c, out var o) ? o : "")} at {c}");
                owner[c] = id;
                var b = Level09Layout.IsInterior(id) ? Level09Layout.InteriorBounds : Level09Layout.Bounds;
                Assert.That(c.x > b.Left && c.x < b.Right && c.y > b.Bottom && c.y < b.Top, Is.True, $"{id} touches the boundary at {c}");
            }
        }

        [Test]
        public void OnlyLinkedAreas_AreAdjacent()
        {
            var linked = new HashSet<(string, string)>();
            foreach (var k in Level09Layout.Corridors)
            {
                linked.Add((k.Id, k.From)); linked.Add((k.From, k.Id));
                linked.Add((k.Id, k.To)); linked.Add((k.To, k.Id));
            }

            var touching = new HashSet<(string, string)>();
            foreach (var cell in Level09Layout.WalkableCells())
            foreach (var d in Cardinal)
            {
                var a = Level09Layout.AreaAt(cell);
                var n = Level09Layout.AreaAt(cell + d);
                if (n == null || a == n) continue;
                Assert.That(linked.Contains((a, n)), Is.True, $"{a} and {n} touch at {cell} but are not linked");
                touching.Add((a, n));
            }

            // The station door counts as touching (its inside lies away from the map).
            foreach (var d in Level09Layout.Doors)
            {
                Assert.That(Level09Layout.AreaAt(d.Outside), Is.EqualTo(d.OutsideArea), $"door {d.Id} outside cell");
                Assert.That(Level09Layout.AreaAt(d.Inside), Is.EqualTo(d.InsideArea), $"door {d.Id} inside cell");
                Assert.That(Level09Layout.AreaAt(d.OutsideWall), Is.Null, $"door {d.Id} outside wall is walkable");
                Assert.That(Level09Layout.AreaAt(d.InsideWall), Is.Null, $"door {d.Id} inside wall is walkable");
            }
            foreach (var k in Level09Layout.Corridors)
            {
                Assert.That(touching.Contains((k.Id, k.From)), Is.True, $"{k.Id} does not reach {k.From}");
                Assert.That(touching.Contains((k.Id, k.To)), Is.True, $"{k.Id} does not reach {k.To}");
            }
        }

        [Test]
        public void EveryCell_IsReachableFromSewerExit()
        {
            var walkable = Level09Layout.WalkableCells();
            Assert.That(Flood(walkable).Count, Is.EqualTo(walkable.Count), "Some cells are unreachable from R0.");
        }

        private const string ScenePath = "Assets/BreakoutIsle/Scenes/Level09_NightMarket.unity";

        [Test]
        public void BuiltScene_KeepsCorridorsFreeOfGameplayObjects()
        {
            WithScene(scene =>
            {
                var offenders = new List<string>();
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var go = t.gameObject;
                    var gameplay = go.GetComponent<Gameplay.IPlayerInteractable>() != null || go.GetComponent<Gameplay.HidingSpot>() != null ||
                                   go.GetComponent<Gameplay.CheckpointAnchor>() != null || go.GetComponent<Gameplay.DarkZone>() != null ||
                                   go.GetComponent<Gameplay.SupportItemPickup>() != null ||
                                   (go.GetComponent<SpriteRenderer>() != null && go.GetComponent<Gameplay.GuardBrain>() == null &&
                                    go.GetComponentInParent<Gameplay.PlayerInteractor>() == null && go.GetComponentInParent<Gameplay.GuardBrain>() == null);
                    if (gameplay && Level09Layout.IsCorridorCell(t.position)) offenders.Add(go.name + " @ " + (Vector2)t.position);
                }
                Assert.That(offenders, Is.Empty, "Corridors must only be for walking.");
            });
        }

        [Test]
        public void BuiltScene_PlacesBreakerPassAndGateInTheirRooms()
        {
            WithScene(scene =>
            {
                string RoomOf(string name)
                {
                    var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                    Assert.That(go, Is.Not.Null, name + " is missing");
                    return Level09Layout.AreaAt(Vector2Int.FloorToInt(go.transform.position));
                }
                Assert.That(RoomOf("Market Breaker"), Is.EqualTo("R11"));
                Assert.That(RoomOf("Harbor Pass"), Is.EqualTo("R6"));
                Assert.That(RoomOf("Harbor Gate"), Is.EqualTo("R10"));
                var hiding = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.HidingSpot>(true))
                    .Select(h => Level09Layout.AreaAt(Vector2Int.FloorToInt(h.transform.position))).OrderBy(id => id);
                Assert.That(hiding, Is.EqualTo(new[] { "R0", "R3", "R4" }));
            });
        }

        [Test]
        public void BuiltScene_ButcherWatchesTheStall_MeatOnlyStolenWhileSneaking()
        {
            Assert.That(Gameplay.SupportItemPickup.CanTake(requiresSneak: true, sneaking: false), Is.False);
            Assert.That(Gameplay.SupportItemPickup.CanTake(requiresSneak: true, sneaking: true), Is.True);
            Assert.That(Gameplay.SupportItemPickup.CanTake(requiresSneak: false, sneaking: false), Is.True);
            WithScene(scene =>
            {
                var all = scene.GetRootGameObjects();
                var butcher = all.FirstOrDefault(g => g.name == "Butcher");
                var meat = all.FirstOrDefault(g => g.name == "Alley Meat");
                Assert.That(butcher != null && butcher.GetComponent<Gameplay.CivilianWitness>() != null, Is.True, "butcher missing");
                Assert.That(meat, Is.Not.Null);
                Assert.That(Level09Layout.AreaAt(Vector2Int.FloorToInt(butcher.transform.position)), Is.EqualTo("R3"));
                Assert.That(Vector2.Distance(butcher.transform.position, meat.transform.position), Is.LessThan(2.5f));
                var pickup = new UnityEditor.SerializedObject(meat.GetComponent<Gameplay.SupportItemPickup>());
                Assert.That(pickup.FindProperty("requiresSneak").boolValue, Is.True);
                // The interactor rays from the player to the pickup's transform: no solid collider (the stall) may block it.
                Physics2D.SyncTransforms();
                bool Blocked(Vector2 target)
                {
                    var from = new Vector2(target.x, 5.4f);
                    return Physics2D.RaycastAll(from, Vector2.up, target.y - from.y)
                        .Any(h => !h.collider.isTrigger && !h.collider.transform.IsChildOf(meat.transform));
                }
                Assert.That(Blocked(new Vector2(17.4f, 6.75f)), Is.True, "sanity: the stall top is behind its collider");
                Assert.That(Blocked(meat.transform.position), Is.False, "the stall blocks the meat from the interactor");
            });
        }

        [Test]
        public void BuiltScene_WallCameras_DrawInFrontOfTheWallTheyHangOn()
        {
            WithScene(scene =>
            {
                var all = scene.GetRootGameObjects();
                var mounts = all.Where(g => g.name.EndsWith(" (wall mount)")).ToList();
                Assert.That(mounts.Count, Is.EqualTo(6));
                foreach (var mount in mounts)
                {
                    var camera = all.Single(g => g.name == mount.name.Replace(" (wall mount)", ""));
                    var sort = new UnityEditor.SerializedObject(mount.GetComponent<Gameplay.YSortRenderer>());
                    var order = Gameplay.YSortRenderer.SortingOrderForY(mount.transform.position.y, sort.FindProperty("precision").intValue,
                        sort.FindProperty("orderOffset").intValue);
                    var wallFoot = Gameplay.YSortRenderer.SortingOrderForY(camera.transform.position.y + 0.1f, sort.FindProperty("precision").intValue);
                    Assert.That(order, Is.GreaterThan(wallFoot), mount.name + " sorts behind its wall");
                }
            });
        }

        [Test]
        public void BuiltScene_TwoCamerasFlankTheStationDoor_ItsStepAlwaysInView()
        {
            WithScene(scene =>
            {
                var door = Level09Layout.Doors.Single(d => d.Id == "station");
                var step = new Vector2(door.Outside.x + 0.5f, door.Outside.y + 0.8f);       // where the player stands to press E
                var all = scene.GetRootGameObjects();
                foreach (var name in new[] { "Camera Station Door West", "Camera Station Door East" })
                {
                    var camera = all.FirstOrDefault(g => g.name == name);
                    Assert.That(camera, Is.Not.Null, name);
                    var so = new UnityEditor.SerializedObject(camera.GetComponent<Gameplay.SecurityCamera>());
                    var fov = so.FindProperty("fieldOfViewDegrees").floatValue;
                    var sweep = so.FindProperty("sweepArcDegrees").floatValue;
                    var range = so.FindProperty("detectionRange").floatValue;
                    var forward = (Vector2)(camera.transform.rotation * (Vector3)so.FindProperty("localForward").vector2Value);
                    var toStep = step - (Vector2)camera.transform.position;
                    Assert.That(toStep.magnitude, Is.LessThan(range), name + " cannot reach the door step");
                    Assert.That(Vector2.Angle(forward, toStep) + sweep / 2f, Is.LessThan(fov / 2f), name + " sweeps off the door step");
                }
            });
        }

        [Test]
        public void BuiltScene_StationReserves_LeaveOnlyForAFirecrackerOutside()
        {
            var station = new Rect(67, 2, 32, 27);
            Assert.That(Gameplay.FirecrackerCallOut.Answers(new Vector2(20.5f, 22f), 12f, station), Is.True, "firecracker in the square");
            Assert.That(Gameplay.FirecrackerCallOut.Answers(new Vector2(20.5f, 22f), 10f, station), Is.False, "a bottle is not enough");
            Assert.That(Gameplay.FirecrackerCallOut.Answers(new Vector2(72f, 20f), 12f, station), Is.False, "a bang inside the station");
            WithScene(scene =>
            {
                var callOut = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.FirecrackerCallOut>(true)).Single();
                var so = new UnityEditor.SerializedObject(callOut);
                var reserves = so.FindProperty("reserves");
                Assert.That(reserves.arraySize, Is.EqualTo(2));
                for (var i = 0; i < reserves.arraySize; i++)
                {
                    var guard = (GameObject)reserves.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.That(guard.GetComponent<Gameplay.GuardBrain>(), Is.Not.Null);
                    var area = Level09Layout.AreaAt(Vector2Int.FloorToInt(guard.transform.position));
                    Assert.That(area == "R5" || area == "R6", Is.True, guard.name + " is not inside the station");
                    Assert.That(so.FindProperty("ignoredArea").rectValue.Contains(guard.transform.position), Is.True);
                }
                Assert.That(so.FindProperty("persistentId").stringValue, Is.Not.Empty);
            });
        }

        [Test]
        public void Firecracker_GoesOffWithABangAndABurst()
        {
            var firecracker = SupportItemSceneBuilder.DefaultProfiles().Single(p => p.itemId == "firecracker");
            Assert.That(firecracker.fuseSeconds, Is.EqualTo(3f));
            Assert.That(firecracker.landingSound, Is.EqualTo("throw.firecracker"));
            Assert.That(firecracker.burstFrames, Has.Length.EqualTo(6));
            foreach (var frame in firecracker.burstFrames)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.pixelsPerUnit, Is.EqualTo(32f), frame.name);
                Assert.That(frame.pivot.y / frame.rect.height, Is.EqualTo(0.25f).Within(0.01f), "burst rises from the ground");
                Assert.That(frame.texture.filterMode, Is.EqualTo(FilterMode.Point), frame.name);
            }
        }

        [Test]
        public void BuiltScene_HarborPassLiesOnTheRecordsDesk_TakenFromItsFrontEdge()
        {
            WithScene(scene =>
            {
                var all = scene.GetRootGameObjects();
                var pass = all.FirstOrDefault(g => g.name == "Harbor Pass");
                var desk = all.FirstOrDefault(g => g.name == "Records Desk");
                Assert.That(pass != null && desk != null, Is.True, "pass or desk missing");
                var look = new UnityEditor.SerializedObject(pass.GetComponent<Gameplay.QuestPickup>())
                    .FindProperty("spriteRenderer").objectReferenceValue as SpriteRenderer;
                Assert.That(look, Is.Not.Null);
                var top = desk.GetComponent<SpriteRenderer>().bounds;
                Assert.That(look.transform.position.y, Is.GreaterThan(desk.transform.position.y + 0.8f), "the pass is not on the desk top");
                Assert.That(top.Contains(new Vector3(look.transform.position.x, look.transform.position.y, top.center.z)), Is.True);
                Physics2D.SyncTransforms();
                var from = (Vector2)pass.transform.position + Vector2.down;
                var blocked = Physics2D.RaycastAll(from, Vector2.up, 1f)
                    .Any(h => !h.collider.isTrigger && !h.collider.transform.IsChildOf(pass.transform));
                Assert.That(blocked, Is.False, "the desk blocks the pass from the interactor");
            });
        }

        [Test]
        public void BuiltScene_HasSixPoliceOneDogFiveCivilians_PatrollingRoomCells()
        {
            WithScene(scene =>
            {
                var walkable = Level09Layout.WalkableCells();
                var all = scene.GetRootGameObjects();
                var guards = all.SelectMany(r => r.GetComponentsInChildren<Gameplay.GuardBrain>(true)).ToList();
                var dogs = all.SelectMany(r => r.GetComponentsInChildren<Gameplay.PoliceDogBrain>(true)).ToList();
                Assert.That(guards.Count, Is.EqualTo(8), "six police plus the two station reserves");
                Assert.That(dogs.Count, Is.EqualTo(1));
                Assert.That(all.SelectMany(r => r.GetComponentsInChildren<Gameplay.CivilianWitness>(true)).Count(), Is.GreaterThanOrEqualTo(5));
                foreach (var brain in guards.Cast<Component>().Concat(dogs))
                {
                    var points = new UnityEditor.SerializedObject(brain).FindProperty("patrolPoints");
                    Assert.That(points.arraySize, Is.GreaterThan(0), brain.name + " has no patrol route");
                    for (var i = 0; i < points.arraySize; i++)
                    {
                        var p = ((Transform)points.GetArrayElementAtIndex(i).objectReferenceValue).position;
                        var cell = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                        Assert.That(walkable.Contains(cell) && !Level09Layout.IsCorridorCell(p), Is.True,
                            $"{brain.name} waypoint {i} at {(Vector2)p} is not on a room cell");
                    }
                }
            });
        }

        [Test]
        public void BuiltScene_HasStandingCrowdInR1_WanderingStrollersInR2_WithNoBlockingColliders()
        {
            WithScene(scene =>
            {
                var crowds = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.CrowdCluster>(true)).ToList();
                var areas = crowds.Select(c => Level09Layout.AreaAt(Vector2Int.FloorToInt(c.transform.position))).ToList();
                Assert.That(areas.Count(a => a == "R1"), Is.EqualTo(1), "one standing crowd in R1");
                Assert.That(areas.Count(a => a == "R2"), Is.GreaterThanOrEqualTo(5), "strollers wander R2");
                foreach (var crowd in crowds)
                {
                    Assert.That(crowd.GetComponent<Gameplay.DarkZone>(), Is.Not.Null, crowd.name + " does not hide the player");
                    var standing = crowd.name == "Crowd A";
                    Assert.That(crowd.GetComponentsInChildren<Gameplay.CivilianWitness>().Length, Is.GreaterThanOrEqualTo(standing ? 3 : 1));
                    foreach (var c in crowd.GetComponentsInChildren<Collider2D>(true))
                        Assert.That(c.isTrigger, Is.True, $"{c.name} in {crowd.name} blocks movement");
                    var wander = new UnityEditor.SerializedObject(crowd).FindProperty("wanderArea").rectValue;
                    Assert.That(wander.width > 0f, Is.EqualTo(!standing), crowd.name + " wanders on its own");
                }
            });
        }

        private static void WithScene(System.Action<UnityEngine.SceneManagement.Scene> check)
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Level 9 scene has not been built yet.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try { check(scene); }
            finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
        }

        private static HashSet<Vector2Int> Flood(HashSet<Vector2Int> walkable)
        {
            var start = new Vector2Int(Level09Layout.Rooms[0].Area.Left, Level09Layout.Rooms[0].Area.Bottom);
            var seen = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Cardinal)
                    if (walkable.Contains(c + d) && seen.Add(c + d)) queue.Enqueue(c + d);
                foreach (var door in Level09Layout.Doors)
                {
                    if (c == door.Outside && seen.Add(door.Inside)) queue.Enqueue(door.Inside);
                    if (c == door.Inside && seen.Add(door.Outside)) queue.Enqueue(door.Outside);
                }
            }
            return seen;
        }

        private static IEnumerable<(string, IEnumerable<Vector2Int>)> AllAreas()
        {
            foreach (var r in Level09Layout.Rooms) yield return (r.Id, r.Area.All());
            foreach (var k in Level09Layout.Corridors) yield return (k.Id, k.Parts.SelectMany(p => p.All()));
        }
    }
}
