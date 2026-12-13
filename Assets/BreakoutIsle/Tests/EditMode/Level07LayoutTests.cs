using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Editor;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 7 layout contract from Docs/_specs/level07-shanty-town.md: rooms joined only by their corridors.</summary>
    public sealed class Level07LayoutTests
    {
        private static readonly Vector2Int[] Cardinal = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        [Test]
        public void Layout_HasNineRoomsAndNineCorridors()
        {
            Assert.That(Level07Layout.Rooms.Length, Is.EqualTo(9));       // 8 rooms + R8, the street before the pawnshop house
            Assert.That(Level07Layout.Corridors.Length, Is.EqualTo(9));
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
                var b = Level07Layout.IsInterior(id) ? Level07Layout.InteriorBounds : Level07Layout.Bounds;
                Assert.That(c.x > b.Left && c.x < b.Right && c.y > b.Bottom && c.y < b.Top, Is.True, $"{id} touches the boundary at {c}");
            }
        }

        [Test]
        public void OnlyLinkedAreas_AreAdjacent()
        {
            var linked = new HashSet<(string, string)>();
            foreach (var k in Level07Layout.Corridors)
            {
                linked.Add((k.Id, k.From)); linked.Add((k.From, k.Id));
                linked.Add((k.Id, k.To)); linked.Add((k.To, k.Id));
            }

            var touching = new HashSet<(string, string)>();
            foreach (var cell in Level07Layout.WalkableCells())
            foreach (var d in Cardinal)
            {
                var a = Level07Layout.AreaAt(cell);
                var b = Level07Layout.AreaAt(cell + d);
                if (b == null || a == b) continue;
                Assert.That(linked.Contains((a, b)), Is.True, $"{a} and {b} touch at {cell} but are not linked");
                touching.Add((a, b));
            }

            // A door across a wall counts as touching (the shop interior lies away from the map).
            foreach (var d in Level07Layout.Doors)
            {
                Assert.That(Level07Layout.AreaAt(d.Outside), Is.EqualTo(d.OutsideArea), $"door {d.Id} outside cell");
                Assert.That(Level07Layout.AreaAt(d.Inside), Is.EqualTo(d.InsideArea), $"door {d.Id} inside cell");
                touching.Add((d.OutsideArea, d.InsideArea)); touching.Add((d.InsideArea, d.OutsideArea));
            }
            foreach (var k in Level07Layout.Corridors)
            {
                Assert.That(touching.Contains((k.Id, k.From)), Is.True, $"{k.Id} does not reach {k.From}");
                Assert.That(touching.Contains((k.Id, k.To)), Is.True, $"{k.Id} does not reach {k.To}");
            }
        }

        [Test]
        public void EveryCell_IsReachableFromTruckYard()
        {
            var walkable = Level07Layout.WalkableCells();
            var start = new Vector2Int(Level07Layout.Rooms[0].Area.Left, Level07Layout.Rooms[0].Area.Bottom);
            var seen = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Cardinal)
                    if (walkable.Contains(c + d) && seen.Add(c + d)) queue.Enqueue(c + d);
                foreach (var door in Level07Layout.Doors)
                {
                    if (c == door.Outside && seen.Add(door.Inside)) queue.Enqueue(door.Inside);
                    if (c == door.Inside && seen.Add(door.Outside)) queue.Enqueue(door.Outside);
                }
            }
            Assert.That(seen.Count, Is.EqualTo(walkable.Count), "Some cells are unreachable from R0.");
        }

        [Test]
        public void BuiltScene_KeepsCorridorsFreeOfGameplayObjects()
        {
            const string path = "Assets/BreakoutIsle/Scenes/Level07_ShantyTown.unity";
            if (!System.IO.File.Exists(path)) Assert.Ignore("Level 7 scene has not been built yet.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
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
                    if (gameplay && Level07Layout.IsCorridorCell(t.position)) offenders.Add(go.name + " @ " + (Vector2)t.position);
                }
                Assert.That(offenders, Is.Empty, "Corridors must only be for walking.");
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BuiltScene_HasFourGuardsPatrollingWalkableRoomCells()
        {
            const string path = "Assets/BreakoutIsle/Scenes/Level07_ShantyTown.unity";
            if (!System.IO.File.Exists(path)) Assert.Ignore("Level 7 scene has not been built yet.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var walkable = Level07Layout.WalkableCells();
                var guards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.GuardBrain>(true)).ToList();
                Assert.That(guards.Count, Is.EqualTo(4));
                foreach (var guard in guards)
                {
                    var points = new UnityEditor.SerializedObject(guard).FindProperty("patrolPoints");
                    Assert.That(points.arraySize, Is.GreaterThan(0), guard.name + " has no patrol route");
                    for (var i = 0; i < points.arraySize; i++)
                    {
                        var p = ((Transform)points.GetArrayElementAtIndex(i).objectReferenceValue).position;
                        var cell = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                        Assert.That(walkable.Contains(cell) && !Level07Layout.IsCorridorCell(p), Is.True,
                            $"{guard.name} waypoint {i} at {(Vector2)p} is not on a room cell");
                    }
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BuiltScene_PlacesOneCivilianInLaundryAndTheMarketInSquare()
        {
            const string path = "Assets/BreakoutIsle/Scenes/Level07_ShantyTown.unity";
            if (!System.IO.File.Exists(path)) Assert.Ignore("Level 7 scene has not been built yet.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var rooms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.CivilianWitness>(true))
                    .Where(c => c.GetComponent<Gameplay.PawnshopOwner>() == null)
                    .Select(c => Level07Layout.AreaAt(Vector2Int.FloorToInt(c.transform.position))).OrderBy(id => id).ToList();
                Assert.That(rooms, Is.EqualTo(new[] { "R1" }.Concat(Enumerable.Repeat("R3", 44))));   // 12 vendors + 18 buyers + 14 festival-goers
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static IEnumerable<(string, IEnumerable<Vector2Int>)> AllAreas()
        {
            foreach (var r in Level07Layout.Rooms) yield return (r.Id, r.Parts.SelectMany(p => p.All()));
            foreach (var k in Level07Layout.Corridors) yield return (k.Id, k.Parts.SelectMany(p => p.All()));
        }
    }
}
