# Spec: Nền đất liền mạch cho Level 07 (Map 3)

## 1. Phân tích art style (trước khi sửa)

Chuẩn chung (`Docs/_specs/art-style.md`): pixel art 16-bit, top-down 3/4, tile 32×32 PPU 32, filter Point,
nền slate lạnh độ bão hoà thấp, sáng trên-trái, **tile nền không viền, lặp liền không thấy đường nối**,
alpha nhị phân, không blur/gradient. Tile City được sinh bằng AI rồi `Tools/generate_city_extra_tiles.py`
ghép thêm biến thể **chỉ bằng pixel lấy lại từ chính tile gốc** (không vẽ texture mới).

Nền Level 07 hiện tại (overview 19/11) lệch chuẩn ở 3 điểm:

| # | Vấn đề | Nguyên nhân trong code |
|---|---|---|
| G1 | Ô "cắm" lạc chất liệu: ô đá cuội/đọng nước nằm lẻ giữa sân đất R1, ô cống nhựa đường giữa hẻm đất R2 | `Mix("dirt_alley", …, "cobblestone_puddle")`, `Mix(…, "asphalt_drain")` chọn biến thể theo từng ô |
| G2 | Mép đường đi là dải vuông theo từng ô, góc bậc thang | `PaintEdges` đặt `curb_*` / `alley_edge_*` / `concrete` cho từng ô sát tường |
| G3 | Hai nền gặp nhau cắt thẳng theo lưới (đất ↔ bê tông, nhựa đường ↔ đá cuội), nhìn như ghép từng ô | Mỗi ô một tile, không có tile chuyển tiếp |

## 2. Ý tưởng

**Dual-grid + thứ tự ưu tiên chất liệu.** Lưới hiển thị lệch nửa ô so với lưới logic: mỗi tile hiển thị có
4 góc là tâm của 4 ô logic, nên ranh giới hai nền rơi vào *giữa* tile và nối liền sang tile bên cạnh.

- Ưu tiên (thấp → cao): nền lô bê tông (không đi được) < bê tông < nhựa đường < đá cuội < đất.
  Nền cao hơn "lấn" lên nền thấp hơn — đúng ví dụ *xi măng bị đất đá lấp lên*. Sàn gỗ trong nhà (R4, C8) là
  sàn xây, giữ mép thẳng và nằm trên cùng.
- Mỗi chất liệu một lớp tilemap. Với lớp T, mỗi góc có 3 trạng thái: thấp hơn (0), chính T (1), cao hơn (2 —
  vẽ T bên dưới cho kín, lớp trên sẽ phủ). 3⁴ tổ hợp, bỏ tổ hợp không có góc 0 (dùng tile gốc + biến thể cùng
  chất liệu) và tổ hợp không có góc 1.
- Ranh giới: trường bilinear của 4 góc + nhiễu tuần hoàn chu kỳ 32 px (chung mọi chất liệu) → mép lượn, nối
  khít qua cạnh tile.
- **Khúc nối** (dải chuyển ~6 px phía nền thấp): mảnh vụn của chính chất liệu T (đất vón, sỏi, viên cuội vỡ,
  mảnh nhựa đường) sáng góc trên-trái, tối góc dưới-phải; mép T sờn (vài lỗ hổng lộ nền dưới) và tối nhẹ 1 bậc.
  Màu lấy từ pixel tile gốc → giữ bảng màu, không viền, alpha nhị phân.
- Biến thể trong lòng một nền chỉ dùng tile cùng chất liệu (nhựa đường nứt/đọng nước, cuội đọng nước, bê tông
  nứt/vết dầu) — hết G1.

Sinh tile: `python3 Tools/generate_ground_blend_tiles.py` → `Art/Environment/City/Tiles/Blend/`.
Dựng scene: `Level07SceneBuilder.PaintTiles` (bỏ `PaintEdges`).

## 3. Giới hạn đã biết

- Nhiễu chu kỳ 64 px (4 bản mỗi tổ hợp theo ô chẵn/lẻ → 656 tile): mép thẳng rất dài vẫn lặp dáng lượn mỗi 2 ô.
- Tile gốc của theme City không bị sửa; bản đã làm phẳng sáng tối là `Blend/ground_*.png`, hiện chỉ Level 07 dùng.
- Gỗ ↔ bê tông ở cửa C8/R5 vẫn mép thẳng (ngưỡng cửa, chủ ý).

## 4. Tiêu chí xong

- [x] Không còn ô lạc chất liệu trong một nền.
- [x] Mọi ranh giới giữa hai nền khác nhau có dải chuyển, không thấy cạnh lưới 32 px.
- [x] Tile Blend: 32×32, alpha 0/255, ghép cạnh khít (kiểm bằng script).
- [x] Overview `Docs/_specs/art-style/level07_overview.png` chụp lại sau khi dựng.
