using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    internal static class PrisonMapEdges
    {
        private static readonly (int x, int y, string suffix)[] Corners =
        {
            (1, 1, "north_east"), (-1, 1, "north_west"),
            (1, -1, "south_east"), (-1, -1, "south_west")
        };

        public static void CloseCorners(Tilemap floor, Tilemap walls, TileBase fence)
        {
            bool IsOpen(Vector3Int cell) => floor.HasTile(cell) && !walls.HasTile(cell);
            foreach (var cell in walls.cellBounds.allPositionsWithin)
            {
                if (floor.HasTile(cell) || walls.HasTile(cell) ||
                    IsOpen(cell + Vector3Int.up) || IsOpen(cell + Vector3Int.down) ||
                    IsOpen(cell + Vector3Int.left) || IsOpen(cell + Vector3Int.right))
                    continue;

                foreach (var (x, y, suffix) in Corners)
                {
                    if (!IsOpen(cell + new Vector3Int(x, y))) continue;
                    var side = walls.GetTile(cell + new Vector3Int(x, 0));
                    var end = walls.GetTile(cell + new Vector3Int(0, y));
                    if (!IsBoundary(side, fence) || !IsBoundary(end, fence)) continue;

                    // Decorative closure only. The authored blockers still determine the walkable area.
                    var tile = side == fence && end == fence
                        ? LevelKit.TileFromSprite("Yard", "fence_corner", LevelKit.PropPath("Yard", "fence_tile"), false)
                        : LevelKit.TileFromSprite("Prison", "wall_corner_" + suffix,
                            LevelKit.Root + "/Art/Environment/Prison/Tiles/wall_join_" + suffix + ".png", false);
                    walls.SetTile(cell, tile);
                    break;
                }
            }
            walls.CompressBounds();
            walls.RefreshAllTiles();
            EditorUtility.SetDirty(walls);
        }

        private static bool IsBoundary(TileBase tile, TileBase fence)
        {
            return tile is Tile solid && solid.colliderType == Tile.ColliderType.Grid &&
                (tile == fence || tile.name.StartsWith("wall_", StringComparison.Ordinal) ||
                 tile.name.StartsWith("boundary_", StringComparison.Ordinal));
        }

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
