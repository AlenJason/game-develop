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
    /// Level 8 — Sewer (Map 3). Eight rooms joined by corridors (see <see cref="Level08Layout"/>), split by water
    /// channels: turn three valves in the cipher order ● → ▲ → ■ to raise the barrier, take the maintenance chest key,
    /// open the chest behind the barrier for the market exit key, then climb out through the manhole.
    /// Spec: Docs/_specs/level08-sewer.md.
    /// </summary>
    public static class Level08SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 08 Sewer")]
        public static void Build()
        {
            var kit = new LevelKit("city-08", "Level08_Sewer");
            kit.BeginScene(0.28f, new Color(0.5f, 0.6f, 0.7f), new Color(0.02f, 0.03f, 0.04f));
            PaintTiles(kit);

            kit.Begin("Level08_Objectives", "CampaignLevel08", new[]
            {
                "Gạt van ● (thứ nhất) ở kênh đông",
                "Gạt van ▲ (thứ hai) ở kênh tây",
                "Gạt van ■ (thứ ba) ở phòng bơm",
                "Lấy chìa khóa hòm ở phòng bảo trì",
                "Mở hòm sau cửa chắn lấy chìa nắp cống",
                "Mở nắp cống lên chợ"
            }, new Vector2(5.5f, 4.5f), "city-08-start");
            kit.Ambience("ambience.city");

            kit.Finish(MapLayout(), "8 rooms + 9 corridors split by water channels: three valves, barrier, chest, manhole exit.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            var sewer = Mix("sewer_floor", "sewer_floor", "sewer_grate");
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = sewer, ["R1"] = sewer, ["R3"] = sewer, ["R4"] = sewer, ["R6"] = sewer,
                ["R2"] = Mix("concrete", "concrete", "concrete_oil_stain"),
                ["R5"] = Mix("concrete", "concrete", "concrete_cracked"),
                ["R7"] = Mix("concrete", "concrete_cracked", "concrete"),
            };
            var corridor = LevelKit.Tile(Theme, "sewer_floor");
            foreach (var room in Level08Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, floors[room.Id]);
            }
            foreach (var c in Level08Layout.Corridors)
            foreach (var p in c.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => corridor);

            var grate = LevelKit.Tile(Theme, "sewer_grate");
            foreach (var b in Level08Layout.Bridges) kit.PaintFloor(b.Left, b.Bottom, b.Right, b.Top, (x, y) => grate);
            var water = LevelKit.Tile(Theme, "sewer_water", true);
            foreach (var w in Level08Layout.Water) kit.WaterRect(w.Left, w.Bottom, w.Right, w.Top, water);

            var sewerWall = LevelKit.Tile(Theme, "sewer_wall", true);
            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var bounds = Level08Layout.Bounds;
            kit.SurroundWithWalls(sewerWall, new Rect(bounds.Left, bounds.Bottom, bounds.Right - bounds.Left, bounds.Top - bounds.Bottom));
            // SurroundWithWalls only fills cardinal neighbours of walkable cells; also close diagonal notches and the
            // edges of channels that run up to a room wall.
            var open = new HashSet<Vector3Int>(kit.Walkable);
            foreach (var w in Level08Layout.Water) foreach (var c in w.All()) open.Add(new Vector3Int(c.x, c.y, 0));
            foreach (var cell in open)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0),
                         Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d) && !kit.Water.HasTile(cell + d))
                    kit.Walls.SetTile(cell + d, sewerWall);

            // Pump room, maintenance room and market exit are built rooms: brick walls instead of sewer stone.
            var brickRooms = new[] { "R2", "R5", "R7" };
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                if (!kit.Walls.HasTile(pos)) continue;
                foreach (var id in brickRooms)
                {
                    var a = Level08Layout.RoomById(id).Area;
                    if (pos.x >= a.Left - 1 && pos.x <= a.Right + 1 && pos.y >= a.Bottom - 1 && pos.y <= a.Top + 1)
                        kit.Walls.SetTile(pos, brick);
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
                ["R0"] = new Color(0.36f, 0.42f, 0.42f), ["R1"] = new Color(0.3f, 0.44f, 0.46f), ["R2"] = new Color(0.5f, 0.48f, 0.44f),
                ["R3"] = new Color(0.34f, 0.46f, 0.48f), ["R4"] = new Color(0.3f, 0.44f, 0.46f), ["R5"] = new Color(0.52f, 0.48f, 0.42f),
                ["R6"] = new Color(0.4f, 0.4f, 0.36f), ["R7"] = new Color(0.56f, 0.5f, 0.4f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level08Layout.Rooms)
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            var b = Level08Layout.Bounds;
            return LevelKit.Layout("CỐNG NGẦM · MÀN 08/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Valve circle marker", new Vector2(39.5f, 20.5f), new Color(1f, 0.85f, 0.3f), "●", 8f),
                    new LevelMapMarker("Valve triangle marker", new Vector2(4.5f, 21.5f), new Color(1f, 0.85f, 0.3f), "▲", 8f),
                    new LevelMapMarker("Valve square marker", new Vector2(25.5f, 7.5f), new Color(1f, 0.85f, 0.3f), "■", 8f),
                    new LevelMapMarker("Barrier marker", new Vector2(25f, 28.5f), new Color(0.8f, 0.8f, 0.85f), "CỬA CHẮN", 8f),
                    new LevelMapMarker("Chest marker", new Vector2(24.5f, 32.5f), new Color(1f, 0.7f, 0.3f), "HÒM", 8f),
                    new LevelMapMarker("Manhole marker", new Vector2(43.5f, 31.5f), new Color(1f, 0.48f, 0.27f), "NẮP CỐNG", 10f)
                });
        }
    }
}
