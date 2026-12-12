# Spec: Nhiệm vụ làm trước được và nhiệm vụ theo chuỗi

> Trạng thái: **Đã duyệt**. Plan: `Docs/_plans/objective-order.md`.
> Thay cho `Docs/_specs/objective-tags.md` (đang bị xoá trong working tree). Spec này giữ nguyên ý tưởng chính của
> spec cũ, nhưng không tạo class `Quest` và không thêm mỗi màn một file `LevelNNQuests.cs`, để thay đổi gọn hơn.

## Giả định

1. Bản đồ đã tự chặn thứ tự chơi bằng cổng, cửa, hòm chỉ hiện ra sau một sự kiện… Phụ thuộc trong dữ liệu nhiệm vụ chỉ
   cần ghi lại điều logic game thật sự cần, cộng với các cổng mà bản đồ chặn, để tab nhiệm vụ không báo "làm được ngay"
   cho một việc đang nằm sau cổng khoá.
2. Nguồn dữ liệu vẫn là `Data/*_Objectives.asset`:
   - Màn 1 và 2: builder (`Level01SceneBuilder`, `Level02SceneBuilder`) tạo ra các bước nhiệm vụ.
   - Màn 3–10 và `Switch0607`: asset được sửa trực tiếp, builder chỉ ghi phần mô tả tiếng Việt.
3. Save chỉ lưu `id` nhiệm vụ. `id` giữ nguyên nên save cũ vẫn load được, không cần chuyển đổi.
4. Chuỗi van ở Màn 8 là **câu đố thứ tự**: làm sai thứ tự thì reset như hiện tại. Đây là cơ chế chơi, không phải phụ
   thuộc.

## Objective

**Vấn đề.**
- `ObjectiveStepDefinition` có tới 5 cách chồng chéo để quy định thứ tự: `prerequisiteId`,
  `requiredCompletedObjectiveIds`, `canCompleteOutOfOrder`, `optional`, `sequenceGroupId`.
- Ngoài ra còn một luật ngầm trong `ObjectiveProgress.TryComplete`: nhiệm vụ không bật `canCompleteOutOfOrder` thì phải
  là bước đầu tiên chưa xong trong danh sách.
- Hệ quả:
  - Gần như mọi màn thành một chuỗi thẳng, kể cả những việc thật ra làm trước được.
  - Tab nhiệm vụ chỉ có □/✓, người chơi không biết việc nào làm ngay được.
  - Tương tác sai lượt thì chỉ nhận câu chung "Chưa đủ vật phẩm hoặc điều kiện.".

**Xây dựng.**
1. **Một mô hình phụ thuộc duy nhất.** Mỗi nhiệm vụ khai báo:
   - `requires`: danh sách `id` nhiệm vụ phải xong trước.
   - `requiredQuestItemId`: vật phẩm cần có (giữ như hiện tại).
   - Bỏ luật theo vị trí trong danh sách.
2. **Hai loại suy ra tự động**, không cần khai báo thêm cờ nào:
   - **Tự do (làm trước được):** `requires` rỗng, không cần vật phẩm, không thuộc câu đố thứ tự.
   - **Theo chuỗi:** tất cả nhiệm vụ còn lại.
3. **Ba trạng thái** cho mỗi nhiệm vụ: `Locked` (Khoá) / `Available` (Làm được) / `Completed` (Xong). Kèm theo là danh
   sách điều kiện còn thiếu (nhiệm vụ nào, vật phẩm nào).
4. **Tab nhiệm vụ chia hai phần:**
   ```
   LÀM BẤT CỨ LÚC NÀO
     □ Tìm chìa khóa hòm trong phòng giặt
     ✓ Tắt điện ở phòng kỹ thuật
   CHUỖI NHIỆM VỤ
     □ 1. Mở hòm lấy chìa khóa cổng sân
     ✕ 2. Qua phòng giặt, mở cổng sân — cần: Chìa khóa cổng sân
   ```
   - Phần "LÀM BẤT CỨ LÚC NÀO" bị ẩn nếu màn không có nhiệm vụ Tự do.
   - Nhiệm vụ tuỳ chọn có thêm chữ "(tùy chọn)" như hiện tại.
   - Trong mỗi phần, nhiệm vụ giữ thứ tự như trong asset.
5. **Báo đúng lý do khi bị khoá.** Tương tác với vật đang bị khoá thì dòng trạng thái hiện:
   - "Cần: <tên vật phẩm>", hoặc
   - "Cần làm trước: <mô tả nhiệm vụ>".

   Nếu nhiệm vụ đã có `blockedMessage` riêng thì vẫn ưu tiên dùng câu đó.

**Người dùng:**
- Người chơi: biết việc nào làm ngay được, không bị kẹt, biết mình còn thiếu gì.
- Người dựng màn: khai báo phụ thuộc thật ở một chỗ, có test bắt lỗi khai báo.

## Mô hình dữ liệu

```csharp
[Serializable]
public sealed class ObjectiveStepDefinition
{
    public string id;
    [TextArea] public string description;
    [Tooltip("Objectives that must be completed first. Empty + no item + no sequence = free (doable any time).")]
    public string[] requires;
    [Tooltip("Optional objectives do not block the level or campaign completion.")]
    public bool optional;
    [Tooltip("Order puzzle (level 8 valves): completing a step out of turn resets the group.")]
    public string sequenceGroupId;
    public int sequenceIndex;
    public string requiredQuestItemId;
    public bool consumeRequiredItem;
    public string rewardQuestItemId;
    public string blockedMessage;
    public string completedMessage;
}
```

- **Bỏ** `prerequisiteId`, `requiredCompletedObjectiveIds` và `canCompleteOutOfOrder`.
- **Chuyển đổi một lần** cho 11 asset và hai builder Màn 1, 2:
  `requires = prerequisiteId ∪ requiredCompletedObjectiveIds`, sau đó áp bảng phân loại bên dưới.
- `ObjectiveProgress` có thêm:
  - `Status(id)`: trả về `Locked` / `Available` / `Completed`.
  - `MissingFor(id)`: danh sách điều kiện còn thiếu (id nhiệm vụ và id vật phẩm).
  - `IsFree(step)`: nhiệm vụ có phải loại Tự do không.
  - `IsLevelComplete`: mọi nhiệm vụ không tuỳ chọn đã xong. Thay cho các chỗ đang kiểm tra `Current == null` trong
    `LevelSession` và `CampaignTransitionService`.
- `TryComplete(id)` thành công khi và chỉ khi:
  - nhiệm vụ đang `Available`,
  - có đủ vật phẩm,
  - và nếu thuộc câu đố thứ tự thì phải đúng lượt. Sai lượt thì reset nhóm như hiện tại.
- `CanRestoreCompleted` (load save) chấp nhận một tập nhiệm vụ đã xong khi:
  - mọi nhiệm vụ trong tập có đủ `requires` cũng nằm trong tập,
  - và mỗi câu đố thứ tự là một đoạn liên tục tính từ bước đầu tiên.

  Bỏ kiểm tra theo vị trí trong danh sách (`AllPriorOrderedStepsComplete`).
- **Kiểm tra khai báo** (`ValidateDefinition`, chạy khi tạo `ObjectiveProgress` và trong test EditMode). Báo lỗi khi:
  - `id` bị trùng hoặc rỗng,
  - `requires` trỏ tới `id` không tồn tại hoặc trỏ vào chính nó,
  - có phụ thuộc vòng tròn,
  - nhiệm vụ trong câu đố thứ tự có `requires`.

## Phân loại từng màn (cần bạn duyệt)

Quy ước:
- **Tự do** = làm trước được.
- **sau X** = `requires` chứa X.
- **cần vật** = `requiredQuestItemId`.
- ⚠ = đề xuất khác với hiện tại, hoặc cần mở scene kiểm tra lại cổng chặn trước khi đổi.

| Màn | Nhiệm vụ | Đề xuất |
|---|---|---|
| 1 | find-spoon | Tự do |
| 1 | open-vent | cần vật: thìa |
| 1 | find-keycard | sau open-vent (thẻ nằm sau lỗ thông gió) |
| 1 | escape | cần vật: thẻ từ |
| 2 | power_cut | Tự do |
| 2 | laundry_chest_key_found | **Tự do** (đã duyệt) — đã kiểm: chìa luôn hiện trên sàn phòng giặt, không có cổng hay `Reveal` nào chặn (`Level02SceneBuilder.cs:211`) |
| 2 | yard_gate_key_found | sau power_cut (cắt điện thì hòm mới hiện ra) và laundry_chest_key_found + cần vật: chìa khóa hòm |
| 2 | yard_gate_opened | cần vật: chìa khóa cổng sân |
| 3 | wirecutters_found | Tự do |
| 3 | tower_power_a_off, tower_power_b_off | Tự do, tùy chọn |
| 3 | fence_cut | cần vật: kìm cắt |
| 3 | wall_climbed | sau fence_cut |
| 4 | map_piece_a/b/c_found | Tự do (3 nhiệm vụ) |
| 4 | burial_site_revealed | sau cả 3 mảnh bản đồ |
| 4 | shovel_found | sau burial_site_revealed — đã kiểm: xẻng chỉ hiện sau khi ghép bản đồ (`kit.Reveal`, `Level04SceneBuilder.cs:169`), giữ nguyên |
| 4 | buried_chest_dug | sau burial_site_revealed + cần vật: xẻng |
| 4 | bridge_key_found | sau buried_chest_dug |
| 4 | bridge_exit_opened | cần vật: chìa khóa cầu treo |
| 5 | dam_gate_lowered | Tự do |
| 5 | watchtower_chest_key_found | sau dam_gate_lowered — đã kiểm: chìa chỉ hiện sau khi hạ cửa đập (`kit.Reveal`, `Level05SceneBuilder.cs:145`), giữ nguyên |
| 5 | skiff_key_found | sau dam_gate_lowered (hòm nằm dưới nước) + cần vật: chìa khóa hòm |
| 5 | skiff_exit_opened | cần vật: chìa khóa xuồng |
| 6 | electric_fence_disabled | Tự do |
| 6 | station_gate_key_found | sau electric_fence_disabled — đã kiểm: văn phòng nằm trong khu trạm, chỉ vào được qua khe hàng rào điện đã ngắt, giữ nguyên |
| 6 | station_gate_opened | cần vật: chìa khóa cổng trạm |
| 6 | truck_escape_started | sau station_gate_opened |
| 7 | civilian_clothes_found | Tự do |
| 7 | pawnshop_owner_distracted | sau civilian_clothes_found (phải cải trang) |
| 7 | pawnshop_safe_key_found | sau pawnshop_owner_distracted |
| 7 | cipher_note_found | cần vật: chìa khóa két |
| 7 | city_transition_opened | cần vật: tờ mật mã |
| 8 | valve_a/b/c_opened | câu đố thứ tự `sewer-valves` (van A cần vật: tờ mật mã) — giữ nguyên |
| 8 | pickaxe_found | Tự do |
| 8 | pipe_door_opened | sau valve_c_opened |
| 8 | buried_chest_dug | sau pipe_door_opened + cần vật: cuốc chim |
| 8 | market_exit_key_found | sau buried_chest_dug |
| 8 | sewer_exit_opened | cần vật: chìa ống xả |
| 9 | market_cameras_disabled | Tự do |
| 9 | port_pass_found | **Tự do** (đã duyệt) — đã kiểm: thẻ nằm trên bàn phòng hồ sơ, không có cổng hay `Reveal` (`Level09SceneBuilder.cs:438`); camera chỉ làm việc lẻn vào khó hơn |
| 9 | harbor_gate_opened | sau port_pass_found và market_cameras_disabled (tắt camera vẫn bắt buộc để xong màn) + cần vật: thẻ bến cảng |
| 10 | harbor_access_opened | cần vật: thẻ bến cảng |
| 10 | pickaxe_found, container_route_opened, pier_gate_key_found | sau harbor_access_opened (nằm sau cổng cảng) |
| 10 | boat_key_found | sau container_route_opened + cần vật: cuốc chim |
| 10 | pier_gate_opened | sau boat_key_found + cần vật: chìa cổng cầu tàu |
| 10 | boat_escape_started | sau pier_gate_opened + cần vật: chìa ca nô |
| 6→7 | city_edge_reached (`Switch0607`) | Tự do |

Mỗi dòng ⚠ được kiểm tra trong scene (bot `QaAutopilot`, hoặc đi tay) trước khi đổi. Nếu cổng thật sự chặn thì giữ
nguyên phụ thuộc như hiện tại.

## Tech Stack

Unity 6000.6.6f1, C# runtime `BreakoutIsle.Gameplay`, uGUI `Text` cho HUD, NUnit qua Unity Test Framework (EditMode +
PlayMode).

## Commands

Chạy khi Unity Editor đã đóng (`$U` = `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`):

```
EditMode: $U -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <out>.xml -logFile <out>.log
PlayMode: $U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter "LevelAcceptanceTests|CampaignContinuityTests" -testResults <out>.xml -logFile <out>.log
Build Màn 2: $U -batchmode -quit -projectPath . -executeMethod BreakoutIsle.Editor.Level02SceneBuilder.Build -logFile <out>.log
```

## Project Structure

| File | Thay đổi |
|---|---|
| `Runtime/Gameplay/ObjectiveStepDefinition.cs` | thêm `requires`, bỏ 3 trường cũ |
| `Runtime/Gameplay/ObjectiveProgress.cs` | `Status`, `MissingFor`, `IsFree`, `IsLevelComplete`, luật hoàn thành, restore, validate |
| `Runtime/Gameplay/LevelSession.cs`, `CampaignTransitionService.cs` | dùng `IsLevelComplete`; câu báo khoá có lý do |
| `Runtime/UI/GameHudController.cs` | tab hai phần, ký hiệu ✓ □ ✕ + "cần: …"; tên vật phẩm lấy từ bảng tên đang dùng cho kho đồ |
| `Data/*_Objectives.asset` (11 file) | chuyển sang `requires` + áp bảng phân loại |
| `Editor/Level01SceneBuilder.cs`, `Editor/Level02SceneBuilder.cs` | khai báo bước theo `requires` |
| `Runtime/QA/QaRoutes.cs` | chỉ sửa nếu route nào đang dựa vào luật vị trí |
| `Tests/EditMode/ObjectiveOrderTests.cs` (mới) | test luật và test kiểm tra 11 asset |

## Code Style

Theo code hiện có: `sealed class`, field `[SerializeField] private` hoặc public trên class dữ liệu `[Serializable]`, comment
`/// <summary>` bằng tiếng Anh, chuỗi hiển thị cho người chơi bằng tiếng Việt, không thêm thư viện.

```csharp
public ObjectiveStatus Status(string objectiveId)
{
    var step = Find(objectiveId);
    if (step == null) throw new ArgumentException("Unknown objective " + objectiveId, nameof(objectiveId));
    if (_completed.Contains(step.id)) return ObjectiveStatus.Completed;
    return MissingFor(step).Count == 0 ? ObjectiveStatus.Available : ObjectiveStatus.Locked;
}
```

## Testing Strategy

- **EditMode, `ObjectiveOrderTests`:**
  - Nhiệm vụ Tự do hoàn thành được ngay khi vào màn.
  - Nhiệm vụ có `requires` bị `Locked` cho tới khi các nhiệm vụ đứng trước xong, và `MissingFor` liệt kê đúng những gì
    còn thiếu.
  - Thiếu vật phẩm thì bị `Locked`, nhặt được vật thì chuyển sang `Available`.
  - Câu đố thứ tự: làm sai lượt thì reset nhóm (giữ test cũ).
  - `IsLevelComplete` bỏ qua nhiệm vụ tuỳ chọn.
  - Restore: chấp nhận save có nhiệm vụ Tự do làm lệch thứ tự, từ chối save thiếu `requires`.
  - Validate: báo lỗi với id lạ, phụ thuộc vòng tròn, câu đố thứ tự có `requires`.
  - Cả 11 asset load được, qua validate, và khớp bảng phân loại đã duyệt.
- **PlayMode:** `LevelAcceptanceTests` (bot chơi 11 màn) và `CampaignContinuityTests` phải pass.
- **Kiểm tra tay:** mở tab nhiệm vụ ở Màn 2 và Màn 10, chụp ảnh gửi bạn duyệt giao diện.

## Boundaries

- **Always:** giữ nguyên `id` nhiệm vụ. Chạy EditMode và PlayMode trước khi báo xong. Kiểm tra trong scene trước khi đổi
  bất kỳ dòng ⚠ nào.
- **Ask first:** đổi phân loại khác bảng đã duyệt; sửa bản đồ hay cổng để một nhiệm vụ thành Tự do; đổi câu đố van Màn 8.
- **Never:** đổi `id` nhiệm vụ (làm hỏng save); xoá hoặc nới lỏng test đang có để cho pass.

## Success Criteria

1. Mọi nhiệm vụ trong bảng mang loại Tự do hoàn thành được ngay khi vào màn (bot hoặc test xác nhận), không phụ thuộc vị
   trí trong danh sách.
2. Nhiệm vụ theo chuỗi chỉ hoàn thành được khi đủ `requires` và vật phẩm. Khi bị khoá, dòng trạng thái nêu đúng điều còn
   thiếu.
3. Tab nhiệm vụ có hai phần như mẫu, với ký hiệu ✓ □ ✕ và "cần: …" đúng với trạng thái thật.
4. Save cũ của cả 11 màn load được, và tiến độ giữ nguyên.
5. EditMode pass hết. `LevelAcceptanceTests` và `CampaignContinuityTests` pass.
6. Không còn tham chiếu nào tới `prerequisiteId`, `requiredCompletedObjectiveIds`, `canCompleteOutOfOrder` trong code và
   asset.

## Quyết định (đã trả lời các câu hỏi mở)

1. 5 dòng ⚠: kiểm tra trong scene trước; dòng nào không có cổng chặn thì chuyển thành Tự do, và báo bạn duyệt trước khi
   đổi (Phase 3 của plan).
2. Phần "CHUỖI NHIỆM VỤ" có đánh số 1, 2, 3.
3. Không thêm gợi ý nhiệm vụ vào khung HUD góc trái trên; chỉ dùng tab nhiệm vụ.
4. Spec này thay cho `objective-tags.md`.
