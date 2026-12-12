# Plan: objective-order — nhiệm vụ làm trước được và nhiệm vụ theo chuỗi

> Spec: `Docs/_specs/objective-order.md`. Nhánh: `plan/objective-order`.

## Context

Hiện tại mỗi nhiệm vụ có 5 cách chồng chéo để quy định thứ tự (`prerequisiteId`, `requiredCompletedObjectiveIds`,
`canCompleteOutOfOrder`, `optional`, `sequenceGroupId`). Thêm vào đó, `ObjectiveProgress.TryComplete` còn một luật ngầm:
nhiệm vụ phải là bước đầu tiên chưa xong trong danh sách. Hệ quả là gần như mọi màn thành một chuỗi thẳng, tab nhiệm vụ
chỉ có □/✓, và khi bị khoá người chơi chỉ nhận câu chung "Chưa đủ vật phẩm hoặc điều kiện.".

Mục tiêu:
- Chỉ còn một mô hình phụ thuộc là `requires` cộng vật phẩm cần có. Nhiệm vụ không cần gì là **Tự do**.
- Mỗi nhiệm vụ có ba trạng thái: Khoá / Làm được / Xong.
- Tab nhiệm vụ chia hai phần "LÀM BẤT CỨ LÚC NÀO" và "CHUỖI NHIỆM VỤ" (có đánh số).
- Báo đúng lý do khi bị khoá.
- Save cũ vẫn dùng được.

Các quyết định bạn đã chọn:
- 5 dòng ⚠: kiểm tra trong scene rồi mới quyết.
- Phần chuỗi có đánh số.
- Không thêm gợi ý nhiệm vụ vào khung HUD.
- Commit các thay đổi cũ trước khi bắt đầu.

## Thiết kế chính

- **`ObjectiveStepDefinition`:** thêm `string[] requires`, bỏ 3 trường cũ.
  - Trong lúc chuyển đổi (Phase 1), "phụ thuộc thực tế" của một nhiệm vụ = `requires` ∪ `prerequisiteId` ∪
    `requiredCompletedObjectiveIds`, để game vẫn chạy được giữa các bước.
  - Phase 2 dời dữ liệu sang `requires` rồi mới xoá trường cũ.
- **`ObjectiveProgress`** (`Runtime/Gameplay/ObjectiveProgress.cs`):
  - Thêm enum `ObjectiveStatus`, cùng các hàm `Status(id)`, `MissingFor(step)` (trả về id nhiệm vụ và id vật phẩm còn
    thiếu), `IsFree(step)`, `IsLevelComplete`.
  - `TryComplete` thành công khi nhiệm vụ đang `Available` và có đủ vật phẩm. Câu đố thứ tự giữ nguyên `NextSequenceStep`
    và `ResetSequence`.
  - Bỏ luật `Current != step` và bỏ `AllPriorOrderedStepsComplete`.
  - `ValidateDefinition` báo lỗi thêm với: id lạ trong `requires`, phụ thuộc vòng tròn, câu đố thứ tự có `requires`.
  - `Current` còn được giữ nếu bot hoặc test còn cần, nhưng không dùng để xét hoàn thành màn nữa.
- **Chỗ gọi:**
  - `LevelSession.cs:46` và `CampaignTransitionService.cs:17` dùng `IsLevelComplete`.
  - `LevelSession.CompleteObjective` (`:70`) báo lý do bằng `MissingFor`, theo thứ tự ưu tiên: `blockedMessage` riêng →
    "Cần: <vật phẩm>" → "Cần làm trước: <mô tả>".
- **Tên vật phẩm:** tách `VietnameseItem` (hiện là private trong `Runtime/UI/GameHudController.cs:512`) ra một class tĩnh
  dùng chung là `Runtime/Gameplay/QuestItemNames.cs`, để HUD và `LevelSession` cùng dùng.
- **Tab nhiệm vụ:** `RefreshObjectives` (`GameHudController.cs:446`) gọi một hàm tĩnh, thuần, có test được:
  `ObjectiveChecklistText.Build(progress, steps, itemName)`.
- **Chuyển dữ liệu:** dùng một script Python chạy một lần, sửa YAML của 11 file `Data/*_Objectives.asset`. Không build lại
  scene. Builder Màn 1 (`Editor/Level01SceneBuilder.cs:314`) khai báo bằng `requires`.

## Công việc

- [x] Phase 0: Chuẩn bị
  - [x] Task 0.1: Chạy EditMode. Commit riêng từng thay đổi đang dở lên `plan/map-props-update` (khung HUD, thanh thể lực
    vùng đỏ, X/chuột phải hủy ném) rồi push.
  - [x] Task 0.2: Tạo nhánh `plan/objective-order`. Lưu plan này vào `Docs/_plans/objective-order.md`. Cập nhật spec:
    điền câu trả lời cho các câu hỏi mở và đổi trạng thái thành "Đã duyệt".
  - [x] Checkpoint 0: đang ở đúng nhánh `plan/objective-order`, working tree sạch ngoài các file có sẵn không thuộc
    phiên này.

- [x] Phase 1: Lõi logic (viết test trước)
  - [x] Task 1.1: Thêm `requires`, `ObjectiveStatus`, `Status`, `MissingFor`, `IsFree`, `IsLevelComplete` (phụ thuộc
    thực tế gộp cả trường cũ). Test mới trong `Tests/EditMode/ObjectiveOrderTests.cs`:
    - nhiệm vụ Tự do có trạng thái `Available` ngay,
    - nhiệm vụ có `requires` bị `Locked` và liệt kê đúng điều còn thiếu,
    - thiếu vật phẩm thì `Locked`,
    - `IsLevelComplete` bỏ qua nhiệm vụ tuỳ chọn.

    File: `ObjectiveStepDefinition.cs`, `ObjectiveProgress.cs`, `ObjectiveOrderTests.cs`.
  - [x] Task 1.2: Luật hoàn thành mới cho `TryComplete`, luật restore mới cho `CanRestoreCompleted`, và các kiểm tra mới
    trong `ValidateDefinition`. Test:
    - nhiệm vụ Tự do làm lệch thứ tự được,
    - restore chấp nhận save lệch thứ tự hợp lệ và từ chối save thiếu `requires`,
    - validate bắt id lạ và vòng tròn,
    - test van Màn 8 cũ vẫn pass.

    File: `ObjectiveProgress.cs`, `ObjectiveOrderTests.cs`.
  - [x] Task 1.3: `LevelSession` và `CampaignTransitionService` dùng `IsLevelComplete`. Câu báo khoá có lý do. Tách
    `QuestItemNames`. Test câu báo khoá.

    File: `LevelSession.cs`, `CampaignTransitionService.cs`, `QuestItemNames.cs` (mới), `GameHudController.cs`,
    `ObjectiveOrderTests.cs`.
  - [x] Checkpoint 1: EditMode pass hết. `LevelAcceptanceTests` và `CampaignContinuityTests` pass.

- [x] Phase 2: Dữ liệu
  - [x] Task 2.1: Dời 11 asset và builder Màn 1 sang `requires` (`requires = prerequisiteId ∪
    requiredCompletedObjectiveIds`). Sửa fixture trong `Tests/EditMode/QuestSaveProgressTests.cs`. Hành vi chưa đổi.
  - [x] Task 2.2: Xoá `prerequisiteId`, `requiredCompletedObjectiveIds`, `canCompleteOutOfOrder` cùng code tương thích.
    Sau bước này grep trong `Runtime/`, `Editor/`, `Tests/`, `Data/` phải không còn kết quả nào.
  - [x] Task 2.3: Test cho cả 11 asset: load được, qua validate, và tập nhiệm vụ Tự do của từng màn khớp bảng trong spec
    (chưa tính các dòng ⚠).
  - [x] Checkpoint 2: EditMode pass. `LevelAcceptanceTests` và `CampaignContinuityTests` pass.

- [ ] Phase 3: Kiểm tra 5 dòng ⚠
  - [ ] Task 3.1: Xem trong builder hoặc scene, kèm overview, xem cổng nào đang chặn: Màn 2 chìa phòng giặt, Màn 4 xẻng,
    Màn 5 chòi canh, Màn 6 văn phòng trạm, Màn 9 phòng hồ sơ. Ghi kết quả vào bảng trong spec, gửi bạn và **chờ bạn
    duyệt**.
  - [ ] Task 3.2: Áp các dòng bạn duyệt thành Tự do: sửa asset, cập nhật test phân loại (2.3), và sửa `QaRoutes.cs` nếu
    route nào đổi.
  - [ ] Checkpoint 3: EditMode pass. `LevelAcceptanceTests` và `CampaignContinuityTests` pass.

- [ ] Phase 4: Giao diện tab nhiệm vụ
  - [ ] Task 4.1: `ObjectiveChecklistText.Build`:
    - Phần "LÀM BẤT CỨ LÚC NÀO" bị ẩn khi màn không có nhiệm vụ Tự do.
    - Phần "CHUỖI NHIỆM VỤ" đánh số 1, 2, 3…
    - Ký hiệu ✓ □ ✕, kèm "— cần: …" và "(tùy chọn)".

    `RefreshObjectives` gọi hàm này. Test EditMode kiểm tra nội dung chữ cho Màn 2 và Màn 10.

    File: `Runtime/UI/ObjectiveChecklistText.cs` (mới), `GameHudController.cs`, `ObjectiveOrderTests.cs`.
  - [ ] Task 4.2: Kiểm tra tay: chụp tab nhiệm vụ ở Màn 2 và Màn 10, gửi bạn duyệt. Nếu chữ tràn khung thì chỉnh cỡ chữ
    hoặc khung trong `BreakoutUiBuilder.cs` và trong scene.
  - [ ] Checkpoint 4: toàn bộ EditMode và PlayMode pass (`Level03Patrols` là lỗi có sẵn từ trước, ghi chú riêng). Bạn
    duyệt giao diện.

Mỗi checkbox được tick ngay khi việc đó xong và đã test. Hook `phase-push` chạy test, rồi mình commit và push lên
`plan/objective-order`.

## Rủi ro

| Rủi ro | Mức | Cách xử lý |
|---|---|---|
| Bỏ luật vị trí làm một nhiệm vụ thiếu khai báo bỗng làm được sớm | Trung bình | Đã soát: mọi bước không đứng đầu đều có `prerequisiteId`, cần vật phẩm, hoặc thuộc câu đố. Test phân loại 2.3 và bot 11 màn sẽ bắt |
| Save cũ không load được | Cao | Không đổi id. Luật restore mới lỏng hơn luật cũ. Có test restore |
| Sửa YAML asset sai định dạng | Trung bình | Script chạy một lần, xem diff, test 2.3 load cả 11 asset |
| Unity đang mở thì không chạy được batch test | Thấp | Hỏi bạn trước mỗi lần cần đóng Unity |

## Verification

- EditMode: `$U -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <out>.xml`
  (`$U` = `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`, Unity phải đóng).
- PlayMode: `-testPlatform PlayMode -testFilter "LevelAcceptanceTests|CampaignContinuityTests"`. Cuối plan chạy toàn bộ
  PlayMode.
- Grep 3 trường cũ: không còn kết quả.
- Kiểm tra tay: ảnh tab nhiệm vụ Màn 2 và Màn 10. Ở Màn 2, thử nhặt chìa phòng giặt trước khi cắt điện (nếu dòng ⚠ đó
  được duyệt), và thử tương tác với hòm khi chưa có chìa để thấy câu "Cần: …".
