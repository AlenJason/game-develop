# Spec: Vẽ lại 47 props rừng mới và 60 tile tán cây của Map 2

> Trạng thái: **Draft – chờ review**. Số đo lấy từ `main` tại `23bc22c`. Ảnh so sánh: [`art-style/map2_style_compare.png`](art-style/map2_style_compare.png).
> Chuẩn chung: [`art-style.md`](art-style.md).

## Objective

Trong lần làm Map 2 (level 4–6), Alen thêm 47 props mới (`Art/Environment/Forest/Props`) và 60 tile tán cây (`Art/Environment/Forest/Tiles/Canopy`). Các asset này **lệch style** so với bộ asset rừng cũ. Spec này làm 3 việc: ghi lại style của bộ cũ thành số đo cụ thể, chỉ ra bộ mới lệch ở đâu, và đặt tiêu chí cho bản vẽ lại để 107 sprite khớp với bộ cũ.

Phạm vi:

- **Có:** vẽ lại hình của 47 props và 60 tile canopy, giữ nguyên tên file, kích thước canvas, pivot và GUID (`.meta`), để mọi scene và script vẫn trỏ đúng mà không phải sửa gì.
- **Không:** 5 props cũ Alen đã vẽ lại (`dam_wall`, `electric_fence_*`, `truck`; thuộc lỗi F1 cũ), tile blend dual-grid, layout level, code gameplay.

## Bộ cũ được làm thế nào

- **Props "chuẩn"** (DuongDat, 04/11): sinh bằng AI trên nền magenta theo prompt trong `ArtSource/Environment/Forest/{Compact,Tree,Props/*}/prompt-used.txt`, rồi tách nền và thu nhỏ bằng `Tools/export_forest_assets.py`. Gồm 12 sprite: `broadleaf_tree`, `hiding_bush`, `fern`, `moss_rock`, `stump`, `fallen_branch`, `mushrooms`, `reeds`, `woodland_flowers`, `pebbles`, `tent`, `bear_trap_00–03`.
- **Bộ mới của Alen:** vẽ bằng code Pillow trong `Tools/draw_map2_props.py`, `draw_map2_buildings.py`, `draw_forest_canopy.py`. Đây đúng là lỗi F1 mà `art-style.md` đã cảnh báo.

## Phân tích style bộ cũ (chuẩn để bám theo)

Số đo là giá trị trung vị trên 12 sprite AI chuẩn, so với 47 props và 60 tile canopy mới.

| Chỉ số | Cũ (chuẩn) | 47 props mới | 60 canopy mới | Ý nghĩa |
|---|---|---|---|---|
| Số màu / sprite | **949** (399–3066) | 14 (5–30) | 10 | Cũ chuyển sắc nhiều bậc; mới là mảng màu phẳng |
| Độ sáng viền (outline) | **47** /255 | 18 (đen tuyền) | 37 | Cũ viền "charcoal" dịu, hơi xanh; mới viền đen cứng |
| Độ sáng trung bình | **82** | 67 | 52 | Mới tối hơn rõ, nhất là canopy |
| Độ bão hoà | **0.36** | 0.35 | **0.47** | Canopy mới xanh lá quá rực |
| Sáng trên-trái − dưới-phải | **+24** | +17 (−24…+107) | **+3.5** | Cũ luôn sáng từ trên-trái; mới không nhất quán, canopy gần như phẳng |
| Nhiễu giữa 2 pixel kề | 23.7 | 21.7 | 10.3 | Cũ có texture cụm pixel rõ; canopy mới trơn |
| Mép alpha mềm | 0.41 | 0.05 | 0.09 | Cũ có mép khử răng cưa; mới là cạnh cứng |
| Canvas | 64×64, 96×96 (vuông) | 16 kích thước, có loại không vuông | 32×32 | — |

Bảng màu (median-cut, xếp theo độ phủ):

- **Lá cây cũ:** `#587b6c` `#23373e` `#344b4f` `#49675f` `#385c5b` `#264348` `#1b2b34` `#789a80`. Teal-xám pha olive nhạt, highlight `#789a80` lạnh.
- **Đá/gỗ cũ:** `#4d6760` `#374f50` `#84937d` `#6a6f67` `#384143` `#737e6d`. Gỗ và đá đều ngả xám-xanh rêu, không nâu đỏ.
- **Vải lều cũ:** `#64673d` `#4d5030` `#afa769` `#908c53`. Olive xỉn, highlight be.
- **Kim loại cũ:** `#565353` `#747771` `#adb1a3`, viền tím-đen `#1f0f30`.
- **Canopy mới:** `#284e40` `#162c28` `#1e3c34` `#38624c` `#4e7a5a`, cộng nâu `#463428`. Xanh lá thuần, đậm và bão hoà hơn lá cũ.

Đặc điểm hình (nhìn từ ảnh so sánh):

1. **Khối lá:** nhiều lớp chùm lá nhỏ chồng nhau. Mỗi chùm có rìa răng cưa, mặt trên-trái sáng và mặt dưới-phải tối 2–3 bậc. Có lỗ hở tối giữa các chùm. Bóng hướng vào trong khối.
2. **Vật liệu:** gỗ có thớ và mép mòn; đá có rêu bám mặt trên; vải có nếp gấp và đường may; kim loại có gỉ và highlight điểm.
3. **Góc nhìn 3/4:** thấy mặt trên và mặt trước, mặt trước tối hơn mặt trên. Không vẽ chính diện phẳng.
4. **Viền:** 1 px charcoal xanh-xám (~47/255), không đen tuyền. Viền cây dịu hơn viền đồ vật.
5. **Mật độ chi tiết:** "low-noise". Có texture nhưng theo cụm 2–4 px, không lấm tấm từng pixel.

## Bộ mới lệch ở đâu

| # | Lệch | Ví dụ |
|---|---|---|
| D1 | Mảng màu phẳng, 1–2 bậc sáng, không đổ khối | `command_tent`, `supply_crates`, `big_generator`, `map_table` |
| D2 | Nhìn chính diện hoặc side view, không phải 3/4 | `ranger_office`, `woodcutter_cabin`, `fishing_hut`, `swamp_watchtower`, `weapon_rack` |
| D3 | Viền đen tuyền 1 px kiểu vector | Hầu hết 47 props |
| D4 | Texture nhiễu từng pixel (noise), không theo cụm | Mái nhà, `forest_chest_*`, thùng gỗ |
| D5 | Màu lệch theme: gỗ nâu đỏ, vàng chói, lá xanh bão hoà | `big_generator` (vàng), `log_pile`, canopy |
| D6 | Cây quá nhỏ và đơn giản so với `broadleaf_tree` | `pine_tree`, `swamp_tree`, `dead_tree` |
| D7 | Canopy: chùm lá tròn đều kiểu "bong bóng", tối và phẳng, không sáng trên-trái; mép biên là đường cong trơn | 60 tile `canopy_*` |

## Tiêu chí cho bản vẽ lại

### Bắt buộc (kiểm bằng script)

- Giữ **nguyên tên file, kích thước canvas, vị trí chân (pivot/anchor)** của từng sprite. Không đổi `.meta` (giữ GUID và import settings).
- Với nhóm nhiều frame (`*_00–03`): cùng khung, cùng điểm neo, chỉ đổi phần chuyển động.
- Canopy: 32×32, giữ ý nghĩa mã góc `canopy_ABCD_vv`. Ghép 2×2 và 3×3 với tile lân cận phải liền mạch, không lộ đường nối.
- Không còn magenta; alpha ngoài vật thể = 0.
- Số đo của bản mới phải nằm trong khoảng của bộ cũ:
  - số màu ≥ 150 (props) / ≥ 60 (canopy)
  - outline trung vị 30–60
  - độ sáng trung bình 70–95
  - độ bão hoà 0.28–0.42
  - light (trên-trái − dưới-phải) ≥ +12

### Đánh giá bằng mắt

- Đặt cạnh `broadleaf_tree`, `hiding_bush`, `tent`, `moss_rock` ở cùng tỉ lệ thì không nhận ra được bộ nào vẽ trước, bộ nào vẽ sau.
- Chụp overview Level04–06 trong Unity: vật tương tác (cổng, cầu dao, van, rương) vẫn sáng và ấm hơn nền; nhà, lều và cây không bị chìm.

## Cách sản xuất

**Đã chốt: C (kết hợp).** Chia việc như sau:

- **AI, 22 sprite:**
  - Nhà và công trình (7): `command_tent`, `ranger_office`, `woodcutter_cabin`, `fishing_hut`, `generator_shed`, `swamp_watchtower`, `big_generator`.
  - Cây và gỗ (5): `pine_tree`, `swamp_tree`, `dead_tree`, `log_pile`, `swamp_log`.
  - Nội thất (8): `camp_cot`, `map_table`, `ranger_desk`, `ranger_cabinet_closed`, `ranger_cabinet_open`, `supply_shelf`, `weapon_rack`, `wood_stove`.
  - Đồ chứa (2): `supply_crates`, `water_barrels`.
- **Code, 85 sprite:**
  - Tán cây (60): toàn bộ `canopy_*`.
  - Cơ chế 4 frame (20): `ranger_gate_00–03`, `rope_bridge_gate_00–03`, `fence_breaker_00–03`, `dam_valve_00–03`, `forest_chest_00–03`.
  - Đồ nhỏ (5): `lily_pads`, `flag_pole`, `lantern_post`, `wire_fence_tile`, `campfire`.

Các phương án đã cân nhắc:

| Cách | Ưu | Nhược |
|---|---|---|
| **A. Sinh AI** giống bộ cũ (Figma `generate_image`), xử lý bằng script mới trong `Tools/` (tách nền magenta, thu nhỏ, đặt vào đúng canvas/anchor) | Khớp nhất với bộ cũ vì cùng phương pháp | Tốn credit Figma AI (~30–40 lượt cho 107 sprite, sinh theo atlas); kết quả phải lọc tay; animation 4 frame khó giữ đồng nhất |
| **B. Vẽ bằng code**, nâng cấp kỹ thuật: dùng đúng palette đo ở trên, chùm lá nhiều lớp, ramp sáng trên-trái, viền charcoal, texture theo cụm | Không tốn credit; lặp lại được; frame animation ổn định | Khó đạt tới độ "painterly" của AI; `art-style.md` xếp vẽ code vào mục *Hỏi trước* |
| **C. Kết hợp:** AI cho cây, nhà, lều (khối lớn, nhiều chất liệu); code cho canopy, frame cơ chế và đồ nhỏ | Cân bằng chất lượng và chi phí | Hai quy trình phải cùng bám palette |

## Kiểm thử

- `Tools/` có script đo style (dựa trên phép đo trong spec này) chạy trên 107 sprite và báo sprite nào ngoài ngưỡng.
- Ảnh so sánh cũ/mới cho từng nhóm.
- Overview Level04–06 trong Unity batchmode.
- PlayMode/EditMode tests hiện có vẫn pass (sprite đổi hình không được làm đổi collider hay anchor).
