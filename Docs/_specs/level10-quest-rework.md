# Spec: Màn 10 – làm lại chuỗi nhiệm vụ (cần cẩu nhấc container, cuốc gói hàng, chìa cổng cầu tàu)

> Trạng thái: **Đã chốt với người dùng 2026-11-23**. Sửa đổi `level10-harbor.md` (bảng objective, R5, R7, R8, finale).
> Bản đồ container/nền giữ theo `level10-container-walls.md`.

## Mục tiêu

Chuỗi nhiệm vụ hiện tại vô lý: phải có gói hàng thì mới bấm được cần cẩu. Chuỗi mới cho mỗi bước một lý do rõ ràng:

1. Quẹt thẻ cảng mở cổng (giữ nguyên).
2. Bấm hộp điều khiển cần cẩu (R4). Không cần vật phẩm. Cần cẩu **nhấc** container đang chặn lối vào bãi B lên trên
   đầu nhân vật (có dây cáp + móc câu vào container). Container **không biến mất**, mà treo lơ lửng, lối đi bên dưới mở.
3. Đi qua lối dưới container sang bãi B, **cuốc đất** (như phòng đất Màn 8) lấy **gói hàng = chìa ca nô** (`boat_key`).
4. Lẻn (đi nhẹ) vào **đồn cảnh sát** (R8, thay lán công nhân), lấy **chìa khoá cổng cầu tàu** trên bàn làm việc.
5. Mở **cổng cầu tàu** (mới, chặn hành lang C7 nhà kho → cầu tàu). Mở xong: **báo động toàn khu + đếm ngược 60 s**,
   lưu checkpoint ngay trước báo động.
6. Chạy dọc cầu tàu (kéo dài về phía đông) tới ca nô ở cuối cầu, mở khoá → phá đảo.

Tủ ký gửi R3 không còn là nhiệm vụ. R3 giữ làm phòng phụ có chỗ trốn và camera.

## Chuỗi objective (`Data/Level10_Objectives.asset`)

| # | ID | Việc | Cần | Thưởng | Room |
|---|---|---|---|---|---|
| 1 | `harbor_access_opened` | Quẹt thẻ mở cổng cảng | `port_pass` (tiêu hao) | — | R1 |
| 2 | `container_route_opened` | Bấm hộp điều khiển cần cẩu nhấc container chặn lối bãi B | — | — | R4 |
| 3 | `boat_key_found` | Cuốc đất lấy gói hàng – chìa ca nô | — | `boat_key` | R5 |
| 4 | `pier_gate_key_found` | Lẻn vào đồn cảnh sát lấy chìa khoá cổng cầu tàu | — | `pier_gate_key` | R8 |
| 5 | `pier_gate_opened` | Mở cổng cầu tàu (**checkpoint `after-pier-gate`**, bật báo động + 60 s) | `pier_gate_key` (tiêu hao) | — | C7 |
| 6 | `boat_escape_started` | Mở khoá ca nô trước khi hết giờ | `boat_key` (tiêu hao) | — | R7 |

Mỗi bước cần bước trước (`prerequisiteId`). Bỏ `courier_package_found` và vật phẩm `courier_package`.
Tên HUD: `pier_gate_key` → "Chìa khóa cổng cầu tàu".

## Bố cục thay đổi

- **Map** rộng thêm 8 ô về phía đông: `Bounds` `x 0..63`. Chỉ cầu tàu dài ra: **R7 `x 36..60`**, nước `x 36..60, y 36..37`.
  Khoảng trống phía đông R4, R5 và ngang mặt nước được lấp bằng dãy container `fill` như hiện nay.
- **Ca nô** ở cuối cầu ~ (59, 36.6), cách cổng cầu tàu ~25 m (trước đây ~15 m).
- **R8** đổi tên "Police post" / nhãn `ĐỒN CS`. Bàn `police_desk` ~ (6, 34.6) + chìa khoá trên bàn (tương tác bán kính
  1 m). Một cảnh sát gác trong đồn quay qua quay lại (tuần tra ngắn, chậm), vùng tối dọc tường nam để lẻn tới bàn.
  Thùng gỗ, thùng rác, nước tăng lực giữ lại. Lính tuần dãy tây nhà kho chỉ đi nửa bắc (y 34.5–36.5) để tường
  nam tối của nhà kho là lối lẻn sang đồn.
- **Cổng cầu tàu** chắn C7 ở `x 33..34, y 33..34` (ô `PierGate`). C7 chạy ngang nên cổng nhìn từ cạnh: sprite mới
  `pier_gate_side_00..03` (cổng song sắt nhìn nghiêng, 4 khung trượt mở lên phía bắc). Collider chặn đến khi objective 5.
- **R5**: bỏ container của đồng bọn. Đất nứt `dig_cracked` ~ (48.5, 22) → cuốc xong thành `dig_hole`. Checkpoint
  `after-boat-key` không còn; checkpoint finale `after-pier-gate` đặt ngay sau cổng, đầu cầu tàu ~ (37.5, 33.6).

## Cần cẩu nhấc container

- Container chặn vẫn là `cbox_blue` ở ô `Blocker` (miệng C4). Một **dây cáp + móc** (`crane_hook_cable`, sprite mới,
  dây thẳng đứng chạy lên khỏi khung hình) móc trên nóc container ngay từ đầu.
- Hoàn thành objective 2 → component runtime mới `CraneLift` nâng container + dây lên **2.6 m** trong ~2 s (ease in-out),
  tắt collider ngay khi bắt đầu nâng. Khi đã nâng, container vẽ **trên** nhân vật (cộng offset sắp lớp lớn), dưới đất có
  bóng mờ. Load lại save/checkpoint sau objective 2 → container ở sẵn trên cao, không chạy lại animation.
- Bỏ "Lowered Container" (container hạ ở chỗ khác).

## Finale

- `FinaleCountdown.StartObjective` = `pier_gate_opened`. Cảnh sát cầu tàu xuất hiện theo `pier_gate_opened`.
- Đèn báo động, đồng hồ, hết giờ = bị bắt, retry từ `after-pier-gate` với đủ 60 s: giữ như cũ.

## Kiểm thử

- EditMode: `Level10LayoutTests` (bounds, R7, nước, cổng cầu tàu chặn C7 khi đóng, R8 có bàn + chìa); `FinaleClock`.
- EditMode: `CraneLift` — vị trí nâng theo thời gian, snap khi load.
- PlayMode: `Ghost_Level10`, `Stealth_Level10`, `Level10FinaleTests`, `CampaignContinuityTests` theo chuỗi mới.
- Ảnh overview được người dùng duyệt.

## Ngoài phạm vi

- Không vẽ cần cẩu (tháp/cần) trên bản đồ: dây cáp chạy lên khỏi khung hình là đủ.
- Không thêm animation cuốc riêng: dùng động tác `interact` như Màn 8.
