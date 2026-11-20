using System.Collections.Generic;
using UnityEngine;
using Cells = BreakoutIsle.Editor.Level07Layout.Cells;
using Room = BreakoutIsle.Editor.Level07Layout.Room;
using Corridor = BreakoutIsle.Editor.Level07Layout.Corridor;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 8 (sewer) room-and-corridor layout, in tile cells (inclusive). Single source of truth shared by
    /// Level08SceneBuilder and the layout tests; mirrors Docs/_specs/level08-sewer.md. Water channels sit inside rooms
    /// and are not walkable; the barrier row at the mouth of R6 is walkable only once the three valves are open.
    /// </summary>
    public static class Level08Layout
    {
        public static readonly Cells Bounds = new Cells(0, 0, 49, 41); // y 38..40 hold the R6 north wall (dig room)

        /// <summary>Rows of wall face above the top row of every open area (Docs/_specs/level08-sewer-walls.md);
        /// a wall-top row sits above them.</summary>
        public const int FaceHeight = 2;

        /// <summary>The C7 tunnel cells inside R3's north wall, behind the round pipe: walkable, but painted as wall over
        /// Rook so he vanishes into the pipe and comes out in the tunnel behind it.</summary>
        public static readonly Cells PipePassage = new Cells(24, 24, 25, 26);

        /// <summary>North wall faces: cell → row above the floor (1 = lower row, touching the floor; 2 = upper row).
        /// <paramref name="wallOverPassage"/> treats <see cref="PipePassage"/> as wall (how the walls are painted).</summary>
        public static Dictionary<Vector2Int, int> NorthFaces(bool wallOverPassage = false)
        {
            var open = WalkableCells();
            foreach (var w in Water) foreach (var c in w.All()) open.Add(c);
            if (wallOverPassage) open.RemoveWhere(PipePassage.Contains);
            var faces = new Dictionary<Vector2Int, int>();
            foreach (var c in open)
            {
                if (open.Contains(c + Vector2Int.up)) continue;
                for (var d = 1; d <= FaceHeight; d++)
                {
                    var f = c + Vector2Int.up * d;
                    if (open.Contains(f)) break;
                    faces[f] = d;
                }
            }
            return faces;
        }

        public static readonly Room[] Rooms =
        {
            new Room("R0", "Entrance", "LỐI VÀO", new Cells(2, 2, 10, 8)),
            new Room("R1", "West channel", "KÊNH TÂY", new Cells(2, 14, 11, 24)),
            new Room("R2", "Pump room", "PHÒNG BƠM", new Cells(18, 2, 27, 8)),
            new Room("R3", "Channel junction", "NGÃ BA", new Cells(18, 14, 30, 23)),
            new Room("R4", "East channel", "KÊNH ĐÔNG", new Cells(37, 14, 46, 23)),
            new Room("R5", "Maintenance room", "BẢO TRÌ", new Cells(37, 2, 46, 8)),
            new Room("R6", "Dig room", "PHÒNG ĐẤT", new Cells(20, 32, 28, 37)),
            new Room("R7", "Market exit", "LỐI LÊN CHỢ", new Cells(37, 28, 45, 33)),
        };

        public static readonly Corridor[] Corridors =
        {
            new Corridor("C1", "R0", "R1", new Cells(5, 9, 6, 13)),
            new Corridor("C2", "R1", "R3", new Cells(12, 21, 17, 22)),
            new Corridor("C3", "R0", "R2", new Cells(11, 4, 17, 5)),
            new Corridor("C4", "R2", "R3", new Cells(22, 9, 23, 13)),
            new Corridor("C5", "R3", "R4", new Cells(31, 16, 36, 17)),
            new Corridor("C6", "R4", "R5", new Cells(41, 9, 42, 13)),
            // C7: the long pipe tunnel (Docs/_specs/level08-pipe-tunnel.md) — up through R3's north wall behind the pipe door,
            // west, north, then east into the dig room.
            new Corridor("C7", "R3", "R6", new Cells(24, 24, 25, 28), new Cells(14, 27, 23, 28), new Cells(14, 29, 15, 34), new Cells(16, 33, 19, 34)),
            new Corridor("C8", "R6", "R7", new Cells(29, 32, 36, 33)),
            new Corridor("C9", "R2", "R5", new Cells(28, 4, 36, 5)),
        };

        /// <summary>Water channels (not walkable). R4's channel runs to the east wall so no unreachable strip is left behind it.</summary>
        public static readonly Cells[] Water =
        {
            new Cells(6, 14, 7, 17), new Cells(6, 20, 7, 24),                                  // R1, bridge y 18..19
            new Cells(18, 18, 19, 19), new Cells(22, 18, 26, 19), new Cells(29, 18, 30, 19), // R3, bridges x 20..21 / 27..28
            new Cells(43, 14, 46, 23),                                                         // R4, no bridge
        };

        /// <summary>Bridge cells (sewer_grate) across the channels.</summary>
        public static readonly Cells[] Bridges =
        {
            new Cells(6, 18, 7, 19), new Cells(20, 18, 21, 19), new Cells(27, 18, 28, 19),
        };

        /// <summary>Valves sit on vertical pipes on the north walls: the lower face cell of each, with the dry room cell
        /// below it where Rook stands to turn it. ● R4, ▲ R1, ■ R2.</summary>
        public static readonly (string symbol, string room, Vector2Int face)[] Valves =
        {
            ("●", "R4", new Vector2Int(39, 24)), ("▲", "R1", new Vector2Int(3, 25)), ("■", "R2", new Vector2Int(25, 9)),
        };

        public static Vector2 ValvePosition(string symbol)
        {
            // On the floor edge just below the wall (sprite pivot puts the valve on the pipe above).
            foreach (var v in Valves) if (v.symbol == symbol) return v.face + new Vector2(0.5f, -0.02f);
            throw new System.ArgumentException(symbol);
        }

        /// <summary>Pipes over the channels: down R1 and R4 (these columns), across R3 (this row). Bridge cells are not
        /// water, so the pipe passes under the grates.</summary>
        public static readonly int[] ChannelPipeColumns = { 6, 45 };
        public const int ChannelPipeRow = 19;

        public static IEnumerable<(Vector2Int cell, bool vertical)> ChannelPipes()
        {
            var r3 = RoomById("R3").Area;
            foreach (var w in Water)
            foreach (var c in w.All())
            {
                if (System.Array.IndexOf(ChannelPipeColumns, c.x) >= 0) yield return (c, true);
                else if (c.y == ChannelPipeRow && r3.Contains(c)) yield return (c, false);
            }
        }

        /// <summary>The pipe door row at the mouth of the C7 tunnel in R3's north wall (closed until pipe_door_opened).</summary>
        public static readonly Cells Barrier = new Cells(24, 24, 25, 24);

        public static Room RoomById(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }

        public static bool IsWater(Vector2Int cell)
        {
            foreach (var w in Water) if (w.Contains(cell)) return true;
            return false;
        }

        /// <summary>Id of the room or corridor that owns a walkable cell, or null for walls, water and void.</summary>
        public static string AreaAt(Vector2Int cell)
        {
            if (IsWater(cell)) return null;
            foreach (var r in Rooms) if (r.Area.Contains(cell)) return r.Id;
            foreach (var c in Corridors) if (c.Contains(cell)) return c.Id;
            return null;
        }

        public static HashSet<Vector2Int> WalkableCells(bool barrierOpen = true)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var r in Rooms) foreach (var c in r.Area.All()) cells.Add(c);
            foreach (var k in Corridors) foreach (var p in k.Parts) foreach (var c in p.All()) cells.Add(c);
            cells.RemoveWhere(IsWater);
            if (!barrierOpen) cells.RemoveWhere(Barrier.Contains);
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
