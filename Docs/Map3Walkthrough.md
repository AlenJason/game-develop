# Map 3 – Thành phố cảng: hướng dẫn phá đảo

Tổng hợp từ `GameDesignOriginal.txt` (mục 5–7) và `CampaignObjectives.md`. Map 3 gồm 4 màn (Màn 7 → Màn 10).

## Màn 7 – Khu ổ chuột

**Mở màn – Con đường đá xuyên rừng:**

Sau khi hoàn thành Màn 6 (rừng), game chuyển sang một scene chuyển cảnh riêng (Switch Scene `Switch0607_ForestToCity`) trước khi vào Màn 7. Nhân vật đi bộ theo một **con đường lát đá** xuyên qua cánh rừng, hai bên đường là những hàng cây. Cứ đi theo con đường ấy sẽ tới **rìa thành phố**, một quảng trường lát đá cuội có nhà bao quanh. Đoạn này không có cảnh sát hay người dân.

1. Đi thẳng theo biển mũi tên đầu tiên.
2. Tới **ngã ba**, rẽ phải theo biển. Nhánh bên trái là ngõ cụt, bị cành cây đổ chặn.
3. Đường cua trái, rồi lại cua trái, rồi cua phải. Mỗi khúc cua đều có biển gỗ cắm bên đường chỉ hướng.
4. Cuối rừng là một **dòng sông** chắn ngang. Đi qua **cầu gỗ** ngắn để sang bờ bên kia.
5. Bên kia sông là **vách đá cao** ngăn rừng với thành phố. Lối duy nhất là một **đường hầm đã sập một nửa**: đá vụn lấp nửa phải lối vào, một cột gỗ và một xà gỗ đỡ phần vòm bị sụp. Lách qua khe hẹp bên trái cột để chui qua hầm.
6. Ra khỏi hầm là tới quảng trường. Đi thẳng vào con hẻm giữa hai dãy nhà rồi bấm tương tác **"Đi vào khu ổ chuột"** để bắt đầu Màn 7.

**Cách qua màn:**

1. Lấy **bộ quần áo thường** trên dây phơi rồi mặc vào. Trang phục này được giữ sang các màn sau.
2. Lẻn vào tiệm cầm đồ và **đánh lạc hướng chủ tiệm**, ví dụ ném lon hoặc đá để tạo tiếng động.
3. Khi chủ tiệm rời quầy, lấy **chìa khoá két**.
4. Mở két lấy **tờ ghi chú mật mã** của đồng bọn cũ. Tự lưu checkpoint ở bước này.
5. Mang tờ mật mã ra cửa thoát để sang màn sau. Tờ mật mã được giữ sang Màn 8.

**Chú ý:** từ màn này bắt đầu có **người dân** (vùng nhìn 120° / 5 m). Họ thấy bạn mặc đồ tù, chạy nhanh hoặc ném đồ thì sẽ hiện dấu "!" và **hô hoán sau 2 giây**, báo động mọi cảnh sát trong bán kính 15 m. Vì vậy nên lấy quần áo thường trước, và nếu bị nhìn thấy thì phải rời khỏi tầm nhìn trước khi hết 2 giây.

## Màn 8 – Cống ngầm

**Cách qua màn:**

1. Gạt **3 van nước theo đúng thứ tự** ghi trên tờ mật mã.
2. Cửa chắn cống mở ra (`sewer_barrier`) và lộ ra một hòm.
3. Vào phòng bảo trì lấy **chìa khoá hòm**. Bước này cần đủ 3 van và tờ mật mã.
4. Mở hòm lấy **chìa khoá nắp cống lên chợ**. Tự lưu checkpoint ở bước này.
5. Mở nắp cống để thoát lên chợ.

**Chú ý:** cống tối và hẹp, cảnh sát tuần tra cầm đèn pin. **Gạt sai van sẽ phát tiếng động lớn** và chuỗi van bị reset về đầu.

## Màn 9 – Chợ đêm & trung tâm

**Cách qua màn:**

1. Tìm cầu dao và **ngắt điện hệ thống camera** khu chợ.
2. Lẻn vào đồn cảnh sát lấy **Thẻ ra vào bến cảng**. Tự lưu checkpoint ở bước này, và thẻ được giữ sang Màn 10.
3. Dùng thẻ để đi ra cổng bến cảng.

**Chú ý:**

- Màn này có đủ camera, cảnh sát và chó cùng lúc.
- **Đám đông** vừa che chắn được cho bạn, vừa có nhiều người dân có thể báo động.
- Pháo nổ ở thành phố còn làm đám đông tụ lại, giúp che người chơi.
- Chó đánh hơi thấy bạn cả trong vùng tối. Ném **miếng thịt** để dụ chó trong 8 giây.

## Màn 10 – Bến cảng (màn cuối)

**Cách qua màn:**

1. Dùng Thẻ ra vào để **mở cổng khu cảng**.
2. Tìm **hộp ký gửi** của đồng bọn và lấy gói hàng.
3. **Điều khiển cần cẩu** hạ container xuống để mở lối đi.
4. Mở gói hàng lấy **chìa khoá ca nô**. Tự lưu checkpoint ở bước này.
5. **Chạy tới ca nô** trước khi hết giờ là phá đảo.

**Chú ý:** ngay khi lấy chìa khoá ca nô, **còi báo động toàn khu vang lên**. Mọi cảnh sát chuyển sang trạng thái Nghi ngờ và bạn chỉ có **60 giây** để tới ca nô. Nên dành sẵn **nước tăng lực** cho đoạn này: nó hồi đầy thể lực và cho chạy nhanh 5 giây không tốn thể lực.

## Mẹo chung cho Map 3

- Chỉ có 2 vật phẩm nhiệm vụ được mang qua màn: **tờ mật mã** (Màn 7 → 8) và **thẻ cảng** (Màn 9 → 10). Các vật phẩm nhiệm vụ khác bị xoá khi chuyển màn.
- Túi đồ hỗ trợ 3 ô và trang phục được giữ xuyên suốt các màn.
- Ẩn nấp hoàn toàn ở **thùng rác, tủ đồ, gầm xe** sẽ vô hình với cảnh sát, trừ khi họ thấy lúc bạn đang chui vào.
- Lội qua nước sẽ xoá mùi để cắt đuôi chó.
- Bị bắt thì chơi lại từ checkpoint gần nhất. Nhiệm vụ đã xong được giữ, nhưng vật phẩm hỗ trợ nhặt sau checkpoint sẽ mất.
