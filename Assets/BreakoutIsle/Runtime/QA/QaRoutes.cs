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
            "Level04_ForestEdge", "Level05_Swamp", "Level06_RangerStation"
        };

        public static readonly string[] InitialCheckpoints =
        {
            "cell-start", "prison-02-start", "prison-03-start", "forest-04-start", "forest-05-start", "forest-06-start"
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
                default: return new List<Step>();
            }
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        public static List<Step> Level01() => new List<Step>
        {
            new Go(V(6.5f, 7.2f), label: "đi tới gối"),
            new Interact("find-spoon", "lấy thìa dưới gối"),
            new Go(V(7.3f, 7.1f), label: "tới nắp thông gió"),
            new Interact("open-vent", "cạy lỗ thông gió"),
            new Mark("after-vent"),
            new Wait(0.8f, "chờ cạy xong"),
            new WaitClear(V(10f, 7.8f), 5f, label: "chờ lính hành lang đi xa khỏi ống gió"),
            new Go(V(9.6f, 7.6f), label: "bò qua ống gió"),
            new Go(V(10.5f, 4.5f), sneak: true, label: "xuống lối tối"),
            new Go(V(17.5f, 4.5f), sneak: true, label: "đi lén trong bóng tối"),
            new Go(V(17.4f, 5.3f), sneak: true, label: "nấp trong bóng tối gần hành lang"),
            new WaitClear(new[] { V(19.5f, 8f), V(23.5f, 10.5f), V(24.5f, 12f) }, 7f, label: "chờ lính hành lang và văn phòng quay đi"),
            new Go(V(21.5f, 8.2f), label: "băng qua hành lang"),
            new Go(V(23.5f, 9.4f), label: "tới cửa văn phòng"),
            new Go(V(23.6f, 11.6f), label: "vào văn phòng"),
            new Go(V(24.2f, 15.3f), label: "men tường tây văn phòng"),
            new Go(V(29.2f, 15.4f), sneak: true, label: "tới bàn cai ngục"),
            new Interact("find-keycard", "lấy thẻ từ"),
            new Mark("after-keycard"),
            new WaitClear(new[] { V(33f, 13.5f), V(35.5f, 13.5f), V(31f, 14.5f) }, 6f, label: "chờ lính văn phòng quay đi"),
            new Go(V(36.2f, 13.5f), label: "tới cổng khu giam"),
            new Interact("escape", "quẹt thẻ mở cổng"),
            new Go(V(38.2f, 13.5f), label: "ra khỏi khu giam")
        };

        public static List<Step> Level02() => new List<Step>
        {
            new Go(V(8.5f, 12.5f), label: "đi lên hành lang kỹ thuật"),
            new Go(V(10f, 16.5f), label: "vào phòng kỹ thuật"),
            new Go(V(5f, 20.2f), label: "tới cầu dao"),
            new Interact("power_cut", "gạt cần điện"),
            new Mark("after-power"),
            new Go(V(10f, 17.5f), label: "rời phòng kỹ thuật"),
            new WaitClear(V(9f, 12f), 6.5f, label: "chờ lính nhà ăn đi xa"),
            new Go(V(8.6f, 12.4f), label: "xuống nhà ăn"),
            new Go(V(3.2f, 9f), label: "men tường tây"),
            new Go(V(3.2f, 3.2f)),
            new Go(V(17.2f, 3.2f), label: "men tường nam"),
            new WaitClear(new[] { V(18.6f, 6.3f), V(22.5f, 6.4f), V(26.6f, 5.8f) }, 7f, timeout: 60f, label: "canh camera và lính phòng giặt"),
            new Go(V(18.6f, 6.3f), label: "lách dưới camera"),
            new Go(V(22.5f, 6.4f), label: "sang phòng giặt"),
            new Go(V(26.6f, 5.8f), label: "tới chìa khóa hòm"),
            new Interact("laundry_chest_key_found", "nhặt chìa khóa hòm"),
            new Go(V(22.5f, 7.6f), label: "quay lại nhà ăn"),
            new WaitClear(new[] { V(18.8f, 7.3f), V(17.2f, 4f) }, 5f, label: "canh camera quét đi"),
            new Go(V(18.8f, 7.3f)),
            new Go(V(17.2f, 3.4f)),
            new Go(V(14.0f, 5.75f), sneak: true, label: "tới hòm vừa lộ ra"),
            new Interact("yard_gate_key_found", "mở hòm lấy chìa cổng sân"),
            new Mark("after-chest"),
            new Go(V(17.2f, 3.4f), sneak: true),
            new WaitClear(new[] { V(18.8f, 7.3f), V(20.5f, 7.6f) }, 5f, label: "canh camera quét đi"),
            new Go(V(18.8f, 7.3f)),
            new Go(V(22.5f, 9.5f)),
            new WaitClear(new[] { V(30f, 11f), V(26f, 8f) }, 5f, label: "chờ đường tới cổng"),
            new Go(V(35.6f, 12.4f), label: "tới cổng sân"),
            new Go(V(36.6f, 13.5f), label: "đứng trước cổng"),
            new WaitClear(V(40f, 14f), 2.5f, label: "chờ lính gác sân quay đi"),
            new Interact("yard_gate_opened", "mở cổng sân tù"),
            new Go(V(41.2f, 13.5f), label: "ra sân tù")
        };

        public static List<Step> Level03() => new List<Step>
        {
            new WaitClear(V(9f, 7f), 5.5f, label: "chờ cặp lính sân đi xa"),
            new Go(V(8.2f, 7f), sneak: true, label: "tới cửa xưởng mộc"),
            new Go(V(4f, 8.6f), label: "tới bàn thợ"),
            new Interact("wirecutters_found", "lấy kìm cắt"),
            new Go(V(2.9f, 11.7f), label: "tới cầu dao tháp B"),
            new Interact("tower_power_b_off", "tắt đèn pha tháp B"),
            new Mark("after-tower-b"),
            new Go(V(6.5f, 6.8f), label: "ra cửa xưởng"),
            new WaitClear(V(12f, 4f), 6f, label: "chờ cặp lính sân"),
            new Go(V(9.5f, 2.7f), sneak: true, label: "men theo tường nam"),
            new Go(V(26f, 2.7f), sneak: true),
            new WaitClear(V(36f, 3.5f), 4.5f, label: "chờ lính phía đông"),
            new Go(V(41.5f, 2.7f), sneak: true),
            new Go(V(42.2f, 10.5f), sneak: true, label: "tới cửa nhà máy điện"),
            new WaitClear(V(46f, 11.5f), 2.4f, label: "chờ lính nhà máy quay đi"),
            new Go(V(46f, 11.8f), sneak: true, label: "tới cầu dao tháp A"),
            new Interact("tower_power_a_off", "tắt đèn pha tháp A"),
            new Mark("after-tower-a"),
            new Go(V(42.2f, 10.5f), sneak: true, label: "rời nhà máy"),
            new WaitClear(new[] { V(33f, 12.5f), V(29f, 12.5f) }, 5f, label: "chờ lính sân đi xuống phía nam"),
            new Go(V(28.2f, 13.3f), sneak: true, label: "nấp sau hàng rào"),
            new WaitClear(new[] { V(30.5f, 16.5f), V(37.6f, 16.5f) }, 9f, label: "chờ lính tuần ngoài rào đi xa"),
            new Go(V(30.5f, 13.3f), label: "tới chỗ rào yếu"),
            new Interact("fence_cut", "cắt hàng rào"),
            new Mark("after-fence"),
            new Go(V(30.5f, 15.6f), label: "chui qua lỗ rào"),
            new Go(V(37.6f, 16.2f), label: "tới đống thùng"),
            new Interact("wall_climbed", "trèo tường")
        };

        public static List<Step> Level04() => new List<Step>
        {
            new Go(V(8.5f, 6.2f), label: "vào rừng, tránh bẫy trên đường mòn"),
            new Go(V(22.8f, 5.6f), sneak: true, label: "tới mảnh bản đồ B"),
            new Go(V(23.6f, 4.2f), sneak: true),
            new Interact("map_piece_b_found", "nhặt mảnh bản đồ B"),
            new Go(V(30f, 5.6f), label: "đi về phía đông"),
            new Go(V(36.5f, 7.6f), sneak: true),
            new WaitClear(V(36.5f, 11.8f), 4.5f, label: "chờ lính tuần phía đông"),
            new Go(V(36.5f, 11.8f), sneak: true, label: "tới mảnh bản đồ C"),
            new Interact("map_piece_c_found", "nhặt mảnh bản đồ C"),
            new Go(V(36.5f, 7.6f), sneak: true, label: "quay ra khỏi khu phía đông"),
            new Go(V(17f, 5.6f), label: "băng qua bìa rừng"),
            new Go(V(4f, 8f)),
            new Go(V(3.6f, 19.5f), label: "lên phía tây bắc"),
            new Go(V(5.5f, 21f), label: "tới mảnh bản đồ A"),
            new Interact("burial_site_revealed", "nhặt mảnh A, ghép bản đồ"),
            new Mark("after-map"),
            new Go(V(7f, 18.8f), label: "đi về khu trại theo lối bắc"),
            new WaitClear(new[] { V(14f, 18.5f), V(20f, 17.5f) }, 5f, label: "chờ lính khoảng trống"),
            new Go(V(14.5f, 18.6f), sneak: true),
            new Go(V(21f, 16.8f), sneak: true),
            new WaitClear(new[] { V(26f, 16.3f), V(31.5f, 16.6f) }, 6f, label: "chờ lính trại đi xa"),
            new Go(V(31.6f, 16.6f), sneak: true, label: "tới lều lấy xẻng"),
            new Interact("shovel_found", "lấy xẻng"),
            new Go(V(21f, 16.4f), sneak: true, label: "rời trại"),
            new WaitClear(new[] { V(17f, 12.2f), V(20f, 14f) }, 6f, label: "chờ lính khoảng trống"),
            new Go(V(17.2f, 12.2f), sneak: true, label: "tới chỗ đào"),
            new Interact("buried_chest_dug", "đào hòm"),
            new Wait(0.6f, "hòm trồi lên"),
            new Interact("bridge_key_found", "mở hòm lấy chìa khóa cầu"),
            new Mark("after-chest"),
            new Go(V(21f, 16.4f), sneak: true),
            new WaitClear(new[] { V(26f, 16.3f), V(34f, 18f) }, 6f, label: "chờ lính trại"),
            new Go(V(33.4f, 16.3f), sneak: true),
            new WaitClear(new[] { V(34.5f, 23.5f), V(34f, 20f) }, 6f, label: "chờ lính bờ sông"),
            new Go(V(34.5f, 23.9f), label: "tới cổng cầu treo"),
            new Interact("bridge_exit_opened", "mở khóa cổng cầu"),
            new Go(V(34.5f, 30.6f), label: "qua cầu")
        };

        public static List<Step> Level05() => new List<Step>
        {
            new Go(V(9f, 9f), label: "vào đầm lầy"),
            new WaitClear(new[] { V(12f, 21f), V(13.5f, 23.4f) }, 6f, label: "chờ lính gác đập"),
            new Go(V(13.2f, 17f), sneak: true, label: "men mép đầm"),
            new Go(V(13.4f, 23.3f), sneak: true, label: "tới van cửa đập"),
            new Interact("dam_gate_lowered", "hạ cửa đập"),
            new Mark("after-water"),
            new Go(V(16f, 19f), label: "xuống lòng đầm đã cạn"),
            new Go(V(16f, 11f), label: "đi sâu xuống lòng đầm, xa chó"),
            new Go(V(28f, 11f), label: "băng qua lòng đầm"),
            new Go(V(32.5f, 14f), label: "lội lạch xóa mùi"),
            new Go(V(32.5f, 18.5f), label: "men theo lạch"),
            new WaitClear(new[] { V(37.8f, 19.8f), V(35f, 19.5f) }, 6f, label: "chờ lính và chó ở chòi canh"),
            new Go(V(37.8f, 19.9f), sneak: true, label: "tới chòi canh"),
            new Interact("watchtower_chest_key_found", "lấy chìa khóa hòm"),
            new Go(V(32.5f, 17f), label: "quay lại lạch nước"),
            new Go(V(22.6f, 13.8f), label: "tới hòm dưới lòng đầm"),
            new Interact("skiff_key_found", "mở hòm lấy chìa khóa xuồng"),
            new Mark("after-chest"),
            new Go(V(32.5f, 11.5f), label: "lội lạch"),
            new WaitClear(new[] { V(37f, 11.5f), V(40f, 11.4f) }, 6f, label: "chờ lính bờ hồ"),
            new Go(V(40.4f, 11.5f), sneak: true, label: "tới xuồng"),
            new Interact("skiff_exit_opened", "mở khóa xuồng, chèo đi")
        };

        public static List<Step> Level06() => new List<Step>
        {
            new Go(V(4f, 12f), label: "men bìa rừng phía tây"),
            new WaitClear(new[] { V(7f, 23.2f), V(4f, 19f) }, 3.5f, label: "chờ lính nhà máy"),
            new Go(V(4f, 19f), sneak: true),
            new Go(V(7f, 23.2f), sneak: true, label: "tới cầu dao"),
            new Interact("electric_fence_disabled", "ngắt cầu dao hàng rào điện"),
            new Mark("after-fence"),
            new Go(V(4f, 15f), label: "quay xuống"),
            new Go(V(15f, 10.2f), label: "tới hàng rào phía nam"),
            new WaitClear(new[] { V(29.5f, 10f), V(29.5f, 12.8f) }, 6f, label: "chờ lính và chó trong trạm"),
            new Go(V(29.5f, 10f), sneak: true),
            new Go(V(29.5f, 12.6f), sneak: true, label: "chui qua khe rào đã ngắt điện"),
            new Go(V(29.5f, 14.4f), sneak: true, label: "tới cửa văn phòng"),
            new WaitClear(V(30.2f, 17.4f), 4f, label: "chờ lính văn phòng quay đi"),
            new Go(V(29.5f, 16.5f), sneak: true),
            new Go(V(30.2f, 17.3f), sneak: true, label: "tới bàn"),
            new Interact("station_gate_key_found", "lấy chìa khóa cổng"),
            new Mark("after-key"),
            new Go(V(29.5f, 16.3f), sneak: true),
            new Go(V(29.5f, 14.2f), sneak: true, label: "ra khỏi văn phòng"),
            new Go(V(23.5f, 14f), sneak: true, label: "men bóng tối phía tây"),
            new Go(V(23.5f, 21.8f), sneak: true),
            new WaitClear(new[] { V(30.5f, 21.9f), V(30.5f, 25f) }, 6f, label: "chờ lính bãi xe"),
            new Go(V(30.5f, 21.9f), label: "tới cổng trạm"),
            new Interact("station_gate_opened", "mở cổng trạm"),
            new Go(V(30.5f, 24.6f), label: "vào bãi xe"),
            new Go(V(30f, 25.4f)),
            new Interact("truck_escape_started", "trốn vào thùng xe tải")
        };
    }
}
