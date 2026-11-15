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
    /// Level 9 — Night market and centre (Map 3). Nine rooms joined by corridors (see <see cref="Level09Layout"/>): cut
    /// the market cameras at the breaker in the power alley, take the harbor pass from the police records room (front
    /// door through the square crowd, or back door past the dog), then badge out through the harbor gate.
    /// Spec: Docs/_specs/level09-night-market.md.
    /// </summary>
    public static class Level09SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 09 Night Market")]
        public static void Build()
        {
            var kit = new LevelKit("city-09", "Level09_NightMarket");
            kit.BeginScene(0.34f, new Color(0.56f, 0.6f, 0.86f), new Color(0.03f, 0.03f, 0.06f));
            PaintTiles(kit);

            kit.Begin("Level09_Objectives", "CampaignLevel09", new[]
            {
                "Gạt cầu dao ở hẻm điện để tắt camera khu chợ",
                "Lấy thẻ ra vào bến cảng trong phòng hồ sơ",
                "Dùng thẻ mở cổng ra bến cảng"
            }, new Vector2(5.5f, 4.5f), "city-09-start");
            kit.Ambience("ambience.city");
            PlaceCamerasAndBreaker(kit);

            kit.Finish(MapLayout(), "9 rooms + 11 corridors: breaker, records room pass, harbor gate.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = Mix("asphalt", "asphalt_cracked", "asphalt_drain"),
                ["R1"] = Mix("cobblestone", "cobblestone", "cobblestone_puddle"),
                ["R2"] = Mix("cobblestone", "cobblestone", "cobblestone_puddle"),
                ["R3"] = Mix("dirt_alley", "dirt_alley", "asphalt_puddle"),
                ["R4"] = Mix("concrete", "concrete_cracked", "concrete_oil_stain"),
                ["R5"] = Mix("concrete", "concrete", "concrete_bay_line"),
                ["R6"] = Mix("wood_planks", "wood_planks", "wood_planks"),
                ["R7"] = Mix("asphalt", "asphalt", "asphalt_cracked"),
                ["R8"] = Mix("asphalt", "asphalt_cracked", "asphalt_puddle"),
            };
            var corridorFloor = new Dictionary<string, string>
            {
                ["C1"] = "asphalt", ["C2"] = "dirt_alley", ["C3"] = "cobblestone", ["C4"] = "dirt_alley", ["C5"] = "dirt_alley",
                ["C6"] = "concrete", ["C7"] = "concrete", ["C8"] = "wood_planks", ["C9"] = "asphalt", ["C10"] = "asphalt", ["C11"] = "asphalt",
            };
            foreach (var room in Level09Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, floors[room.Id]);
            }
            foreach (var c in Level09Layout.Corridors)
            {
                var tile = LevelKit.Tile(Theme, corridorFloor[c.Id]);
                foreach (var p in c.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => tile);
            }

            // Painted markings: crosswalks at the square exits, parking bays, the hazard strip before the harbor gate.
            var crossH = LevelKit.Tile(Theme, "crosswalk_h");
            var crossV = LevelKit.Tile(Theme, "crosswalk_v");
            kit.PaintFloor(19, 19, 19, 20, (x, y) => crossV);  // C3 mouth
            kit.PaintFloor(33, 19, 33, 20, (x, y) => crossV);  // C6 mouth
            kit.PaintFloor(22, 14, 23, 14, (x, y) => crossH);  // C4 mouth
            kit.PaintFloor(25, 25, 26, 25, (x, y) => crossH);  // C10 mouth
            var bay = LevelKit.Tile(Theme, "concrete_bay_line");
            for (var x = 20; x <= 29; x += 3) kit.PaintFloor(x, 35, x, 37, (cx, cy) => bay);
            var road = LevelKit.Tile(Theme, "road_line_h");
            kit.PaintFloor(38, 33, 48, 33, (x, y) => road);
            var hazard = LevelKit.Tile(Theme, "concrete_hazard");
            kit.PaintFloor(41, 35, 45, 35, (x, y) => hazard);

            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var corrugated = LevelKit.Tile(Theme, "corrugated_wall", true);
            var warehouse = LevelKit.Tile(Theme, "warehouse_wall", true);
            var b = Level09Layout.Bounds;
            kit.SurroundWithWalls(brick, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d)) kit.Walls.SetTile(cell + d, brick);

            var themed = new Dictionary<string, Tile> { ["R3"] = corrugated, ["R8"] = corrugated, ["R5"] = warehouse, ["R6"] = warehouse };
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                if (!kit.Walls.HasTile(pos)) continue;
                foreach (var pair in themed)
                {
                    var a = Level09Layout.RoomById(pair.Key).Area;
                    if (pos.x >= a.Left - 1 && pos.x <= a.Right + 1 && pos.y >= a.Bottom - 1 && pos.y <= a.Top + 1)
                        kit.Walls.SetTile(pos, pair.Value);
                }
            }
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        // ------------------------------------------------------------------ cameras (objective 1)
        private static void PlaceCamerasAndBreaker(LevelKit kit)
        {
            // zRotation: 0 looks north, 90 west, 180 south, 270 east.
            var cameras = new MonoBehaviour[]
            {
                kit.SecurityCameraAt("Camera Stalls North", new Vector2(4.5f, 25.6f), 180f),
                kit.SecurityCameraAt("Camera Stalls East", new Vector2(13.4f, 24.6f), 135f),
                kit.SecurityCameraAt("Camera Square North-West", new Vector2(19.6f, 25.6f), 225f),
                kit.SecurityCameraAt("Camera Square South-East", new Vector2(33.4f, 14.4f), 45f),
                kit.SecurityCameraAt("Camera Station Door", new Vector2(38.6f, 23.6f), 180f),
            };
            kit.PowerSwitch("Market Breaker", Theme, "market_breaker_00", "market_breaker_03", new Vector2(25.5f, 7.4f),
                "city-09-breaker", "market_cameras_disabled", "Ngắt cầu dao camera khu chợ", cameras);
        }

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.42f, 0.44f, 0.48f), ["R1"] = new Color(0.62f, 0.5f, 0.38f), ["R2"] = new Color(0.6f, 0.56f, 0.48f),
                ["R3"] = new Color(0.46f, 0.42f, 0.34f), ["R4"] = new Color(0.48f, 0.48f, 0.5f), ["R5"] = new Color(0.36f, 0.42f, 0.6f),
                ["R6"] = new Color(0.66f, 0.52f, 0.36f), ["R7"] = new Color(0.36f, 0.5f, 0.58f), ["R8"] = new Color(0.4f, 0.42f, 0.44f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level09Layout.Rooms)
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            var b = Level09Layout.Bounds;
            return LevelKit.Layout("CHỢ ĐÊM · MÀN 09/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Breaker marker", new Vector2(25.5f, 7.5f), new Color(1f, 0.85f, 0.3f), "CẦU DAO", 8f),
                    new LevelMapMarker("Pass marker", new Vector2(51.5f, 22.5f), new Color(1f, 0.7f, 0.3f), "THẺ", 8f),
                    new LevelMapMarker("Gate marker", new Vector2(43.5f, 36.5f), new Color(1f, 0.48f, 0.27f), "CỔNG", 10f)
                });
        }
    }
}
