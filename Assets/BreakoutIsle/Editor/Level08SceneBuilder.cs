using System;
using System.Collections.Generic;
using System.Linq;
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
    /// open the chest behind the barrier for the market exit key, then leave through the outfall pipe.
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
                "Lấy cuốc chim ở phòng bảo trì",
                "Mở cửa ống cống khi nước đã ngừng",
                "Cuốc mảnh đất nứt ở cuối đường cống",
                "Mở hòm lấy chìa ống xả",
                "Mở song sắt ống xả lên chợ"
            }, new Vector2(5.5f, 4.5f), "city-08-start");
            kit.Ambience("ambience.city");
            var intro = new GameObject("Cipher Note Reminder").AddComponent<LevelIntroMessage>();
            LevelKit.Set(intro, "session", kit.Session);
            LevelKit.Set(intro, "message", "Tờ mật mã: ● → ▲ → ■");
            PlaceRoomContent(kit);
            PlaceGuards(kit);

            kit.Finish(MapLayout(), "8 rooms + 9 corridors split by water channels: three valves shut off a pipe, a long tunnel to a dig room, outfall pipe exit.");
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

            PaintWalls(kit);
            PaintPipes(kit);
            foreach (var map in new[] { kit.Floor, kit.Walls, kit.Water, kit.Decor })
            {
                map.CompressBounds();
                map.RefreshAllTiles();
                EditorUtility.SetDirty(map);
            }
        }

        /// <summary>Tall north walls (two face rows, Tools/draw_sewer_walls.py) and wall-top slabs everywhere else,
        /// auto-joined by which sides face open ground. Spec: Docs/_specs/level08-sewer-walls.md.</summary>
        private static void PaintWalls(LevelKit kit)
        {
            var open = Level08Layout.WalkableCells();
            foreach (var w in Level08Layout.Water) foreach (var c in w.All()) open.Add(c);
            open.RemoveWhere(Level08Layout.PipePassage.Contains);
            var faces = Level08Layout.NorthFaces(wallOverPassage: true);
            var b = Level08Layout.Bounds;
            // The pipe passage is painted as wall without a collider, drawn over Rook once his feet are inside it (y ≥ 24).
            var cover = kit.ExtraTilemap("Pipe passage cover", "Vision", -Level08Layout.PipePassage.Bottom * 100, false);
            void Paint(Vector2Int c, string name)
            {
                if (Level08Layout.PipePassage.Contains(c)) cover.SetTile(new Vector3Int(c.x, c.y, 0), SewerTile(name, false));
                else kit.Walls.SetTile(new Vector3Int(c.x, c.y, 0), SewerTile(name));
            }
            var tops = new HashSet<Vector2Int>();
            foreach (var c in open.Concat(faces.Keys))
            for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++)
            {
                var n = new Vector2Int(c.x + dx, c.y + dy);
                if (!open.Contains(n) && !faces.ContainsKey(n) && n.x >= b.Left && n.x <= b.Right && n.y >= b.Bottom && n.y <= b.Top)
                    tops.Add(n);
            }

            foreach (var f in faces)
            {
                var edge = (open.Contains(f.Key + Vector2Int.left) ? 1 : 0) | (open.Contains(f.Key + Vector2Int.right) ? 2 : 0);
                Paint(f.Key, $"face_{WallMaterial(f.Key)}_{(f.Value == 1 ? "lower" : "upper")}_{edge}");
            }
            foreach (var t in tops)
            {
                var mask = (tops.Contains(t + Vector2Int.up) ? 0 : 1) | (tops.Contains(t + Vector2Int.right) ? 0 : 2) |
                           (tops.Contains(t + Vector2Int.down) ? 0 : 4) | (tops.Contains(t + Vector2Int.left) ? 0 : 8);
                Paint(t, $"walltop_{WallMaterial(t)}_{mask:00}");
            }
            // Characters stand in front of the 2-row faces: walls always draw behind every actor (y-sorted, ≥ -3700 here).
            kit.Walls.GetComponent<TilemapRenderer>().sortingOrder = -10000;
        }

        /// <summary>Pipes run along every north wall (upper face row) and over the channels: down R1 and R4, across R3.
        /// Where a grate bridge crosses, the pipe passes under it so nobody walks on a pipe.</summary>
        private static void PaintPipes(LevelKit kit)
        {
            // Actors layer so the pipes draw over the wall faces; no collider, decoration only.
            var pipes = kit.ExtraTilemap("Wall pipes", "Vision", -9990, false);
            void Put(Vector2Int c, string name) => pipes.SetTile(new Vector3Int(c.x, c.y, 0), SewerTile(name, false));
            var faces = Level08Layout.NorthFaces(wallOverPassage: true);
            foreach (var f in faces)
                if (f.Value == Level08Layout.FaceHeight && !Level08Layout.PipePassage.Contains(f.Key))
                    Put(f.Key, f.Key.x % 4 == 0 ? "pipe_h_flange" : "pipe_h");
            foreach (var (c, vertical) in Level08Layout.ChannelPipes())
                Put(c, vertical ? (c.y % 4 == 0 ? "pipe_v_flange" : "pipe_v") : (c.x % 4 == 0 ? "pipe_h_flange" : "pipe_h"));
            // A vertical channel pipe tees off the wall pipe and runs down the face to the water.
            foreach (var f in faces)
                if (Array.IndexOf(Level08Layout.ChannelPipeColumns, f.Key.x) >= 0 && Level08Layout.IsWater(f.Key + Vector2Int.down * f.Value))
                    Put(f.Key, f.Value == Level08Layout.FaceHeight ? "pipe_tee_down" : "pipe_v");
            foreach (var v in Level08Layout.Valves)
            {
                Put(v.face, "pipe_v");
                Put(v.face + Vector2Int.up, "pipe_tee_down");
            }
            pipes.RefreshAllTiles();
        }

        /// <summary>Pump room, maintenance room and market exit are built rooms: brick instead of sewer stone.</summary>
        private static string WallMaterial(Vector2Int cell)
        {
            foreach (var id in new[] { "R2", "R5", "R7" })
            {
                var a = Level08Layout.RoomById(id).Area;
                if (cell.x >= a.Left - 1 && cell.x <= a.Right + 1 && cell.y >= a.Bottom - 1 && cell.y <= a.Top + Level08Layout.FaceHeight + 1)
                    return "brick";
            }
            return "sewer";
        }

        private static Tile SewerTile(string name, bool solid = true) =>
            LevelKit.TileFromSprite("City/Sewer", name + (solid ? "_solid" : ""),
                LevelKit.Root + "/Art/Environment/City/Tiles/Sewer/" + name + ".png", solid);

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
            Valve(kit, "Valve Triangle", "city-08-valve-triangle", "valve_b_opened", "▲", Level08Layout.ValvePosition("▲"));
            Solid(kit, "West Bank Crates", "crate_stack", new Vector2(10.5f, 23.2f));
            kit.SupportPickup("West Stone", "stone", new Vector2(3.5f, 15.5f), "city-08-stone-west");
            kit.DarkZone(new Vector2(4.5f, 20f), new Vector2(5f, 10f), "West bank and bridge shadow");

            // R2 Pump room — valve ■, drums and crates, a dumpster to hide in (south-west corner).
            Valve(kit, "Valve Square", "city-08-valve-square", "valve_c_opened", "■", Level08Layout.ValvePosition("■"));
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
            Valve(kit, "Valve Circle", "city-08-valve-circle", "valve_a_opened", "●", Level08Layout.ValvePosition("●"));
            kit.SupportPickup("East Bottle", "glass_bottle", new Vector2(41.5f, 15.5f), "city-08-bottle-east");

            // R5 Maintenance room — the pickaxe on the shelf (digs up the chest in R6), a dumpster.
            Solid(kit, "Maintenance Shelf", "crate_stack", new Vector2(45.6f, 6.6f));
            kit.QuestPickup("Pickaxe", "pickaxe", new Vector2(44.4f, 6.5f), "city-08-pickaxe", "pickaxe", "pickaxe_found", "Lấy cuốc chim");
            Dumpster(kit, "city-08-dumpster-maintenance", new Vector2(39f, 2.4f), new Vector2(39f, 4.3f));
            kit.SupportPickup("Maintenance Energy", "energy_drink", new Vector2(41.5f, 7.2f), "city-08-energy-maintenance");
            kit.DarkZone(new Vector2(45f, 5f), new Vector2(3f, 6f), "Maintenance shelf shadow");
            kit.PointLight("Maintenance bulb", new Vector2(40.5f, 5f), 4.5f, 0.75f, LampColor);

            // R3 tunnel pipe (Docs/_specs/level08-pipe-tunnel.md) — a small round pipe in R3's north wall face, at the foot
            // of the wall over the C7 passage. Water pours from it into the channel until the third valve shuts it off;
            // then its grate unlocks and Rook crawls in. The object stands on the floor edge so the wall never hides it
            // from the interactor; the sprite rises on the wall.
            var bar = Level08Layout.Barrier;
            var pipeAt = new Vector2((bar.Left + bar.Right + 1) * 0.5f, bar.Bottom - 0.02f);
            var pipeWet = Looping(kit.Prop("Tunnel Pipe (flowing)", Theme, "round_pipe_wet_00", pipeAt, false), "round_pipe_wet_");
            var pipeDry = kit.Prop("Tunnel Pipe (dry)", Theme, "round_pipe_dry", pipeAt, false);
            var pipeOpen = kit.Prop("Tunnel Pipe (open)", Theme, "round_pipe_open", pipeAt, false);
            var pipeStream = Looping(kit.Dressing("Tunnel pipe stream", Theme, "pipe_stream_00", pipeAt, -8), "pipe_stream_");
            foreach (var shut in new[] { pipeWet, pipeDry })
            {
                // The grate blocks the passage row; a child, since the interactor's sight check ignores the target's own colliders.
                var grate = new GameObject("Grate (blocks walking)") { layer = LayerMask.NameToLayer("World") };
                grate.transform.SetParent(shut.transform, false);
                var box = grate.AddComponent<BoxCollider2D>();
                box.size = new Vector2(bar.Right - bar.Left + 1, 0.5f);
                box.offset = new Vector2(0f, 0.3f);
            }
            kit.QuestAction(pipeDry, "city-08-pipe-door", "pipe_door_opened", "Mở song cống tròn", "interact", 1.1f);
            kit.Reveal("valve_c_opened", Array.Empty<GameObject>(), new[] { pipeWet, pipeStream });
            kit.Reveal("valve_c_opened", new[] { pipeDry }, null, "pipe_door_opened");
            kit.Reveal("pipe_door_opened", new[] { pipeOpen });
            kit.PointLight("Tunnel bend light", new Vector2(15f, 31f), 3f, 0.55f, SewerLight);

            // R6 Dig room — empty; cracked earth on the south side. The pickaxe digs up a chest holding the market exit key.
            var dig = kit.Dressing("Cracked Earth", Theme, "dig_cracked", new Vector2(24.5f, 33f), -7);
            kit.QuestAction(dig, "city-08-dig", "buried_chest_dug", "Cuốc đất", "interact", 1.1f);
            var hole = kit.Dressing("Dug Hole", Theme, "dig_hole", new Vector2(24.5f, 33f), -7);
            var chest = kit.Chest("Buried Chest", new Vector2(24.5f, 32.9f), "city-08-chest", "market_exit_key_found", "Mở hòm lấy chìa ống xả");
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++) frames[i] = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "maintenance_chest_" + i.ToString("00")));
            chest.GetComponent<SpriteRenderer>().sprite = frames[0];
            LevelKit.SetArray(chest, "openFrames", frames);
            kit.Reveal("buried_chest_dug", new[] { hole, chest.gameObject }, new[] { dig });
            kit.Checkpoint("after-chest", new Vector2(24.5f, 35f), "market_exit_key_found");
            kit.PointLight("Dig room light", new Vector2(24.5f, 34.5f), 4f, 0.6f, SewerLight);

            // R7 Market exit — a big half-round outfall pipe juts out of the middle of the north wall (5×4 tiles); unlock its door to leave
            // (objective 6). The object stands on the top floor row so the wall never hides it from the interactor;
            // the sprite (bottom pivot) rises over the wall. The stable id is kept from the old manhole for saves.
            var r7 = Level08Layout.RoomById("R7").Area;
            var outfallAt = new Vector2((r7.Left + r7.Right + 1) * 0.5f, r7.Top + 0.3f);
            // The pipe runs back through the wall; water flows out of its tunnel (4 looping frames per state).
            var outfallClosed = Looping(kit.Prop("Market Outfall (closed)", Theme, "outfall_closed_00", outfallAt, false), "outfall_closed_");
            var outfallOpen = Looping(kit.Prop("Market Outfall (open)", Theme, "outfall_open_00", outfallAt, false), "outfall_open_");
            outfallOpen.SetActive(false);
            kit.QuestAction(outfallClosed, "city-08-manhole", "sewer_exit_opened", "Mở khoá song ống xả lên chợ", "interact", 1.5f);
            kit.Reveal("sewer_exit_opened", new[] { outfallOpen }, new[] { outfallClosed });
            PipeBlocker(outfallClosed);
            kit.AutoAdvance("sewer_exit_opened", 1.4f, "Rook chui qua ống xả lên chợ đêm…");
            // A wide stream runs from the pipe mouth across R7 and under its south wall (decoration, walkable).
            // Sprite top (pivot) sits 12 px under the pipe lip; the water ends at row 182, on the south wall edge.
            Looping(kit.Dressing("Outfall stream", Theme, "outfall_stream_00", outfallAt + new Vector2(0f, 12f / 32f), -8), "outfall_stream_");
            kit.DarkZone(new Vector2(41f, 32.2f), new Vector2(9f, 3.2f), "Market exit north shadow");
            // Alarm bolted to the lower wall face under the pipe, clear of the outfall (sorts behind Rook at the wall).
            kit.Prop("Exit Alarm Light", Theme, "alarm_wall_00", new Vector2(37.9f, r7.Top + 0.95f), false);
            kit.PointLight("Exit alarm glow", new Vector2(37.9f, r7.Top + 2f), 3.5f, 0.7f, new Color(1f, 0.45f, 0.35f));
            // Moss creeps over the R7 wall, thickest around the outfall.
            var moss = kit.ExtraTilemap("Wall moss", "Vision", -9995, false);
            foreach (var f in Level08Layout.NorthFaces())
            {
                if (f.Key.x < r7.Left || f.Key.x > r7.Right || f.Key.y <= r7.Top) continue;
                var d = Mathf.Abs(f.Key.x + 0.5f - outfallAt.x);
                var level = d <= 3f ? 3 : d <= 4.5f ? 2 : 1;
                moss.SetTile(new Vector3Int(f.Key.x, f.Key.y, 0),
                    SewerTile($"moss_{(f.Value == 1 ? "lower" : "upper")}_{level}_{(f.Key.x + f.Value) & 1}", false));
            }
            kit.PointLight("Exit outfall light", new Vector2(outfallAt.x, 33f), 3.5f, 0.8f, SewerLight);
        }

        /// <summary>The outfall juts over the top floor row and blocks walking. A child of the pipe, since the interactor's
        /// sight check ignores the target's own colliders.</summary>
        private static void PipeBlocker(GameObject pipe)
        {
            var mouth = new GameObject("Mouth (blocks walking)") { layer = LayerMask.NameToLayer("World") };
            mouth.transform.SetParent(pipe.transform, false);
            var box = mouth.AddComponent<BoxCollider2D>();
            box.size = new Vector2(4.4f, 0.7f);
            box.offset = new Vector2(0f, 0.35f);
        }

        private static GameObject Looping(GameObject go, string framePrefix)
        {
            var frames = new Sprite[4];
            for (var i = 0; i < frames.Length; i++) frames[i] = LevelKit.SpriteAt(LevelKit.PropPath(Theme, framePrefix + i.ToString("00")));
            LevelKit.SetArray(go.AddComponent<LoopingSprite>(), "frames", frames);
            return go;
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
            // R7: slow beat along the south wall; the outfall sits in the shadow by the north wall.
            kit.Guard("Market Exit Watch", new Vector2(39f, 29f), new[] { new Vector2(39f, 29f), new Vector2(44f, 29f) },
                flashlight: true, visionRange: sight, patrolSpeed: 1.6f);
        }

        /// <summary>A valve: QuestAction plus feedback that animates valve_00..03, snaps back on a wrong order and clanks.</summary>
        private static GameObject Valve(LevelKit kit, string name, string stableId, string objectiveId, string symbol, Vector2 at)
        {
            // On the wall pipe (the wall already blocks): no body collider; turned from the floor row below.
            var valve = kit.Prop(name, Theme, "valve_pipe_00", at, false);
            kit.QuestAction(valve, stableId, objectiveId, "Gạt van " + symbol, "interact", 1.3f);
            var feedback = valve.AddComponent<SequenceResetFeedback>();
            LevelKit.Set(feedback, "session", kit.Session);
            LevelKit.Set(feedback, "objectiveId", objectiveId);
            LevelKit.Set(feedback, "symbol", symbol);
            LevelKit.Set(feedback, "spriteRenderer", valve.GetComponent<SpriteRenderer>());
            var frames = new Sprite[4];
            for (var i = 0; i < 4; i++) frames[i] = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "valve_pipe_" + i.ToString("00")));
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
            foreach (var k in Level08Layout.Corridors)
                foreach (var p in k.Parts)
                    regions.Add(new LevelMapRegion(k.Id, p.WorldRect, new Color(0.3f, 0.42f, 0.44f), null));
            var b = Level08Layout.Bounds;
            return LevelKit.Layout("CỐNG NGẦM · MÀN 08/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Valve circle marker", new Vector2(39.5f, 20.5f), new Color(1f, 0.85f, 0.3f), "●", 8f),
                    new LevelMapMarker("Valve triangle marker", new Vector2(4.5f, 21.5f), new Color(1f, 0.85f, 0.3f), "▲", 8f),
                    new LevelMapMarker("Valve square marker", new Vector2(25.5f, 7.5f), new Color(1f, 0.85f, 0.3f), "■", 8f),
                    new LevelMapMarker("Pipe door marker", new Vector2(25f, 24.5f), new Color(0.8f, 0.8f, 0.85f), "CỬA ỐNG", 8f),
                    new LevelMapMarker("Dig marker", new Vector2(24.5f, 33f), new Color(1f, 0.7f, 0.3f), "ĐẤT NỨT", 8f),
                    new LevelMapMarker("Outfall marker", new Vector2(41.5f, 33.5f), new Color(1f, 0.48f, 0.27f), "RA", 10f)
                });
        }
    }
}
