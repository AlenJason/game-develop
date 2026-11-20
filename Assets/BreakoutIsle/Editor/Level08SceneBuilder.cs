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
            var intro = new GameObject("Cipher Note Reminder").AddComponent<LevelIntroMessage>();
            LevelKit.Set(intro, "session", kit.Session);
            LevelKit.Set(intro, "message", "Tờ mật mã: ● → ▲ → ■");
            PlaceRoomContent(kit);
            PlaceGuards(kit);

            kit.Finish(MapLayout(), "8 rooms + 9 corridors split by water channels: three valves, barrier, chest, manhole exit.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            // Flattened tiles (Tools/generate_ground_blend_tiles.py) so floors read as one surface, not a 32 px grid;
            // no lone grate cells in the stone floor — grates only on the bridges.
            var stone = BlendTile("ground_sewer_floor");
            Func<int, int, Tile> sewer = (x, y) => stone;
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = sewer, ["R1"] = sewer, ["R3"] = sewer, ["R4"] = sewer, ["R6"] = sewer,
                ["R2"] = Mix("ground_concrete", "ground_concrete", "ground_concrete_oil_stain"),
                ["R5"] = Mix("ground_concrete", "ground_concrete", "ground_concrete_cracked"),
                ["R7"] = Mix("ground_concrete", "ground_concrete_cracked", "ground_concrete"),
            };
            var corridor = stone;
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
            // Each source wall tile carries its own top ledge, so stacked cells striped. Swap to cap/body pieces
            // (Tools/generate_wall_course_tiles.py): ledge only where no wall sits above, courses run on below.
            var pieces = new Dictionary<Tile, (Tile cap, Tile body)>
            {
                [sewerWall] = (WallPiece("sewer_wall", "cap"), WallPiece("sewer_wall", "body")),
                [brick] = (WallPiece("brick_wall", "cap"), WallPiece("brick_wall", "body")),
            };
            var source = new Dictionary<Vector3Int, Tile>();
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
                if (kit.Walls.GetTile(pos) is Tile t && pieces.ContainsKey(t)) source[pos] = t;
            foreach (var pair in source)
                kit.Walls.SetTile(pair.Key, source.ContainsKey(pair.Key + Vector3Int.up) ? pieces[pair.Value].body : pieces[pair.Value].cap);
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        private static Tile WallPiece(string wall, string part) =>
            LevelKit.TileFromSprite("City/Blend", "wall_" + wall + "_" + part + "_solid",
                LevelKit.Root + "/Art/Environment/City/Tiles/Blend/wall_" + wall + "_" + part + ".png", true);

        // ------------------------------------------------------------------ room content (spec "Nội dung từng room")
        private static readonly Color SewerLight = new Color(0.62f, 0.86f, 0.8f);

        private static void PlaceRoomContent(LevelKit kit)
        {
            // R0 Entrance — Rook climbs down from Level 7's open manhole; a drum for cover, shadow in the east corner.
            kit.Dressing("Manhole above (open)", Theme, "manhole_03", new Vector2(5.5f, 5.1f), -8);
            Solid(kit, "Entrance Drum", "oil_drum_00", new Vector2(9.4f, 7.4f), new Vector2(0.6f, 0.5f));
            kit.PointLight("Entrance shaft light", new Vector2(5.5f, 5.6f), 3.5f, 0.8f, SewerLight);
            kit.DarkZone(new Vector2(9.5f, 3.5f), new Vector2(3f, 3f), "Entrance shadow");

            // R1 West channel — valve ▲ on the west bank, crates on the east bank, shadow along the west bank.
            Valve(kit, "Valve Triangle", "city-08-valve-triangle", "valve_b_opened", "▲", new Vector2(4.5f, 21.5f));
            Solid(kit, "West Bank Crates", "crate_stack", new Vector2(10.5f, 23.2f));
            kit.SupportPickup("West Stone", "stone", new Vector2(3.5f, 15.5f), "city-08-stone-west");
            kit.DarkZone(new Vector2(4.5f, 20f), new Vector2(5f, 10f), "West bank and bridge shadow");

            // R2 Pump room — valve ■, drums and crates, a dumpster to hide in (south-west corner).
            Valve(kit, "Valve Square", "city-08-valve-square", "valve_c_opened", "■", new Vector2(25.5f, 7.5f));
            Solid(kit, "Pump Drum A", "oil_drum_00", new Vector2(19f, 7.4f), new Vector2(0.6f, 0.5f));
            Solid(kit, "Pump Drum B", "oil_drum_01", new Vector2(20.2f, 7.4f), new Vector2(0.6f, 0.5f));
            Solid(kit, "Pump Crates", "crate_stack", new Vector2(21.6f, 7.4f));
            Dumpster(kit, "city-08-dumpster-pump", new Vector2(19.8f, 2.4f), new Vector2(19.8f, 4.3f));
            kit.SupportPickup("Pump Can", "tin_can", new Vector2(23f, 3.5f), "city-08-can-pump");
            kit.PointLight("Pump room bulb", new Vector2(23f, 6f), 4.5f, 0.8f, LampColor);

            // R3 Junction — hub with two grate bridges; shadow over the north half.
            Solid(kit, "Junction Drum", "oil_drum_01", new Vector2(29.6f, 22.4f), new Vector2(0.6f, 0.5f));
            kit.DarkZone(new Vector2(24.5f, 22f), new Vector2(13f, 4f), "Junction north shadow");

            // R4 East channel — valve ● on the west bank (the channel blocks the east half).
            Valve(kit, "Valve Circle", "city-08-valve-circle", "valve_a_opened", "●", new Vector2(39.5f, 20.5f));
            kit.SupportPickup("East Bottle", "glass_bottle", new Vector2(41.5f, 15.5f), "city-08-bottle-east");

            // R5 Maintenance room — the chest key on the shelf (needs all three valves), a dumpster.
            Solid(kit, "Maintenance Shelf", "crate_stack", new Vector2(45.6f, 6.6f));
            kit.QuestPickup("Maintenance Chest Key", "brass_key", new Vector2(44.4f, 6.5f), "city-08-chest-key", "sewer_chest_key",
                "maintenance_chest_key_found", "Lấy chìa khóa hòm bảo trì");
            Dumpster(kit, "city-08-dumpster-maintenance", new Vector2(39f, 2.4f), new Vector2(39f, 4.3f));
            kit.SupportPickup("Maintenance Energy", "energy_drink", new Vector2(41.5f, 7.2f), "city-08-energy-maintenance");
            kit.DarkZone(new Vector2(45f, 5f), new Vector2(3f, 6f), "Maintenance shelf shadow");
            kit.PointLight("Maintenance bulb", new Vector2(40.5f, 5f), 4.5f, 0.75f, LampColor);

            // R6 Barrier vault — the barrier opens with the third valve; the chest holds the market exit key (checkpoint).
            var b = Level08Layout.Barrier;
            kit.Gate("Sewer Barrier", Theme, "sewer_barrier_", new Vector2((b.Left + b.Right + 1) * 0.5f, b.Bottom), "city-08-barrier",
                "valve_c_opened", "Cửa chắn cống", true, new Vector2(b.Right - b.Left + 1, 0.9f), new Vector2(0f, 0.45f));
            var chest = kit.Chest("Maintenance Chest", new Vector2(24.5f, 32.2f), "city-08-chest", "market_exit_key_found", "Mở hòm bảo trì");
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++) frames[i] = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "maintenance_chest_" + i.ToString("00")));
            chest.GetComponent<SpriteRenderer>().sprite = frames[0];
            LevelKit.SetArray(chest, "openFrames", frames);
            kit.Checkpoint("after-chest", new Vector2(24.5f, 30f), "market_exit_key_found");

            // R7 Market exit — the manhole up to the night market (objective 6).
            var manholeClosed = kit.Dressing("Market Manhole (closed)", Theme, "manhole_00", new Vector2(43.5f, 31.8f), -8);
            var manholeOpen = kit.Dressing("Market Manhole (open)", Theme, "manhole_03", new Vector2(43.5f, 31.8f), -8);
            manholeOpen.SetActive(false);
            kit.QuestAction(manholeClosed, "city-08-manhole", "sewer_exit_opened", "Mở nắp cống lên chợ", "interact", 1.1f);
            kit.Reveal("sewer_exit_opened", new[] { manholeOpen }, new[] { manholeClosed });
            kit.AutoAdvance("sewer_exit_opened", 1.4f, "Rook trèo lên chợ đêm…");
            kit.DarkZone(new Vector2(41f, 32.2f), new Vector2(9f, 3.2f), "Market exit north shadow");
            Solid(kit, "Exit Alarm Light", "alarm_light_00", new Vector2(38f, 32.6f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            kit.PointLight("Exit alarm glow", new Vector2(38f, 33.2f), 3.5f, 0.7f, new Color(1f, 0.45f, 0.35f));
            kit.PointLight("Exit shaft light", new Vector2(43.5f, 32f), 3.5f, 0.8f, SewerLight);
        }

        /// <summary>Five police, four with flashlights; every waypoint sits on a dry room cell. Sight is 5 m in the dark
        /// sewer (6 m elsewhere).</summary>
        private static void PlaceGuards(LevelKit kit)
        {
            const float sight = 5f;
            // R1: paces the east bank just south of the grate bridge; the west bank (valve ▲) and the bridge lie in shadow.
            kit.Guard("West Channel Patrol", new Vector2(8.5f, 16.5f), new[] { new Vector2(8.5f, 16.5f), new Vector2(11f, 16.5f) },
                flashlight: true, visionRange: sight);
            // R2: paces the south band between the C3 mouth side and the C9 pipe mouth.
            kit.Guard("Pump Room Patrol", new Vector2(21.5f, 3f), new[] { new Vector2(21.5f, 3f), new Vector2(27f, 3.5f) },
                visionRange: sight);
            // R3: south half, out over the west bridge and back.
            kit.Guard("Junction Patrol", new Vector2(29.5f, 15.5f), new[]
            {
                new Vector2(29.5f, 15.5f), new Vector2(19.5f, 15.5f), new Vector2(21f, 17f), new Vector2(21f, 21f), new Vector2(21f, 17f)
            }, flashlight: true, visionRange: sight);
            // R5: slow beat along the north wall, past the C6 mouth.
            kit.Guard("Maintenance Watch", new Vector2(40f, 7.5f), new[] { new Vector2(40f, 7.5f), new Vector2(43f, 7.5f) },
                flashlight: true, visionRange: sight, patrolSpeed: 1.6f);
            // R7: slow beat along the south wall; the manhole sits in the shadow by the north wall.
            kit.Guard("Market Exit Watch", new Vector2(39f, 29f), new[] { new Vector2(39f, 29f), new Vector2(44f, 29f) },
                flashlight: true, visionRange: sight, patrolSpeed: 1.6f);
        }

        /// <summary>A valve: QuestAction plus feedback that animates valve_00..03, snaps back on a wrong order and clanks.</summary>
        private static GameObject Valve(LevelKit kit, string name, string stableId, string objectiveId, string symbol, Vector2 at)
        {
            var valve = Solid(kit, name, "valve_00", at, new Vector2(0.7f, 0.5f), new Vector2(0f, -0.1f));
            kit.QuestAction(valve, stableId, objectiveId, "Gạt van " + symbol, "interact", 1f);
            var feedback = valve.AddComponent<SequenceResetFeedback>();
            LevelKit.Set(feedback, "session", kit.Session);
            LevelKit.Set(feedback, "objectiveId", objectiveId);
            LevelKit.Set(feedback, "symbol", symbol);
            LevelKit.Set(feedback, "spriteRenderer", valve.GetComponent<SpriteRenderer>());
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++) frames[i] = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "valve_" + i.ToString("00")));
            LevelKit.SetArray(feedback, "openFrames", frames);
            return valve;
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
