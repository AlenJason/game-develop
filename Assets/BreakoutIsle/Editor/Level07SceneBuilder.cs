using System;
using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 7 — Shanty town (first level of Map 3). Eight rooms joined by corridors (see <see cref="Level07Layout"/>):
    /// take civilian clothes from the laundry line, distract the pawnshop owner, take the safe key, open the safe in
    /// the back store for the cipher note, then climb down the manhole to the sewer. Spec:
    /// Docs/_specs/level07-shanty-town.md.
    /// </summary>
    public static class Level07SceneBuilder
    {
        private const string Theme = "City";

        [MenuItem("Breakout Isle/Scenes/Build Level 07 Shanty Town")]
        public static void Build()
        {
            var kit = new LevelKit("city-07", "Level07_ShantyTown");
            kit.BeginScene(0.36f, new Color(0.58f, 0.66f, 0.84f), new Color(0.03f, 0.04f, 0.05f));
            PaintTiles(kit);

            kit.Begin("Level07_Objectives", "CampaignLevel07", new[]
            {
                "Lấy bộ quần áo thường trên dây phơi",
                "Đánh lạc hướng chủ tiệm cầm đồ",
                "Lấy chìa khóa két sau quầy",
                "Mở két lấy tờ ghi chú mật mã",
                "Mang tờ mật mã xuống nắp cống"
            }, new Vector2(4.5f, 4.5f), "city-07-start");
            kit.Ambience("ambience.city");
            PlaceRoomContent(kit);
            PlaceGuards(kit);
            PlaceCivilians(kit);

            kit.Finish(MapLayout(), "8 rooms + 9 corridors: clothes, pawnshop distraction, safe key, cipher safe, manhole exit.");
        }

        // ------------------------------------------------------------------ tiles
        private static void PaintTiles(LevelKit kit)
        {
            var floors = new Dictionary<string, Func<int, int, Tile>>
            {
                ["R0"] = Mix("asphalt", "asphalt_cracked", "asphalt_puddle"),
                ["R1"] = Mix("dirt_alley", "dirt_alley", "cobblestone_puddle"),
                ["R2"] = Mix("dirt_alley", "dirt_alley", "asphalt_drain"),
                ["R3"] = Mix("cobblestone", "cobblestone", "cobblestone_puddle"),
                ["R4"] = Mix("wood_planks", "wood_planks", "wood_planks"),
                ["R5"] = Mix("wood_planks", "wood_planks", "concrete"),
                ["R6"] = Mix("concrete_cracked", "concrete", "concrete_oil_stain"),
                ["R7"] = Mix("asphalt", "asphalt_cracked", "asphalt_drain"),
            };
            var corridorFloor = new Dictionary<string, string>
            {
                ["C1"] = "dirt_alley", ["C2"] = "asphalt", ["C3"] = "dirt_alley", ["C4"] = "dirt_alley", ["C5"] = "cobblestone",
                ["C6"] = "dirt_alley", ["C7"] = "dirt_alley", ["C8"] = "wood_planks", ["C9"] = "asphalt",
            };

            foreach (var room in Level07Layout.Rooms)
            {
                var a = room.Area;
                kit.Room(a.Left, a.Bottom, a.Right, a.Top, floors[room.Id]);
            }
            foreach (var corridor in Level07Layout.Corridors)
            {
                var tile = LevelKit.Tile(Theme, corridorFloor[corridor.Id]);
                foreach (var p in corridor.Parts) kit.Room(p.Left, p.Bottom, p.Right, p.Top, (x, y) => tile);
            }

            var brick = LevelKit.Tile(Theme, "brick_wall", true);
            var corrugated = LevelKit.Tile(Theme, "corrugated_wall", true);
            var b = Level07Layout.Bounds;
            kit.SurroundWithWalls(brick, new Rect(b.Left, b.Bottom, b.Right - b.Left, b.Top - b.Bottom));
            // SurroundWithWalls only fills cardinal neighbours; close the diagonal corner notches too.
            foreach (var cell in kit.Walkable)
            foreach (var d in new[] { new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0) })
                if (!kit.Walkable.Contains(cell + d) && !kit.Walls.HasTile(cell + d)) kit.Walls.SetTile(cell + d, brick);

            // Tin-shack rooms (truck yard, abandoned house) get corrugated walls instead of brick.
            var tinRooms = new[] { Level07Layout.RoomById("R0").Area, Level07Layout.RoomById("R6").Area };
            foreach (var pos in kit.Walls.cellBounds.allPositionsWithin)
            {
                if (!kit.Walls.HasTile(pos)) continue;
                foreach (var area in tinRooms)
                    if (pos.x >= area.Left - 1 && pos.x <= area.Right + 1 && pos.y >= area.Bottom - 1 && pos.y <= area.Top + 1)
                        kit.Walls.SetTile(pos, corrugated);
            }
            kit.Walls.RefreshAllTiles();
            kit.Floor.RefreshAllTiles();
        }

        /// <summary>Mostly the base tile, with sparse deterministic variants so floors do not look tiled.</summary>
        private static Func<int, int, Tile> Mix(string baseTile, string variantA, string variantB)
        {
            var t0 = LevelKit.Tile(Theme, baseTile);
            var t1 = LevelKit.Tile(Theme, variantA);
            var t2 = LevelKit.Tile(Theme, variantB);
            return (x, y) =>
            {
                var h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
                h = unchecked((h ^ (h >> 13)) * 1274126177u) >> 27; // 0..31, no row/column banding
                return h < 2 ? t2 : h < 6 ? t1 : t0;
            };
        }

        // ------------------------------------------------------------------ room content (spec "Nội dung từng room")
        private static readonly Color LampColor = new Color(1f, 0.82f, 0.52f);

        private static void PlaceRoomContent(LevelKit kit)
        {
            // R0 Truck yard — start, one dumpster to hide in.
            Solid(kit, "Yard Crates", "crate_stack", new Vector2(3.2f, 8.2f));
            Solid(kit, "Yard Drum", "oil_drum_00", new Vector2(10.4f, 2.9f), new Vector2(0.6f, 0.5f));
            Lamp(kit, "Yard Lamp", new Vector2(7.6f, 8.6f));
            Dumpster(kit, "city-07-dumpster-yard", new Vector2(9.6f, 7.6f), new Vector2(9.6f, 6.4f));

            // R1 Laundry yard — civilian clothes on the line (objective 1, switches the outfit).
            var lineFull = kit.Prop("Clothesline (full)", Theme, "clothesline_00", new Vector2(6.8f, 22.4f), false);
            var lineEmpty = kit.Prop("Clothesline (taken)", Theme, "clothesline_01", new Vector2(6.8f, 22.4f), false);
            lineEmpty.SetActive(false);
            kit.QuestPickup("Civilian Clothes", "civilian_clothes", new Vector2(6.8f, 21.6f), "city-07-clothes", "civilian_clothes",
                "civilian_clothes_found", "Lấy quần áo thường và mặc vào", "civilian");
            kit.Reveal("civilian_clothes_found", new[] { lineEmpty }, new[] { lineFull });
            kit.SupportPickup("Laundry Can", "tin_can", new Vector2(3.5f, 17.5f), "city-07-can-laundry");
            kit.DarkZone(new Vector2(4f, 24.5f), new Vector2(4f, 3f), "Laundry yard shadow");

            // R2 Trash alley — two dumpsters, throwables, shadow along the south wall.
            Dumpster(kit, "city-07-dumpster-alley-a", new Vector2(20.2f, 6.6f), new Vector2(20.2f, 5.4f));
            Dumpster(kit, "city-07-dumpster-alley-b", new Vector2(25.6f, 6.6f), new Vector2(25.6f, 5.4f));
            Solid(kit, "Alley Drum", "oil_drum_01", new Vector2(18.8f, 2.9f), new Vector2(0.6f, 0.5f));
            kit.SupportPickup("Alley Can", "tin_can", new Vector2(23f, 3.6f), "city-07-can-alley");
            kit.SupportPickup("Alley Stone", "stone", new Vector2(26.6f, 3.4f), "city-07-stone-alley");
            kit.DarkZone(new Vector2(23f, 3f), new Vector2(10f, 2f), "Trash alley shadow");

            // R3 Square — market stalls, lit lamps, bollards; the main crossroads.
            Solid(kit, "Market Stall A", "market_stall_00", new Vector2(22f, 19.4f), new Vector2(2.6f, 0.9f), new Vector2(0f, 0.45f));
            Solid(kit, "Market Stall B", "market_stall_01", new Vector2(27.6f, 19.4f), new Vector2(2.6f, 0.9f), new Vector2(0f, 0.45f));
            Lamp(kit, "Square Lamp NW", new Vector2(19f, 23.2f));
            Lamp(kit, "Square Lamp SE", new Vector2(30.6f, 14.6f));
            Solid(kit, "Bollard A", "bollard", new Vector2(25.2f, 15f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            Solid(kit, "Bollard B", "bollard", new Vector2(27.2f, 15f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            kit.SupportPickup("Square Bottle", "glass_bottle", new Vector2(29.6f, 22.8f), "city-07-bottle-square");

            // R4 Pawnshop — counter, the owner (a thrown item on the shop floor pulls them away), safe key.
            Solid(kit, "Pawn Counter", "pawn_counter", new Vector2(42f, 20.2f), new Vector2(2.6f, 0.7f), new Vector2(0f, 0.35f));
            Solid(kit, "Shop Crates", "crate_stack", new Vector2(44.6f, 17.2f));
            PlaceOwner(kit);
            var key = kit.QuestPickup("Safe Key", "brass_key", new Vector2(42.2f, 21.7f), "city-07-safe-key", "pawnshop_safe_key",
                "pawnshop_safe_key_found", "Lấy chìa khóa két");
            key.gameObject.SetActive(false);
            kit.Reveal("pawnshop_owner_distracted", new[] { key.gameObject }, null, "pawnshop_safe_key_found");
            kit.PointLight("Shop Lamp", new Vector2(42f, 21.5f), 4.5f, 0.85f, LampColor);

            // R5 Back store — the safe with the cipher note (objective 4) and the level's checkpoint.
            var safe = kit.Chest("Pawnshop Safe", new Vector2(42f, 32.6f), "city-07-safe", "cipher_note_found", "Mở két lấy tờ mật mã");
            var safeClosed = LevelKit.SpriteAt(LevelKit.PropPath(Theme, "pawn_safe_00"));
            safe.GetComponent<SpriteRenderer>().sprite = safeClosed;
            LevelKit.SetArray(safe, "openFrames", new[] { safeClosed, LevelKit.SpriteAt(LevelKit.PropPath(Theme, "pawn_safe_01")) });
            Solid(kit, "Store Crates A", "crate_stack", new Vector2(39f, 32.6f));
            Solid(kit, "Store Crates B", "crate_stack", new Vector2(44.8f, 28.9f));
            kit.PointLight("Store Bulb", new Vector2(42f, 31f), 3.5f, 0.7f, LampColor);
            kit.Checkpoint("after-cipher", new Vector2(41.5f, 29.4f), "cipher_note_found");

            // R6 Abandoned house — empty, dark, an energy drink for taking the long way round.
            Solid(kit, "House Crates", "crate_stack", new Vector2(37.2f, 8.2f));
            Solid(kit, "House Drum", "oil_drum_00", new Vector2(44.4f, 2.9f), new Vector2(0.6f, 0.5f));
            kit.SupportPickup("House Energy", "energy_drink", new Vector2(40.5f, 4.5f), "city-07-energy-house");
            kit.DarkZone(new Vector2(41f, 6f), new Vector2(10f, 8f), "Abandoned house darkness");

            // R7 Sewer access — the manhole exit (objective 5) and a dumpster beside it.
            var manholeClosed = kit.Dressing("Manhole (closed)", Theme, "manhole_00", new Vector2(24.5f, 31.6f), -8);
            var manholeOpen = kit.Dressing("Manhole (open)", Theme, "manhole_03", new Vector2(24.5f, 31.6f), -8);
            manholeOpen.SetActive(false);
            kit.QuestAction(manholeClosed, "city-07-manhole", "city_transition_opened", "Mở nắp cống và chui xuống", "interact", 1.1f);
            kit.Reveal("city_transition_opened", new[] { manholeOpen }, new[] { manholeClosed });
            kit.AutoAdvance("city_transition_opened", 1.4f, "Rook chui xuống cống ngầm…");
            Lamp(kit, "Sewer Lamp", new Vector2(20.8f, 33.2f));
            Dumpster(kit, "city-07-dumpster-sewer", new Vector2(27.2f, 32.2f), new Vector2(27.2f, 31f));
        }

        /// <summary>Four police patrols; every waypoint sits on a walkable room cell.</summary>
        private static void PlaceCivilians(LevelKit kit)
        {
            // Placeholder bystanders (Guard sprite, warm tint) until Phase 4 art. They stand still inside rooms only.
            // R1: washer by the west wall, glancing west/north — away from the C1 → clothes line path.
            kit.Civilian("Laundry Washer", new Vector2(3.2f, 19.5f), new[] { Vector2.left, Vector2.up }, new Color(1f, 0.78f, 0.55f));
            // R3: two vendors in front of their stalls, watching the square.
            kit.Civilian("Stall Vendor West", new Vector2(22f, 18.1f), new[] { Vector2.down, Vector2.left }, new Color(0.95f, 0.7f, 0.5f));
            kit.Civilian("Stall Vendor East", new Vector2(27.6f, 18.1f), new[] { Vector2.down, Vector2.right }, new Color(0.85f, 0.75f, 0.45f));
        }

        private static void PlaceGuards(LevelKit kit)
        {
            // R1: paces along the north wall, looking east/west — sneak to the clothes line below its gaze.
            kit.Guard("Laundry Patrol", new Vector2(10.4f, 24.6f), new[] { new Vector2(10.4f, 24.6f), new Vector2(3.4f, 24.6f) });
            // R2: paces the north band behind the dumpsters; corridor walls hide C2/C6 from it, but it watches C4.
            kit.Guard("Alley Patrol", new Vector2(26.8f, 8.1f), new[] { new Vector2(26.8f, 8.1f), new Vector2(19.2f, 8.1f) });
            // R3: loops around the market stalls, past every square exit.
            kit.Guard("Square Patrol", new Vector2(19.8f, 16.5f), new[]
            {
                new Vector2(19.8f, 16.5f), new Vector2(30.2f, 16.5f), new Vector2(30.2f, 22.6f), new Vector2(20.2f, 22.6f)
            });
            // R7: slow beat in front of the manhole.
            kit.Guard("Sewer Watch", new Vector2(21.4f, 30.2f), new[] { new Vector2(21.4f, 30.2f), new Vector2(26.2f, 30.2f) },
                patrolSpeed: 1.8f);
        }

        private static void PlaceOwner(LevelKit kit)
        {
            var post = new Vector2(41.2f, 21.5f);
            var witness = kit.Civilian("Pawnshop Owner", post, new[] { Vector2.down }, new Color(0.75f, 0.9f, 0.65f));
            witness.gameObject.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var owner = witness.gameObject.AddComponent<Gameplay.PawnshopOwner>();
            var so = new UnityEditor.SerializedObject(owner);
            so.FindProperty("post").vector2Value = post;
            var aisle = so.FindProperty("aisle");
            aisle.arraySize = 2;
            aisle.GetArrayElementAtIndex(0).vector2Value = new Vector2(44.4f, 21.5f);
            aisle.GetArrayElementAtIndex(1).vector2Value = new Vector2(44.4f, 19.2f);
            so.FindProperty("hearingArea").rectValue = Rect.MinMaxRect(38.3f, 16.3f, 45.7f, 19.8f);
            so.FindProperty("animator").objectReferenceValue = witness.GetComponent<Animator>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Solid(LevelKit kit, string name, string sprite, Vector2 at, Vector2? size = null, Vector2? offset = null) =>
            kit.Prop(name, Theme, sprite, at, true, size, offset);

        private static void Lamp(LevelKit kit, string name, Vector2 at)
        {
            Solid(kit, name, "street_lamp", at, new Vector2(0.4f, 0.3f), new Vector2(0f, 0.15f));
            kit.PointLight(name + " light", at + new Vector2(0f, 1.6f), 4f, 0.85f, LampColor);
        }

        private static void Dumpster(LevelKit kit, string id, Vector2 at, Vector2 exit)
        {
            var dumpster = Solid(kit, "Dumpster " + id, "dumpster", at, new Vector2(2.2f, 0.8f), new Vector2(0f, 0.4f));
            kit.Hiding(dumpster, id, exit, "Trốn vào thùng rác");
        }

        // ------------------------------------------------------------------ map
        private static LevelMapLayout MapLayout()
        {
            var tints = new Dictionary<string, Color>
            {
                ["R0"] = new Color(0.45f, 0.47f, 0.5f), ["R1"] = new Color(0.55f, 0.5f, 0.4f), ["R2"] = new Color(0.42f, 0.4f, 0.36f),
                ["R3"] = new Color(0.58f, 0.56f, 0.5f), ["R4"] = new Color(0.78f, 0.6f, 0.38f), ["R5"] = new Color(0.66f, 0.52f, 0.36f),
                ["R6"] = new Color(0.4f, 0.42f, 0.44f), ["R7"] = new Color(0.36f, 0.5f, 0.56f),
            };
            var regions = new List<LevelMapRegion>();
            foreach (var room in Level07Layout.Rooms)
                regions.Add(new LevelMapRegion(room.Name, room.Area.WorldRect, tints[room.Id], room.MapLabel));
            var b = Level07Layout.Bounds;
            return LevelKit.Layout("KHU Ổ CHUỘT · MÀN 07/10", new Rect(b.Left + 1, b.Bottom + 1, b.Right - 1, b.Top - 1), regions.ToArray(),
                new[]
                {
                    new LevelMapMarker("Clothes marker", Level07Layout.RoomById("R1").Area.Center, new Color(1f, 0.85f, 0.3f), "ĐỒ", 8f),
                    new LevelMapMarker("Safe marker", Level07Layout.RoomById("R5").Area.Center, new Color(1f, 0.7f, 0.3f), "KÉT", 8f),
                    new LevelMapMarker("Manhole marker", Level07Layout.RoomById("R7").Area.Center, new Color(1f, 0.48f, 0.27f), "CỐNG", 10f)
                });
        }
    }
}
