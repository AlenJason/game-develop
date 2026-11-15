# Spec: Map 3 – Màn 8 – Cống ngầm (`city-08`)

> Trạng thái: **Draft – chờ review**. Viết dựa trên `GameDesignOriginal.txt` (mục 5–7), `Map3Walkthrough.md`,
> `CampaignObjectives.md`, `_specs/art-style.md`, `_specs/level07-shanty-town.md` (khuôn đã dựng xong), asset trong
> `Art/Environment/City/` và API `Editor/LevelKit.cs` ở commit `4050928`.

## Objective

Dựng scene `Level08_Sewer` theo cùng mô hình **room + hành lang** như Màn 7:

- **Room** = khu vực có tên trên bản đồ, mang 0..n vai trò: **[Đồ]**, **[Trốn]**, **[Sự kiện]** hoặc **[Trống]**.
- **Hành lang** = dải đi bộ rộng 2 ô nối **đúng hai room đã liên kết**; chỉ để di chuyển, không đặt vật phẩm, nơi
  trốn, sự kiện hay checkpoint.
- Nền, tường, nước chỉ dùng **tile City có sẵn** (nhóm `sewer_*`); vật thể dùng **props City có sẵn** (`valve`,
  `sewer_barrier`, `maintenance_chest`, `manhole`, `oil_drum`, `crate_stack`) và icon UI có sẵn.

Cảm giác của màn: tối, hẹp, ẩm; kênh nước chia đôi các phòng và chỉ qua được ở chỗ có lưới sắt (`sewer_grate`).
Cảnh sát cầm đèn pin. Câu đố chính là **gạt 3 van đúng thứ tự** ghi trên tờ mật mã mang từ Màn 7.

Người dùng spec: người dựng scene (viết `Level08SceneBuilder`) và người review gameplay.

Chuỗi nhiệm vụ giữ nguyên dữ liệu đã có trong `Data/Level08_Objectives.asset`:

| # | Objective ID | Việc của người chơi | Room |
|---|---|---|---|
| 1 | `valve_a_opened` | Gạt van **thứ nhất** theo mật mã (cần `cipher_note`, không tiêu hao) | R4 Kênh đông |
| 2 | `valve_b_opened` | Gạt van **thứ hai** | R1 Kênh tây |
| 3 | `valve_c_opened` | Gạt van **thứ ba** → cửa chắn cống mở | R2 Phòng bơm |
| 4 | `maintenance_chest_key_found` | Lấy chìa khoá hòm (cần đủ 3 van + `cipher_note`; thưởng `sewer_chest_key`) | R5 Phòng bảo trì |
| 5 | `market_exit_key_found` | Mở hòm, lấy chìa nắp cống lên chợ (tiêu hao `sewer_chest_key`, thưởng `market_exit_key`) — **checkpoint** | R6 Hầm sau cửa chắn |
| 6 | `sewer_exit_opened` | Mở nắp cống lên chợ (tiêu hao `market_exit_key`) | R7 Lối lên chợ |

Ba van dùng chung `sequenceGroupId = "sewer-valves"` (index 0, 1, 2). `ObjectiveProgress` đã tự **reset cả nhóm**
khi gạt sai thứ tự. Thứ tự đúng trên tờ mật mã là **● → ▲ → ■**; mỗi van mang một ký hiệu, đặt ở ba room khác nhau
để người chơi phải băng qua ngã ba (R3) nhiều lần:

| Ký hiệu | Objective | Room |
|---|---|---|
| ● | `valve_a_opened` (index 0) | R4 Kênh đông |
| ▲ | `valve_b_opened` (index 1) | R1 Kênh tây |
| ■ | `valve_c_opened` (index 2) | R2 Phòng bơm |

## Bố cục

### Đồ thị room

```
                       R6 Hầm sau cửa chắn ──C8── R7 Lối lên chợ (EXIT)
                               │C7 (cửa chắn cống)
R1 Kênh tây (▲) ──C2── R3 Ngã ba kênh ──C5── R4 Kênh đông (●)
   │C1                     │C4                    │C6
R0 Lối vào (START) ─C3─ R2 Phòng bơm (■) ──C9── R5 Phòng bảo trì
```

- 8 room, 9 hành lang. Vòng R2–R3–R4–R5–R2 để cắt đuôi cảnh sát.
- R6 và R7 chỉ vào được sau khi cửa chắn ở đầu R6 mở (đủ 3 van) — không có đường tắt.
- R3 có kênh nước nằm ngang chia room thành nửa nam / nửa bắc; C2 nối vào nửa bắc, C4/C5 nối vào nửa nam, C7 đi ra
  từ nửa bắc. Người chơi phải qua một trong 2 cây cầu lưới.

### Lưới tile (toạ độ ô, inclusive; 1 ô = 1 m)

Map 50×36 ô, biên `x 0..49, y 0..35` bọc tường biên `sewer_wall`.

| ID | Tên (hiện trên bản đồ) | Rect `x, y` | Sàn | Tường quanh |
|---|---|---|---|---|
| R0 | Lối vào — `LỐI VÀO` | 2..10, 2..8 | `sewer_floor` | `sewer_wall` |
| R1 | Kênh tây — `KÊNH TÂY` | 2..11, 14..24 | `sewer_floor`; kênh dọc `sewer_water` x 6..7, cầu `sewer_grate` y 18..19 | `sewer_wall` |
| R2 | Phòng bơm — `PHÒNG BƠM` | 18..27, 2..8 | `concrete`, điểm `concrete_oil_stain` | `brick_wall` |
| R3 | Ngã ba kênh — `NGÃ BA` | 18..30, 14..23 | `sewer_floor`; kênh ngang `sewer_water` y 18..19, cầu `sewer_grate` x 20..21 và x 27..28 | `sewer_wall` |
| R4 | Kênh đông — `KÊNH ĐÔNG` | 37..46, 14..23 | `sewer_floor`; kênh dọc `sewer_water` x 43..44 (không cầu — van ở bờ tây) | `sewer_wall` |
| R5 | Phòng bảo trì — `BẢO TRÌ` | 37..46, 2..8 | `concrete`, điểm `concrete_cracked` | `brick_wall` |
| R6 | Hầm sau cửa chắn — `HẦM CHẮN` | 20..28, 28..33 | `sewer_floor`, điểm `sewer_grate` | `sewer_wall` |
| R7 | Lối lên chợ — `LỐI LÊN CHỢ` | 37..45, 28..33 | `concrete` | `brick_wall` |

| ID | Nối | Rect `x, y` | Sàn |
|---|---|---|---|
| C1 | R0 ↔ R1 | 5..6, 9..13 | `sewer_floor` |
| C2 | R1 ↔ R3 (vào nửa bắc R3) | 12..17, 21..22 | `sewer_floor` |
| C3 | R0 ↔ R2 | 11..17, 4..5 | `sewer_floor` |
| C4 | R2 ↔ R3 (vào nửa nam R3) | 22..23, 9..13 | `sewer_floor` |
| C5 | R3 ↔ R4 (từ nửa nam R3) | 31..36, 16..17 | `sewer_floor` |
| C6 | R4 ↔ R5 | 41..42, 9..13 | `sewer_floor` |
| C7 | R3 ↔ R6 (từ nửa bắc R3) | 24..25, 24..27 | `sewer_floor` |
| C8 | R6 ↔ R7 | 29..36, 30..31 | `sewer_floor` |
| C9 | R2 ↔ R5 (đường ống phụ) | 28..36, 4..5 | `sewer_floor` |

Quy tắc dựng (giống Màn 7, khớp `LevelKit`):

- Toạ độ room/hành lang nằm trong class dữ liệu `Editor/Level08Layout.cs` (khuôn `Level07Layout`); builder và test
  cùng đọc từ đó.
- Room và hành lang vẽ bằng `kit.Room(...)` → vào `Walkable`; `kit.SurroundWithWalls(...)` một lần, rồi đè tường theo
  theme từng room. Kênh nước vẽ bằng `kit.WaterRect(...)` sau `Room` để **loại khỏi `Walkable`** (người và guard
  không lội); cầu `sewer_grate` là ô walkable bình thường.
- Mép kênh dùng `sewer_edge_*` nếu ghép không lộ đường nối; không bắt buộc.
- Giữa hai vùng walkable không liên kết luôn có ít nhất 1 ô tường (bảng trên đã chừa; test layout kiểm tra).

## Nội dung từng room

| Room | Vai trò | Nội dung (prop City / icon) | Kẻ thù |
|---|---|---|---|
| R0 Lối vào | START · [Trống] | Spawn `city-08-start` ~ (5, 4) ngay dưới `manhole_03` (trang trí, nắp đã mở từ Màn 7). `oil_drum` che chắn. Vùng tối phủ góc đông. | Không |
| R1 Kênh tây | [Sự kiện] | Van **▲** (`valve_00..03`) ở bờ tây kênh ~ (4, 21) → objective 2. `crate_stack` che chắn bờ đông. Vùng tối dọc bờ tây. Support: `stone`. | 1 cảnh sát đèn pin tuần tra bờ đông, qua cầu y 18..19 |
| R2 Phòng bơm | [Sự kiện] · [Trốn] | Van **■** ~ (25, 7) → objective 3. `oil_drum_00/01`, `crate_stack`. Nơi trốn: 1 `dumpster` (thùng chứa rác cống) góc tây nam. Support: `tin_can`. | 1 cảnh sát tuần tra R2 ↔ miệng C9 |
| R3 Ngã ba kênh | [Trống] | Hub; chỉ có kênh, 2 cầu lưới, `oil_drum`, vùng tối nửa bắc. Từ đây nhìn thấy cửa chắn ở đầu C7. | 1 cảnh sát đèn pin đi vòng nửa nam ↔ cầu tây |
| R4 Kênh đông | [Sự kiện] | Van **●** ~ (39, 20) → objective 1. Kênh dọc x 43..44 chặn nửa đông (chỉ để làm hẹp lối đi). Support: `glass_bottle`. | Không (phần thưởng cho việc tìm ra van đầu) |
| R5 Phòng bảo trì | [Đồ] · [Trốn] | Pickup `sewer_chest_key` (icon `brass_key`) trên kệ ~ (44, 6) → objective 4, chỉ lấy được khi đủ 3 van. Nơi trốn: 1 `dumpster`. Support: `energy_drink`. | 1 cảnh sát đứng gác, quay đầu theo chu kỳ |
| R6 Hầm sau cửa chắn | [Sự kiện] · [Đồ] | `sewer_barrier_00..03` chắn ngang đầu R6 (y 28, x 23..26) — mở khi `valve_c_opened`. `maintenance_chest_00..03` ~ (24, 32): dùng `sewer_chest_key` → `market_exit_key` (icon `keycard`) → objective 5, **checkpoint `after-chest`** ~ (24, 29.5). | Không |
| R7 Lối lên chợ | EXIT · [Sự kiện] | `manhole_00..03` ~ (43, 31): cần `market_exit_key` → objective 6 → `AutoAdvance` sang Màn 9. `alarm_light_00` trang trí. | 1 cảnh sát đèn pin đứng gác |

Tổng: 5 cảnh sát (4 cầm đèn pin), 0 người dân, 2 nơi trốn, 4 support item, 1 checkpoint quest.

### Kịch bản van (sự kiện R1, R2, R4)

1. Mỗi van là một `QuestAction` với objective tương ứng; prompt hiện ký hiệu: "Gạt van ●", "Gạt van ▲", "Gạt van ■".
2. **Gạt đúng** → sprite van chạy `valve_00 → 03` và giữ ở `03`; HUD báo "Van ● đã mở (1/3)".
3. **Gạt sai** (van không phải van tiếp theo trong nhóm) → `ObjectiveProgress` reset nhóm; **mọi van đã mở quay về
   `valve_00`**; phát tiếng động lớn `NoiseSystem.Emit(pos, 10f)` để cảnh sát gần đó tới kiểm tra; HUD báo
   "Sai thứ tự! Các van đã khoá lại."
4. Gạt đủ 3 van → `sewer_barrier` chạy `00 → 03` và tắt collider; hòm trong R6 hiện ra.
5. Khi chưa có tờ mật mã (chỉ xảy ra nếu save hỏng), van ● từ chối với thông báo cần tờ mật mã.

### Tờ mật mã

Người chơi cần biết thứ tự **● → ▲ → ■**. Hiển thị ở hai chỗ:

- Khi vào màn lần đầu: HUD hiện "Tờ mật mã: ● → ▲ → ■" vài giây.
- Bảng Tab/objectives: dòng mô tả objective 1–3 ghi ký hiệu cần gạt, ví dụ "Gạt van ● (thứ nhất)".

## Hiện trạng: có sẵn / còn thiếu

| Hạng mục | Trạng thái |
|---|---|
| Tile City nhóm `sewer_*` (`sewer_floor`, `sewer_wall`, `sewer_water`, `sewer_grate`, `sewer_edge_*`) | Có |
| Props `valve_00..03`, `sewer_barrier_00..03`, `maintenance_chest_00..03`, `manhole_00..03`, `oil_drum`, `crate_stack`, `dumpster`, `alarm_light` | Có |
| Icon `cipher_note`, `brass_key`, `keycard`, support items | Có |
| Objective + campaign data (`Level08_Objectives`, `CampaignLevel08`, scene `Level08_Sewer`, checkpoint `city-08-start`) | Có |
| Sequence van + reset nhóm khi sai (`ObjectiveProgress`) | Có |
| `LevelKit`: room, tường, `WaterRect`, prop, hiding, pickup, quest action, `Chest`, `Gate`/`Reveal`, guard đèn pin, dark zone, checkpoint, auto-advance, map layout | Có |
| Mang `cipher_note` + outfit từ Màn 7 (`CampaignLevel07.carryQuestItemIdsToNextLevel`) | Có (đã test ở Màn 7) |
| **G1** Gạt sai van: phát tiếng động 10 m + đưa sprite các van đã mở về `valve_00` | **Thiếu** — `ObjectiveProgress` chỉ reset dữ liệu, chưa có event cho scene |
| **G2** Hiển thị thứ tự trên tờ mật mã (HUD lúc vào màn + mô tả objective) | **Thiếu** — mô tả objective trong asset đang là tiếng Anh chung chung |
| **G3** Van mở dần (4 frame) và giữ trạng thái qua checkpoint | Cần kiểm tra — `QuestAction` + `Reveal` đổi sprite được, chưa có anim 4 frame cho van |
| **G4** Ambience cống (tiếng nước nhỏ giọt) | **Thiếu** — `AudioCatalog` mới có `ambience.city/forest/prison`; tạm dùng `ambience.city` |
| **G5** Thông báo kết thúc màn khi Màn 9 chưa có scene | Có cơ chế `ChapterCompleted`; cần thêm text riêng cho `city-09` như đã làm cho `city-08` |

## Tech Stack

Unity 6000.6.6f1, 2D URP, Tilemap, Physics2D, Input System, Test Framework — như các màn 1–7. Không thêm dependency.

## Commands

- Build scene: `Unity -batchmode -quit -projectPath <repo> -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevel08`
  (thêm mới, cùng khuôn `BuildLevel07`, gọi kèm `ConfigureCampaign`).
- Test: `Unity -batchmode -projectPath <repo> -runTests -testPlatform EditMode|PlayMode -testResults <tmp>/x.xml`.
- Ảnh tổng quan: `BatchCommands.CaptureLevel08` (khuôn `CaptureLevel07`).

## Project Structure

```
Assets/BreakoutIsle/Editor/Level08Layout.cs         → toạ độ room/hành lang (khuôn Level07Layout)
Assets/BreakoutIsle/Editor/Level08SceneBuilder.cs   → builder mới, khuôn Level07SceneBuilder
Assets/BreakoutIsle/Scenes/Level08_Sewer.unity      → output của builder (không sửa tay)
Assets/BreakoutIsle/Runtime/Gameplay/               → phản hồi gạt sai van (G1)
Assets/BreakoutIsle/Runtime/QA/QaRoutes.cs          → route city-08
Assets/BreakoutIsle/Tests/EditMode/Level08LayoutTests.cs
```

## Code Style

Bám theo `Level07SceneBuilder`: `Build()` → `PaintTiles` → `Begin(...)` → `PlaceRoomContent` → `PlaceGuards` →
`Finish(MapLayout(), ...)`. ID ổn định dạng `city-08-<tên>` (vd `city-08-valve-circle`); chuỗi hiển thị tiếng Việt.

```csharp
// Van: một QuestAction mỗi van, ký hiệu trong prompt, sprite giữ ở frame mở sau khi xong.
var valve = Solid(kit, "Valve Circle", "valve_00", new Vector2(39f, 20f));
kit.QuestAction(valve, "city-08-valve-circle", "valve_a_opened", "Gạt van ●", "interact", 1f);
```

## Testing Strategy

- **EditMode:** `Level08LayoutTests` — 8 room / 9 hành lang; không chồng lấn; chỉ vùng đã nối mới kề nhau; flood fill
  từ R0 tới đủ mọi ô walkable **khi coi cửa chắn là mở**, và **không** tới R6/R7 khi cửa chắn đóng; hành lang không
  có object gameplay; điểm tuần tra chỉ nằm trên ô room.
- **EditMode (G1):** gạt sai van → nhóm reset, sự kiện reset được phát đúng một lần, van đã mở trả về trạng thái đóng.
- **PlayMode:** `Ghost_Level08`, `Stealth_Level08` qua `QaRoutes`; route thử một lần gạt sai để kiểm tra reset rồi gạt
  lại đúng; restore checkpoint `after-chest` giữ `market_exit_key`, hòm đã mở, cửa chắn đã mở, 3 van ở trạng thái mở.
- `CampaignContinuityTests` chạy liền Màn 7 → 8: vào Màn 8 còn `cipher_note` và outfit thường.
- Toàn bộ suite hiện có không được giảm số test pass.

## Boundaries

- **Always:** chỉ dùng tile/props City có sẵn; giữ đúng ID objective trong `Level08_Objectives.asset`; hành lang không
  chứa nội dung; mọi room liệt kê trong `LevelMapLayout` với tên ở bảng trên.
- **Ask first:** đổi thứ tự/ký hiệu van; thêm room hoặc liên kết; cho phép lội nước; dùng prop theme khác; sinh asset
  mới; đổi objective data (ngoài việc dịch mô tả sang tiếng Việt cho G2).
- **Never:** đặt van, hòm hay checkpoint trong hành lang; sửa tay scene do builder sinh; để R6/R7 vào được trước khi
  đủ 3 van.

## Success Criteria

- [ ] Builder dựng đúng 8 room + 9 hành lang + kênh nước theo bảng toạ độ; test layout pass.
- [ ] Gạt đúng ● → ▲ → ■ mở cửa chắn; gạt sai bất kỳ lúc nào reset cả 3 van, phát tiếng động, có thông báo.
- [ ] Đi hết 6 objective không softlock, kể cả sau một lần gạt sai.
- [ ] Checkpoint `after-chest` restore đúng: `market_exit_key`, hòm mở, cửa chắn mở, 3 van mở.
- [ ] Vào Màn 8 từ Màn 7 còn `cipher_note` + outfit thường; sang Màn 9 không mang quest item nào (Màn 8 không carry).
- [ ] Bản đồ Tab/minimap hiện 8 room tên tiếng Việt, marker 3 van (●▲■), cửa chắn, hòm, nắp cống.

## Open Questions

1. Thứ tự van ● (R4) → ▲ (R1) → ■ (R2) có ổn không, hay muốn van đầu gần lối vào hơn cho dễ?
2. Người chơi có được lội kênh (chậm + xoá mùi như đầm lầy Màn 5) hay kênh là vật cản tuyệt đối?
3. Nơi trốn trong cống: tạm dùng `dumpster` (hơi lạc cảnh) hay chỉ dựa vào vùng tối? Có cần sinh prop mới (hốc
   tường, ống cống lớn)?
4. Có muốn chó hoặc người dân ở Màn 8 không? (Spec hiện tại: chỉ cảnh sát, vì cống không có dân.)
5. Mô tả objective trong `Level08_Objectives.asset` đang là tiếng Anh — dịch sang tiếng Việt kèm ký hiệu van luôn?

## Note

- Muốn tạo sprite/tile mới thì phải phân tích style của project hiện tại và ý tưởng trước khi vẽ.
- Sau khi dựng map, đặt đồ vật và cảnh sát, xuất một ảnh overview toàn map để duyệt trước.
