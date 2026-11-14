# Plan: Màn 7 – Khu ổ chuột

Spec: `Docs/_specs/level07-shanty-town.md` · Branch: `feat/create-map-3`

Các quyết định đã chốt: làm map trước, người dân và chủ tiệm sau · chủ tiệm là một script riêng nhỏ · người dân và
chủ tiệm tạm dùng hình Guard đổi màu, sprite thật để Phase 4.

## Quy trình mỗi checkbox

1. Làm xong việc, tự chạy test Unity (hook `phase-push.sh` không nhận ra project Unity nên không chạy test):
   - EditMode: `Unity -batchmode -projectPath <repo> -runTests -testPlatform EditMode -testResults <tmp>/edit.xml`
   - PlayMode (từ Phase 2): như trên với `-testPlatform PlayMode`
   - Dựng scene: `Unity -batchmode -quit -projectPath <repo> -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevel07`
2. Pass thì tick → hook báo `[phase-push]` → Claude commit theo skill `hook-commit` và push lên branch hiện tại.
   Không stage `.vscode/settings.json`, `Breakout-Isle.slnx`, `Assets/Screenshots.meta`.

## Quyết định kiến trúc

- Toạ độ room và hành lang nằm ở một class dữ liệu `Editor/Level07Layout.cs` (RectInt + danh sách cạnh nối).
  Builder và test layout cùng đọc từ đó, nên spec, code và test không lệch nhau.
- Builder `Editor/Level07SceneBuilder.cs` theo khuôn `Level06SceneBuilder` và chỉ gọi API `LevelKit` có sẵn:
  `Room`, `SurroundWithWalls`, `Prop`, `Hiding`, `QuestPickup`, `QuestAction`, `Guard`, `DarkZone`, `SupportPickup`,
  `Checkpoint`, `AutoAdvance`, `Layout`/`Finish`.
- Đổi trang phục: thêm field tuỳ chọn `outfitId` vào `QuestPickup`; khi nhặt thành công thì gọi
  `LevelSession.SetOutfit`. Outfit đã có sẵn trong save (`SaveSystem.outfitId`) và được mang sang màn sau
  (`CampaignTransitionService`), nên không phải viết thêm phần lưu.
- Ở Phase 1–2 chưa có chủ tiệm. Objective `pawnshop_owner_distracted` tạm hoàn thành bằng `QuestAction`
  "Xô đổ thùng hàng" ở R4. Hành động đó phát tiếng động `NoiseSystem.Emit`, nên cảnh sát gần đó vẫn nghe thấy.
  Phase 3 thay bằng chủ tiệm thật.
- Người dân (`CivilianWitness`) và chủ tiệm (`PawnshopOwner`) là 2 class runtime mới. Khi báo động, cả hai gọi hàm
  có sẵn `GuardBrain.TriggerAlarm(pos, 15f)`. Nghi ngờ do ném đồ lấy từ event `SupportItemController.ProjectileLaunched`.
  Nghi ngờ do chạy nhanh cần thêm property `PlayerMotor.IsSprinting` (hiện đang là biến cục bộ `sprinting`).

## Phase

- [x] Phase 1: Dựng map và đồ, đi hết màn được (chưa có người dân/chủ tiệm)
  - [x] Task 1.1: `Level07Layout` (8 room, 9 hành lang, đồ thị nối) + EditMode test `Level07LayoutTests`: mỗi hành lang chạm đúng 2 room đã nối; vùng không nối cách nhau ≥ 1 ô; flood fill từ R0 tới đủ 8 room. Files: `Editor/Level07Layout.cs`, `Tests/EditMode/Level07LayoutTests.cs`
  - [x] Task 1.2: `Level07SceneBuilder`, phần tile: sàn và tường theo theme từng room, boundary 50×36, map layout Tab/minimap 8 room với tên tiếng Việt; thêm `BatchCommands.BuildLevel07` và đưa `Level07_ShantyTown` vào `ConfigureCampaign`. Kiểm tra: build scene không lỗi, 0 missing sprite, ảnh `SceneOverviewCapture` khớp sơ đồ trong spec. Files: `Editor/Level07SceneBuilder.cs`, `Editor/BatchCommands.cs`
  - [x] Task 1.3: `QuestPickup.outfitId` → `SetOutfit`, kèm EditMode test: nhặt `civilian_clothes` thì outfit đổi thành `civilian`; capture rồi restore snapshot vẫn giữ outfit. Files: `Runtime/Gameplay/QuestPickup.cs`, `Editor/LevelKit.cs`, `Tests/EditMode/PlayerOutfitAnimatorTests.cs`
  - [x] Task 1.4: Đặt nội dung từng room theo bảng trong spec: dây phơi và quần áo (R1); thùng rác trốn và support (R0, R2); sạp, đèn đường, chai (R3); quầy, thùng hàng tạm, chìa két (R4); két `pawn_safe_00/01` cho `cipher_note` và checkpoint `after-cipher` (R5); vùng tối và nước tăng lực (R6); nắp cống `manhole_00..03` + `AutoAdvance` (R7). Kiểm tra: không có object gameplay nào nằm trong rect của hành lang. Files: `Editor/Level07SceneBuilder.cs`, `Tests/EditMode/Level07LayoutTests.cs`
  - [x] Task 1.5: 4 cảnh sát (tuần tra R1, R2, vòng R3, gác R7 — lính C2/R0 trong spec chuyển sang R1 vì C2 là lối bắt buộc của đường cửa sau và R0 là điểm spawn). Điểm tuần tra chỉ nằm trên ô room, có test. Files: `Editor/Level07SceneBuilder.cs`
  - [x] Checkpoint 1: EditMode pass hết (74/74); scene build sạch; chạy tự động (ghost run, tắt lính) đi hết 5 objective và kết thúc chapter (Màn 8 chưa có scene).

- [x] Phase 2: QA route và chuyển màn
  - [x] Task 2.1: Thêm `city-07` vào `QaRoutes` (spawn `city-07-start`, tuyến cửa trước); `LevelAcceptanceTests` thêm `Ghost_Level07`, `Stealth_Level07`. Files: `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/LevelAcceptanceTests.cs`
  - [x] Task 2.2: Tuyến cửa sau (vào: R2 → R6 → C7 → R5; ra: qua tiệm và quảng trường) là QA route thứ hai, test `Stealth_Level07_BackDoor`. Files: `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/LevelAcceptanceTests.cs`
  - [x] Task 2.3: Test checkpoint `after-cipher`: restore giữ outfit thường, `cipher_note`, két đã mở, chìa đã dùng. Sang Màn 8 chỉ còn `cipher_note`. Files: `Tests/PlayMode/CampaignContinuityTests.cs`
  - [x] Checkpoint 2: EditMode và PlayMode pass, cả `Stealth_Level07` lẫn tuyến cửa sau không softlock.

- [x] Phase 3: Người dân và chủ tiệm (hình tạm: Guard đổi màu)
  - [x] Task 3.1: `PlayerMotor.IsSprinting` + `CivilianWitness`: vùng nhìn 120°/5 m chặn bởi `LevelKit.VisionMask`; đếm 2 s liên tục khi thấy đồ tù, chạy nhanh hoặc ném đồ, rồi gọi `GuardBrain.TriggerAlarm(pos, 15)`. Mặc đồ thường chỉ tắt nghi ngờ do trang phục. EditMode test cho logic đếm 2 s (tách thành hàm thuần như `GuardDetectionMath`). Files: `Runtime/Gameplay/CivilianWitness.cs`, `Runtime/Gameplay/PlayerMotor.cs`, `Tests/EditMode/CivilianWitnessTests.cs`
  - [x] Task 3.2: `LevelKit.Civilian(...)`: dùng animator Guard, `SpriteRenderer.color` tông dân thường, icon "!" khi đang đếm. Đặt 1 người ở R1 và 2 người ở R3; người dân không đi qua hành lang. Files: `Editor/LevelKit.cs`, `Editor/Level07SceneBuilder.cs`
  - [x] Task 3.3: `PawnshopOwner`: đứng sau quầy; nghe `NoiseSystem.Emitted` trong tiệm thì đi tới điểm đó, đứng ~6 s rồi quay về; lúc rời quầy thì `CompleteObjective("pawnshop_owner_distracted")`. Dùng chung logic hô hoán với `CivilianWitness`. Bỏ `QuestAction` "thùng hàng" tạm thời. Kèm EditMode test cho state đứng quầy → kiểm tra → quay về. Files: `Runtime/Gameplay/PawnshopOwner.cs`, `Editor/Level07SceneBuilder.cs`, `Tests/EditMode/PawnshopOwnerTests.cs`
  - [x] Task 3.4: Cập nhật QA route Màn 7: ném đồ đánh lạc hướng chủ tiệm, tránh tầm nhìn người dân. Cả hai tuyến nhặt lon thiếc ở R1 rồi ném ra sàn tiệm từ góc trong quầy. (Chủ tiệm nghe event mới `NoiseSystem.ItemLanded` thay cho `Emitted`, vì lon/đá dùng `EmitNearest` và tiếng bước chân cũng phát `Emitted`.) Files: `Runtime/QA/QaRoutes.cs`
  - [x] Checkpoint 3: EditMode và PlayMode pass; chơi thử thấy người dân báo động đúng sau 2 s, mặc đồ thường đi bộ thì không bị báo, chủ tiệm rời quầy khi nghe ném đồ.

- [ ] Phase 4: Sprite thật cho người dân và chủ tiệm
  - [x] Task 4.1: Sinh ≥ 3 ngoại hình người dân và 1 chủ tiệm, 8 hướng, idle/walk, qua 6 bước QC trong `art-style.md`. Làm bằng code (đổi bảng màu từ sheet Guard, xoá phù hiệu, alpha nhị phân) vì không có công cụ sinh ảnh AI. Files: `Tools/recolor_civilians.py`, `Art/Characters/Civilian01..03/`, `Art/Characters/PawnOwner/`
  - [x] Task 4.2: Animator override cho người dân và chủ tiệm; `LevelKit.Civilian` dùng sprite thật thay cho Guard đổi màu. (Dùng lại `DirectionalNpcAnimationBuilder` tạo controller idle/walk riêng mỗi ngoại hình, cùng tham số `GuardMode`, thay vì override.) Files: `Editor/GuardAnimationBuilder.cs`, `Editor/LevelKit.cs`, `Editor/Level07SceneBuilder.cs`, `Animations/Civilian*/`, `Animations/PawnOwner/`
  - [ ] Checkpoint 4: Toàn bộ test pass; ảnh so sánh cạnh Guard/Rook không lạc tông; spec cập nhật trạng thái G1–G3.

## Rủi ro

| Rủi ro | Mức | Giảm thiểu |
|---|---|---|
| Lính gác cố định ở R7 chặn lối thoát bắt buộc | Trung bình | Thêm vùng tối hoặc thùng rác cạnh nắp cống; `Stealth_Level07` phải pass |
| Hook commit kèm file IDE do Unity sinh | Thấp | Kiểm tra `git status` trước mỗi lần tick; hoàn tác `.vscode/settings.json` |
| Unity batch test chậm (vài phút mỗi lần tick) | Thấp | Chỉ chạy PlayMode từ Phase 2 trở đi |
| Hình Guard đổi màu dễ nhầm với cảnh sát | Trung bình | Tông màu ấm, icon riêng; Phase 4 thay sprite thật |

## Verification

- Mỗi checkbox: test Unity batch pass rồi mới tick; hook tự commit `level07-shanty-town: <checkbox>` và push lên `plan/level07-shanty-town`.
- Cuối plan: `Stealth_Level07`, tuyến cửa sau và `CampaignContinuityTests` đều pass; chơi tay Màn 6 → 7 → 8 trong Editor.
