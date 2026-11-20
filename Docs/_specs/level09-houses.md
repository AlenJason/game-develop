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
| R0 bắc (trừ C1) | mặt tiền | quay vào lối lên; lưng nhà là mép nam R1 |
| R1 bắc | mặt tiền | khu dân cư: nhà trọ, nhà dân, tiệm đồng hồ |
| R1 tây, R0 tây | hông | lấn ra ngoài map một nửa (camera cắt) |
| R1 đông / R2 tây (khe 14–18, trừ C3) | hông | một cột nhà hông |
| R2 bắc (trừ C10) | mặt tiền | **điểm nhấn: rạp phim** lệch 1/3 |
| R2 nam = R3 bắc (trừ C4) | mặt tiền của R3 | R2 thấy mái |
| R2 đông (khe 34–37, trừ C6) | hông | |
| R3 nam, R0 nam, R4 nam | lưng | mép đáy map |
| R3 đông / R4 tây (khe 28–32, trừ C5) | hông | |
| R4 bắc (trừ C7) | mặt tiền | xưởng sửa xe, quán nhậu |
| R8 bắc, R7 bắc (trừ cổng) | mặt tiền | lấn ra ngoài map phía trên |
| R7 nam, R8 nam | lưng | mép nam R7/R8 |
| R5, R6 | **giữ tường** | đồn cảnh sát là nhà thật có tường (`Nguyên tắc tạo map` §3) |

## Nền (làm sau khi xong nhà)

Theo chức năng, chuyển mềm bằng dual-grid như Màn 7 (`level07-ground-blend.md`), dùng bộ tile blend có sẵn
(`concrete`, `asphalt`, `cobble`, `dirt`):

| Nền | Room / hành lang |
| --- | --- |
| Đá cuội (chợ) | R1, R2, C3 |
| Nhựa đường (đường xe) | R0, R7, R8, C1, C9, C10, C11 |
| Đất (hẻm) | R3, C2, C4, C5 |
| Bê tông (sân, lô đất) | R4, C6, C7, lô đất quanh nhà |
| Giữ sàn vuông | R5 bê tông đồn, R6 + C8 sàn gỗ (trong nhà) |

`PaintGround` của Màn 7 tách thành hàm dùng chung (`walkable`, `groundAt`), Màn 7 build lại không đổi.
Vạch kẻ (vạch qua đường, ô đỗ xe, dải cảnh báo, vạch giữa đường) giữ ở vị trí mới.

## Ngoài phạm vi

Đổi đồ thị room, thêm/bớt lính hay camera, vẽ thêm mẫu mặt tiền, đổi ánh sáng ngày/đêm.

## Acceptance criteria

- [x] 17 sprite nhà (`ew_*` 10 mặt tiền + 3 lưng + 4 hông) trong `props.json`, preview đã duyệt
- [ ] Layout mới: 9 room / 11 hành lang, không chồng lấn, chỉ vùng nối mới kề nhau, đi được hết từ R0
- [ ] Không còn tường gạch quây room ngoài trời; ô tường dưới nhà là tường vô hình
- [ ] Build kiểm tra: không mái nào che ô đi được, mọi nhà chạm đường đi
- [ ] Nền theo chức năng, chỗ đổi nền mềm, không khoảng đen dưới mái
- [ ] EditMode + PlayMode Màn 9 pass (`Level09LayoutTests`, `Level09CrowdTests`, `Ghost_Level09`, `Stealth_Level09`,
      `Level09_AfterPassCheckpoint`, `Level08To09`); Màn 7 build lại không đổi
- [ ] Ảnh overview Màn 9 đã duyệt
