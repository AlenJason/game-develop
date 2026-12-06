# Spec: Map 3 – Màn 7 – Khu ổ chuột (`city-07`)

> Trạng thái: **Draft – chờ review**. Viết dựa trên `GameDesignOriginal.txt` (mục 5–7), `Map3Walkthrough.md`,
> `CampaignObjectives.md`, `_specs/art-style.md`, asset trong `Art/Environment/City/` và API `Editor/LevelKit.cs`
> ở commit `8a4c07b`.

## Objective

Dựng scene `Level07_ShantyTown` (màn đầu tiên của Map 3) theo mô hình **room + hành lang**:

- **Room** = một khu vực có tên trên bản đồ. Mỗi room mang 0..n *vai trò*: chứa đồ, chứa nơi trốn, chứa sự kiện,
  hoặc **trống** (chỉ có không gian, che chắn, ánh sáng).
- **Hành lang** = dải đi bộ nối **đúng hai room đã liên kết** với nhau. Hành lang chỉ để di chuyển: không đặt vật
  phẩm, nơi trốn, sự kiện hay checkpoint trong hành lang.
- Nền và tường chỉ dùng **tile City có sẵn** (`Art/Environment/City/Tiles`). Vật thể đặt sau khi dựng tile, dùng
  **props City có sẵn** (`Art/Environment/City/Props`) và icon UI có sẵn cho vật phẩm.

Người dùng spec: người dựng scene (viết `Level07SceneBuilder`) và người review gameplay.

Chuỗi nhiệm vụ giữ nguyên dữ liệu đã có trong `Data/Level07_Objectives.asset`:

| # | Objective ID | Việc của người chơi | Room |
|---|---|---|---|
| 1 | `civilian_clothes_found` | Lấy bộ quần áo trên dây phơi, mặc vào | R1 Sân phơi đồ |
| 2 | `pawnshop_owner_distracted` | Tạo tiếng động để chủ tiệm rời quầy | R4 Tiệm cầm đồ |
| 3 | `pawnshop_safe_key_found` | Lấy chìa khoá két sau quầy | R4 Tiệm cầm đồ |
| 4 | `cipher_note_found` | Mở két lấy tờ mật mã — **checkpoint** | R5 Kho sau tiệm |
| 5 | `city_transition_opened` | Mang tờ mật mã xuống nắp cống | R7 Lối xuống cống |

## Bố cục

### Đồ thị room

```
            R7 Lối xuống cống (EXIT)
                    │C9
R1 Sân phơi ──C3── R3 Quảng trường ──C5── R4 Tiệm cầm đồ
   │C1                  │C4                   │C8 (cửa trong)
R0 Bãi xe (START) ─C2─ R2 Hẻm rác ──C6── R6 Nhà hoang ──C7── R5 Kho sau tiệm
```

- 8 room, 9 hành lang. Có **hai đường tới két**: cửa trước (R3 → R4 → R5) và cửa sau (R2 → R6 → R5). Đường sau
  dài hơn nhưng ít người dân hơn — người chơi chọn rủi ro.
- Vòng R0–R1–R3–R2–R0 cho phép cắt đuôi cảnh sát mà không cụt đường.

### Lưới tile (toạ độ ô, inclusive; 1 ô = 1 m)

Tiệm cầm đồ nhìn từ ngoài là căn nhà `pawn_house` (khá giả hơn xóm ổ chuột: mái ngói, tường vữa, tủ kính trưng đồ) đứng
trên R8; nội thất R4 + C8 + R5 nằm ngoài map (vòng tường riêng 67..76, 15..34). Hai cửa bấm E (`DoorPortal`,
`Level07Layout.Doors`): cửa trước R8 (41,20) ↔ R4 (71,16), cửa sau C7 (47,31) ↔ R5 (75,30). Camera tự giữ trong vùng nội
thất khi Rook ở trong (`PixelCameraFollow.rooms`).

Map 50×36 ô, biên `x 0..49, y 0..35` bọc tường biên.

| ID | Tên (hiện trên bản đồ) | Rect `x, y` | Sàn | Tường quanh |
|---|---|---|---|---|
| R0 | Bãi xe — `BÃI XE` | 2..11, 2..9 + 12..15, 5..9 (chữ L, sân trước nhà gạch) | `asphalt`, điểm `asphalt_cracked`/`asphalt_puddle` | dãy nhà ổ chuột `slum_*` (ô tường = va chạm vô hình) |
| R1 | Sân phơi đồ — `SÂN PHƠI` | 2..12, 16..25 | `dirt_alley`, điểm `cobblestone_puddle` | `brick_wall` |
| R2 | Hẻm rác — `HẺM RÁC` | 18..27, 2..8 | `dirt_alley`, điểm `asphalt_drain` | `brick_wall` |
| R3 | Quảng trường — `QUẢNG TRƯỜNG` | 14..37, 17..24 (phố chợ dài, hai lề sạp đối diện, không nhà xung quanh) | `cobblestone`, điểm `cobblestone_puddle` | `brick_wall` |
| R4 | Tiệm cầm đồ — `TIỆM CẦM ĐỒ` (nội thất) | 68..75, 16..23 (ngoài map, dịch +30 ô) | `wood_planks` | `brick_wall` |
| R5 | Kho sau tiệm — `KHO` (nội thất) | 68..75, 28..33 (ngoài map, dịch +30 ô) | `concrete` | `brick_wall` |
| R6 | Nhà hoang — `NHÀ HOANG` | 36..45, 2..9 + 30..35, 5..9 (sân trước nhà 2 tầng) | `concrete_cracked`, điểm `concrete_oil_stain` | dãy nhà ổ chuột `slum_*` (ô tường = va chạm vô hình; cột x = 46 giữ gạch vì là tường hành lang C7) |
| R7 | Lối xuống cống — `CỐNG` | 20..28, 30..34 + 29..31, 32..34 | `asphalt`, `asphalt_drain` | `brick_wall` |
| R8 | Phố trước tiệm — `TIỆM CẦM ĐỒ` | 40..45, 17..20 | `cobblestone` | mặt tiền `pawn_house` (cửa E ở ô 41,21) + hàng rào tôn |

| ID | Nối | Rect `x, y` | Sàn |
|---|---|---|---|
| C1 | R0 ↔ R1 | 6..7, 10..15 | `dirt_alley` |
| C2 | R0 ↔ R2 | 16..17, 5..6 | `asphalt` |
| C3 | R1 ↔ R3 | 13, 20..21 | `dirt_alley` |
| C4 | R2 ↔ R3 | 22..23, 9..16 | `dirt_alley` |
| C5 | R3 ↔ R8 (phố vào tiệm) | 38..39, 17..20 | `cobblestone` |
| C6 | R2 ↔ R6 | 28..29, 5..8 + 29, 9 | `dirt_alley` |
| C7 | R6 ↔ R5 (hẻm sau, chữ L; cuối hẻm là cửa sau `pawn_backdoor`, E ở ô 47,32) | 46..48, 5..6 + 47..48, 7..31 | `dirt_alley` |
| C8 | R4 ↔ R5 (cửa trong, nội thất) | 71..72, 24..27 | `wood_planks` |
| C9 | R3 ↔ R7 | 23..24, 25..29 | `asphalt` |

Ranh giới (theo `Docs/Nguyên tắc tạo map.md`): chỉ R4, R5 và C8 giữ tường gạch (nhà thật). Khu ngoài trời có nhà
`slum_*` làm ranh giới; ô tường nằm dưới nhà thành tường vô hình, chỗ còn lại là hàng rào tôn `corrugated_wall`. Room
mở rộng tới sát mặt tiền nhà, hành lang chỉ là hẻm ngắn giữa hai dãy. Builder báo lỗi nếu mái nhà che ô đi được.

Quy tắc dựng (khớp `LevelKit`):

- Room và hành lang đều vẽ bằng `kit.Room(...)` để vào tập `Walkable`; sau đó gọi `kit.SurroundWithWalls(...)` một
  lần cho tường biên, rồi đè tường theo theme của từng room (bảng trên) bằng `kit.Walls.SetTile`.
- Hành lang rộng **2 ô** (đủ cho A* của guard và collider người chơi); C7 nhánh nối R5 rộng 2 ô theo trục y.
- Giữa hai vùng walkable không liên kết phải có **ít nhất 1 ô tường**. Bảng trên đã chừa: R4/R5/R6 kết thúc ở
  `x = 45`, tường `x = 46`, hẻm C7 ở `x = 47..48`.
- Tường dày 1 ô (art-style: wall cap 1 tile, xếp chồng sẽ thành sọc).
- Tile viền (`curb_*`, `alley_edge_*`) chỉ dùng trang trí mép room ngoài trời nếu ghép không lộ đường nối; không bắt buộc.

## Nội dung từng room

Ký hiệu vai trò: **[Đồ]** vật phẩm nhiệm vụ/hỗ trợ · **[Trốn]** nơi ẩn nấp hoàn toàn · **[Sự kiện]** tương tác hoặc
kịch bản · **[Trống]** không có gì ngoài che chắn/ánh sáng.

| Room | Vai trò | Nội dung (prop City / icon) | Kẻ thù |
|---|---|---|---|
| R0 Bãi xe | START · [Trốn] | Spawn `city-07-start` ~ (5, 4). `crate_stack`, `oil_drum_00/01` làm che chắn. `dumpster` = nơi trốn. Đèn `street_lamp` 1 cái. | Không |
| R1 Sân phơi | [Đồ] · [Sự kiện] | `clothesline_00` (có quần áo) → đổi sang `clothesline_01` (trống) sau khi lấy. Pickup `civilian_clothes` → objective 1, **đổi outfit sang `civilian`**. Vùng tối góc tây bắc. | 1 người dân đứng phơi đồ |
| R2 Hẻm rác | [Trốn] · [Đồ] | 2× `dumpster` (nơi trốn), `oil_drum`. Support: `tin_can`, `stone`. Vùng tối dọc tường nam. | 1 cảnh sát tuần tra R2 ↔ C4 |
| R3 Quảng trường | [Sự kiện] | Phố chợ: 12 sạp hai lề đối diện (lề bắc `market_stall_00/01`, lề nam `market_stall_back_00/01` quay quầy ra đường), người bán sau quầy, 2× `street_lamp`. Support: `glass_bottle`. Là ngã tư chính: thấy được cửa tiệm và lối cống. | 1 cảnh sát đi bắc–nam qua khe giữa hai cụm sạp (C4 ↔ C9); 12 người bán + 4 nhóm khách |
| R4 Tiệm cầm đồ | [Sự kiện] · [Đồ] | `pawn_counter` + **chủ tiệm** đứng sau quầy. Điểm tiếng động (thùng hàng góc đông bắc). Khi chủ tiệm rời quầy → objective 2, chìa `pawnshop_safe_key` (icon `brass_key`) sau quầy lấy được → objective 3. Không có nơi trốn. | Chủ tiệm |
| R5 Kho sau tiệm | [Sự kiện] · [Đồ] | `pawn_safe_00` → `pawn_safe_01` khi mở; dùng chìa → `cipher_note` → objective 4, **checkpoint `after-cipher`** tại cửa C8. `crate_stack` che chắn. | Không |
| R6 Nhà hoang | [Trống] | Chỉ `crate_stack`, `oil_drum` và vùng tối phủ gần cả phòng. Support: `energy_drink` (phần thưởng cho đường vòng). | Không |
| R7 Lối xuống cống | EXIT · [Sự kiện] | `manhole_00..03` (4 frame mở). Tương tác cần `cipher_note` → objective 5 → `AutoAdvance` sang Màn 8. `street_lamp` + `alarm_light_00` trang trí. | 1 cảnh sát đứng gác, quay đầu theo chu kỳ |

Tổng: 4 cảnh sát, 3 người dân + 1 chủ tiệm, 3 nơi trốn (`dumpster`), 5 support item, 1 checkpoint quest.

### Kịch bản chủ tiệm (sự kiện R4)

1. Mặc định đứng sau quầy, nhìn ra cửa trước C5 (vùng nhìn như người dân: 120° / 5 m).
2. Nghe tiếng động trong tiệm (ném đồ chạm điểm tiếng động, hoặc tiếng động bán kính ≥ 6 m phủ tới quầy) → đi tới
   điểm đó, đứng kiểm tra ~6 s, rồi quay về quầy.
3. Lúc rời quầy → hoàn thành `pawnshop_owner_distracted`. Chìa sau quầy lấy được từ lúc này trở đi (objective không
   bị huỷ khi chủ tiệm quay lại).
4. Chủ tiệm **không bắt** người chơi; nhìn thấy hành vi khả nghi thì hô hoán giống người dân (2 s → báo cảnh sát 15 m).

### Người dân

Theo `ImplementationPlan.md`: vùng nhìn 120° / 5 m có line of sight; thấy đồ tù, chạy nhanh hoặc ném đồ liên tục 2 s
thì báo cảnh sát trong 15 m; không bắt. Mặc đồ thường chỉ tắt nghi ngờ do trang phục. Người dân đứng yên hoặc đi
quãng ngắn trong room của mình, **không** đi qua hành lang.

## Hiện trạng: có sẵn / còn thiếu

| Hạng mục | Trạng thái |
|---|---|
| Tile City (47 PNG, 32×32) | Có. `LevelKit.Tile("City", ...)` tự tạo asset vào `Tiles/City/` |
| Props City cho màn 7 (`clothesline`, `pawn_counter`, `pawn_safe`, `dumpster`, `crate_stack`, `oil_drum`, `manhole`, `market_stall`, `street_lamp`, `bollard`) | Có |
| Icon `civilian_clothes`, `cipher_note`, `brass_key`, support items | Có |
| Objective + campaign data (`Level07_Objectives`, `CampaignLevel07`, scene name `Level07_ShantyTown`) | Có |
| `LevelKit`: room, tường, prop, hiding, pickup, quest action, guard, dark zone, checkpoint, auto-advance, map layout | Có |
| Animation Rook đồ thường (idle/walk/run/...) + `PlayerOutfitAnimator`, `LevelSession.SetOutfit` | Có |
| **G1** Runtime người dân (vision 120°/5 m, báo động sau 2 s) | **Xong** — `CivilianWitness` + `WitnessMath` |
| **G2** Sprite người dân (≥ 3 ngoại hình, 8 hướng) và chủ tiệm | **Xong** — `Art/Characters/Civilian01..03`, `PawnOwner` (đổi bảng màu từ Guard bằng `Tools/recolor_civilians.py`; so sánh: `art-style/level07_civilians_compare.png`) |
| **G3** Hành vi chủ tiệm (nghe tiếng → rời quầy → quay về) | **Xong** — `PawnshopOwner`, nghe `NoiseSystem.ItemLanded` |
| **G4** Nhặt quần áo → gọi `SetOutfit("civilian")` | **Xong** — `QuestPickup.outfitId` |
| **G5** Ambience `city_ambience.mp3` trong `AudioCatalog` | Cần kiểm tra khi build |

G1–G3 là việc lớn nhất; có thể làm màn 7 theo hai bước: (1) dựng map + đồ + guard, tạm bỏ người dân; (2) thêm người
dân/chủ tiệm khi G1–G3 xong.

## Tech Stack

Unity 6000.6.6f1, 2D URP, Tilemap, Physics2D, Input System, Test Framework — như các màn 1–6. Không thêm dependency.

## Commands

- Build scene: menu `Breakout Isle/Scenes/Build Level 07 Shanty Town` (hoặc qua `Editor/BatchCommands.cs` khi chạy batch).
- Test: Unity Test Runner → EditMode (`BreakoutIsle.EditModeTests`).
- Ảnh tổng quan: `Editor/SceneOverviewCapture.cs`.

## Project Structure

```
Assets/BreakoutIsle/Editor/Level07SceneBuilder.cs   → builder mới, cùng khuôn Level06SceneBuilder
Assets/BreakoutIsle/Scenes/Level07_ShantyTown.unity → output của builder (không sửa tay)
Assets/BreakoutIsle/Tiles/City/                     → Tile asset do LevelKit sinh
Assets/BreakoutIsle/Runtime/Gameplay/               → runtime người dân / chủ tiệm (G1, G3)
Assets/BreakoutIsle/Tests/EditMode/                 → test mới
```

## Code Style

Bám theo `Level06SceneBuilder`: một hàm `Build()`, room/hành lang khai báo thành bảng dữ liệu ở đầu hàm để đối chiếu
được với spec này.

```csharp
// Room và hành lang: đúng toạ độ trong spec, một dòng mỗi vùng.
static readonly RectInt[] Rooms = { new RectInt(2, 2, 10, 8) /* R0 */, /* ... */ };
foreach (var r in Rooms) kit.Room(r.xMin, r.yMin, r.xMax - 1, r.yMax - 1, (x, y) => asphalt);
kit.SurroundWithWalls(brick, new Rect(0, 0, 49, 35));
```

ID ổn định dạng `city-07-<tên>` (vd `city-07-dumpster-alley-a`); chuỗi hiển thị tiếng Việt.

## Testing Strategy

- **EditMode (mới):** test dữ liệu layout — mỗi hành lang chạm đúng 2 room trong đồ thị; không cặp room/hành lang
  nào không liên kết lại kề nhau; mọi room tới được từ R0 (flood fill trên `Walkable`).
- **EditMode (mới, khi làm G1/G3/G4):** người dân báo động sau đúng 2 s; đồ thường tắt nghi ngờ trang phục nhưng không
  tắt nghi ngờ chạy/ném; chủ tiệm rời quầy khi nghe tiếng; nhặt quần áo đổi outfit và lưu qua checkpoint.
- **Play Mode / QA route:** thêm route `city-07` vào `QaRoutes` đi hết 5 objective cả bằng cửa trước lẫn cửa sau;
  restore checkpoint `after-cipher` giữ outfit + `cipher_note`; sang Màn 8 còn `cipher_note`.
- Chạy toàn bộ EditMode suite hiện có, không được giảm số test pass.

## Boundaries

- **Always:** chỉ dùng tile/props City có sẵn; giữ đúng ID objective trong `Level07_Objectives.asset`; hành lang không
  chứa nội dung; mọi room liệt kê trong `LevelMapLayout` với tên ở bảng trên.
- **Ask first:** thêm/đổi room hoặc liên kết so với đồ thị; dùng prop theme khác (Prison/Forest) trong màn này; sinh
  asset mới (sprite người dân, cửa tiệm); đổi objective data.
- **Never:** vẽ map thành một ảnh nền baked; đặt vật phẩm/nơi trốn trong hành lang; sửa tay scene do builder sinh.

## Success Criteria

- [ ] Builder dựng ra đúng 8 room + 9 hành lang theo bảng toạ độ; test layout pass.
- [ ] Mỗi room có đúng nội dung ở bảng "Nội dung từng room"; hành lang không có object gameplay nào.
- [ ] Đi hết 5 objective được bằng cả đường cửa trước và đường cửa sau, không softlock.
- [ ] Checkpoint `after-cipher` restore đúng: outfit thường, `cipher_note`, két đã mở, chìa đã dùng.
- [ ] Sang Màn 8 mang theo `cipher_note` và outfit thường; quest item khác bị xoá.
- [ ] Bản đồ Tab/minimap hiện 8 room với tên tiếng Việt, marker quần áo, két, nắp cống.
- [ ] Khi G1–G3 xong: người dân và chủ tiệm hoạt động đúng thông số ở trên.

## Open Questions

1. Làm màn 7 theo hai bước (map trước, người dân sau) hay chờ G1–G3 xong mới dựng? dựng map trước
2. Chủ tiệm: viết hành vi riêng nhỏ, hay tái dùng `GuardBrain` với tắt bắt giữ + route cố định? sử dụng một hành vi riêng nhỏ là báo động
3. Sprite người dân/chủ tiệm (G2): sinh bằng AI theo `art-style.md`, hay tạm dùng guard đổi màu cho bước 1?sinh bằng AI
4. Cửa tiệm (C5, C8): để lối mở như hiện tại, hay cần prop cửa City (chưa có — phải sinh mới)? tạm thời để mở
5. Cảnh sát ở R7 đứng gác cố định có quá khó khi người chơi bắt buộc phải đi qua? Có cần vùng tối hoặc `dumpster` cạnh nắp cống?có

## Note

- trong trường hợp muốn tạo theo sprite/tile mới thì phải ưu tiên phân tích theo style của project hiện tại + phân tích ý tưởng trước khi tiến hành vẽ
- và sau khi vẽ map và set up đồ vật và cảnh sát trong thì tạo một overview về map toàn thể hiện tại để duyệt trước