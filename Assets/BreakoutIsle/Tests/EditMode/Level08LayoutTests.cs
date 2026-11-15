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

        private static IEnumerable<(string, IEnumerable<Vector2Int>)> AllAreas()
        {
            foreach (var r in Level08Layout.Rooms) yield return (r.Id, r.Area.All());
            foreach (var k in Level08Layout.Corridors) yield return (k.Id, k.Parts.SelectMany(p => p.All()));
        }
    }
}
