# Spec: Màn 9 – đường thẳng xuyên rừng ra cổng cảng, rào thép gai hai bên cổng

Góp ý duyệt Màn 9: để tới cổng cảng phải đi hết **một con đường thẳng dài, hai bên là rừng cây** như switch scene;
cổng ở giữa, hai bên cổng là **hàng rào thép cao có dây thép gai** nối vào cột cổng; nền dưới cây là **đất**.
Mockup đã duyệt: `Docs/_specs/art-style/harbor_fence_preview.png`.

## Phân tích art style

Theo `harbor_gate_00..03` (Tools/kitbash_city_props.py) để rào và cổng là một bộ:

- Viền tối 1 px (16,18,28); ramp thép xanh-xám 6 bậc (26,30,40) → (128,142,152); chân bê tông tối (40,40,46);
  vàng-đen sọc cảnh báo; sáng trên-trái (mép trái cột sáng, mép phải tối); alpha 0/255.
- Cổng cao ~2.4 ô, chân ở hàng pixel 90 của canvas 96 (pivot y 6/96), cuộn dây thép gai trên đỉnh.
- Cây: `broadleaf_tree` của switch scene (Forest), xếp so le dày như `Switch0607SceneBuilder.PlaceTrees`
  (bước 1.5 × 1.15 ô, lệch nhẹ để không thành lưới, gốc cách mép đường ≥ 0.55 ô).

## Sprite (`Tools/draw_harbor_fence.py` → City/Props)

| Sprite | Mô tả |
|---|---|
| `harbor_fence_0/1` | Ô rào 32 × 96: lưới mắt cáo thủng (thấy nền sau), ray trên/dưới, cột mảnh, tay vươn + 3 sợi thép gai + cuộn dây dao cạo, chân bê tông |
| `harbor_fence_post` | Cột lớn rộng như cột cổng, sọc cảnh báo, lưới liền hai bên — đầu hàng rào và mỗi ~5 ô |
| `harbor_fence_gate_l/_r` | Ô sát cổng, vươn thêm 5 px vào khe cạnh cột cổng, kẹp thép bắt lưới + dây gai vào cột cổng |

## Bố cục

| Thay đổi | Chi tiết |
|---|---|
| R7 | Giữ nguyên ô (38..48, 33..39), đổi nhãn thành **BÃI CẢNG** (sân trước đường ra cảng); lính gác vẫn đi tuần ở đây |
| C12 | Hành lang mới (43..45, 40..41) qua khe sẵn có giữa hai nhà mép bắc R7 |
| R10 | Room mới **"CỔNG CẢNG"** (43..45, 42..55): đường nhựa thẳng 3 ô (bằng bề ngang cổng), vạch giữa, không lề |
| Cổng | Dời tới cuối R10, chân y 54, tâm x 44.5; đèn báo động + 2 đèn hai bên cổng; dải cảnh báo trước cổng |
| Rào | Cùng chân y 54, mỗi ô một sprite từ mép tây (x 0) tới mép đông (x 55); ô sát cổng là `gate_l/_r` |
| Rừng | Cây kín từ mép map tới mép đường, y 40.6..53, bỏ cây đè lên nhà; tường dọc đường + sau cổng là tường vô hình |
| Nền | Đất (blend `dirt`) dưới toàn bộ rừng y 40..54 ngoài ô đi được; sau cổng (y ≥ 55) là xi măng blend liền mạch (không ô vuông, không bó vỉa) |
| Biên | `Bounds` lên y 57; camera bounds lên y 58 |

## Acceptance criteria

- [x] 5 sprite rào trong `props.json`, đúng pivot, mockup đã duyệt
- [x] Đường R10 thẳng 3 ô, cổng ở cuối, rào nối liền hai bên cổng tới mép map, rừng phủ kín hai bên trên nền đất
- [x] Layout 11 room / 12 hành lang, không chồng lấn, chỉ vùng nối mới kề nhau, đi được hết từ R0
- [x] EditMode + PlayMode Màn 9 pass (Stealth/Ghost đi hết đường mở cổng)
- [ ] Ảnh overview Màn 9 đã duyệt
