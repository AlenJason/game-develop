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
            new Wait(0.8f, "chờ cạy xong"),
            new Go(V(9.6f, 7.6f), label: "bò qua ống gió"),
            new Go(V(10.5f, 4.5f), sneak: true, label: "xuống lối tối"),
            new Go(V(17.5f, 4.5f), sneak: true, label: "đi lén trong bóng tối"),
            new Go(V(17.4f, 5.3f), sneak: true, label: "nấp trong bóng tối gần hành lang"),
            new WaitClear(new[] { V(19.5f, 8f), V(23f, 10.5f) }, 7f, label: "chờ lính hành lang và văn phòng quay đi"),
            new Go(V(21.5f, 8.2f), sneak: true, label: "băng qua hành lang"),
            new Go(V(22.6f, 9.8f), sneak: true, label: "tới cửa văn phòng"),
            new Go(V(26.5f, 15.5f), sneak: true, label: "lẻn vào văn phòng"),
            new Go(V(29.2f, 15.4f), sneak: true, label: "tới bàn cai ngục"),
            new Interact("find-keycard", "lấy thẻ từ"),
            new WaitClear(V(33f, 13.5f), 4f, label: "chờ đường ra trống"),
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
            new Go(V(10f, 17.5f), label: "rời phòng kỹ thuật"),
            new WaitClear(V(9f, 12f), 6.5f, label: "chờ lính nhà ăn đi xa"),
            new Go(V(8.6f, 12.4f), label: "xuống nhà ăn"),
            new Go(V(3.2f, 9f), label: "men tường tây"),
            new Go(V(3.2f, 3.2f)),
            new Go(V(17.2f, 3.2f), label: "men tường nam"),
            new Go(V(18.8f, 7.3f), sneak: true, label: "sang phòng giặt"),
            new Go(V(22.5f, 7.6f), sneak: true),
            new WaitClear(new[] { V(27f, 5.2f), V(23.5f, 7f) }, 6f, label: "chờ lính phòng giặt sang phía bắc"),
            new Go(V(26.6f, 5.8f), label: "tới chìa khóa hòm"),
            new Interact("laundry_chest_key_found", "nhặt chìa khóa hòm"),
            new Go(V(22.5f, 7.6f), label: "quay lại nhà ăn"),
            new Go(V(18.8f, 7.3f), sneak: true),
            new Go(V(17.2f, 3.4f), sneak: true),
            new Go(V(14.5f, 7.3f), sneak: true, label: "tới hòm vừa lộ ra"),
            new Interact("yard_gate_key_found", "mở hòm lấy chìa cổng sân"),
            new Go(V(17.2f, 3.4f), sneak: true),
            new Go(V(18.8f, 7.3f), sneak: true),
            new Go(V(22.5f, 9.5f), sneak: true),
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
            new Go(V(42.2f, 10.5f), sneak: true, label: "rời nhà máy"),
            new WaitClear(new[] { V(33f, 12.5f), V(29f, 12.5f), V(38f, 12.5f) }, 6f, label: "chờ lính sân đi xuống phía nam"),
            new Go(V(28.2f, 13.3f), sneak: true, label: "nấp sau hàng rào"),
            new WaitClear(new[] { V(30.5f, 16.5f), V(37.6f, 16.5f) }, 9f, label: "chờ lính tuần ngoài rào đi xa"),
            new Go(V(30.5f, 13.3f), label: "tới chỗ rào yếu"),
            new Interact("fence_cut", "cắt hàng rào"),
            new Go(V(30.5f, 15.6f), label: "chui qua lỗ rào"),
            new Go(V(37.6f, 16.2f), label: "tới đống thùng"),
            new Interact("wall_climbed", "trèo tường")
        };

        public static List<Step> Level04() => new List<Step>();
        public static List<Step> Level05() => new List<Step>();
        public static List<Step> Level06() => new List<Step>();
    }
}
