# Kịch bản chơi thử 10 level · Breakout Isle

Ngày 13/12/2026 · Unity 6000.6.6f1 · Tọa độ ghi theo world-space (x, y).

Kịch bản này dùng khi chơi tay, trước khi chạy bộ kiểm thử tự động. Mỗi level gồm ba phần:

- **Đường đi:** thứ tự nhiệm vụ cần làm.
- **Kiểm tra:** những điểm cần để ý khi chơi.
- **Mới sửa:** các thay đổi gần đây cần xác nhận bằng mắt.

Gặp lỗi thì ghi vào bảng ở cuối file.

## Chuẩn bị

- **Chơi liền mạch:** menu **Breakout Isle → Play From Start**. Đi từ level 1 tới level 10 để kiểm tra đồ mang qua màn.
- **Chơi riêng từng level:** menu **Breakout Isle → Play Level 07 / 08 / 09 / 10**, hoặc **Play Switch 06-07**. Level 1–6 không có menu riêng: mở scene trong `Assets/BreakoutIsle/Scenes/` rồi bấm Play.
- **Cheat:** menu **Breakout Isle → Cheats → Guards Blind and Deaf**. Cảnh sát không nhìn thấy và không nghe thấy. Chỉ dùng khi muốn xem nhanh map hoặc nhiệm vụ. Mặc định cheat tắt; **tắt nó đi khi chơi thật**.
- **Âm thanh:** bật loa. Một số mục cần nghe, ví dụ tiếng radio ở level 3, nhạc truy đuổi, còi báo động ở level 10.

### Phím điều khiển

| Phím | Hành động |
|---|---|
| W A S D | Di chuyển |
| Shift trái | Chạy nhanh (gây tiếng động) |
| Ctrl | Đi rón rén (êm, chậm) |
| E | Tương tác: nhặt, mở, gạt, nấp vào hoặc ra khỏi chỗ nấp |
| Chuột trái | Ném đồ đang chọn |
| X hoặc chuột phải | Hủy ném |
| 1 / 2 / 3 | Chọn ô đồ hỗ trợ |
| Tab | Bảng nhiệm vụ và bản đồ |
| Esc | Tạm dừng |

### Kiểm tra chung ở mọi level

Mỗi level, đánh dấu những mục sau:

- [ ] **Vào màn:** Rook không kẹt tường. Camera theo đúng nhân vật. Nhạc nền phát.
- [ ] **Tab:** danh sách nhiệm vụ đúng thứ tự. Mục xong được đánh dấu. Bản đồ có dấu **RA** ở đúng lối ra.
- [ ] **Tương tác:** đứng cạnh vật thì hiện gợi ý, bấm E thì có phản hồi (hoạt ảnh hoặc âm thanh). Không có vật nào nhặt được từ xuyên tường.
- [ ] **Cảnh sát:** đi tuần đều, không nhích lên xuống tại chỗ, không đi xuyên vật. Thấy Rook thì hiện "?" rồi "!" và đuổi theo. Mất dấu thì đi lục soát rồi quay về tuyến tuần.
- [ ] **Tốc độ khi nghi ngờ:** mọi cảnh sát đi tới chỗ khả nghi cùng một tốc độ, kể cả người đứng gác.
- [ ] **Tiếng động:** ném đồ (đá, lon, chai, pháo) làm cảnh sát gần đó đi tới chỗ rơi. Chạy nhanh gần cảnh sát thì bị nghe thấy.
- [ ] **Chỗ nấp** (tủ, xe giặt, thùng rác…): vào và ra được. Ra xong không kẹt trong tường.
- [ ] **Bị bắt:** quay lại checkpoint gần nhất. Đồ và nhiệm vụ đã lưu vẫn còn, đồ nhặt sau checkpoint thì quay về chỗ cũ.
- [ ] **Không khựng:** không có cú đứng hình nào, nhất là lúc cảnh sát bắt đầu đuổi.
- [ ] **Chuyển màn:** sang đúng level tiếp theo. Ô đồ hỗ trợ và trang phục được giữ.

---

## Level 1 · Buồng giam (`Level01_Prison`)

**Đường đi**
1. Tìm thìa giấu dưới gối trong buồng giam.
2. Dùng thìa cạy nắp thông gió, rồi bò qua ống.
3. Lẻn qua hành lang tối, lấy thẻ từ trên bàn cai ngục ở văn phòng.
4. Quẹt thẻ ở cổng ra phía đông, khoảng (36, 13.5).

**Kiểm tra**
- [ ] Cạy nắp thông gió: sprite nắp đổi sang mở và Rook bò vào đúng miệng ống.
- [ ] Hành lang: căn đúng lúc cảnh sát quay lưng là đi qua được, không cần cheat.
- [ ] Chữ nhiệm vụ ở level này đang là **tiếng Anh** ("Find the hidden spoon"…), trong khi các level khác là tiếng Việt. Ghi lại nếu bạn muốn đổi.

## Level 2 · Nhà ăn, phòng giặt (`Level02_DiningLaundry`)

**Đường đi**
1. Lên phòng kỹ thuật phía bắc, gạt cầu dao để tắt điện.
2. Vào phòng giặt, lấy chìa khóa hòm.
3. Quay về nhà ăn, mở hòm lấy chìa khóa cổng sân.
4. Qua phòng giặt, mở cổng sân ở phía đông, khoảng (37.7, 13.5).

**Kiểm tra**
- [ ] Tắt điện: đèn nhà ăn tắt và hòm hiện ra.
- [ ] Yard Watch đi tuần lên xuống cạnh chìa khóa, dừng khoảng 1,5 giây ở mỗi đầu. Không được nhích liên tục tại chỗ.
- [ ] Cổng sân còn khóa thì không đi vòng qua được.
- [ ] Hai camera: tắt cầu dao phụ thì camera ngừng quét.

## Level 3 · Sân tù (`Level03_PrisonYard`)

**Đường đi**
1. Vào xưởng mộc (phía tây), lấy kìm cắt trên bàn thợ.
2. *(Tùy chọn)* Tắt đèn pha B bằng cầu dao trong xưởng mộc, và đèn pha A bằng cầu dao ở nhà máy điện (phía đông).
3. Cắt hàng rào lưới yếu, khoảng (30.5, 14.5).
4. Trèo đống thùng sát tường bắc, khoảng (38, 17.6), để ra bìa rừng.

**Kiểm tra**
- [ ] **Mới sửa:** Yard Pair B1 đi trọn tuyến (33, 10) → (33, 3.3) → (38, 3.3) dọc dãy ghế tập tạ, không quay đầu giữa chừng.
- [ ] Lính đứng nghe radio trong nhà kho máy phát: không nhìn, không nghe, có tiếng radio rè nhỏ dần khi đi xa.
- [ ] Tắt từng cầu dao thì đúng đèn pha tương ứng tắt.
- [ ] Trèo thùng: hoạt ảnh trèo rồi mới chuyển màn.

## Level 4 · Bìa rừng (`Level04_ForestEdge`)

**Đường đi**
1. Nhặt 3 mảnh bản đồ A, B, C, theo thứ tự nào cũng được.
2. Ghép bản đồ để lộ vị trí hòm chôn.
3. Lấy xẻng trong lều chỉ huy.
4. Đào hòm, mở hòm lấy chìa khóa cầu treo.
5. Mở cổng cầu treo ở phía bắc.

**Kiểm tra**
- [ ] Bẫy gấu: dẫm vào thì Rook bị kẹt, bấm E liên tục để đầy thanh thoát. Ném đồ vào bẫy thì bẫy sập và cảnh sát bị kéo tới.
- [ ] Nhặt mảnh bản đồ ở thứ tự khác với A → B → C vẫn hoàn thành được.

## Level 5 · Đầm lầy (`Level05_Swamp`)

**Đường đi**
1. Gạt cần cửa đập để hạ mực nước.
2. Lên chòi canh tìm chìa khóa hòm.
3. Mở hòm dưới lòng đầm lấy chìa khóa xuồng.
4. Lên xuồng thoát khỏi đầm.

**Kiểm tra**
- [ ] Chưa hạ mực nước thì không lội qua được lòng đầm.
- [ ] Chó (Swamp Dog) đánh hơi và đuổi theo đúng hướng. Không kẹt ở mép nước.

## Level 6 · Trạm kiểm lâm (`Level06_RangerStation`)

**Đường đi**
1. Vào nhà máy phát điện, ngắt cầu dao hàng rào điện.
2. Vào văn phòng trạm lấy chìa khóa cổng.
3. Mở cổng trạm, vào bãi xe.
4. Trốn vào thùng xe tải. Màn chuyển tiếp 06→07 sẽ chạy.

**Kiểm tra**
- [ ] Dây chuông trên lối mòn: bước vào thì kêu và cảnh sát tới. Bước qua cẩn thận thì không kêu.
- [ ] Hàng rào điện còn bật thì chạm vào là bị bắt hoặc không qua được.
- [ ] Màn chuyển tiếp 06→07 chạy hết rồi vào level 7.

## Level 7 · Khu ổ chuột (`Level07_ShantyTown`)

**Đường đi (cửa trước)**
1. Lẻn lên sân phơi, lấy bộ quần áo thường trên dây phơi. Rook đổi trang phục ngay.
2. Nhặt lon thiếc gần đó.
3. Băng qua chợ, vào tiệm cầm đồ.
4. Ném lon ra sàn tiệm để chủ tiệm rời quầy.
5. Vào sau quầy lấy chìa khóa két.
6. Qua cửa trong vào kho, mở két lấy tờ mật mã.
7. Ra phố, đi lối giữa hai dãy sạp lên hẻm, mở nắp cống, khoảng (24.5, 32.6).

**Đường đi (cửa sau, chơi lần hai):** sau khi lấy quần áo, đi qua hẻm rác và nhà hoang tới cửa sau kho. Đoạn từ tiệm cầm đồ trở đi giống cửa trước.

**Kiểm tra**
- [ ] **Người dân và đồ tù:**
  - Mặc đồ tù đi vào tầm nhìn người dân thì họ hiện "!" ngay, và cảnh sát gần đó chạy tới.
  - Mặc đồ dân thường thì không ai để ý.
- [ ] **Mới sửa:** chạy nhanh (Shift) trong đồ dân thường **không** làm người dân hiện "!". Ném đồ trước mặt họ thì vẫn bị nghi.
- [ ] **Mới sửa:** lúc bị hô và cảnh sát bắt đầu đuổi, game **không còn khựng**.
- [ ] **Mới sửa, khu chợ:**
  - Mỗi sạp có người bán đứng sau quầy và 1–2 người mua quay mặt vào quầy.
  - Dãy sạp dưới: người bán không đứng đè lên hàng rào tôn.
  - Người dân có nhiều kiểu (8 kiểu ổ chuột), không lặp liền nhau.
  - Khách dạo lễ hội đi ngẫu nhiên mỗi người một hướng.
- [ ] Đứng giữa đám đông thì khó bị phát hiện hơn.
- [ ] Chủ tiệm cầm đồ đi tới chỗ lon rơi, đứng một lúc rồi quay về quầy.
- [ ] Tờ mật mã được mang sang level 8.

## Level 8 · Cống ngầm (`Level08_Sewer`)

**Đường đi**
1. Gạt 3 van **đúng thứ tự**: ● ở kênh đông, rồi ▲ ở kênh tây, rồi ■ ở phòng bơm.
2. Lấy cuốc chim ở phòng bảo trì.
3. Mở cửa ống cống khi nước đã ngừng chảy.
4. Cuốc mảnh đất nứt ở cuối đường cống, mở hòm lấy chìa khóa ống xả.
5. Mở song sắt ống xả để lên chợ.

**Kiểm tra**
- [ ] Gạt sai thứ tự van thì cả nhóm van đặt lại, có thông báo. Gạt lại đúng thứ tự thì qua được.
- [ ] Cảnh sát cầm đèn pin: vùng đèn khớp với tầm phát hiện.
- [ ] Van ● đầu tiên cần tờ mật mã mang từ level 7. Khi vào thẳng bằng **Play Level 08**, editor tự cấp tờ mật mã (`DirectPlayCarryover.cs`), nên gạt được ngay.

## Level 9 · Chợ đêm và đồn cảnh sát (`Level09_NightMarket`)

**Đường đi**
1. Vào hẻm điện, gạt cầu dao để tắt camera khu chợ.
2. Qua chợ và quảng trường. Ném pháo hoặc đồ để dụ lính nếu cần.
3. Vào đồn cảnh sát, lẻn qua lính trực bàn vào phòng hồ sơ lấy thẻ ra vào bến cảng.
4. Ra đồn, đi qua bãi đỗ xe tới cổng bến cảng, dùng thẻ mở cổng.

**Kiểm tra**
- [ ] **Mới sửa:** quảng trường có 10 nhóm khách dạo (12 người). Mỗi nhóm tự đi tới điểm ngẫu nhiên rồi dừng. Không còn cả đám đi cùng một hướng.
- [ ] **Mới sửa:** lính trực bàn (Desk Officer) đứng yên quay mặt, dừng khoảng 2,5 giây mỗi đầu. Không nhích lên xuống liên tục.
- [ ] **Mới sửa:** chạy qua đám đông trong đồ dân thường không làm ai hiện "!".
- [ ] Đứng trong đám đông thì camera ở xa không thấy Rook, đứng ngoài thì bị thấy.
- [ ] Ném pháo: đám đông bị kéo tới chỗ nổ rồi tự quay về.
- [ ] Người bán thịt trông sạp: chỉ lấy trộm được khi đi rón rén.
- [ ] Thẻ bến cảng được mang sang level 10.

## Level 10 · Bến cảng (`Level10_Harbor`)

**Đường đi**
1. Quẹt thẻ mở cổng cảng.
2. Lấy cuốc chim ở văn phòng ký gửi.
3. Điều khiển cần cẩu nhấc container chặn lối bãi B.
4. Dùng cuốc đào đất ở bãi B, lấy gói hàng có chìa ca nô.
5. Lẻn vào đồn cảnh sát lấy chìa khóa cổng cầu tàu.
6. Mở cổng cầu tàu. Còi báo động vang, đèn chớp, lính cầu tàu xuất hiện, đồng hồ **60 giây** bắt đầu đếm.
7. Chạy tới ca nô, mở khóa trước khi hết giờ.

**Kiểm tra**
- [ ] **Mới sửa:** Gate Post Guard ở chốt cổng và Warehouse Door Guard ở cửa kho đứng yên quay mặt, dừng khoảng 2,5 giây mỗi đầu. Không nhích lên xuống.
- [ ] Kho tối: đi rón rén dọc tường nam thì qua được lính tuần lối tây.
- [ ] Hết 60 giây mà chưa tới ca nô: thua, quay lại checkpoint. Chìa ca nô vẫn còn và đồng hồ đặt lại đủ 60 giây.
- [ ] Mở khóa ca nô kịp giờ: kết thúc game.

---

## Bảng ghi lỗi

Ghi mỗi lỗi một dòng. Mức độ:
- **P1:** chặn tiến trình, ví dụ kẹt hoặc không qua màn được.
- **P2:** sai gameplay hoặc khó chịu rõ.
- **P3:** hình ảnh hoặc chữ.

| # | Level | Vị trí (x, y) hoặc mô tả chỗ | Làm gì thì xảy ra | Mong đợi | Mức |
|---|---|---|---|---|---|
| 1 |  |  |  |  |  |
| 2 |  |  |  |  |  |
| 3 |  |  |  |  |  |

## Sau khi chơi: kiểm thử tự động

Bạn chơi xong, gửi bảng lỗi cho mình rồi tắt Unity. Mình sẽ chạy:

1. **Toàn bộ EditMode:** layout từng level, dữ liệu nhiệm vụ, luật của người dân và cảnh sát, save.
2. **Toàn bộ PlayMode:**
   - `Ghost_Level01–10`: autopilot đi hết từng level khi tắt cảnh sát, để kiểm tra đường đi và nhiệm vụ.
   - `Stealth_Level01–10` và `Stealth_Level07_BackDoor`: autopilot đi hết từng level khi có cảnh sát.
   - Test tuần tra, người dân, bẫy gấu, báo động cầu tàu, và lưu/tải checkpoint.
3. Đối chiếu lỗi bạn ghi với kết quả test, sửa theo mức P1 → P3, rồi chạy lại bộ test.
