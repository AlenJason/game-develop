using System.Collections.Generic;
using UnityEngine;
using Cells = BreakoutIsle.Editor.Level07Layout.Cells;
using Room = BreakoutIsle.Editor.Level07Layout.Room;
using Corridor = BreakoutIsle.Editor.Level07Layout.Corridor;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 9 (night market) room-and-corridor layout, in tile cells (inclusive). Single source of truth shared by
    /// Level09SceneBuilder and the layout tests; mirrors Docs/_specs/level09-night-market.md.
    /// </summary>
    public static class Level09Layout
    {
        public static readonly Cells Bounds = new Cells(0, 0, 55, 41);

        public static readonly Room[] Rooms =
        {
            new Room("R0", "Sewer exit", "LỐI LÊN", new Cells(2, 2, 9, 7)),
            new Room("R1", "West stalls", "DÃY SẠP", new Cells(2, 15, 13, 25)),
            new Room("R2", "Central square", "QUẢNG TRƯỜNG", new Cells(19, 14, 33, 25)),
            new Room("R3", "Power alley", "HẺM ĐIỆN", new Cells(16, 2, 27, 6)),
            new Room("R4", "Station yard", "SÂN SAU", new Cells(33, 2, 42, 7)),
            new Room("R5", "Police station", "ĐỒN", new Cells(38, 16, 46, 25)),
            new Room("R6", "Records room", "HỒ SƠ", new Cells(49, 17, 53, 24)),
            new Room("R7", "Harbor gate", "CỔNG CẢNG", new Cells(38, 33, 48, 39)),
            new Room("R8", "Car park", "BÃI ĐỖ XE", new Cells(19, 33, 30, 39)),
        };

        public static readonly Corridor[] Corridors =
        {
            new Corridor("C1", "R0", "R1", new Cells(5, 8, 6, 14)),
            new Corridor("C2", "R0", "R3", new Cells(10, 4, 15, 5)),
            new Corridor("C3", "R1", "R2", new Cells(14, 19, 18, 20)),
            new Corridor("C4", "R2", "R3", new Cells(22, 7, 23, 13)),
            new Corridor("C5", "R3", "R4", new Cells(28, 4, 32, 5)),
            new Corridor("C6", "R2", "R5", new Cells(34, 19, 37, 20)),
            new Corridor("C7", "R4", "R5", new Cells(40, 8, 41, 15)),
            new Corridor("C8", "R5", "R6", new Cells(47, 20, 48, 21)),
            new Corridor("C9", "R5", "R7", new Cells(42, 26, 43, 32)),
            new Corridor("C10", "R2", "R8", new Cells(25, 26, 26, 32)),
            new Corridor("C11", "R8", "R7", new Cells(31, 35, 37, 36)),
        };

        public static Room RoomById(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }

        public static string AreaAt(Vector2Int cell)
        {
            foreach (var r in Rooms) if (r.Area.Contains(cell)) return r.Id;
            foreach (var c in Corridors) if (c.Contains(cell)) return c.Id;
            return null;
        }

        public static HashSet<Vector2Int> WalkableCells()
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var r in Rooms) foreach (var c in r.Area.All()) cells.Add(c);
            foreach (var k in Corridors) foreach (var p in k.Parts) foreach (var c in p.All()) cells.Add(c);
            return cells;
        }

        public static bool IsCorridorCell(Vector2 world)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
            foreach (var c in Corridors) if (c.Contains(cell)) return true;
            return false;
        }
    }
}
