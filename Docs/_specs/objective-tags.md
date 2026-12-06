# Spec: Nhiệm vụ theo tag – class Quest theo từng màn (toàn game)

> Trạng thái: **Đã chọn hướng (Cách A) – chờ duyệt chi tiết**. Phạm vi: thư mục mới `Runtime/Quests/`, `ObjectiveProgress`,
> `LevelSession`, HUD tab nhiệm vụ, builder 10 màn + `Switch0607`, `QaRoutes`, dữ liệu `Data/*_Objectives.asset`.
> Một năng lực (luật mở khoá nhiệm vụ + khai báo + phản hồi) → không cần capability map.

## Giả định

1. Thứ tự chơi chính đã do **bản đồ** đảm bảo (cổng, cửa, container chặn, vật chỉ hiện sau sự kiện qua `Reveal`); mỗi
   nhiệm vụ "Tự do" được kiểm lại trong scene trước khi đổi.
2. **Nguồn sự thật duy nhất** là các file `LevelNNQuests.cs`. File `Data/*_Objectives.asset` vẫn tồn tại (scene và save
   cần) nhưng do builder **ghi ra từ class**, không sửa tay.
3. Save chỉ lưu `id` chuỗi; `id` giữ nguyên → save cũ load được, không migrate.
4. Chuỗi van Màn 8 là **câu đố thứ tự**, giữ hành vi reset như cũ.
5. Màn 1, 2 dựng scene không qua `LevelKit.Begin`; asset của chúng vẫn được ghi từ class bằng cùng một hàm.

## Objective

**Vấn đề.** Nhiệm vụ không bật `canCompleteOutOfOrder` phải làm đúng thứ tự trong tab → gặp vật trước lượt thì bấm không
được, chỉ nhận câu chung "Chưa đủ vật phẩm hoặc điều kiện.". Ngoài ra `id` nhiệm vụ là chuỗi gõ tay lặp ở asset, builder,
QA route và test → gõ sai chỉ lộ khi chạy game.

**Xây dựng.**

1. **Class `Quest`** (thư mục `Assets/BreakoutIsle/Runtime/Quests/`) khai báo một nhiệm vụ; **tag là tham số** qua hàm
   tạo:
   - `Quest.Free(id, mô tả, reward?)` — không cần gì, thấy là làm được.
   - `Quest.Conditional(id, mô tả, needsItem?, consume?, reward?, after: Quest[])` — cần vật phẩm và/hoặc nhiệm vụ khác.
   - `Quest.Sequence(id, mô tả, group, index, needsItem?)` — một bước trong câu đố thứ tự (van Màn 8).
   - Sai tag (Free mà có điều kiện, Conditional mà không có điều kiện) → lỗi ngay khi build màn.
2. **Mỗi màn một file** `LevelNNQuests.cs` (+ `Switch0607Quests.cs`): các `Quest` là `static readonly`, mảng `All` giữ
   thứ tự gợi ý trong tab. Builder, `QaRoutes`, test tham chiếu `Level10Quests.BoatKey` thay vì `"boat_key_found"`.
   `Quest` đổi ngầm sang `string` nên các API cũ nhận chuỗi vẫn dùng được.
3. **Luật mở khoá**: nhiệm vụ làm được khi đủ điều kiện của chính nó; bỏ ràng buộc vị trí trong danh sách.
4. **Tab nhiệm vụ** giữ thứ tự gợi ý, mỗi dòng: `✓` đã xong · `□` làm được ngay · `✕` đang khoá + **mọi** điều kiện còn
   thiếu, vd. `✕ Mở cổng cầu tàu — cần: Chìa khóa cổng cầu tàu, Cuốc đất lấy chìa ca nô`.
5. **Báo lý do** khi tương tác với vật bị khoá, ở dòng trạng thái (3.5 s như thông báo khác): "Cần: Cuốc chim" /
   "Cần làm trước: Cuốc đất lấy chìa ca nô".

**Người dùng:** người chơi (không kẹt, biết mình thiếu gì); người dựng màn (khai báo phụ thuộc thật một chỗ, có kiểm tra
lúc biên dịch).

### Nhiệm vụ từng màn (nội dung các file `LevelNNQuests.cs`)

**Đậm** = thay đổi so với hiện tại. "bản đồ chặn" = vật nằm sau cổng/cửa nên Tự do vẫn không tới được sớm.

| Màn | Nhiệm vụ | Tag | Cần |
|---|---|---|---|
| 1 | find-spoon | Tự do | — |
| 1 | open-vent | Có điều kiện | thìa (tiêu hao) |
| 1 | find-keycard | **Tự do** (bản đồ chặn sau lỗ thông gió) | — |
| 1 | escape | Có điều kiện | thẻ từ (tiêu hao) |
| 2 | power_cut | Tự do | — |
| 2 | laundry_chest_key_found | **Tự do** | — |
| 2 | yard_gate_key_found | Có điều kiện | chìa hòm giặt (tiêu hao) |
| 2 | yard_gate_opened | Có điều kiện | chìa cổng sân (tiêu hao) |
| 3 | wirecutters_found, tower_power_a_off, tower_power_b_off | Tự do | — |
| 3 | fence_cut | Có điều kiện | kìm cắt (tiêu hao) + tắt 2 tháp |
| 3 | wall_climbed | Có điều kiện | cắt rào |
| 4 | map_piece_a/b/c_found | Tự do | — |
| 4 | burial_site_revealed | Có điều kiện | 3 mảnh bản đồ |
| 4 | shovel_found | Có điều kiện (xẻng chỉ hiện sau khi ghép bản đồ) | ghép bản đồ |
| 4 | buried_chest_dug | Có điều kiện | xẻng (tiêu hao) |
| 4 | bridge_key_found | Có điều kiện | đào hòm |
| 4 | bridge_exit_opened | Có điều kiện | chìa cầu treo (tiêu hao) |
| 5 | dam_gate_lowered | Tự do | — |
| 5 | watchtower_chest_key_found | **Tự do** | — |
| 5 | skiff_key_found | Có điều kiện | chìa hòm đầm (tiêu hao) + **hạ cửa đập** |
| 5 | skiff_exit_opened | Có điều kiện | chìa xuồng (tiêu hao) |
| 6 | electric_fence_disabled | Tự do | — |
| 6 | station_gate_key_found | **Tự do** (bản đồ chặn sau hàng rào điện) | — |
| 6 | station_gate_opened | Có điều kiện | chìa cổng trạm (tiêu hao) |
| 6 | truck_escape_started | Có điều kiện | mở cổng trạm |
| 6½ | Switch0607 (1 nhiệm vụ đi tới rìa thành phố) | Tự do | — |
| 7 | civilian_clothes_found | Tự do | — |
| 7 | pawnshop_owner_distracted | Có điều kiện | lấy quần áo thường |
| 7 | pawnshop_safe_key_found | Có điều kiện | đánh lạc hướng chủ tiệm |
| 7 | cipher_note_found | Có điều kiện | chìa két (tiêu hao) |
| 7 | city_transition_opened | Có điều kiện | tờ mật mã |
| 8 | valve_a/b/c_opened | Chuỗi `sewer-valves` 0/1/2 | van ● cần mật thư |
| 8 | pickaxe_found | Tự do | — |
| 8 | pipe_door_opened | Có điều kiện | van ■ |
| 8 | buried_chest_dug | Có điều kiện | cuốc chim + mở cửa ống |
| 8 | market_exit_key_found | Có điều kiện | cuốc hòm |
| 8 | sewer_exit_opened | Có điều kiện | chìa ống xả (tiêu hao) |
| 9 | market_cameras_disabled | Tự do | — |
| 9 | port_pass_found | **Tự do** | — |
| 9 | harbor_gate_opened | Có điều kiện | thẻ cảng |
| 10 | harbor_access_opened | Có điều kiện | thẻ cảng (tiêu hao) |
| 10 | pickaxe_found | Tự do (bản đồ chặn sau cổng cảng) | — |
| 10 | container_route_opened | **Tự do** (bản đồ chặn sau cổng cảng) | — |
| 10 | boat_key_found | Có điều kiện | cuốc chim (bản đồ chặn sau container) |
| 10 | pier_gate_key_found | **Tự do** | — |
| 10 | pier_gate_opened | Có điều kiện | chìa cổng cầu tàu (tiêu hao) + **cuốc đất lấy chìa ca nô** |
| 10 | boat_escape_started | Có điều kiện | mở cổng cầu tàu + chìa ca nô (tiêu hao) |

Màn 7 "đánh lạc hướng chủ tiệm" chỉ cần **đã lấy** quần áo (như hiện tại). Dòng "Tự do" mà kiểm trong scene thấy cần một
sự kiện bản đồ không chặn → giữ "Có điều kiện", ghi lại vào bảng.

## Tech Stack

Unity 6000.6.6f1, C# (2D URP). `Quests/` nằm trong assembly `BreakoutIsle.Runtime` (namespace `BreakoutIsle.Quests`) để
cả runtime (`QaRoutes`, HUD), Editor (builder) và test dùng chung. Dữ liệu: ScriptableObject `LevelObjectiveSet`.
Test: Unity Test Framework (NUnit) EditMode + PlayMode. Không thêm package.

## Commands

Đóng Unity Editor trước khi chạy batch (`U=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`):

```
EditMode: $U -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults <out>/edit.xml -logFile Logs/edit.log
PlayMode: $U -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults <out>/play.xml -logFile Logs/play.log
Một test:  thêm -testFilter "<tên test>"
Build màn: $U -batchmode -quit -projectPath "$PWD" -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevelNN -logFile Logs/buildNN.log
Ghi asset nhiệm vụ cả game: $U -batchmode -quit -projectPath "$PWD" -executeMethod BreakoutIsle.Editor.QuestAssetWriter.WriteAll -logFile Logs/quests.log
Chơi thử:  menu Breakout Isle ▸ Play Level NN
```

## Project Structure

```
Assets/BreakoutIsle/Runtime/Quests/
  Quest.cs                 → class Quest, enum QuestTag, Quest.Free / Conditional / Sequence, ToStep()
  Level01Quests.cs … Level10Quests.cs, Switch0607Quests.cs
                           → nhiệm vụ của từng màn (static readonly) + mảng All theo thứ tự gợi ý
  QuestBook.cs             → tra theo levelId ("prison-01", "city-10"…) → Quest[]; dùng cho HUD và test
Assets/BreakoutIsle/Editor/QuestAssetWriter.cs
                           → ghi Quest[] vào Data/<Level>_Objectives.asset; LevelKit.Begin và builder Màn 1, 2 gọi nó
Assets/BreakoutIsle/Runtime/Gameplay/ObjectiveProgress.cs   → luật mở khoá, Status(), MissingFor()
Assets/BreakoutIsle/Runtime/Gameplay/ObjectiveStepDefinition.cs → bỏ canCompleteOutOfOrder
Assets/BreakoutIsle/Runtime/Gameplay/LevelSession.cs        → tin nhắn lý do khi CompleteObjective thất bại
Assets/BreakoutIsle/Runtime/UI/GameHudController.cs         → tab 3 trạng thái
Assets/BreakoutIsle/Editor/LevelNNSceneBuilder.cs           → dùng LevelNNQuests.X thay chuỗi
Assets/BreakoutIsle/Runtime/QA/QaRoutes.cs                  → dùng LevelNNQuests.X thay chuỗi
Assets/BreakoutIsle/Tests/EditMode/QuestTests.cs            → luật tag, bảng nhiệm vụ, luật mở khoá
Docs/_specs/objective-tags.md, Docs/_plans/objective-tags.md
```

## Code Style

Theo code hiện có: `sealed class`, XML `<summary>` tiếng Anh giải thích *vì sao*, chuỗi hiển thị tiếng Việt.

```csharp
namespace BreakoutIsle.Quests
{
    /// <summary>Level 10 — Harbor. Order here is only the order the objectives tab suggests; what unlocks a quest is its
    /// own needs (items, earlier quests). Spec: Docs/_specs/objective-tags.md.</summary>
    public static class Level10Quests
    {
        public const string LevelId = "city-10";

        public static readonly Quest HarborAccess = Quest.Conditional("harbor_access_opened", "Quẹt thẻ mở cổng cảng",
            needsItem: "port_pass", consume: true);
        public static readonly Quest Pickaxe = Quest.Free("pickaxe_found", "Lấy cuốc chim ở văn phòng ký gửi", reward: "pickaxe");
        public static readonly Quest BoatKey = Quest.Conditional("boat_key_found", "Cuốc đất ở bãi B lấy chìa ca nô",
            needsItem: "pickaxe", reward: "boat_key");
        public static readonly Quest PierGate = Quest.Conditional("pier_gate_opened", "Mở cổng cầu tàu",
            needsItem: "pier_gate_key", consume: true, after: new[] { BoatKey });

        public static readonly Quest[] All = { HarborAccess, Pickaxe, /* … */ PierGate };
    }
}

// Builder:  kit.QuestAction(dig, "city-10-dig", Level10Quests.BoatKey, "Cuốc đất lấy gói hàng", "interact", 1.1f);
```

## Testing Strategy

- **EditMode `QuestTests`**:
  - `Quest.Free` có điều kiện / `Quest.Conditional` không điều kiện → ném lỗi;
  - mỗi `LevelNNQuests.All` có `id` duy nhất, mọi `after` trỏ vào nhiệm vụ cùng màn, khớp bảng tag ở trên;
  - asset `Data/*_Objectives.asset` khớp `LevelNNQuests.All` (phát hiện asset chưa ghi lại).
- **EditMode `ObjectiveProgressTests`** (sửa): nhiệm vụ Tự do làm được trước các dòng phía trên; Có điều kiện bị chặn,
  `MissingFor` trả đúng cái thiếu; chuỗi van vẫn reset; `CanRestoreCompleted` nhận save tuyến tính cũ và save thứ tự khác
  hợp lệ, vẫn từ chối save thiếu phụ thuộc.
- **EditMode HUD**: dòng khoá liệt kê mọi điều kiện thiếu; tin nhắn lý do dùng tên tiếng Việt.
- **PlayMode**: toàn bộ (route Ghost/Stealth 10 màn, `CampaignContinuityTests`, `Level10FinaleTests`) pass.

## Boundaries

- **Always:** khai báo/sửa nhiệm vụ **chỉ** trong `Runtime/Quests/`; ghi lại asset bằng builder/`QuestAssetWriter`; chạy
  EditMode + PlayMode trước mỗi commit; mỗi checkbox plan một commit; kiểm từng dòng "Tự do" trong scene trước khi đổi.
- **Ask first:** đổi kịch bản một màn (thêm/bỏ nhiệm vụ, đổi vật phẩm); đổi `id` nhiệm vụ (phá save cũ); đổi vị trí
  vật/cổng để chặn đường tắt; đổi chuỗi van Màn 8; đổi định dạng save.
- **Never:** sửa tay `*_Objectives.asset`; xoá hay `Ignore` test đang fail để qua; chỉnh tay `.unity` thay vì builder;
  đụng các file dở của việc khác (`GuardBrain.cs` cheat, `DirectPlayCarryover.cs`, `GuardSensesCheat.cs`).

## Success Criteria

1. Không còn chuỗi `id` nhiệm vụ gõ tay trong builder, `QaRoutes` và test — chỉ có trong `Runtime/Quests/`
   (kiểm bằng grep).
2. Khai báo sai tag hoặc `after` trỏ ra ngoài màn → build màn / EditMode báo lỗi.
3. Ở Màn 10, bấm hộp cần cẩu và lấy chìa ở đồn được **trước** khi lấy cuốc chim.
4. Mọi nhiệm vụ "Tự do" trong bảng làm được ngay khi tới nơi, ở cả 10 màn.
5. Tương tác với vật bị khoá hiện đúng cái còn thiếu, không còn câu chung "Chưa đủ vật phẩm hoặc điều kiện.".
6. Tab hiện `✓ / □ / ✕ + mọi điều kiện thiếu` cho mọi dòng, tự cập nhật khi nhặt vật/xong nhiệm vụ.
7. Mở cổng cầu tàu Màn 10 khi chưa có chìa ca nô bị chặn, báo "Cần làm trước: Cuốc đất lấy chìa ca nô".
8. Chuỗi van Màn 8 vẫn reset khi gạt sai thứ tự.
9. Save/Continue cũ vẫn load; EditMode + PlayMode toàn bộ pass.

## Quyết định đã chốt

- Cách A: nhiệm vụ khai báo bằng code theo màn, asset sinh ra từ code.
- Màn 7: chỉ cần **đã lấy** quần áo thường.
- Dòng khoá liệt kê **mọi** điều kiện còn thiếu.
- Tin nhắn lý do ở dòng trạng thái 3.5 s như các thông báo khác.

## Open Questions

Không còn — ba câu trước đã chốt theo mặc định ở trên; muốn đổi thì sửa mục "Quyết định đã chốt".
