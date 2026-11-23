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
    /// through the harbor gate, collect the courier package, swing the crane to clear yard B, take the boat key from the
    /// accomplice's container (alarm + 60 s countdown) and reach the boat on the pier.
    /// Spec: Docs/_specs/level10-harbor.md.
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
                "Mở tủ ký gửi của đồng bọn, lấy gói hàng",
                "Điều khiển cần cẩu nhấc container chặn lối bãi B",
                "Mở gói hàng trong container đồng bọn, lấy chìa ca nô",
                "Mở khoá ca nô trước khi hết giờ"
            }, new Vector2(4.5f, 5.5f), "city-10-start");
            kit.Ambience("ambience.city");
            PlaceRoomContent(kit);
            PlaceGuards(kit);
            PlaceFinale(kit);

            kit.Finish(MapLayout(), "9 rooms + 9 corridors: gate, courier locker, crane, boat key, boat.");
        }

        // ------------------------------------------------------------------ tiles
        /// <summary>Mix of City tiles (Level07SceneBuilder.Mix by name now reads the blend set).</summary>
        private static Func<int, int, Tile> Floor(string a, string b, string c) =>
            Mix(LevelKit.Tile(Theme, a), LevelKit.Tile(Theme, b), LevelKit.Tile(Theme, c));

        private static void PaintTiles(LevelKit kit)
        {
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = Floor("asphalt", "asphalt_cracked", "asphalt"),
                ["R1"] = Floor("concrete", "concrete", "concrete_cracked"),
                ["R2"] = Floor("concrete", "concrete_bay_line", "concrete_oil_stain"),
                ["R3"] = Floor("wood_planks", "wood_planks", "wood_planks"),
                ["R4"] = Floor("concrete", "concrete_cracked", "concrete"),
                ["R5"] = Floor("concrete", "concrete", "concrete_bay_line"),
                ["R6"] = Floor("concrete_cracked", "concrete_cracked", "concrete_oil_stain"),
                ["R7"] = Floor("concrete", "concrete", "concrete_cracked"),
                ["R8"] = Floor("wood_planks", "wood_planks", "concrete"),
            };
            foreach (var room in Level10Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, floors[room.Id]);
            }
            var concrete = LevelKit.Tile(Theme, "concrete");
            var asphalt = LevelKit.Tile(Theme, "asphalt");
            var planks = LevelKit.Tile(Theme, "wood_planks");
            foreach (var c in Level10Layout.Corridors)
            {
                var tile = c.Id == "C1" ? asphalt : c.Id == "C9" ? planks : concrete;
                foreach (var p in c.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => tile);
            }

            // Markings: road line on the harbor road, hazard strips before the gate and the crane, the quay edge.
            var road = LevelKit.Tile(Theme, "road_line_h");
            kit.PaintFloor(2, 5, 12, 5, (x, y) => road);
            var hazard = LevelKit.Tile(Theme, "concrete_hazard");
            kit.PaintFloor(21, 7, 24, 7, (x, y) => hazard);
            kit.PaintFloor(32, 2, 36, 3, (x, y) => hazard);
            var quay = LevelKit.Tile(Theme, "quay_edge_top");
            var w = Level10Layout.Water;
            kit.PaintFloor(w.Left, w.Bottom - 1, w.Right, w.Bottom - 1, (x, y) => quay);
            kit.WaterRect(w.Left, w.Bottom, w.Right, w.Top, LevelKit.Tile(Theme, "harbor_water"));

            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var corrugated = LevelKit.Tile(Theme, "corrugated_wall", true);
            var warehouse = LevelKit.Tile(Theme, "warehouse_wall", true);
            var b = Level10Layout.Bounds;
            kit.SurroundWithWalls(warehouse, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d) && !kit.Water.HasTile(cell + d)) kit.Walls.SetTile(cell + d, warehouse);

            var themed = new Dictionary<string, Tile> { ["R0"] = brick, ["R7"] = brick, ["R8"] = corrugated };
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                if (!kit.Walls.HasTile(pos)) continue;
                foreach (var pair in themed)
                {
                    var a = Level10Layout.RoomById(pair.Key).Area;
                    if (pos.x >= a.Left - 1 && pos.x <= a.Right + 1 && pos.y >= a.Bottom - 1 && pos.y <= a.Top + 1)
                        kit.Walls.SetTile(pos, pair.Value);
                }
            }
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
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
            kit.Gate("Harbor Gate", Theme, "harbor_gate_", new Vector2((g.Left + g.Right + 1) * 0.5f, g.Bottom), "city-10-harbor-gate",
                "harbor_access_opened", "Quẹt thẻ mở cổng cảng", false, new Vector2(g.Right - g.Left + 1, 0.9f), new Vector2(0f, 0.45f));
            Solid(kit, "Gate Post Desk", "police_desk", new Vector2(26.6f, 3.2f), new Vector2(2.6f, 0.8f), new Vector2(0f, 0.4f));
            Solid(kit, "Gate Post Alarm", "alarm_light_00", new Vector2(26.4f, 8.4f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            kit.PointLight("Gate post light", new Vector2(23f, 5.5f), 5f, 0.8f, LampColor);

            // R2 Container yard A — the hub: a container maze with shadow lanes between the rows.
            Container(kit, "Yard A Container NW", "container_00", new Vector2(18.5f, 22.6f));
            Container(kit, "Yard A Container NE", "container_01", new Vector2(27.5f, 22.6f));
            Container(kit, "Yard A Container SW", "container_02", new Vector2(18.5f, 16.4f));
            Container(kit, "Yard A Container SE", "container_00", new Vector2(27.5f, 16.4f));
            Container(kit, "Yard A Container Centre", "container_01", new Vector2(23f, 19.6f));
            Solid(kit, "Yard A Crates", "crate_stack", new Vector2(31f, 25.2f));
            kit.DarkZone(new Vector2(23f, 17.4f), new Vector2(7f, 2f), "Yard A south lane shadow");
            kit.DarkZone(new Vector2(23f, 23.4f), new Vector2(7f, 2f), "Yard A north lane shadow");
            kit.DarkZone(new Vector2(16.9f, 19.6f), new Vector2(1.8f, 3.2f), "Yard A west corner shadow");
            kit.SupportPickup("Yard A Stone", "stone", new Vector2(17f, 25.4f), "city-10-stone-yard");
            kit.SupportPickup("Yard A Bottle", "glass_bottle", new Vector2(31.6f, 14.8f), "city-10-bottle-yard");

            // R3 Courier office — the accomplice's locker (objective 2) under an always-on camera; a dumpster out back.
            var locker = kit.Chest("Courier Locker", new Vector2(4f, 22.6f), "city-10-courier-locker", "courier_package_found", "Mở tủ ký gửi");
            var a = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "courier_locker_00"));
            var b = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "courier_locker_01"));
            locker.GetComponent<SpriteRenderer>().sprite = a;
            LevelKit.SetArray(locker, "openFrames", new[] { a, a, b, b });
            Solid(kit, "Office Crates", "crate_stack", new Vector2(8.6f, 23.4f));
            Dumpster(kit, "city-10-dumpster-office", new Vector2(8.4f, 16.6f), new Vector2(8.4f, 17.8f));
            kit.SecurityCameraAt("Camera Courier Office", new Vector2(9.6f, 24.6f), 135f);
            kit.PointLight("Office lamp", new Vector2(5f, 21f), 4.5f, 0.8f, LampColor);

            // R4 Crane cabin — the console lifts the blocking container off the mouth of C4 (objective 3).
            var consoleIdle = kit.Prop("Crane Console", Theme, "crane_console_00", new Vector2(34f, 6.4f), true, new Vector2(1.2f, 0.6f), new Vector2(0f, 0.3f));
            var consoleRun = kit.Prop("Crane Console (running)", Theme, "crane_console_03", new Vector2(34f, 6.4f), true, new Vector2(1.2f, 0.6f), new Vector2(0f, 0.3f));
            consoleRun.SetActive(false);
            kit.QuestAction(consoleIdle, "city-10-crane-console", "container_route_opened", "Điều khiển cần cẩu", "interact", 1f);

            // R5 Container yard B — blocking container at the mouth of C4, the accomplice's container with the boat key.
            var k = Level10Layout.Blocker;
            var blocking = kit.Prop("Blocking Container", Theme, "container_01", new Vector2((k.Left + k.Right + 1) * 0.5f, k.Bottom + 1f), true,
                new Vector2(k.Right - k.Left + 1, k.Top - k.Bottom + 1), new Vector2(0f, (k.Top - k.Bottom + 1) * 0.5f - 1f));
            var lowered = Container(kit, "Lowered Container", "container_01", new Vector2(45f, 24.4f));
            lowered.SetActive(false);
            kit.Reveal("container_route_opened", new[] { consoleRun, lowered }, new[] { consoleIdle, blocking });
            var accomplice = Container(kit, "Accomplice Container", "container_02", new Vector2(49.5f, 22.6f));
            kit.QuestAction(accomplice, "city-10-accomplice-container", "boat_key_found", "Mở gói hàng, lấy chìa ca nô", "interact", 1.6f);
            kit.Checkpoint("after-boat-key", new Vector2(40.5f, 17f), "boat_key_found");
            kit.SupportPickup("Yard B Energy", "energy_drink", new Vector2(51f, 15f), "city-10-energy-yard");

            // R6 Warehouse — crates, drums, deep shadow and a dumpster.
            Solid(kit, "Warehouse Crates West", "crate_stack", new Vector2(17.4f, 32f));
            Solid(kit, "Warehouse Crates East", "crate_stack", new Vector2(28.6f, 36.4f));
            Solid(kit, "Warehouse Drum", "oil_drum_00", new Vector2(25.4f, 32f), new Vector2(0.6f, 0.5f));
            Dumpster(kit, "city-10-dumpster-warehouse", new Vector2(18.6f, 36.2f), new Vector2(18.6f, 35f));
            kit.DarkZone(new Vector2(23f, 34f), new Vector2(14f, 6f), "Warehouse darkness");
            kit.SupportPickup("Warehouse Can", "tin_can", new Vector2(21.4f, 32.4f), "city-10-can-warehouse");

            // R7 Pier — the boat on the water (objective 5) ends the game.
            var boat = kit.Prop("Escape Boat", Theme, "boat", new Vector2(50f, 36.6f), false);
            kit.QuestAction(boat, "city-10-boat", "boat_escape_started", "Mở khoá ca nô", "interact", 1.5f);
            kit.AutoAdvance("boat_escape_started", 1.4f, "Rook nổ máy ca nô, rời đảo…");
            Solid(kit, "Pier Alarm West", "alarm_light_00", new Vector2(38.6f, 34.6f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            Solid(kit, "Pier Alarm East", "alarm_light_00", new Vector2(46f, 34.6f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            Lamp(kit, "Pier Lamp", new Vector2(43f, 31.6f));

            // R8 Workers' shed — crates, a dumpster, the second energy drink for the long way round.
            Solid(kit, "Shed Crates", "crate_stack", new Vector2(3f, 36.4f));
            Dumpster(kit, "city-10-dumpster-shed", new Vector2(8.4f, 36.2f), new Vector2(8.4f, 35f));
            kit.SupportPickup("Shed Energy", "energy_drink", new Vector2(4.5f, 32.5f), "city-10-energy-shed");
        }

        /// <summary>Six police on duty plus the pier patrol that only turns out when the finale alarm goes off. Waypoints sit
        /// on room cells, on the 0.5 m pathfinding grid.</summary>
        private static void PlaceGuards(LevelKit kit)
        {
            // R1: the gate post guard turns at his desk in the east booth.
            kit.Guard("Gate Post Guard", new Vector2(27f, 5f), new[] { new Vector2(27f, 5f), new Vector2(27f, 5.5f) }, patrolSpeed: 0.5f);
            // R2: two flashlight patrols — the west column and the north band.
            kit.Guard("Yard West Patrol", new Vector2(16.5f, 15f), new[] { new Vector2(16.5f, 15f), new Vector2(16.5f, 25f) }, flashlight: true);
            kit.Guard("Yard North Patrol", new Vector2(20f, 25f), new[] { new Vector2(20f, 25f), new Vector2(31f, 25f) }, flashlight: true);
            // R4: walks the east side of the crane cabin.
            kit.Guard("Crane Patrol", new Vector2(37.5f, 3f), new[] { new Vector2(37.5f, 3f), new Vector2(37.5f, 8f) }, patrolSpeed: 1.6f);
            // R6: one patrols the dark west aisle, one is posted at the door to the pier.
            kit.Guard("Warehouse Patrol", new Vector2(19f, 33f), new[] { new Vector2(19f, 33f), new Vector2(19f, 36.5f) }, patrolSpeed: 1.2f);
            kit.Guard("Warehouse Door Guard", new Vector2(29.5f, 33.5f), new[] { new Vector2(29.5f, 33.5f), new Vector2(29.5f, 34f) }, patrolSpeed: 0.5f);
            // R7: the pier patrol appears with the alarm (objective 4).
            var pier = kit.Guard("Pier Patrol", new Vector2(38f, 32f), new[] { new Vector2(38f, 32f), new Vector2(51f, 32f) }, flashlight: true, patrolSpeed: 1.6f);
            pier.gameObject.SetActive(false);
            kit.Reveal("boat_key_found", new[] { pier.gameObject });
        }

        /// <summary>The 60 s finale: starts with the boat key, flashes the alarm lamps, ends at the boat or in capture.</summary>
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
            LevelKit.Set(finale, "lightOff", LevelKit.SpriteAt(LevelKit.PropPath(Theme, "alarm_light_00")));
            LevelKit.Set(finale, "lightOn", LevelKit.SpriteAt(LevelKit.PropPath(Theme, "alarm_light_01")));
        }

        private static GameObject Container(LevelKit kit, string name, string sprite, Vector2 at) =>
            Solid(kit, name, sprite, at, new Vector2(2.8f, 1.4f), new Vector2(0f, 0.3f));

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
            var b = Level10Layout.Bounds;
            return LevelKit.Layout("BẾN CẢNG · MÀN 10/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Gate marker", new Vector2(22.5f, 8.5f), new Color(1f, 0.48f, 0.27f), "CỔNG", 8f),
                    new LevelMapMarker("Locker marker", new Vector2(4.5f, 22.5f), new Color(1f, 0.7f, 0.3f), "TỦ", 8f),
                    new LevelMapMarker("Crane marker", new Vector2(34.5f, 6.5f), new Color(1f, 0.85f, 0.3f), "CẦN CẨU", 8f),
                    new LevelMapMarker("Boat marker", new Vector2(50.5f, 36.5f), new Color(0.4f, 0.9f, 1f), "CA NÔ", 10f)
                });
        }
    }
}
