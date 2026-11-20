# Spec: Tường cao, đường ống, van trên ống và ống xả cho Màn 8 (cống ngầm)

Tham khảo bố cục (chỉ học cách dựng, **không lấy pixel**): [KR Sewer Central Tileset](https://kokororeflections.itch.io/kr-sewer-central-tileset-for-rpgs)
— tường bắc là mặt gạch cao 2 ô có gờ trên, cạnh/tường còn lại là gờ mỏng nhìn từ trên; ống kim loại chạy ngang theo
mặt tường, ống dọc có khuỷu ở đỉnh; ống xả tròn lớn có song sắt lồi ra khỏi tường.

## 1. Phân tích style trước khi vẽ

Chuẩn chung `Docs/_specs/art-style.md`: pixel 16-bit, 3/4 top-down, tile 32 px / PPU 32, Point filter, sáng trên-trái,
slate lạnh độ bão hoà thấp, vật tương tác sáng/ấm hơn nền, viền tối 1 px ở props, tile nền không viền, alpha nhị phân.

**Ngoại lệ có chủ ý (người dùng yêu cầu 20/11):** dòng 73 của art-style ("tường cao 1 tile, không vẽ mặt tường cao")
không áp dụng cho Màn 8. Tường phía bắc của mọi phòng/hành lang có **mặt tường cao 2 ô** + 1 ô gờ trên; các phía khác
giữ gờ nhìn từ trên.

Nguồn pixel (giữ bảng màu City): mặt tường đá cống lấy từ thân `wall_sewer_wall_body` (đã làm liền mạch), mặt tường
phòng kỹ thuật (R2, R5, R7) từ `wall_brick_wall_body`; gờ trên lấy từ pixel `concrete` làm tối; kim loại ống lấy từ
dải màu của `valve_00` (thân teal) và `concrete`; bánh xe van cắt từ chính `valve_00..03`.

## 2. Thiết kế

| # | Thành phần | Cách làm |
|---|---|---|
| W1 | **Mặt tường bắc** cao 2 ô | Ô `face_upper` (bóng đổ dưới gờ) + `face_lower` (ngấn nước, chân tường ẩm rêu). Lặp ngang liền mạch. Có collider + chặn tầm nhìn như tường cũ. |
| W2 | **Gờ tường** (mọi ô tường còn lại) | Tấm đá tối nhìn từ trên, viền sáng 2 px ở phía giáp sàn/mặt tường; 16 biến thể theo mặt nạ 4 hướng (tự nối góc). |
| P1 | **Ống ngang** chạy suốt mặt tường bắc ở ô `face_upper` | Ống tròn ~10 px, sáng trên, tối dưới, mối nối mặt bích mỗi 2 ô; khuỷu ở hai đầu cắm vào gờ. |
| P2 | **Ống bắc ngang kênh nước** | Đoạn ống ngang nằm trên mặt nước ở các kênh (R1, R3, R4), không chặn đường đi. |
| V1 | **Van trên ống dọc** | Ống dọc từ ống ngang xuống chân tường; van (bánh xe từ `valve_00..03`, 4 frame) gắn trên ống dọc ở ô `face_lower`. Người chơi đứng ở hàng sàn sát tường để gạt (bán kính 1.3). Dùng cho cả 3 van ● ▲ ■. |
| E1 | **Ống xả lối ra** (thay nắp cống R7) | Ống bê tông miệng bán nguyệt rộng 5 ô ở giữa tường bắc R7, thân ống kéo dài xuyên qua gờ tường; lòng ống là đường hầm sâu có nước chảy ra (4 frame). Song sắt phủ lòng ống, cửa sắt chữ nhật nhỏ ở chân song có khoá ở mép. Rêu theo `path_moss_*` (teal tối, chùm có khối). Từ miệng ống một dòng suối rộng ~2 ô chảy qua R7 rồi chui dưới tường nam. Đóng (cửa nhỏ khoá) / mở (cửa nhỏ bật ra). Gạt → `sewer_exit_opened` → chuyển màn. Chuông báo động gắn mặt tường dưới đường ống. |

Thay đổi layout: mặt tường chiếm 3 hàng ngay trên hàng sàn trên cùng (2 mặt + 1 gờ), nằm trong khoảng trống sẵn có
giữa các phòng; biên map tăng từ y 35 → 37 cho R6/R7. Ô đi được, kênh nước, hành lang **không đổi**.

## 3. File

- `Tools/draw_sewer_walls.py` → `Art/Environment/City/Tiles/Sewer/` (face, walltop_*), `Art/Environment/City/Props/`
  (`sewer_pipe_*`, `valve_pipe_00..03`, `outfall_closed`, `outfall_open`).
- `Editor/Level08SceneBuilder.cs`: `PaintTiles` (mặt tường + gờ), đường ống, `Valve`, lối ra.
- `Editor/Level08Layout.cs`: `Bounds`, vị trí van/lối ra.
- `Runtime/QA/QaRoutes.cs`: điểm đứng gạt van, lối ra.

## 4. Tiêu chí xong

- [x] Mọi phòng/hành lang có mặt tường bắc cao 2 ô liền mạch, không sọc lưới; gờ tường nối góc đúng.
- [x] Ống ngang chạy theo tường bắc và bắc qua các kênh nước; ống dọc mang van ở R1, R2, R4.
- [x] Gạt được cả 3 van từ hàng sàn sát tường; gạt sai vẫn reset và đổi sprite đúng.
- [x] Ống xả R7 lồi ra khỏi tường, đóng/mở đúng trạng thái, chuyển màn được.
- [x] Tile/props mới: 32 px lưới, alpha 0/255, kiểm bằng script; ảnh overview chụp lại.
- [x] EditMode + PlayMode của Màn 8 pass (Ghost/Stealth, checkpoint, campaign 7→8→9).
