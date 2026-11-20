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
            /// <summary>Main rectangle (map label, markers, floor theme).</summary>
            public readonly Cells Area;
            /// <summary>Area plus any extensions that give the room a non-rectangular shape.</summary>
            public readonly Cells[] Parts;
            public Room(string id, string name, string mapLabel, Cells area, params Cells[] extensions)
            {
                Id = id; Name = name; MapLabel = mapLabel; Area = area;
                Parts = new Cells[extensions.Length + 1];
                Parts[0] = area;
                extensions.CopyTo(Parts, 1);
            }
            public bool Contains(Vector2Int c) { foreach (var p in Parts) if (p.Contains(c)) return true; return false; }
        }

        public sealed class Corridor
        {
            public readonly string Id, From, To;
            public readonly Cells[] Parts;
            public Corridor(string id, string from, string to, params Cells[] parts) { Id = id; From = from; To = to; Parts = parts; }
            public bool Contains(Vector2Int c) { foreach (var p in Parts) if (p.Contains(c)) return true; return false; }
        }

        /// <summary>Whole map including the outer boundary wall ring.</summary>
        public static readonly Cells Bounds = new Cells(0, 0, 49, 36);

        /// <summary>
        /// The pawnshop interior (R4, C8, R5) lies outside the map, <see cref="InteriorShift"/> tiles east, inside its own
        /// wall ring <see cref="InteriorBounds"/>. Outside, the shop is a house front on R8; <see cref="Doors"/> join them.
        /// </summary>
        public const int InteriorShift = 30;
        public static readonly Cells InteriorBounds = new Cells(67, 15, 76, 34);
        public static bool IsInterior(string id) => id == "R4" || id == "R5" || id == "C8";

        // Shapes follow the house rows around them (Docs/Nguyên tắc tạo map.md §3–4): rooms reach out to the house fronts
        // and corridors are only the short alleys between two rows.
        public static readonly Room[] Rooms =
        {
            new Room("R0", "Truck yard", "BÃI XE", new Cells(2, 2, 11, 9), new Cells(12, 5, 15, 9)),       // L: yard in front of the brick shack
            new Room("R1", "Laundry yard", "SÂN PHƠI", new Cells(2, 16, 12, 25)),
            new Room("R2", "Trash alley", "HẺM RÁC", new Cells(18, 2, 27, 8)),
            new Room("R3", "Square", "QUẢNG TRƯỜNG", new Cells(14, 17, 37, 24)),                         // long market street
            new Room("R4", "Pawnshop", "TIỆM CẦM ĐỒ", new Cells(68, 16, 75, 23)),                        // interior
            new Room("R5", "Back store", "KHO", new Cells(68, 28, 75, 33)),                              // interior
            new Room("R6", "Abandoned house", "NHÀ HOANG", new Cells(36, 2, 45, 9), new Cells(30, 5, 35, 9)), // forecourt of the two-storey shop
            new Room("R7", "Sewer access", "CỐNG", new Cells(20, 30, 28, 34), new Cells(29, 32, 31, 34)),   // nook behind the tenement, up to its roof
            new Room("R8", "Pawnshop front", "TIỆM CẦM ĐỒ", new Cells(40, 17, 45, 20)),                   // street before the shop house
        };

        public static readonly Corridor[] Corridors =
        {
            new Corridor("C1", "R0", "R1", new Cells(6, 10, 7, 15)),
            new Corridor("C2", "R0", "R2", new Cells(16, 5, 17, 6)),
            new Corridor("C3", "R1", "R3", new Cells(13, 20, 13, 21)),
            new Corridor("C4", "R2", "R3", new Cells(22, 9, 23, 16)),
            new Corridor("C5", "R3", "R8", new Cells(38, 17, 39, 20)),
            new Corridor("C6", "R2", "R6", new Cells(28, 5, 29, 8), new Cells(29, 9, 29, 9)),                                        // up to the low house front
            new Corridor("C7", "R6", "R5", new Cells(46, 5, 48, 6), new Cells(47, 7, 48, 31)),                // ends at the store back door
            new Corridor("C8", "R4", "R5", new Cells(71, 24, 72, 27)),                                      // interior
            new Corridor("C9", "R3", "R7", new Cells(23, 25, 24, 29)),
        };

        /// <summary>A door between two walkable cells across a wall: <see cref="OutsideWall"/> is the wall cell the outer door
        /// stands on (house foot), <see cref="InsideWall"/> the interior wall cell of the matching door.</summary>
        public readonly struct Door
        {
            public readonly string Id, OutsideArea, InsideArea;
            public readonly Vector2Int Outside, OutsideWall, Inside, InsideWall;
            public Door(string id, string outsideArea, Vector2Int outside, Vector2Int outsideWall, string insideArea, Vector2Int inside, Vector2Int insideWall)
            {
                Id = id; OutsideArea = outsideArea; Outside = outside; OutsideWall = outsideWall;
                InsideArea = insideArea; Inside = inside; InsideWall = insideWall;
            }
        }

        public static readonly Door[] Doors =
        {
            new Door("front", "R8", new Vector2Int(41, 20), new Vector2Int(41, 21), "R4", new Vector2Int(71, 16), new Vector2Int(71, 15)),
            new Door("back", "C7", new Vector2Int(47, 31), new Vector2Int(47, 32), "R5", new Vector2Int(75, 30), new Vector2Int(76, 30)),
        };

        public static Room RoomById(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }

        /// <summary>Id of the room or corridor that owns a cell, or null for walls / void.</summary>
        public static string AreaAt(Vector2Int cell)
        {
            foreach (var r in Rooms) if (r.Contains(cell)) return r.Id;
            foreach (var c in Corridors) if (c.Contains(cell)) return c.Id;
            return null;
        }

        public static HashSet<Vector2Int> WalkableCells()
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var r in Rooms) foreach (var p in r.Parts) foreach (var c in p.All()) cells.Add(c);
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
