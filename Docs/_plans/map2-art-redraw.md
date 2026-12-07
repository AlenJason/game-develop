# Plan: Vẽ lại 47 props rừng mới và 60 tile tán cây của Map 2

Spec: [`Docs/_specs/map2-art-redraw.md`](../_specs/map2-art-redraw.md). Branch: `plan/map2-art-redraw`.

Nguyên tắc chung:

- Mỗi sprite giữ nguyên tên file, canvas, anchor và `.meta`. Chỉ thay nội dung PNG.
- Mỗi nhóm đều đi qua cùng một cổng kiểm tra trước khi tick: script đo style (Phase 0), ảnh so sánh cũ/mới, và bạn duyệt bằng mắt.
- Prompt AI thực tế được lưu vào `ArtSource/Environment/Forest/Map2/<nhóm>/prompt-used.txt`, ảnh gốc lưu `raw.png`, theo đúng quy ước của `art-style.md`.

## Các phase

- [x] Phase 0: Công cụ đo và mốc ban đầu
  - [x] Task 1: `Tools/audit_forest_style.py`: đo số màu, outline, độ sáng, bão hoà, hướng sáng, nhiễu, alpha, canvas, anchor. So với ngưỡng trong spec và in sprite nào lệch. Thêm `--compare` để xuất ảnh cũ/mới cạnh nhau.
  - [x] Task 2: `Tools/check_canopy_seams.py`: ghép mọi cặp tile canopy kề nhau hợp lệ theo mã góc, báo cạnh không liền.
  - [x] Checkpoint 1: chạy trên bộ cũ thì 12 sprite AI chuẩn đều pass; chạy trên 107 sprite hiện tại thì báo lệch đúng như bảng D1–D7.

- [x] Phase 1: Vẽ lại 60 tile tán cây bằng code
  - [x] Task 1: Viết lại `Tools/draw_forest_canopy.py`:
    - palette lá cũ (`#1b2b34` → `#789a80`), dùng ramp 6–7 bậc;
    - chùm lá răng cưa nhiều lớp, sáng trên-trái, lỗ tối giữa các chùm;
    - mép biên tán theo chùm lá, viền charcoal ~47.
  - [x] Task 2: Sinh lại 60 tile `canopy_*` với 4 biến thể nhiễu, giữ nguyên mã góc.
  - [x] Checkpoint 1: audit pass, seam check pass, ảnh so sánh với lá `broadleaf_tree`; bạn duyệt.

- [x] Phase 2: Vẽ lại 25 props bằng code (cơ chế và đồ nhỏ)
  - [x] Task 1: Dựng thư viện vẽ chung `Tools/forest_props_kit.py` (`draw_map2_props.py` thôi vẽ 25 file này):
    - ramp vật liệu đo từ bộ cũ: gỗ xám-rêu, đá, kim loại, vải olive;
    - khối 3/4 (mặt trên sáng, mặt trước tối);
    - texture theo cụm, viền charcoal.
  - [x] Task 2: `ranger_gate_00–03`, `rope_bridge_gate_00–03`: cùng khung, cùng anchor.
  - [x] Task 3: `fence_breaker_00–03`, `dam_valve_00–03`, `forest_chest_00–03`.
  - [x] Task 4: `lily_pads`, `flag_pole`, `lantern_post`, `wire_fence_tile`, `campfire`.
  - [x] Checkpoint 1: audit pass, frame cùng anchor (script kiểm), ảnh so sánh; bạn duyệt.

- [x] Phase 2b: Bố trí lại đập nước Level05 (phòng R2) cho ra đập thật
  - [x] Task 1: Vẽ lại `dam_wall` thành thân đập dài 18 ô (576×96): mặt đỉnh, mặt đập bê tông, cửa xả trên hành lang C4, nước tràn sủi bọt.
  - [x] Task 2: `Level05SceneBuilder`: hồ chứa nước sâu sau đập (y 35–38), thân đập chắn ngang y 34, kênh xả nước nông x 16–17 chảy xuống lòng đầm; van dời sát cửa xả; dựng lại scene.
  - [x] Checkpoint 1: chụp overview Level05, chạy `ValveStabilityTests`; bạn duyệt.

- [x] Phase 3: Quy trình AI
  - [x] Task 1: Tạo file Figma (file "Breakout Isle – Map 2 AI props"; prompt lưu ở `ArtSource/Environment/Forest/Map2/*/prompt-used.txt`) làm nơi sinh ảnh. Viết prompt mẫu theo giọng các prompt cũ: magenta padding, crisp 16-bit clusters, charcoal outline, upper-left light, top-down 3/4. Thêm ảnh `broadleaf_tree` và `tent` làm tham chiếu style trong prompt.
  - [x] Task 2: `Tools/export_map2_ai_props.py`:
    - tách nền magenta và dọn viền ám tím (F4);
    - cắt ô atlas, thu nhỏ bằng nearest/box rồi giữ cụm pixel;
    - đặt vào đúng canvas cũ, đáy-giữa khớp anchor cũ.
  - [x] Checkpoint 1: thử với 1 sprite (`log_pile`) — bạn bỏ bước thử, cho sinh luôn cả 22 sprite đi hết quy trình, audit pass; bạn duyệt chất lượng trước khi tốn credit cho phần còn lại.

- [x] Phase 4: Sinh AI 22 sprite
  - [x] Task 1: Cây và gỗ: `pine_tree`, `swamp_tree`, `dead_tree`, `log_pile`, `swamp_log`.
  - [x] Task 2: Nhà và công trình: `command_tent`, `ranger_office`, `woodcutter_cabin`, `fishing_hut`, `generator_shed`, `swamp_watchtower`, `big_generator`.
  - [x] Task 3: Nội thất: `camp_cot`, `map_table`, `ranger_desk`, `ranger_cabinet_closed/open` (sinh cùng sheet để khớp nhau), `supply_shelf`, `weapon_rack`, `wood_stove`.
  - [x] Task 4: `supply_crates`, `water_barrels`.
  - [x] Checkpoint 1: audit pass cho cả 22 sprite, ảnh so sánh từng nhóm; bạn duyệt.

- [ ] Phase 5: Ghép vào game và nghiệm thu
  - [x] Task 1: Chụp overview Level04–06 bằng Unity batchmode. Kiểm vật tương tác vẫn nổi trên nền, tán cây ghép liền mạch, nhà và cây đúng chỗ.
  - [x] Task 2: Chạy EditMode và PlayMode tests. (EditMode 136/137, PlayMode 56/67 + 6 bỏ qua. Các lỗi còn lại có sẵn trên `main` 23bc22c: `RookAnimatorUsesEightDirectionLocomotionAndActionClips` chưa biết tham số `CrawlSpeed`; `Stealth_Level04/05/07/07_BackDoor/09` bị bắt ở cùng bước khi chạy trên `main`.)
  - [x] Task 3: Cập nhật ảnh `asset_overview` của Map 2 và ghi các quyết định vào `art-style.md`. (Ảnh so sánh lưu thành `art-style/map2_*_redraw.png`; `asset_overview.png` đang bị xoá ở máy bạn nên không đụng tới.)
  - [ ] Checkpoint 1: bạn duyệt overview; mở PR vào `main`.
