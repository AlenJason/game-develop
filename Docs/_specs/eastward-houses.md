# Spec: 10 mẫu nhà tham khảo phong cách Eastward (Quake City)

> Trạng thái: **Draft – chờ review**. Chỉ để **tham khảo**: chưa đăng ký vào `props.json`, chưa đặt vào scene.
> Nguồn: bài preview Quake City trên Rock Paper Shotgun (không tải được bằng công cụ, cần người dùng đối chiếu lại),
> [`Phân tích art style dựng city – Eastward.md`](../Phân%20tích%20art%20style%20dựng%20city%20–%20Eastward.md),
> [`Nguyên tắc sắp xếp nhà phố – phong cách Eastward.md`](../Nguyên%20tắc%20sắp%20xếp%20nhà%20phố%20–%20phong%20cách%20Eastward.md),
> [`art-style.md`](art-style.md).

## Objective

Có một bộ 10 mẫu nhà phố **mang tinh thần** Quake City (khu phố cũ kiểu Nhật thời Showa pha Mỹ 70–80, đông đúc,
lived-in) nhưng là **thiết kế riêng**, không chép công trình cụ thể nào trong game gốc. Bộ mẫu dùng để chọn hướng
trước khi làm nhà thật cho Map 3 (Màn 9 chợ đêm, Màn 10 bến cảng).

## Phân tích: điều gì làm nên một căn nhà Quake City

| Đặc điểm | Biểu hiện | Áp dụng vào mẫu |
| --- | --- | --- |
| Góc 3/4 top-down | Thấy mặt tiền thẳng + ~30–40% là mái | Mái chiếm 30–46 px trên khung, mọi đường dọc thẳng đứng |
| Tỉ lệ chibi | Nhà 3–6 ô cao, cửa/cửa sổ/biển to so với người | Rook (~1.6 ô) đứng cạnh để so; cửa cao ≥ 1.2 ô |
| Pha trộn văn hoá | Nhà gỗ mái ngói Nhật cạnh khối gạch, rạp phim kiểu Mỹ | Mỗi mẫu một nguồn: machiya, nhà ống bê tông, rạp phim, nhà tắm... |
| Skyline gồ ghề | Bể nước, ăng-ten, ống khói, biển nhô khỏi mái | Mỗi mẫu có ≥ 1 vật nhô khỏi đường mái |
| Lived-in | Cục nóng, ống nước, poster, chậu cây, phơi đồ, rêu, ố | Mỗi mẫu ≥ 3 dấu vết sinh hoạt + rêu/ố chân tường |
| Biển hiệu dày | Biển dọc, mái hiên sọc, đèn lồng, neon | Biển là cụm khối giả chữ, **không có chữ đọc được** |
| Ánh sáng | Trên-trái, AO dưới mái/chân tường, cửa sổ sáng ấm là điểm sáng nhất | Dùng `wall_light`, `form_light`, `glow` có sẵn |
| Màu | Desaturated, hue shift (bóng ngả tím-xanh, sáng ngả vàng) | Hàm `lit()` có sẵn; khoá ~40 màu/căn |

## Nhịp điệu (để 10 mẫu ghép thành phố được)

Hai mẫu đứng kề nhau trong preview khác nhau ≥ 2/4 yếu tố: **chiều cao, độ rộng, màu chủ đạo, vật liệu/mái**.
Có đúng **1 landmark** (rạp phim), còn lại là nhà phụ / nhà nền.

## 10 mẫu

| # | ID | Kiểu | Khung (px) | Vật liệu / mái | Điểm nhận diện |
| --- | --- | --- | --- | --- | --- |
| 1 | `ew_ramen_machiya` | Quán mì nhà gỗ 2 tầng | 192×208 | Ván gỗ, mái ngói đỏ | Rèm cửa vải, lồng đèn đỏ, quầy sáng đèn |
| 2 | `ew_narrow_tenement` | Nhà trọ ống 3 tầng hẹp | 128×256 | Bê tông ố, mái bằng | Lan can phơi đồ, bể nước, cục nóng |
| 3 | `ew_corner_grocery` | Tạp hoá góc phố | 192×176 | Vữa kem, mái tôn | Mái hiên sọc, biển dọc, máy bán nước |
| 4 | `ew_cinema` | Rạp phim nhỏ (**landmark**) | 256×240 | Gạch đỏ, mái bằng | Biển marquee sáng, poster, cửa kính đôi |
| 5 | `ew_garage` | Xưởng sửa xe | 208×160 | Tôn xanh, mái tôn | Cửa cuốn hé sáng, chồng lốp, ống dầu |
| 6 | `ew_bathhouse` | Nhà tắm công cộng | 224×240 | Vữa trắng, mái ngói xanh | Ống khói gạch cao, rèm xanh, xô gỗ |
| 7 | `ew_family_house` | Nhà dân 2 tầng | 176×208 | Vữa xanh rêu, mái ngói | Cửa chớp, bồn hoa, ăng-ten TV |
| 8 | `ew_izakaya_bar` | Quán nhậu neon | 160×192 | Gạch tối, mái tôn | Biển neon, đèn lồng, thùng bia |
| 9 | `ew_stacked_patchwork` | Nhà chồng tầng chắp vá | 176×240 | Gạch dưới + tôn trên, mái tôn | Tầng trên đua ra, thang, bể nước |
| 10 | `ew_clock_shop` | Tiệm đồng hồ hẹp gác mái | 144×208 | Ván sơn, mái chữ A | Tủ kính, đồng hồ treo, chảo ăng-ten |

## Kỹ thuật

- Script `Tools/draw_eastward_houses.py`, **import lại** helper của `Tools/draw_slum_houses.py`
  (`House`, `floors_up`, `roof_*`, `window`, `awning`, `sign_board`, `lantern`, `ac_unit`, ...), không chép code.
- Chuẩn giữ nguyên `art-style.md`: PPU 32, pivot đáy-giữa cách đáy 4 px, viền 2 lớp, khoá ~40 màu, sáng trên-trái.
- Xuất từng PNG vào `Art/Environment/City/Props` + `props.json` (từ `level09-houses.md`) và một ảnh preview
  `Docs/_specs/art-style/eastward_houses_preview.png` phóng 3× trên nền `dirt_alley`, có Rook để so tỉ lệ.

## Đợt 2 (đã huỷ)

Thử renderer riêng màu tươi, mảng phẳng, bóng cứng. Người dùng chọn **quay lại style đợt 1** (texture tile AI, tông
đêm, khớp asset Map 3 hiện có).

## Đợt 3: giữ style đợt 1, tăng mật độ chi tiết

Theo `Nguyên tắc sắp xếp nhà phố` §4–5: chi tiết gom thành **cụm dày** (chân nhà, quanh cửa, trên mái), vẫn chừa mảng
tường trống để mắt nghỉ; landmark (rạp phim) dày nhất.

| Nhóm | Chi tiết thêm |
| --- | --- |
| Tường | dây điện/cáp chạy dọc tường có kẹp, hộp đồng hồ điện, hộp thư, giấy dán chồng lớp, poster thêm |
| Cửa sổ | chậu cây bậu cửa, rèm, song sắt, cục nóng treo dưới cửa |
| Chân nhà | xe đạp, cờ đứng (nobori) có ký tự giả, ghế gỗ, bình gas, thùng phuy, thùng gỗ, túi rác, mèo |
| Mái | dây điện võng nối qua mái, ống thông gió, thùng/xô, ăng-ten, chảo, bể nước |
| Treo | dây phơi, đèn lồng, biển dọc phụ |

Mỗi mẫu: ≥ 8 chi tiết mới, mỗi nhóm trên ≥ 1.

## Đợt 4: nhà bị dẹp, chưa ra khối; bóng và viền chưa rõ

### Đo đợt 3 (độ sáng trung bình, `ew_family_house`)

| Mặt | Đợt 3 | Vấn đề |
| --- | --- | --- |
| Mái (mặt trên) | 79 | **Không sáng hơn tường**: mặt trên và mặt trước cùng value nên không đọc ra khối |
| Tường tầng trên / dưới | 86 / 77 | Texture AI tương phản cao, nuốt mất chênh lệch giữa các mặt |
| Dải dưới mái | 39 | Đạt |
| Mép trái (phía đón sáng) | 55 | Tối hơn tường, ngược hướng sáng (do lớp viền trong 2 lớp) |
| Mép phải | 58 | Chỉ tối hơn tường ~30%, chưa thành một mặt bóng |
| Đồ nhô ra (cục nóng, biển, đèn, ban công) | không có bóng đổ | Trông như dán phẳng lên tường |
| Cửa sổ, cửa | không có độ lõm | Mặt kính nằm cùng mặt phẳng với tường |
| Viền chi tiết | trộn 40% về màu đen | Mờ, các khối dính vào nhau |

### Quy tắc sửa (mục tiêu đo được)

1. **Ba mặt, ba value**: mặt trên (mái, đỉnh gờ, bậu) ≥ 1.3× tường; tường = 1×; mặt dưới và bóng đổ ≤ 0.6×.
2. **Khối nhà**: mép trái sáng 3 px (≥ 1.1×), mép phải tối dần trên 8 px (xuống ~0.6×), AO chân tường 4 px.
3. **Gờ sàn có mặt trên**: hàng đỉnh sáng, mặt trước tối, bóng cứng 5 px đổ xuống tầng dưới.
4. **Bóng đổ của đồ nhô ra**: mọi vật nhô khỏi tường (cục nóng, biển, đèn lồng, hộp điện, ban công, máy bán
   nước, xe đạp, bể nước…) đổ bóng lệch (2, 2) px sang phải-dưới (sáng trên-trái).
5. **Độ lõm**: cửa sổ và cửa có bóng 3 px ở mép trên + 2 px ở mép trái bên trong khung.
6. **Ban công là một khối**: tấm sàn đua ra có mặt trên sáng, mặt dưới tối, đổ bóng xuống tường.
7. **Viền rõ**: viền chi tiết trộn 75% về màu đen thay vì 40%; texture tường giảm tương phản (0.8 → 0.5) để mảng
   value lớn nổi lên.
8. Preview có **bóng đổ của nhà** xuống nền (lệch phải).

Chạy: `python3 Tools/draw_eastward_houses.py`

## Acceptance criteria

- [x] Đủ 10 PNG, đúng ID và khung ở bảng trên
- [x] Preview hiển thị cả 10 mẫu + Rook
- [x] Mỗi mẫu có ≥ 1 vật nhô khỏi mái và ≥ 3 dấu vết sinh hoạt
- [x] Hai mẫu kề nhau khác ≥ 2/4 yếu tố nhịp điệu
- [x] Không có chữ đọc được, không chép công trình/nhân vật của Eastward
- [x] Không sửa `props.json` hay asset game hiện có
- [x] Đợt 3: style và màu như đợt 1
- [x] Đợt 3: mỗi mẫu ≥ 8 chi tiết mới, đủ 5 nhóm (tường, cửa sổ, chân nhà, mái, treo)
- [x] Đợt 4: mái ≥ 1.3× tường, bóng dưới mái ≤ 0.6× tường (đo lại)
- [x] Đợt 4: đồ nhô ra có bóng đổ, cửa có độ lõm, ban công có khối

## Ngoài phạm vi

Đăng ký prop, collider, đặt nhà vào Level09/10, biến thể ngày/đêm — làm sau khi chọn mẫu.
