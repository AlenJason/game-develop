using System.Collections.Generic;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 7 (shanty town) room-and-corridor layout, in tile cells (inclusive). Single source of truth shared by
    /// Level07SceneBuilder and the layout tests; mirrors Docs/_specs/level07-shanty-town.md.
    /// </summary>
    public static class Level07Layout
    {
        public readonly struct Cells
        {
            public readonly int Left, Bottom, Right, Top;
            public Cells(int left, int bottom, int right, int top) { Left = left; Bottom = bottom; Right = right; Top = top; }
            public bool Contains(Vector2Int c) => c.x >= Left && c.x <= Right && c.y >= Bottom && c.y <= Top;
            public Rect WorldRect => new Rect(Left, Bottom, Right - Left + 1, Top - Bottom + 1);
            public Vector2 Center => new Vector2((Left + Right + 1) * 0.5f, (Bottom + Top + 1) * 0.5f);

            public IEnumerable<Vector2Int> All()
            {
                for (var y = Bottom; y <= Top; y++)
                for (var x = Left; x <= Right; x++)
                    yield return new Vector2Int(x, y);
            }
        }

        public sealed class Room
        {
            public readonly string Id, Name, MapLabel;
            public readonly Cells Area;
            public Room(string id, string name, string mapLabel, Cells area) { Id = id; Name = name; MapLabel = mapLabel; Area = area; }
        }

        public sealed class Corridor
        {
            public readonly string Id, From, To;
            public readonly Cells[] Parts;
            public Corridor(string id, string from, string to, params Cells[] parts) { Id = id; From = from; To = to; Parts = parts; }
            public bool Contains(Vector2Int c) { foreach (var p in Parts) if (p.Contains(c)) return true; return false; }
        }

        /// <summary>Whole map including the outer boundary wall ring.</summary>
        public static readonly Cells Bounds = new Cells(0, 0, 49, 35);

        public static readonly Room[] Rooms =
        {
            new Room("R0", "Truck yard", "BÃI XE", new Cells(2, 2, 11, 9)),
            new Room("R1", "Laundry yard", "SÂN PHƠI", new Cells(2, 16, 11, 25)),
            new Room("R2", "Trash alley", "HẺM RÁC", new Cells(18, 2, 27, 8)),
            new Room("R3", "Square", "QUẢNG TRƯỜNG", new Cells(18, 14, 31, 24)),
            new Room("R4", "Pawnshop", "TIỆM CẦM ĐỒ", new Cells(38, 16, 45, 23)),
            new Room("R5", "Back store", "KHO", new Cells(38, 28, 45, 33)),
            new Room("R6", "Abandoned house", "NHÀ HOANG", new Cells(36, 2, 45, 9)),
            new Room("R7", "Sewer access", "CỐNG", new Cells(20, 29, 28, 33)),
        };

        public static readonly Corridor[] Corridors =
        {
            new Corridor("C1", "R0", "R1", new Cells(6, 10, 7, 15)),
            new Corridor("C2", "R0", "R2", new Cells(12, 5, 17, 6)),
            new Corridor("C3", "R1", "R3", new Cells(12, 20, 17, 21)),
            new Corridor("C4", "R2", "R3", new Cells(22, 9, 23, 13)),
            new Corridor("C5", "R3", "R4", new Cells(32, 19, 37, 20)),
            new Corridor("C6", "R2", "R6", new Cells(28, 5, 35, 6)),
            new Corridor("C7", "R6", "R5", new Cells(46, 5, 48, 6), new Cells(47, 7, 48, 31), new Cells(46, 30, 46, 31)),
            new Corridor("C8", "R4", "R5", new Cells(41, 24, 42, 27)),
            new Corridor("C9", "R3", "R7", new Cells(23, 25, 24, 28)),
        };

        public static Room RoomById(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }

        /// <summary>Id of the room or corridor that owns a cell, or null for walls / void.</summary>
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
