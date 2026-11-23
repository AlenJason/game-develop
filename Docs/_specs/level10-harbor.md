# Spec: Map 3 – Màn 10 – Bến cảng (`city-10`, màn cuối)

> Trạng thái: **Draft – chờ review**. Viết dựa trên `GameDesignOriginal.txt` (mục 5–7), `Map3Walkthrough.md`,
> `CampaignObjectives.md`, `ImplementationPlan.md`, `_specs/art-style.md`, `_specs/level07-shanty-town.md`, asset
> trong `Art/Environment/City/` và API `Editor/LevelKit.cs` ở commit `4050928`.

## Objective

Dựng scene `Level10_Harbor`, màn cuối của game, theo mô hình **room + hành lang** như Màn 7–9:

- **Room** = khu vực có tên trên bản đồ, mang 0..n vai trò: **[Đồ]**, **[Trốn]**, **[Sự kiện]** hoặc **[Trống]**.
- **Hành lang** = dải đi bộ rộng 2 ô nối **đúng hai room đã liên kết**; chỉ để di chuyển, không đặt nội dung.
- Nền, tường, nước chỉ dùng **tile City có sẵn** (nhóm `concrete_*`, `dock_edge_*`, `quay_edge_*`, `harbor_water`,
  `warehouse_wall`); vật thể dùng **props City có sẵn** (`harbor_gate`, `courier_locker`, `crane_console`,
  `container_00..02`, `crate_stack`, `oil_drum`, `alarm_light`, `street_lamp`) và icon có sẵn.

Màn có hai nhịp:

1. **Lén lút** (objective 1–3): vào cảng bằng thẻ, tìm tủ ký gửi, điều khiển cần cẩu mở lối container.
2. **Finale** (objective 4–5): lấy chìa ca nô → **còi báo động toàn khu**, mọi cảnh sát chuyển sang Nghi ngờ, đồng
   hồ **60 giây**. Chạy một quãng dài (~60 m) qua bãi container và nhà kho tới ca nô. Hết giờ = bị bắt, chơi lại từ
   checkpoint `after-boat-key`.

Người dùng spec: người dựng scene (viết `Level10SceneBuilder`) và người review gameplay.

Chuỗi nhiệm vụ giữ nguyên dữ liệu đã có trong `Data/Level10_Objectives.asset`:

| # | Objective ID | Việc của người chơi | Room |
|---|---|---|---|
| 1 | `harbor_access_opened` | Quẹt thẻ mở cổng cảng (tiêu hao `port_pass` mang từ Màn 9) | R1 Trạm cổng |
| 2 | `courier_package_found` | Mở tủ ký gửi của đồng bọn, lấy gói hàng (thưởng `courier_package`) | R3 Văn phòng ký gửi |
| 3 | `container_route_opened` | Điều khiển cần cẩu nhấc container chặn lối (cần `courier_package`, không tiêu hao) | R4 Cabin cần cẩu |
| 4 | `boat_key_found` | Mở gói hàng trong container của đồng bọn, lấy chìa ca nô (tiêu hao `courier_package`, thưởng `boat_key`) — **checkpoint**, bật báo động + đồng hồ 60 s | R5 Bãi container B |
| 5 | `boat_escape_started` | Mở khoá ca nô trước khi hết giờ (tiêu hao `boat_key`) → **phá đảo** | R7 Cầu tàu |

`CampaignLevel10.isFinalLevel = 1`, không có `nextLevel`; `CampaignTransitionService` phát `CampaignCompleted` và HUD
đã có `ShowCampaignVictory()`.

## Bố cục

### Đồ thị room

```
R8 Lán công nhân ──C8── R6 Nhà kho ──────C7────── R7 Cầu tàu (EXIT, ca nô)
   │C9                     │C6
R3 Văn phòng ký gửi ─C3─ R2 Bãi container A ─C4─ R5 Bãi container B
                          │C2 (cổng)  │C5
R0 Đường vào (START) ─C1─ R1 Trạm cổng   R4 Cabin cần cẩu
```

- 9 room, 9 hành lang.
- **Cổng** (`harbor_gate`) nằm trong R1 ngay miệng C2: trước objective 1 chỉ đi được R0 ↔ R1.
- **Container chặn** nằm trong R5 ngay miệng C4: trước objective 3 không vào được R5.
- **Đường finale** R5 → C4 → R2 → C6 → R6 → C7 → R7 dài ~60 m, đi qua hub R2 đầy cảnh sát. Đường phụ qua R3 → R8 →
  R6 dài hơn nhưng ít cảnh sát hơn.

### Lưới tile (toạ độ ô, inclusive; 1 ô = 1 m)

Map 56×40 ô, biên `x 0..55, y 0..39`.

| ID | Tên (hiện trên bản đồ) | Rect `x, y` | Sàn | Tường quanh |
|---|---|---|---|---|
| R0 | Đường vào cảng — `ĐƯỜNG VÀO` | 2..12, 2..8 | `asphalt`, `road_line_h` | `brick_wall` |
| R1 | Trạm cổng — `TRẠM CỔNG` | 18..28, 2..8 | `concrete`, `concrete_hazard` trước cổng | `warehouse_wall` |
| R2 | Bãi container A — `BÃI A` | 16..32, 14..26 | `concrete`, `concrete_bay_line`, điểm `concrete_oil_stain` | `warehouse_wall` |
| R3 | Văn phòng ký gửi — `KÝ GỬI` | 2..10, 16..24 | `wood_planks` | `warehouse_wall` |
| R4 | Cabin cần cẩu — `CẦN CẨU` | 30..38, 2..8 | `concrete`, `concrete_hazard` | `warehouse_wall` |
| R5 | Bãi container B — `BÃI B` | 38..52, 14..26 | `concrete`, `concrete_bay_line` | `warehouse_wall` |
| R6 | Nhà kho — `NHÀ KHO` | 16..30, 31..37 | `concrete_cracked` | `warehouse_wall` |
| R7 | Cầu tàu — `CẦU TÀU` | 36..52, 31..37 | `concrete`; mép `quay_edge_top` ở y 35; nước `harbor_water` y 36..37 | `brick_wall` |
| R8 | Lán công nhân — `LÁN` | 2..10, 31..37 | `wood_planks`, điểm `concrete` | `corrugated_wall` |

| ID | Nối | Rect `x, y` | Sàn |
|---|---|---|---|
| C1 | R0 ↔ R1 | 13..17, 4..5 | `asphalt` |
| C2 | R1 ↔ R2 (qua cổng) | 22..23, 9..13 | `concrete` |
| C3 | R2 ↔ R3 | 11..15, 19..20 | `concrete` |
| C4 | R2 ↔ R5 (lối container) | 33..37, 19..20 | `concrete` |
| C5 | R2 ↔ R4 | 30..31, 9..13 | `concrete` |
| C6 | R2 ↔ R6 | 22..23, 27..30 | `concrete` |
| C7 | R6 ↔ R7 | 31..35, 33..34 | `concrete` |
| C8 | R6 ↔ R8 | 11..15, 33..34 | `concrete` |
| C9 | R3 ↔ R8 | 5..6, 25..30 | `wood_planks` |

Quy tắc dựng: như Màn 8 — toạ độ trong `Editor/Level10Layout.cs`; `Room` → `SurroundWithWalls` → đè tường theo theme;
nước cầu tàu vẽ bằng `kit.WaterRect(...)` (không walkable); R1 và R4 chỉ cách nhau tường `x = 29`.

## Nội dung từng room

| Room | Vai trò | Nội dung (prop City / icon) | Kẻ thù |
|---|---|---|---|
| R0 Đường vào | START · [Trốn] | Spawn `city-10-start` ~ (4, 5). `dumpster` = nơi trốn, `street_lamp`, `bollard`. | Không |
| R1 Trạm cổng | [Sự kiện] | `harbor_gate_00..03` ~ (22.5, 8) chắn miệng C2: cần `port_pass` → objective 1 → cổng mở, tắt collider. `police_desk` trạm gác, `alarm_light`. | 1 cảnh sát gác trong trạm, quay đầu theo chu kỳ |
| R2 Bãi container A | [Trốn] · [Sự kiện] | Hub. 6–8 `container_00..02` xếp thành mê cung (collider, che tầm nhìn), `crate_stack`. Vùng tối giữa các dãy container. Support: `stone`, `glass_bottle`. | 2 cảnh sát đèn pin: lính cột tây chỉ đi nửa bắc (y 21.5–25); góc tối tây nối liền dải tối phía nam, phủ cả miệng C3 |
| R3 Văn phòng ký gửi | [Đồ] · [Trốn] | `courier_locker_00/01` ~ (4, 22) → objective 2, thưởng `courier_package`. `crate_stack`; `dumpster` sau văn phòng = nơi trốn. | 1 camera trong văn phòng (luôn bật — không có cầu dao) |
| R4 Cabin cần cẩu | [Sự kiện] | `crane_console_00..03` ~ (34, 6): cần `courier_package` → objective 3 → console chạy 4 frame; container chặn trong R5 biến mất, một container mới xuất hiện ở vị trí đã hạ. | 1 cảnh sát tuần tra R4 ↔ miệng C5 |
| R5 Bãi container B | [Sự kiện] · [Đồ] | Container chặn ~ (39, 19.5) bịt miệng C4 cho tới objective 3. Container của đồng bọn ~ (49, 22): mở gói hàng → `boat_key` → objective 4, **checkpoint `after-boat-key`** ~ (40, 17), bật **báo động toàn khu + đồng hồ 60 s**. Support: `energy_drink`. | Không (yên tĩnh trước bão) |
| R6 Nhà kho | [Trốn] · [Trống] | `crate_stack`, `oil_drum`, vùng tối lớn. `dumpster` = nơi trốn (chỉ an toàn trước finale; trong finale đồng hồ vẫn chạy). | 1 cảnh sát gác phía bắc cửa C7 (~3 ô), lách qua được sát tường nam trong bóng tối |
| R7 Cầu tàu | EXIT · [Sự kiện] | Mép cầu tàu `quay_edge_*`, nước `harbor_water`. **Ca nô** ~ (50, 36) trên nước, sát mép: cần `boat_key` → objective 5 → `CampaignCompleted` → màn hình chiến thắng. `alarm_light_00/01` nhấp nháy trong finale, `street_lamp`. | 1 cảnh sát tuần tra dọc cầu tàu (chỉ xuất hiện khi finale bắt đầu); dải tối mép nước (do thân tàu che) để lẻn tới ca nô |
| R8 Lán công nhân | [Trống] · [Trốn] | `crate_stack`, `dumpster` = nơi trốn. Support: `energy_drink` thứ hai (cho người chọn đường vòng). | Không |

Tổng: 6 cảnh sát (+1 xuất hiện ở finale), 1 camera, 4 nơi trốn, 5 support item, 1 checkpoint quest.

### Kịch bản cần cẩu (sự kiện R4 → R5)

1. Tương tác `crane_console` khi đang giữ `courier_package` → objective 3.
2. `crane_console` chạy `00 → 03`; HUD báo "Cần cẩu đã nhấc container — lối vào bãi B đã mở".
3. Container chặn ở miệng C4 bị ẩn (tắt collider); một container hiện ra ở chỗ trống phía bắc R5 (chỉ để trang trí,
   cho thấy container đã được nhấc sang). Dùng `kit.Reveal(objective, show, hide)` đã có.

### Kịch bản finale (sự kiện R5 → R7)

1. Lấy `boat_key` → objective 4 → lưu checkpoint `after-boat-key` **trước** khi bật báo động (retry luôn bắt đầu lại
   từ đầu 60 s).
2. Còi báo động toàn khu: mọi cảnh sát chuyển sang **Nghi ngờ** (tầm nhìn tăng như sau `ReportAlarm`), `alarm_light`
   nhấp nháy, nhạc chuyển `music.chase`.
3. HUD hiện **đồng hồ đếm ngược 60 s** ở giữa trên màn hình.
4. Một cảnh sát mới xuất hiện ở R7 tuần tra dọc cầu tàu.
5. Tới ca nô và tương tác trước khi hết giờ → objective 5 → phá đảo.
6. Hết giờ → coi như bị bắt → màn hình bị bắt → chơi lại từ `after-boat-key` (đồng hồ reset về 60 s).
7. Bị cảnh sát bắt trong finale → giống bị bắt bình thường, cũng reset về `after-boat-key`.

## Hiện trạng: có sẵn / còn thiếu

| Hạng mục | Trạng thái |
|---|---|
| Tile City (`concrete_*`, `dock_edge_*`, `quay_edge_*`, `harbor_water`, `warehouse_wall`, `road_line_*`) | Có |
| Props `harbor_gate_00..03`, `courier_locker_00/01`, `crane_console_00..03`, `container_00..02`, `alarm_light_00/01`, `police_desk` | Có |
| Icon `port_pass`, `boat_key`, `energy_drink`, support items | Có |
| Objective + campaign data (`Level10_Objectives`, `CampaignLevel10`, scene `Level10_Harbor`, `isFinalLevel`) | Có |
| `LevelKit`: `Gate` (frame), `Chest`, `QuestAction`, `Reveal`, `WaterRect`, guard, dark zone, checkpoint, map layout | Có |
| Kết thúc campaign: `CampaignCompleted` → `ShowCampaignVictory()` | Có |
| `GuardBrain.TriggerAlarm` / `ReportAlarm` (tăng tầm nhìn 30 s) | Có — finale cần giữ tới hết 60 s |
| Nhạc `music.chase` | Có |
| **G1** Báo động toàn khu + đồng hồ 60 s: bật khi objective 4, HUD đếm ngược, hết giờ = bị bắt, reset khi retry | **Thiếu** |
| **G2** Cảnh sát chỉ xuất hiện khi finale (R7) | **Thiếu** — có thể dùng `Reveal` bật GameObject guard theo objective 4; cần kiểm tra `GuardBrain` bật giữa chừng |
| **G3** Sprite ca nô | **Thiếu** trong City; có `skiff.png` ở Forest (Màn 5) — tái dùng hay sinh mới (xem Open Questions) |
| **G4** Mở gói hàng là hành động ở container của đồng bọn (không phải menu túi đồ) | Dùng `QuestAction` trên container — có sẵn |
| **G5** `alarm_light` nhấp nháy khi finale | **Thiếu** script nhấp nháy đơn giản (đổi `alarm_light_00/01` theo chu kỳ) |
| **G6** Mang `port_pass` từ Màn 9 sang | Có cơ chế carry; cần test liên tục Màn 9 → 10 |

## Tech Stack

Unity 6000.6.6f1, 2D URP, Tilemap, Physics2D, Input System, Test Framework. Không thêm dependency.

## Commands

- Build scene: `Unity -batchmode -quit -projectPath <repo> -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevel10`
  (thêm mới, gọi kèm `ConfigureCampaign`).
- Test: `Unity -batchmode -projectPath <repo> -runTests -testPlatform EditMode|PlayMode -testResults <tmp>/x.xml`.
- Ảnh tổng quan: `BatchCommands.CaptureLevel10`.

## Project Structure

```
Assets/BreakoutIsle/Editor/Level10Layout.cs            → toạ độ room/hành lang
Assets/BreakoutIsle/Editor/Level10SceneBuilder.cs      → builder mới
Assets/BreakoutIsle/Scenes/Level10_Harbor.unity        → output của builder (không sửa tay)
Assets/BreakoutIsle/Runtime/Gameplay/FinaleCountdown.cs → báo động toàn khu + đồng hồ 60 s (G1)
Assets/BreakoutIsle/Runtime/UI/GameHudController.cs    → hiển thị đồng hồ
Assets/BreakoutIsle/Runtime/QA/QaRoutes.cs             → route city-10 (đường finale chính + đường vòng)
Assets/BreakoutIsle/Tests/EditMode/Level10LayoutTests.cs, FinaleCountdownTests.cs
```

## Code Style

Bám theo `Level07SceneBuilder`. ID ổn định dạng `city-10-<tên>` (vd `city-10-crane-console`); chuỗi hiển thị tiếng
Việt. Logic đồng hồ tách hàm thuần để test EditMode, giống `WitnessMath` / `PawnshopOwnerLogic`.

```csharp
// Cần cẩu: objective 3 ẩn container chặn, hiện container đã hạ.
kit.QuestAction(console, "city-10-crane-console", "container_route_opened", "Điều khiển cần cẩu", "interact", 1f);
kit.Reveal("container_route_opened", show: new[] { loweredContainer }, hide: new[] { blockingContainer });
```

## Testing Strategy

- **EditMode:** `Level10LayoutTests` (9 room / 9 hành lang, không chồng lấn, chỉ vùng nối mới kề nhau, flood fill từ
  R0 khi cổng và container mở; **không** tới R2 khi cổng đóng, **không** tới R5 khi container chặn; hành lang không
  có object gameplay).
- **EditMode (G1):** đồng hồ bắt đầu đúng 60 s khi objective 4; về 0 thì phát sự kiện "hết giờ" đúng một lần; restore
  checkpoint đặt lại 60 s; objective 5 xong thì dừng đồng hồ.
- **PlayMode:** `Ghost_Level10`, `Stealth_Level10`; route finale chạy (dùng `energy_drink`) tới ca nô trong 60 s;
  test riêng: đứng yên sau objective 4 → hết giờ → bị bắt → retry ở `after-boat-key` với đồng hồ 60 s.
- `CampaignContinuityTests`: chạy liền Màn 7 → 10, kết thúc bằng `CampaignCompleted`.
- Toàn bộ suite hiện có không được giảm số test pass.

## Boundaries

- **Always:** chỉ dùng tile/props City có sẵn; giữ đúng ID objective; hành lang không chứa nội dung; checkpoint finale
  lưu **trước** khi đồng hồ chạy.
- **Ask first:** đổi thời gian 60 s; thêm/bớt cảnh sát finale; thêm room/liên kết; tái dùng `skiff` của Forest hay
  sinh ca nô mới; đổi objective data.
- **Never:** để ca nô dùng được trước objective 4; để đồng hồ chạy tiếp sau khi retry mà không reset; sửa tay scene.

## Success Criteria

- [ ] Builder dựng đúng 9 room + 9 hành lang + mặt nước cầu tàu; test layout pass.
- [ ] Đi hết 5 objective không softlock; cổng và container chặn đúng cho tới objective tương ứng.
- [ ] Finale: báo động, mọi cảnh sát Nghi ngờ, đồng hồ 60 s; tới ca nô kịp → màn hình chiến thắng.
- [ ] Hết giờ hoặc bị bắt trong finale → retry ở `after-boat-key`, đồng hồ 60 s, `boat_key` còn trong túi.
- [ ] Vào Màn 10 từ Màn 9 còn `port_pass`; quẹt thẻ thì thẻ bị tiêu hao.
- [ ] Bản đồ Tab/minimap hiện 9 room tên tiếng Việt, marker cổng, tủ ký gửi, cần cẩu, container, ca nô.

## Open Questions

1. 60 s cho quãng ~60 m (qua hub R2) có quá dễ/khó không? Muốn đặt `boat_key` xa hơn hay gần hơn?
2. Ca nô: tái dùng `skiff.png` của Forest (đổi màu cho hợp thành phố) hay sinh sprite ca nô City mới?
3. Camera ở R3 có cần cầu dao riêng không, hay luôn bật cho khó?
4. Có muốn chó ở bãi container (thiết kế gốc chỉ nhắc chó ở Màn 9)?
5. Sau khi phá đảo: màn hình chiến thắng hiện tại đủ chưa, hay cần cảnh kết (cutscene/credit)?
6. Mô tả objective trong asset đang là tiếng Anh — dịch sang tiếng Việt?

## Note

- Muốn tạo sprite/tile mới thì phải phân tích style của project hiện tại và ý tưởng trước khi vẽ.
- Sau khi dựng map, đặt đồ vật và cảnh sát, xuất một ảnh overview toàn map để duyệt trước.
