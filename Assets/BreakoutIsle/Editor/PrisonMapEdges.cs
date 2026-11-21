using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    internal static class PrisonMapEdges
    {
        public static void Apply(Tilemap walls, Func<Vector3Int, bool> isFloor, TileBase wall)
        {
            var north = Load("north");
            var east = Load("east");
            var west = Load("west");
            var northEast = Load("north_east");
            var northWest = Load("north_west");
            var southEast = Load("south_east");
            var southWest = Load("south_west");
            var bothSides = Load("east_west");

            foreach (var cell in walls.cellBounds.allPositionsWithin)
            {
                if (walls.GetTile(cell) != wall) continue;
                var northOpen = isFloor(cell + Vector3Int.up);
                var southOpen = isFloor(cell + Vector3Int.down);
                var eastOpen = isFloor(cell + Vector3Int.right);
                var westOpen = isFloor(cell + Vector3Int.left);
                TileBase variant = (northOpen, southOpen, eastOpen, westOpen) switch
                {
                    (_, _, true, true) => bothSides,
                    (_, true, true, _) => southEast,
                    (_, true, _, true) => southWest,
                    (true, false, true, _) => northEast,
                    (true, false, _, true) => northWest,
                    (_, false, true, _) => east,
                    (_, false, _, true) => west,
                    (true, false, _, _) => north,
                    _ => wall
                };
                if (variant != wall) walls.SetTile(cell, variant);
            }
        }

        private static Tile Load(string side)
        {
            var name = "wall_join_" + side;
            var path = $"Assets/BreakoutIsle/Tiles/Prison/{name}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/BreakoutIsle/Art/Environment/Prison/Tiles/{name}.png");
            if (sprite == null) throw new InvalidOperationException($"Missing prison wall sprite {name}.");
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }
    }
}
