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
    /// Level 10 — Harbor, the final level (Map 3). Nine rooms joined by corridors (see <see cref="Level10Layout"/>): badge
    /// through the harbor gate, work the crane to hoist the container off the way into yard B, dig up the package holding
    /// the boat key, sneak into the police post for the pier gate key, open the pier gate (alarm + 60 s countdown) and run
    /// the long pier to the boat. Spec: Docs/_specs/level10-harbor.md, Docs/_specs/level10-quest-rework.md.
    /// </summary>
    public static class Level10SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 10 Harbor")]
        public static void Build()
        {
            var kit = new LevelKit("city-10", "Level10_Harbor");
            kit.BeginScene(0.34f, new Color(0.56f, 0.62f, 0.86f), new Color(0.03f, 0.04f, 0.07f));
            PaintTiles(kit);

            kit.Begin("Level10_Objectives", "CampaignLevel10", new[]
            {
                "Quẹt thẻ mở cổng cảng",
                "Lấy cuốc chim ở văn phòng ký gửi",
                "Điều khiển cần cẩu nhấc container chặn lối bãi B",
                "Dùng cuốc chim cuốc đất ở bãi B lấy gói hàng – chìa ca nô",
                "Lẻn vào đồn cảnh sát lấy chìa khoá cổng cầu tàu",
                "Mở cổng cầu tàu",
                "Chạy tới ca nô, mở khoá trước khi hết giờ"
            }, new Vector2(4.5f, 5.5f), "city-10-start");
            kit.Ambience("ambience.city");
            PlaceContainerWalls(kit);
            PlaceRoomContent(kit);
            PlaceGuards(kit);
            PlaceFinale(kit);

            kit.Finish(MapLayout(), "9 rooms + 9 corridors: gate, crane lift, buried boat key, police post key, pier gate, boat.");
        }

        // ------------------------------------------------------------------ tiles
        private const int Concrete = 1, Asphalt = 2;   // Level07SceneBuilder.GroundNames

        /// <summary>
        /// One seamless blended ground over the whole map (like the harbor concrete past the level 9 gate): asphalt on the
        /// vehicle lanes — the street, the gate post, the crane cabin and the lanes that carry the corridors on through the
        /// yards to the pier — concrete on the rest of the walkable cells; off the paths it stays dark, so an unwalled gap never reads as floor.
        /// </summary>
        private static void PaintGround(LevelKit kit)
        {
            bool Lane(Vector2Int c) =>
                c.x >= 22 && c.x <= 23 && c.y >= 4 && c.y <= 34 ||   // gate → C2 → yard A → C6 → warehouse
                c.y >= 4 && c.y <= 5 && c.x <= 23 ||                 // street → C1 → gate post
                c.y >= 19 && c.y <= 20 && c.x >= 16 && c.x <= 52 ||  // yard A → C4 → yard B
                c.x >= 30 && c.x <= 31 && c.y >= 2 && c.y <= 20 ||   // crane cabin → C5 → yard A
                c.y >= 33 && c.y <= 34 && c.x >= 22 && c.x <= 52;    // warehouse → C7 → pier
            var walk = Level10Layout.WalkableCells();
            int GroundOf(Vector2Int c)
            {
                var id = Level10Layout.AreaAt(c);
                return id == "R0" || id == "C1" || id == "C2" || id == "C4" || id == "C5" || id == "C6" || id == "C7" || Lane(c)
                    ? Asphalt : Concrete;
            }
            PaintBlendGround(kit, walk, GroundOf);
        }

        private static void PaintTiles(LevelKit kit)
        {
            // Walkable cells only: the ground is one blended layer painted after, no per-room floor tiles.
            foreach (var room in Level10Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, (x, y) => null);
            }
            foreach (var c in Level10Layout.Corridors)
                foreach (var p in c.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => null);
            PaintGround(kit);

            var quay = LevelKit.Tile(Theme, "quay_edge_top");
            var w = Level10Layout.Water;
            kit.PaintFloor(w.Left, w.Bottom - 1, w.Right, w.Bottom - 1, (x, y) => quay);
            kit.WaterRect(w.Left, w.Bottom, w.Right, w.Top, LevelKit.Tile(Theme, "harbor_water"));

            // Every wall is invisible: the stacked containers (PlaceContainerWalls) are what the player sees.
            var wall = LevelKit.InvisibleSolidTile();
            var b = Level10Layout.Bounds;
            kit.SurroundWithWalls(wall, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d) && !kit.Water.HasTile(cell + d)) kit.Walls.SetTile(cell + d, wall);
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        // ------------------------------------------------------------------ container walls
        private static readonly string[][] Front20 =
            { null, new[] { "cstack_f20_1a" }, new[] { "cstack_f20_2a", "cstack_f20_2b" }, new[] { "cstack_f20_3a", "cstack_f20_3b" } };
        private static readonly string[][] Front40 =
            { null, new[] { "cstack_f40_1a" }, new[] { "cstack_f40_2a", "cstack_f40_2b" }, new[] { "cstack_f40_3a", "cstack_f40_3b", "cstack_f40_step" } };
        private static readonly string[][] Ends =
            { null, new[] { "cstack_e_1a" }, new[] { "cstack_e_2a", "cstack_e_2b" }, new[] { "cstack_e_3a", "cstack_e_3b" } };

        /// <summary>
        /// Stacked containers are the walls of the whole map (Docs/_specs/level10-container-walls.md): long sides on the
        /// foot lines between the room bands (faces for the room below, roofs for the room above), end-on columns on the
        /// east / west edges, filler rows in the void east of the crane cabin and across the pier water. Every room is walled
        /// this way (the walls themselves are invisible).
        /// </summary>
        private static void PlaceContainerWalls(LevelKit kit)
        {
            var rows = new HouseRows(kit, Theme);
            var fill = new HouseRows(kit, Theme);   // behind a row or across the water: touches no path
            var col = 0;
            void Column(float centre, float foot, int tier, HouseRows to = null)
            {
                var set = Ends[tier];
                var name = set[col++ % set.Length];
                (to ?? rows).Row(centre - (HouseRows.Width(name) + 0.03f) / 2f, foot, name);
            }

            // ---- bottom band: R0, R1, R4 (y 2–8)
            ContainerRow(rows, 1f, 13f, 0f, new[] { 2, 1, 2 }, 13, edge: 2f);      // map's south edge: roofs
            ContainerRow(rows, 18f, 39f, 0f, new[] { 2, 1, 2 }, 3, edge: 2f);
            Column(1f, 2f, 3);                                                      // R0 west
            Column(1f, 5f, 2);
            foreach (var c in new[] { 17.15f, 15.55f, 13.95f })                     // either side of C1
            {
                Column(c, 6f, 1);
                Column(c, 0.7f, 1);
            }
            Column(29f, 2f, 3);                                                     // between R1 and R4
            Column(29f, 5.5f, 1);
            ContainerRow(fill, 39.05f, 64f, 4.55f, new[] { 3, 2, 3 }, 4);           // the void east of R4
            ContainerRow(fill, 39.05f, 64f, 0.1f, new[] { 2, 3, 1 }, 5);

            // ---- y 9–13: faces for the bottom band, roofs for R2 / R5; gaps for C2 and C5
            ContainerRow(rows, 1f, 22f, 9f, new[] { 3, 2, 3, 1 }, 0);
            ContainerRow(rows, 24f, 27.95f, 9f, new[] { 2 }, 1);
            ContainerRow(rows, 32f, 39.9f, 9f, new[] { 3, 1, 2 }, 2);
            ContainerRow(rows, 39.9f, 56f, 9f, new[] { 3 }, 8);                     // nothing below: full stacks reach R5
            ContainerRow(fill, 56.05f, 64f, 9f, new[] { 3 }, 9);
            ContainerRow(rows, 1f, 11.9f, 12.8f, new[] { 2 }, 9);                   // second row: roofs for R3

            // ---- middle band: R3, R2, R5 (y 14–26); columns broken by C3 and C4
            Column(1f, 16f, 3);                                                     // R3 west
            Column(1f, 20.5f, 2);
            foreach (var c in new[] { 15.2f, 13.6f, 12f, 33.8f, 35.4f, 37f })
            {
                Column(c, 14f, 2);
                Column(c, 21f, 3);
            }
            foreach (var c in new[] { 53.8f, 55.4f })                                // R5 east (the outer one touches no path)
            {
                var to = c > 55f ? fill : null;
                Column(c, 14f, 3, to);
                Column(c, 18.5f, 3, to);
                Column(c, 23f, 2, to);
            }
            foreach (var foot in new[] { 14f, 18.5f, 23f })                          // the void east of R5, under the long pier
                ContainerRow(fill, 56.25f, 64f, foot, new[] { 3, 2 }, (int)foot);

            // ---- y 25–30: R3 / R8 gap (columns either side of C9); two tiers under R6 / R7; gap for C6
            foreach (var c in new[] { 1f, 2.6f, 4.2f, 7.8f, 9.4f, 11f })
                Column(c, 25f, c < 3f || c > 10f ? 3 : 2);
            ContainerRow(rows, 11.05f, 22f, 27f, new[] { 2, 1, 2 }, 6);
            ContainerRow(rows, 24f, 56f, 27f, new[] { 2, 2, 1, 2 }, 7);
            ContainerRow(fill, 56.05f, 64f, 27f, new[] { 2 }, 8);                   // under the long pier: touches no path

            // ---- top band: R8, R6, R7 (y 31–37)
            Column(1f, 31f, 3);                                                     // R8 west
            Column(1f, 35.5f, 2);
            rows.Row(11.05f, 31.05f, "cstack_f40_1a");                              // C8: low south of it, tall north
            rows.Row(11.05f, 35f, "cstack_f40_3b");
            rows.Row(32f, 31.05f, "cstack_f20_1a");                                 // C7 likewise
            rows.Row(31.05f, 35f, "cstack_f40_3a");
            foreach (var c in new[] { 61.8f, 63.4f })                                // R7 east, past the far end of the pier
            {
                var to = c > 63f ? fill : null;
                Column(c, 31f, 3, to);
                Column(c, 35.5f, 2, to);
            }
            ContainerRow(rows, 1f, 11.9f, 38f, new[] { 3, 2 }, 10);                 // map's north edge: faces
            ContainerRow(rows, 15.05f, 30.95f, 38f, new[] { 3, 2, 3 }, 11);
            ContainerRow(fill, 36f, 64f, 38f, new[] { 3, 2, 3, 1 }, 12);            // across the pier water

            var walkable = Level10Layout.WalkableCells();
            rows.Finish(walkable);
            fill.Finish(walkable, requireTouch: false);
        }

        /// <summary>
        /// Long-side stacks filling <paramref name="x0"/>..<paramref name="x1"/> on one foot line, tiers cycling through
        /// <paramref name="tiers"/> and 40 ft / 20 ft alternating; the leftover centres the row. With <paramref name="edge"/>
        /// the row stands south of that street edge and shows its roofs up to it.
        /// </summary>
        private static void ContainerRow(HouseRows rows, float x0, float x1, float foot, int[] tiers, int seed, float? edge = null)
        {
            var picks = new List<string>();
            var used = 0f;
            for (var i = 0; ; i++)
            {
                var tier = tiers[(i + seed) % tiers.Length];
                var room = x1 - x0 - used;
                var long40 = Front40[tier][(i + seed) % Front40[tier].Length];
                var short20 = Front20[tier][(i + seed) % Front20[tier].Length];
                var name = (i + seed) % 3 != 1 && room >= HouseRows.Width(long40) ? long40 : room >= HouseRows.Width(short20) ? short20 : null;
                if (name == null) break;
                picks.Add(name);
                used += HouseRows.Width(name);
            }
            var start = x0 + (x1 - x0 - used) / 2f;
            if (edge.HasValue) rows.BackRow(start, edge.Value, 0f, picks.ToArray());
            else rows.Row(start, foot, picks.ToArray());
        }

        // ------------------------------------------------------------------ rooms
        private static void PlaceRoomContent(LevelKit kit)
        {
            // R0 Harbor road — start, a dumpster to hide in, lamp and bollards.
            Dumpster(kit, "city-10-dumpster-road", new Vector2(9.5f, 7.6f), new Vector2(9.5f, 6.4f));
            Lamp(kit, "Road Lamp", new Vector2(6.5f, 8.6f));
            Solid(kit, "Road Bollard A", "bollard", new Vector2(11.6f, 3f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            Solid(kit, "Road Bollard B", "bollard", new Vector2(11.6f, 7f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));

            // R1 Gate post — the harbor gate seals C2 until the pass is swiped (objective 1, consumes port_pass).
            var g = Level10Layout.Gate;
            // Drawn standing in the wall line (foot 9, flush with the container stacks); its collider still seals the Gate cells.
            kit.Gate("Harbor Gate", Theme, "harbor_gate_", new Vector2((g.Left + g.Right + 1) * 0.5f, g.Bottom + 0.9f), "city-10-harbor-gate",
                "harbor_access_opened", "Quẹt thẻ mở cổng cảng", false, new Vector2(g.Right - g.Left + 1, 0.9f), new Vector2(0f, -0.45f));
            Solid(kit, "Gate Post Desk", "police_desk", new Vector2(26.6f, 3.2f), new Vector2(2.6f, 0.8f), new Vector2(0f, 0.4f));
            WallMounted(kit, "Gate Post Alarm", "alarm_wall_00", 26.4f, 9f, 9.4f);
            kit.PointLight("Gate post light", new Vector2(23f, 5.5f), 5f, 0.8f, LampColor);

            // R2 Container yard A — the hub: a container maze with shadow lanes between the rows.
            // Barricades of drums, crates and tyres between the lanes (the lane crossing in the middle stays clear).
            Barricade(kit, "Yard A Barricade NW", new Vector2(18.5f, 22.6f), "crate_stack", "oil_drum_00", "oil_drum_01");
            Barricade(kit, "Yard A Barricade NE", new Vector2(27.5f, 22.6f), "oil_drum_01", "tire_stack", "crate_stack");
            Barricade(kit, "Yard A Barricade SW", new Vector2(18.5f, 16.4f), "tire_stack", "crate_stack", "oil_drum_00");
            Barricade(kit, "Yard A Barricade SE", new Vector2(27.5f, 16.4f), "oil_drum_00", "oil_drum_01", "crate_stack");
            Solid(kit, "Yard A Crates", "crate_stack", new Vector2(31f, 25.2f));
            kit.DarkZone(new Vector2(23f, 17.4f), new Vector2(7f, 2f), "Yard A south lane shadow");
            kit.DarkZone(new Vector2(23f, 23.4f), new Vector2(7f, 2f), "Yard A north lane shadow");
            kit.DarkZone(new Vector2(16.8f, 19.3f), new Vector2(5.6f, 3.8f), "Yard A west corner shadow");   // C3 mouth to the south lane shadow
            kit.SupportPickup("Yard A Stone", "stone", new Vector2(17f, 25.4f), "city-10-stone-yard");
            kit.SupportPickup("Yard A Bottle", "glass_bottle", new Vector2(31.6f, 14.8f), "city-10-bottle-yard");

            // R3 Courier office — a pickaxe leans on the container wall (it digs up the boat key in yard B); crates, a
            // dumpster out back, an always-on camera.
            var pickaxe = kit.QuestPickup("Pickaxe", "pickaxe", new Vector2(3.4f, 24.8f), "city-10-pickaxe", "pickaxe", "pickaxe_found", "Lấy cuốc chim");
            pickaxe.GetComponent<SpriteRenderer>().sprite = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "pickaxe_leaning"));
            var pickTrigger = pickaxe.GetComponent<CircleCollider2D>();
            pickTrigger.radius = 0.8f;
            pickTrigger.offset = new Vector2(0f, 0.2f);
            Solid(kit, "Office Crates", "crate_stack", new Vector2(8.6f, 23.4f));
            Dumpster(kit, "city-10-dumpster-office", new Vector2(8.4f, 16.6f), new Vector2(8.4f, 17.8f));
            // Hangs on the container face over the room's north wall (sight starts on the floor row below it), looking
            // down towards the pickaxe and the room's middle; a wide sweep reaches from the pickaxe to the back dumpster.
            var officeCamera = kit.WallCameraAt("Camera Courier Office", new Vector2(8.1f, 24.9f), 160f, 26.2f);
            LevelKit.Set(officeCamera, "sweepArcDegrees", 90f);
            kit.PointLight("Office lamp", new Vector2(5f, 21f), 4.5f, 0.8f, LampColor);

            // R4 Crane cabin — the control box hangs on the container face over R4's top row (like the level 9 breaker):
            // its foot stands on that row, so it sorts in front of the stack and the E ray never meets the wall.
            var consoleIdle = kit.Prop("Crane Console", Theme, "crane_panel_00", new Vector2(34.5f, 8.9f), false);
            var consoleRun = kit.Prop("Crane Console (running)", Theme, "crane_panel_03", new Vector2(34.5f, 8.9f), false);
            consoleRun.SetActive(false);
            kit.QuestAction(consoleIdle, "city-10-crane-console", "container_route_opened", "Điều khiển cần cẩu", "interact", 1f);
            consoleIdle.GetComponent<CircleCollider2D>().offset = new Vector2(0f, 0.3f);   // at the box, in reach from the floor
            kit.Reveal("container_route_opened", new[] { consoleRun }, new[] { consoleIdle });   // lights up green once worked

            // R5 Container yard B — the crane hoists the blocking container at the mouth of C4 overhead (objective 2): it
            // hangs there on its cable, the way beneath open. The package with the boat key is buried in the yard.
            var k = Level10Layout.Blocker;
            // Lies lengthwise along the yard's west edge (doors to the camera), covering the Blocker cells.
            var blocking = kit.Prop("Blocking Container", Theme, "cbox_blue_end", new Vector2((k.Left + k.Right + 1) * 0.5f, k.Bottom), true,
                new Vector2(k.Right - k.Left + 1, k.Top - k.Bottom + 1), new Vector2(0f, (k.Top - k.Bottom + 1) * 0.5f));
            CraneLoad(kit, blocking);
            var dig = kit.Dressing("Buried Package", Theme, "dig_cracked", new Vector2(48.5f, 22f), -7);
            kit.QuestAction(dig, "city-10-dig", "boat_key_found", "Cuốc đất lấy gói hàng", "interact", 1.1f);   // needs the pickaxe
            var hole = kit.Dressing("Dug Hole", Theme, "dig_hole", new Vector2(48.5f, 22f), -7);
            hole.SetActive(false);
            kit.Reveal("boat_key_found", new[] { hole }, new[] { dig });
            kit.PointLight("Yard B lamp", new Vector2(48.5f, 23.5f), 3.5f, 0.55f, LampColor);
            kit.SupportPickup("Yard B Energy", "energy_drink", new Vector2(51f, 15f), "city-10-energy-yard");

            // R6 Warehouse — crates, drums, deep shadow and a dumpster.
            Solid(kit, "Warehouse Crates West", "crate_stack", new Vector2(17.4f, 32f));
            Solid(kit, "Warehouse Crates East", "crate_stack", new Vector2(28.6f, 36.4f));
            Solid(kit, "Warehouse Drum", "oil_drum_00", new Vector2(25.4f, 32f), new Vector2(0.6f, 0.5f));
            Dumpster(kit, "city-10-dumpster-warehouse", new Vector2(18.6f, 36.2f), new Vector2(18.6f, 35f));
            kit.DarkZone(new Vector2(24f, 34f), new Vector2(16f, 6f), "Warehouse darkness");   // on into the mouth of C7
            kit.SupportPickup("Warehouse Can", "tin_can", new Vector2(21.4f, 32.4f), "city-10-can-warehouse");

            // R7 Pier — the pier gate on its west column seals C7 (objective 5: the gate key, then the alarm); the boat
            // waits at the far east end of the long pier (objective 6) and ends the game.
            var pg = Level10Layout.PierGate;
            // Against the east end of C7's container walls; the collider still covers the PierGate cells.
            kit.Gate("Pier Gate", Theme, "pier_gate_side_", new Vector2(pg.Left + 0.2f, pg.Bottom), "city-10-pier-gate", "pier_gate_opened",
                "Mở cổng cầu tàu", false, new Vector2(0.9f, pg.Top - pg.Bottom + 1), new Vector2(0.3f, (pg.Top - pg.Bottom + 1) * 0.5f));
            kit.Checkpoint("after-pier-gate", new Vector2(37.5f, 33.6f), "pier_gate_opened");
            var boat = kit.Prop("Escape Boat", Theme, "boat", new Vector2(59f, 36.6f), false);
            kit.QuestAction(boat, "city-10-boat", "boat_escape_started", "Mở khoá ca nô", "interact", 1.5f);
            kit.AutoAdvance("boat_escape_started", 1.4f, "Rook nổ máy ca nô, rời đảo…");
            WallMounted(kit, "Pier Alarm West", "alarm_wall_00", 40f, 38f, 38.5f);   // on the stacks across the water
            WallMounted(kit, "Pier Alarm East", "alarm_wall_00", 47f, 38f, 38.5f);
            Lamp(kit, "Pier Lamp", new Vector2(43f, 31.6f));
            Lamp(kit, "Pier Lamp East", new Vector2(54f, 31.6f));
            // Moored hulls shade the quay edge: a strip along the water the pier patrol (on the south side) cannot see into.
            kit.DarkZone(new Vector2(48f, 35f), new Vector2(24f, 2f), "Pier quay shadow");

            // R8 Police post — the pier gate key lies on the desk by the north wall (objective 4); a guard paces the west
            // side, so Rook sneaks in along the shadowed south wall. Crates, a dumpster, the second energy drink.
            Solid(kit, "Police Desk", "police_desk", new Vector2(6.5f, 35.4f), new Vector2(2.6f, 0.8f), new Vector2(0f, 0.4f));
            // The interactable sits at the desk's front edge (the player's reach test must not cross the desk's collider);
            // only its sprite is drawn up on the desk top.
            var key = kit.Icon("Police Desk Key", "brass_key", new Vector2(6.9f, 35.3f));
            var keySprite = new GameObject("Key Sprite");
            keySprite.transform.SetParent(key.transform, false);
            keySprite.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            keySprite.transform.localScale = Vector3.one * 0.6f;
            var keyRenderer = keySprite.AddComponent<SpriteRenderer>();
            keyRenderer.sprite = key.GetComponent<SpriteRenderer>().sprite;
            keyRenderer.sortingLayerName = "Actors";
            UnityEngine.Object.DestroyImmediate(key.GetComponent<YSortRenderer>());
            UnityEngine.Object.DestroyImmediate(key.GetComponent<SpriteRenderer>());
            var keySort = keySprite.AddComponent<YSortRenderer>();
            LevelKit.Set(keySort, "orderOffset", 70);                                     // on the desk top, in front of the desk
            keyRenderer.sortingOrder = YSortRenderer.SortingOrderForY(35.95f, 100, 70);
            kit.QuestAction(key, "city-10-desk-key", "pier_gate_key_found", "Lấy chìa khoá cổng cầu tàu", "interact", 1f);
            kit.Reveal("pier_gate_key_found", null, new[] { key });
            kit.DarkZone(new Vector2(7f, 31.9f), new Vector2(8f, 1.8f), "Police post south wall shadow");
            kit.PointLight("Police post lamp", new Vector2(6.5f, 36.6f), 3.5f, 0.75f, LampColor);
            Solid(kit, "Post Crates", "crate_stack", new Vector2(3f, 36.4f));
            Dumpster(kit, "city-10-dumpster-shed", new Vector2(9.2f, 36.2f), new Vector2(9.2f, 35f));
            kit.SupportPickup("Post Energy", "energy_drink", new Vector2(9.5f, 32.5f), "city-10-energy-shed");
        }

        /// <summary>Seven police on duty plus the pier patrol that only turns out when the finale alarm goes off. Waypoints sit
        /// on room cells, on the 0.5 m pathfinding grid.</summary>
        private static void PlaceGuards(LevelKit kit)
        {
            // R1: the gate post guard turns at his desk in the east booth.
            // Posted guards stand and turn: a 2.5 s stop at each end of the half-metre beat, so they don't jiggle up and down.
            var gatePost = kit.Guard("Gate Post Guard", new Vector2(27f, 5f), new[] { new Vector2(27f, 5f), new Vector2(27f, 5.5f) }, patrolSpeed: 0.5f);
            LevelKit.Set(gatePost, "waypointPauseSeconds", 2.5f);
            // R2: two flashlight patrols — the west column and the north band.
            // The west patrol keeps to the north half of the column: the courier office mouth (C3) stays in his sight from
            // above, but a sneak along the shadows can time his back instead of facing him every four seconds.
            kit.Guard("Yard West Patrol", new Vector2(16.5f, 21.5f), new[] { new Vector2(16.5f, 21.5f), new Vector2(16.5f, 25f) }, flashlight: true);
            kit.Guard("Yard North Patrol", new Vector2(20f, 25f), new[] { new Vector2(20f, 25f), new Vector2(31f, 25f) }, flashlight: true);
            // R4: walks the east side of the crane cabin.
            kit.Guard("Crane Patrol", new Vector2(37.5f, 3f), new[] { new Vector2(37.5f, 3f), new Vector2(37.5f, 8f) }, patrolSpeed: 1.6f);
            // R6: one patrols the dark west aisle, one is posted at the door to the pier.
            // Keeps to the north of the aisle: the dark south wall is the sneak way to the police post (C8).
            kit.Guard("Warehouse Patrol", new Vector2(19f, 34.5f), new[] { new Vector2(19f, 34.5f), new Vector2(19f, 36.5f) }, patrolSpeed: 1.2f);
            // Posted just north of the door to the pier, watching the warehouse: three tiles off the doorway, so a sneak along
            // the dark south wall gets past him.
            var doorGuard = kit.Guard("Warehouse Door Guard", new Vector2(29.5f, 36.5f), new[] { new Vector2(29.5f, 36.5f), new Vector2(29.5f, 37f) }, patrolSpeed: 0.5f);
            LevelKit.Set(doorGuard, "waypointPauseSeconds", 2.5f);
            // R8: paces the west side of the police post, past the desk.
            kit.Guard("Police Post Guard", new Vector2(3.5f, 32f), new[] { new Vector2(3.5f, 32f), new Vector2(3.5f, 35.5f) }, patrolSpeed: 1.2f);
            // R7: the pier patrol appears with the alarm (objective 5).
            var pier = kit.Guard("Pier Patrol", new Vector2(38f, 32f), new[] { new Vector2(38f, 32f), new Vector2(59f, 32f) }, flashlight: true, patrolSpeed: 1.6f);
            pier.gameObject.SetActive(false);
            kit.Reveal("pier_gate_opened", new[] { pier.gameObject });
        }

        /// <summary>The 60 s finale: starts at the pier gate, flashes the alarm lamps, ends at the boat or in capture.</summary>
        private static void PlaceFinale(LevelKit kit)
        {
            var go = new GameObject("Finale Countdown");
            var finale = go.AddComponent<FinaleCountdown>();
            LevelKit.Set(finale, "session", kit.Session);
            LevelKit.Set(finale, "player", kit.Player.GetComponent<PlayerStealthState>());
            var lamps = new List<SpriteRenderer>();
            foreach (var name in new[] { "Gate Post Alarm", "Pier Alarm West", "Pier Alarm East" })
                lamps.Add(GameObject.Find(name).GetComponent<SpriteRenderer>());
            LevelKit.SetArray(finale, "alarmLights", lamps.ToArray());
            LevelKit.Set(finale, "lightOff", LevelKit.SpriteAt(LevelKit.PropPath(Theme, "alarm_wall_00")));
            LevelKit.Set(finale, "lightOn", LevelKit.SpriteAt(LevelKit.PropPath(Theme, "alarm_wall_01")));
        }

        /// <summary>A sprite hung on a container face at <paramref name="mountY"/>, sorted as if it stood just in front of the
        /// stack's foot <paramref name="wallFoot"/> so the stack never draws over it.</summary>
        private static GameObject WallMounted(LevelKit kit, string name, string sprite, float x, float wallFoot, float mountY)
        {
            var go = kit.Prop(name, Theme, sprite, new Vector2(x, mountY), false);
            var offset = Mathf.RoundToInt((mountY - wallFoot) * 100f) + 5;
            LevelKit.Set(go.GetComponent<YSortRenderer>(), "orderOffset", offset);
            go.GetComponent<SpriteRenderer>().sortingOrder = YSortRenderer.SortingOrderForY(mountY, 100, offset);
            return go;
        }

        /// <summary>Three obstacles side by side, one tile apart, centred on <paramref name="centre"/>: each solid and
        /// blocking sight, so together they cover like the container they replace.</summary>
        private static void Barricade(LevelKit kit, string name, Vector2 centre, params string[] sprites)
        {
            for (var i = 0; i < sprites.Length; i++)
            {
                var at = centre + new Vector2(i - (sprites.Length - 1) * 0.5f, (i % 2) * 0.15f);
                var size = sprites[i] == "crate_stack" ? new Vector2(0.95f, 0.6f) : sprites[i] == "tire_stack" ? new Vector2(0.7f, 0.45f) : new Vector2(0.75f, 0.5f);
                Solid(kit, name + " " + (i + 1), sprites[i], at, size, new Vector2(0f, size.y * 0.5f));
            }
        }

        /// <summary>Hooks the crane's cable onto <paramref name="container"/> (a cbox_*_end lying lengthwise) and lets
        /// <see cref="CraneLift"/> hoist it 2.6 m once the crane is worked (four slings cross the roof in an X); a soft shadow marks the ground beneath while it hangs.</summary>
        private static void CraneLoad(LevelKit kit, GameObject container)
        {
            const float roofFront = 1.25f;                                           // the cable sprite's foot: the roof's front edge (over the end face)
            var at = (Vector2)container.transform.position;
            var cable = kit.Prop("Crane Cable", Theme, "crane_hook_cable_v", at + new Vector2(0f, roofFront), false);
            cable.transform.SetParent(container.transform, true);
            var cableOrder = Mathf.RoundToInt(roofFront * 100f) + 5;                // just in front of the container
            LevelKit.Set(cable.GetComponent<YSortRenderer>(), "orderOffset", cableOrder);
            cable.GetComponent<SpriteRenderer>().sortingOrder = YSortRenderer.SortingOrderForY(at.y + roofFront, 100, cableOrder);
            var shadow = kit.Dressing("Crane Load Shadow", Theme, "lift_shadow_v", at, -6);
            shadow.SetActive(false);
            var lift = container.AddComponent<CraneLift>();
            LevelKit.Set(lift, "session", kit.Session);
            LevelKit.Set(lift, "objectiveId", "container_route_opened");
            LevelKit.Set(lift, "load", container.transform);
            LevelKit.SetArray(lift, "blockers", container.GetComponents<Collider2D>());
            LevelKit.SetArray(lift, "sorters", new[] { container.GetComponent<YSortRenderer>(), cable.GetComponent<YSortRenderer>() });
            LevelKit.Set(lift, "shadow", shadow);
        }

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.42f, 0.44f, 0.48f), ["R1"] = new Color(0.5f, 0.5f, 0.54f), ["R2"] = new Color(0.56f, 0.5f, 0.42f),
                ["R3"] = new Color(0.66f, 0.52f, 0.36f), ["R4"] = new Color(0.6f, 0.52f, 0.3f), ["R5"] = new Color(0.5f, 0.46f, 0.4f),
                ["R6"] = new Color(0.44f, 0.42f, 0.4f), ["R7"] = new Color(0.32f, 0.48f, 0.6f), ["R8"] = new Color(0.58f, 0.46f, 0.34f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level10Layout.Rooms)
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            foreach (var k in Level10Layout.Corridors)
                foreach (var p in k.Parts)
                    regions.Add(new LevelMapRegion(k.Id, p.WorldRect, new Color(0.4f, 0.42f, 0.45f), null));
            var b = Level10Layout.Bounds;
            return LevelKit.Layout("BẾN CẢNG · MÀN 10/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Gate marker", new Vector2(22.5f, 8.5f), new Color(1f, 0.48f, 0.27f), "CỔNG", 8f),
                    new LevelMapMarker("Pickaxe marker", new Vector2(3.4f, 24.5f), new Color(1f, 0.7f, 0.3f), "CUỐC", 8f),
                    new LevelMapMarker("Crane marker", new Vector2(34.5f, 8.5f), new Color(1f, 0.85f, 0.3f), "CẦN CẨU", 8f),
                    new LevelMapMarker("Dig marker", new Vector2(48.5f, 22f), new Color(1f, 0.7f, 0.3f), "ĐẤT NỨT", 8f),
                    new LevelMapMarker("Key marker", new Vector2(6.9f, 35.6f), new Color(1f, 0.7f, 0.3f), "CHÌA", 8f),
                    new LevelMapMarker("Pier gate marker", new Vector2(36.5f, 34f), new Color(1f, 0.48f, 0.27f), "CỔNG", 8f),
                    new LevelMapMarker("Boat marker", new Vector2(59f, 36.5f), new Color(1f, 0.48f, 0.27f), "RA", 10f)
                });
        }
    }
}
