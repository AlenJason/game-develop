using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Editor;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 10 layout contract from Docs/_specs/level10-harbor.md: rooms joined only by their corridors, the gate
    /// seals the yard until objective 1, the blocking container seals yard B until the crane lifts it, the pier gate seals
    /// the pier until objective 5, the pier water blocks.</summary>
    public sealed class Level10LayoutTests
    {
        private static readonly Vector2Int[] Cardinal = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        [Test]
        public void Layout_HasNineRoomsAndNineCorridors()
        {
            Assert.That(Level10Layout.Rooms.Length, Is.EqualTo(9));
            Assert.That(Level10Layout.Corridors.Length, Is.EqualTo(9));
        }

        [Test]
        public void Areas_DoNotOverlap_AndStayInsideBoundaryRing()
        {
            var owner = new Dictionary<Vector2Int, string>();
            var b = Level10Layout.Bounds;
            foreach (var (id, cells) in AllAreas())
            foreach (var c in cells)
            {
                Assert.That(owner.ContainsKey(c), Is.False, $"{id} overlaps {(owner.TryGetValue(c, out var o) ? o : "")} at {c}");
                owner[c] = id;
                Assert.That(c.x > b.Left && c.x < b.Right && c.y > b.Bottom && c.y < b.Top, Is.True, $"{id} touches the boundary at {c}");
            }
        }

        [Test]
        public void OnlyLinkedAreas_AreAdjacent()
        {
            var linked = new HashSet<(string, string)>();
            foreach (var k in Level10Layout.Corridors)
            {
                linked.Add((k.Id, k.From)); linked.Add((k.From, k.Id));
                linked.Add((k.Id, k.To)); linked.Add((k.To, k.Id));
            }

            var touching = new HashSet<(string, string)>();
            foreach (var cell in Level10Layout.WalkableCells())
            foreach (var d in Cardinal)
            {
                var a = Level10Layout.AreaAt(cell);
                var n = Level10Layout.AreaAt(cell + d);
                if (n == null || a == n) continue;
                Assert.That(linked.Contains((a, n)), Is.True, $"{a} and {n} touch at {cell} but are not linked");
                touching.Add((a, n));
            }

            foreach (var k in Level10Layout.Corridors)
            {
                Assert.That(touching.Contains((k.Id, k.From)), Is.True, $"{k.Id} does not reach {k.From}");
                Assert.That(touching.Contains((k.Id, k.To)), Is.True, $"{k.Id} does not reach {k.To}");
            }
        }

        [Test]
        public void WaterCells_AreInsideThePier_AndNotWalkable()
        {
            var walkable = Level10Layout.WalkableCells();
            foreach (var c in Level10Layout.Water.All())
            {
                Assert.That(walkable.Contains(c), Is.False, $"water {c} is walkable");
                Assert.That(Level10Layout.RoomById("R7").Area.Contains(c), Is.True, $"water {c} is outside the pier");
            }
        }

        [Test]
        public void EveryCell_IsReachableFromHarborRoad_WhenGateAndContainerAreOpen()
        {
            var walkable = Level10Layout.WalkableCells();
            Assert.That(Flood(walkable).Count, Is.EqualTo(walkable.Count), "Some cells are unreachable from R0.");
        }

        [Test]
        public void ClosedGate_KeepsPlayerOutOfTheYard()
        {
            var seen = Flood(Level10Layout.WalkableCells(gateOpen: false, containerMoved: false));
            Assert.That(seen.Select(Level10Layout.AreaAt).Distinct().OrderBy(id => id), Is.EqualTo(new[] { "C1", "R0", "R1" }));
        }

        [Test]
        public void BlockingContainer_SealsYardB_UntilMoved()
        {
            var seen = Flood(Level10Layout.WalkableCells(gateOpen: true, containerMoved: false));
            Assert.That(seen.Any(c => Level10Layout.AreaAt(c) == "R5"), Is.False, "R5 is reachable past the blocking container");
            Assert.That(seen.Any(c => Level10Layout.AreaAt(c) == "R7"), Is.True);
        }

        [Test]
        public void PierGate_SealsThePier_UntilOpened()
        {
            var seen = Flood(Level10Layout.WalkableCells(pierGateOpen: false));
            Assert.That(seen.Any(c => Level10Layout.AreaAt(c) == "R7"), Is.False, "R7 is reachable past the pier gate");
            Assert.That(seen.Any(c => Level10Layout.AreaAt(c) == "R8"), Is.True);
        }

        private const string ScenePath = "Assets/BreakoutIsle/Scenes/Level10_Harbor.unity";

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
                    if (gameplay && Level10Layout.IsCorridorCell(t.position)) offenders.Add(go.name + " @ " + (Vector2)t.position);
                }
                Assert.That(offenders, Is.Empty, "Corridors must only be for walking.");
            });
        }

        [Test]
        public void BuiltScene_PlacesObjectivesHidingAndCameraInTheirRooms()
        {
            WithScene(scene =>
            {
                var roots = scene.GetRootGameObjects();
                string RoomOf(Vector3 p)
                {
                    var cell = Vector2Int.FloorToInt(p);
                    return Level10Layout.Rooms.FirstOrDefault(r => r.Area.Contains(cell))?.Id;
                }
                string RoomOfNamed(string name)
                {
                    var go = roots.FirstOrDefault(g => g.name == name);
                    Assert.That(go, Is.Not.Null, name + " is missing");
                    return RoomOf(go.transform.position);
                }
                Assert.That(RoomOfNamed("Harbor Gate"), Is.EqualTo("R1"));
                Assert.That(RoomOfNamed("Pickaxe"), Is.EqualTo("R3"));
                Assert.That(RoomOfNamed("Crane Console"), Is.EqualTo("R4"));
                // The crane control box hangs on the container wall: foot on R4's top row, nothing solid in the room.
                var console = roots.First(g => g.name == "Crane Console");
                Assert.That(Mathf.FloorToInt(console.transform.position.y), Is.EqualTo(Level10Layout.RoomById("R4").Area.Top));
                Assert.That(console.GetComponent<SpriteRenderer>().sprite.name, Does.StartWith("crane_panel"));
                Assert.That(console.GetComponent<BoxCollider2D>(), Is.Null);
                Assert.That(RoomOfNamed("Blocking Container"), Is.EqualTo("R5"));
                Assert.That(RoomOfNamed("Buried Package"), Is.EqualTo("R5"));
                Assert.That(RoomOfNamed("Police Desk Key"), Is.EqualTo("R8"));
                Assert.That(RoomOfNamed("Pier Gate"), Is.EqualTo("R7"));
                Assert.That(RoomOfNamed("Escape Boat"), Is.EqualTo("R7"));
                var hiding = roots.SelectMany(r => r.GetComponentsInChildren<Gameplay.HidingSpot>(true)).Select(h => RoomOf(h.transform.position)).OrderBy(id => id);
                Assert.That(hiding, Is.EqualTo(new[] { "R0", "R3", "R6", "R8" }));
                var cameras = roots.SelectMany(r => r.GetComponentsInChildren<Gameplay.SecurityCamera>(true)).Select(c => RoomOf(c.transform.position));
                Assert.That(cameras, Is.EqualTo(new[] { "R3" }));
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<Gameplay.SupportItemPickup>(true)).Count(), Is.EqualTo(5));
            });
        }

        [Test]
        public void BuiltScene_HasSevenPolice_PlusHiddenPierPatrol_OnRoomCells()
        {
            WithScene(scene =>
            {
                var walkable = Level10Layout.WalkableCells();
                var guards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.GuardBrain>(true)).ToList();
                Assert.That(guards.Count(g => g.gameObject.activeSelf), Is.EqualTo(7));
                var pier = guards.Single(g => !g.gameObject.activeSelf);
                Assert.That(pier.name, Is.EqualTo("Pier Patrol"));
                foreach (var guard in guards)
                {
                    var points = new UnityEditor.SerializedObject(guard).FindProperty("patrolPoints");
                    Assert.That(points.arraySize, Is.GreaterThan(0), guard.name + " has no patrol route");
                    for (var i = 0; i < points.arraySize; i++)
                    {
                        var p = ((Transform)points.GetArrayElementAtIndex(i).objectReferenceValue).position;
                        var cell = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                        Assert.That(walkable.Contains(cell) && !Level10Layout.IsCorridorCell(p), Is.True,
                            $"{guard.name} waypoint {i} at {(Vector2)p} is not on a room cell");
                        Assert.That(p.x * 2f, Is.EqualTo(Mathf.Round(p.x * 2f)).Within(1e-3f), $"{guard.name} waypoint {i} is off the 0.5 m grid");
                        Assert.That(p.y * 2f, Is.EqualTo(Mathf.Round(p.y * 2f)).Within(1e-3f), $"{guard.name} waypoint {i} is off the 0.5 m grid");
                    }
                }
            });
        }

        private static void WithScene(System.Action<UnityEngine.SceneManagement.Scene> check)
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Level 10 scene has not been built yet.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try { check(scene); }
            finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
        }

        private static HashSet<Vector2Int> Flood(HashSet<Vector2Int> walkable)
        {
            var start = new Vector2Int(Level10Layout.Rooms[0].Area.Left, Level10Layout.Rooms[0].Area.Bottom);
            var seen = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Cardinal)
                    if (walkable.Contains(c + d) && seen.Add(c + d)) queue.Enqueue(c + d);
            }
            return seen;
        }

        private static IEnumerable<(string, IEnumerable<Vector2Int>)> AllAreas()
        {
            foreach (var r in Level10Layout.Rooms) yield return (r.Id, r.Area.All());
            foreach (var k in Level10Layout.Corridors) yield return (k.Id, k.Parts.SelectMany(p => p.All()));
        }
    }
}
