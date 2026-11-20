# Nguyên tắc tạo map

Nov 16, 2026 · @quan

## 1. Nhận xét map hiện tại

Map đã có đủ nguyên liệu (nhà, đạo cụ, NPC, chợ, khu cảnh sát), nhưng đang đọc như một dãy phòng hộp nối bằng hành lang, chưa ra cảm giác một khu phố.

**Đã làm tốt**

- Có vùng chức năng rõ: chợ ở giữa, khu dân cư bên trái, khu kho/xưởng bên phải, đồn cảnh sát phía trên.
- Vật liệu nền khác nhau theo vùng (đá cuội, sàn gỗ, bê tông nứt).
- Đạo cụ kể chuyện tốt: dây phơi đồ, thùng rác, két sắt, sạp hàng.
- Dãy nhà hàng trên cùng của khu dân cư đã có nhịp chiều cao khá ổn.

**Vấn đề cần sửa**

| Vấn đề | Biểu hiện trên map | Hướng sửa |
| --- | --- | --- |
| Khu vực là hộp chữ nhật | Mọi vùng bị bao bởi tường gạch vuông, như phòng trong nhà | Ranh giới bằng mặt tiền nhà, hàng rào, độ cao nền (mục 3) |
| Hành lang dài và trống | Các ống nối hẹp không có gì để nhìn hay làm | Rút ngắn, biến thành hẻm có đạo cụ hoặc bỏ hẳn (mục 4) |
| Nền trống quá nhiều | Khu dân cư phía trên và xưởng bên phải gần như trống trơn | Thu nhỏ diện tích, dồn đạo cụ thành cụm (mục 5) |
| Nhà lặp lại | Hai dãy nhà dưới cùng là một mẫu copy, cùng chiều cao, cùng khoảng cách | Áp dụng nhịp mặt tiền và biến tấu module (mục 5) |
| Nhà đặt rời rạc | Nhà đứng lẻ giữa nền, không bám theo đường phố | Nhà phải quay mặt ra đường và xếp thành dãy (mục 5) |
| Toàn map một tông tối | Khó phân biệt vùng, mắt không biết nhìn đâu | Mỗi vùng một tông màu và nguồn sáng riêng (mục 6) |
| Khoảng đen chết | Nhiều mảng đen lớn giữa các vùng | Lấp bằng mái nhà, tường ngoài, hoặc thu gọn bố cục |

## 2. Thiết kế luồng chơi trước khi vẽ

Map là nơi người chơi đi qua, nên phải biết họ đi từ đâu, đến đâu, làm gì trước khi đặt viên tile đầu tiên.

1. **Viết mục đích của map trong một câu.** Ví dụ: "Người chơi lẻn từ khu ổ chuột phía tây vào kho hàng phía đông, tránh tuần tra cảnh sát ở chợ."
2. **Vẽ bubble map:** mỗi vùng là một vòng tròn, nối bằng mũi tên. Đánh dấu điểm vào, điểm ra, mục tiêu, NPC quan trọng.
3. **Có ít nhất một vòng lặp (loop).** Hai đường khác nhau cùng dẫn về một đích, để người chơi không phải quay lại đúng đường cũ.
4. **Hub và nhánh.** Một vùng trung tâm (ở map này là chợ) nối ra 3–4 nhánh; mỗi nhánh có lý do để ghé (nhiệm vụ, đồ vật, NPC, lối tắt).
5. **Ngõ cụt phải có phần thưởng.** Nếu không có gì ở cuối, hãy xóa nó.
6. **Kích thước theo nội dung.** Diện tích mỗi vùng tỉ lệ với số thứ có trong đó; vùng rộng mà ít nội dung là vùng thừa.

## 3. Hình dạng khu vực và ranh giới

Ngoài trời không có bức tường bao quanh mỗi vùng. Ranh giới phải đến từ chính những thứ có trong thành phố.

- **Dùng nhà làm tường.** Một dãy mặt tiền liền nhau là ranh giới tự nhiên nhất; phía sau chỉ cần mái nhà hoặc màu tối.
- **Ranh giới mềm:** hàng rào lưới, tường thấp, bụi cây, dãy xe hỏng, thùng hàng chồng cao, kiểu đất đổi (đá cuội sang cỏ).
- **Ranh giới độ cao:** bậc thang, kè, mương nước, đường ray. Người chơi thấy được vùng bên kia nhưng phải tìm đường để đến.
- **Phá hình chữ nhật.** Cắt góc, thêm phần lồi lõm, cho một cạnh xéo theo con đường. Mỗi vùng nên có hình dạng khác nhau (L, chữ T, hình phễu, quảng trường tròn).
- **Tường gạch chỉ dành cho nơi thật sự có tường:** sân trong, nhà kho, đồn cảnh sát.
- **Không để khoảng đen giữa các vùng.** Phần ngoài vùng chơi được lấp bằng mái nhà, sân thượng, cây, hoặc cắt khung camera để không nhìn thấy.

## 4. Đường đi, kết nối và dẫn hướng

Đường đi là xương sống của map: vẽ nó trước, rồi đặt mọi thứ khác bám theo.

| Loại đường | Độ rộng | Dùng cho |
| --- | --- | --- |
| Đường chính | 4–6 tile | Nối hub với các vùng lớn, có vỉa hè, đèn đường |
| Đường phụ | 2–3 tile | Nối giữa các dãy nhà |
| Hẻm | 1–2 tile | Lối tắt, khu bí mật, phần thưởng |

- **Hành lang nối tối đa 6–8 tile.** Dài hơn thì phải có thứ để nhìn: cửa, biển hiệu, NPC, đồ vật nhặt được.
- **Không nối vùng bằng ống thẳng.** Cho đường cong, rẽ, phình ra thành khoảng sân nhỏ ở giao lộ.
- **Giao lộ là nơi đặt điểm nhấn:** cột đèn, biển báo, quầy hàng, NPC.
- **Dẫn hướng bằng môi trường:** dãy đèn, vạch kẻ đường, vệt nền sáng hơn, landmark nhìn thấy từ xa.
- **Tầm nhìn trước lối đi.** Từ mỗi lối vào vùng, người chơi nên thấy được ít nhất một mục tiêu hoặc lối ra tiếp theo.

## 5. Mật độ, khoảng trống và đặt nhà

Khoảng trống phải là lựa chọn, không phải phần còn thừa sau khi đặt đồ.

- **Quy tắc 60/30/10.** Khoảng 60% diện tích màn hình là nền đi lại được, 30% là nhà và vật cản, 10% là đạo cụ chi tiết. Không để mảng nền trống nào lớn hơn khoảng 8×8 tile nếu không phải quảng trường có chủ đích.
- **Đạo cụ theo cụm.** 3–5 vật đặt sát nhau (thùng + bao tải + xe đẩy) thay vì rải từng cái lẻ khắp nền.
- **Đạo cụ bám tường và góc.** Thùng rác cạnh cửa sau, thùng hàng dựa tường kho, ghế trước quán. Vật đứng giữa nền trống trông như bị thả rơi.
- **Nhà quay mặt ra đường.** Mọi cửa chính hướng về đường đi; nhà xếp thành dãy dọc theo đường, không đứng lẻ giữa bãi.
- **Biến tấu mỗi căn.** Không dùng cùng một mẫu nhà quá 2 lần liên tiếp; đổi màu mái, chiều cao, cửa sổ, biển hiệu, đạo cụ trước cửa (xem doc Nguyên tắc sắp xếp nhà phố).
- **Miền nhịp thưa – dày.** Đan xen vùng dày đặc (chợ, hẻm) với vùng thưa (bãi đất, quảng trường) để mắt có chỗ nghỉ.

## 6. Bản sắc từng vùng bằng màu và ánh sáng

Người chơi phải biết mình đang ở vùng nào chỉ bằng một cái liếc mắt. Mỗi vùng cần một "chữ ký" riêng.

| Vùng (ví dụ từ map) | Tông màu | Nguồn sáng | Vật liệu nền |  |
| --- | --- | --- | --- | --- |
| Chợ trung tâm | Ấm, cam vàng | Đèn treo sạp hàng, đèn lồng | Đá cuội |  |
| Khu dân cư | Nâu gạch, xanh rêu | Cửa sổ sáng vàng | Đất, lát gạch vỡ |  |
| Đồn cảnh sát | Lạnh, xanh dương | Đèn huỳnh quang trắng, đèn pha | Bê tông phẳng |  |
| Kho / xưởng | Xám, đỏ rỉ sét | Đèn vàng yếu, nhấp nháy | Sàn gỗ, bê tông nứt |  |

- **Tối không có nghĩa là mờ.** Cảnh đêm vẫn cần vùng sáng rõ; dùng nguồn sáng cục bộ thay vì phủ một lớp tối đều lên cả map.
- **Ánh sáng đặt ở nơi quan trọng:** cửa vào được, giao lộ, mục tiêu, landmark.
- **Chuyển vùng có dấu hiệu:** đổi vật liệu nền, đổi tông ánh sáng, cổng hoặc biển tên khu.
- **Giữ một palette chung** cho toàn map; mỗi vùng chỉ đổi màu chủ đạo và ánh sáng, không đổi hẳn bộ màu.

## 7. Quy chuẩn kỹ thuật, quy trình và checklist

### Quy chuẩn kỹ thuật

- **Tile:** một kích thước duy nhất cho cả map (16px hoặc 32px); nhân vật cao khoảng 1,5–2 tile.
- **Layer tối thiểu:** Nền → Chi tiết nền (vết bẩn, cỏ) → Vật cản (nhà, tường, đạo cụ lớn) → Trên nhân vật (mái, biển hiệu, ngọn cây) → Ánh sáng → Collision.
- **Collision tách riêng**, khớp với chân vật thể, không phải toàn bộ hình.
- **Đặt tên vùng và cửa** trong file map để code dễ tham chiếu.

### Quy trình tạo một map

1. Viết mục đích map và vẽ bubble map trên giấy.
2. Phác layout bằng ô màu phẳng (greybox): đường, vùng, khối nhà.
3. Chơi thử greybox: đi hết các đường, đo thời gian, cắt phần thừa.
4. Đặt nhà và landmark theo doc sắp xếp nhà phố.
5. Thêm đạo cụ theo cụm, NPC, đồ vật tương tác.
6. Tô màu và ánh sáng theo bản sắc từng vùng.
7. Chạy checklist bên dưới, sửa, chơi thử lại.

### Checklist kiểm tra

- [ ] Mô tả được mục đích map trong một câu
- [ ] Có ít nhất một vòng lặp, không có ngõ cụt vô ích
- [ ] Không vùng nào là hộp chữ nhật bao tường (trừ nơi thật sự có tường)
- [ ] Không hành lang nào dài quá 8 tile mà trống
- [ ] Không có mảng đen hoặc mảng nền trống lớn vô chủ đích
- [ ] Nhà quay mặt ra đường, không mẫu nào lặp quá 2 lần liền
- [ ] Mỗi vùng có tông màu, ánh sáng, vật liệu nền riêng
- [ ] Từ mỗi lối vào đều thấy mục tiêu hoặc lối ra tiếp theo
- [ ] Thu nhỏ map vẫn phân biệt được các vùng và đường chính

### Map hiện tại (để đối chiếu)

&#91;image: Map hiện tại trước khi áp dụng nguyên tắc\]
