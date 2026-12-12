namespace BreakoutIsle.Gameplay
{
    /// <summary>Vietnamese names shown to the player for quest items and objectives, and why a locked objective is locked.</summary>
    public static class QuestText
    {
        /// <summary>Feedback for a locked objective: its own blocked message, else the missing item, else the first
        /// objective still to do; null when nothing is missing.</summary>
        public static string BlockedReason(ObjectiveProgress progress, ObjectiveStepDefinition step)
        {
            if (progress == null || step == null) return null;
            if (!string.IsNullOrWhiteSpace(step.blockedMessage)) return step.blockedMessage;
            var item = progress.MissingItem(step);
            if (item != null) return "Cần: " + Item(item);
            var missing = progress.MissingObjectives(step);
            return missing.Count > 0 ? "Cần làm trước: " + Objective(progress.Find(missing[0])) : null;
        }

        public static string Objective(ObjectiveStepDefinition step)
        {
            switch (step.id)
            {
                case "find-spoon": return "Tìm chiếc thìa dưới gối";
                case "open-vent": return "Mở lỗ thông gió";
                case "find-keycard": return "Lấy thẻ từ bàn bảo vệ";
                case "escape": return "Dùng thẻ mở lối thoát";
                default: return string.IsNullOrWhiteSpace(step.description) ? step.id : step.description;
            }
        }

        public static string Item(string item)
        {
            switch (item)
            {
                case "spoon": return "Thìa";
                case "keycard": return "Thẻ từ";
                case "brass_key": return "Chìa đồng";
                case "wire_cutters": return "Kìm cắt";
                case "shovel": return "Xẻng";
                case "pickaxe": return "Cuốc chim";
                case "map_fragment": return "Mảnh bản đồ";
                case "cipher_note": return "Mật thư";
                case "civilian_clothes": return "Quần áo thường";
                case "stone": return "Đá";
                case "tin_can": return "Lon thiếc";
                case "glass_bottle": return "Chai thủy tinh";
                case "firecracker": return "Pháo";
                case "meat": return "Thịt";
                case "energy_drink": return "Nước tăng lực";
                case "boat_key": return "Chìa khóa thuyền";
                case "port_pass": return "Thẻ cảng";
                case "pier_gate_key": return "Chìa khóa cổng cầu tàu";
                case "laundry_chest_key": return "Chìa khóa hòm giặt";
                case "yard_gate_key": return "Chìa khóa cổng sân tù";
                case "map_fragment_a": return "Mảnh bản đồ A";
                case "map_fragment_b": return "Mảnh bản đồ B";
                case "map_fragment_c": return "Mảnh bản đồ C";
                case "bridge_key": return "Chìa khóa cầu treo";
                case "swamp_chest_key": return "Chìa khóa hòm đầm lầy";
                case "skiff_key": return "Chìa khóa xuồng";
                case "station_gate_key": return "Chìa khóa cổng trạm";
                case "pawnshop_safe_key": return "Chìa khóa két";
                case "market_exit_key": return "Chìa khóa ống xả";
                default: return item.Replace('_', ' ');
            }
        }
    }
}
