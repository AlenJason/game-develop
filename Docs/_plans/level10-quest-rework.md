# Plan: Màn 10 – làm lại chuỗi nhiệm vụ

Spec: `Docs/_specs/level10-quest-rework.md` · Branch: `plan/level10-quest-rework`

## Quy trình mỗi checkbox

Như `level10-container-walls.md`: đóng Unity Editor rồi chạy test batch; build bằng `BatchCommands.BuildLevel10`, ảnh
bằng `BatchCommands.CaptureLevel10`; hoàn tác churn controller/prefab. Không stage `.vscode/settings.json`, các file
dở của việc khác (`GuardBrain.cs`, `DirectPlayCarryover.cs`, `GuardSensesCheat.cs`, tile Blend mới, ảnh art-style bị xoá).

## Quyết định kiến trúc

- Dữ liệu objective sửa trực tiếp trong `Level10_Objectives.asset`; mô tả tiếng Việt vẫn do `Level10SceneBuilder` ghi.
- Nâng container: một `MonoBehaviour` nhỏ `CraneLift` (theo mẫu `ObjectiveRevealGroup`: nghe `ObjectiveCompleted`,
  `ObjectiveReset`, `InventoryChanged`), phần tính vị trí tách thành hàm thuần để test EditMode.
- Cổng cầu tàu: dùng lại `LevelKit.Gate` với khung `pier_gate_side_`.
- Sprite mới vẽ trong `Tools/draw_container_stacks.py` (cùng palette).

## Phase

- [ ] Phase 1: Dữ liệu + bố cục
  - [ ] Task 1.1: 6 objective mới; tên HUD `pier_gate_key`; `FinaleCountdown.StartObjective`. Files: `Data/Level10_Objectives.asset`, `Runtime/UI/GameHudController.cs`, `Runtime/Gameplay/FinaleCountdown.cs`
  - [ ] Task 1.2: Bounds x 0..63, R7 x 36..60, nước, ô `PierGate`, R8 đổi tên; test layout. Files: `Editor/Level10Layout.cs`, `Tests/EditMode/Level10LayoutTests.cs`
  - [ ] Checkpoint 1: EditMode pass.

- [ ] Phase 2: Sprite mới
  - [ ] Task 2.1: Vẽ `crane_hook_cable`, `lift_shadow`, `pier_gate_side_00..03`; preview; xuất + đăng ký. Files: `Tools/draw_container_stacks.py`, `Art/Environment/City/Props/*`, `props.json`
  - [ ] Checkpoint 2: preview đã duyệt.

- [ ] Phase 3: Nội dung màn
  - [ ] Task 3.1: `CraneLift` + test EditMode; nối vào container chặn. Files: `Runtime/Gameplay/CraneLift.cs`, `Tests/EditMode/CraneLiftTests.cs`, `Editor/Level10SceneBuilder.cs`
  - [ ] Task 3.2: Đất nứt R5; đồn cảnh sát R8 (bàn, chìa, lính gác, vùng tối); cổng cầu tàu C7 + checkpoint; bỏ tủ ký gửi khỏi nhiệm vụ; bản đồ nhỏ. Files: `Editor/Level10SceneBuilder.cs`
  - [ ] Task 3.3: Cầu tàu dài ra phía đông, ca nô cuối cầu, container lấp phía đông. Files: `Editor/Level10SceneBuilder.cs`
  - [ ] Checkpoint 3: build sạch; ảnh overview đã duyệt.

- [ ] Phase 4: QA + tài liệu
  - [ ] Task 4.1: Route Ghost/Stealth Màn 10 + test finale theo chuỗi mới. Files: `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/Level10FinaleTests.cs`
  - [ ] Task 4.2: Cập nhật `level10-harbor.md`, `CampaignObjectives.md`. Files: `Docs/_specs/level10-harbor.md`, `Docs/CampaignObjectives.md`
  - [ ] Checkpoint 4: EditMode + PlayMode toàn bộ pass.
