# Spec: Màn 9 – thay tường bằng dãy nhà Eastward, làm lại nền

> Trạng thái: **Draft – chờ review**. Dựa trên `level09-night-market.md`, `eastward-houses.md`,
> `Nguyên tắc tạo map.md` (§3 nhà làm tường, §5 đặt nhà), `Nguyên tắc sắp xếp nhà phố – phong cách Eastward.md`,
> `level07-ground-blend.md` và cách Màn 7 dựng nhà (`Level07SceneBuilder.PlaceSlumHouses`, `PaintGround`).

## Objective

Màn 9 hiện là 9 hộp tường gạch nối bằng ống (ảnh `Logs/level09_overview.png`), đọc như phòng trong nhà chứ
không như khu chợ đêm. Thay ranh giới ngoài trời bằng **dãy nhà Eastward** quay mặt ra đường, rồi làm lại **nền**
theo chức năng với chỗ chuyển nền mềm như Màn 7. Gameplay giữ nguyên: đồ thị room, objective, vị trí đồ quan trọng.

Thứ tự theo yêu cầu: **ghép nhà trước, ghép nền sau**.

Người dùng spec: người dựng scene (`Level09SceneBuilder`) và người duyệt art.

## Chỉnh bố cục (mức "nhẹ")

Khe giữa các dải room hiện chỉ 5–6 ô, mà nhà Eastward cao 3.7–6.9 ô, nên gần như không đặt được nhà. Sửa bằng cách
**giữ nguyên dải giữa** (R1, R2, R5, R6: đám đông, đồn, checkpoint `after-pass`, cầu dao camera), thu thấp dải dưới và
đẩy dải trên lên:

| Thay đổi | Cũ | Mới |
| --- | --- | --- |
| R0 lối lên | (2,2)–(9,8) | (2,2)–(9,7) |
| R3 hẻm điện | (16,2)–(27,8) | (16,2)–(27,6) |
| R4 sân sau | (33,2)–(42,9) | (33,2)–(42,7) |
| R7 cổng cảng, R8 bãi xe | y 31–37 | y 33–39 |
| C1 / C4 / C7 | y 9–14 / 9–13 / 10–15 | y 8–14 / 7–13 / 8–15 |
| C9 / C10 | y 26–30 | y 26–32 |
| C11 | y 33–34 | y 35–36 |
| Bounds | (0,0)–(55,39) | (0,0)–(55,41) |

Mọi khe giữa hai dải thành **7–8 ô**. Hành lang dài nhất 8 ô (giới hạn §4), giờ là hẻm có nhà hai bên.
Đồ, lính, camera, điểm route ở dải dưới dời theo (y ≤ 9) và ở dải trên +2 (y ≥ 29). Đồ thị room/hành lang không đổi.

## Nhà làm tường

### Nguyên tắc (lấy từ Màn 7)

- Nhà xếp thành **dãy** trên một đường chân chung, vai kề vai. Hành lang cắt qua dãy thì chừa khe.
- **Dãy mặt tiền** đứng ở mép bắc một room, quay mặt vào room (chân nhà = mép room).
- **Dãy lưng** ở mép nam một room: mép mái nằm trên mép room, room thấy mái và lưng nhà.
- **Dãy hông** ở mép đông/tây: nhà nóc bắc–nam, đầu hồi quay về camera, mái hiên chỉ hướng mặt nhà.
- Mái **không bao giờ** che ô đi được (kiểm tra khi build). Mỗi nhà phải chạm đường đi (kiểm tra khi build).
- Ô tường dưới nhà thành tường **vô hình** (vẫn chặn). Ô tường ngoài trời không có nhà: giữ tường thấp làm hàng rào.
- Lô đất bê tông nằm dưới và quanh nhà, không để khoảng đen dưới mái.
- Hai nhà kề nhau khác ≥ 2/4 yếu tố (cao, rộng, màu, vật liệu). Một mẫu tối đa 2 lần liền. Mỗi khung hình 1 điểm nhấn.

### Bộ nhà

- **Mặt tiền**: 10 mẫu `ew_*` (spec `eastward-houses.md`, đợt 4), đưa vào `Art/Environment/City/Props` +
  `props.json`.
- **Vẽ thêm cùng style** (texture tile AI, ba value cho ba mặt, bóng đổ, viền rõ):
  - 3 mẫu lưng `ew_back_tile`, `ew_back_flat`, `ew_back_tin`: mái dốc ra xa, tường hậu trơn, cục nóng, ống nước.
  - 4 mẫu hông `ew_side_plaster_l/_r`, `ew_side_wood_l/_r`: hai mái dốc trái sáng / phải tối, đầu hồi phía nam,
    mái hiên + đèn lồng ở phía mặt nhà. Vẽ riêng trái/phải, không lật (giữ hướng sáng trên-trái).
  - Mỗi mẫu rộng ≤ 3 ô (hông) hoặc ≤ 6 ô (lưng), cao ≤ 6.5 ô.

### Bố trí theo room

| Room / mép | Loại dãy | Ghi chú |
| --- | --- | --- |
| Mép nam map (dưới R0, R3, R4) | lưng | mái lấn 1 ô vào room; dưới C2, C5 một nhà lưng riêng, mái chạm mép hành lang |
| R0, R3, R4 bắc; C2, C5 bắc | mặt tiền | mái chạm mép nam R1/R2: room phía trên thấy mái |
| R1, R2 bắc; sau đồn và phòng hồ sơ | mặt tiền | **điểm nhấn: rạp phim** góc trái quảng trường; mái chạm mép nam R7/R8 |
| C3, C6 (khe 14–18, 34–37) | hông | nhà hông quay về R1/R2, trên hoặc dưới hành lang tuỳ chỗ trống |
| R0, R1 tây; R8 tây; R4, R7 đông | hông | lấn ra ngoài map một nửa |
| C11 | mặt tiền bắc + một nhà lưng nam | |
| R7, R8 bắc | mặt tiền | mép bắc map; chừa khe cho đường ra cổng cảng |
| R5, R6 | **giữ tường** | đồn cảnh sát là nhà thật có tường (`Nguyên tắc tạo map` §3) |

Camera giới hạn trong (0,0)–(56,46) để thấy trọn dãy nhà mép bắc.

## Nền (làm sau khi xong nhà)

Đợt duyệt nhà: **bỏ 6 gian hàng** ở R1 và R2; thay bằng đường đi, quảng trường, lề đi bộ. Nền chuyển mềm bằng
dual-grid như Màn 7 (`level07-ground-blend.md`), dùng bộ tile blend có sẵn:

| Nền | Ô |
| --- | --- |
| Lề đi bộ (bê tông) | 1 ô sát mép mọi room ngoài trời (ô có cạnh giáp nhà / hàng rào); đứt ở miệng hẻm cho đường chảy vào |
| Lòng đường (nhựa) | phần còn lại của R0, R1, R3, R4, R7, R8 và mọi hành lang ngoài trời |
| Quảng trường (đá lát) | phần trong lề của R2; giữ cột đèn, cột chắn, đám đông đi vòng |
| Giữ sàn vuông | R5 bê tông đồn, R6 + C8 sàn gỗ (trong nhà) |

Ưu tiên blend: đá lát > nhựa > bê tông (nền cao tràn lên nền thấp). Vạch kẻ ở vị trí mới: vạch giữa đường R7
(y 36), ô đỗ xe R8 (y 36–38), dải cảnh báo trước cổng, vạch qua đường ở các miệng hẻm của quảng trường.
`PaintGround` của Màn 7 tách thành hàm dùng chung nhận ô + nền của từng ô; Màn 7 build lại không đổi.

## Đồn cảnh sát thành nhà, vào bằng cửa E (góp ý duyệt)

Làm như tiệm cầm đồ Màn 7: ngoài phố đồn là **một ngôi nhà** `ew_police_station` (9 ô ngang, cửa kính đôi đúng pivot),
nội thất nằm ngoài map và chỉ vào được bằng cửa (E, `DoorPortal`).

| Thay đổi | Chi tiết |
|---|---|
| Nội thất | R5 (68..76, 16..25), C8 (77, 20..21, cửa xuyên tường dày 1 ô), R6 (78..82, 17..24) = vị trí cũ dời đông 30 ô (R6 sát vào 1 ô), vòng tường riêng `InteriorBounds` (67..83, 15..28), camera có vùng nhìn riêng |
| Sân trước đồn | Room mới **R9 "TRƯỚC ĐỒN"** (38..48, 16..20), nền quảng trường đá lát + lề; C6 (quảng trường) và C7 (sân sau) cùng đổ vào R9 |
| Nhà đồn | Chân nhà y 21, x 38.4..47; cửa ở ô (42, 21) ↔ trong đồn ở tường tây (67, 19) (đúng chỗ cửa trước cũ, nên lính, camera, route trong đồn giữ nguyên) |
| C9 | Dời sang phía đông nhà đồn: (47..48, 21..32), nối R9 ↔ R7 |
| Nhà quanh | Bỏ tạp hoá + ramen sau đồn cũ; thêm 2 nhà hông phía đông R9/C9 |
| Tường trong đồn | Tường bắc mọi phòng trong đồn là mặt gạch cao 2 ô + gờ; các phía khác là gờ nhìn từ trên, tự nối góc (tile `face_brick_*` / `walltop_brick_*` của Màn 8); `InteriorBounds` lên y 28 |

Hai đường vào đồn vẫn là hai lối tới sân trước (đông người qua quảng trường / vắng nhưng có chó qua sân sau), chung một cửa.

## Tiệm thịt (góp ý duyệt)

Miếng thịt (dụ chó) không nằm giữa Hẻm điện nữa: nhà phía tây dãy bắc R3 là **tiệm thịt** `ew_butcher_shop` (mái hiên
sọc đỏ-kem, thịt treo dưới hiên, tủ kính lạnh bày thịt), trước cửa là **quầy trưng** `meat_display` (bàn gỗ, khay đá,
tảng thịt, cờ giá) ở hàng ô trên cùng của R3; miếng thịt nhặt được nằm trên mặt quầy.

**Người bán thịt** (dân thường `Butcher`) đứng trước cửa tiệm cạnh quầy. Miếng thịt là **đồ ăn trộm**: chỉ lấy được
khi đang **đi nhẹ**; bấm E khi đi thường thì không lấy được và hiện "Người bán đang để ý — bấm Ctrl đi nhẹ rồi mới lén
lấy." (người bán phát hiện / hô hoán: làm sau). **Ctrl giờ là công tắc**: bấm một lần bật đi nhẹ, bấm lại đi thường
(áp dụng cho mọi màn; HUD vẫn hiện "ĐI NHẸ"). Đang đi nhẹ mà **bấm Shift thì tắt đi nhẹ và chạy**; nhả Shift là đi bộ
thường (muốn đi nhẹ lại thì bấm Ctrl).

## Trạm điện (góp ý duyệt)

Cầu dao camera không đứng giữa Hẻm điện nữa. Nhà phía đông C4 ở dãy bắc R3 là **trạm điện** `ew_power_plant`
(bê tông xanh xám, cửa thép đôi, biển điện cao thế, máy biến áp + sứ cách điện trên mái). Cửa (26, 7) bấm E sang
phòng **R11 "TRẠM ĐIỆN"** (90..96, 3..8) ngoài map (cửa trong ở tường nam (93, 2)); tường bắc cao 2 hàng gạch như đồn,
**cầu dao gắn trên tường** đó (chân ở hàng trên cùng của R11). Trong phòng: thùng phuy, thùng gỗ, đèn trần.
Tường trong là **tấm bê tông đúc** cùng màu tường ngoài (ron dọc, bu lông, dải sơn vàng-đen ở chân, gờ xám lạnh),
`Tools/draw_power_walls.py`; cầu dao `plant_breaker_on/off` là **tủ thép vẽ mới cùng sắc xanh xám với tường** (cạnh nhô 3 px, ron cửa, nhãn sọc
cảnh báo, cần đỏ lên + đèn xanh khi bật, xuống + đèn tắt khi ngắt), hai **ống luồn dây** chạy lên gờ tường.
Tiệm đồng hồ ở chỗ đó bỏ; nhà ống C5 lùi sang x 28.5; thùng rác hẻm dời về (20.6, 3.4).

## Nội thất đồn (góp ý duyệt)

Đồ vẽ theo `Docs/Phân tích art style dựng city – Eastward.md` (`Tools/kitbash_station_interior.py`, preview
`Docs/_specs/art-style/station_interior_preview.png`): khối có mặt trên sáng, mặt trước tối dần, hông phải khuất sáng,
bo góc + móp 1 px, ô lõm/tay nắm có bóng, bóng mềm dưới chân.

| Thay đổi | Chi tiết |
|---|---|
| Cửa | Trong đồn ở giữa tường nam R5: ô (72, 16) ↔ tường (72, 15), thẳng cửa mặt tiền |
| Sàn / tường | R5 lát gạch `station_floor(_worn)`; tường bắc sơn kem trên, chân tường xanh rêu, nẹp gỗ (`face_paint_*`); C8 là khung cửa: cột tường trên ô cửa là gờ, không mặt tường |
| R5 | Quầy tiếp dân ngay trước cửa (đi vòng hai bên); ghế chờ + chậu cây bên trái cửa, cây nước góc phải; tường bắc: tủ đồ, bàn máy tính (lính trực đứng trước), tủ hồ sơ, buồng tạm giam góc đông bắc (song sắt + giường); bảng tin + đồng hồ trên tường |
| R6 | Hai kệ hồ sơ sát tường bắc, lồng tang vật sát tường nam; bàn hồ sơ + thẻ cảng giữ chỗ |
| Lính | Lính trực đứng trước bàn máy tính; lính tuần đi dọc phía tây đồn (không cắt ngang cửa) |
| Camera | Không còn camera trong đồn. Hai camera trên mặt tiền nhà đồn hai bên cửa (x 40.4 / 44.6), quét hẹp 20° nên bậc cửa luôn bị thấy: chưa tắt cầu dao thì không vào được. Tổng 6 camera, cùng nối cầu dao trạm điện |
| Lính dự bị | Không ném pháo thì đồn đông: thêm 2 lính (đi lại sau quầy; tuần ngang phòng hồ sơ trước bàn để thẻ). Pháo nổ bất kỳ đâu ngoài đồn → hai lính rời đồn (tắt), lưu theo checkpoint |

## Ngoài phạm vi

Đổi đồ thị room, thêm/bớt lính hay camera, vẽ thêm mẫu mặt tiền hay prop trang trí (bồn hoa…), đổi ánh sáng ngày/đêm.

## Acceptance criteria

- [x] 17 sprite nhà (`ew_*` 10 mặt tiền + 3 lưng + 4 hông) trong `props.json`, preview đã duyệt
- [x] Layout mới: 10 room / 11 hành lang (R9 sân trước đồn), không chồng lấn, chỉ vùng nối mới kề nhau, đi được hết từ R0
- [x] Không còn tường gạch quây room ngoài trời; ô tường dưới nhà là tường vô hình
- [x] Build kiểm tra: không mái nào che ô đi được, mọi nhà chạm đường đi
- [x] Không còn gian hàng; lòng đường + lề đi bộ + quảng trường đá lát, chỗ đổi nền mềm, không khoảng đen dưới mái
- [x] EditMode + PlayMode Màn 9 pass (`Level09LayoutTests`, `Level09CrowdTests`, `Ghost_Level09`, `Stealth_Level09`,
      `Level09_AfterPassCheckpoint`, `Level08To09`); Màn 7 build lại không đổi
- [ ] Đồn là ngôi nhà ngoài phố; bấm E ở cửa mới vào được, nội thất ngoài map; route stealth đi qua cửa pass
- [ ] Ảnh overview Màn 9 đã duyệt
