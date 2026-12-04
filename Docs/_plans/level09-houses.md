# Plan: Màn 9 – thay tường bằng dãy nhà, làm lại nền

Spec: `Docs/_specs/level09-houses.md` · Branch: `plan/level09-houses`

## Quy trình mỗi checkbox

Như `level08-sewer.md`: tự chạy test Unity (đóng Unity Editor trước khi chạy batch), build bằng
`BatchCommands.BuildLevel09`, ảnh bằng `BatchCommands.CaptureLevel09`; hoàn tác churn `Guard.controller`,
`PoliceDog.controller`, `RookPrison.controller`, `RookPlayer.prefab`. Pass thì tick, commit một checkbox một commit.
Không stage `.vscode/settings.json`, `Breakout-Isle.slnx`, các file đang dở của việc khác (`GuardBrain.cs`,
`DirectPlayCarryover.cs`, `GuardSensesCheat.cs`, `Assets/_Recovery/`, `note.txt`).

## Quyết định kiến trúc

- Sprite nhà: `Tools/draw_eastward_houses.py` xuất thẳng vào `Art/Environment/City/Props` và đăng ký `props.json`
  bằng `draw_slum_houses.register`; preview vẫn ở `Docs/_specs/art-style/`.
- Đặt nhà: `Editor/HouseRows.cs` (dãy mặt tiền / lưng / hông, `HouseRects`, kiểm tra che ô đi được + chạm đường,
  biến ô tường dưới nhà thành vô hình, lô đất dưới nhà). Màn 7 giữ code cũ.
  `ponytail:` Màn 7 có bản riêng trong `Level07SceneBuilder.RowCore`; gộp về `HouseRows` khi sửa Màn 7 lần tới.
- Kích thước nhà (trái/phải pivot, cao) in ra từ script Python, chép vào bảng trong `HouseRows`, như Màn 7.
- Nền: tách `Level07SceneBuilder.PaintGround` thành `PaintBlendGround(kit, cells, groundAt)` dùng chung.

## Phase

- [x] Phase 1: Sprite nhà
  - [x] Task 1.1: Xuất 10 mẫu `ew_*` vào `City/Props` + `props.json`; in kích thước. Files: `Tools/draw_eastward_houses.py`, `Art/Environment/City/Props/ew_*.png`, `props.json`
  - [x] Task 1.2: Vẽ 3 mẫu lưng `ew_back_*`. Files: `Tools/draw_eastward_houses.py`
  - [x] Task 1.3: Vẽ 4 mẫu hông `ew_side_*_l/_r`. Files: `Tools/draw_eastward_houses.py`
  - [x] Checkpoint 1: preview 17 mẫu đã duyệt; Unity import đủ `.meta`, sprite đúng pivot.

- [ ] Phase 2: Bố cục và nhà
  - [x] Task 2.1: Layout mới (R0/R3/R4 thấp lại, R7/R8 +2, bounds 0–41); dời đồ/lính/camera/route theo; `Level09LayoutTests` pass. Files: `Editor/Level09Layout.cs`, `Editor/Level09SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`
  - [x] Task 2.2: `HouseRows` + dãy nhà quanh mọi room ngoài trời theo bảng spec; kiểm tra che ô/chạm đường khi build. Files: `Editor/HouseRows.cs`, `Editor/Level09SceneBuilder.cs`
  - [x] Task 2.3: Tường ngoài trời còn lại thành hàng rào thấp; lô đất dưới nhà; bỏ tường gạch quây room. Files: `Editor/Level09SceneBuilder.cs`
  - [ ] Checkpoint 2: EditMode pass; build sạch; ảnh overview có nhà đã duyệt.

- [ ] Phase 3: Nền
  - [x] Task 3.1: Tách `PaintBlendGround` dùng chung; Màn 7 build lại không đổi. Files: `Editor/Level07SceneBuilder.cs`
  - [x] Task 3.2: Bỏ 6 gian hàng ở R1/R2. Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 3.3: Nền Màn 9: lòng đường nhựa + lề bê tông 1 ô sát nhà, R2 quảng trường đá lát; vạch kẻ ở vị trí mới. Files: `Editor/Level09SceneBuilder.cs`
  - [ ] Checkpoint 3: EditMode + PlayMode Màn 9 pass toàn bộ; ảnh overview cuối đã duyệt.

- [ ] Phase 4: Đường rõ ràng, map sáng hơn (góp ý duyệt nền)
  - [x] Task 4.1: Lề đi bộ thành ô vuông bê tông sáng + viền bó vỉa giáp lòng đường / quảng trường; lô đất tối hơn. Files: `Tools/draw_curb_edges.py`, `Art/Environment/City/Tiles/curb_edge_*.png`, `Editor/Level09SceneBuilder.cs`
  - [x] Task 4.2: Ánh sáng chung 0.34 → 0.8; thêm đèn đường dọc lề các room ngoài trời. Files: `Editor/Level09SceneBuilder.cs`
  - [ ] Checkpoint 4: EditMode + PlayMode Màn 9 pass; ảnh overview đã duyệt.

- [ ] Phase 5: Đồn cảnh sát thành nhà, vào bằng cửa E
  - [x] Task 5.1: Vẽ `ew_police_station` (mặt tiền 2 tầng, cửa giữa = pivot). Files: `Tools/draw_eastward_houses.py`, `Art/Environment/City/Props/ew_police_station.png`, `props.json`
  - [x] Task 5.2: Nội thất R5/C8/R6 ra ngoài map + R9 sân trước đồn + cửa `DoorPortal`; dời đồ/lính/route/test theo. Files: `Editor/Level09Layout.cs`, `Editor/Level09SceneBuilder.cs`, `Editor/HouseRows.cs`, `Runtime/QA/QaRoutes.cs`, `Tests/EditMode/Level09LayoutTests.cs`, `Tests/PlayMode/CampaignContinuityTests.cs`
  - [x] Task 5.3: Tường trong đồn cao lên: mặt tường bắc gạch cao 2 ô + gờ tường tự nối góc (tile Màn 8). Files: `Editor/Level09SceneBuilder.cs`, `Editor/Level09Layout.cs`
  - [x] Task 5.4: Tường giữa đồn và phòng hồ sơ mỏng còn 1 ô (R6 sát vào, C8 thành ô cửa). Files: `Editor/Level09Layout.cs`, `Editor/Level09SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`, `Tests/PlayMode/CampaignContinuityTests.cs`
  - [ ] Checkpoint 5: EditMode + PlayMode Màn 9 pass; ảnh overview đã duyệt.

- [ ] Phase 6: Đường thẳng xuyên rừng ra cổng cảng (spec `Docs/_specs/level09-harbor-road.md`)
  - [x] Task 6.1: Vẽ 5 sprite rào thép gai theo style cổng; mockup đã duyệt. Files: `Tools/draw_harbor_fence.py`, `Art/Environment/City/Props/harbor_fence_*.png`, `props.json`
  - [x] Task 6.2: R10 đường cảng + C12, cổng dời cuối đường, rào hai bên, rừng trên nền đất; dời route/test theo. Files: `Editor/Level09Layout.cs`, `Editor/Level09SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 6.3: Nền sau cổng cảng là xi măng + đá lát (rừng giữ đất). Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 6.4: Sau cổng chỉ còn xi măng, tile blend liền mạch (bỏ đá lát, bỏ ô vuông). Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 6.5: Camera an ninh gắn trên tường (mặt tiền nhà / tường bắc trong đồn), sprite nhỏ lại (×0.6). Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 6.6: Tiệm thịt `ew_butcher_shop` + quầy trưng `meat_display` ở Hẻm điện; miếng thịt nằm trên quầy thay vì giữa đường. Files: `Tools/draw_eastward_houses.py`, `Art/Environment/City/Props/ew_butcher_shop.png`, `meat_display.png`, `props.json`, `Editor/HouseRows.cs`, `Editor/Level09SceneBuilder.cs`
  - [x] Task 6.7: Trạm điện `ew_power_plant` ở dãy bắc Hẻm điện (phía đông C4), bấm E ở cửa để vào phòng R11 ngoài map; cầu dao camera gắn trên tường bắc bên trong. Files: `Tools/draw_eastward_houses.py`, `Art/Environment/City/Props/ew_power_plant.png`, `props.json`, `Editor/HouseRows.cs`, `Editor/Level09Layout.cs`, `Editor/Level09SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 6.8: Tường trong trạm điện là tấm bê tông đúc cùng màu tường ngoài + dải sơn cảnh báo; cầu dao `plant_breaker_on/off` bắt trên tấm đế thép, ống luồn dây lên gờ tường. Files: `Tools/draw_power_walls.py`, `Art/Environment/City/Tiles/Sewer/face_plant_*.png`, `Art/Environment/City/Props/plant_breaker_*.png`, `props.json`, `Editor/Level09SceneBuilder.cs`
  - [x] Task 6.9: Vẽ lại tủ cầu dao `plant_breaker_on/off` cùng chất liệu tường trạm điện (thép xanh xám, ron cửa tủ, nhãn sọc cảnh báo, cần đỏ lên/xuống, đèn xanh/tắt). Files: `Tools/draw_power_walls.py`, `Art/Environment/City/Props/plant_breaker_*.png`
  - [x] Task 6.10: Người bán thịt đứng trước tiệm; miếng thịt trên quầy chỉ lấy được khi đi nhẹ (ăn trộm), không thì báo; Ctrl bật/tắt đi nhẹ thay vì giữ. Files: `Runtime/Gameplay/PlayerInputReader.cs`, `Runtime/Gameplay/SupportItemPickup.cs`, `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 6.11: Sửa không bấm được miếng thịt: quầy chắn tia tương tác → điểm bấm ở mép trước quầy, hình thịt vẫn trên mặt quầy; test không vật cản. Files: `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 6.12: Đang đi nhẹ bấm Shift thì chạy, nhả Shift đi bộ thường (Shift tắt đi nhẹ). Files: `Runtime/Gameplay/PlayerInputReader.cs`, `Tests/EditMode/PlayerInputAssetTests.cs`
  - [x] Task 6.13: Pháo nổ thấy được: ngòi nhấp nháy 3 s, nổ thì phát tiếng `throw.firecracker` + 6 khung chớp/tia lửa/khói `firecracker_burst`. Files: `Tools/draw_firecracker_burst.py`, `Art/FX/firecracker_burst/*`, `Runtime/Gameplay/SupportItemProfile.cs`, `Runtime/Gameplay/SupportProjectile.cs`, `Runtime/Gameplay/SupportItemController.cs`, `Editor/SupportItemSceneBuilder.cs`, `Editor/GeneratedSpritePostprocessor.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [ ] Checkpoint 6: EditMode + PlayMode Màn 9 pass; ảnh overview đã duyệt.

- [ ] Phase 7: Nội thất đồn cảnh sát (spec mục "Nội thất đồn")
  - [x] Task 7.1: Vẽ 15 đồ nội thất đồn theo art style (khối có mặt trên/hông, bo góc, móp, chi tiết cụm) + sàn gạch + tường sơn; preview đã duyệt. Files: `Tools/kitbash_station_interior.py`, `Art/Environment/City/Props/*.png`, `Art/Environment/City/Tiles/Sewer/station_floor*.png`, `face_paint_*.png`, `props.json`
  - [x] Task 7.2: Cửa đồn ra giữa tường nam R5 (thẳng cửa mặt tiền); lính tuần sang phía tây, route theo. Files: `Editor/Level09Layout.cs`, `Editor/Level09SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`
  - [x] Task 7.3: Sàn gạch + tường sơn kem/chân xanh trong đồn; C8 thành khung cửa (tường trên ô cửa là gờ). Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 7.4: Bày nội thất R5 (quầy trước cửa, ghế chờ, bàn máy tính, tủ, buồng tạm giam) + R6 (kệ hồ sơ, lồng tang vật), bóng chân đồ. Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 7.5: Camera đồn lên giữa tường bắc, nhìn xuống cửa. Files: `Editor/Level09SceneBuilder.cs`
  - [x] Task 7.6: Thẻ cảng nằm trên mặt bàn hồ sơ (bấm từ mép bàn); buồng tạm giam khép kín bằng vách song sắt cạnh tây `holding_cell_side`. Files: `Tools/kitbash_station_interior.py`, `Art/Environment/City/Props/holding_cell_side.png`, `props.json`, `Editor/Level09SceneBuilder.cs`, `Runtime/QA/QaRoutes.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 7.7: Bỏ camera trong đồn; 2 camera trên mặt tiền hai bên cửa đồn, quét hẹp nên bậc cửa luôn trong tầm nhìn (chưa tắt cầu dao thì không vào được). Files: `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`, `Tests/EditMode/SecurityFeatureTests.cs`
  - [x] Task 7.8: 2 lính dự bị trong đồn (sau quầy, phòng hồ sơ) rời đồn khi pháo nổ bên ngoài; trạng thái lưu theo checkpoint. Files: `Runtime/Gameplay/FirecrackerCallOut.cs`, `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [x] Task 7.9: Sửa camera gắn tường bị mặt tiền nhà vẽ đè khi chơi (chỉ thấy vùng quét): hình camera sắp lớp như đứng ngay trước chân tường. Files: `Editor/Level09SceneBuilder.cs`, `Tests/EditMode/Level09LayoutTests.cs`
  - [ ] Checkpoint 7: EditMode + PlayMode Màn 9 pass; ảnh overview đã duyệt.

## Rủi ro

| Rủi ro | Mức | Giảm thiểu |
|---|---|---|
| Mái che ô đi được / lính, người chơi khuất sau mái | Cao | Build ném lỗi nếu che; dãy lưng mép mái đúng mép room |
| Route stealth kẹt sau khi dời dải trên/dưới | Trung bình | Chỉ dời đúng ±2 / thu dải dưới; chạy `Stealth_Level09` ở Checkpoint 3 |
| Sprite hông/lưng lệch style mặt tiền | Trung bình | Dùng chung lớp đợt 4 (`EHouse`, `volume`, `casting`); duyệt preview |
| Unity Editor đang mở chặn batch | Thấp | Nhờ người dùng đóng trước mỗi lần build/test |
