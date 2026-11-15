# Plan: Màn 8 – Cống ngầm

Spec: `Docs/_specs/level08-sewer.md` · Branch: `feat/create-map-3`

Đã chốt: van ● (R4) → ▲ (R1) → ■ (R2) · kênh nước là vật cản, không lội · trốn = 2 `dumpster` + vùng tối · chỉ có
cảnh sát (4 cầm đèn pin) · mô tả objective dịch sang tiếng Việt kèm ký hiệu van.

## Quy trình mỗi checkbox

1. Làm xong, tự chạy test Unity (hook không chạy test Unity):
   - EditMode / PlayMode: `Unity -batchmode -projectPath <repo> -runTests -testPlatform EditMode|PlayMode -testResults <tmp>/x.xml`
   - Dựng scene: `Unity -batchmode -quit -projectPath <repo> -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevel08`
   - Sau mỗi lần build: hoàn tác churn `Guard.controller`, `PoliceDog.controller`, `RookPrison.controller`, `RookPlayer.prefab`.
2. Pass thì tick → hook báo `[phase-push]` → commit theo skill `hook-commit`, push branch hiện tại.
   Không stage `.vscode/settings.json`, `Breakout-Isle.slnx`, `Assets/Screenshots.meta`.

## Quyết định kiến trúc

- `Editor/Level08Layout.cs` (khuôn `Level07Layout`): 8 room, 9 hành lang, **rect kênh nước** và **ô cửa chắn**; builder
  và test cùng đọc. Kênh vẽ bằng `kit.WaterRect` sau `kit.Room` để bỏ khỏi `Walkable`.
- `Editor/Level08SceneBuilder.cs` khuôn `Level07SceneBuilder`; ID `city-08-*`.
- Van = `QuestAction` + sprite `valve_00/03`. Phản hồi gạt sai: thêm event `ObjectiveProgress.SequenceReset(groupId)`
  (phát qua `LevelSession`), và một component nhỏ `SequenceResetFeedback` trên mỗi van: nghe event → trả sprite về
  `valve_00`, cho phép gạt lại, phát `NoiseSystem.Emit(pos, 10f)` + thông báo HUD.
- Cửa chắn = `kit.Gate(..., "sewer_barrier", ...)` hoặc `kit.Reveal` theo `valve_c_opened` (chọn cái nào giữ trạng
  thái qua checkpoint sẵn).
- Tờ mật mã: `LevelSession.ShowMessage("Tờ mật mã: ● → ▲ → ■")` lúc vào màn (component tự chạy một lần) + mô tả
  objective tiếng Việt trong `Level08_Objectives.asset`.

## Phase

- [x] Phase 1: Dựng map, đồ, cảnh sát; đi hết màn được
  - [x] Task 1.1: `Level08Layout` + `Level08LayoutTests` (8/9, không chồng lấn, chỉ vùng nối mới kề nhau, flood fill từ R0 khi cửa chắn mở; không tới R6/R7 khi cửa chắn đóng; ô kênh không walkable). Files: `Editor/Level08Layout.cs`, `Tests/EditMode/Level08LayoutTests.cs`
  - [x] Task 1.2: `Level08SceneBuilder` phần tile (sàn/tường `sewer_*`, kênh `sewer_water`, cầu `sewer_grate`, biên 50×36, map layout 8 room tiếng Việt) + `BatchCommands.BuildLevel08`/`CaptureLevel08`, thêm `Level08_Sewer` vào `ConfigureCampaign`. Kiểm tra: build sạch, ảnh overview khớp spec. Files: `Editor/Level08SceneBuilder.cs`, `Editor/BatchCommands.cs`
  - [x] Task 1.3: Nội dung từng room theo bảng spec: 3 van, cửa chắn, `sewer_chest_key` (R5), `maintenance_chest` → `market_exit_key` + checkpoint `after-chest` (R6), nắp cống + `AutoAdvance` (R7), 2 `dumpster`, vùng tối, 4 support. Test: hành lang không có object gameplay. Files: `Editor/Level08SceneBuilder.cs`, `Tests/EditMode/Level08LayoutTests.cs`
  - [x] Task 1.4: 5 cảnh sát (4 đèn pin) theo spec; điểm tuần tra chỉ trên ô room, có test. Files: `Editor/Level08SceneBuilder.cs`, `Tests/EditMode/Level08LayoutTests.cs`
  - [x] Task 1.5: Dịch mô tả `Level08_Objectives.asset` sang tiếng Việt kèm ký hiệu van; thông báo tờ mật mã khi vào màn; text kết thúc chapter cho `city-09` trong `GameHudController`. Files: `Data/Level08_Objectives.asset`, `Editor/Level08SceneBuilder.cs`, `Runtime/UI/GameHudController.cs`
  - [x] Checkpoint 1: EditMode pass; scene build sạch; ghost run đi hết 6 objective và kết thúc chapter.

- [x] Phase 2: Gạt sai van
  - [x] Task 2.1: Event `SequenceReset` trong `ObjectiveProgress`/`LevelSession` + EditMode test: gạt sai → nhóm reset, event phát đúng một lần với `sewer-valves`. Files: `Runtime/Gameplay/ObjectiveProgress.cs`, `Runtime/Gameplay/LevelSession.cs`, `Tests/EditMode/QuestSaveProgressTests.cs`
  - [x] Task 2.2: `SequenceResetFeedback` trên van: sprite về `valve_00`, cho gạt lại, tiếng động 10 m, thông báo "Sai thứ tự! Các van đã khoá lại."; builder gắn vào 3 van. Files: `Runtime/Gameplay/SequenceResetFeedback.cs`, `Editor/Level08SceneBuilder.cs`
  - [x] Checkpoint 2: EditMode pass; PlayMode test gạt sai một lần rồi gạt lại đúng vẫn mở được cửa chắn.

- [ ] Phase 3: QA route và chuyển màn
  - [x] Task 3.1: `city-08` trong `QaRoutes` (SceneOrder, `city-08-start`), route có một lần gạt sai; `Ghost_Level08`, `Stealth_Level08`. Files: `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/LevelAcceptanceTests.cs`
  - [ ] Task 3.2: Test checkpoint `after-chest`: restore giữ `market_exit_key`, hòm mở, cửa chắn mở, 3 van mở; `CampaignContinuityTests` chạy liền 7 → 8 còn `cipher_note` + outfit thường, sang 9 không mang quest item. Files: `Tests/PlayMode/CampaignContinuityTests.cs`
  - [ ] Checkpoint 3: EditMode + PlayMode pass toàn bộ; ảnh overview Màn 8 đã duyệt.

## Rủi ro

| Rủi ro | Mức | Giảm thiểu |
|---|---|---|
| Kênh nước + cầu 2 ô làm A* của guard kẹt | Trung bình | Test điểm tuần tra; cầu rộng 2 ô; ghost/stealth run phải pass |
| Cửa chắn mở nhưng không giữ trạng thái qua checkpoint | Trung bình | Test restore `after-chest` |
| Cảnh sát đèn pin trong cống quá tối → khó chơi | Thấp | Đèn `street_lamp`/`alarm_light` ở R0, R2, R7; chỉnh khi xem overview |

## Verification

Mỗi checkbox: test Unity batch pass rồi mới tick. Cuối plan: `Stealth_Level08`, test `after-chest`,
`CampaignContinuityTests` (7 → 8) pass; chơi tay Màn 7 → 8 trong Editor (`Breakout Isle/Play Level 08`).
