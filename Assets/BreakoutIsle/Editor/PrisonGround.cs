using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Material = BreakoutIsle.Editor.GroundTerrainTiles.Material;

namespace BreakoutIsle.Editor
{
    internal static class PrisonGround
    {
        private const string Decals = LevelKit.Root + "/Art/Environment/Prison/Tiles/";
        private const string Hazard = LevelKit.Root + "/Art/Environment/Yard/Level03Ground/yard_hazard_paint.png";

        public static void ApplyIndoor(Tilemap floor, Tilemap walls, int level)
        {
            var fence = level == 2 ? AssetDatabase.LoadAssetAtPath<Tile>(LevelKit.Root + "/Tiles/Yard/fence_tile.asset") : null;
            PrisonMapEdges.CloseCorners(floor, walls, fence);
            var layer = floor.transform.parent.Find("Ground Detail");
            var details = layer != null ? layer.GetComponent<Tilemap>() : MakeDetailLayer(floor);
            Apply(floor, walls, details, level == 1 ? LevelOneMaterial : LevelTwoMaterial, fence);
        }

        public static void Apply(Tilemap floor, Tilemap walls, Tilemap details, Func<int, int, Material> materialAtVertex,
            TileBase fence)
        {
            var terrain = new GroundTerrainTiles();
            var positions = new List<Vector3Int>();
            var replacements = new List<TileBase>();
            var decals = new Dictionary<string, Tile>();
            foreach (var cell in floor.cellBounds.allPositionsWithin)
            {
                var original = floor.GetTile(cell);
                if (original == null) continue;

                positions.Add(cell);
                replacements.Add(terrain.GetTile(cell, materialAtVertex));
                var name = original.name switch
                {
                    "floor_warning" => "hazard",
                    "floor_drain" or "floor_dark_drain" => "drain",
                    "floor_office_threshold" => "office_strip",
                    _ => null
                };
                if (name == null) continue;

                if (!decals.TryGetValue(name, out var decal))
                {
                    decal = name == "hazard"
                        ? LevelKit.TileFromSprite("Yard", "yard_hazard_paint", Hazard, false)
                        : LevelKit.TileFromSprite("Prison", "ground_" + name, Decals + "ground_" + name + ".png", false);
                    decals.Add(name, decal);
                }
                details.SetTile(cell, decal);
            }

            if (fence != null)
            {
                foreach (var cell in walls.cellBounds.allPositionsWithin)
                {
                    var boundary = walls.GetTile(cell);
                    if ((boundary != fence && boundary?.name != "fence_corner") || floor.HasTile(cell)) continue;

                    positions.Add(cell);
                    replacements.Add(terrain.GetTile(cell, materialAtVertex));
                }
            }

            floor.ClearAllTiles();
            floor.SetTiles(positions.ToArray(), replacements.ToArray());
            floor.CompressBounds();
            details.CompressBounds();
            floor.RefreshAllTiles();
            details.RefreshAllTiles();
            EditorUtility.SetDirty(floor);
            EditorUtility.SetDirty(details);
        }

        private static Tilemap MakeDetailLayer(Tilemap floor)
        {
            var layer = new GameObject("Ground Detail", typeof(Tilemap), typeof(TilemapRenderer));
            layer.transform.SetParent(floor.transform.parent, false);
            layer.layer = floor.gameObject.layer;
            var source = floor.GetComponent<TilemapRenderer>();
            var renderer = layer.GetComponent<TilemapRenderer>();
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder + 10;
            return layer.GetComponent<Tilemap>();
        }

        private static Material LevelOneMaterial(int x, int y)
        {
            if (x >= 40 && y >= 12 && y <= 15) return Material.Dark;
            if (x >= 7 && x <= 20 && y >= 11 && y <= 12) return Material.Dark;
            if (x >= 10 && x <= 17 && y >= 2 && y <= 5 ||
                x >= 10 && x <= 12 && y >= 6 && y <= 7)
                return Material.Dark;
            return Material.Stone;
        }

        private static Material LevelTwoMaterial(int x, int y)
        {
            if (x >= 38) return Material.Concrete;
            if (x >= 23 && x <= 36 && (y <= 6 || x <= 24 && y <= 9)) return Material.Damp;
            return Material.Stone;
        }
    }
}
