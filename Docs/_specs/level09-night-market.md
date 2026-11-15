# Spec: Map 3 – Màn 9 – Chợ đêm & trung tâm (`city-09`)

> Trạng thái: **Draft – chờ review**. Viết dựa trên `GameDesignOriginal.txt` (mục 5–7), `Map3Walkthrough.md`,
> `CampaignObjectives.md`, `ImplementationPlan.md`, `_specs/art-style.md`, `_specs/level07-shanty-town.md`, asset
> trong `Art/Environment/City/` và API `Editor/LevelKit.cs` ở commit `4050928`.

## Objective

Dựng scene `Level09_NightMarket` theo mô hình **room + hành lang** như Màn 7–8:

- **Room** = khu vực có tên trên bản đồ, mang 0..n vai trò: **[Đồ]**, **[Trốn]**, **[Sự kiện]** hoặc **[Trống]**.
- **Hành lang** = dải đi bộ rộng 2 ô nối **đúng hai room đã liên kết**; chỉ để di chuyển, không đặt nội dung.
- Nền và tường chỉ dùng **tile City có sẵn**; vật thể dùng **props City có sẵn** (`market_stall`, `market_breaker`,
  `police_desk`, `harbor_gate`, `street_lamp`, `bollard`, `dumpster`, `crate_stack`, `alarm_light`) và icon có sẵn.

Đây là màn **khó nhất về số lượng kẻ thù**: camera, cảnh sát, chó và người dân xuất hiện cùng lúc. Đổi lại người
chơi có **đám đông** để lẩn vào và **pháo** để kéo đám đông. Có **hai đường vào đồn**: cửa trước qua quảng trường
(nhiều người, nhiều camera) và cửa sau qua hẻm điện + sân sau (ít người nhưng có chó).

Người dùng spec: người dựng scene (viết `Level09SceneBuilder`) và người review gameplay.

Chuỗi nhiệm vụ giữ nguyên dữ liệu đã có trong `Data/Level09_Objectives.asset`:

| # | Objective ID | Việc của người chơi | Room |
|---|---|---|---|
| 1 | `market_cameras_disabled` | Gạt cầu dao, ngắt điện toàn bộ camera khu chợ và đồn | R3 Hẻm điện |
| 2 | `port_pass_found` | Lấy **Thẻ ra vào bến cảng** (`port_pass`) trong phòng hồ sơ — **checkpoint**, thẻ mang sang Màn 10 | R6 Phòng hồ sơ |
| 3 | `harbor_gate_opened` | Dùng thẻ mở cổng ra bến cảng (cần `port_pass`, **không** tiêu hao) | R7 Cổng ra cảng |

`CampaignLevel09.carryQuestItemIdsToNextLevel = [port_pass]` đã có (YAML đã sửa ở Màn 7).

## Bố cục

### Đồ thị room

```
                     R8 Bãi đỗ xe ──────C11────── R7 Cổng ra cảng (EXIT)
                         │C10                          │C9
R1 Dãy sạp tây ──C3── R2 Quảng trường ──C6── R5 Đồn cảnh sát ──C8── R6 Phòng hồ sơ
   │C1                   │C4                     │C7 (cửa sau)
R0 Lối lên (START) ─C2─ R3 Hẻm điện ────C5──── R4 Sân sau đồn
```

- 9 room, 11 hành lang.
- **Hai đường vào đồn:** cửa trước R2 → C6 → R5; cửa sau R3 → R4 → C7 → R5.
- **Hai đường ra cổng:** qua đồn R5 → C9 → R7, hoặc vòng R2 → R8 → C11 → R7 (không phải quay lại đồn sau khi lấy thẻ).
- Vòng R0–R1–R2–R3–R0 để cắt đuôi.

### Lưới tile (toạ độ ô, inclusive; 1 ô = 1 m)

Map 56×40 ô (lớn hơn Màn 7–8 vì có 9 room), biên `x 0..55, y 0..39`.

| ID | Tên (hiện trên bản đồ) | Rect `x, y` | Sàn | Tường quanh |
|---|---|---|---|---|
| R0 | Lối lên từ cống — `LỐI LÊN` | 2..9, 2..8 | `asphalt`, điểm `asphalt_drain` | `brick_wall` |
| R1 | Dãy sạp tây — `DÃY SẠP` | 2..13, 15..25 | `cobblestone`, điểm `cobblestone_puddle` | `brick_wall` |
| R2 | Quảng trường trung tâm — `QUẢNG TRƯỜNG` | 19..33, 14..25 | `cobblestone`; vạch `crosswalk_h/v` ở các lối ra | `brick_wall` |
| R3 | Hẻm điện — `HẺM ĐIỆN` | 16..27, 2..8 | `dirt_alley`, điểm `asphalt_puddle` | `corrugated_wall` |
| R4 | Sân sau đồn — `SÂN SAU` | 33..42, 2..9 | `concrete`, điểm `concrete_oil_stain` | `brick_wall` |
| R5 | Đồn cảnh sát — `ĐỒN` | 38..46, 16..25 | `concrete`, điểm `concrete_bay_line` | `warehouse_wall` |
| R6 | Phòng hồ sơ — `HỒ SƠ` | 49..53, 17..24 | `wood_planks` | `warehouse_wall` |
| R7 | Cổng ra cảng — `CỔNG CẢNG` | 38..48, 31..37 | `asphalt`, `road_line_h`, `concrete_hazard` trước cổng | `brick_wall` |
| R8 | Bãi đỗ xe — `BÃI ĐỖ XE` | 19..30, 31..37 | `asphalt`, `concrete_bay_line` | `corrugated_wall` |

| ID | Nối | Rect `x, y` | Sàn |
|---|---|---|---|
| C1 | R0 ↔ R1 | 5..6, 9..14 | `asphalt` |
| C2 | R0 ↔ R3 | 10..15, 4..5 | `dirt_alley` |
| C3 | R1 ↔ R2 | 14..18, 19..20 | `cobblestone` |
| C4 | R2 ↔ R3 | 22..23, 9..13 | `dirt_alley` |
| C5 | R3 ↔ R4 | 28..32, 4..5 | `dirt_alley` |
| C6 | R2 ↔ R5 (cửa trước đồn) | 34..37, 19..20 | `concrete` |
| C7 | R4 ↔ R5 (cửa sau đồn) | 40..41, 10..15 | `concrete` |
| C8 | R5 ↔ R6 | 47..48, 20..21 | `wood_planks` |
| C9 | R5 ↔ R7 | 42..43, 26..30 | `asphalt` |
| C10 | R2 ↔ R8 | 25..26, 26..30 | `asphalt` |
| C11 | R8 ↔ R7 | 31..37, 33..34 | `asphalt` |

Quy tắc dựng: như Màn 8 — toạ độ trong `Editor/Level09Layout.cs`; `Room` → `SurroundWithWalls` → đè tường theo theme;
giữa vùng không nối luôn có ≥ 1 ô tường.

## Nội dung từng room

| Room | Vai trò | Nội dung (prop City / icon) | Kẻ thù |
|---|---|---|---|
| R0 Lối lên | START · [Trốn] | Spawn `city-09-start` ~ (5, 4) cạnh `manhole_03` (nắp vừa mở từ dưới lên). `dumpster` = nơi trốn. `street_lamp`. | Không |
| R1 Dãy sạp tây | [Sự kiện] · [Đồ] | 4× `market_stall_00/01` thành hai dãy, **đám đông A** (cụm 5–6 người) giữa hai dãy. 2 camera quay quét. Support: `firecracker`, `tin_can`. | 3 người dân (2 người bán, 1 khách); 1 cảnh sát đứng đầu dãy |
| R2 Quảng trường | [Sự kiện] | `street_lamp` ×4 (vùng sáng), `bollard`, 2 sạp. **Đám đông B** quanh trung tâm, di chuyển chậm. 2 camera. Từ đây thấy cửa đồn (C6) và lối lên bãi xe (C10). Support: `glass_bottle`. | 2 người dân; 1 cảnh sát tuần tra vòng quanh đám đông |
| R3 Hẻm điện | [Sự kiện] · [Trốn] | `market_breaker_00..03` ~ (25, 7) → objective 1: tắt **mọi** camera thuộc mạch chợ (R1, R2, R5); `alarm_light` tắt theo. `dumpster` = nơi trốn. Vùng tối dọc tường bắc. Support: `meat`. | Chó đi tuần R3 ↔ R4 qua C5 (đánh hơi được trong vùng tối) |
| R4 Sân sau đồn | [Trốn] · [Đồ] | `crate_stack`, `oil_drum`; `dumpster` = nơi trốn. Cửa sau đồn ở miệng C7. Support: `stone`. | 1 cảnh sát đèn pin + chó (cùng con với R3) |
| R5 Đồn cảnh sát | [Sự kiện] | `police_desk` ×2, `crate_stack` (tủ hồ sơ tạm). 1 camera nhìn cửa trước. Không có nơi trốn. | 2 cảnh sát: 1 ngồi bàn (đứng yên, quay đầu), 1 tuần tra giữa hai cửa |
| R6 Phòng hồ sơ | [Đồ] | `police_desk` + pickup `port_pass` (icon `port_pass`) ~ (51, 22) → objective 2, **checkpoint `after-pass`** ~ (50, 19). | Không |
| R7 Cổng ra cảng | EXIT · [Sự kiện] | `harbor_gate_00..03` ~ (43, 36): cần `port_pass` → objective 3 → cổng mở → `AutoAdvance` sang Màn 10. `alarm_light_00/01`, `street_lamp`. | 1 cảnh sát gác trước cổng (quay đầu theo chu kỳ) |
| R8 Bãi đỗ xe | [Trống] · [Đồ] | Chỉ `bollard`, `oil_drum`, vùng tối lớn — đường vòng an toàn ra cổng. Support: `energy_drink` (để dành cho finale Màn 10). | Không |

Tổng: 6 cảnh sát, 1 chó, 5 camera, 5 người dân, 2 cụm đám đông, 3 nơi trốn, 6 support item, 1 checkpoint quest.

### Đám đông (R1, R2)

Theo `ImplementationPlan.md`:

1. Một **cụm đám đông** là một vùng tròn bán kính ~2 m vẽ vài người dân (hình người dân của Màn 7, đổi ngoại hình),
   **không có collider chặn** — người chơi đi xuyên qua được.
2. Người chơi đứng trong cụm được coi như ở **vùng tối** đối với cảnh sát và camera: tầm phát hiện giảm như `DarkZone`.
3. Người dân trong cụm **vẫn là nhân chứng**: chạy nhanh hoặc ném đồ ngay trong cụm vẫn bị hô hoán sau 2 s.
4. Cụm B ở R2 di chuyển chậm theo một vòng cố định quanh trung tâm quảng trường.

### Pháo (`firecracker`)

Ném pháo → nổ sau 3 s, tiếng động 12 m (đã có trong `SupportItemController`). **Thêm:** mọi cụm đám đông trong 12 m
dồn về điểm nổ trong ~8 s rồi trả về vị trí cũ. Người chơi dùng việc này để kéo đám đông che lối vào đồn.

### Camera và cầu dao

- Camera dùng `SecurityCamera` (đã có ở Màn 2), quét qua lại; thấy người chơi thì báo động cảnh sát gần đó.
- Cả 5 camera là `IPowerConsumer` nối vào `market_breaker` (`PowerSwitchInteractable`, như cầu dao Màn 2). Gạt cầu
  dao → camera tắt hẳn + objective 1. Không bật lại được.
- Objective 2 chỉ hoàn thành được sau objective 1 (thứ tự trong asset), nên phải tắt camera trước khi lấy thẻ.

## Hiện trạng: có sẵn / còn thiếu

| Hạng mục | Trạng thái |
|---|---|
| Tile City (`cobblestone`, `asphalt`, `concrete_*`, `crosswalk_*`, `road_line_*`, `warehouse_wall`, `corrugated_wall`) | Có |
| Props `market_stall`, `market_breaker_00..03`, `police_desk`, `harbor_gate_00..03`, `street_lamp`, `bollard`, `alarm_light`, `dumpster`, `manhole` | Có |
| Icon `port_pass`, `firecracker`, `meat`, `energy_drink`, support items | Có |
| Objective + campaign data (`Level09_Objectives`, `CampaignLevel09`, scene `Level09_NightMarket`, carry `port_pass`) | Có |
| `SecurityCamera` + `PowerSwitchInteractable` + `IPowerConsumer` | Có (Màn 2 dựng trực tiếp trong builder) |
| Chó `PoliceDogBrain` + `LevelKit.Dog`, miếng thịt dụ chó 8 s, mùi bị xoá khi lội nước | Có (Màn 4–6) |
| Người dân `CivilianWitness` + `LevelKit.Civilian`, sprite `Civilian01..03` | Có (Màn 7) |
| Pháo nổ 3 s, tiếng động 12 m | Có |
| **G1** Cụm đám đông: vùng che như dark zone, không chặn đường, người dân trong cụm vẫn là nhân chứng, cụm di chuyển theo vòng | **Thiếu** |
| **G2** Pháo kéo đám đông về điểm nổ rồi trả về | **Thiếu** |
| **G3** `LevelKit.Camera(...)` | **Thiếu** wrapper; Màn 2 dựng camera tay trong `Level02SceneBuilder` — gom lại thành hàm. Nối vào cầu dao thì `LevelKit.PowerSwitch(..., params consumers)` đã có |
| **G4** Thêm ngoại hình người dân cho đám đông (≥ 2 ngoại hình mới để cụm không lặp màu) | **Thiếu** — có thể chạy lại `Tools/recolor_civilians.py` với bảng màu mới |
| **G5** Cổng `harbor_gate` dùng cho cả lối ra Màn 9 lẫn cổng vào Màn 10 | Cần quyết định (xem Open Questions) |
| **G6** Thông báo kết thúc chapter khi Màn 10 chưa có scene | Có cơ chế `ChapterCompleted`; cần text riêng cho `city-10` |

## Tech Stack

Unity 6000.6.6f1, 2D URP, Tilemap, Physics2D, Input System, Test Framework. Không thêm dependency.

## Commands

- Build scene: `Unity -batchmode -quit -projectPath <repo> -executeMethod BreakoutIsle.Editor.BatchCommands.BuildLevel09`
  (thêm mới, gọi kèm `ConfigureCampaign`).
- Test: `Unity -batchmode -projectPath <repo> -runTests -testPlatform EditMode|PlayMode -testResults <tmp>/x.xml`.
- Ảnh tổng quan: `BatchCommands.CaptureLevel09`.

## Project Structure

```
Assets/BreakoutIsle/Editor/Level09Layout.cs             → toạ độ room/hành lang
Assets/BreakoutIsle/Editor/Level09SceneBuilder.cs       → builder mới
Assets/BreakoutIsle/Editor/LevelKit.cs                  → thêm Camera(...), Crowd(...) (G1, G3)
Assets/BreakoutIsle/Scenes/Level09_NightMarket.unity    → output của builder (không sửa tay)
Assets/BreakoutIsle/Runtime/Gameplay/CrowdCluster.cs    → đám đông (G1, G2)
Assets/BreakoutIsle/Runtime/QA/QaRoutes.cs              → route city-09 (cửa trước + cửa sau)
Assets/BreakoutIsle/Tests/EditMode/Level09LayoutTests.cs, CrowdClusterTests.cs
```

## Code Style

Bám theo `Level07SceneBuilder`. ID ổn định dạng `city-09-<tên>` (vd `city-09-camera-square-n`); chuỗi hiển thị tiếng
Việt. Logic đám đông tách hàm thuần (như `WitnessMath`) để test EditMode.

```csharp
// Mọi camera chợ nối vào một cầu dao; gạt cầu dao = objective 1.
// cameras: SecurityCamera[] từ kit.Camera(...) (G3). PowerSwitch đã nhận danh sách consumer qua params.
kit.PowerSwitch("Market Breaker", Theme, "market_breaker_00", "market_breaker_03", new Vector2(25f, 7f),
    "city-09-breaker", "market_cameras_disabled", "Ngắt cầu dao camera", cameras);
```

## Testing Strategy

- **EditMode:** `Level09LayoutTests` (9 room / 11 hành lang, không chồng lấn, chỉ vùng nối mới kề nhau, flood fill từ
  R0, hành lang không có object gameplay, điểm tuần tra của guard và chó chỉ nằm trên ô room).
- **EditMode (G1/G2):** người chơi trong cụm → hệ số phát hiện bằng dark zone; cụm không có collider chặn; pháo trong
  12 m kéo cụm về điểm nổ rồi trả về sau ~8 s.
- **EditMode:** gạt cầu dao → cả 5 camera `IsPowered == false` và không bật lại sau restore checkpoint.
- **PlayMode:** `Ghost_Level09`, `Stealth_Level09` (cửa trước, dùng pháo kéo đám đông), `Stealth_Level09_BackDoor`
  (cửa sau, dùng thịt dụ chó); restore `after-pass` giữ `port_pass`, camera vẫn tắt.
- `CampaignContinuityTests` chạy liền Màn 8 → 9 → 10: vào Màn 10 còn `port_pass`, không còn quest item nào khác.
- Toàn bộ suite hiện có không được giảm số test pass.

## Boundaries

- **Always:** chỉ dùng tile/props City có sẵn; giữ đúng ID objective; hành lang không chứa nội dung; đám đông không
  bao giờ chặn đường đi.
- **Ask first:** thêm/bớt camera, chó, cảnh sát so với bảng; thêm room/liên kết; dùng prop theme khác (vd `truck` của
  Forest làm gầm xe trốn ở R8); sinh asset mới; đổi objective data.
- **Never:** đặt camera hay đám đông trong hành lang; để thẻ cảng lấy được khi camera còn bật; sửa tay scene.

## Success Criteria

- [ ] Builder dựng đúng 9 room + 11 hành lang; test layout pass.
- [ ] Gạt cầu dao tắt cả 5 camera; lấy thẻ được sau đó; thẻ giữ qua checkpoint và sang Màn 10.
- [ ] Đi hết 3 objective bằng cả cửa trước và cửa sau đồn, không softlock.
- [ ] Đứng trong đám đông giảm phát hiện như vùng tối; chạy/ném trong đám đông vẫn bị hô hoán sau 2 s.
- [ ] Pháo kéo đám đông về điểm nổ rồi trả về.
- [ ] Bản đồ Tab/minimap hiện 9 room tên tiếng Việt, marker cầu dao, thẻ, cổng.

## Open Questions

1. Lối ra Màn 9 và cổng vào Màn 10 đều là "cổng cảng". Dùng `harbor_gate` cho cả hai, hay lối ra Màn 9 chỉ là
   barie/trạm gác (cần prop mới)?
2. Đám đông: vẽ bằng nhiều sprite người dân đứng sát nhau, hay sinh một sprite "cụm người" riêng?
3. Chó ở R3–R4 đi qua hẻm điện là bắt buộc phải đối mặt (cầu dao nằm ở R3). Có muốn thêm vũng nước trong R3 để xoá mùi?
4. Có cho gầm xe ở R8 làm nơi trốn (dùng `truck` của Forest) như thiết kế gốc nhắc "gầm xe" không?
5. Mô tả objective trong asset đang là tiếng Anh — dịch sang tiếng Việt?

## Note

- Muốn tạo sprite/tile mới thì phải phân tích style của project hiện tại và ý tưởng trước khi vẽ.
- Sau khi dựng map, đặt đồ vật, cảnh sát, camera, đám đông, xuất một ảnh overview toàn map để duyệt trước.
