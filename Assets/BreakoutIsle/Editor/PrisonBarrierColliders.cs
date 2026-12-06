using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    internal static class PrisonBarrierColliders
    {
        private const int PixelsPerCell = 32;
        private const int WallLeft = 9;
        private const int WallRight = 23;
        private const int WallBack = 21;
        private const int BarrierFoot = -15;
        private const int FenceBack = -7;
        private const int FenceCenter = (BarrierFoot + FenceBack) / 2;

        internal static void Build(Tilemap tiles, HashSet<Vector3Int> masonry, HashSet<Vector3Int> boundary,
            bool hasVent)
        {
            var old = tiles.transform.Find("Wall and fence footprints");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Wall and fence footprints", typeof(Rigidbody2D),
                typeof(CompositeCollider2D), typeof(PolygonCollider2D)) { layer = tiles.gameObject.layer };
            root.transform.SetParent(tiles.transform, false);
            root.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var composite = root.GetComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Manual;
            var source = root.GetComponent<PolygonCollider2D>();
            var occupied = new SortedDictionary<int, HashSet<int>>();

            foreach (var cell in tiles.cellBounds.allPositionsWithin)
            {
                if (!boundary.Contains(cell)) continue;
                var wall = masonry.Contains(cell);
                var mask = wall ? PrisonWallVisuals.WallMask(cell, boundary) :
                    PrisonWallVisuals.FenceMask(cell, masonry, boundary);
                var north = (mask & 1) != 0;
                var east = (mask & 2) != 0;
                var south = (mask & 4) != 0;
                var west = (mask & 8) != 0;

                // The vent has a separate recessed floor and grille fitted to its authored cell edges.
                if (hasVent && cell.x >= 6 && cell.x <= 20 && cell.y >= 10)
                {
                    Add(cell, 0, 0, 32, 32);
                    continue;
                }

                if (wall)
                {
                    // Put the south edge at the last brick course and keep the back edge under the coping.
                    if (east || west)
                        Add(cell, west ? 0 : WallLeft, BarrierFoot, east ? 32 : WallRight, WallBack);
                    if (north || south || !(east || west))
                        Add(cell, WallLeft, south ? BarrierFoot : 11, WallRight, north ? 32 : WallBack);
                }
                else
                {
                    // Horizontal mesh meets the ground at the feet of the posts. Side panels use the narrow spine.
                    if (east || west || !(north || south))
                        Add(cell, west ? 0 : 13, BarrierFoot, east ? 32 : 19, FenceBack);
                    if (north || south)
                        Add(cell, 13, south ? FenceCenter - 32 : BarrierFoot, 19, north ? 17 : FenceBack);
                }
            }

            var pieces = BuildPaths(occupied, tiles.CellToLocal(Vector3Int.zero));
            source.pathCount = pieces.Count;
            for (var i = 0; i < pieces.Count; i++) source.SetPath(i, pieces[i]);
            source.compositeOperation = Collider2D.CompositeOperation.Merge;
            composite.GenerateGeometry();
            tiles.GetComponent<TilemapCollider2D>().enabled = false;

            void Add(Vector3Int cell, int left, int bottom, int right, int top)
            {
                for (var y = cell.y * PixelsPerCell + bottom; y < cell.y * PixelsPerCell + top; y++)
                {
                    if (!occupied.TryGetValue(y, out var row)) occupied.Add(y, row = new HashSet<int>());
                    for (var x = cell.x * PixelsPerCell + left; x < cell.x * PixelsPerCell + right; x++)
                        row.Add(x);
                }
            }
        }

        private static List<Vector2[]> BuildPaths(SortedDictionary<int, HashSet<int>> occupied, Vector2 origin)
        {
            // Union the strips before passing them to Unity. Overlapping polygon paths can create holes.
            var paths = new List<Vector2[]>();
            var active = new Dictionary<(int left, int right), int>();
            var previousY = int.MinValue;
            foreach (var (y, row) in occupied)
            {
                var next = new Dictionary<(int left, int right), int>();
                foreach (var span in Runs(row))
                {
                    if (y == previousY + 1 && active.Remove(span, out var bottom)) next.Add(span, bottom);
                    else next.Add(span, y);
                }
                foreach (var (span, bottom) in active) AddPath(span, bottom, previousY + 1);
                active = next;
                previousY = y;
            }
            foreach (var (span, bottom) in active) AddPath(span, bottom, previousY + 1);
            return paths;

            void AddPath((int left, int right) span, int bottom, int top)
            {
                paths.Add(new[]
                {
                    origin + new Vector2(span.left, bottom) / PixelsPerCell,
                    origin + new Vector2(span.left, top) / PixelsPerCell,
                    origin + new Vector2(span.right, top) / PixelsPerCell,
                    origin + new Vector2(span.right, bottom) / PixelsPerCell
                });
            }
        }

        private static IEnumerable<(int left, int right)> Runs(HashSet<int> row)
        {
            var start = int.MinValue;
            var end = start;
            foreach (var x in row.OrderBy(x => x))
            {
                if (x != end)
                {
                    if (start != int.MinValue) yield return (start, end);
                    start = x;
                }
                end = x + 1;
            }
            if (start != int.MinValue) yield return (start, end);
        }

        internal static void FitCutFence(BoxCollider2D leaf)
        {
            var depth = (FenceBack - BarrierFoot) / (float)PixelsPerCell;
            var offset = FenceCenter / (float)PixelsPerCell - .5f;
            leaf.size = new Vector2(3f, depth);
            leaf.offset = new Vector2(0f, offset);
            foreach (var (name, side) in new[] { ("West fence stub", -1f), ("East fence stub", 1f) })
            {
                var stub = leaf.transform.Find(name).GetComponent<BoxCollider2D>();
                stub.size = new Vector2(1.05f, depth);
                stub.offset = new Vector2(side * .25f, offset);
            }
        }
    }
}
