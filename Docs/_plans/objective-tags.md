# Plan: Nhiệm vụ theo tag – class Quest theo từng màn

Spec: `Docs/_specs/objective-tags.md` · Branch: `plan/objective-tags` (tách từ `plan/level10-quest-rework`)

## Quy trình mỗi checkbox

Đóng Unity Editor rồi chạy test batch (lệnh trong spec). Hoàn tác churn `Guard.controller`, `PoliceDog.controller`,
`RookPrison.controller`, `RookPlayer.prefab`. Không stage `.vscode/settings.json`, các file dở của việc khác
(`GuardBrain.cs`, `DirectPlayCarryover.cs`, `GuardSensesCheat.cs`, tile Blend mới, ảnh art-style bị xoá).

## Quyết định kiến trúc

- `Runtime/Quests/` trong assembly `BreakoutIsle.Runtime`; `Quest` đổi ngầm sang `string` để API cũ (`QuestAction`,
  `Gate`, `Chest`, `Reveal`, `Checkpoint`, `QuestPickup`…) không phải đổi chữ ký.
- `Quest.ToStep()` → `ObjectiveStepDefinition` (`after` → `requiredCompletedObjectiveIds`, `prerequisiteId` để trống).
- `QuestAssetWriter` (Editor) ghi `steps` của asset; `LevelKit.Begin` nhận `Quest[]` thay mảng mô tả.
- Luật mở khoá đổi trong `ObjectiveProgress` (một chỗ, mọi màn đi qua).

## Phase

- [ ] Phase 1: Lõi
  - [ ] Task 1.1: `Quest`, `QuestTag`, `QuestBook` + test luật tag. Files: `Runtime/Quests/Quest.cs`, `Runtime/Quests/QuestBook.cs`, `Tests/EditMode/QuestTests.cs`
  - [ ] Task 1.2: Luật mở khoá mới, `Status()`, `MissingFor()`, bỏ `canCompleteOutOfOrder`; sửa test. Files: `Runtime/Gameplay/ObjectiveProgress.cs`, `Runtime/Gameplay/ObjectiveStepDefinition.cs`, `Tests/EditMode/ObjectiveProgressTests.cs`
  - [ ] Task 1.3: `QuestAssetWriter`; `LevelKit.Begin(Quest[] …)`. Files: `Editor/QuestAssetWriter.cs`, `Editor/LevelKit.cs`
  - [ ] Checkpoint 1: EditMode pass.

- [ ] Phase 2: Khai báo nhiệm vụ từng màn
  - [ ] Task 2.1: `Level01..05Quests.cs`; kiểm từng dòng "Tự do" trong scene; builder + QA route + test dùng class. Files: `Runtime/Quests/Level01..05Quests.cs`, `Editor/Level01..05SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`, test liên quan
  - [ ] Task 2.2: `Level06Quests.cs`, `Switch0607Quests.cs`, `Level07..09Quests.cs`; như trên. Files: tương ứng
  - [ ] Task 2.3: `Level10Quests.cs`; như trên. Files: `Runtime/Quests/Level10Quests.cs`, `Editor/Level10SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`, `Tests/*/Level10*`
  - [ ] Task 2.4: Ghi lại toàn bộ asset (`QuestAssetWriter.WriteAll`) + test asset khớp class; grep không còn chuỗi id ngoài `Quests/`. Files: `Data/*_Objectives.asset`, `Tests/EditMode/QuestTests.cs`
  - [ ] Checkpoint 2: build lại 11 scene sạch; EditMode + PlayMode pass.

- [ ] Phase 3: Phản hồi cho người chơi
  - [ ] Task 3.1: Tin nhắn lý do khi `CompleteObjective` thất bại. Files: `Runtime/Gameplay/LevelSession.cs`, `Runtime/UI/GameHudController.cs`, test
  - [ ] Task 3.2: Tab nhiệm vụ `✓ / □ / ✕ + điều kiện`. Files: `Runtime/UI/GameHudController.cs`, test
  - [ ] Checkpoint 3: EditMode + PlayMode toàn bộ pass; chơi thử Màn 10 (cần cẩu/chìa đồn trước cuốc chim; cổng cầu tàu báo thiếu chìa ca nô).

- [ ] Phase 4: Tài liệu
  - [ ] Task 4.1: Cập nhật `CampaignObjectives.md` và spec các màn trỏ tới `Runtime/Quests/`. Files: `Docs/CampaignObjectives.md`, `Docs/_specs/level*.md`
  - [ ] Checkpoint 4: tài liệu khớp code.
