using System;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static BreakoutIsle.Editor.Level07SceneBuilder;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 10 — Harbor, the final level (Map 3). Nine rooms joined by corridors (see <see cref="Level10Layout"/>): badge
    /// through the harbor gate, collect the courier package, swing the crane to clear yard B, take the boat key from the
    /// accomplice's container (alarm + 60 s countdown) and reach the boat on the pier.
    /// Spec: Docs/_specs/level10-harbor.md.
    /// </summary>
    public static class Level10SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 10 Harbor")]
        public static void Build()
        {
            var kit = new LevelKit("city-10", "Level10_Harbor");
            kit.BeginScene(0.34f, new Color(0.56f, 0.62f, 0.86f), new Color(0.03f, 0.04f, 0.07f));
            PaintTiles(kit);

            kit.Begin("Level10_Objectives", "CampaignLevel10", new[]
            {
                "Quẹt thẻ mở cổng cảng",
                "Mở tủ ký gửi của đồng bọn, lấy gói hàng",
                "Điều khiển cần cẩu nhấc container chặn lối bãi B",
                "Mở gói hàng trong container đồng bọn, lấy chìa ca nô",
                "Mở khoá ca nô trước khi hết giờ"
            }, new Vector2(4.5f, 5.5f), "city-10-start");
            kit.Ambience("ambience.city");

            kit.Finish(MapLayout(), "9 rooms + 9 corridors: gate, courier locker, crane, boat key, boat.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = Mix("asphalt", "asphalt_cracked", "asphalt"),
                ["R1"] = Mix("concrete", "concrete", "concrete_cracked"),
                ["R2"] = Mix("concrete", "concrete_bay_line", "concrete_oil_stain"),
                ["R3"] = Mix("wood_planks", "wood_planks", "wood_planks"),
                ["R4"] = Mix("concrete", "concrete_cracked", "concrete"),
                ["R5"] = Mix("concrete", "concrete", "concrete_bay_line"),
                ["R6"] = Mix("concrete_cracked", "concrete_cracked", "concrete_oil_stain"),
                ["R7"] = Mix("concrete", "concrete", "concrete_cracked"),
                ["R8"] = Mix("wood_planks", "wood_planks", "concrete"),
            };
            foreach (var room in Level10Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, floors[room.Id]);
            }
            var concrete = LevelKit.Tile(Theme, "concrete");
            var asphalt = LevelKit.Tile(Theme, "asphalt");
            var planks = LevelKit.Tile(Theme, "wood_planks");
            foreach (var c in Level10Layout.Corridors)
            {
                var tile = c.Id == "C1" ? asphalt : c.Id == "C9" ? planks : concrete;
                foreach (var p in c.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => tile);
            }

            // Markings: road line on the harbor road, hazard strips before the gate and the crane, the quay edge.
            var road = LevelKit.Tile(Theme, "road_line_h");
            kit.PaintFloor(2, 5, 12, 5, (x, y) => road);
            var hazard = LevelKit.Tile(Theme, "concrete_hazard");
            kit.PaintFloor(21, 7, 24, 7, (x, y) => hazard);
            kit.PaintFloor(32, 2, 36, 3, (x, y) => hazard);
            var quay = LevelKit.Tile(Theme, "quay_edge_top");
            var w = Level10Layout.Water;
            kit.PaintFloor(w.Left, w.Bottom - 1, w.Right, w.Bottom - 1, (x, y) => quay);
            kit.WaterRect(w.Left, w.Bottom, w.Right, w.Top, LevelKit.Tile(Theme, "harbor_water"));

            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var corrugated = LevelKit.Tile(Theme, "corrugated_wall", true);
            var warehouse = LevelKit.Tile(Theme, "warehouse_wall", true);
            var b = Level10Layout.Bounds;
            kit.SurroundWithWalls(warehouse, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d) && !kit.Water.HasTile(cell + d)) kit.Walls.SetTile(cell + d, warehouse);

            var themed = new Dictionary<string, Tile> { ["R0"] = brick, ["R7"] = brick, ["R8"] = corrugated };
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                if (!kit.Walls.HasTile(pos)) continue;
                foreach (var pair in themed)
                {
                    var a = Level10Layout.RoomById(pair.Key).Area;
                    if (pos.x >= a.Left - 1 && pos.x <= a.Right + 1 && pos.y >= a.Bottom - 1 && pos.y <= a.Top + 1)
                        kit.Walls.SetTile(pos, pair.Value);
                }
            }
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.42f, 0.44f, 0.48f), ["R1"] = new Color(0.5f, 0.5f, 0.54f), ["R2"] = new Color(0.56f, 0.5f, 0.42f),
                ["R3"] = new Color(0.66f, 0.52f, 0.36f), ["R4"] = new Color(0.6f, 0.52f, 0.3f), ["R5"] = new Color(0.5f, 0.46f, 0.4f),
                ["R6"] = new Color(0.44f, 0.42f, 0.4f), ["R7"] = new Color(0.32f, 0.48f, 0.6f), ["R8"] = new Color(0.58f, 0.46f, 0.34f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level10Layout.Rooms)
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            var b = Level10Layout.Bounds;
            return LevelKit.Layout("BẾN CẢNG · MÀN 10/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Gate marker", new Vector2(22.5f, 8.5f), new Color(1f, 0.48f, 0.27f), "CỔNG", 8f),
                    new LevelMapMarker("Locker marker", new Vector2(4.5f, 22.5f), new Color(1f, 0.7f, 0.3f), "TỦ", 8f),
                    new LevelMapMarker("Crane marker", new Vector2(34.5f, 6.5f), new Color(1f, 0.85f, 0.3f), "CẦN CẨU", 8f),
                    new LevelMapMarker("Boat marker", new Vector2(50.5f, 36.5f), new Color(0.4f, 0.9f, 1f), "CA NÔ", 10f)
                });
        }
    }
}
