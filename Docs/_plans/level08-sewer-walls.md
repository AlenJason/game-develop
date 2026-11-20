# Plan: Tường cao, đường ống, van trên ống, ống xả – Màn 8

Spec: `Docs/_specs/level08-sewer-walls.md` · Branch: `feat/level08-map-create`

Mỗi checkbox: làm xong → tự chạy test Unity (EditMode, PlayMode lọc `Level08`) → tick → commit theo `hook-commit`,
push branch hiện tại. Sau mỗi lần build: hoàn tác churn `Guard.controller`, `PoliceDog.controller`,
`RookPrison.controller`, `RookPlayer.prefab`. Không stage `.vscode/settings.json`, `Breakout-Isle.slnx`.

- [x] Phase 0: Nền/tường liền mạch (đã làm, chưa commit)
  - [x] Task 0.1: `ground_sewer_floor`, tile tường cap/body, builder Màn 8 dùng tile Blend. Files: `Tools/generate_ground_blend_tiles.py`, `Tools/generate_wall_course_tiles.py`, `Editor/Level07SceneBuilder.cs`, `Editor/Level08SceneBuilder.cs`
- [x] Phase 1: Vẽ asset bằng code (`Tools/draw_sewer_walls.py`)
  - [x] Task 1.1: Mặt tường `face_upper/lower` (đá + gạch) và 16 gờ `walltop_*`; ảnh mock một phòng để duyệt
  - [x] Task 1.2: Ống (ngang, dọc, khuỷu, mặt bích) + `valve_pipe_00..03`
  - [x] Task 1.3: Ống xả `outfall_closed/open` 96×96 lồi khỏi tường
  - [x] Checkpoint 1: script kiểm 32 px lưới, alpha 0/255, mặt tường lặp ngang không lộ đường nối
- [x] Phase 2: Dựng vào Màn 8
  - [x] Task 2.1: Builder vẽ mặt tường bắc 2 ô + gờ autotile; `Bounds` lên y 37; test layout pass
  - [x] Task 2.2: Ống ngang theo tường bắc + ống bắc qua kênh
  - [x] Task 2.3: Van chuyển lên ống dọc ở tường bắc R1/R2/R4; cập nhật `QaRoutes`
  - [x] Task 2.4: Ống xả thay nắp cống R7 (đóng/mở, chuyển màn, chữ hiển thị, marker map); cập nhật `QaRoutes`
  - [x] Checkpoint 2: EditMode + PlayMode Màn 8 pass; ảnh overview mới ở `Docs/_specs/art-style/level08_overview.png`
- [x] Phase 3: Ống xả bán nguyệt to (góp ý 20/11)
  - [x] Task 3.1: Vẽ lại `outfall_closed/open` 160×128: miệng bán nguyệt sát sàn rộng 5 ô (~nửa tường R7), cửa song phủ cả lòng ống, rêu bám vỏ/vành + rêu rủ xuống miệng ống
  - [x] Task 3.2: Builder: khối chặn miệng ống theo bề rộng mới; test Màn 8 pass; chụp overview
- [x] Phase 4: Rêu rõ hơn, cửa sắt nhỏ, dòng nước chảy (góp ý 20/11)
  - [x] Task 4.1: Vẽ lại ống xả: rêu sáng/dày hơn, rêu bám song sắt; bỏ ổ khoá giữa song, thêm cửa sắt chữ nhật ở chân cửa song (khoá ở mép cửa; trạng thái mở = cửa nhỏ bật ra); 4 frame dòng nước `outfall_stream_00..03`
  - [x] Task 4.2: `LoopingSprite` (lặp frame) + builder: dòng nước chảy từ miệng ống xuống rãnh thoát trên sàn R7; test Màn 8 pass; chụp overview
- [x] Phase 5: Ống xả giữa tường, chuông trên tường, nước nhiều + ngẫu nhiên, rêu trên tường (góp ý 20/11)
  - [x] Task 5.1: Vẽ: dòng nước rộng hơn, lượn ngẫu nhiên, có tràn ở miệng ống và vũng ở rãnh, gợn sáng ngẫu nhiên (4 frame lặp khít); tile phủ rêu cho mặt tường (3 mức dày)
  - [x] Task 5.2: Builder: ống xả ra giữa tường R7, chuông báo động gắn lên tường, rêu dày dần về phía ống xả; test Màn 8 pass; chụp overview
- [ ] Phase 6: Rêu đúng art style, ống xuyên tường có nước bên trong, dòng suối (góp ý 20/11)
  - [x] Task 6.1: Rêu vẽ lại theo `path_moss_*` (teal tối, bão hoà thấp, chùm có khối, sáng trên-trái, không lấm tấm): trên ống, trên song sắt, tile phủ tường
  - [x] Task 6.2: Ống xả: thân ống dài ra xuyên qua tường, lòng ống là đường hầm sâu có nước chảy ra (4 frame cho mỗi trạng thái)
  - [x] Task 6.3: Dòng suối rộng ~2–3 ô chảy từ ống tới tường nam R7 (bỏ rãnh nhỏ), 4 frame
  - [ ] Task 6.4: Builder: frame lặp cho ống xả + suối, chuông gắn gọn trên mặt tường dưới đường ống; test Màn 8 pass; chụp overview
