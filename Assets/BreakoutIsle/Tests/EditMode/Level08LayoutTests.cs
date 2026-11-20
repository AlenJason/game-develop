using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Editor;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 8 layout contract from Docs/_specs/level08-sewer.md: rooms joined only by their corridors, water
    /// channels block walking, and the barrier seals R6/R7 until the valves are open.</summary>
    public sealed class Level08LayoutTests
    {
        private static readonly Vector2Int[] Cardinal = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        [Test]
        public void Layout_HasEightRoomsAndNineCorridors()
        {
            Assert.That(Level08Layout.Rooms.Length, Is.EqualTo(8));
            Assert.That(Level08Layout.Corridors.Length, Is.EqualTo(9));
        }

        [Test]
        public void Areas_DoNotOverlap_AndStayInsideBoundaryRing()
        {
            var owner = new Dictionary<Vector2Int, string>();
            var b = Level08Layout.Bounds;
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
            foreach (var k in Level08Layout.Corridors)
            {
                linked.Add((k.Id, k.From)); linked.Add((k.From, k.Id));
                linked.Add((k.Id, k.To)); linked.Add((k.To, k.Id));
            }

            var touching = new HashSet<(string, string)>();
            foreach (var cell in Level08Layout.WalkableCells())
            foreach (var d in Cardinal)
            {
                var a = Level08Layout.AreaAt(cell);
                var n = Level08Layout.AreaAt(cell + d);
                if (n == null || a == n) continue;
                Assert.That(linked.Contains((a, n)), Is.True, $"{a} and {n} touch at {cell} but are not linked");
                touching.Add((a, n));
            }

            foreach (var k in Level08Layout.Corridors)
            {
                Assert.That(touching.Contains((k.Id, k.From)), Is.True, $"{k.Id} does not reach {k.From}");
                Assert.That(touching.Contains((k.Id, k.To)), Is.True, $"{k.Id} does not reach {k.To}");
            }
        }

        [Test]
        public void WaterCells_AreInsideRooms_AndNotWalkable()
        {
            var walkable = Level08Layout.WalkableCells();
            foreach (var w in Level08Layout.Water)
            foreach (var c in w.All())
            {
                Assert.That(walkable.Contains(c), Is.False, $"water {c} is walkable");
                Assert.That(Level08Layout.Rooms.Any(r => r.Area.Contains(c)), Is.True, $"water {c} is outside every room");
            }
            foreach (var bridge in Level08Layout.Bridges)
            foreach (var c in bridge.All())
                Assert.That(walkable.Contains(c), Is.True, $"bridge {c} is not walkable");
        }

        [Test]
        public void EveryCell_IsReachableFromEntrance_WhenBarrierIsOpen()
        {
            var walkable = Level08Layout.WalkableCells();
            Assert.That(Flood(walkable).Count, Is.EqualTo(walkable.Count), "Some cells are unreachable from R0.");
        }

        [Test]
        public void VaultAndExit_AreSealed_WhileBarrierIsClosed()
        {
            var seen = Flood(Level08Layout.WalkableCells(barrierOpen: false));
            foreach (var id in new[] { "R6", "R7", "C8" })
                Assert.That(seen.Any(c => Level08Layout.AreaAt(c) == id), Is.False, $"{id} is reachable with the barrier closed");
            Assert.That(seen.Any(c => Level08Layout.AreaAt(c) == "R5"), Is.True);
        }

        private const string ScenePath = "Assets/BreakoutIsle/Scenes/Level08_Sewer.unity";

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
                    if (gameplay && Level08Layout.IsCorridorCell(t.position)) offenders.Add(go.name + " @ " + (Vector2)t.position);
                }
                Assert.That(offenders, Is.Empty, "Corridors must only be for walking.");
            });
        }

        [Test]
        public void BuiltScene_PlacesValvesBarrierChestAndExitInTheirRooms()
        {
            WithScene(scene =>
            {
                string RoomOf(string name)
                {
                    var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                    Assert.That(go, Is.Not.Null, name + " is missing");
                    return Level08Layout.AreaAt(Vector2Int.FloorToInt(go.transform.position));
                }
                Assert.That(RoomOf("Valve Circle"), Is.EqualTo("R4"));
                Assert.That(RoomOf("Valve Triangle"), Is.EqualTo("R1"));
                Assert.That(RoomOf("Valve Square"), Is.EqualTo("R2"));
                Assert.That(RoomOf("Maintenance Chest Key"), Is.EqualTo("R5"));
                Assert.That(RoomOf("Sewer Barrier"), Is.EqualTo("R6"));
                Assert.That(RoomOf("Maintenance Chest"), Is.EqualTo("R6"));
                Assert.That(RoomOf("Market Outfall (closed)"), Is.EqualTo("R7"));
                var hiding = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.HidingSpot>(true))
                    .Select(h => Level08Layout.AreaAt(Vector2Int.FloorToInt(h.transform.position))).OrderBy(id => id);
                Assert.That(hiding, Is.EqualTo(new[] { "R2", "R5" }));
            });
        }

        [Test]
        public void BuiltScene_HasFivePolice_FourWithFlashlights_PatrollingDryRoomCells()
        {
            WithScene(scene =>
            {
                var walkable = Level08Layout.WalkableCells();
                var guards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Gameplay.GuardBrain>(true)).ToList();
                Assert.That(guards.Count, Is.EqualTo(5));
                Assert.That(guards.Count(g => g.GetComponentInChildren<Gameplay.GuardFlashlight>(true) != null), Is.EqualTo(4));
                foreach (var guard in guards)
                {
                    var points = new UnityEditor.SerializedObject(guard).FindProperty("patrolPoints");
                    Assert.That(points.arraySize, Is.GreaterThan(0), guard.name + " has no patrol route");
                    for (var i = 0; i < points.arraySize; i++)
                    {
                        var p = ((Transform)points.GetArrayElementAtIndex(i).objectReferenceValue).position;
                        var cell = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                        Assert.That(walkable.Contains(cell) && !Level08Layout.IsCorridorCell(p), Is.True,
                            $"{guard.name} waypoint {i} at {(Vector2)p} is not on a dry room cell");
                    }
                }
            });
        }

        private static void WithScene(System.Action<UnityEngine.SceneManagement.Scene> check)
        {
            if (!System.IO.File.Exists(ScenePath)) Assert.Ignore("Level 8 scene has not been built yet.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try { check(scene); }
            finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
        }

        private static HashSet<Vector2Int> Flood(HashSet<Vector2Int> walkable)
        {
            var start = new Vector2Int(Level08Layout.Rooms[0].Area.Left, Level08Layout.Rooms[0].Area.Bottom);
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

        [Test]
        public void NorthWalls_FitFullHeightAboveEveryTopRow()
        {
            var open = Level08Layout.WalkableCells();
            foreach (var w in Level08Layout.Water) foreach (var c in w.All()) open.Add(c);
            var faces = Level08Layout.NorthFaces();
            foreach (var c in open)
            {
                if (open.Contains(c + Vector2Int.up)) continue;
                for (var d = 1; d <= Level08Layout.FaceHeight + 1; d++) // two face rows, then the wall top
                {
                    var f = c + Vector2Int.up * d;
                    Assert.That(open.Contains(f), Is.False, $"north wall of {c} runs into open ground at {f}");
                    Assert.That(f.y < Level08Layout.Bounds.Top, Is.True, $"north wall of {c} leaves the map at {f}");
                }
                Assert.That(faces.ContainsKey(c + Vector2Int.up * (Level08Layout.FaceHeight + 1)), Is.False,
                    $"wall top above {c} is a face of another area");
            }
        }

        [Test]
        public void Valves_SitOnLowerNorthFace_AboveADryCellOfTheirRoom()
        {
            var faces = Level08Layout.NorthFaces();
            foreach (var (symbol, room, face) in Level08Layout.Valves)
            {
                Assert.That(faces.TryGetValue(face, out var row) && row == 1, Is.True, $"valve {symbol} is not on a lower north face");
                Assert.That(Level08Layout.AreaAt(face + Vector2Int.down), Is.EqualTo(room), $"valve {symbol} is not turned from {room}");
            }
        }

        private static IEnumerable<(string, IEnumerable<Vector2Int>)> AllAreas()
        {
            foreach (var r in Level08Layout.Rooms) yield return (r.Id, r.Area.All());
            foreach (var k in Level08Layout.Corridors) yield return (k.Id, k.Parts.SelectMany(p => p.All()));
        }
    }
}
