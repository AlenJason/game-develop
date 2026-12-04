using System;
using System.Collections.Generic;
using System.Linq;
using BreakoutIsle.Gameplay;
using UnityEngine;
using UnityEngine.Tilemaps;
using Cells = BreakoutIsle.Editor.Level07Layout.Cells;
using Corridor = BreakoutIsle.Editor.Level07Layout.Corridor;
using Room = BreakoutIsle.Editor.Level07Layout.Room;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Shared building blocks for the Map 2 forest levels, in the Map 3 style: a room-and-corridor layout whose rooms are
    /// ringed by a solid forest canopy, dual-grid ground blends (Tools/generate_forest_blend_tiles.py), buildings with a
    /// door, and off-map interiors joined to them by <see cref="LevelKit.Door"/>.
    /// </summary>
    public static class Map2Terrain
    {
        /// <summary>Ground layers, low → high priority (a higher ground spills over a lower one).</summary>
        public const int Shallow = 1, Grass = 2, DarkGrass = 3, Leaf = 4, Moss = 5, Gravel = 6, Mud = 7, Path = 8;
        private static readonly string[] Names = { null, "shallow", "grass", "darkgrass", "leaf", "moss", "gravel", "mud", "path" };
        private static readonly string[] Sources = { null, "water_shallow", "grass_worn", "grass_dark", "leaf_earth", "moss_paving", "gravel", "mud", "earth_path" };
        private const string Art = LevelKit.Root + "/Art/Environment/Forest/Tiles/";

        public sealed class Layout
        {
            public readonly Cells Bounds;
            public readonly Room[] Rooms;
            public readonly Corridor[] Corridors;
            public Layout(Cells bounds, Room[] rooms, Corridor[] corridors) { Bounds = bounds; Rooms = rooms; Corridors = corridors; }

            public string AreaAt(Vector2Int c)
            {
                foreach (var r in Rooms) if (r.Contains(c)) return r.Id;
                foreach (var k in Corridors) if (k.Contains(c)) return k.Id;
                return null;
            }

            public HashSet<Vector2Int> WalkableCells()
            {
                var set = new HashSet<Vector2Int>();
                foreach (var r in Rooms) foreach (var p in r.Parts) foreach (var c in p.All()) set.Add(c);
                foreach (var k in Corridors) foreach (var p in k.Parts) foreach (var c in p.All()) set.Add(c);
                return set;
            }

            public Room Room(string id) => Rooms.First(r => r.Id == id);

            public LevelMapLayout MapLayout(string title, Dictionary<string, Color> tints, LevelMapMarker[] markers)
            {
                var regions = new List<LevelMapRegion>();
                foreach (var r in Rooms)
                    regions.Add(new LevelMapRegion(r.Name, r.Area.WorldRect, tints.TryGetValue(r.Id, out var c) ? c : new Color(0.4f, 0.56f, 0.4f), r.MapLabel));
                foreach (var k in Corridors)
                foreach (var p in k.Parts)
                    regions.Add(new LevelMapRegion(k.Id, p.WorldRect, new Color(0.36f, 0.48f, 0.38f), null));
                return LevelKit.Layout(title, new Rect(Bounds.Left + 1, Bounds.Bottom + 1, Bounds.Right - Bounds.Left - 1, Bounds.Top - Bounds.Bottom - 1),
                    regions.ToArray(), markers);
            }
        }

        public static Tile Blend(string name) => LevelKit.TileFromSprite("Forest/Blend", name, Art + "Blend/" + name + ".png", false);

        /// <summary>
        /// Lays out the walkable cells (Floor left empty: the blend layers draw the ground) and returns them. Every other
        /// cell inside <see cref="Layout.Bounds"/> becomes forest unless <paramref name="water"/> claims it.
        /// </summary>
        public static HashSet<Vector2Int> Carve(LevelKit kit, Layout layout)
        {
            var walk = layout.WalkableCells();
            foreach (var c in walk) kit.Room(c.x, c.y, c.x, c.y, (x, y) => null);
            return walk;
        }

        /// <summary>
        /// Dual-grid ground: one tilemap per ground, shifted half a tile so each tile's corners sit on four cell centres.
        /// <paramref name="groundOf"/> returns the ground index for a cell (0 = nothing, the water/void shows through).
        /// </summary>
        public static void PaintGround(LevelKit kit, RectInt area, Func<Vector2Int, int> groundOf)
        {
            var grid = new Dictionary<Vector2Int, int>();
            for (var y = area.yMin - 1; y <= area.yMax; y++)
            for (var x = area.xMin - 1; x <= area.xMax; x++)
                grid[new Vector2Int(x, y)] = groundOf(new Vector2Int(x, y));
            int At(int x, int y) => grid.TryGetValue(new Vector2Int(x, y), out var g) ? g : 0;

            // Deep water sits under the blends so banks spill over it instead of ending on a 32 px grid edge.
            kit.Water.GetComponent<TilemapRenderer>().sortingOrder = -125;
            for (var k = 1; k < Names.Length; k++)
            {
                var full = new[] { Blend("ground_" + Sources[k]) };
                var layer = kit.ExtraTilemap("Ground " + Names[k], "World", -120 + k, false);
                layer.transform.localPosition = new Vector3(0.5f, 0.5f, 0f);
                for (var y = area.yMin - 1; y <= area.yMax; y++)
                for (var x = area.xMin - 1; x <= area.xMax; x++)
                {
                    var corners = new[] { At(x, y + 1), At(x + 1, y + 1), At(x, y), At(x + 1, y) };
                    var states = corners.Select(g => g < k ? 0 : g == k ? 1 : 2).ToArray();
                    if (!states.Contains(1)) continue;
                    var tile = !states.Contains(0) ? full[0]
                        : Blend("blend_" + Names[k] + "_" + string.Concat(states) + "_" + (x & 1) + (y & 1));
                    layer.SetTile(new Vector3Int(x, y, 0), tile);
                }
                layer.RefreshAllTiles();
            }
        }

        /// <summary>Solid forest canopy over every cell <paramref name="isForest"/> marks (dual-grid, drawn on the ground layer).</summary>
        public static void PaintCanopy(LevelKit kit, RectInt area, Func<Vector2Int, bool> isForest)
        {
            var layer = kit.ExtraTilemap("Forest Canopy", "World", 0, false);
            layer.transform.localPosition = new Vector3(0.5f, 0.5f, 0f);
            int F(int x, int y) => isForest(new Vector2Int(x, y)) ? 1 : 0;
            for (var y = area.yMin - 1; y <= area.yMax; y++)
            for (var x = area.xMin - 1; x <= area.xMax; x++)
            {
                var key = "" + F(x, y + 1) + F(x + 1, y + 1) + F(x, y) + F(x + 1, y);
                if (key == "0000") continue;
                var name = "canopy_" + key + "_" + (x & 1) + (y & 1);
                layer.SetTile(new Vector3Int(x, y, 0), LevelKit.TileFromSprite("Forest/Canopy", name, Art + "Canopy/" + name + ".png", false));
            }
            layer.RefreshAllTiles();
        }

        /// <summary>
        /// A building prop whose feet stand on row <paramref name="door"/>.y with the door on cell <paramref name="door"/>.
        /// Its body is solid except the door cell, which <see cref="LevelKit.Door"/> later fills with the interactable door.
        /// <paramref name="doorFromLeft"/> is the door cell's left edge measured from the sprite's left edge (units).
        /// </summary>
        public static GameObject Building(LevelKit kit, string name, string sprite, Vector2Int door, float width, float depth, float doorFromLeft, bool enterable = true)
        {
            var left = door.x - doorFromLeft;
            var go = kit.Prop(name, "Forest", sprite, new Vector2(left + width * 0.5f, door.y), false);
            go.layer = LayerMask.NameToLayer("Vision");
            void Box(float x0, float y0, float x1, float y1)
            {
                if (x1 - x0 < 0.05f || y1 - y0 < 0.05f) return;
                var b = go.AddComponent<BoxCollider2D>();
                b.size = new Vector2(x1 - x0, y1 - y0);
                b.offset = new Vector2((x0 + x1) * 0.5f - go.transform.position.x, (y0 + y1) * 0.5f - go.transform.position.y);
            }
            Box(left, door.y, door.x, door.y + depth);
            Box(door.x + 1, door.y, left + width, door.y + depth);
            Box(door.x, door.y + 1, door.x + 1, door.y + depth);
            if (!enterable) Box(door.x, door.y, door.x + 1, door.y + 1);   // decor only: no door, fully solid
            return go;
        }

        /// <summary>
        /// An off-map interior over <paramref name="room"/> (inclusive cells) with its own wall ring: back and side walls show
        /// <paramref name="wall"/>, the front wall stays invisible; door on the front wall at x = <paramref name="doorX"/>,
        /// joined to the building door <paramref name="outsideDoor"/>. The camera gets the room as its own view area.
        /// Call after <see cref="LevelKit.SurroundWithWalls"/> and <see cref="LevelKit.HideWalls"/>.
        /// </summary>
        public static void Interior(LevelKit kit, Cells room, Tile floor, Tile wall, int doorX, Vector2Int outsideDoor, string stableId,
            string promptIn, string promptOut)
        {
            foreach (var c in room.All()) kit.Floor.SetTile(new Vector3Int(c.x, c.y, 0), floor);
            for (var x = room.Left - 1; x <= room.Right + 1; x++)
            {
                kit.Walls.SetTile(new Vector3Int(x, room.Top + 1, 0), wall);
                kit.Walls.SetTile(new Vector3Int(x, room.Top + 2, 0), wall);
            }
            for (var y = room.Bottom; y <= room.Top; y++)
            {
                kit.Walls.SetTile(new Vector3Int(room.Left - 1, y, 0), wall);
                kit.Walls.SetTile(new Vector3Int(room.Right + 1, y, 0), wall);
            }
            var insideDoor = new Vector2Int(doorX, room.Bottom - 1);
            kit.Door(stableId + " door (outside)", outsideDoor, new Vector2(doorX + 0.5f, room.Bottom + 0.6f), stableId + "-in", promptIn);
            kit.Door(stableId + " door (inside)", insideDoor, new Vector2(outsideDoor.x + 0.5f, outsideDoor.y - 0.6f), stableId + "-out", promptOut);
            kit.Floor.SetTile(new Vector3Int(insideDoor.x, insideDoor.y, 0), floor);
            kit.CameraRoom(new Rect(room.Left - 1, room.Bottom - 1, room.Right - room.Left + 3, room.Top - room.Bottom + 4));
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        /// <summary>Organic patches for open ground: base ground with dark-grass and leaf-litter blotches.</summary>
        public static int Patchy(Vector2Int c, int baseGround, int seed)
        {
            var n = LevelKit.Patch(c.x, c.y, seed, 4.5f);
            if (n < 0.28f) return DarkGrass;
            if (n > 0.74f) return Leaf;
            return baseGround;
        }
    }
}
