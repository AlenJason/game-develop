using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 5 — Swamp. Lower the water at the dam valve to drain the swamp bed, take the chest key from the
    /// watchtower, open the sunken chest for the skiff key and row away. Police dogs track scent (wade through the
    /// stream to lose them, or throw meat), mud slows you down.
    /// </summary>
    public static class Level05SceneBuilder
    {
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

            kit.Room(2, 2, 44, 28, (x, y) =>
            {
                if (x >= 31 && x <= 33) return shallow;                    // stream that washes scent away
                if (y >= 24 && x <= 16) return moss;                         // dam embankment
                var n = LevelKit.Patch(x, y, 5, 4.5f);
                var m = LevelKit.Patch(x, y, 55, 3f);
                if (m > 0.74f) return mud;
                if (n < 0.3f) return grassDark;
                if (n > 0.72f) return leaf;
                return LevelKit.Hash01(x, y, 51) < 0.05f ? mud : grass;
            });
            // Swamp bed (mud) that is under deep water until the dam is lowered.
            kit.PaintFloor(14, 6, 28, 20, (x, y) => LevelKit.Patch(x, y, 57, 3f) > 0.68f ? leaf : mud);
            // East lake with the skiff mooring.
            kit.WaterRect(38, 2, 44, 9, deep);
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 46, 30));

            var highWater = kit.ExtraTilemap("Swamp High Water", "World", -94, true);
            for (var y = 6; y <= 20; y++)
            for (var x = 14; x <= 28; x++)
                highWater.SetTile(new Vector3Int(x, y, 0), deep);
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
            kit.Prop("Dam Wall", "Forest", "dam_wall", new Vector2(9f, 25.2f), true, new Vector2(3f, 1f), new Vector2(0f, 0.6f));
            var waterLevel = new GameObject("Swamp Water Level").AddComponent<WaterLevelController>();
            var sunkenChest = kit.Chest("Sunken Chest", new Vector2(21.5f, 13f), "sunken-chest", "skiff_key_found", "Mở hòm lấy chìa khóa xuồng");
            LevelKit.ReskinChest(sunkenChest, "Forest", "forest_chest_");
            var bedMud = kit.Surface("Drained bed mud", new Vector2(21.5f, 13.5f), new Vector2(15f, 15f), false, 0.6f).gameObject;
            // Lily pads float on the flooded bed and vanish with the water.
            var floating = new System.Collections.Generic.List<GameObject> { highWater.gameObject };
            foreach (var lily in new[] { new Vector2(16.5f, 8f), new Vector2(25.5f, 9.5f), new Vector2(18f, 17.5f), new Vector2(26f, 18.5f), new Vector2(21f, 15.5f) })
                floating.Add(kit.Prop("Swamp Lily Pads", "Forest", "lily_pads", lily, false));
            LevelKit.SetArray(waterLevel, "highWater", floating.ToArray());
            LevelKit.SetArray(waterLevel, "lowWater", new[] { sunkenChest.gameObject, bedMud });
            kit.PowerSwitch("Dam Valve", "Forest", "dam_valve_00", "dam_valve_03", new Vector2(12.5f, 24.2f), "dam-valve", "dam_gate_lowered",
                "Gạt cần cửa đập", waterLevel);
            kit.PointLight("Dam lamp", new Vector2(10f, 23f), 4f, 0.7f, new Color(1f, 0.82f, 0.5f));

            // Watchtower hut with the chest key (east), guarded by a dog and a guard.
            kit.Prop("Swamp Watchtower", "Forest", "swamp_watchtower", new Vector2(37f, 21.5f), true, new Vector2(1.8f, 0.6f), new Vector2(0f, 0.3f));
            kit.PointLight("Watchtower lamp", new Vector2(37f, 23.5f), 5f, 0.8f, new Color(1f, 0.85f, 0.6f));
            var key = kit.QuestPickup("Watchtower Chest Key", "brass_key", new Vector2(38.6f, 20.6f), "watchtower-key", "swamp_chest_key",
                "watchtower_chest_key_found", "Lấy chìa khóa hòm");
            kit.Reveal("dam_gate_lowered", new[] { key.gameObject }, null, "watchtower_chest_key_found");

            // Skiff at the east lake.
            var skiff = kit.LowProp("Skiff", "Forest", "skiff", new Vector2(40.5f, 10.4f), new Vector2(2.6f, 0.6f), new Vector2(0f, -0.1f));
            kit.QuestAction(skiff, "swamp-skiff", "skiff_exit_opened", "Mở khóa xuồng và chèo đi", "interact", 1.4f);
            kit.AutoAdvance("skiff_exit_opened", 1.4f, "Đã lên xuồng! Chèo về phía trạm kiểm lâm…");

            // Mud patches, the scent-washing stream, reeds and bushes.
            kit.Surface("Stream", new Vector2(32.5f, 15f), new Vector2(3f, 27f), true, 0.75f);
            kit.Surface("Mud west", new Vector2(8f, 12f), new Vector2(6f, 6f), false, 0.6f);
            kit.Surface("Mud south", new Vector2(24f, 3.5f), new Vector2(8f, 3f), false, 0.6f);
            var reeds = new[] { new Vector2(13f, 5f), new Vector2(29f, 6f), new Vector2(13.5f, 21f), new Vector2(29.5f, 21f), new Vector2(34.5f, 4f), new Vector2(34.5f, 26f) };
            foreach (var r in reeds) kit.Dressing("Reeds", "Forest", "reeds", r);
            Bush(kit, "swamp-bush-w", new Vector2(6f, 18f));
            Bush(kit, "swamp-bush-s", new Vector2(18f, 3.6f));
            Bush(kit, "swamp-bush-e", new Vector2(35.5f, 14f));
            Bush(kit, "swamp-bush-n", new Vector2(24f, 25f));
            var trees = new[] { new Vector2(5f, 10f), new Vector2(10f, 7f), new Vector2(11f, 16f), new Vector2(36f, 6f), new Vector2(42f, 18f), new Vector2(42f, 25f), new Vector2(30f, 25.5f), new Vector2(19f, 25.5f) };
            for (var i = 0; i < trees.Length; i++)
                kit.Prop("Swamp Tree", "Forest", i % 3 == 2 ? "dead_tree" : "swamp_tree", trees[i], true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            // Non-solid atmosphere: dead trees on the rim, rotting logs, lily pads on the lake.
            foreach (var t in new[] { new Vector2(2.8f, 26.2f), new Vector2(27.5f, 26.4f), new Vector2(44.4f, 26.2f), new Vector2(44.5f, 13.5f) })
                kit.Prop("Swamp Dead Tree", "Forest", "dead_tree", t, false);
            kit.Prop("Rotting Log W", "Forest", "swamp_log", new Vector2(6.5f, 8.6f), false);
            kit.Prop("Rotting Log S", "Forest", "swamp_log", new Vector2(37.5f, 2.6f), false);
            foreach (var lily in new[] { new Vector2(40.5f, 4.5f), new Vector2(43.2f, 7.4f), new Vector2(39f, 7.8f) })
                kit.Prop("Lake Lily Pads", "Forest", "lily_pads", lily, false);
            kit.DarkZone(new Vector2(8f, 14f), new Vector2(6f, 10f), "Swamp fog west");
            kit.DarkZone(new Vector2(36f, 13f), new Vector2(5f, 8f), "Swamp fog east");

            kit.Guard("Dam Guard", new Vector2(4f, 21.5f), new[] { new Vector2(3f, 21.5f), new Vector2(7f, 21.5f) }, flashlight: true);
            kit.Guard("Tower Guard", new Vector2(40.6f, 22f), new[] { new Vector2(40.6f, 19.6f), new Vector2(40.6f, 25.5f) }, flashlight: true);
            kit.Guard("Shore Guard", new Vector2(36f, 6f), new[] { new Vector2(35.6f, 3.2f), new Vector2(35.6f, 8.8f) }, flashlight: true, visionRange: 5.5f);
            kit.Dog("Swamp Dog", new Vector2(26f, 23.5f), new[] { new Vector2(17f, 23.5f), new Vector2(29f, 23.5f) });
            kit.Dog("Tower Dog", new Vector2(40f, 13f), new[] { new Vector2(37.5f, 13f), new Vector2(42.5f, 13f) });
            kit.SupportPickup("Swamp Meat", "meat", new Vector2(6f, 6f), "swamp-meat-1");
            kit.SupportPickup("Swamp Meat 2", "meat", new Vector2(29.5f, 22.5f), "swamp-meat-2");
            kit.SupportPickup("Swamp Stone", "stone", new Vector2(14f, 22.5f), "swamp-stone");

            kit.Checkpoint("after-water", new Vector2(15f, 22.5f), "dam_gate_lowered");
            kit.Checkpoint("after-chest", new Vector2(29.5f, 13f), "skiff_key_found");

            var layout = LevelKit.Layout("ĐẦM LẦY · MÀN 05/10", new Rect(1f, 1f, 45f, 29f), new[]
            {
                new LevelMapRegion("Swamp", new Rect(14, 6, 15, 15), new Color(0.28f, 0.44f, 0.46f), "ĐẦM"),
                new LevelMapRegion("Dam", new Rect(2, 23, 15, 6), new Color(0.52f, 0.56f, 0.48f), "ĐẬP"),
                new LevelMapRegion("Stream", new Rect(31, 2, 3, 27), new Color(0.3f, 0.5f, 0.62f), "LẠCH"),
                new LevelMapRegion("Watchtower", new Rect(35, 17, 8, 7), new Color(0.66f, 0.56f, 0.36f), "CHÒI"),
                new LevelMapRegion("Lake", new Rect(38, 2, 7, 8), new Color(0.24f, 0.42f, 0.58f), "HỒ")
            }, new[]
            {
                new LevelMapMarker("Skiff marker", new Vector2(40.5f, 10.4f), new Color(1f, 0.48f, 0.27f), "XUỒNG", 10f)
            });
            kit.Finish(layout, "dam valve drains the swamp, watchtower key, sunken chest, skiff exit, dogs, mud and scent-washing stream.");
        }

        private static void Bush(LevelKit kit, string id, Vector2 at)
        {
            var bush = kit.Prop("Thick Bush " + id, "Forest", "hiding_bush", at, true, new Vector2(1f, 0.6f), new Vector2(0f, 0.3f));
            kit.Hiding(bush, id, at + new Vector2(0f, -0.9f), "Chui vào bụi cây");
        }
    }
}
