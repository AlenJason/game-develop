# Asset môi trường Level 01

Rà soát theo các sprite mà scene tham chiếu trực tiếp hoặc qua Tilemap. Góc nhìn là orthographic 3/4 từ trên xuống. Mặt trước của đồ nội thất hướng về cạnh dưới màn hình, mặt trên nhận sáng và va chạm đặt ở chân vật thể.

| Nhóm asset trước chỉnh sửa | Số sprite | Quyết định |
|---|---:|---|
| Sàn sạch, nứt, tối, thoát nước, ngưỡng văn phòng, cảnh báo | 6 | Giữ bộ nền. Dùng thêm gạch mòn và hai ô thoát nước được giảm sáng cho tuyến tối. |
| Tường, vách phải và các góc nối | 9 | Giữ bộ viền định hướng hiện có. |
| Giường, bàn, gối, chăn cuộn, bó vải, tủ đóng/mở và thẻ từ | 8 | Giữ sprite đang dùng. Thay riêng bản sao của bàn ở vị trí kệ buồng giam bằng sprite kệ. |
| Viền ống, khung miệng ống và bảy frame lưới | 9 | Giữ và kiểm tra hai miệng ống đóng/mở đồng bộ. |
| Ray cửa buồng và bốn frame cửa cuốn | 5 | Giữ bộ hình theo đúng trục lối đi. |
| Thùng che gần miệng ống | 1 | Thay thùng từ khu phố bằng thùng bảo trì đồng tông với nhà tù. |

Atlas mới gồm thùng bảo trì, cụm bồn cầu và lavabo, kệ đồ, cụm ống kỹ thuật, tủ hồ sơ và ghế chờ. Scene còn tái sử dụng xô và giẻ lau. Các vật rắn vẽ theo thứ tự Y ở chân và dùng collider theo phần tiếp xúc sàn.

Nguồn sáu sprite mới là ImageGen tích hợp (`host_image`). Công cụ không trả tên model hoặc chi phí. Xem ảnh gốc `dressing-atlas.png` và nội dung tạo ảnh `prompt-used.txt`. SHA-256 của atlas là `c4d6a51142944f2bb36bd33bb010d5e54be44962d03f48484727d1ef45f3a87b`.

Ảnh gốc được cắt thành sáu sprite alpha ở 32 pixel mỗi đơn vị Unity. Texture dùng Point, tắt mipmap và đặt điểm neo ở chân. Các sprite dùng trong game nằm trong `Assets/BreakoutIsle/Art/Environment/Prison/Props/Level01`.
