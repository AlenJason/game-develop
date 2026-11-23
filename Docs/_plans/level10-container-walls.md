# Plan: Màn 10 – thay tường bằng container chồng, nền thành đường xe chạy

Spec: `Docs/_specs/level10-container-walls.md` · Branch: `plan/level10-container-walls`

## Quy trình mỗi checkbox

Như `level09-houses.md`: đóng Unity Editor rồi chạy test batch; build bằng `BatchCommands.BuildLevel10`, ảnh bằng
`BatchCommands.CaptureLevel10`; hoàn tác churn `Guard.controller`, `PoliceDog.controller`, `RookPrison.controller`,
`RookPlayer.prefab`. Không stage `.vscode/settings.json`, `Breakout-Isle.slnx`, các file dở của việc khác
(`GuardBrain.cs`, `DirectPlayCarryover.cs`, `GuardSensesCheat.cs`, `Assets/_Recovery/`, `note.txt`).

## Quyết định kiến trúc

- Sprite: `Tools/draw_container_stacks.py` vẽ theo palette của `container_00..02`, thêm mặt nóc; xuất vào
  `Art/Environment/City/Props` + `props.json` bằng `draw_slum_houses.register`; in kích thước (trái/phải pivot, cao).
- Đặt: dùng lại `Editor/HouseRows.cs` (thêm kích thước container vào `Extent`), không viết class mới.
- Nền: sửa `Level10SceneBuilder.PaintTiles` (nhựa + vạch + ô đỗ + cảnh báo); tile có sẵn.

## Phase

- [x] Phase 1: Sprite container chồng
  - [x] Task 1.1: Vẽ mặt dài 20/40 ft × 1–3 tầng, đầu container 1–3 tầng, đơn lẻ có nóc; preview. Files: `Tools/draw_container_stacks.py`, `Docs/_specs/art-style/container_stacks_preview.png`
  - [x] Task 1.2: Xuất vào `City/Props` + `props.json`; in kích thước. Files: `Tools/draw_container_stacks.py`, `Art/Environment/City/Props/cstack_*.png`, `props.json`
  - [x] Checkpoint 1: preview đã duyệt; Unity import đủ `.meta`, pivot đúng chân.

- [ ] Phase 2: Dãy container làm tường
  - [x] Task 2.1: Dãy container quanh R1, R2, R4, R5, R7 và hai bên C2, C4, C5, C6, C7; ô tường dưới container vô hình; R0 thêm rào phía cảng. Files: `Editor/HouseRows.cs`, `Editor/Level10SceneBuilder.cs`
  - [x] Task 2.2: Mê cung R2 + container chặn / hạ / đồng bọn dùng sprite đơn lẻ có nóc. Files: `Editor/Level10SceneBuilder.cs`
  - [ ] Checkpoint 2: EditMode pass; build sạch (`HouseRows.Finish`); ảnh overview đã duyệt.

- [ ] Phase 3: Làm lại theo góp ý duyệt (spec mục "Làm lại")
  - [x] Task 3.1: Container làm tường toàn map (R0, R3, R6, R8 + khe R1/R4); R1 thu còn x 18..27; mọi ô tường vô hình; bỏ rào. Files: `Editor/Level10Layout.cs`, `Editor/Level10SceneBuilder.cs`
  - [x] Task 3.2: Nền blend liền mạch: nhựa cho lối xe, xi măng phần còn lại; bỏ mọi tile lẻ. Files: `Editor/Level10SceneBuilder.cs`
  - [x] Task 3.3: Vẽ `crane_panel_00..03`; hộp điều khiển cần cẩu + đèn báo động `alarm_wall` gắn trên mặt container. Files: `Tools/draw_container_stacks.py`, `Art/Environment/City/Props/crane_panel_*.png`, `props.json`, `Editor/Level10SceneBuilder.cs`
  - [ ] Checkpoint 3: EditMode + PlayMode Màn 10 pass; ảnh overview đã duyệt.
