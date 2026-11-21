using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Level 4 — Forest edge (night). Collect three torn map fragments, which reveals the burial site in the west
    /// clearing; take the shovel from the police camp, dig up the chest for the rope-bridge key and cross the river.
    /// Dense thickets split the forest into a west clearing, a central wood with a single trail, a south meadow, the
    /// camp, an east glade and a north-west pocket; hidden bear traps, flashlight patrols and bushes to hide in.
    /// </summary>
    public static class Level04SceneBuilder
    {
        private static readonly string[] ThicketTrees = { "pine_tree", "pine_tree", "broadleaf_tree", "broadleaf_tree", "dead_tree" };

        [MenuItem("Breakout Isle/Scenes/Build Level 04 Forest Edge")]
        public static void Build()
        {
            var kit = new LevelKit("forest-04", "Level04_ForestEdge");
            kit.BeginScene(0.36f, new Color(0.55f, 0.68f, 0.86f), new Color(0.03f, 0.05f, 0.05f));

            var grass = LevelKit.Tile("Forest", "grass_worn");
            var grassDark = LevelKit.Tile("Forest", "grass_dark");
            var leaf = LevelKit.Tile("Forest", "leaf_earth");
            var path = LevelKit.Tile("Forest", "earth_path");
            var water = LevelKit.Tile("Forest", "water_deep", true);
            var shore = LevelKit.Tile("Forest", "shore_bottom");
            var bridgeL = LevelKit.Tile("Forest", "bridge_planks_l");
            var bridgeM = LevelKit.Tile("Forest", "bridge_planks_m");
            var bridgeR = LevelKit.Tile("Forest", "bridge_planks_r");
            var boundary = LevelKit.Tile("Forest", "grass_dark", true);

            // Forest floor x 2..54, y 2..31; river y 32..34 crossed by the rope bridge at x 19..21; far bank above.
            kit.Room(2, 2, 54, 31, (x, y) =>
            {
                if (y == 4 && x <= 42 || x == 25 && y >= 4 && y <= 26 || y == 14 && x >= 13 && x <= 27 || y == 28 && x >= 6 && x <= 48 || x == 20 && y >= 26) return path;
                var n = LevelKit.Patch(x, y, 4, 5f);
                if (n < 0.3f) return grassDark;
                if (n > 0.7f) return leaf;
                return LevelKit.Hash01(x, y, 41) < 0.06f ? leaf : grass;
            });
            for (var x = 2; x <= 54; x++) kit.Floor.SetTile(new Vector3Int(x, 31, 0), shore);
            kit.WaterRect(2, 32, 18, 34, water);
            kit.WaterRect(22, 32, 54, 34, water);
            kit.Room(19, 32, 21, 34, (x, y) => x == 19 ? bridgeL : x == 21 ? bridgeR : bridgeM);
            kit.Room(12, 35, 30, 38, (x, y) => x == 20 ? path : LevelKit.Hash01(x, y, 43) < 0.12f ? leaf : grass);

            // Thickets that shape the forest (impassable, block sight).
            kit.Thicket(16, 7, 23, 12, grassDark, 401, ThicketTrees);    // central wood, south half
            kit.Thicket(16, 16, 23, 22, grassDark, 402, ThicketTrees);   // central wood, north half (trail at y 13..15)
            kit.Thicket(28, 7, 32, 13, grassDark, 403, ThicketTrees);    // wood between the corridor and the meadow
            kit.Thicket(43, 6, 46, 10, grassDark, 404, ThicketTrees);    // east wood (gap y 11..14 into the glade)
            kit.Thicket(43, 15, 46, 23, grassDark, 405, ThicketTrees);
            kit.Thicket(6, 23, 12, 25, grassDark, 406, ThicketTrees);    // north-west pocket wall (entered along the west edge)
            kit.Thicket(27, 22, 30, 25, grassDark, 407, ThicketTrees);   // copse west of the camp
            kit.Thicket(49, 26, 54, 29, grassDark, 408, ThicketTrees);   // north-east corner
            kit.Thicket(12, 36, 15, 38, grassDark, 409, ThicketTrees);   // far bank woods
            kit.Thicket(26, 36, 30, 38, grassDark, 410, ThicketTrees);
            kit.SurroundWithWalls(boundary, new Rect(0, 0, 57, 40));
            kit.HideWalls(boundary, grassDark);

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

            // Tree line along the map edge.
            for (var x = 3; x <= 53; x += 3) kit.Prop("Edge Tree S", "Forest", x % 2 == 0 ? "pine_tree" : "broadleaf_tree", new Vector2(x, 1.6f), false);
            for (var y = 5; y <= 30; y += 3)
            {
                kit.Prop("Edge Tree W", "Forest", y % 2 == 0 ? "broadleaf_tree" : "pine_tree", new Vector2(1.6f, y), false);
                kit.Prop("Edge Tree E", "Forest", y % 2 == 0 ? "pine_tree" : "broadleaf_tree", new Vector2(55.4f, y), false);
            }
            // Lone trees in the open areas (solid trunks).
            foreach (var t in new[] { new Vector2(7f, 8f), new Vector2(7f, 21f), new Vector2(33.6f, 8f), new Vector2(40f, 11.5f), new Vector2(51f, 7f),
                         new Vector2(52f, 22f), new Vector2(33.5f, 27.5f), new Vector2(14.5f, 25.6f), new Vector2(39f, 5.6f), new Vector2(26.5f, 18.5f) })
                Tree(kit, t);
            var dressing = new[] { "fern", "mushrooms", "woodland_flowers", "pebbles", "fallen_branch", "stump", "moss_rock" };
            var rnd = new System.Random(4);
            for (var i = 0; i < 260 && kit.Walkable.Count > 0; i++)
            {
                var p = new Vector2(3 + (float)rnd.NextDouble() * 51, 3 + (float)rnd.NextDouble() * 27);
                if (!kit.Walkable.Contains(new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), 0))) continue;
                kit.Dressing("Dressing", "Forest", dressing[rnd.Next(dressing.Length)], p);
            }

            // Thick bushes (full hiding) and darker undergrowth.
            Bush(kit, "bush-sw", new Vector2(11f, 5.8f));
            Bush(kit, "bush-clearing", new Vector2(4f, 19.6f));
            Bush(kit, "bush-corridor", new Vector2(26.4f, 10f));
            Bush(kit, "bush-meadow", new Vector2(35f, 12.6f));
            Bush(kit, "bush-east-gap", new Vector2(47.8f, 13.6f));
            Bush(kit, "bush-glade", new Vector2(51.6f, 10.6f));
            Bush(kit, "bush-camp", new Vector2(31.6f, 19.6f));
            Bush(kit, "bush-nw", new Vector2(9f, 28f));
            Bush(kit, "bush-river", new Vector2(24f, 29.8f));
            kit.DarkZone(new Vector2(8f, 10f), new Vector2(6f, 5f), "Undergrowth clearing");
            kit.DarkZone(new Vector2(25.5f, 9.5f), new Vector2(3f, 7f), "Undergrowth corridor");
            kit.DarkZone(new Vector2(6.5f, 28.5f), new Vector2(7f, 4f), "Undergrowth north-west");
            kit.DarkZone(new Vector2(32f, 18.5f), new Vector2(3f, 5f), "Undergrowth camp");
            kit.DarkZone(new Vector2(46f, 28.5f), new Vector2(6f, 3f), "Undergrowth river");

            // Map fragments: B at the end of the south trail, C deep in the east glade, A in the north-west pocket.
            kit.QuestPickup("Map Fragment B", "map_fragment", new Vector2(41f, 3.4f), "map-fragment-b", "map_fragment_b", "map_piece_b_found", "Nhặt mảnh bản đồ B");
            kit.QuestPickup("Map Fragment C", "map_fragment", new Vector2(53.5f, 7.6f), "map-fragment-c", "map_fragment_c", "map_piece_c_found", "Nhặt mảnh bản đồ C");
            kit.QuestPickup("Map Fragment A", "map_fragment", new Vector2(4.6f, 29.4f), "map-fragment-a", "map_fragment_a", "map_piece_a_found", "Nhặt mảnh bản đồ A");
            kit.AutoComplete("burial_site_revealed", "Đã ghép bản đồ! Hòm được chôn ở khoảng đất trống phía tây.");

            // Police camp with the shovel (shown once the map reveals where to dig).
            kit.Prop("Police Tent", "Forest", "tent", new Vector2(37f, 21.2f), true, new Vector2(2.4f, 0.8f), new Vector2(0f, 0.4f));
            kit.Prop("Police Tent 2", "Forest", "tent", new Vector2(40.6f, 24.4f), true, new Vector2(2.4f, 0.8f), new Vector2(0f, 0.4f));
            kit.PointLight("Camp lantern", new Vector2(38.5f, 20f), 4.5f, 0.9f, new Color(1f, 0.78f, 0.45f));
            kit.Prop("Campfire", "Forest", "campfire", new Vector2(37.4f, 18.2f), false);
            kit.PointLight("Campfire glow", new Vector2(37.4f, 18.6f), 3.4f, 1.1f, new Color(1f, 0.6f, 0.3f));
            kit.Prop("Camp Supply Crates", "Forest", "supply_crates", new Vector2(34.6f, 22.4f), false);
            kit.Prop("Camp Log Pile", "Forest", "log_pile", new Vector2(40.8f, 18f), false);
            kit.Prop("Camp Lantern Post", "Forest", "lantern_post", new Vector2(39.4f, 19.6f), false);
            var shovel = kit.QuestPickup("Shovel", "shovel", new Vector2(38.6f, 20.4f), "camp-shovel", "shovel", "shovel_found", "Lấy xẻng").gameObject;

            // Burial site in the west clearing: marked after the map is assembled, the chest appears after digging.
            var dig = kit.Prop("Burial Site", "Forest", "dig_marked", new Vector2(8.5f, 15f), false);
            kit.QuestAction(dig, "burial-dig", "buried_chest_dug", "Đào hòm lên", "interact", 0.8f);
            var chest = kit.Chest("Buried Chest", new Vector2(8.5f, 15f), "buried-chest", "bridge_key_found", "Mở hòm lấy chìa khóa cầu");
            LevelKit.ReskinChest(chest, "Forest", "forest_chest_");
            kit.Reveal("burial_site_revealed", new[] { shovel }, null, "shovel_found");
            kit.Reveal("burial_site_revealed", new[] { dig }, null, "buried_chest_dug");
            kit.Reveal("buried_chest_dug", new[] { chest.gameObject });

            // Rope bridge gate and the far bank.
            kit.Gate("Rope Bridge Gate", "Forest", "rope_bridge_gate_", new Vector2(20.5f, 31f), "rope-bridge-gate", "bridge_exit_opened",
                "Mở khóa cổng cầu treo", false, new Vector2(3f, 0.9f), new Vector2(0f, 0.45f));
            kit.ExitTrigger(new Vector2(20.5f, 37.5f), new Vector2(8f, 1.2f));
            kit.PointLight("Bridge lantern", new Vector2(23.4f, 30.6f), 3.5f, 0.8f, new Color(1f, 0.8f, 0.5f));
            kit.Prop("Bridge Lantern Post", "Forest", "lantern_post", new Vector2(23.4f, 30.2f), false);
            kit.Prop("Far Bank Sign", "Forest", "path_sign_up", new Vector2(17.6f, 35.4f), false);
            foreach (var lily in new[] { new Vector2(5.5f, 33f), new Vector2(12f, 33.6f), new Vector2(28f, 33.4f), new Vector2(37f, 32.6f), new Vector2(45.5f, 33.2f), new Vector2(51f, 32.8f) })
                kit.Prop("Lily Pads", "Forest", "lily_pads", lily, false);

            // Hazards and threats.
            var traps = new[]
            {
                new Vector2(10f, 4f), new Vector2(29f, 4f), new Vector2(17f, 14f), new Vector2(8f, 12f), new Vector2(25f, 20f), new Vector2(30f, 16f),
                new Vector2(39.5f, 9.5f), new Vector2(48.5f, 12.5f), new Vector2(50f, 20f), new Vector2(27f, 28.3f), new Vector2(13f, 27.4f)
            };
            for (var i = 0; i < traps.Length; i++) kit.BearTrap("forest-trap-" + i, traps[i]);
            kit.Guard("Clearing Patrol", new Vector2(10f, 9f), new[] { new Vector2(10f, 9f), new Vector2(14f, 9f), new Vector2(14f, 20.5f), new Vector2(10f, 20.5f) }, flashlight: true);
            kit.Guard("Trail Patrol", new Vector2(14f, 14f), new[] { new Vector2(13.5f, 14f), new Vector2(26.5f, 14f) }, flashlight: true);
            kit.Guard("Camp Patrol", new Vector2(33f, 16f), new[] { new Vector2(33f, 16f), new Vector2(42f, 16f), new Vector2(42f, 26f), new Vector2(33f, 26f) }, flashlight: true);
            kit.Guard("East Patrol", new Vector2(50.5f, 18f), new[] { new Vector2(50.5f, 13f), new Vector2(50.5f, 25f) }, flashlight: true);
            kit.Guard("River Patrol", new Vector2(30f, 29.5f), new[] { new Vector2(14f, 29.5f), new Vector2(47f, 29.5f) }, flashlight: true);
            kit.SupportPickup("Forest Stone", "stone", new Vector2(6f, 6f), "forest-stone-1");
            kit.SupportPickup("Forest Stone 2", "stone", new Vector2(24.2f, 12.2f), "forest-stone-2");
            kit.SupportPickup("Forest Bottle", "glass_bottle", new Vector2(36f, 3.6f), "forest-bottle");
            kit.SupportPickup("Forest Stone 3", "stone", new Vector2(11.6f, 29.4f), "forest-stone-3");

            kit.Checkpoint("after-map", new Vector2(4f, 27.6f), "burial_site_revealed");
            kit.Checkpoint("after-chest", new Vector2(5.4f, 28f), "bridge_key_found");

            var layout = LevelKit.Layout("BÌA RỪNG · MÀN 04/10", new Rect(1f, 1f, 56f, 38f), new[]
            {
                new LevelMapRegion("Forest", new Rect(2, 2, 53, 29), new Color(0.33f, 0.52f, 0.35f), "RỪNG"),
                new LevelMapRegion("Clearing", new Rect(3, 7, 12, 15), new Color(0.42f, 0.58f, 0.38f), "TRẢNG"),
                new LevelMapRegion("Camp", new Rect(33, 16, 10, 11), new Color(0.72f, 0.62f, 0.36f), "LỀU"),
                new LevelMapRegion("Glade", new Rect(47, 3, 8, 22), new Color(0.42f, 0.58f, 0.38f), "ĐỒNG CỎ"),
                new LevelMapRegion("River", new Rect(2, 32, 53, 3), new Color(0.24f, 0.42f, 0.58f), "SÔNG"),
                new LevelMapRegion("Far bank", new Rect(12, 35, 19, 4), new Color(0.45f, 0.6f, 0.4f), "BỜ BẮC")
            }, new[]
            {
                new LevelMapMarker("Bridge marker", new Vector2(20.5f, 32.5f), new Color(1f, 0.48f, 0.27f), "CẦU", 10f)
            });
            kit.Finish(layout, "three map fragments across a thicket-divided forest, burial reveal, camp shovel, dig and chest, bear traps, five flashlight patrols, rope bridge exit.");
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
