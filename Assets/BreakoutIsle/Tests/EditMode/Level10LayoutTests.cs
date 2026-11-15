using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Editor;
using NUnit.Framework;
using UnityEngine;

namespace BreakoutIsle.Tests
{
    /// <summary>Level 10 layout contract from Docs/_specs/level10-harbor.md: rooms joined only by their corridors, the gate
    /// seals the yard until objective 1, the blocking container seals yard B until objective 3, the pier water blocks.</summary>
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
