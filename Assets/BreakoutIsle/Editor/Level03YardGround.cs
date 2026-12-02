using UnityEngine.Tilemaps;
using Material = BreakoutIsle.Editor.GroundTerrainTiles.Material;

namespace BreakoutIsle.Editor
{
    internal static class Level03YardGround
    {
        public static void Apply(Tilemap floor, Tilemap walls, Tilemap details, TileBase fence)
        {
            PrisonMapEdges.CloseCorners(floor, walls, fence);
            PrisonGround.Apply(floor, walls, details, MaterialAtVertex, fence);
        }

        private static Material MaterialAtVertex(int x, int y)
        {
            if (y >= 20)
                return x >= 37 && x <= 40 ? Material.Dirt : Material.Grass;
            if (y >= 16) return Material.Grass;
            if (y < 1 && x <= 11) return Material.Concrete;
            if (x <= 7 && y >= 2) return Material.Utility;
            if (x >= 44 && y >= 8) return Material.Stone;
            return Material.Dirt;
        }
    }
}
