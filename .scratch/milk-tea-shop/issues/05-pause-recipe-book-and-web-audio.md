# 05: Pause, Recipe Book, Nút Mute & Web Audio API

**What to build:** Bổ sung 3 nút tiện ích trên thanh HUD trong **Serving Phase** và hệ thống âm thanh tổng hợp hoàn chỉnh: nút **Pause** mở lớp phủ tạm dừng toàn bộ đồng hồ, **Customer** và thiết bị chế biến (cho chọn **Tiếp tục** hoặc **Về Menu**); nút **Recipe Book** mở bảng tra cứu nhanh công thức của các **MenuItem** đồ uống đã mở khóa đồng thời tạm dừng thời gian chơi cho tới khi đóng; nút **Mute/Unmute** bật tắt âm thanh ngay trên HUD. Hoàn thiện bộ 5 hiệu ứng âm thanh tổng hợp bằng Web Audio API ở lớp JS (`Click`, `ItemReady`, `ServeSuccess`, `CustomerAngry`, `DayComplete`) nhận sự kiện qua batch payload mỗi frame từ C#, tự mở khóa `AudioContext` sau tương tác đầu tiên và im lặng hoàn toàn khi đang Mute.

**Blocked by:** 04: Hết ngày 90s, Shop Phase, 5 UpgradeItem & Độ khó theo ngày

**Status:** ready-for-agent

- [ ] Mở **Pause** đóng băng đồng hồ 90s, thanh **Patience** của **Customer**, tiến độ pha/chiên và sinh khách mới; chọn **Tiếp tục** khôi phục chính xác trạng thái cũ; chọn **Về Menu** quay về màn hình `Menu`.
- [ ] Mở **Recipe Book** tạm dừng thời gian chơi và hiển thị đúng danh sách **Recipe** của các món đồ uống đã mở khóa (2 món ban đầu, và tự động hiển thị thêm `Matcha Kem Cheese` sau khi mở khóa trong Shop); đóng modal tiếp tục chơi bình thường.
- [ ] Nút **Mute/Unmute** trên HUD chuyển đổi trạng thái tắt/bật âm thanh tức thì; khi đang Mute, batch sự kiện âm thanh không phát ra Web Audio (hoặc bị chặn phát ở biên audio).
- [ ] Cả 5 sự kiện âm thanh (`Click`, `ItemReady`, `ServeSuccess`, `CustomerAngry`, `DayComplete`) được phát sinh đúng ngữ cảnh gameplay (bấm nút, món xong, giao trọn đơn nhận tiền, sai công thức/giao sai/hết kiên nhẫn, hết ngày/mua nâng cấp) và lớp JS tổng hợp âm thanh Web Audio không cần file audio ngoài.
- [ ] Hành vi đóng băng khi Pause/**Recipe Book**, nội dung **Recipe Book** theo trạng thái mở khóa, Mute và sự kiện âm thanh phát sinh trong batch được kiểm chứng qua seam `GameEngine` (`dotnet test` xanh, `dotnet build` sạch).
