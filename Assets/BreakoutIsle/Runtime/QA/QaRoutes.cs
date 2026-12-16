using System.Collections.Generic;
using UnityEngine;
using static BreakoutIsle.QA.QaAutopilot;

namespace BreakoutIsle.QA
{
    /// <summary>Authored stealth routes that complete each campaign level, used for acceptance tests and demo videos.</summary>
    public static class QaRoutes
    {
        public static readonly string[] SceneOrder =
        {
            "Level01_Prison", "Level02_DiningLaundry", "Level03_PrisonYard",
            "Level04_ForestEdge", "Level05_Swamp", "Level06_RangerStation", "Switch0607_ForestToCity", "Level07_ShantyTown", "Level08_Sewer", "Level09_NightMarket", "Level10_Harbor"
        };

        public static readonly string[] InitialCheckpoints =
        {
            "cell-start", "prison-02-start", "prison-03-start", "forest-04-start", "forest-05-start", "forest-06-start", "switch-06-07-start", "city-07-start", "city-08-start", "city-09-start", "city-10-start"
        };

        public static List<Step> For(string sceneName)
        {
            switch (sceneName)
            {
                case "Level01_Prison": return Level01();
                case "Level02_DiningLaundry": return Level02();
                case "Level03_PrisonYard": return Level03();
                case "Level04_ForestEdge": return Level04();
                case "Level05_Swamp": return Level05();
                case "Level06_RangerStation": return Level06();
                case "Switch0607_ForestToCity": return Switch0607();
                case "Level07_ShantyTown": return Level07();
                case "Level08_Sewer": return Level08();
                case "Level09_NightMarket": return Level09();
                case "Level10_Harbor": return Level10();
                default: return new List<Step>();
            }
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static Gameplay.PoliceDogBrain FindDog(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Gameplay.PoliceDogBrain>() : null;
        }

        /// <summary>The dog is roaming east of <paramref name="minX"/> and facing away (east), so it cannot see the way back west.</summary>
        private static bool DogHeadingEastPast(string name, float minX)
        {
            var dog = FindDog(name);
            return dog == null || (dog.State == Gameplay.DogState.Roam && dog.transform.position.x > minX && dog.Facing.x > 0.5f);
        }

        /// <summary>Throws whichever slot currently holds <paramref name="itemId"/> (slots shift with carried items).</summary>
        private static Step ThrowItem(string itemId, Vector2 target, string label) => new Do(p =>
        {
            var items = p.Session.Inventory.SupportItems;
            for (var i = 0; i < items.Count; i++)
                if (items[i] == itemId) { p.Support.TryScriptedThrow(i, target); return; }
            Debug.LogError("QA: no " + itemId + " to throw");
        }, label);

        /// <summary>A level started on its own (not reached through the campaign) lacks the items carried from the previous one.</summary>
        private static Step CarriedItem(string itemId) => new Do(p =>
        {
            if (!p.Session.Inventory.HasQuestItem(itemId)) p.Session.Inventory.AddQuestItem(itemId);
        }, "mang theo " + itemId + " từ màn trước");

        private static Step CarriedOutfit(string outfitId) => new Do(p =>
        {
            if (p.Session.OutfitId != outfitId) p.Session.SetOutfit(outfitId);
        }, "mặc " + outfitId + " từ màn trước");

        private static bool OwnerAtNoise()
        {
            var owner = Object.FindAnyObjectByType<Gameplay.PawnshopOwner>();
            return owner == null || owner.State == Gameplay.OwnerState.Waiting;
        }

        private static Step WaitForCafeteriaGuard() => new WaitFor(() =>
        {
            var guard = FindGuard("Cafeteria Guard");
            return guard == null || (guard.State == Gameplay.GuardState.Patrol && guard.Forward.y > 0.5f &&
                guard.transform.position.y > 5f && guard.transform.position.y < 6f);
        }, "chờ lính nhà ăn đi lên phía bắc", 12f);

        public static List<Step> Level01() => new List<Step>
        {
            new Go(V(6.4f, 8.25f), label: "đi tới gối"),
            new Interact("find-spoon", "lấy thìa dưới gối"),
            new Go(V(8f, 9.30f), arrive: 0.1f, label: "tới nắp thông gió"),
            new Interact("open-vent", "cạy lỗ thông gió"),
            new Wait(0.8f, "chờ cạy xong"),
            new Go(V(8f, 11.18f), label: "bò lên góc ống gió"),
            new Go(V(19f, 11.18f), arrive: 0.08f, label: "bò dọc ống gió"),
            new Go(V(19f, 10.30f), arrive: 0.08f, label: "nấp trong miệng ống"),
            new Mark("after-vent"),
            new WaitFor(() => { var g = FindGuard("Guard Corridor"); return g == null ||
                (g.State == Gameplay.GuardState.Patrol && g.Forward.x < -0.5f && g.transform.position.x > 15.2f); },
                "canh lính hành lang vừa quay lưng", 12f),
            new Go(V(19f, 9.10f), sneak: true, arrive: 0.1f, label: "ra khỏi miệng ống"),
            new Go(V(19.65f, 9.12f), sneak: true, arrive: 0.1f, label: "dừng ở bóng tối dưới miệng ống"),
            new WaitFor(() => { var g = FindGuard("Guard Office"); return g == null ||
                (g.State == Gameplay.GuardState.Patrol && g.Forward.x > 0.5f &&
                 g.transform.position.x > 26.3f && g.transform.position.x < 27.1f); },
                "chờ lính văn phòng quay đi", 12f),
            new Go(V(23.5f, 9.12f), label: "men tường bắc đến văn phòng"),
            new Go(V(23.6f, 14.75f), label: "vào văn phòng sát tường tây"),
            new Go(V(29.2f, 14.3f), sneak: true, label: "tới bàn cai ngục"),
            new Interact("find-keycard", "lấy thẻ từ"),
            new Mark("after-keycard"),
            new WaitClear(new[] { V(33f, 13.5f), V(35.5f, 13.5f), V(31f, 14.5f) }, 6f, label: "chờ lính văn phòng quay đi"),
            new Go(V(36.2f, 13.5f), label: "tới cổng khu giam"),
            new Interact("escape", "quẹt thẻ mở cổng"),
            new Go(V(43.2f, 13.5f), label: "đi hết đường hầm ra khỏi khu giam")
        };

        public static List<Step> Level02() => new List<Step>
        {
            new Go(V(8.5f, 12.5f), label: "đi lên hành lang kỹ thuật"),
            new Go(V(10f, 16.5f), label: "vào phòng kỹ thuật"),
            new Go(V(5f, 20.2f), label: "tới cầu dao"),
            new Interact("power_cut", "gạt cần điện"),
            new Mark("after-power"),
            new Go(V(10f, 17.5f), label: "rời phòng kỹ thuật"),
            new Go(V(8.6f, 12.4f), label: "xuống nhà ăn"),
            new Go(V(3.2f, 9f), label: "men tường tây"),
            new Go(V(3.2f, 3.2f)),
            new Go(V(8.5f, 3.2f), label: "tới góc chờ phía nam"),
            WaitForCafeteriaGuard(),
            new Go(V(18.4f, 3.2f), label: "men tường nam"),
            new Go(V(18.6f, 6.3f), label: "lách sang lối phòng giặt"),
            new WaitFor(() => { var g = FindGuard("Laundry Guard"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.y < 6f && g.transform.position.x > 29.5f && g.Forward.x > 0.5f; },
                "canh lính phòng giặt đi về phía đông ở cạnh nam", 40f),
            // The yard watch paces x = 25.2 between y 2.4 and 4.4, standing 1.5 s at each end. Walk the row y = 7.6 (out of
            // his sight and earshot), then grab the key while he stands at the bottom facing the south wall.
            new Go(V(22.5f, 7.6f), label: "sang phòng giặt"),
            new Go(V(26.8f, 7.6f), label: "đi phía trên chìa khóa, ngoài tầm lính canh"),
            new WaitFor(() => { var g = FindGuard("Yard Watch"); return g == null ||
                g.transform.position.y < 2.6f && g.Forward.y < -0.5f; }, "chờ lính canh chìa xuống đáy, quay mặt vào tường", 8f),
            new Go(V(26.8f, 5.8f), label: "xuống chìa khóa hòm"),
            new Interact("laundry_chest_key_found", "nhặt chìa khóa hòm"),
            new Go(V(26.8f, 7.6f), label: "lùi lên"),
            new Go(V(22.5f, 7.6f), label: "quay lại"),
            new Go(V(18.6f, 6.3f)),
            new Go(V(18.4f, 3.2f)),
            WaitForCafeteriaGuard(),
            new Go(V(9.6f, 3.2f), label: "về phía tây nhà ăn"),
            new Go(V(10.5f, 4.75f), sneak: true, label: "đến trước hòm vừa lộ ra"),
            new Interact("yard_gate_key_found", "mở hòm lấy chìa cổng sân"),
            new Mark("after-chest"),
            new Go(V(8.5f, 3.2f), label: "trở lại góc chờ phía nam"),
            WaitForCafeteriaGuard(),
            new Go(V(18.4f, 3.2f), label: "rời nhà ăn"),
            new Go(V(18.6f, 6.3f), label: "nấp ở lối sang phòng giặt"),
            new WaitFor(() => { var g = FindGuard("Laundry Guard"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.y > 11f && g.Forward.x < -0.5f && g.transform.position.x > 30f; },
                "canh lính phòng giặt đi về phía tây ở cạnh bắc", 40f),
            new Go(V(22.5f, 7.6f), label: "băng nửa nam phòng giặt"),
            new Go(V(36.35f, 7.6f), label: "sang sát tường phải (ngoài tầm lính canh chìa)"),
            new Go(V(36.35f, 12.4f), label: "men tường tới cổng sân"),
            new Go(V(36.6f, 13.5f), label: "đứng trước cổng"),
            new WaitClear(V(40f, 14f), 2.5f, label: "chờ lính gác sân quay đi"),
            new Interact("yard_gate_opened", "mở cổng sân tù"),
            new Go(V(39.5f, 13.5f), label: "ra sân tù")
        };

        public static List<Step> Level03() => new List<Step>
        {
            new WaitClear(V(9f, 7f), 5.5f, label: "chờ cặp lính sân đi xa"),
            new Go(V(8.2f, 7f), sneak: true, label: "tới cửa xưởng mộc"),
            new Go(V(4.1f, 10.12f), label: "tới bàn thợ"),
            new Interact("wirecutters_found", "lấy kìm cắt"),
            new Go(V(3f, 10.12f), label: "vòng qua đầu bàn thợ"),
            new Go(V(3f, 12.35f), label: "tới cầu dao tháp B"),
            new Interact("tower_power_b_off", "tắt đèn pha tháp B"),
            new Mark("after-tower-b"),
            new Go(V(6.5f, 6.8f), label: "ra cửa xưởng"),
            new WaitClear(V(12f, 4f), 6f, label: "chờ cặp lính sân"),
            new Go(V(9.5f, 2.45f), sneak: true, label: "men theo tường nam"),
            new Go(V(26f, 2.45f), sneak: true),
            new WaitClear(V(36f, 3.5f), 4.5f, label: "chờ lính phía đông"),
            new Go(V(41.5f, 2.7f), sneak: true),
            new Go(V(42.2f, 10.8f), sneak: true, label: "tới cửa nhà máy điện"),
            new Go(V(42.7f, 11.6f), sneak: true, arrive: 0.12f, label: "men mép bắc của cửa"),
            new WaitFor(() => FindGuard("Shed Guard") == null ||
                Heading("Shed Guard", 1f, 0f, maxX: 45.05f), "chờ lính nhà máy đi về phía đông", 12f),
            new Go(V(44.7f, 11.6f), sneak: true, arrive: 0.12f, label: "qua cửa nhà máy điện"),
            new Go(V(44.7f, 12.35f), sneak: true, label: "đi dọc vách nhà máy"),
            new Go(V(46.5f, 12.35f), sneak: true, label: "tới cầu dao tháp A"),
            new Interact("tower_power_a_off", "tắt đèn pha tháp A"),
            new Mark("after-tower-a"),
            new Go(V(44.7f, 12.35f), sneak: true, label: "quay lại vách nhà máy điện"),
            new WaitFor(() => FindGuard("Shed Guard") == null ||
                Heading("Shed Guard", 1f, 0f, maxX: 45.05f), "chờ lính quay lưng trước khi ra cửa", 12f),
            new Go(V(44.7f, 11.6f), sneak: true, arrive: 0.12f, label: "quay lại cửa nhà máy điện"),
            new Go(V(42.2f, 11.6f), sneak: true, label: "rời nhà máy"),
            new WaitClear(new[] { V(33f, 12.5f), V(29f, 12.5f) }, 5f, label: "chờ lính sân đi xuống phía nam"),
            new Go(V(27f, 12.85f), sneak: true, label: "nấp sau hàng rào"),
            // Yard Pair B1's north leg ends near the weak fence: cut only while it walks south or along the south wall.
            new WaitFor(() => { var g = FindGuard("Fence Walker"); var b = FindGuard("Yard Pair B1"); return (g == null ||
                (g.State == Gameplay.GuardState.Patrol && g.Forward.x < -0.5f && g.transform.position.x < 23f)) &&
                (b == null || b.transform.position.y < 4f || Heading("Yard Pair B1", 0f, -1f)); },
                "chờ lính tuần ngoài rào đi xa và lính sân quay xuống nam", 30f),
            new Go(V(30.5f, 12.85f), label: "tới chỗ rào yếu"),
            new Interact("fence_cut", "cắt hàng rào"),
            new Mark("after-fence"),
            new Go(V(30.5f, 15.6f), label: "chui qua lỗ rào"),
            new Go(V(37.6f, 16.9f), label: "tới đống thùng"),
            new Interact("wall_climbed", "trèo tường")
        };

        /// <summary>Level 4 (rooms): west clearing → woodcutter's clearing (A) → pine stand (B) → east meadow (C) → command tent
        /// (shovel) → back through the pine stand to the west clearing dig → woodcutter's clearing → river bank → bridge.</summary>
        public static List<Step> Level04() => new List<Step>
        {
            new Go(V(6f, 9f), label: "lên lối sang trảng cỏ"),
            new Go(V(6f, 13f)),
            new Go(V(3.2f, 15f), sneak: true, label: "men bóng tối mép tây trảng cỏ"),
            new Go(V(3.2f, 25f), sneak: true),
            new Go(V(5f, 27.5f), label: "sang lán tiều phu"),
            new Go(V(8.4f, 30f), label: "tới mảnh bản đồ A"),
            new Interact("map_piece_a_found", "nhặt mảnh bản đồ A"),
            new Go(V(5f, 27.5f)),
            new Go(V(3.2f, 24f), sneak: true, label: "quay về trảng cỏ"),
            new Go(V(3.2f, 18f), sneak: true),
            new WaitFor(() => { var g = FindGuard("Clearing Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.y < -0.5f && g.transform.position.y < 18.4f; }, "canh lính trảng cỏ đi xuống phía nam", 40f),
            // Lính đi đủ tuyến 14.6↔24.6: lẻn sau lưng khi lính đi xuống, rồi đi nhanh vào hành lang trước khi lính quay lên.
            new Go(V(9f, 18f), sneak: true),
            new Go(V(16.5f, 18f), label: "sang rừng thông"),
            new WaitFor(() => { var g = FindGuard("Pine Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.x > 28f; }, "canh lính rừng thông ở phía đông", 40f),
            new Go(V(22f, 17f), sneak: true),
            new Go(V(24.6f, 15.8f), sneak: true, label: "tới mảnh bản đồ B"),
            new Interact("map_piece_b_found", "nhặt mảnh bản đồ B"),
            new WaitFor(() => { var g = FindGuard("Pine Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.y > 19f; }, "canh lính rừng thông ở phía bắc", 40f),
            new Go(V(25f, 11f), sneak: true, label: "xuống lối mòn phía nam"),
            new Go(V(25f, 6.5f)),
            new Go(V(32f, 3.6f), label: "theo đường mòn sang đông, tránh bẫy"),
            new Go(V(35f, 5.6f)),
            new WaitFor(() => { var g = FindGuard("Meadow Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.x > 0.5f && g.transform.position.x > 47f; }, "canh lính đồng cỏ đi về phía đông", 40f),
            new Go(V(41f, 7.4f), sneak: true, label: "vào bóng tối mép rừng đồng cỏ"),
            new Go(V(50f, 7.4f), sneak: true),
            new WaitFor(() => { var g = FindGuard("Meadow Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.x < -0.5f && g.transform.position.x < 47f; }, "canh lính đồng cỏ đi về phía tây", 40f),
            new Go(V(51.8f, 6f), sneak: true, label: "tới mảnh bản đồ C"),
            new Interact("burial_site_revealed", "nhặt mảnh C, ghép bản đồ"),
            new Go(V(46f, 7.6f), sneak: true),
            new Go(V(46f, 10.6f), sneak: true, label: "lên lối vào trại"),
            new Mark("after-map"),
            new WaitFor(() => { var g = FindGuard("Camp Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.y > 18.5f && g.Forward.x < -0.5f && g.transform.position.x < 42f; }, "canh lính trại đi về phía tây ở cạnh bắc", 40f),
            new Go(V(46f, 13.4f), sneak: true),
            new Go(V(43.5f, 20.2f), label: "tới cửa lều chỉ huy"),
            new Interact(label: "vào lều chỉ huy (E)"),
            new Go(V(68.2f, 3.4f), label: "tới chỗ để xẻng"),
            new Interact("shovel_found", "lấy xẻng"),
            new Go(V(66.5f, 2.6f), label: "ra cửa lều"),
            new Interact(label: "ra khỏi lều (E)"),
            new WaitFor(() => { var g = FindGuard("Camp Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.y < 14.5f && g.Forward.x > 0.5f && g.transform.position.x > 43f; }, "canh lính trại đi về phía đông ở cạnh nam", 40f),
            new Go(V(36.5f, 17f), sneak: true, label: "sang lối về rừng thông"),
            new Go(V(33f, 17f), sneak: true),
            new WaitFor(() => { var g = FindGuard("Pine Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.x < 23f; }, "canh lính rừng thông ở phía tây", 40f),
            new Go(V(27f, 16.6f), sneak: true),
            new WaitFor(() => { var g = FindGuard("Pine Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.transform.position.x > 24f; }, "canh lính rừng thông đi sang đông", 40f),
            new Go(V(19.6f, 18f), sneak: true),
            new Go(V(15f, 18f), sneak: true, label: "về trảng cỏ"),
            new WaitFor(() => { var g = FindGuard("Clearing Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.y > 0.5f && g.transform.position.y > 19.5f && g.transform.position.y < 20.3f; }, "canh lính trảng cỏ vừa đi lên phía bắc", 40f),
            // Đi nhanh qua sau lưng lính; khi lính quay xuống, Rook đã ra ngoài tầm 6 ô.
            new Go(V(9f, 18.4f)),
            new Go(V(4.4f, 18.6f), label: "tới chỗ đào"),
            new Interact("buried_chest_dug", "đào hòm"),
            new Wait(0.5f, "hòm trồi lên"),
            new Interact("bridge_key_found", "mở hòm lấy chìa khóa cầu"),
            new Mark("after-chest"),
            new Go(V(3.2f, 25f), sneak: true, label: "lên lán tiều phu"),
            new Go(V(5f, 27.8f)),
            new Go(V(9.6f, 29.6f), sneak: true),
            new WaitFor(() => { var g = FindGuard("River Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.x > 0.5f && g.transform.position.x > 30f; }, "canh lính bờ sông đi về phía đông", 40f),
            new Go(V(12.6f, 30.4f), sneak: true, label: "ra bờ sông"),
            new Go(V(22.5f, 30.3f), label: "tới cổng cầu treo"),
            new Interact("bridge_exit_opened", "mở khóa cổng cầu"),
            new Go(V(22.5f, 37.4f), label: "qua cầu")
        };

        /// <summary>Level 5 (rooms): west fen → bed rim → dam valve → across the drained bed and the stream → into the watchtower
        /// for the key → back to the sunken chest → stream → pier → skiff.</summary>
        public static List<Step> Level05() => new List<Step>
        {
            new Go(V(5f, 9f), label: "vào bãi lầy phía tây"),
            new Go(V(5f, 13.6f), sneak: true),
            new Go(V(6f, 21.6f), sneak: true, label: "men bãi lầy tối"),
            new Go(V(12.5f, 22f), sneak: true, label: "sang mép đầm còn khô"),
            new Go(V(16f, 23.6f), sneak: true),
            new Go(V(17f, 27f), sneak: true, label: "lên lối sang đập"),
            new WaitFor(() => { var d = FindDog("Swamp Dog"); return d == null || d.transform.position.x > 30f; }, "canh chó đi về phía đông", 40f),
            new WaitClear(V(15.5f, 33.2f), 5f, label: "chờ lính gác đập"),
            new Go(V(17f, 30f), sneak: true),
            new Go(V(15.5f, 33.2f), sneak: true, label: "tới van cửa đập"),
            new Interact("dam_gate_lowered", "hạ cửa đập"),
            new Mark("after-water"),
            new Go(V(17f, 30f), label: "quay xuống lòng đầm"),
            new Go(V(17f, 26f)),
            new Go(V(20f, 20f), label: "xuống lòng đầm đã cạn"),
            new Go(V(33f, 17f), label: "băng qua lòng đầm"),
            new Go(V(39.6f, 17f), label: "lội lạch xóa mùi"),
            new Go(V(39.6f, 30f), label: "men theo lạch tới ngang chòi canh"),
            new WaitClear(V(49.5f, 28.3f), 5f, label: "chờ quanh chòi canh vắng"),
            new Go(V(44f, 30f), sneak: true),
            new Go(V(49.5f, 28.3f), sneak: true, label: "tới thang chòi canh"),
            new Interact(label: "leo lên chòi canh (E)"),
            new Go(V(66.2f, 3.4f), label: "tới bàn"),
            new Interact("watchtower_chest_key_found", "lấy chìa khóa hòm"),
            new Go(V(64.5f, 2.6f), label: "ra cửa chòi"),
            new WaitClear(V(49.5f, 28.3f), 5f, label: "chờ dưới chòi vắng"),
            new Interact(label: "leo xuống (E)"),
            new Go(V(44f, 30f), sneak: true, label: "rút về lạch"),
            new Go(V(39.6f, 30f)),
            new Go(V(39.6f, 17f)),
            new Go(V(33f, 17f), label: "xuống lòng đầm"),
            new WaitClear(V(24.5f, 16.6f), 6f, label: "chờ lính mép đầm đi xa"),
            new Go(V(24.5f, 16.6f), label: "tới hòm dưới lòng đầm"),
            new Interact("skiff_key_found", "mở hòm lấy chìa khóa xuồng"),
            new Mark("after-chest"),
            new Go(V(36f, 17f), label: "về lạch"),
            new Go(V(39.6f, 15f)),
            new Go(V(43f, 15f), sneak: true, label: "sang bến xuồng"),
            new WaitFor(() => { var g = FindGuard("Shore Guard"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.y > 0.5f && g.transform.position.y > 15.5f; }, "canh lính bến đi lên phía bắc", 40f),
            new Go(V(48.6f, 12f), sneak: true),
            new Go(V(49f, 9.2f), label: "ra đầu cầu tàu"),
            new Interact("skiff_exit_opened", "mở khóa xuồng, chèo đi")
        };

        /// <summary>Switch Scene Map 2 → 3: follow the stone road (right at the T-junction, then left, left, right), cross the bridge, E at the tunnel.</summary>
        public static List<Step> Switch0607() => new List<Step>
        {
            new Go(V(8f, 12f), label: "đi thẳng tới ngã ba"),
            new Go(V(21f, 12f), label: "rẽ phải theo biển"),
            new Go(V(21f, 24f), label: "rẽ trái lên phía bắc"),
            new Go(V(12.7f, 24f), label: "rẽ trái sang phía tây"),
            new Go(V(12.7f, 28.4f), label: "qua cầu gỗ tới miệng hầm"),
            new Interact("city_edge_reached", "chui vào hầm sang khu ổ chuột"),
        };

        /// <summary>Level 6 (rooms): west trail → generator shed (breaker inside) → forest road behind the patrol → dead fence gap
        /// → log office (key inside) → compound west shadow → station gate → truck.</summary>
        public static List<Step> Level06() => new List<Step>
        {
            new Go(V(6f, 7f), label: "vào lối mòn phía tây"),
            new Go(V(6f, 12f), sneak: true),
            new Go(V(6f, 20f), sneak: true, label: "men lối mòn tối, bước qua dây chuông"),
            new Go(V(6f, 24.6f), sneak: true),
            new WaitFor(() => { var g = FindGuard("Shed Guard"); return g == null || g.State == Gameplay.GuardState.Patrol &&
                g.Forward.y > 0.5f && g.transform.position.y > 32f; }, "canh lính nhà máy đi lên phía bắc", 40f),
            new Go(V(8.5f, 29.3f), sneak: true, label: "tới cửa nhà máy"),
            new Interact(label: "vào nhà máy phát điện (E)"),
            new Go(V(67.4f, 15.2f), label: "tới cầu dao"),
            new Interact("electric_fence_disabled", "ngắt cầu dao hàng rào điện"),
            new Go(V(65.5f, 13.6f), label: "ra cửa nhà máy"),
            new WaitFor(() => { var g = FindGuard("Shed Guard"); return g == null || g.State == Gameplay.GuardState.Patrol &&
                g.Forward.y > 0.5f && g.transform.position.y > 31f; }, "canh lính nhà máy đi lên phía bắc", 40f),
            new Interact(label: "ra ngoài (E)"),
            new Mark("after-fence"),
            new Go(V(6f, 24.6f), sneak: true, label: "quay xuống lối mòn"),
            new Go(V(6f, 12f), sneak: true),
            new Go(V(6f, 6.2f)),
            new WaitFor(() => { var g = FindGuard("Forest Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.x > 0.5f && g.transform.position.x > 13f && g.transform.position.x < 18f; }, "canh lính đường rừng vừa đi về phía đông", 60f),
            new Go(V(18f, 6.2f), label: "đi theo sau lính đường rừng"),
            new Go(V(32.5f, 6.4f)),
            new Go(V(32.5f, 11.4f), sneak: true, label: "tới khe rào đã ngắt điện"),
            new WaitFor(() => { var g = FindGuard("Compound Patrol"); return g != null && g.State == Gameplay.GuardState.Patrol &&
                g.Forward.y > 0.5f && g.transform.position.x > 41f; }, "canh lính sân trạm đi lên ở cạnh đông", 40f),
            new Go(V(32.5f, 14f), sneak: true, label: "chui qua khe rào"),
            new Go(V(32.5f, 17.3f), sneak: true, label: "tới cửa văn phòng"),
            new Interact(label: "vào văn phòng (E)"),
            new Go(V(64.6f, 5f), label: "tới bàn"),
            new Interact("station_gate_key_found", "lấy chìa khóa cổng"),
            new Go(V(66.5f, 2.6f), label: "ra cửa văn phòng"),
            new WaitClear(V(32.5f, 17f), 6f, label: "chờ trước văn phòng vắng"),
            new Interact(label: "ra sân trạm (E)"),
            new Mark("after-key"),
            new Go(V(26f, 16.6f), sneak: true, label: "men bóng tối phía tây"),
            new Go(V(23f, 17f), sneak: true),
            new Go(V(23f, 25.8f), sneak: true),
            new WaitClear(new[] { V(32.5f, 26.3f), V(32.5f, 29f) }, 6f, label: "chờ lính bãi xe"),
            new Go(V(32.5f, 26.2f), label: "tới cổng trạm"),
            new Interact("station_gate_opened", "mở cổng trạm"),
            new Go(V(32.5f, 29f), label: "vào bãi xe"),
            new Go(V(32f, 31.6f)),
            new Interact("truck_escape_started", "trốn vào thùng xe tải")
        };

        /// <summary>Level 7 front-door route: laundry yard → square → pawnshop → back store safe → square → manhole.</summary>
        public static List<Step> Level07() => new List<Step>
        {
            new Go(V(6.9f, 9.3f), label: "tới hẻm lên sân phơi"),
            new Go(V(6.9f, 15.6f), sneak: true),
            new WaitClear(V(6.8f, 20.8f), 5f, label: "chờ lính sân phơi quay đi"),
            new Go(V(6.8f, 20.8f), sneak: true, label: "tới dây phơi"),
            new Interact("civilian_clothes_found", "lấy quần áo thường"),
            new Go(V(3.6f, 17.9f), label: "tới lon thiếc"),
            new Interact(label: "nhặt lon thiếc"),
            new WaitClear(V(11.4f, 20.9f), 5f, label: "chờ lính sân phơi rời lối ra"),
            new Go(V(11.4f, 20.9f), sneak: true),
            new Go(V(17.4f, 20.9f), label: "qua hẻm sang quảng trường"),
            new WaitClear(new[] { V(19.5f, 20.6f), V(25f, 20.6f), V(31.4f, 20.6f) }, 6f, label: "chờ lính quảng trường"),
            new Go(V(19.5f, 20.6f), sneak: true),
            new Go(V(31.4f, 20.6f), sneak: true, label: "băng qua lối giữa hai dãy sạp"),
            new Go(V(37.6f, 20.1f), label: "tới phố trước tiệm cầm đồ"),
            new Go(V(41.5f, 20.3f), label: "tới cửa tiệm"),
            new Interact(label: "vào tiệm (E)"),
            // Inside the pawnshop (laid out 30 tiles east of the map).
            new Go(V(69.4f, 17.6f)),
            new Go(V(69.2f, 21.8f), label: "nép vào góc trong quầy"),
            ThrowItem("tin_can", V(69.6f, 17.4f), "ném lon ra sàn tiệm"),
            new WaitObjective("pawnshop_owner_distracted", "chủ tiệm rời quầy"),
            new WaitFor(OwnerAtNoise, "chờ chủ tiệm tới chỗ lon", 10f),
            new Go(V(71.8f, 21.8f), label: "vào sau quầy"),
            new Interact("pawnshop_safe_key_found", "lấy chìa khóa két"),
            new Go(V(72f, 23f)),
            new Go(V(72f, 27.6f), label: "qua cửa trong vào kho"),
            new Go(V(72f, 32.1f), label: "tới két"),
            new Interact("cipher_note_found", "mở két lấy tờ mật mã"),
            new Mark("after-cipher"),
            new Go(V(72f, 23f), label: "quay lại tiệm"),
            new Go(V(71.5f, 17.4f)),
            new Go(V(71.5f, 16.7f), label: "tới cửa tiệm"),
            new Interact(label: "ra phố (E)"),
            new Go(V(37.6f, 20.1f), label: "ra cửa tiệm"),
            new WaitClear(new[] { V(31.4f, 20.6f), V(24f, 20.6f), V(24f, 23.6f) }, 6f, label: "chờ lính quảng trường"),
            new Go(V(31.4f, 20.6f), sneak: true),
            // Lính quảng trường đi đủ tuyến 17.6↔23.9: đợi lính đi xuống rồi qua khe sạp sau lưng lính.
            new WaitFor(() => Heading("Square Patrol", 0f, -1f, maxY: 22.6f), "chờ lính quảng trường đi xuống", 20f),
            new Go(V(26f, 20.6f)),
            new Go(V(24f, 20.6f), sneak: true, label: "theo lối giữa hai dãy sạp"),
            new Go(V(24f, 23.6f), sneak: true, label: "tới lối lên cống"),
            // Dải duy nhất trong hẻm nằm ngoài tầm cả lính quảng trường lẫn lính gác cống (đo bằng raycast tầm nhìn).
            new Go(V(23.7f, 28.5f), sneak: true, label: "nấp trong hẻm lên cống"),
            // Lính gác cống đi đủ tuyến 21.4↔26.2 ngay trước nắp: lên ngay khi lính vừa quay sang đông,
            // mở nắp (phía nam nắp) sau lưng lính trước khi lính tới đầu đông quay lại.
            new WaitFor(() => Heading("Sewer Watch", 1f, 0f, maxX: 22f), "chờ lính gác cống vừa quay sang đông", 20f),
            new Go(V(24.1f, 31.7f), sneak: true, label: "tới nắp cống"),
            new Interact("city_transition_opened", "mở nắp cống và chui xuống")
        };
        /// <summary>Level 7 back-door route: laundry yard → trash alley → abandoned house → back alley into the store,
        /// pawnshop through the inner door, then out the shop front → square → manhole.</summary>
        public static List<Step> Level07BackDoor() => new List<Step>
        {
            new Go(V(6.9f, 9.3f), label: "tới hẻm lên sân phơi"),
            new Go(V(6.9f, 15.6f), sneak: true),
            new WaitClear(V(6.8f, 20.8f), 5f, label: "chờ lính sân phơi quay đi"),
            new Go(V(6.8f, 20.8f), sneak: true, label: "tới dây phơi"),
            new Interact("civilian_clothes_found", "lấy quần áo thường"),
            new Go(V(3.6f, 17.9f), label: "tới lon thiếc"),
            new Interact(label: "nhặt lon thiếc"),
            new Go(V(6.9f, 15.6f), sneak: true, label: "quay về bãi xe"),
            new Go(V(11.4f, 5.9f)),
            new Go(V(17.4f, 5.9f), label: "qua hẻm sang hẻm rác"),
            new WaitClear(new[] { V(19.5f, 5.9f), V(23f, 5.9f), V(27.5f, 5.9f) }, 6f, label: "chờ lính hẻm rác quay đi"),
            new Go(V(27.6f, 5.9f), sneak: true, label: "lén qua hẻm rác"),
            new Go(V(35.6f, 5.9f), label: "tới nhà hoang"),
            new Go(V(45.4f, 5.9f), label: "băng qua nhà hoang"),
            new Go(V(47.5f, 6f)),
            new Go(V(47.5f, 30.6f), label: "đi hẻm sau tới kho"),
            new Go(V(47.5f, 31.3f), label: "tới cửa sau"),
            new Interact(label: "vào kho bằng cửa sau (E)"),
            // Inside the pawnshop (laid out 30 tiles east of the map).
            new Go(V(74.4f, 30.8f), label: "vào kho"),
            new Go(V(72f, 28.6f)),
            new Go(V(72f, 23f), label: "qua cửa trong vào tiệm"),
            new Go(V(69.2f, 22.8f), label: "lách sau lưng chủ tiệm"),
            new Go(V(69.2f, 21.8f)),
            ThrowItem("tin_can", V(69.6f, 17.4f), "ném lon ra sàn tiệm"),
            new WaitObjective("pawnshop_owner_distracted", "chủ tiệm rời quầy"),
            new WaitFor(OwnerAtNoise, "chờ chủ tiệm tới chỗ lon", 10f),
            new Go(V(71.8f, 21.8f), label: "vào sau quầy"),
            new Interact("pawnshop_safe_key_found", "lấy chìa khóa két"),
            new Go(V(72f, 23f)),
            new Go(V(72f, 28.6f), label: "quay lại kho"),
            new Go(V(72f, 32.1f), label: "tới két"),
            new Interact("cipher_note_found", "mở két lấy tờ mật mã"),
            new Mark("after-cipher"),
            new Go(V(72f, 23f), label: "ra qua tiệm"),
            new Go(V(71.5f, 17.4f)),
            new Go(V(71.5f, 16.7f), label: "tới cửa tiệm"),
            new Interact(label: "ra phố (E)"),
            new Go(V(37.6f, 20.1f), label: "ra cửa tiệm"),
            new WaitClear(new[] { V(31.4f, 20.6f), V(24f, 20.6f), V(24f, 23.6f) }, 6f, label: "chờ lính quảng trường"),
            new Go(V(31.4f, 20.6f), sneak: true),
            // Lính quảng trường đi đủ tuyến 17.6↔23.9: đợi lính đi xuống rồi qua khe sạp sau lưng lính.
            new WaitFor(() => Heading("Square Patrol", 0f, -1f, maxY: 22.6f), "chờ lính quảng trường đi xuống", 20f),
            new Go(V(26f, 20.6f)),
            new Go(V(24f, 20.6f), sneak: true, label: "theo lối giữa hai dãy sạp"),
            new Go(V(24f, 23.6f), sneak: true, label: "tới lối lên cống"),
            // Dải duy nhất trong hẻm nằm ngoài tầm cả lính quảng trường lẫn lính gác cống (đo bằng raycast tầm nhìn).
            new Go(V(23.7f, 28.5f), sneak: true, label: "nấp trong hẻm lên cống"),
            // Lính gác cống đi đủ tuyến 21.4↔26.2 ngay trước nắp: lên ngay khi lính vừa quay sang đông,
            // mở nắp (phía nam nắp) sau lưng lính trước khi lính tới đầu đông quay lại.
            new WaitFor(() => Heading("Sewer Watch", 1f, 0f, maxX: 22f), "chờ lính gác cống vừa quay sang đông", 20f),
            new Go(V(24.1f, 31.7f), sneak: true, label: "tới nắp cống"),
            new Interact("city_transition_opened", "mở nắp cống và chui xuống")
        };

        /// <summary>Level 8: ● → ▲ → ■, chest key, chest, manhole. With <paramref name="wrongValve"/> it first turns ■ out of
        /// order to exercise the reset (the clank draws the pump-room guard, so stealth runs skip it).</summary>
        public static List<Step> Level08() => Level08(wrongValve: true);

        public static List<Step> Level08(bool wrongValve)
        {
            var route = new List<Step>
            {
                CarriedItem("cipher_note"),
                new Go(V(11.6f, 4.6f), label: "ra ống sang phòng bơm"),
                new Go(V(17.4f, 4.6f)),
                new WaitFor(() => Heading("Pump Room Patrol", 1f, 0f, minX: 22f, maxX: 24.5f), "chờ lính phòng bơm đi về phía đông"),
            };
            if (wrongValve)
                route.AddRange(new Step[]
                {
                    new Go(V(25.5f, 8.4f), label: "tới van ■"),
                    new Interact(label: "thử gạt van ■ sai thứ tự"),
                    new Wait(0.6f, "nghe tiếng van khoá lại"),
                });
            route.AddRange(new Step[]
            {
                new Go(V(22.9f, 8.8f), label: "tới ống lên ngã ba"),
                new WaitFor(() => Heading("Junction Patrol", -1f, 0f, maxX: 22f, maxY: 16f), "chờ lính ngã ba vừa đi qua miệng ống", 40f),
                new Go(V(22.9f, 13.6f)),
                new Go(V(30.6f, 16.9f), label: "băng qua nửa nam ngã ba"),
                new Go(V(36.6f, 16.9f), label: "qua ống sang kênh đông"),
                new Go(V(39.5f, 19.6f)),
                new Go(V(39.5f, 23.4f), label: "tới van ●"),
                new Interact("valve_a_opened", "gạt van ●"),
                new Go(V(35.4f, 16.9f), label: "quay lại ống ngã ba"),
                new WaitFor(() => Heading("Junction Patrol", -1f, 0f, maxX: 25f, maxY: 16f), "chờ lính ngã ba đi về phía tây", 40f),
                new Go(V(27.9f, 17f), label: "tới cầu đông"),
                new Go(V(27.9f, 20.6f), label: "qua cầu lên nửa bắc"),
                new Go(V(25.5f, 22.6f), label: "men bóng tối dưới ống cống"),
                new Go(V(19f, 22.6f)),
                new Go(V(18f, 21.9f)),
                new Go(V(12.5f, 21.9f), label: "qua ống sang kênh tây"),
                new WaitFor(() => Heading("West Channel Patrol", 1f, 0f), "chờ lính kênh tây quay về phía đông", 40f),
                new Go(V(9f, 21.9f)),
                new Go(V(7.6f, 19.6f), sneak: true),
                new Go(V(6.4f, 18.9f), sneak: true, label: "qua cầu lưới vào bóng tối"),
                new Go(V(4.5f, 20.6f), sneak: true),
                new Go(V(3.5f, 24.4f), sneak: true, label: "tới van ▲"),
                new Interact("valve_b_opened", "gạt van ▲"),
                new Go(V(5.4f, 14.6f), sneak: true, label: "xuống bờ tây"),
                new Go(V(5.5f, 9f), label: "về lối vào"),
                new Go(V(11.6f, 4.6f)),
                new Go(V(17.4f, 4.6f), label: "sang phòng bơm"),
                new WaitFor(() => Heading("Pump Room Patrol", 1f, 0f, minX: 22f, maxX: 24.5f), "chờ lính phòng bơm đi về phía đông"),
                new Go(V(22.9f, 8.8f), label: "nép góc bắc phòng bơm"),
                new WaitFor(() => Heading("Pump Room Patrol", 1f, 0f, minX: 24f), "chờ lính phòng bơm đi qua dưới van"),
                new Go(V(25.5f, 8.4f), label: "tới van ■"),
                new Interact("valve_c_opened", "gạt van ■"),
                new WaitFor(() => Heading("Pump Room Patrol", -1f, 0f, maxX: 24f), "chờ lính phòng bơm rời miệng ống phụ"),
                new Go(V(27.6f, 4.6f), label: "vào ống phụ"),
                new Go(V(36.6f, 4.4f), label: "sang phòng bảo trì"),
                new Go(V(38f, 4f)),
                new Go(V(44.4f, 4f), sneak: true, label: "men tường nam phòng bảo trì"),
                new Go(V(44.4f, 5.7f), sneak: true, label: "tới kệ chìa khóa trong bóng tối"),
                new Interact("pickaxe_found", "lấy cuốc chim"),
                new Go(V(44.3f, 4f), sneak: true, label: "lùi về tường nam"),
                new Go(V(40f, 4f), sneak: true, label: "men tường nam về ống phụ"),
                new Go(V(37.6f, 4f)),
                new Go(V(30f, 4.5f), label: "quay lại ống phụ"),
                new WaitFor(() => Heading("Pump Room Patrol", -1f, 0f, minX: 24.5f, maxX: 26f), "chờ lính phòng bơm đi về phía tây"),
                new Go(V(27.4f, 7.6f), label: "lên góc bắc phòng bơm"),
                new Go(V(22.9f, 8.6f), label: "băng qua phòng bơm tới ống ngã ba"),
                new WaitFor(() => Heading("Junction Patrol", -1f, 0f, maxX: 22f, maxY: 16f), "chờ lính ngã ba vừa đi qua miệng ống", 40f),
                new Go(V(22.9f, 13.6f)),
                new Go(V(27.9f, 17f), label: "tới cầu đông"),
                new Go(V(27.9f, 20.6f), label: "qua cầu lên nửa bắc"),
                new Go(V(25f, 23.2f), label: "tới cống tròn đã ngừng nước"),
                new Interact("pipe_door_opened", "mở song cống tròn"),
                new Go(V(25f, 24.6f), label: "chui vào cống tròn"),
                new Go(V(25f, 28f), label: "đi trong đường cống"),
                new Go(V(15f, 28f)),
                new Go(V(15f, 34f)),
                new Go(V(20.5f, 34f), label: "vào phòng đất"),
                new Go(V(24.5f, 34f), label: "tới mảnh đất nứt"),
                new Interact("buried_chest_dug", "cuốc đất đào hòm"),
                new Interact("market_exit_key_found", "mở hòm lấy chìa ống xả"),
                new Mark("after-chest"),
                new Go(V(28.4f, 32.9f)),
                new Go(V(36.6f, 32.9f), label: "qua ống sang lối lên chợ"),
                new Go(V(38f, 32.6f), sneak: true, label: "vào bóng tối sát tường bắc"),
                new Go(V(41.5f, 32.6f), sneak: true, label: "tới ống xả"),
                new Interact("sewer_exit_opened", "mở khoá song ống xả lên chợ")
            });
            return route;
        }

        /// <summary>True when the named guard patrols (not chasing) along the given heading inside the optional bounds;
        /// missing (ghost mode) counts as true.</summary>
        private static bool Heading(string guard, float dx, float dy, float minX = float.MinValue, float maxX = float.MaxValue,
            float minY = float.MinValue, float maxY = float.MaxValue)
        {
            var g = FindGuard(guard);
            if (g == null) return true;
            var p = (Vector2)g.transform.position;
            return g.State == Gameplay.GuardState.Patrol && Vector2.Dot(g.Forward, new Vector2(dx, dy)) > 0.7f &&
                   p.x >= minX && p.x <= maxX && p.y >= minY && p.y <= maxY;
        }

        private static bool Near(string guard, Vector2 point, float radius)
        {
            var g = FindGuard(guard);
            return g == null || Vector2.Distance(g.transform.position, point) <= radius;
        }

        /// <summary>Level 9 front door: breaker in the power alley (clear of the dog), a firecracker from the stalls pulls the
        /// square patrol and the strollers to the far corner, in through the station house door (E) to the records room, then the
        /// long way out past the car park to the harbor gate.</summary>
        public static List<Step> Level09() => new List<Step>
        {
            CarriedOutfit("civilian"),
            new Go(V(10.5f, 4.9f), label: "ra hẻm sang hẻm điện"),
            new Go(V(16.2f, 4.9f)),
            new Go(V(17.4f, 5.5f), sneak: true, label: "tới sạp thịt"),
            // Sạp thịt chỉ cho lấy khi đi lén: giữ lén trong lúc bấm E (Interact thường thả hết phím).
            new Do(p => { p.Steer(Vector2.zero, true); p.PressInteract(); }, "lén lấy thịt"),
            new Go(V(17.4f, 5.3f), sneak: true),
            new Go(V(21.0f, 5.6f)),
            // Chó hẻm điện tuần tra 27↔39 ngay trước cửa trạm và giờ nhìn thấy Rook: chỉ ra vào cửa khi chó đã đi xa về phía đông.
            new WaitFor(() => DogHeadingEastPast("Alley Dog", 31f), "chờ chó hẻm điện đi xa về phía đông", 40f),
            new Go(V(26.5f, 5.6f), label: "tới cửa trạm điện"),
            new Go(V(26.5f, 6.3f)),
            new Interact(label: "vào trạm điện (E)"),
            new Go(V(93.5f, 8.4f), label: "tới cầu dao trên tường"),
            new Interact("market_cameras_disabled", "ngắt cầu dao camera"),
            new Go(V(93.5f, 4.2f)),
            new Go(V(93.5f, 3.5f), label: "tới cửa trạm điện"),
            new WaitFor(() => DogHeadingEastPast("Alley Dog", 31f), "chờ chó hẻm điện đi xa rồi mới ra", 40f),
            new Interact(label: "ra hẻm (E)"),
            // Chó bám mùi từ cửa trạm: ném thịt ra xa hơn 5 m khỏi vệt mùi; chó ăn 8 s, quay lại thì mùi ở cửa đã hết (12 s).
            ThrowItem("meat", V(32.2f, 5.3f), "ném thịt dụ chó hẻm điện"),
            new Go(V(21.0f, 5.6f)),
            new Go(V(16.2f, 4.9f), label: "quay về lối lên"),
            new Go(V(5.5f, 4.9f)),
            new Go(V(5.5f, 12.6f), label: "lên hẻm sang dãy sạp"),
            new Go(V(6.6f, 12.6f)),
            // Lính chỉ đi 18.5↔20: qua khe tường lúc lính sắp quay lên, lên khỏi nón nhìn trước khi lính quay xuống.
            new WaitFor(() => Heading("Stalls Watch", 0f, -1f, maxY: 19.2f), "chờ lính dãy sạp sắp quay lên", 20f),
            new Go(V(6.6f, 15.4f)),
            new Go(V(7f, 18.8f), label: "vào lối giữa hai dãy sạp"),
            new Go(V(12.5f, 19f), label: "tới pháo"),
            new Interact(label: "nhặt pháo"),
            new Go(V(16.5f, 19.5f), label: "vào hẻm sang quảng trường"),
            // Lính đi vòng quảng trường: bám sau lưng khi lính vừa đi sang đông ở mép nam.
            new WaitFor(() => Heading("Square Patrol", 1f, 0f, maxX: 24.5f, maxY: 18f), "chờ lính quảng trường đi sang đông ở mép nam", 30f),
            new Go(V(19.6f, 16.2f), label: "xuống góc tây nam quảng trường"),
            ThrowItem("firecracker", V(20.5f, 22f), "ném pháo về góc tây bắc, kéo lính và đám đông"),
            new Go(V(32.8f, 16.2f)),
            new Go(V(33.6f, 19.7f), label: "vào hẻm sang sân trước đồn"),
            new Go(V(38.6f, 19.4f)),
            new Go(V(42.5f, 19.4f), label: "tới cửa đồn"),
            new Go(V(42.5f, 20.3f)),
            new Interact(label: "vào đồn (E)"),
            new Go(V(74.9f, 17.3f), label: "vòng phía đông đồn"),
            // Lính trực bàn quay giữa bàn và tường, nhìn tới x≈75.5: đi theo x=76, ngoài nón nhìn.
            new Go(V(76f, 18.5f)),
            new Go(V(76f, 20.9f)),
            new Go(V(76.6f, 20.9f), label: "băng qua đồn"),
            new Go(V(78.6f, 20.9f), label: "vào phòng hồ sơ"),
            new Go(V(79.75f, 21.7f), label: "tới bàn hồ sơ"),
            new Interact("port_pass_found", "lấy thẻ cảng"),
            new Mark("after-pass"),
            new Go(V(76.6f, 20.9f), label: "ra lại đồn"),
            new Go(V(76f, 20.9f)),
            new Go(V(76f, 18.5f)),
            new Go(V(74.9f, 17.3f)),
            new Go(V(72.5f, 16.5f), label: "tới cửa đồn"),
            new Interact(label: "ra phố (E)"),
            new Go(V(42.5f, 19.4f), label: "ra sân trước đồn"),
            new Go(V(38.6f, 19.6f)),
            new Go(V(37f, 19.9f), label: "nấp trong hẻm cửa trước"),
            new WaitFor(() => Heading("Square Patrol", 0f, -1f, maxX: 23.5f, minY: 18.5f), "chờ lính quảng trường đi xuống mép tây", 40f),
            new Go(V(34.2f, 19.9f)),
            new Go(V(33.2f, 21.5f), label: "men mép đông quảng trường"),
            new Go(V(33.1f, 24.1f)),
            new Go(V(25.5f, 24.4f), label: "băng dải bắc quảng trường"),
            new Go(V(25.5f, 26.5f), label: "tới lối lên bãi xe"),
            new Go(V(25.5f, 33.5f), label: "lên bãi đỗ xe"),
            new Go(V(31f, 35.5f), label: "băng qua bãi xe tối"),
            new Go(V(33.5f, 35.5f), label: "vào hẻm sang cổng cảng"),
            new WaitFor(() => Heading("Gate Watch", 1f, 0f, minX: 40.5f, maxX: 42.5f), "chờ lính gác cổng đi về phía đông", 40f),
            new Go(V(40f, 36.6f)),
            new Go(V(44.5f, 38.6f), label: "tới đường ra cảng"),
            new Go(V(44.5f, 46f), label: "theo đường thẳng giữa rừng"),
            new Go(V(44.5f, 53.3f), label: "tới cổng"),
            new Interact("harbor_gate_opened", "quẹt thẻ mở cổng")
        };
        /// <summary>Level 10: swipe the pass at the gate, fetch the pickaxe from the courier office, work the crane to hoist the container off yard B's mouth, dig up
        /// the boat key, take the pier gate key from the police post desk, open the pier gate (alarm) and run the pier.</summary>
        public static List<Step> Level10() => new List<Step>
        {
            CarriedItem("port_pass"),
            new Go(V(12f, 4.9f), label: "theo đường vào cảng"),
            new Go(V(17.5f, 4.9f)),
            new Go(V(23f, 7f), label: "tới cổng"),
            new Interact("harbor_access_opened", "quẹt thẻ mở cổng"),
            new Go(V(22.9f, 13.5f), label: "qua cổng vào bãi A"),
            new Go(V(21f, 18.5f)),
            new Go(V(16.2f, 19.6f), label: "tới lối sang văn phòng ký gửi"),
            new Go(V(10.5f, 19.6f)),
            new Go(V(3.4f, 24f), label: "tới cuốc chim dựng cạnh container"),
            new Interact("pickaxe_found", "lấy cuốc chim"),
            new Go(V(10.5f, 19.6f), label: "quay ra bãi A"),
            new Go(V(16.2f, 19.6f)),
            new Go(V(20.5f, 18.6f)),
            new Go(V(25f, 18.6f)),
            new Go(V(30.5f, 14.6f), label: "tới lối xuống cần cẩu"),
            new Go(V(30.5f, 8.4f)),
            new Go(V(34.5f, 8.4f), label: "tới hộp điều khiển cần cẩu trên tường"),
            new Interact("container_route_opened", "nhấc container chặn lối"),
            new Go(V(30.5f, 9f), label: "quay lên bãi A"),
            new Go(V(30.5f, 15f)),
            new Go(V(32.5f, 19.6f)),
            new Go(V(40f, 19.6f), label: "chui dưới container treo vào bãi B"),
            new Go(V(48.5f, 21.2f), label: "tới đất nứt"),
            new Interact("boat_key_found", "cuốc đất lấy gói hàng"),
            new Go(V(40f, 19.6f), label: "quay ra bãi A"),
            new Go(V(32.5f, 19.6f)),
            new Go(V(25f, 21.5f)),
            new Go(V(22.9f, 24.5f)),
            new Go(V(22.9f, 30.5f), label: "lên nhà kho"),
            new Go(V(21f, 31.6f)),
            new Go(V(16.4f, 31.6f)),
            new Go(V(15.5f, 33.5f), label: "sang đồn cảnh sát"),
            new Go(V(10.5f, 33.5f)),
            new Go(V(6.9f, 34.8f), label: "tới bàn làm việc"),
            new Interact("pier_gate_key_found", "lấy chìa khoá cổng cầu tàu"),
            new Go(V(10.5f, 33.5f), label: "quay ra"),
            new Go(V(15.5f, 33.5f)),
            new Go(V(16.4f, 31.6f)),
            new Go(V(29f, 31.6f), label: "băng qua nhà kho"),
            new Go(V(31f, 33.5f)),
            new Go(V(35.2f, 33.5f), label: "tới cổng cầu tàu"),
            new Interact("pier_gate_opened", "mở cổng cầu tàu"),
            new Mark("after-pier-gate"),
            new Go(V(40f, 33.5f), label: "chạy dọc cầu tàu", sprint: true),
            new Go(V(58.5f, 35.3f), label: "tới ca nô", sprint: true),
            new Interact("boat_escape_started", "mở khoá ca nô")
        };
        /// <summary>Level 10 stealth: the dark west corner of yard A into the courier office for the pickaxe, the south shadow lane to the crane, under the hoisted container to dig up the
        /// key, the north shadow lane to the warehouse, its dark south wall to the police post, a sneak to the desk, back
        /// past the door guard to the pier gate, then the alarm run with an energy drink along the shaded quay.</summary>
        public static List<Step> Level10Stealth() => new List<Step>
        {
            CarriedItem("port_pass"),
            new Go(V(12f, 4.9f), label: "theo đường vào cảng"),
            new Go(V(17.5f, 4.9f)),
            new Go(V(23f, 7f), label: "tới cổng"),
            new Interact("harbor_access_opened", "quẹt thẻ mở cổng"),
            new Go(V(22.9f, 13.5f), label: "qua cổng, chờ ở miệng bãi A"),
            new WaitFor(() => Heading("Yard West Patrol", 0f, 1f, minY: 20.5f, maxY: 23f), "chờ lính cột tây đi lên", 30f),
            new Go(V(22.9f, 17.4f), label: "vào dải tối phía nam"),
            new Go(V(19.2f, 18.2f), sneak: true),
            new Go(V(17.2f, 19.6f), sneak: true, label: "vào góc tối phía tây"),
            new Go(V(14.5f, 19.6f), sneak: true),
            // Footsteps carry 3 m: sneak until well clear of the west patrol's column (x 16.5), both ways.
            new Go(V(12.5f, 19.6f), sneak: true, label: "vào văn phòng ký gửi"),
            new Go(V(10.5f, 19.6f)),
            new Go(V(3.4f, 24f), label: "tới cuốc chim dựng cạnh container"),
            new Interact("pickaxe_found", "lấy cuốc chim"),
            new Go(V(10.5f, 19.6f), label: "quay ra"),
            new Go(V(12.5f, 19.6f)),
            new Go(V(14.5f, 19.6f), sneak: true),
            new WaitFor(() => Heading("Yard West Patrol", 0f, 1f, minY: 20.5f, maxY: 23f), "chờ lính cột tây đi lên", 30f),
            new Go(V(17.2f, 19.6f), sneak: true),
            new Go(V(19.2f, 18.2f), sneak: true),
            new Go(V(22.9f, 17.4f), sneak: true),
            new Go(V(25f, 18.6f), label: "theo dải tối phía nam"),
            new Go(V(30.5f, 14.6f), label: "tới lối xuống cần cẩu"),
            new Go(V(30.5f, 8.4f)),
            new Go(V(34.5f, 8.4f), label: "tới hộp điều khiển cần cẩu trên tường"),
            new Interact("container_route_opened", "nhấc container chặn lối"),
            new Go(V(30.5f, 9f), label: "quay lên bãi A"),
            new Go(V(30.5f, 15f)),
            new Go(V(32.5f, 19.6f)),
            new Go(V(40f, 19.6f), label: "chui dưới container treo vào bãi B"),
            new Go(V(51f, 15.6f), label: "tới nước tăng lực"),
            new Interact(label: "nhặt nước tăng lực"),
            new Go(V(48.5f, 21.2f), label: "tới đất nứt"),
            new Interact("boat_key_found", "cuốc đất lấy gói hàng"),
            new Go(V(40f, 19.6f), label: "quay ra bãi A"),
            new Go(V(32.5f, 19.6f)),
            new Go(V(30f, 18.6f)),
            new Go(V(20.5f, 18.6f), label: "theo dải tối phía nam"),
            new Go(V(20.5f, 23.4f), label: "lên dải tối phía bắc"),
            new Go(V(22.9f, 23.4f)),
            new WaitFor(() => Heading("Yard North Patrol", 1f, 0f, minX: 27f), "chờ lính dải bắc đi về phía đông", 20f),
            new Go(V(22.9f, 27f), label: "lên lối sang nhà kho"),
            new Go(V(22.9f, 30.6f)),
            // The warehouse is dark (1.5 m sight): sneak along its south wall, under the west aisle patrol's beat.
            new Go(V(21f, 31.6f), sneak: true, label: "sát tường nam nhà kho"),
            new Go(V(16.4f, 31.6f), sneak: true),
            new Go(V(15.5f, 33.5f), sneak: true, label: "sang đồn cảnh sát"),
            new Go(V(10.5f, 33.5f)),
            new WaitFor(() => Heading("Police Post Guard", 0f, 1f, maxY: 33.5f), "chờ lính đồn đi lên", 20f),
            new Go(V(6.9f, 34.8f), sneak: true, label: "rón rén tới bàn làm việc"),
            new Interact("pier_gate_key_found", "lấy chìa khoá cổng cầu tàu"),
            new Go(V(10.5f, 33.5f), sneak: true, label: "rón rén ra"),
            new Go(V(15.5f, 33.5f), sneak: true),
            new Go(V(16.4f, 31.6f), sneak: true),
            new Go(V(29f, 31.6f), sneak: true, label: "sát tường nam nhà kho"),
            new Go(V(31f, 33.2f), sneak: true, label: "qua cửa kho, sát tường nam"),
            new Go(V(35.2f, 33.5f), label: "tới cổng cầu tàu"),
            new Interact("pier_gate_opened", "mở cổng cầu tàu"),
            new Mark("after-pier-gate"),
            ThrowItem("energy_drink", V(35.2f, 33.5f), "uống nước tăng lực"),
            new Go(V(37.5f, 35.5f), label: "ra mép nước tối", sprint: true),
            new Go(V(58.5f, 35.5f), label: "tới ca nô", sprint: true),
            new Interact("boat_escape_started", "mở khoá ca nô")
        };
    }
}
