# Spec: Ống cống luôn chảy nước, đường cống dài và phòng đào đất (Màn 8)

Góp ý người dùng 20/11 (phương án A): song chắn tròn ở cửa nam R6 thành **miệng ống cống lồi ra trên tường bắc R3**,
nước luôn chảy ra kênh R3. Khoá đủ 3 van ● → ▲ → ■ thì nước ngừng, mới mở được cửa ống. Trong ống là **đường cống dài**
lượn qua khoảng trống phía tây rồi vào **R6**, giờ là phòng trống có **mảnh đất nứt** ở phía nam. Chìa ở R5 đổi thành
**cuốc chim**; cuốc đất (E) để đào hòm lên, mở hòm lấy chìa mở ống xả lớn ở R7.

## 1. Layout (`Level08Layout`)

| Thành phần | Cũ | Mới |
|---|---|---|
| `Bounds` | (0,0,49,37) | (0,0,49,41) |
| R6 | (20,28,28,33) "Barrier vault" | (20,32,28,37) "Dig room", nhãn bản đồ "PHÒNG ĐẤT" |
| C7 | (24,24,25,27) | đường cống 4 đoạn: (24,24,25,28) lên xuyên tường R3 · (14,27,23,28) sang tây · (14,29,15,34) lên · (16,33,19,34) sang đông vào R6 (~30 ô đi bộ) |
| C8 | (29,30,36,31) | (29,32,36,33) |
| `Barrier` | (23,28,26,28) | (24,24,25,24) — hàng cửa ống, đóng tới khi mở cửa |

Mọi đoạn cống có tường bắc cao 2 ô như phòng (spec `level08-sewer-walls.md`); không đoạn nào chạm phòng khác ngoài hai đầu.

## 2. Luồng nhiệm vụ (`Level08_Objectives`)

| # | id | Mô tả | Điều kiện |
|---|---|---|---|
| 1–3 | `valve_a/b/c_opened` | Khoá van ● / ▲ / ■ | giữ nguyên chuỗi thứ tự (gạt sai → khoá lại) |
| 4 | `pickaxe_found` | Lấy cuốc chim ở phòng bảo trì | làm lúc nào cũng được; thưởng `pickaxe` |
| 5 | `pipe_door_opened` | Mở cửa ống cống (nước đã ngừng) | làm lúc nào cũng được sau `valve_c_opened` |
| 6 | `buried_chest_dug` | Cuốc mảnh đất nứt ở cuối đường cống | cần `pickaxe`, theo thứ tự |
| 7 | `market_exit_key_found` | Mở hòm lấy chìa ống xả | sau khi đào; thưởng `market_exit_key`; checkpoint `after-chest` |
| 8 | `sewer_exit_opened` | Mở song sắt ống xả lên chợ | không đổi |

Bỏ `maintenance_chest_key_found` / `sewer_chest_key`.

## 3. Đối tượng

- **Ống cống R3** — miệng cống **tròn nhỏ 2×2 ô** gắn trên mặt tường bắc R3 (theo ống tròn của KR Sewer Central),
  chân ống chạm sàn ở x 24–26, nhìn thẳng vào lòng ống tối có song sắt + khoá:
  - *Ướt*: `round_pipe_wet_00..03`, nước tràn qua mép dưới thành dòng hẹp `pipe_stream_00..03` xuống kênh R3.
  - *Khô* (sau `valve_c_opened`): `round_pipe_dry`, dòng nước ẩn; E → `pipe_door_opened`.
  - *Mở*: `round_pipe_open`, nắp song bật sang trái; Rook chui vào lòng ống.
  - Đoạn cống xuyên tường (24–25, 24–26) vẫn vẽ là tường (gờ + mặt tường, không va chạm) đè lên Rook, để Rook "chui
    vào ống" rồi hiện ra ở đoạn cống phía sau. Lúc đóng, một thanh chắn ở hàng cửa ngăn đi qua.
- **Cuốc chim** `pickaxe`: icon 32 px (cán gỗ + lưỡi thép, cùng bảng màu `shovel`), thay vị trí chìa trên kệ R5. HUD: "Cuốc chim".
- **Đất nứt** `dig_cracked` (prop 64 px, đất khô màu City nứt nẻ) ở nam R6 (24.5, 32.6); E "Cuốc đất" → `buried_chest_dug`
  → thay bằng hố `dig_hole` + hòm `maintenance_chest_*` trồi lên.

## 4. File

- `Tools/draw_sewer_walls.py`: `outfall_*_dry`, `pipe_stream_*`, `dig_cracked`, `dig_hole`, icon `pickaxe` (+ `icons.json`).
- `Editor/Level08Layout.cs`, `Editor/Level08SceneBuilder.cs`, `Data/Level08_Objectives.asset`.
- `Editor/BreakoutUiBuilder.cs` (id icon), `Runtime/UI/GameHudController.cs` (tên vật phẩm).
- `Runtime/QA/QaRoutes.cs` (route Màn 8), tests Màn 8.

## 5. Tiêu chí xong

- [x] Ống R3 chảy nước tới khi đủ 3 van; sau đó khô, mở được cửa, đi vào được.
- [x] Đường cống dài nối R3 → R6, tường bắc cao 2 ô liền mạch, test layout pass.
- [x] Cuốc chim ở R5; cuốc đất ở R6 ra hòm; hòm cho chìa ống xả; checkpoint `after-chest` khôi phục đúng.
- [x] Art mới: lưới 32 px, alpha 0/255, cùng bảng màu City.
- [x] EditMode + PlayMode Màn 8 pass (Ghost/Stealth, checkpoint, campaign 7→8→9); ảnh overview chụp lại.
