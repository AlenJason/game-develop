# Plan: Ống cống, đường cống dài, phòng đào đất (Màn 8)

Spec: `Docs/_specs/level08-pipe-tunnel.md`.

- [x] Phase 1: Art
  - [x] Task 1.1: Ống khô (`outfall_closed_dry`, `outfall_open_dry`) + dòng nước ngắn `pipe_stream_00..03` xuống kênh R3
  - [x] Task 1.2: Icon cuốc chim `pickaxe`, prop `dig_cracked`, `dig_hole`; đăng ký icon trong HUD
- [x] Phase 2: Layout + nhiệm vụ + builder
  - [x] Task 2.1: `Level08Layout` (bounds, R6, đường cống C7, C8, barrier) + test layout pass
  - [x] Task 2.2: Objectives + builder: ống ướt/khô/mở, cuốc chim, đất nứt → hòm, checkpoint, bản đồ; route QA; test Màn 8 pass; chụp overview
- [ ] Phase 3: Ống cống R3 thành miệng cống tròn nhỏ trên mặt tường (góp ý 20/11)
  - [x] Task 3.1: Vẽ `round_pipe` (tròn 2×2 ô, song + khoá; ướt 4 frame / khô / mở) + dòng nước hẹp `pipe_stream_*`; bỏ `outfall_*_dry`
  - [ ] Task 3.2: Builder: miệng cống tròn ở chân tường, mặt tường che lối đi trong tường (không va chạm), chặn lối tới khi mở; test Màn 8 pass; chụp overview
