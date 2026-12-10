# Plan: đưa props mới từ bản vẽ overview vào 10 map

Nguồn: bản vẽ `Docs/_specs/art-style/blueprints/` (vị trí trong `PROPOSED`/`MOVES` của
`Tools/draw_level_blueprints.py`, sprite từ `Tools/draw_proposed_props.py` + `Tools/draw_level_props.py`).
Nhánh `plan/map-props-update`, tách từ `plan/map2-art-redraw`, merge về `main` khi xong.

Cách làm: một bảng dữ liệu `LevelPropDressing.cs` (tên, sprite, vị trí, có/không collider) do
`Tools/export_level_dressing.py` sinh ra từ bản vẽ, để bản vẽ và scene không lệch nhau. Mỗi
`Level0XSceneBuilder` gọi `LevelPropDressing.Add(<scene>)` trước khi lưu scene. Collider giống đồ nội thất
có sẵn (layer `Vision`, khung chân); đồ nhỏ/treo tường/đặt trên bàn không có collider.

- [x] Phase 1: Nhập sprite
  - [x] Task 1: chép PNG props mới vào `Art/Environment/<Prison|Forest|City>/Props/Added/` + mục `props.json` (32 PPU, pivot chân)
  - [x] Checkpoint 1: Unity import được, pivot đúng chân
- [x] Phase 2: Code đặt props
  - [x] Task 2: `Tools/export_level_dressing.py` sinh `LevelPropDressing.cs` từ bản vẽ
  - [x] Task 3: 10 scene builder gọi `LevelPropDressing.Add`
  - [x] Task 4: Level01 dời 4 món có sẵn theo `MOVES` (tủ trốn phòng giam kéo theo điểm nấp)
- [x] Phase 3: Sinh lại scene và kiểm tra
  - [x] Task 5: chạy builder sinh lại 10 scene
  - [x] Task 6: chụp overview từ Unity, so với bản vẽ
  - [x] Checkpoint 2: EditMode tests pass — 136/137; còn `PlayerInputAssetTests.RookAnimatorUsesEightDirectionLocomotionAndActionClips` fail sẵn từ trước nhánh này (controller ở `4e80a5a` đã có tham số `CrawlSpeed`, test chưa cập nhật)
- [ ] Phase 4: Merge `plan/map-props-update` → `main` và push
