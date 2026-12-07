# Spec: Art style của Breakout Isle

> Trạng thái: **Draft – chờ review**. Phân tích dựa trên asset ở commit `8a4c07b` (AlenJason/game-develop), đo trực tiếp từ file PNG, manifest và prompt trong `ArtSource/`.
> Ảnh minh hoạ: [`art-style/asset_overview.png`](art-style/asset_overview.png), [`art-style/character_zoom.png`](art-style/character_zoom.png), [`art-style/style_compare.png`](art-style/style_compare.png).

## Objective

Ghi lại **style art hiện có** thành một chuẩn đo được, để:

1. Asset mới (đặc biệt Map 3 – Thành phố cảng: tile chuyển tiếp, props, người dân) khớp với Map 1–2.
2. Người review có checklist cụ thể để chấp nhận / trả lại một asset.
3. Chỉ ra chỗ hiện tại **lệch chuẩn** để quyết định sửa hay chấp nhận.

Người dùng spec: thành viên nhóm làm art (sinh bằng AI hoặc vẽ tay/code) và người dựng scene trong Unity.

## Tóm tắt style

**Pixel art 16-bit, góc nhìn top-down ba phần tư (3/4 RPG), không phải isometric.** Bối cảnh đêm, lạnh, u ám: nền slate xanh-xám / teal tối chiếm ưu thế; điểm nhấn ấm (cam bộ đồ tù, đồng thau, vàng đèn) dùng tiết chế để dẫn mắt. Viền tối 1 px quanh nhân vật, đồ vật và icon. Nguồn sáng cố định **góc trên bên trái**. Bề mặt "low-noise": có texture nhưng không lấm tấm.

Từ khoá xuyên suốt các prompt gốc: *crisp pixel clusters, charcoal outlines, upper-left lighting, muted cool slate/teal palette, low-noise, top-down three-quarter, not isometric*.

## Thông số kỹ thuật (đã đo)

### Lưới và tỉ lệ

| Hạng mục | Giá trị | Ghi chú |
|---|---|---|
| Kích thước tile | **32×32 px** | Mọi tile Prison/Forest/City |
| Pixels Per Unit | **32** | 1 tile = 1 world unit = ~1 m |
| Filter / nén | **Point**, không mipmap, không nén | Giữ cạnh pixel sắc |
| Ô sprite nhân vật | **64×64 px**, 8 hướng | Hàng: S, SW, W, NW, N, NE, E, SE |
| Pivot nhân vật | **(0.5, 0.0625)** = chân cách đáy ô 4 px | Đã kiểm tra: mọi frame idle đúng 4 px |
| Chiều cao nhân vật | Rook ~49–52 px (≈1.6 tile), Guard ~51 px | Chó ~39 px cao, 43 px dài (thấp hơn người) |
| Props nhỏ | 64×64 canvas | tủ, hòm, xe đẩy, van, bụi cây |
| Props lớn | 96×96 (bàn, cây ≈2.5 tile cao), 96×128 (tháp canh ≈3.8 tile) | Gốc đặt ở đáy-giữa |
| Icon UI | 32×32 | 16 icon vật phẩm |
| UI skin | 64×64, 9-slice viền 8 px | panel, button, slot_selected, warning |
| FX | 32×32, 4 frame | pickup_glimmer, stone_impact |
| Menu background | 640×360 (16:9) | |

### Animation

| Nhân vật | Action (số frame @ FPS, L = loop) |
|---|---|
| Rook (đồ tù) | idle 4@8L · walk 6@10L · run 6@12L · sneak 6@10L · interact 4@10 · throw 6@10 · hide-enter/exit 4@10 · caught 6@10 · pry 6@10 · crawl 6@10L · climb 6@10L |
| Rook (đồ thường) | Như trên nhưng **thiếu pry, crawl, climb** |
| Guard | idle 4@8L · walk 6@10L · run 6@12L · search 4@10L · capture 6@10 |
| Chó cảnh sát | idle 4@8L · walk 6@10L · run 6@12L · sniff 4@8L · bark 4@8L · eat 6@10L |

Quy ước FPS: idle 8 · walk/sneak/action 10 · run 12. Đủ 8 hướng thật, **không lật gương** hướng này thay cho hướng kia.

### Bảng màu chủ đạo (median-cut 8 màu mỗi nhóm)

| Nhóm | Màu đại diện | Cảm giác |
|---|---|---|
| Prison tiles | `#1a2732` `#293a47` `#415564` `#536977` `#6b7d7f` | slate xanh lạnh |
| Forest tiles | `#234247` `#284d51` `#3d575a` `#486a6a` `#414247` | teal rêu tối |
| City tiles | `#162429` `#272f33` `#4c5458` `#676d70` `#0b333a` (nước) `#4c4648` (gạch) | slate + gạch đỏ xỉn |
| Rook đồ tù | `#c65a2d` `#b64f2b` (cam) `#d08a6e` (da) `#2f2025` | điểm nhấn ấm duy nhất |
| Guard | `#2e3652` `#191d2d` (navy) `#c58e67` (da) | navy hoà vào nền tối |
| Chó | `#e4aa74` `#bd855c` (vàng nâu) `#4f413b` | |
| UI skin | `#070d28` (navy rất tối) `#6b5f5b` | viền teal/đồng/đỏ gỉ |
| UI icon | `#447583` `#e5cc9c` `#a83e2c` `#1d3b54` | slate-teal-cam-be |
| Viền (outline) | `#17051c` `#201424` `#121c2e` `#0d1418` | gần đen, hơi tím/navy |

Quy tắc: **nền tối, độ bão hoà thấp; nhân vật và vật tương tác phải sáng/ấm hơn nền** để đọc được trong bóng tối.

### Ánh sáng, viền, góc nhìn

- Sáng từ **trên-trái**; mặt dưới-phải tối hơn 1–2 bậc.
- Viền 1 px màu gần đen (độ sáng trung vị ~20–40/255) ở nhân vật, props trong nhà, icon. Cây cối viền dịu hơn (~60/255) — chấp nhận được với đồ thiên nhiên.
- Tile nền **không có viền**, lặp liền không thấy đường nối (đã kiểm tra 3×3).
- Tường là "wall cap" nhìn từ trên, cao đúng 1 tile, mép trên có viền sáng. Không vẽ mặt tiền cao kiểu side-view. Vì vậy tường dựng dày 1 ô; xếp chồng nhiều hàng sẽ thành sọc.
- Props: góc 3/4 (thấy mặt trên + mặt trước), **không** nhìn thẳng ngang (side view), **không** isometric hình thoi.

### Quy trình sản xuất hiện tại

1. Sinh ảnh lớn bằng AI (`built-in image_gen`) trên nền **magenta `#FF00FF`**, theo lưới ô cố định. Prompt lưu tại `ArtSource/**/prompt-used.txt`, bản bị loại lưu `prompt-*-rejected.txt`.
2. Script trong `Tools/` (`process_character_assets.py`, `export_*_assets.py`, `extract_*_tiles.py`) tách nền, cắt ô, thu nhỏ về kích thước runtime, ghi `unity-import-settings.json` + `action.json`.
3. Một số props được **vẽ bằng code** (`Tools/draw_extra_props.py`, Pillow), gồm watchtower dùng ở đầm lầy, fence_cut, fence_tile, spotlight_pool, truck, skiff, dam_wall, tripwire, electric_fence, bridge_gate, dig spot, ranger_sign và spark.
4. Bộ props sân tù Level 03 dùng atlas AI có alpha thật. Ảnh nguồn và prompt ở `ArtSource/Environment/Yard/Level03/`. Bộ này gồm tháp canh, bàn mộc, thùng leo, máy phát và các chi tiết trang trí của sân.
5. **Map 2 (Level 04–06), vẽ lại theo style props AI cũ** ([plan](../_plans/map2-art-redraw.md), [spec](map2-art-redraw.md)):
   - 60 tile tán rừng: `Tools/draw_forest_canopy.py` (dual-grid, kết cấu chùm lá tuần hoàn 64 px). Kiểm nối bằng `Tools/check_canopy_seams.py`.
   - 25 props cơ chế/đồ nhỏ + `dam_wall`: vẽ bằng code qua `Tools/forest_props_kit.py` (ramp vật liệu đo từ props AI cũ, độ sáng liên tục, khối 3/4, viền charcoal xanh-tím, búi dương xỉ và rêu ở chân). Script: `Tools/redraw_map2_code_props.py`.
   - 22 cây, nhà, nội thất: AI (Figma `generate_image`), xuất bằng `Tools/export_map2_ai_props.py` (khớp chân và canvas cũ, tăng bão hoà ×1.4, thêm viền charcoal). Prompt và ảnh gốc: `ArtSource/Environment/Forest/Map2/`. Cặp trạng thái (tủ đóng/mở) sinh trong cùng một ảnh và xuất với `--same-scale`.
   - Cổng QC: `python3 Tools/audit_forest_style.py --group props|canopy|reference` (số màu, viền, độ sáng, bão hoà, hướng sáng, chân frame). So sánh: `art-style/map2_*_redraw.png`.

## Phát hiện lệch chuẩn

| # | Vấn đề | Bằng chứng | Mức độ |
|---|---|---|---|
| F1 | **Props vẽ bằng code lệch style** *(Map 2 đã xử lý: xem Quy trình mục 5)* so với props AI: phẳng, texture nhiễu lấm tấm, gần như không đổ bóng 3/4; `truck`, `skiff` vẽ **side view**, `watchtower` nhìn chính diện | `art-style/style_compare.png` hàng dưới vs hàng trên | Cao — dễ thấy trong màn 3–6 |
| F2 | Không dùng bảng màu giới hạn: tile 32×32 có **664–943 màu khác nhau** (gần 1 màu/pixel); nhân vật ~18–20k màu mỗi sheet | Đếm màu unique | Trung bình — hình vẫn đẹp ở tỉ lệ game, nhưng khó chỉnh màu đồng loạt / khó vẽ tay bổ sung cho khớp |
| F3 | **Mép mềm (alpha bán trong suốt)**: ~30–35% pixel nhìn thấy của nhân vật, ~40% của icon có alpha < 255. Phần lớn alpha ≥ 224 nhưng vẫn có dải 0–200 ở viền | Histogram alpha | Thấp–Trung bình — với filter Point có thể tạo viền nhoè/quầng khi đặt trên nền sáng |
| F4 | Vệt **ám tím ở viền** (dư magenta khi tách nền): 4.6–7.6% pixel nhân vật, 4.4% icon có R,B > G rõ rệt | Đo màu viền | Thấp — chủ yếu trộn với viền tối, khó thấy trên nền tối |
| F5 | Rook đồ thường thiếu `pry`, `crawl`, `climb` | Thư mục `Art/Characters/RookCivilian` | Chỉ ảnh hưởng nếu Map 3 có các hành động này |
| F6 | `Art/Environment/Prison/Dressing/` trống dù `docs/Progress.md` ghi đã có 8 dressing props | Thư mục rỗng | Thấp — không scene nào tham chiếu |

## Quy tắc cho asset mới

### Luôn làm (Always)

- Tile 32×32, PPU 32, Point, không nén; seamless 4 cạnh.
- Nhân vật: ô 64×64, 8 hướng thật theo thứ tự S…SE, pivot (0.5, 0.0625), chân đặt cùng một đường.
- Props: gốc ở đáy-giữa, canvas bội số 32 (64/96/128), góc 3/4 từ trên xuống.
- Viền 1 px gần đen (`#0d1418` – `#1a1424`), sáng từ trên-trái.
- Màu nền theo bảng của theme; vật tương tác dùng điểm nhấn ấm (cam/đồng/vàng) để nổi lên.
- Lưu prompt dùng thực tế vào `ArtSource/<nhóm>/<tên>/prompt-used.txt`; xuất qua script trong `Tools/` để sinh manifest.
- Chạy `python3 Tools/audit_sprite_bundles.py` (nếu áp dụng) trước khi commit sprite nhân vật.

### Hỏi trước (Ask first)

- Thêm theme/bảng màu mới hoặc đổi tông chủ đạo của một map.
- Vẽ props bằng code thay vì sinh/vẽ tay (vì F1).
- Đổi kích thước ô, PPU, pivot hoặc FPS chuẩn.
- Sửa lại hàng loạt asset cũ (F1–F4) — tốn công, cần thống nhất trước.

### Không làm (Never)

- Isometric hình thoi hoặc side view cho props/nhân vật trong màn chơi.
- Lật gương hướng thay cho hướng thật; dùng animation không liên quan để lấp chỗ trống.
- Blur, gradient mượt, bloom trong sprite; bóng đổ dính liền vào sprite tile.
- Chữ đọc được bên trong sprite (text phải là UI thật để hỗ trợ tiếng Việt).
- Để sót magenta `#FF00FF` trong ảnh xuất.

## Kiểm tra (QC) cho một asset

Có thể kiểm bằng script Python/Pillow như khi viết spec này:

1. Kích thước canvas, PPU, filter, pivot đúng bảng thông số.
2. Không còn pixel `#FF00FF`; tỉ lệ pixel ám tím ở viền < 2% *(mục tiêu cho asset mới)*.
3. Alpha nhị phân (0 hoặc 255) cho asset mới — hoặc ≥ 95% pixel nhìn thấy có alpha = 255.
4. Tile: ghép 3×3 không thấy đường nối.
5. Nhân vật: 8 hàng khác nhau, chân cách đáy đúng 4 px ở mọi frame, chiều cao nằm trong ±3 px so với Rook/Guard.
6. Đặt cạnh asset cùng theme trong `art-style/asset_overview.png` / scene thật: cùng độ tương phản, cùng hướng sáng, cùng độ dày viền.

## Success Criteria

- [ ] Nhóm thống nhất bảng thông số và bảng màu ở trên là chuẩn chính thức.
- [ ] Có quyết định cho F1 (vẽ lại bằng AI theo prompt chuẩn / chấp nhận / chỉnh tay) và F2–F4 (chấp nhận cho asset cũ, áp chuẩn chặt cho asset mới).
- [ ] Mọi asset Map 3 mới qua được 6 bước QC trước khi đưa vào scene.
- [ ] Đặt 1 tile/props Map 3 mới cạnh asset Map 1–2 trong cùng ảnh so sánh, reviewer không chỉ ra được "cái nào lạc tông".

## Open Questions

1. F1: vẽ lại 15 props code-drawn bằng AI cho đồng bộ, hay giữ vì đã chạy được trong màn 3–6? *Map 2 đã chọn: kết hợp AI (cây, nhà, nội thất) + code theo ramp đo từ bộ AI (cơ chế nhiều frame, đồ nhỏ, tile).*
2. Có muốn khoá **bảng màu giới hạn** (ví dụ 32–48 màu/theme) và lượng tử hoá asset mới về bảng đó không? Lợi: đồng bộ, dễ vẽ tay. Hại: tốn công, có thể làm xấu asset AI.
3. Map 3 có cần Rook đồ thường làm `crawl`/`pry`/`climb` không (F5)?
4. Người dân Map 3: dùng chung khung 64×64, pivot, FPS như Guard? Bao nhiêu kiểu ngoại hình (kế hoạch ghi ≥ 3)?
