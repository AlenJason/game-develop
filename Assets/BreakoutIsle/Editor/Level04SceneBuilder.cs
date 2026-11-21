using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 4 — Forest edge (night). Collect three torn map fragments, which reveals the burial site; take the
    /// shovel from the police tent, dig up the chest for the rope-bridge key and cross the river. Hidden bear traps
    /// in the grass, flashlight patrols and thick bushes to hide in.
    /// </summary>
    public static class Level04SceneBuilder
    {
        [MenuItem("Breakout Isle/Scenes/Build Level 04 Forest Edge")]
        public static void Build()
        {
            var kit = new LevelKit("forest-04", "Level04_ForestEdge");
            kit.BeginScene(0.36f, new Color(0.55f, 0.68f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var grass = LevelKit.Tile("Forest", "grass_worn");
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var leaf = LevelKit.Tile("Forest", "leaf_earth");
            var path = LevelKit.Tile("Forest", "earth_path");
            var moss = LevelKit.Tile("Forest", "moss_paving");
            var water = LevelKit.Tile("Forest", "water_deep", true);
            var shore = LevelKit.Tile("Forest", "shore_bottom");
            var bridgeL = LevelKit.Tile("Forest", "bridge_planks_l");
            var bridgeM = LevelKit.Tile("Forest", "bridge_planks_m");
            var bridgeR = LevelKit.Tile("Forest", "bridge_planks_r");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);

            kit.Room(2, 2, 46, 25, (x, y) =>
            {
                if (y == 4 && x < 30 || x == 16 && y >= 4 && y <= 25 || y == 15 && x >= 16 && x <= 34) return path;
                var n = LevelKit.Patch(x, y, 4, 5f);
                if (n < 0.3f) return grassDark;
                if (n > 0.7f) return leaf;
                return LevelKit.Hash01(x, y, 41) < 0.06f ? leaf : grass;
            });
            for (var x = 2; x <= 46; x++) kit.Floor.SetTile(new Vector3Int(x, 25, 0), shore);
            kit.WaterRect(2, 26, 12, 28, water);
            kit.WaterRect(16, 26, 46, 28, water);
            kit.Room(13, 26, 15, 28, (x, y) => x == 13 ? bridgeL : x == 15 ? bridgeR : bridgeM);
            kit.Room(8, 29, 20, 31, (x, y) => (((x * 7919) ^ (y * 104729)) & 15) < 2 ? leaf : grass);
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 48, 33));

            kit.Begin("Level04_Objectives", "CampaignLevel04", new[]
            {
                "Nhặt mảnh bản đồ A",
                "Nhặt mảnh bản đồ B",
                "Nhặt mảnh bản đồ C",
                "Ghép bản đồ tìm vị trí hòm chôn",
                "Lấy xẻng ở lều cảnh sát",
                "Đào hòm bị chôn",
                "Mở hòm lấy chìa khóa cầu treo",
                "Mở cổng cầu treo"
            }, new Vector2(4.5f, 4.5f), "forest-04-start");
            kit.Ambience("ambience.forest");

            // Tree walls along the edge and clusters that shape the paths.
            for (var x = 3; x <= 45; x += 3) { kit.Prop("Edge Tree S", "Forest", x % 2 == 0 ? "pine_tree" : "broadleaf_tree", new Vector2(x, 1.6f), false); }
            for (var y = 5; y <= 23; y += 3)
            {
                kit.Prop("Edge Tree W", "Forest", y % 2 == 0 ? "broadleaf_tree" : "pine_tree", new Vector2(1.6f, y), false);
                kit.Prop("Edge Tree E", "Forest", y % 2 == 0 ? "pine_tree" : "broadleaf_tree", new Vector2(47.4f, y), false);
            }
            var clusters = new[]
            {
                new Vector2(8f, 8.6f), new Vector2(6f, 10.5f), new Vector2(7f, 13.8f), new Vector2(11f, 20f), new Vector2(9f, 17f),
                new Vector2(21f, 8f), new Vector2(23f, 10f), new Vector2(25f, 8.5f), new Vector2(21f, 20f), new Vector2(23.5f, 19f),
                new Vector2(37f, 10f), new Vector2(39f, 8f), new Vector2(41f, 18f), new Vector2(43f, 20f), new Vector2(28f, 9f),
                new Vector2(10f, 23.5f), new Vector2(19f, 22.5f), new Vector2(40f, 23f), new Vector2(44f, 24f), new Vector2(5f, 24f)
            };
            foreach (var c in clusters) Tree(kit, c);
            var dressing = new[] { "fern", "mushrooms", "woodland_flowers", "pebbles", "fallen_branch", "stump", "moss_rock" };
            var rnd = new System.Random(4);
            for (var i = 0; i < 80; i++)
            {
                var p = new Vector2(3 + (float)rnd.NextDouble() * 42, 3 + (float)rnd.NextDouble() * 21);
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }

            // Thick bushes: full hiding places, plus darker undergrowth.
            Bush(kit, "bush-nw", new Vector2(11.5f, 18.5f));
            Bush(kit, "bush-s", new Vector2(26f, 7.8f));
            Bush(kit, "bush-camp", new Vector2(25.5f, 19.6f));
            Bush(kit, "bush-e", new Vector2(35.5f, 6.5f));
            Bush(kit, "bush-river", new Vector2(30f, 23.5f));
            Bush(kit, "bush-dig", new Vector2(20.5f, 11f));
            kit.DarkZone(new Vector2(9f, 12f), new Vector2(6f, 8f), "Undergrowth west");
            kit.DarkZone(new Vector2(23f, 9f), new Vector2(6f, 4f), "Undergrowth south");
            kit.DarkZone(new Vector2(40f, 21.5f), new Vector2(8f, 4f), "Undergrowth river");

            // Map fragments.
            kit.QuestPickup("Map Fragment A", "map_fragment", new Vector2(6f, 21.5f), "map-fragment-a", "map_fragment_a", "map_piece_a_found", "Nhặt mảnh bản đồ A");
            kit.QuestPickup("Map Fragment B", "map_fragment", new Vector2(24f, 3.4f), "map-fragment-b", "map_fragment_b", "map_piece_b_found", "Nhặt mảnh bản đồ B");
            kit.QuestPickup("Map Fragment C", "map_fragment", new Vector2(36.5f, 12.6f), "map-fragment-c", "map_fragment_c", "map_piece_c_found", "Nhặt mảnh bản đồ C");
            kit.AutoComplete("burial_site_revealed", "Đã ghép bản đồ! Hòm được chôn ở khoảng đất trống phía tây.");

            // Police camp with the shovel (shown once the map reveals where to dig).
            kit.Prop("Police Tent", "Forest", "tent", new Vector2(30f, 18.2f), true, new Vector2(2.4f, 0.8f), new Vector2(0f, 0.4f));
            kit.PointLight("Camp lantern", new Vector2(31.5f, 17f), 4.5f, 0.9f, new Color(1f, 0.78f, 0.45f));
            // Camp dressing (non-solid so the camp patrol loop and the shovel approach stay open).
            kit.Prop("Campfire", "Forest", "campfire", new Vector2(33.2f, 19.4f), false);
            kit.PointLight("Campfire glow", new Vector2(33.2f, 19.8f), 3.2f, 1.1f, new Color(1f, 0.6f, 0.3f));
            kit.Prop("Camp Supply Crates", "Forest", "supply_crates", new Vector2(28.2f, 16.6f), false);
            kit.Prop("Camp Log Pile", "Forest", "log_pile", new Vector2(33.8f, 16.4f), false);
            kit.Prop("Camp Lantern Post", "Forest", "lantern_post", new Vector2(31.9f, 16.2f), false);
            var shovel = kit.QuestPickup("Shovel", "shovel", new Vector2(32f, 17.4f), "camp-shovel", "shovel", "shovel_found", "Lấy xẻng").gameObject;

            // Burial site: marked after the map is assembled, the chest appears after digging.
            var dig = kit.Prop("Burial Site", "Forest", "dig_marked", new Vector2(16.5f, 13f), false);
            kit.QuestAction(dig, "burial-dig", "buried_chest_dug", "Đào hòm lên", "interact", 0.8f);
            var chest = kit.Chest("Buried Chest", new Vector2(16.5f, 13f), "buried-chest", "bridge_key_found", "Mở hòm lấy chìa khóa cầu");
            LevelKit.ReskinChest(chest, "Forest", "forest_chest_");
            kit.Reveal("burial_site_revealed", new[] { shovel }, null, "shovel_found");
            kit.Reveal("burial_site_revealed", new[] { dig }, null, "buried_chest_dug");
            kit.Reveal("buried_chest_dug", new[] { chest.gameObject });

            // Rope bridge gate and the far bank.
            kit.Gate("Rope Bridge Gate", "Forest", "rope_bridge_gate_", new Vector2(14.5f, 25f), "rope-bridge-gate", "bridge_exit_opened",
                "Mở khóa cổng cầu treo", false, new Vector2(3f, 0.9f), new Vector2(0f, 0.45f));
            kit.ExitTrigger(new Vector2(14.5f, 30.5f), new Vector2(6f, 1.2f));
            kit.PointLight("Bridge lantern", new Vector2(17.4f, 24.6f), 3.5f, 0.8f, new Color(1f, 0.8f, 0.5f));
            kit.Prop("Bridge Lantern Post", "Forest", "lantern_post", new Vector2(17.4f, 24.2f), false);
            kit.Prop("Far Bank Pine W", "Forest", "pine_tree", new Vector2(9f, 30.6f), false);
            kit.Prop("Far Bank Pine E", "Forest", "pine_tree", new Vector2(19.6f, 30.4f), false);
            kit.Prop("Far Bank Sign", "Forest", "path_sign_up", new Vector2(11.4f, 29.4f), false);
            foreach (var lily in new[] { new Vector2(5.5f, 27f), new Vector2(24f, 27.4f), new Vector2(31f, 26.6f), new Vector2(38.5f, 27.2f), new Vector2(44f, 26.8f) })
                kit.Prop("Lily Pads", "Forest", "lily_pads", lily, false);

            // Hazards and threats.
            var traps = new[] { new Vector2(10f, 4f), new Vector2(16f, 7f), new Vector2(19f, 15f), new Vector2(29f, 13f), new Vector2(34f, 11f), new Vector2(38f, 15f), new Vector2(27f, 22f), new Vector2(16f, 20f) };
            for (var i = 0; i < traps.Length; i++) kit.BearTrap("forest-trap-" + i, traps[i]);
            kit.Guard("Clearing Patrol", new Vector2(14f, 15f), new[] { new Vector2(14f, 15.5f), new Vector2(14f, 11f), new Vector2(9.5f, 11f), new Vector2(9.5f, 15.5f) }, flashlight: true);
            kit.Guard("Camp Patrol", new Vector2(28f, 15.5f), new[] { new Vector2(27f, 15.5f), new Vector2(35f, 15.5f), new Vector2(35f, 21f), new Vector2(27f, 21f) }, flashlight: true);
            kit.Guard("East Patrol", new Vector2(42f, 8f), new[] { new Vector2(40.5f, 8f), new Vector2(45f, 8f), new Vector2(45f, 14f), new Vector2(40.5f, 14f) }, flashlight: true);
            kit.Guard("River Patrol", new Vector2(30f, 24f), new[] { new Vector2(23f, 24f), new Vector2(42f, 24f) }, flashlight: true);
            kit.SupportPickup("Forest Stone", "stone", new Vector2(5f, 7f), "forest-stone-1");
            kit.SupportPickup("Forest Stone 2", "stone", new Vector2(22f, 13f), "forest-stone-2");
            kit.SupportPickup("Forest Bottle", "glass_bottle", new Vector2(36f, 3.5f), "forest-bottle");

            kit.Checkpoint("after-map", new Vector2(4f, 20f), "burial_site_revealed");
            kit.Checkpoint("after-chest", new Vector2(22f, 12.5f), "bridge_key_found");

            var layout = LevelKit.Layout("BÌA RỪNG · MÀN 04/10", new Rect(1f, 1f, 47f, 31f), new[]
            {
                new LevelMapRegion("Forest", new Rect(2, 2, 45, 23), new Color(0.33f, 0.52f, 0.35f), "RỪNG"),
                new LevelMapRegion("Camp", new Rect(26, 15, 10, 7), new Color(0.72f, 0.62f, 0.36f), "LỀU"),
                new LevelMapRegion("River", new Rect(2, 26, 45, 3), new Color(0.24f, 0.42f, 0.58f), "SÔNG"),
                new LevelMapRegion("Far bank", new Rect(8, 29, 13, 3), new Color(0.45f, 0.6f, 0.4f), "BỜ BẮC")
            }, new[]
            {
                new LevelMapMarker("Bridge marker", new Vector2(14.5f, 26f), new Color(1f, 0.48f, 0.27f), "CẦU", 10f)
            });
            kit.Finish(layout, "three map fragments, burial reveal, camp shovel, dig and chest, bear traps, flashlight patrols, rope bridge exit.");
        }

        private static void Tree(LevelKit kit, Vector2 at)
        {
            var pick = LevelKit.Hash01(Mathf.RoundToInt(at.x * 10f), Mathf.RoundToInt(at.y * 10f), 7);
            var sprite = pick < 0.45f ? "pine_tree" : pick < 0.9f ? "broadleaf_tree" : "dead_tree";
            kit.Prop("Forest Tree", "Forest", sprite, at, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
        }

        private static void Bush(LevelKit kit, string id, Vector2 at)
        {
            var bush = kit.Prop("Thick Bush " + id, "Forest", "hiding_bush", at, true, new Vector2(1f, 0.6f), new Vector2(0f, 0.3f));
            kit.Hiding(bush, id, at + new Vector2(0f, -0.9f), "Chui vào bụi cây");
        }
    }
}
