# Phân tích art style dựng city – Eastward

Nov 16, 2026 · @quan

> Lưu ý: ảnh 2 và 3 đúng là Eastward (Pixpil). Ảnh 1 vẽ góc nhìn ngang (side-view) nên có thể là fan art hoặc game khác, nhưng tinh thần màu và chi tiết vẫn rất giống.

## 1. Phân tích art style

### Góc nhìn và tỉ lệ

- Góc 3/4 top-down: mặt tiền nhà nhìn gần như thẳng, đồng thời thấy được một phần mái và mặt đất. Không dùng phối cảnh thật, mọi đường dọc đều thẳng đứng.
- Tỉ lệ bị phóng đại theo kiểu "chibi": nhân vật cao khoảng 2 tile, còn nhà chỉ cao 4–6 tile. Cửa, cửa sổ, biển hiệu được vẽ to so với thực tế để dễ đọc.
- Hệ grid khoảng 16px. Nhà được ghép từ các module như tường, cửa sổ, mái hiên, biển hiệu.

### Màu sắc

- Bảng màu giới hạn, desaturated (giảm bão hòa), tông ấm ngả nâu, cam gạch, xanh rêu, kem.
- Hue shifting: bóng đổ ngả tím hoặc xanh lạnh thay vì chỉ tối đi, vùng sáng ngả vàng ấm.
- Cả cảnh được phủ một lớp màu môi trường (color grading). Ví dụ cảnh tuyết phủ tím xanh, trong khi đèn đường phát sáng vàng ấm tương phản.
- Viền không dùng màu đen mà dùng màu tối hơn của chính vật thể đó.

### Mật độ chi tiết ("lived-in")

- Phố được nhồi rất nhiều đạo cụ kể chuyện: cục nóng điều hòa, ống nước, dây điện, biển kanji, poster phim, chậu cây, túi rác, hàng rào.
- Bề mặt cũ kỹ: sơn tróc, vết ố, rỉ sét, rêu mọc ở chân tường, giấy dán chồng lên nhau.
- Hình khối hơi méo, không thẳng tắp tuyệt đối, nên trông "thủ công" và ấm áp.

### Chủ đề

- Pha trộn ba nguồn: Nhật thời Showa (biển kanji, tàu điện ngầm), Mỹ thập niên 70–80 (rạp phim, billboard), và hậu tận thế nhẹ (cây mọc lấn, đồ chắp vá).
- Có các easter egg parody như Akira, Ghibli, Cowboy Bebop.

### Ánh sáng

- Nguồn sáng chính từ trên xuống, hơi lệch trái.
- Có ambient occlusion: dải tối ở chân tường, dưới mái hiên và dưới đồ vật.
- Đèn trong game là dynamic lighting cộng thêm hiệu ứng glow/bloom. Trong ảnh tĩnh, giả lập bằng một layer Add hoặc Overlay.

## 2. Nguyên tắc để vẽ theo

1. **Đọc được trước, đẹp sau.** Phân tầng rõ bằng value: mặt đất ít chi tiết và độ tương phản thấp, nhà chi tiết vừa, nhân vật có độ tương phản cao nhất.
2. **Khối lớn trước, chi tiết sau.** Quy trình: silhouette → value → màu phẳng → bóng/sáng → chi tiết → bụi bẩn → lớp ánh sáng.
3. **Khóa bảng màu.** Mỗi cảnh chỉ khoảng 24–40 màu. Tạo các dải màu (ramp) có hue shift, mỗi ramp 4–5 bậc.
4. **Chi tiết theo cụm (cluster), tránh pixel lẻ.** Rất ít dùng dithering. Texture được tạo bằng các mảng pixel có chủ đích.
5. **Mỗi đạo cụ phải kể một câu chuyện.** Hỏi: ai sống ở đây, nơi này đã bao nhiêu tuổi? Rồi thêm dấu vết sử dụng tương ứng.
6. **Phá sự hoàn hảo.** Hơi lệch, hơi cong, mỗi cửa sổ khác nhau một chút.
7. **Làm theo module.** Xây tileset gồm tường, cửa và một thư viện prop để ghép thành nhiều nhà khác nhau mà vẫn đồng bộ.

## 3. Setup gợi ý

- **Canvas:** 480×270 hoặc 384×216, scale nguyên lần (×4) khi xuất.
- **Phần mềm:** Aseprite.
- **Palette:** tham khảo Lospec, tìm các palette dạng "muted", "retro warm".
- **Luyện tập:** chọn một mặt tiền, vẽ lại (study) đúng kích thước pixel. Sau đó tự thiết kế một cửa hàng mới theo đúng các quy tắc trên.
