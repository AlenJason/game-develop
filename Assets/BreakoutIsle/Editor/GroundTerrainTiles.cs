using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>Selects authored 32px ground sprites using the material at each of the cell's four vertices.</summary>
    internal sealed class GroundTerrainTiles
    {
        internal const string AssetPath = LevelKit.Root + "/Tiles/Yard/GroundTerrain.asset";

        internal enum Material { Dirt, Grass, Concrete, Utility, Stone, Dark, Damp }

        private readonly Dictionary<string, TileBase> _tiles = new Dictionary<string, TileBase>(StringComparer.Ordinal);

        public GroundTerrainTiles()
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetPath))
                if (asset is Tile tile && tile.sprite != null)
                    _tiles.Add(tile.sprite.name, tile);
        }

        public TileBase GetTile(Vector3Int cell, Func<int, int, Material> materialAtVertex)
        {
            var tl = materialAtVertex(cell.x, cell.y + 1);
            var tr = materialAtVertex(cell.x + 1, cell.y + 1);
            var bl = materialAtVertex(cell.x, cell.y);
            var br = materialAtVertex(cell.x + 1, cell.y);
            var first = (Material)Mathf.Min((int)tl, (int)tr, (int)bl, (int)br);
            var material = (Material)Mathf.Max((int)tl, (int)tr, (int)bl, (int)br);
            if (!IsPair(tl, first, material) || !IsPair(tr, first, material) ||
                !IsPair(bl, first, material) || !IsPair(br, first, material))
                throw new InvalidOperationException($"Ground tile {cell} touches three different materials.");

            var mask = (tl == material ? 1 : 0) | (tr == material ? 2 : 0) |
                (bl == material ? 4 : 0) | (br == material ? 8 : 0);
            var name = material.ToString().ToLowerInvariant();
            if (mask != 15)
                name = FormattableString.Invariant($"{first.ToString().ToLowerInvariant()}_{name}_{mask:00}");
            else
                name += VariantSuffix(cell);

            if (_tiles.TryGetValue(name, out var tile))
                return tile;
            throw new InvalidOperationException($"Missing ground sprite {name} in {AssetPath}.");
        }

        private static bool IsPair(Material value, Material first, Material second) => value == first || value == second;

        private static string VariantSuffix(Vector3Int cell)
        {
            var hash = unchecked((uint)(cell.x * 73856093 ^ cell.y * 19349663));
            hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
            return (hash >> 30) switch
            {
                1 => "_variant",
                2 => "_variant_2",
                3 => "_variant_3",
                _ => ""
            };
        }
    }
}
