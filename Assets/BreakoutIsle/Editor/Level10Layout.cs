using System.Collections.Generic;
using UnityEngine;
using Cells = BreakoutIsle.Editor.Level07Layout.Cells;
using Room = BreakoutIsle.Editor.Level07Layout.Room;
using Corridor = BreakoutIsle.Editor.Level07Layout.Corridor;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 10 (harbor) room-and-corridor layout, in tile cells (inclusive). Shared by Level10SceneBuilder and the layout
    /// tests; mirrors Docs/_specs/level10-harbor.md and level10-quest-rework.md. The harbor gate seals C2 until objective 1,
    /// the blocking container seals the mouth of C4 into R5 until the crane lifts it (objective 2), the pier gate seals
    /// C7 into R7 until objective 5, and the pier water is not walkable.
    /// </summary>
    public static class Level10Layout
    {
        public static readonly Cells Bounds = new Cells(0, 0, 63, 39);

        public static readonly Room[] Rooms =
        {
            new Room("R0", "Harbor road", "ĐƯỜNG VÀO", new Cells(2, 2, 12, 8)),
            new Room("R1", "Gate post", "TRẠM CỔNG", new Cells(18, 2, 27, 8)),
            new Room("R2", "Container yard A", "BÃI A", new Cells(16, 14, 32, 26)),
            new Room("R3", "Courier office", "KÝ GỬI", new Cells(2, 16, 10, 24)),
            new Room("R4", "Crane cabin", "CẦN CẨU", new Cells(30, 2, 38, 8)),
            new Room("R5", "Container yard B", "BÃI B", new Cells(38, 14, 52, 26)),
            new Room("R6", "Warehouse", "NHÀ KHO", new Cells(16, 31, 30, 37)),
            new Room("R7", "Pier", "CẦU TÀU", new Cells(36, 31, 60, 37)),
            new Room("R8", "Police post", "ĐỒN CS", new Cells(2, 31, 10, 37)),
        };

        public static readonly Corridor[] Corridors =
        {
            new Corridor("C1", "R0", "R1", new Cells(13, 4, 17, 5)),
            new Corridor("C2", "R1", "R2", new Cells(22, 9, 23, 13)),
            new Corridor("C3", "R2", "R3", new Cells(11, 19, 15, 20)),
            new Corridor("C4", "R2", "R5", new Cells(33, 19, 37, 20)),
            new Corridor("C5", "R2", "R4", new Cells(30, 9, 31, 13)),
            new Corridor("C6", "R2", "R6", new Cells(22, 27, 23, 30)),
            new Corridor("C7", "R6", "R7", new Cells(31, 33, 35, 34)),
            new Corridor("C8", "R6", "R8", new Cells(11, 33, 15, 34)),
            new Corridor("C9", "R3", "R8", new Cells(5, 25, 6, 30)),
        };

        /// <summary>Pier water along the north of R7 (not walkable).</summary>
        public static readonly Cells Water = new Cells(36, 36, 60, 37);

        /// <summary>Harbor gate across the top of R1 at the mouth of C2 (closed until harbor_access_opened).</summary>
        public static readonly Cells Gate = new Cells(22, 8, 23, 8);

        /// <summary>Pier gate on R7's west column at the mouth of C7 (closed until pier_gate_opened).</summary>
        public static readonly Cells PierGate = new Cells(36, 33, 36, 34);

        /// <summary>Blocking container inside R5 at the mouth of C4 (in place until container_route_opened).</summary>
        public static readonly Cells Blocker = new Cells(38, 18, 39, 21);

        public static Room RoomById(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }

        /// <summary>Id of the room or corridor that owns a walkable cell, or null for walls, water and void.</summary>
        public static string AreaAt(Vector2Int cell)
        {
            if (Water.Contains(cell)) return null;
            foreach (var r in Rooms) if (r.Area.Contains(cell)) return r.Id;
            foreach (var c in Corridors) if (c.Contains(cell)) return c.Id;
            return null;
        }

        public static HashSet<Vector2Int> WalkableCells(bool gateOpen = true, bool containerMoved = true, bool pierGateOpen = true)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var r in Rooms) foreach (var c in r.Area.All()) cells.Add(c);
            foreach (var k in Corridors) foreach (var p in k.Parts) foreach (var c in p.All()) cells.Add(c);
            cells.RemoveWhere(Water.Contains);
            if (!gateOpen) cells.RemoveWhere(Gate.Contains);
            if (!containerMoved) cells.RemoveWhere(Blocker.Contains);
            if (!pierGateOpen) cells.RemoveWhere(PierGate.Contains);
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
