using System;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace BreakoutIsle.Editor
{
    internal static class PrisonWallVisuals
    {
        internal const string TilesetPath = LevelKit.Root + "/Tiles/Prison/PrisonWallCoping.asset";
        private const string RootName = "Prison Wall Visuals";
        // In the 32px atlas the coping ends 11 pixels above the cell's south edge.
        private const float FaceTop = 11f / 32f;
        private const float FaceHeight = 20f / 32f;
        private static readonly Vector3Int North = Vector3Int.up;
        private static readonly Vector3Int East = Vector3Int.right;
        private static readonly Vector3Int South = Vector3Int.down;
        private static readonly Vector3Int West = Vector3Int.left;

        public static void Build(Tilemap blockers)
        {
            var tiles = new Dictionary<string, Tile>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(TilesetPath))
                if (asset is Tile tile && tile.sprite != null)
                    tiles.Add(tile.sprite.name, tile);

            var masonry = new HashSet<Vector3Int>();
            var fence = new List<Vector3Int>();
            foreach (var cell in blockers.cellBounds.allPositionsWithin)
            {
                var tile = blockers.GetTile(cell);
                if (tile == null) continue;
                if (tile.name.StartsWith("wall_", StringComparison.Ordinal) ||
                    tile.name.StartsWith("boundary_", StringComparison.Ordinal))
                    masonry.Add(cell);
                else
                    fence.Add(cell);
            }
            if (masonry.Count == 0) return;

            // A fence cell between two perpendicular masonry runs is a masonry corner visually.
            // Its original blocker stays in place and the mesh starts at the next cell.
            var posts = fence.FindAll(cell =>
                (masonry.Contains(cell + North) || masonry.Contains(cell + South)) &&
                (masonry.Contains(cell + East) || masonry.Contains(cell + West)));
            masonry.UnionWith(posts);
            var boundary = new HashSet<Vector3Int>(masonry);
            boundary.UnionWith(fence);

            var parent = blockers.transform.parent;
            var previous = parent.Find(RootName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            var root = new GameObject(RootName);
            root.transform.SetParent(parent, false);
            var blockerRenderer = blockers.GetComponent<TilemapRenderer>();
            var material = blockerRenderer.sharedMaterial;
            CopyFenceArt(root.transform, blockers, blockerRenderer, masonry, tiles);
            blockerRenderer.enabled = false;
            AddGroundDetails(root.transform, parent.Find("Floor").GetComponent<Tilemap>(), masonry, tiles);
            var tops = new Dictionary<int, Tilemap>();
            var faces = new Dictionary<int, Tilemap>();
            foreach (var cell in blockers.cellBounds.allPositionsWithin)
            {
                if (!masonry.Contains(cell)) continue;
                var mask = WallMask(cell, boundary);
                if (!tops.TryGetValue(cell.y, out var top))
                {
                    var order = YSortRenderer.SortingOrderForY(cell.y + .5f, 100);
                    top = MakeLayer(root.transform, $"Top {cell.y}", order + 1, material);
                    tops.Add(cell.y, top);
                }
                top.SetTile(cell, tiles[$"cap_{mask:x}"]);

                if (!tiles.TryGetValue($"front_{mask:x}", out var faceTile)) continue;
                if (!faces.TryGetValue(cell.y, out var face))
                {
                    var order = YSortRenderer.SortingOrderForY(cell.y + FaceTop - FaceHeight, 100);
                    face = MakeLayer(root.transform, $"Face {cell.y}", order, material);
                    face.tileAnchor = new Vector3(.5f, FaceTop - .5f, 0f);
                    faces.Add(cell.y, face);
                }
                face.SetTile(cell, faceTile);
            }

            foreach (var top in tops.Values) top.CompressBounds();
            foreach (var face in faces.Values) face.CompressBounds();
            EditorUtility.SetDirty(blockerRenderer);
        }

        private static void CopyFenceArt(Transform parent, Tilemap blockers, TilemapRenderer source,
            HashSet<Vector3Int> masonry, Dictionary<string, Tile> tiles)
        {
            Tilemap fence = null;
            Tilemap mounts = null;
            foreach (var cell in blockers.cellBounds.allPositionsWithin)
            {
                var tile = blockers.GetTile(cell);
                if (tile == null || masonry.Contains(cell)) continue;
                if (fence == null)
                    fence = MakeLayer(parent, "Fence tiles", source.sortingOrder, source.sharedMaterial, source.sortingLayerName);
                fence.SetTile(cell, tile);
                fence.SetTileFlags(cell, TileFlags.None);
                fence.SetTransformMatrix(cell, blockers.GetTransformMatrix(cell));
                fence.SetColor(cell, blockers.GetColor(cell));
                var mask = WallMask(cell, masonry);
                if (mask == 0) continue;
                if (mounts == null)
                    mounts = MakeLayer(parent, "Fence mounts", source.sortingOrder + 1, source.sharedMaterial,
                        source.sortingLayerName);
                mounts.SetTile(cell, tiles[$"tie_{mask:x}"]);
            }
            if (fence != null) fence.CompressBounds();
            if (mounts != null) mounts.CompressBounds();
        }

        private static void AddGroundDetails(Transform parent, Tilemap floor, HashSet<Vector3Int> masonry,
            Dictionary<string, Tile> tiles)
        {
            var floorRenderer = floor.GetComponent<TilemapRenderer>();
            for (var quadrant = 0; quadrant < 4; quadrant++)
            {
                var dx = quadrant % 2 == 0 ? -1 : 1;
                var dy = quadrant < 2 ? -1 : 1;
                var ground = MakeLayer(parent, $"Ground at wall foot {quadrant}", floorRenderer.sortingOrder - 1,
                    floorRenderer.sharedMaterial, floorRenderer.sortingLayerName);
                ground.tileAnchor = new Vector3(.5f + dx * .25f, .5f + dy * .25f, 0f);
                foreach (var cell in masonry)
                {
                    if (floor.HasTile(cell)) continue;
                    var acrossX = cell + new Vector3Int(dx, 0);
                    var acrossY = cell + new Vector3Int(0, dy);
                    var neighbour = (masonry.Contains(acrossX) ? null : floor.GetTile<Tile>(acrossX)) ??
                                    (masonry.Contains(acrossY) ? null : floor.GetTile<Tile>(acrossY)) ??
                                    floor.GetTile<Tile>(cell + new Vector3Int(dx, dy));
                    if (neighbour?.sprite == null) continue;
                    var spriteName = neighbour.sprite.name;
                    var separator = spriteName.IndexOf('_');
                    var name = separator < 0 ? spriteName : spriteName.Substring(0, separator);
                    if (!tiles.TryGetValue($"skirt_{name}_{quadrant}", out var tile))
                        tile = tiles[$"skirt_stone_{quadrant}"];
                    ground.SetTile(cell, tile);
                }
                ground.CompressBounds();
            }
        }

        private static Tilemap MakeLayer(Transform parent, string name, int order, Material material, string sorting = "Actors")
        {
            var layer = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            layer.transform.SetParent(parent, false);
            var renderer = layer.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = sorting;
            renderer.sortingOrder = order;
            return layer.GetComponent<Tilemap>();
        }

        private static int WallMask(Vector3Int cell, HashSet<Vector3Int> walls)
        {
            var north = walls.Contains(cell + North);
            var east = walls.Contains(cell + East);
            var south = walls.Contains(cell + South);
            var west = walls.Contains(cell + West);
            return (north ? 1 : 0) | (east ? 2 : 0) | (south ? 4 : 0) | (west ? 8 : 0);
        }
    }
}
