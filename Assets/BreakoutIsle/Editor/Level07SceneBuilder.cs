using System;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 7 — Shanty town (first level of Map 3). Eight rooms joined by corridors (see <see cref="Level07Layout"/>):
    /// take civilian clothes from the laundry line, distract the pawnshop owner, take the safe key, open the safe in
    /// the back store for the cipher note, then climb down the manhole to the sewer. Spec:
    /// Docs/_specs/level07-shanty-town.md.
    /// </summary>
    public static class Level07SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 07 Shanty Town")]
        public static void Build()
        {
            var kit = new LevelKit("city-07", "Level07_ShantyTown");
            kit.BeginScene(0.36f, new Color(0.58f, 0.66f, 0.84f), new Color(0.03f, 0.04f, 0.05f));
            PaintTiles(kit);

            kit.Begin("Level07_Objectives", "CampaignLevel07", new[]
            {
                "Lấy bộ quần áo thường trên dây phơi",
                "Đánh lạc hướng chủ tiệm cầm đồ",
                "Lấy chìa khóa két sau quầy",
                "Mở két lấy tờ ghi chú mật mã",
                "Mang tờ mật mã xuống nắp cống"
            }, new Vector2(4.5f, 4.5f), "city-07-start");
            kit.Ambience("ambience.city");

            kit.Finish(MapLayout(), "8 rooms + 9 corridors: clothes, pawnshop distraction, safe key, cipher safe, manhole exit.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = Mix("asphalt", "asphalt_cracked", "asphalt_puddle"),
                ["R1"] = Mix("dirt_alley", "dirt_alley", "cobblestone_puddle"),
                ["R2"] = Mix("dirt_alley", "dirt_alley", "asphalt_drain"),
                ["R3"] = Mix("cobblestone", "cobblestone", "cobblestone_puddle"),
                ["R4"] = Mix("wood_planks", "wood_planks", "wood_planks"),
                ["R5"] = Mix("wood_planks", "wood_planks", "concrete"),
                ["R6"] = Mix("concrete_cracked", "concrete", "concrete_oil_stain"),
                ["R7"] = Mix("asphalt", "asphalt_cracked", "asphalt_drain"),
            };
            var corridorFloor = new Dictionary<string, string>
            {
                ["C1"] = "dirt_alley", ["C2"] = "asphalt", ["C3"] = "dirt_alley", ["C4"] = "dirt_alley", ["C5"] = "cobblestone",
                ["C6"] = "dirt_alley", ["C7"] = "dirt_alley", ["C8"] = "wood_planks", ["C9"] = "asphalt",
            };

            foreach (var room in Level07Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, floors[room.Id]);
            }
            foreach (var corridor in Level07Layout.Corridors)
            {
                var tile = LevelKit.Tile(Theme, corridorFloor[corridor.Id]);
                foreach (var p in corridor.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => tile);
            }

            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var corrugated = LevelKit.Tile(Theme, "corrugated_wall", true);
            var b = Level07Layout.Bounds;
            kit.SurroundWithWalls(brick, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            // SurroundWithWalls only fills cardinal neighbours; close the diagonal corner notches too.
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d)) kit.Walls.SetTile(cell + d, brick);

            // Tin-shack rooms (truck yard, abandoned house) get corrugated walls instead of brick.
            var tinRooms = new[] { Level07Layout.RoomById("R0").Area, Level07Layout.RoomById("R6").Area };
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                if (!kit.Walls.HasTile(pos)) continue;
                foreach (var area in tinRooms)
                    if (pos.x >= area.Left - 1 && pos.x <= area.Right + 1 && pos.y >= area.Bottom - 1 && pos.y <= area.Top + 1)
                        kit.Walls.SetTile(pos, corrugated);
            }
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        /// <summary>Mostly the base tile, with sparse deterministic variants so floors do not look tiled.</summary>
        private static Func<int, int, Tile> Mix(string baseTile, string variantA, string variantB)
        {
            var t0 = LevelKit.Tile(Theme, baseTile);
            var t1 = LevelKit.Tile(Theme, variantA);
            var t2 = LevelKit.Tile(Theme, variantB);
            return (x, y) =>
            {
                var h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
                h = unchecked((h ^ (h >> 13)) * 1274126177u) >> 27; // 0..31, no row/column banding
                return h < 2 ? t2 : h < 6 ? t1 : t0;
            };
        }

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.45f, 0.47f, 0.5f), ["R1"] = new Color(0.55f, 0.5f, 0.4f), ["R2"] = new Color(0.42f, 0.4f, 0.36f),
                ["R3"] = new Color(0.58f, 0.56f, 0.5f), ["R4"] = new Color(0.78f, 0.6f, 0.38f), ["R5"] = new Color(0.66f, 0.52f, 0.36f),
                ["R6"] = new Color(0.4f, 0.42f, 0.44f), ["R7"] = new Color(0.36f, 0.5f, 0.56f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level07Layout.Rooms)
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            var b = Level07Layout.Bounds;
            return LevelKit.Layout("KHU Ổ CHUỘT · MÀN 07/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Clothes marker", Level07Layout.RoomById("R1").Area.Center, new Color(1f, 0.85f, 0.3f), "ĐỒ", 8f),
                    new LevelMapMarker("Safe marker", Level07Layout.RoomById("R5").Area.Center, new Color(1f, 0.7f, 0.3f), "KÉT", 8f),
                    new LevelMapMarker("Manhole marker", Level07Layout.RoomById("R7").Area.Center, new Color(1f, 0.48f, 0.27f), "CỐNG", 10f)
                });
        }
    }
}
