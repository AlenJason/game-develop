# Plan: Màn 10 – Bến cảng (màn cuối)

Spec: `Docs/_specs/level10-harbor.md` · Branch: `feat/create-map-3`

Đã chốt: finale 60 s · ca nô = `skiff.png` (Forest) đổi màu bằng code · sau phá đảo dùng `ShowCampaignVictory()`
có sẵn · mô tả objective dịch tiếng Việt.

## Quy trình mỗi checkbox

Như `level08-sewer.md` (build bằng `BatchCommands.BuildLevel10`).

## Quyết định kiến trúc

- `Editor/Level10Layout.cs` + `Editor/Level10SceneBuilder.cs` theo khuôn Màn 7–9; map 56×40; ID `city-10-*`;
  nước cầu tàu `kit.WaterRect`.
- Cổng = `kit.Gate(..., "harbor_gate", ...)`; tủ ký gửi = `kit.Chest` với frame `courier_locker_00/01`; cần cẩu =
  `QuestAction` + `Reveal(container_route_opened, show: containerHạ, hide: containerChặn)`.
- `Runtime/Gameplay/FinaleCountdown.cs`: nghe `LevelSession.ObjectiveCompleted("boat_key_found")` (sau khi checkpoint đã
  lưu) → bật 60 s; mỗi 10 s gọi `GuardBrain.TriggerAlarm(center, ∞)`/`ReportAlarm` để giữ trạng thái Nghi ngờ suốt
  finale; bật GameObject cảnh sát cầu tàu + `alarm_light` nhấp nháy + `music.chase`; hết giờ → `PlayerStealthState.Capture()`;
  objective 5 xong → dừng. Reset qua `ForestGameplayResetter.ResetTransientState` (như `PawnshopOwner`). Logic thuần
  `FinaleMath` cho EditMode test.
- HUD: `GameHudController` hiện đồng hồ khi `FinaleCountdown` chạy.
- Ca nô: ảnh `Art/Environment/City/Props/boat.png` sinh bằng script đổi màu từ `Forest/Props/skiff.png`, thêm vào
  `props.json`.

## Phase

- [ ] Phase 1: Dựng map, đồ, cảnh sát; đi hết màn được (chưa có finale)
  - [x] Task 1.1: `Level10Layout` + `Level10LayoutTests` (9/9, không chồng lấn, chỉ vùng nối mới kề nhau, flood fill khi cổng + container mở; không tới R2 khi cổng đóng, không tới R5 khi container chặn; ô nước không walkable). Files: `Editor/Level10Layout.cs`, `Tests/EditMode/Level10LayoutTests.cs`
  - [x] Task 1.2: Builder phần tile + map layout + `BatchCommands.BuildLevel10`/`CaptureLevel10` + `ConfigureCampaign`. Files: `Editor/Level10SceneBuilder.cs`, `Editor/BatchCommands.cs`
  - [x] Task 1.3: Sprite ca nô `boat.png` từ `skiff.png` (script đổi màu, QC như Màn 7). Files: `Tools/recolor_boat.py`, `Art/Environment/City/Props/boat.png`, `Art/Environment/City/Props/props.json`
  - [x] Task 1.4: Nội dung room: cổng (obj 1), tủ ký gửi (obj 2), cần cẩu + container chặn/hạ (obj 3), container đồng bọn → `boat_key` + checkpoint `after-boat-key` (obj 4), ca nô (obj 5), mê cung container R2, 4 `dumpster`, 1 camera R3, 5 support. Test hành lang trống. Files: `Editor/Level10SceneBuilder.cs`, `Tests/EditMode/Level10LayoutTests.cs`
  - [x] Task 1.5: 6 cảnh sát + 1 cảnh sát cầu tàu (tắt sẵn); điểm tuần tra trên ô room; dịch mô tả `Level10_Objectives`. Files: `Editor/Level10SceneBuilder.cs`, `Data/Level10_Objectives.asset`
  - [ ] Checkpoint 1: EditMode pass; build sạch; ghost run đi hết 5 objective → màn hình chiến thắng.

- [ ] Phase 2: Finale 60 giây
  - [ ] Task 2.1: `FinaleCountdown` + `FinaleMath` + EditMode test (bắt đầu đúng 60 s, hết giờ phát sự kiện một lần, reset về 60 s khi retry, dừng khi objective 5). Files: `Runtime/Gameplay/FinaleCountdown.cs`, `Runtime/Gameplay/ForestGameplayResetter.cs`, `Tests/EditMode/FinaleCountdownTests.cs`
  - [ ] Task 2.2: Báo động toàn khu (giữ Nghi ngờ suốt finale), bật cảnh sát cầu tàu, `alarm_light` nhấp nháy, `music.chase`; builder gắn vào scene. Files: `Runtime/Gameplay/FinaleCountdown.cs`, `Editor/Level10SceneBuilder.cs`
  - [ ] Task 2.3: Đồng hồ trên HUD. Files: `Runtime/UI/GameHudController.cs`
  - [ ] Checkpoint 2: EditMode + PlayMode pass; PlayMode: đứng yên sau objective 4 → hết giờ → bị bắt → retry ở `after-boat-key` với 60 s và còn `boat_key`.

- [ ] Phase 3: QA route và phá đảo
  - [ ] Task 3.1: `city-10` trong `QaRoutes`; `Ghost_Level10`, `Stealth_Level10` (finale dùng `energy_drink`, tới ca nô < 60 s). Files: `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/LevelAcceptanceTests.cs`
  - [ ] Task 3.2: `CampaignContinuityTests` chạy liền Màn 7 → 10, kết thúc bằng `CampaignCompleted`; vào Màn 10 còn `port_pass`, quẹt cổng thì mất. Files: `Tests/PlayMode/CampaignContinuityTests.cs`
  - [ ] Checkpoint 3: Toàn bộ EditMode + PlayMode pass; ảnh overview Màn 10 đã duyệt; chơi tay Màn 9 → 10 tới màn hình chiến thắng.

## Rủi ro

| Rủi ro | Mức | Giảm thiểu |
|---|---|---|
| 60 s quá dễ/khó với quãng ~60 m | Trung bình | Đo thời gian route QA; chỉnh vị trí container đồng bọn (hỏi trước khi đổi 60 s) |
| Retry giữa finale không reset đồng hồ/báo động | Cao | Reset qua `ForestGameplayResetter`; test Checkpoint 2 |
| Bật GameObject guard giữa chừng làm `GuardBrain` lỗi | Thấp | Test PlayMode; fallback: guard đứng sẵn ngoài tầm, chỉ đổi route |

## Verification

Mỗi checkbox: test Unity batch pass rồi mới tick. Cuối plan: `Stealth_Level10`, test hết giờ, `CampaignContinuityTests`
7 → 10 pass; chơi tay toàn Map 3 trong Editor tới màn hình chiến thắng.
