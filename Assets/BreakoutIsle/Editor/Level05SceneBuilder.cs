using System.Collections.Generic;
using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 5 — Swamp. Lower the water at the dam valve to drain the swamp bed, take the chest key from the stilted
    /// watchtower across the stream, open the sunken chest for the skiff key and row away from the east lake. Police
    /// dogs track scent (wade through the stream to lose them, or throw meat), mud slows you down, mangrove thickets
    /// split the swamp into a west fen, the dam embankment, the oval bed, the stream and the tower bank.
    /// </summary>
    public static class Level05SceneBuilder
    {
        private static readonly string[] Mangroves = { "swamp_tree", "swamp_tree", "swamp_tree", "dead_tree" };

        private static bool InBed(int x, int y) => Mathf.Pow((x - 24f) / 10.5f, 2f) + Mathf.Pow((y - 18f) / 8.5f, 2f) < 1f;

        [MenuItem("Breakout Isle/Scenes/Build Level 05 Swamp")]
        public static void Build()
        {
            var kit = new LevelKit("forest-05", "Level05_Swamp");
            kit.BeginScene(0.34f, new Color(0.56f, 0.70f, 0.78f), new Color(0.03f, 0.05f, 0.05f));

            var grass = LevelKit.Tile("Forest", "grass_worn");
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var leaf = LevelKit.Tile("Forest", "leaf_earth");
            var mud = LevelKit.Tile("Forest", "mud");
            var path = LevelKit.Tile("Forest", "earth_path");
            var shallow = LevelKit.Tile("Forest", "water_shallow");
            var deep = LevelKit.Tile("Forest", "water_deep", true);
            var moss = LevelKit.Tile("Forest", "moss_paving");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);

            kit.Room(2, 2, 54, 37, (x, y) =>
            {
                if (x >= 39 && x <= 41) return shallow;                     // stream that washes scent away
                if (y >= 33 && x <= 21) return moss;                         // dam embankment
                if (InBed(x, y)) return LevelKit.Patch(x, y, 57, 3f) > 0.68f ? leaf : mud;
                if (y == 30 && x >= 12 && x <= 38 || x == 46 && y >= 12 && y <= 30) return path;
                var n = LevelKit.Patch(x, y, 5, 4.5f);
                var m = LevelKit.Patch(x, y, 55, 3f);
                if (m > 0.74f) return mud;
                if (n < 0.3f) return grassDark;
                if (n > 0.72f) return leaf;
                return LevelKit.Hash01(x, y, 51) < 0.05f ? mud : grass;
            });
            kit.WaterRect(45, 2, 54, 10, deep);                               // east lake with the skiff mooring
            kit.Thicket(3, 12, 7, 19, grassDark, 501, Mangroves);             // west fen
            kit.Thicket(10, 22, 12, 31, grassDark, 502, Mangroves);           // screens the valve approach from the dam guard
            kit.Thicket(35, 22, 37, 28, grassDark, 503, Mangroves);           // north-east of the bed
            kit.Thicket(26, 2, 34, 5, grassDark, 504, Mangroves);             // south mangroves
            kit.Thicket(24, 33, 34, 37, grassDark, 505, Mangroves);           // north mangroves behind the dam
            kit.Thicket(50, 13, 54, 16, grassDark, 506, Mangroves);           // lake-side copse
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 57, 40));
            kit.HideWalls(boundary, grassDark);

            // Deep water over the bed until the dam is lowered.
            var highWater = kit.ExtraTilemap("Swamp High Water", "World", -94, true);
            for (var y = 8; y <= 28; y++)
            for (var x = 12; x <= 36; x++)
                if (InBed(x, y)) highWater.SetTile(new Vector3Int(x, y, 0), deep);
            highWater.RefreshAllTiles();

            kit.Begin("Level05_Objectives", "CampaignLevel05", new[]
            {
                "Gạt cần cửa đập để hạ mực nước",
                "Tìm chìa khóa hòm ở chòi canh",
                "Mở hòm dưới lòng đầm lấy chìa khóa xuồng",
                "Lên xuồng thoát khỏi đầm lầy"
            }, new Vector2(4f, 4f), "forest-05-start");
            kit.Ambience("ambience.forest");

            // Dam and valve (north-west). Lowering the gate drains the swamp bed.
            kit.Prop("Dam Wall", "Forest", "dam_wall", new Vector2(11f, 35.2f), true, new Vector2(3f, 1f), new Vector2(0f, 0.6f));
            var waterLevel = new GameObject("Swamp Water Level").AddComponent<WaterLevelController>();
            var sunkenChest = kit.Chest("Sunken Chest", new Vector2(24.5f, 18f), "sunken-chest", "skiff_key_found", "Mở hòm lấy chìa khóa xuồng");
            LevelKit.ReskinChest(sunkenChest, "Forest", "forest_chest_");
            var bedMud = kit.Surface("Drained bed mud", new Vector2(24.5f, 18.5f), new Vector2(21f, 17f), false, 0.6f).gameObject;
            var floating = new List<GameObject> { highWater.gameObject };
            foreach (var lily in new[] { new Vector2(17f, 14f), new Vector2(29.5f, 13f), new Vector2(19f, 22.5f), new Vector2(29f, 22f), new Vector2(23f, 12f), new Vector2(26.5f, 25f) })
                floating.Add(kit.Prop("Swamp Lily Pads", "Forest", "lily_pads", lily, false));
            LevelKit.SetArray(waterLevel, "highWater", floating.ToArray());
            LevelKit.SetArray(waterLevel, "lowWater", new[] { sunkenChest.gameObject, bedMud });
            kit.PowerSwitch("Dam Valve", "Forest", "dam_valve_00", "dam_valve_03", new Vector2(16.5f, 34.2f), "dam-valve", "dam_gate_lowered",
                "Gạt cần cửa đập", waterLevel);
            kit.PointLight("Dam lamp", new Vector2(13f, 33f), 4f, 0.7f, new Color(1f, 0.82f, 0.5f));

            // Stilted watchtower with the chest key on the east bank, guarded by a dog and a guard.
            kit.Prop("Swamp Watchtower", "Forest", "swamp_watchtower", new Vector2(48f, 30.5f), true, new Vector2(1.8f, 0.6f), new Vector2(0f, 0.3f));
            kit.PointLight("Watchtower lamp", new Vector2(48f, 32.5f), 5f, 0.8f, new Color(1f, 0.85f, 0.6f));
            var key = kit.QuestPickup("Watchtower Chest Key", "brass_key", new Vector2(49.8f, 29.6f), "watchtower-key", "swamp_chest_key",
                "watchtower_chest_key_found", "Lấy chìa khóa hòm");
            kit.Reveal("dam_gate_lowered", new[] { key.gameObject }, null, "watchtower_chest_key_found");
            kit.Prop("Tower Supply Crates", "Forest", "supply_crates", new Vector2(45.4f, 33.6f), false);
            kit.Prop("Tower Barrels", "Forest", "water_barrels", new Vector2(52.6f, 33.8f), false);

            // Skiff at the east lake.
            var skiff = kit.LowProp("Skiff", "Forest", "skiff", new Vector2(48.5f, 11.4f), new Vector2(2.6f, 0.6f), new Vector2(0f, -0.1f));
            kit.QuestAction(skiff, "swamp-skiff", "skiff_exit_opened", "Mở khóa xuồng và chèo đi", "interact", 1.4f);
            kit.AutoAdvance("skiff_exit_opened", 1.4f, "Đã lên xuồng! Chèo về phía trạm kiểm lâm…");
            kit.Prop("Mooring Post", "Forest", "lantern_post", new Vector2(50.6f, 11.2f), false);
            kit.PointLight("Mooring lamp", new Vector2(51.2f, 12.6f), 3.2f, 0.7f, new Color(1f, 0.82f, 0.5f));

            // Mud patches, the scent-washing stream, reeds, logs and bushes.
            kit.Surface("Stream", new Vector2(40.5f, 19.5f), new Vector2(3f, 36f), true, 0.75f);
            kit.Surface("Mud west", new Vector2(8.5f, 8.5f), new Vector2(6f, 6f), false, 0.6f);
            kit.Surface("Mud south", new Vector2(19f, 4f), new Vector2(8f, 3f), false, 0.6f);
            kit.Surface("Mud east", new Vector2(46.5f, 23.5f), new Vector2(5f, 4f), false, 0.6f);
            var reeds = new[] { new Vector2(13f, 9f), new Vector2(35.5f, 11f), new Vector2(13f, 24.5f), new Vector2(33f, 26.5f), new Vector2(38.5f, 4f), new Vector2(38.5f, 34f),
                new Vector2(42.5f, 9.5f), new Vector2(21f, 8f), new Vector2(43f, 30f) };
            foreach (var r in reeds) kit.Dressing("Reeds", "Forest", "reeds", r);
            Bush(kit, "swamp-bush-w", new Vector2(9.6f, 18f));
            Bush(kit, "swamp-bush-s", new Vector2(15f, 6f));
            Bush(kit, "swamp-bush-e", new Vector2(43.4f, 17.2f));
            Bush(kit, "swamp-bush-n", new Vector2(31.5f, 31.6f));
            Bush(kit, "swamp-bush-tower", new Vector2(44.2f, 27.4f));
            Bush(kit, "swamp-bush-dam", new Vector2(20.5f, 33.6f));
            foreach (var t in new[] { new Vector2(9f, 4.5f), new Vector2(36.5f, 16f), new Vector2(44f, 36f), new Vector2(53f, 22f), new Vector2(18.5f, 28.5f), new Vector2(7.5f, 22f) })
                kit.Prop("Swamp Tree", "Forest", "swamp_tree", t, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            foreach (var t in new[] { new Vector2(2.8f, 31.5f), new Vector2(53.4f, 36f), new Vector2(37.5f, 7.5f), new Vector2(22f, 31.2f) })
                kit.Prop("Swamp Dead Tree", "Forest", "dead_tree", t, false);
            kit.Prop("Rotting Log W", "Forest", "swamp_log", new Vector2(5.5f, 22.4f), false);
            kit.Prop("Rotting Log S", "Forest", "swamp_log", new Vector2(43.6f, 3f), false);
            kit.Prop("Rotting Log N", "Forest", "swamp_log", new Vector2(36.2f, 35.4f), false);
            foreach (var lily in new[] { new Vector2(47f, 4f), new Vector2(51f, 7.4f), new Vector2(53f, 3.6f) })
                kit.Prop("Lake Lily Pads", "Forest", "lily_pads", lily, false);
            var dressing = new[] { "fern", "mushrooms", "pebbles", "fallen_branch", "moss_rock" };
            var rnd = new System.Random(5);
            for (var i = 0; i < 160; i++)
            {
                var p = new Vector2(3 + (float)rnd.NextDouble() * 51, 3 + (float)rnd.NextDouble() * 34);
                var c = new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), 0);
                if (!kit.Walkable.Contains(c) || InBed(c.x, c.y) || c.x >= 38 && c.x <= 42) continue;
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }
            kit.DarkZone(new Vector2(9.5f, 11f), new Vector2(5f, 8f), "Swamp fog west");
            kit.DarkZone(new Vector2(42.6f, 15.5f), new Vector2(3f, 7f), "Swamp fog east");
            kit.DarkZone(new Vector2(19.5f, 35f), new Vector2(4f, 4f), "Dam shadow");
            kit.DarkZone(new Vector2(44f, 28f), new Vector2(3f, 5f), "Tower shadow");

            kit.Guard("Dam Guard", new Vector2(4f, 30f), new[] { new Vector2(3.5f, 30f), new Vector2(9f, 30f) }, flashlight: true);
            kit.Guard("Rim Patrol", new Vector2(14f, 7.6f), new[] { new Vector2(12f, 7.6f), new Vector2(36f, 7.6f) }, flashlight: true);
            kit.Guard("Tower Guard", new Vector2(51.6f, 30f), new[] { new Vector2(51.6f, 26.5f), new Vector2(51.6f, 35.5f) }, flashlight: true);
            kit.Guard("Shore Guard", new Vector2(43.5f, 5f), new[] { new Vector2(43.5f, 3.2f), new Vector2(43.5f, 10.4f) }, flashlight: true, visionRange: 5.5f);
            kit.Dog("Swamp Dog", new Vector2(28f, 30f), new[] { new Vector2(19.5f, 30f), new Vector2(36f, 30f) });
            kit.Dog("Tower Dog", new Vector2(48f, 20f), new[] { new Vector2(44.5f, 20f), new Vector2(53.5f, 20f) });
            kit.SupportPickup("Swamp Meat", "meat", new Vector2(6f, 6f), "swamp-meat-1");
            kit.SupportPickup("Swamp Meat 2", "meat", new Vector2(37.5f, 31.6f), "swamp-meat-2");
            kit.SupportPickup("Swamp Stone", "stone", new Vector2(15.5f, 31.4f), "swamp-stone");
            kit.SupportPickup("Swamp Meat 3", "meat", new Vector2(43f, 13.2f), "swamp-meat-3");

            kit.Checkpoint("after-water", new Vector2(19.6f, 35.4f), "dam_gate_lowered");
            kit.Checkpoint("after-chest", new Vector2(42.6f, 15f), "skiff_key_found");

            var layout = LevelKit.Layout("ĐẦM LẦY · MÀN 05/10", new Rect(1f, 1f, 55f, 37f), new[]
            {
                new LevelMapRegion("Swamp", new Rect(14, 10, 21, 17), new Color(0.28f, 0.44f, 0.46f), "ĐẦM"),
                new LevelMapRegion("Dam", new Rect(2, 33, 20, 5), new Color(0.52f, 0.56f, 0.48f), "ĐẬP"),
                new LevelMapRegion("Stream", new Rect(39, 2, 3, 36), new Color(0.3f, 0.5f, 0.62f), "LẠCH"),
                new LevelMapRegion("Watchtower", new Rect(43, 25, 11, 12), new Color(0.66f, 0.56f, 0.36f), "CHÒI"),
                new LevelMapRegion("Lake", new Rect(45, 2, 10, 9), new Color(0.24f, 0.42f, 0.58f), "HỒ")
            }, new[]
            {
                new LevelMapMarker("Skiff marker", new Vector2(48.5f, 11.4f), new Color(1f, 0.48f, 0.27f), "XUỒNG", 10f)
            });
            kit.Finish(layout, "dam valve drains the oval swamp bed, watchtower key across the stream, sunken chest, skiff exit, two dogs, four patrols, mangrove thickets, mud and scent-washing stream.");
        }

        private static void Bush(LevelKit kit, string id, Vector2 at)
        {
            var bush = kit.Prop("Thick Bush " + id, "Forest", "hiding_bush", at, true, new Vector2(1f, 0.6f), new Vector2(0f, 0.3f));
            kit.Hiding(bush, id, at + new Vector2(0f, -0.9f), "Chui vào bụi cây");
        }
    }
}
