using System.Collections.Generic;
using UnityEngine;
using Cells = BreakoutIsle.Editor.Level07Layout.Cells;
using Room = BreakoutIsle.Editor.Level07Layout.Room;
using Corridor = BreakoutIsle.Editor.Level07Layout.Corridor;
using Door = BreakoutIsle.Editor.Level07Layout.Door;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 9 (night market) room-and-corridor layout, in tile cells (inclusive). Single source of truth shared by
    /// Level09SceneBuilder and the layout tests; mirrors Docs/_specs/level09-night-market.md.
    /// </summary>
    public static class Level09Layout
    {
        public static readonly Cells Bounds = new Cells(0, 0, 55, 57);

        /// <summary>
        /// The police station inside (R5, C8, R6) lies off the map, <see cref="InteriorShift"/> tiles east, in its own wall
        /// ring <see cref="InteriorBounds"/>. Outside, the station is a house on R9; its door (E) joins them (Docs/_specs/level09-houses.md).
        /// </summary>
        public const int InteriorShift = 30;
        public static readonly Cells InteriorBounds = new Cells(67, 2, 98, 28);    // both insides, up to the tall north walls' tops
        /// <summary>Camera view areas of the two insides: the station (R5, C8, R6) and the power plant (R11).</summary>
        public static readonly Cells StationView = new Cells(67, 15, 83, 28), PowerView = new Cells(89, 2, 97, 11);
        public static bool IsInterior(string id) => id == "R5" || id == "R6" || id == "C8" || id == "R11";

        public static readonly Room[] Rooms =
        {
            new Room("R0", "Sewer exit", "LỐI LÊN", new Cells(2, 2, 9, 7)),
            new Room("R1", "West stalls", "DÃY SẠP", new Cells(2, 15, 13, 25)),
            new Room("R2", "Central square", "QUẢNG TRƯỜNG", new Cells(19, 14, 33, 25)),
            new Room("R3", "Power alley", "HẺM ĐIỆN", new Cells(16, 2, 27, 6)),
            new Room("R4", "Station yard", "SÂN SAU", new Cells(33, 2, 42, 7)),
            new Room("R5", "Police station", "ĐỒN", new Cells(68, 16, 76, 25)),                // interior
            new Room("R6", "Records room", "HỒ SƠ", new Cells(78, 17, 82, 24)),                // interior
            new Room("R7", "Harbor yard", "BÃI CẢNG", new Cells(38, 33, 48, 39)),
            new Room("R8", "Car park", "BÃI ĐỖ XE", new Cells(19, 33, 30, 39)),
            new Room("R9", "Station front", "TRƯỚC ĐỒN", new Cells(38, 16, 48, 20)),          // street before the station house
            new Room("R10", "Harbor road", "CỔNG CẢNG", new Cells(43, 42, 45, 55)),          // straight road through the trees to the gate
            new Room("R11", "Power plant", "TRẠM ĐIỆN", new Cells(90, 3, 96, 8)),             // interior: the camera breaker on its north wall
        };

        public static readonly Corridor[] Corridors =
        {
            new Corridor("C1", "R0", "R1", new Cells(5, 8, 6, 14)),
            new Corridor("C2", "R0", "R3", new Cells(10, 4, 15, 5)),
            new Corridor("C3", "R1", "R2", new Cells(14, 19, 18, 20)),
            new Corridor("C4", "R2", "R3", new Cells(22, 7, 23, 13)),
            new Corridor("C5", "R3", "R4", new Cells(28, 4, 32, 5)),
            new Corridor("C6", "R2", "R9", new Cells(34, 19, 37, 20)),
            new Corridor("C7", "R4", "R9", new Cells(40, 8, 41, 15)),
            new Corridor("C8", "R5", "R6", new Cells(77, 20, 77, 21)),                       // interior: doorway through a 1-tile wall
            new Corridor("C9", "R9", "R7", new Cells(47, 21, 48, 32)),                       // east of the station house
            new Corridor("C10", "R2", "R8", new Cells(25, 26, 26, 32)),
            new Corridor("C11", "R8", "R7", new Cells(31, 35, 37, 36)),
            new Corridor("C12", "R7", "R10", new Cells(43, 40, 45, 41)),                     // between the two houses north of R7
        };

        /// <summary>Station door: house foot above R9 ↔ middle of R5's south wall, in line with the facade door. Power plant door: house foot above
        /// R3 ↔ south wall of R11.</summary>
        public static readonly Door[] Doors =
        {
            new Door("station", "R9", new Vector2Int(42, 20), new Vector2Int(42, 21), "R5", new Vector2Int(72, 16), new Vector2Int(72, 15)),
            new Door("power", "R3", new Vector2Int(26, 6), new Vector2Int(26, 7), "R11", new Vector2Int(93, 3), new Vector2Int(93, 2)),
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
