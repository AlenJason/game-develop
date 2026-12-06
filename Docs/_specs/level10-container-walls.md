# Spec: Màn 10 – thay tường bằng container chồng, nền thành đường xe chạy

> Trạng thái: **Đã duyệt** (2026-11-23). Dựa trên `level10-harbor.md`, `level09-houses.md` (cách thay tường bằng dãy nhà),
> `Nguyên tắc tạo map.md` §3 ("thùng hàng chồng cao" là ranh giới mềm, tường chỉ cho nơi thật sự có tường) và ảnh
> `Logs/level10_overview.png`.

## Objective

Màn 10 hiện là các hộp tường bê tông nối bằng ống, đọc như phòng trong nhà chứ không như bến cảng. Đổi thành:

1. **Tường ngoài trời → dãy container chồng cao** (1–3 tầng, nhiều màu) đứng hai bên đường, như bãi container thật.
2. **Nền ngoài trời → đường cho xe chạy**: nhựa đường, vạch giữa đường, vạch ô đỗ, dải cảnh báo.

Gameplay giữ nguyên: đồ thị room, objective, cổng, container chặn, ca nô, cảnh sát, camera, checkpoint.

Người dùng spec: người dựng scene (`Level10SceneBuilder`) và người duyệt art.

## Vùng áp dụng

| Vùng | Ranh giới mới | Nền mới |
|---|---|---|
| R1 Trạm cổng, R2 Bãi A, R4 Cần cẩu, R5 Bãi B, R7 Cầu tàu | dãy container | nhựa đường + vạch |
| Hành lang ngoài trời C2, C4, C5, C6, C7 | dãy container hai bên (thành đường giữa hai dãy container) | nhựa đường, vạch giữa |
| R0 Đường vào | giữ tường gạch ngoài cảng, thêm rào thép `harbor_fence_*` phía cảng | giữ nhựa + vạch |
| R3 Văn phòng ký gửi, R6 Nhà kho, R8 Lán (+ C3, C8, C9) | **giữ tường** (nhà thật) | giữ sàn hiện tại |
| Mép cầu tàu + nước | giữ | giữ |

## Container chồng

### Sprite mới (`Tools/draw_container_stacks.py`)

Style như `container_00..02` (tôn sóng dọc, khung góc tối, cửa có thanh khoá, bảng tên mờ) nhưng **thêm mặt nóc**
nhìn từ trên (3/4 như nhà `ew_*`), để chồng lên nhau đọc ra khối:

| Nhóm | Mẫu | Kích thước |
|---|---|---|
| Mặt dài (quay về camera) | 20 ft (rộng 3 ô) và 40 ft (rộng 5 ô), cao 1 / 2 / 3 tầng; mỗi tầng một màu (đỏ, xanh két, xanh dương, vàng, xám) | mỗi tầng ~1.25 ô, nóc ~1.25 ô → 3 tầng ≈ 5 ô |
| Đầu container (cửa quay về camera) | chồng 1 / 2 / 3 tầng, dùng cho mép đông/tây | rộng ~1.5 ô, nóc kéo dài lên phía bắc ~3 ô |
| Đơn lẻ có nóc | 1 tầng 20 ft, 3 màu — thay mê cung `container_00..02` ở R2, container chặn, container hạ, container đồng bọn | rộng 3 ô |

Bóng đổ dưới chân, tầng trên lệch 1–2 px so với tầng dưới cho cảm giác chồng tay. Xuất vào
`Art/Environment/City/Props` + `props.json` (dùng lại `draw_slum_houses.register`), in bảng kích thước để chép vào
`HouseRows.Extent`. Preview ở `Docs/_specs/art-style/container_stacks_preview.png`, **duyệt trước khi dựng map**.

### Đặt container (dùng lại `HouseRows`)

- Container chồng là "nhà" trong `HouseRows`: thêm kích thước vào `Extent`, đặt bằng `Row` / `BackRow`. Ô tường dưới
  container thành tường vô hình; build fail nếu container che ô đi được hoặc không chạm đường (kiểm tra có sẵn).
- **Mép bắc room**: dãy mặt dài, chân ở mép room, room thấy mặt container.
- **Mép nam room**: cùng một dãy là mặt cho room phía dưới và nóc cho room phía trên. Khe giữa hai dải room hiện là
  5 ô (y 9–13, y 27–30): vừa chồng 3 tầng (≈ 5 ô); không đổi bố cục. Mép nam map: chồng 2 tầng, room thấy nóc.
- **Mép đông/tây**: dãy đầu container.
- Hành lang cắt qua dãy thì chừa khe đúng bề rộng hành lang. Cổng `harbor_gate` và container chặn giữ chỗ cũ.
- Nhịp: không đặt cùng chiều cao + cùng màu hai chồng liền nhau; mỗi dãy có ít nhất một chồng thấp (1 tầng) để phá
  đường viền; đầu dãy giáp hành lang dùng chồng thấp hơn để thấy lối vào từ xa.
- R2 Bãi A: mê cung bên trong đổi sang container đơn lẻ có nóc (vẫn che tầm nhìn, giữ vị trí cũ).

## Nền đường xe chạy

| Vùng | Nền |
|---|---|
| Lòng đường | `asphalt` + điểm `asphalt_cracked` / `asphalt_puddle` / `asphalt_drain` |
| Vạch giữa | `road_line_h` / `road_line_v` dọc trục mỗi hành lang ngoài trời và trục chính R2 (C2 → C6), R5 (C4 → container đồng bọn) |
| Ô đỗ | `concrete_bay_line` thành dãy ô đỗ dọc chân dãy container ở R2, R5 |
| Cảnh báo | `concrete_hazard` trước cổng, dưới cần cẩu (R4), trước container chặn |
| Cầu tàu R7 | giữ bê tông, mép `quay_edge_top`, nước |

Không cần tile mới (đã có đủ trong `City/Tiles`). Chỗ đổi nền giữa nhựa và bê tông cầu tàu dùng blend dual-grid như
Màn 7/9 (`PaintBlendGround`) nếu có tile blend nhựa–bê tông; không có thì đổi nền thẳng ở mép room.

## Ngoài phạm vi

Đổi đồ thị room, thêm/bớt cảnh sát/camera, xe cộ di chuyển, cần cẩu lớn làm landmark, ánh sáng mới.

## Testing

- `Level10LayoutTests` pass không đổi (layout giữ nguyên).
- Build Màn 10 sạch: kiểm tra `HouseRows.Finish` (không che ô đi, mọi chồng chạm đường).
- Thêm test: không còn tile `warehouse_wall` lộ ra ở vùng ngoài trời của bảng trên.
- PlayMode Màn 10 hiện có pass; ảnh overview mới đã duyệt.

## Acceptance criteria

- [ ] Sprite container chồng (mặt dài 20/40 ft × 1–3 tầng, đầu container 1–3 tầng, đơn lẻ có nóc) trong `props.json`, preview đã duyệt
- [ ] Vùng ngoài trời không còn tường bê tông: ranh giới là dãy container chồng; ô tường dưới container vô hình
- [ ] Nền ngoài trời là đường nhựa có vạch giữa, ô đỗ, dải cảnh báo
- [ ] Mê cung R2 và các container gameplay dùng sprite mới, gameplay không đổi
- [ ] EditMode + PlayMode Màn 10 pass; ảnh overview đã duyệt

## Làm lại (góp ý duyệt overview lần 1, 2026-11-23)

Thay cho các mục "Vùng áp dụng", "Nền đường xe chạy" ở trên và quyết định 1–2 bên dưới:

1. **Toàn map dùng container làm tường**, kể cả R0, R3, R6, R8 (không còn tường gạch / tôn / bê tông, không rào).
   Mọi ô tường thành tường vô hình; chỗ nào nhìn thấy ranh giới thì phải là container. Để khe giữa R1 và R4 đủ
   một cột container, R1 thu còn `x 18..27` (khe `x 28..29`).
2. **Nền liền mạch**: bỏ toàn bộ tile lẻ (`concrete_bay_line`, `concrete_hazard`, `road_line_*`, vết dầu, sàn gỗ…).
   Cả map vẽ bằng nền blend dual-grid (`Level07SceneBuilder.PaintBlendGround`, như nền xi măng sau cổng Màn 9):
   **đường nhựa** cho lối xe (R0, mọi hành lang, và làn nối tiếp hành lang chạy qua R2 / R5), **xi măng** cho phần
   còn lại; chỗ giáp hai nền chuyển mềm.
3. **Công tắc gắn trong tường** (như cầu dao Màn 9): bàn điều khiển cần cẩu thành **hộp điều khiển gắn trên mặt
   container** ở mép bắc R4 (sprite mới `crane_panel_00..03`, 4 khung: tắt → đèn chạy), bấm E từ hàng ô sát tường;
   đèn báo động đổi sang `alarm_wall_00/01` gắn trên mặt container. Sprite gắn tường sắp lớp như đứng ngay trước
   chân tường (`YSortRenderer.orderOffset`), không bị container vẽ đè.

## Quyết định (đã chốt khi review)

1. R0 Đường vào giữ tường gạch + thêm rào thép phía cảng; container chỉ bắt đầu sau cổng.
2. R3, R6, R8 giữ tường (nhà thật).
3. Chồng tối đa 3 tầng, giữ nguyên bố cục.
