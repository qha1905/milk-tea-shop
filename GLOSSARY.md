# Quán Trà Sữa & Ăn Vặt

Ngữ cảnh miền cho game mô phỏng quản lý và phục vụ quán trà sữa kết hợp đồ ăn vặt theo từng ngày kinh doanh.

## Language

### Thực đơn & Chế biến

**MenuItem**:
Một món nước uống hoặc đồ ăn vặt có trong thực đơn của quán, mang giá bán và trạng thái mở khóa.
_Avoid_: Product, dish, food

**Recipe**:
Trình tự nguyên liệu xác định cần ghép tại **Drink Station** để tạo ra một **MenuItem** thuộc nhóm đồ uống.
_Avoid_: Formula, blueprint

**Drink Station**:
Khu vực pha chế đồ uống nơi người chơi chọn nguyên liệu theo **Recipe** rồi kích hoạt máy pha chạy thời gian chờ để tạo thành phẩm đặt lên **Drink Counter**.
_Avoid_: Beverage bar, shaker area

**Drink Counter**:
Quầy để thành phẩm đồ uống đã pha xong từ **Drink Station** với sức chứa tối đa 2 ly sẵn sàng giao cho **Customer**.
_Avoid_: Cup tray, drink shelf

**Recipe Book**:
Bảng tra cứu nhanh danh sách **Recipe** của các **MenuItem** đồ uống đã mở khóa, có thể mở ngay trong **Serving Phase**.
_Avoid_: Guide, cheat sheet, manual

**Snack Station**:
Khu vực chế biến đồ ăn vặt gồm hai thiết bị chạy song song (Bếp Chiên và Quầy Trộn) theo thao tác chọn món trực tiếp với thời gian chờ cố định, không bị cháy khét.
_Avoid_: Kitchen, fryer

**Warming Tray**:
Khay chờ dùng chung chứa các phần đồ ăn vặt đã hoàn thành từ **Snack Station** với sức chứa tối đa 3 phần.
_Avoid_: Holding area, plate rack, shelf

### Khách hàng & Phục vụ

**Customer**:
Khách hàng ghé vào một vị trí trống tại quầy trong **Serving Phase**, mang theo một **Order** và thanh **Patience**.
_Avoid_: Client, guest, buyer

**Order**:
Yêu cầu gồm 1 đến 2 **MenuItem** mà một **Customer** cần được phục vụ đầy đủ để thanh toán.
_Avoid_: Ticket, request, cart

**Patience**:
Mức độ kiên nhẫn còn lại của **Customer** giảm dần theo thời gian chờ; khi cạn sẽ khiến **Customer** bỏ đi và làm giảm **Reputation**.
_Avoid_: Timer, mood, tolerance

**Tip**:
Khoản tiền thưởng cộng thêm 25% tổng giá trị **Order** khi người chơi hoàn thành toàn bộ **Order** lúc **Patience** của **Customer** còn từ 60% trở lên.
_Avoid_: Bonus, reward

**Reputation**:
Chỉ số uy tín xuyên suốt lượt chơi (tính bằng Tim, tối đa 5); giảm khi **Customer** bỏ đi vì hết **Patience** hoặc bị giao sai món, và chạm 0 sẽ dẫn tới kết thúc lượt chơi.
_Avoid_: Lives, health, stars

### Chu kỳ ngày & Nâng cấp

**Serving Phase**:
Giai đoạn bán hàng chính kéo dài 90 giây mỗi ngày, nơi **Customer** vào quầy đặt **Order** và người chơi pha chế, giao món.
_Avoid_: Gameplay phase, shift, round

**Shop Phase**:
Giai đoạn cuối ngày hiển thị bảng tổng kết doanh thu và cho phép dùng tiền kiếm được mua **UpgradeItem** trước khi sang ngày tiếp theo.
_Avoid_: Upgrade screen, store, end-of-day menu

**UpgradeItem**:
Hạng mục nâng cấp hoặc mở khóa **MenuItem** mới có thể mua trong **Shop Phase** nhằm cải thiện hiệu suất quán ở các ngày sau.
_Avoid_: Perk, power-up, buff
