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
        public void Layout_HasEightRoomsAndNineCorridors()
        {
            Assert.That(Level07Layout.Rooms.Length, Is.EqualTo(8));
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
                var b = Level07Layout.Bounds;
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
            }
            Assert.That(seen.Count, Is.EqualTo(walkable.Count), "Some cells are unreachable from R0.");
        }

        private static IEnumerable<(string, IEnumerable<Vector2Int>)> AllAreas()
        {
            foreach (var r in Level07Layout.Rooms) yield return (r.Id, r.Area.All());
            foreach (var k in Level07Layout.Corridors) yield return (k.Id, k.Parts.SelectMany(p => p.All()));
        }
    }
}
