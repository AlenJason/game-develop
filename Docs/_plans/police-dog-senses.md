# Plan: police-dog-senses — chó có tầm nhìn, đuổi và cắn giữ chân (C2)

> Spec: `Docs/_specs/police-dog-senses.md`. Nhánh: `plan/police-dog-senses`.
> Bản lưu trong repo của plan đã duyệt.

## Context

`PoliceDogBrain` hiện chỉ có mũi: lần theo dấu mùi, dừng đánh hơi 0.7s ở mỗi dấu, sủa thì gọi guard tới **vị trí con
chó**. Chó không nhìn thấy Rook, không đuổi theo, chạm vào Rook cũng không có gì xảy ra. Kết quả là chó chỉ như một chuông
báo động chạy chậm.

Mục tiêu theo spec:
- Chó có hình nón nhìn.
- Thấy Rook thì đuổi (Chase).
- Chạm Rook thì cắn giữ chân 1.5s và gọi guard đuổi ngay (C2). Chó không tự bắt.
- Mọi báo động trỏ về vị trí Rook hoặc dấu mùi mới nhất.
- Hiện hình nón nhìn của chó trên màn hình.

4 câu hỏi mở trong spec chưa được trả lời. Plan dùng **giá trị mặc định của spec**:
- Vùng tối: chó chỉ thấy Rook trong 1.5m.
- Lúc thấy Rook: `TriggerAlarm` (guard nghi ngờ).
- Số liệu: tầm 4m, góc 100°, giữ chân 1.5s, chó đứng 3s, hồi chiêu cắn 5s.
- Giữ nguyên việc đánh hơi 0.7s ở mỗi dấu khi Track.

Tất cả đều là `[SerializeField]` nên chỉnh lại được sau trong Inspector.

## Chuẩn bị nhánh

- Nhánh hiện tại là `plan/objective-order`. Plan đó đã xong hết checkbox nhưng còn 1 commit chưa merge (`dfb13ca`).
- Tạo nhánh `plan/police-dog-senses` từ HEAD hiện tại, để không tick checkbox trên nhánh của plan khác.
- Commit riêng 3 thứ trước khi bắt đầu: spec, plan và `PlayLevel04` trong `Editor/BatchCommands.cs`. Các file `.vscode`,
  `_Recovery`, `note.txt` của bạn thì không đụng tới.

## Thiết kế chính

- **Logic thuần** đặt trong `Runtime/Gameplay/PoliceDogSenses.cs` (mới), viết theo kiểu `GuardDetectionMath` để unit test
  không cần scene:
  - `CanSee(dog, facing, rook, range, angle, rookHidden, rookInDark, lineBlocked)`
  - `ShouldBite(distance, biteRange, rookHidden, rookCaptured, now, nextBiteAt)`
  - enum `DogState { Roam, Chase, Bite }`. `Roam` gộp Patrol và Track vì hai hành vi đó vẫn do code mũi có sẵn tự
    chọn (có dấu mùi thì Track, không thì Patrol).
  - `NextState(...)` gom luật chuyển trạng thái. Eat vẫn do nhánh thịt có sẵn xử lý và được ưu tiên trước.
- **`ScentTrailSystem.TryGetNewest(position, radius, now, out Breadcrumb)`**: duyệt `Trail` từ cuối về đầu, gọi `Expire`
  trước. Dùng khi chó quay lại Track sau khi mất dấu, và khi xác định vị trí báo động lúc Track.
- **`PoliceDogBrain.Update`**, thứ tự ưu tiên:
  1. Thịt (giữ nguyên code `:69-117`).
  2. Bite.
  3. Kiểm tra mắt (`CanSee`). Thấy Rook thì vào Chase.
  4. Chase: `MoveToward(rookPos hoặc lastSeen)`.
  5. Track (giữ nguyên `:120-147`).
  6. Patrol.

  `_barkUntil` và `_sniffUntil` giữ nguyên vị trí ngay sau nhánh thịt.
- **Dùng lại code có sẵn, không viết mới:**
  - `GuardBrain.TriggerAlarm` / `ChaseFrom` (`GuardBrain.cs`)
  - `PlayerMovementModifiers.ApplyRoot` (`PlayerMovementModifiers.cs:44`)
  - `PlayerStealthZone.IsInDarkZone`
  - `GuardDetectionMath.DarkZoneSightRange`
  - `GuardVisionIndicator.SetView / SetObstacleMask`
  - `AudioService.PlayAt("animal.dog.bark", …)`
  - `MoveToward` / `StopMoving` của chính chó
- **Raycast nhìn** dùng field mới `sightObstacles` (chỉ `VisionMask`). Giữ `obstacleMask` (tường + nước) cho tìm đường.
- **`BarkAndAlertGuards(Vector2 alertAt)`** nhận vị trí báo động làm tham số. `NoiseSystem.Emit` vẫn phát từ vị trí chó.

## Task list

- [x] Phase 0: Chuẩn bị
  - [x] Task 0.1: Tạo nhánh `plan/police-dog-senses`, chép plan vào `Docs/_plans/police-dog-senses.md`, commit spec +
    plan + `PlayLevel04`.

- [x] Phase 1: Logic thuần (EditMode, chưa đổi hành vi game)
  - [x] Task 1.1: `ScentTrailSystem.TryGetNewest` + test trong `Tests/EditMode/PoliceDogSensesTests.cs`.
    - Nhận: trả về dấu mới nhất trong bán kính; bỏ dấu hết hạn hoặc ngoài bán kính; trả `false` khi rỗng.
  - [x] Task 1.2: `PoliceDogSenses.CanSee` + `ShouldBite` + test.
    - Nhận: các ca trong spec phần Testing (tầm, góc, bị chặn, trốn, vùng tối ≤ 1.5m, hồi chiêu, đã bị bắt).
  - [x] Task 1.3: `DogState` + `PoliceDogSenses.NextState` + test.
    - Nhận: Track + thấy → Chase. Chase mất dấu ≥ 3s → Track. Chase + đủ gần + hết hồi chiêu → Bite. Bite hết 3s →
      Chase (còn thấy) hoặc Track.
  - [x] Checkpoint 1: EditMode pass hết, kể cả `ForestGameplayTests`.

- [x] Phase 2: Gắn vào `PoliceDogBrain`
  - [x] Task 2.1: Thêm field (`player`, `sightObstacles`, `visionRange`, `visionAngle`, `loseSightSeconds`) + nhánh mắt
    và Chase.
    - Vào Chase thì sủa + `TriggerAlarm(rookPos)`.
    - Mất dấu 3s thì về Track bằng `TryGetNewest`, đặt `_lastReachedScentId` = id dấu đó − 1.
    - Rook trốn trong lúc đang thấy thì chạy tới nơi trốn, sủa, `TriggerAlarm(spotPos)`, rồi về Track.
    - Tôn trọng `GuardBrain.SensesDisabled`. Thịt vẫn ưu tiên hơn.
  - [x] Task 2.2: Bite (C2).
    - Field `biteRange`, `biteRootSeconds`, `biteRecoverSeconds`, `biteCooldownSeconds`.
    - Khi cắn: `ApplyRoot`, `ChaseFrom(rookPos, guardAlertRadius)`, âm thanh, `DogMode` = 4.
    - Không bao giờ gọi `Capture()`.
  - [x] Task 2.3: Báo đúng chỗ khi Track (`BarkAndAlertGuards(newestCrumbPos)`) + `ResetTransientState` xoá trạng thái mới.
  - [x] Task 2.4: PlayMode test `Tests/PlayMode/PoliceDogSensesPlayTests.cs`, dựng cảnh nhỏ 1 chó + 1 guard + Rook:
    - Thấy Rook → Chase, và guard được gọi tới vị trí Rook.
    - Chạm Rook → Rook bị root, guard vào Chase, `IsCaptured == false`.
    - Rook trốn → chó không cắn.
    - Ném thịt khi chó đang Chase → chó đi ăn.
    - Retry → chó về Patrol.
  - [x] Checkpoint 2: EditMode + test PlayMode mới pass.

- [ ] Phase 3: Hiển thị + scene
  - [x] Task 3.1: Chó gọi `visionIndicator.SetView(...)` mỗi frame. Ánh xạ trạng thái: Patrol/Track → `Patrol`,
    Chase → `Chase`, Bite → `Alert`.
    - `LevelKit.Dog(...)` gán `sightObstacles = VisionMask` và thêm `GuardVisionIndicator`.
  - [x] Task 3.2: Build lại Màn 5, 6, 9 (`BatchCommands.BuildLevel05/06/09`). Sau đó hoàn tác phần churn của
    `Guard.controller` / `PoliceDog.controller` nếu builder làm đổi chúng.
  - [ ] Checkpoint 3: `LevelAcceptanceTests` + `CampaignContinuityTests` pass.
    - Nếu bot ở Màn 5/6/9 bị chó cắn làm hỏng route (`Runtime/QA/QaRoutes.cs`): **dừng lại hỏi bạn** trước khi sửa route.

- [ ] Phase 4: Kiểm tra tay
  - [ ] Task 4.1: Bạn chơi Màn 5 và Màn 9, xác nhận:
    - Thấy hình nón nhìn của chó.
    - Bị phát hiện khi đứng lộ trước chó.
    - Bị cắn thì đứng yên khoảng 1.5s và guard lao tới.
    - Thoát được bằng trốn, lội nước, ném thịt.

## File chính

| File | Thay đổi |
|---|---|
| `Assets/BreakoutIsle/Runtime/Gameplay/PoliceDogSenses.cs` | **mới**, logic thuần |
| `Assets/BreakoutIsle/Runtime/Gameplay/PoliceDogBrain.cs` | Chase/Bite, mắt, báo đúng chỗ, reset, field mới |
| `Assets/BreakoutIsle/Runtime/Gameplay/ScentTrailSystem.cs` | `TryGetNewest` |
| `Assets/BreakoutIsle/Editor/LevelKit.cs` | `Dog(...)` gán `sightObstacles` + indicator |
| `Assets/BreakoutIsle/Scenes/Level05_Swamp.unity`, `Level06_RangerStation.unity`, `Level09_NightMarket.unity` | build lại |
| `Assets/BreakoutIsle/Tests/EditMode/PoliceDogSensesTests.cs` | **mới** |
| `Assets/BreakoutIsle/Tests/PlayMode/PoliceDogSensesTests.cs` | **mới** |

## Verification

Đóng Unity Editor trước, rồi chạy `$U` = `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`:

```
$U -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/edit.xml -logFile Logs/edit.log
$U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "PoliceDogSensesTests" -testResults Logs/dog.xml -logFile Logs/dog.log
$U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "LevelAcceptanceTests|CampaignContinuityTests" -testResults Logs/acc.xml -logFile Logs/acc.log
```

Sau mỗi checkbox: tick ngay khi đã kiểm thử → hook `phase-push` chạy test → commit theo `hook-commit` → push lên nhánh
`plan/police-dog-senses`.

## Rủi ro

| Rủi ro | Mức | Cách xử lý |
|---|---|---|
| Bot QA ở Màn 5/6/9 bị cắn và trễ route | Trung bình | Phát hiện ở Checkpoint 3, hỏi bạn trước khi sửa `QaRoutes` |
| Chó (7 m/s) nhanh hơn Rook chạy (6 m/s) nên quá khó | Trung bình | Hồi chiêu cắn và thời gian chó đứng là field Inspector, chỉnh sau playtest |
| Builder làm đổi file `.controller` | Thấp | Hoàn tác sau khi build (giống các plan trước) |
| `GuardVisionIndicator` chỉ nhận `GuardState` | Thấp | Ánh xạ trạng thái, không sửa indicator |
