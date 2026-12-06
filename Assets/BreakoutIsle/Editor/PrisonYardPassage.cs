using UnityEngine;
using UnityEngine.Tilemaps;
using Material = BreakoutIsle.Editor.GroundTerrainTiles.Material;

namespace BreakoutIsle.Editor
{
    internal static class PrisonYardPassage
    {
        internal static readonly Vector3Int LaundryGate = new Vector3Int(37, 13);
        internal static readonly Vector3Int YardGate = new Vector3Int(9, -2);
        private static readonly Vector2 HandoffOffset = new Vector2(2.5f, .5f);

        internal static Vector2 GateCenter(Vector3Int gate) => (Vector2)(Vector3)gate + Vector2.one * .5f;
        internal static Vector2 Handoff(Vector3Int gate) => (Vector2)(Vector3)gate + HandoffOffset;

        internal static (Vector3Int GateJoint, Vector3Int End) FenceArt(Vector3Int gate) =>
            (gate + new Vector3Int(0, 2), gate + new Vector3Int(2, 2));

        internal static void InstallNorthFence(Tilemap walls, Tile fence, Vector3Int gate)
        {
            for (var x = -1; x <= 2; x++) walls.SetTile(gate + new Vector3Int(x, 2), fence);
            walls.SetTile(gate + new Vector3Int(-1, 3), fence);
        }

        internal static void LayLaundryApproach(Tilemap floor, Tilemap walls, Tile concrete, Tile fence, Tile wall)
        {
            // The laundry previews the same lane and north turn that the player enters in the yard.
            var gate = LaundryGate;
            for (var x = 1; x <= 11; x++)
            for (var y = -4; y <= 5; y++)
            {
                var cell = gate + new Vector3Int(x, y);
                var lane = x <= 6 && y >= -1 && y <= 1;
                var turn = x >= 4 && x <= 6 && y >= 2 && y <= 3;
                floor.SetTile(cell, lane || turn ? concrete : null);
                var south = x <= 7 && y == -2;
                var east = x == 7 && y >= -1 && y <= 4;
                var north = x >= 4 && x <= 6 && y == 4;
                walls.SetTile(cell, south || east || north ? fence : null);
            }
            walls.SetTile(gate + new Vector3Int(-2, 3), wall);
            InstallNorthFence(walls, fence, gate);
            walls.SetTile(gate + new Vector3Int(0, -2), fence);
        }

        internal static void ApplyArt(Tilemap floor, Tilemap walls, Tilemap details, Vector3Int gate)
        {
            var terrain = new GroundTerrainTiles();
            var hazard = LevelKit.TileFromSprite("Yard", "yard_hazard_paint",
                LevelKit.Root + "/Art/Environment/Yard/Level03Ground/yard_hazard_paint.png", false);
            for (var x = -1; x <= 7; x++)
            for (var y = -2; y <= 4; y++)
            {
                var local = new Vector3Int(x, y);
                var cell = gate + local;
                var fence = walls.GetTile(cell)?.name is "fence_tile" or "fence_corner";
                if (!floor.HasTile(cell) && !fence) continue;
                floor.SetTile(cell, terrain.GetTile(local, (vx, vy) => vx <= 2 ? Material.Concrete : Material.Dirt));
                if (y >= -1 && y <= 1)
                    details.SetTile(cell, x <= 0 ? hazard : null);
            }

            var drain = new GameObject("Service Passage Drain", typeof(SpriteRenderer));
            drain.transform.position = GateCenter(gate) + new Vector2(1.1f, -.95f);
            drain.transform.localScale = Vector3.one * .82f;
            var renderer = drain.GetComponent<SpriteRenderer>();
            renderer.sprite = LevelKit.SpriteAt(LevelKit.PropPath("Yard", "storm_drain"));
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = -75;
            floor.CompressBounds();
            details.CompressBounds();
        }
    }
}
