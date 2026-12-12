# 04: Hết ngày 90s, Shop Phase, 5 UpgradeItem & Độ khó theo ngày

**What to build:** Hoàn thiện chu kỳ ngày kinh doanh: khi đồng hồ 90 giây trong **Serving Phase** đếm về `0`, chuyển thẳng sang **Shop Phase** mà không trừ **Reputation** đối với các **Customer** đang đứng chờ dở. Hiển thị bảng tổng kết cuối ngày gồm Doanh thu ngày (bao gồm **Tip**), Số **Customer** phục vụ thành công và Số **Customer** bỏ đi. Cho phép người chơi dùng tiền hiện có mua trọn bộ 5 **UpgradeItem**: `Máy Lắc Trà Cao Cấp` (Lv 0→3, `$60/$110/$180`, giảm 15%/cấp thời gian pha đồ uống), `Bếp Chiên & Trộn Siêu Tốc` (Lv 0→3, `$60/$110/$180`, giảm 15%/cấp thời gian chế biến ăn vặt), `Quạt Mát & Nhạc Lo-fi` (Lv 0→3, `$70/$130/$200`, tăng +20%/cấp **Patience**), `Mở khóa: Matcha Kem Cheese` (`$100`, mở món `$32` cùng nguyên liệu `Matcha` và `Kem Cheese` tại **Drink Station**), và `Mở khóa: Khoai Tây Lắc Phô Mai` (`$100`, mở món `$30` thời gian `3.2s` trên Bếp Chiên). Khi bấm sang ngày tiếp theo: tăng số ngày, hồi +1 Tim **Reputation** nếu `< 5` (tối đa 5) và áp dụng độ khó tăng dần theo ngày (tốc độ khách vào, tỷ lệ đơn 2 món, **Patience** gốc).

**Blocked by:** 03: Snack Station (Bếp Chiên, Quầy Trộn) & Warming Tray

**Status:** ready-for-agent

- [ ] Hết 90 giây chuyển ngay sang **Shop Phase**, không trừ **Reputation** cho **Customer** đang đứng dở, và hiển thị chính xác doanh thu ngày (kèm **Tip**), số khách phục vụ thành công, số khách bỏ đi.
- [ ] Cửa hàng hiển thị rõ cả 5 **UpgradeItem** với giá, cấp độ hiện tại/tối đa, trạng thái không đủ tiền và trạng thái đã đạt tối đa/đã mở khóa; mua thành công trừ đúng tiền và cập nhật trạng thái ngay.
- [ ] Các nâng cấp tốc độ và **Patience** áp dụng chính xác công thức vào thời gian pha chế, thời gian chiên/trộn và thời gian **Patience** của **Customer** ở ngày tiếp theo.
- [ ] Mở khóa `Matcha Kem Cheese` làm xuất hiện nguyên liệu `Matcha`/`Kem Cheese` tại **Drink Station**, cho phép pha đúng công thức và đưa món vào pool **Order**; mở khóa `Khoai tây lắc phô mai` cho phép chọn chiên trên Bếp Chiên và đưa vào pool **Order**.
- [ ] Bấm **Bắt đầu ngày tiếp theo** tăng `Day`, hồi `+1` Tim **Reputation** nếu `< 5` (tối đa `5`), reset quầy/khay/khách của ca cũ và tăng độ khó (nhịp sinh khách, tỷ lệ đơn 2 món, **Patience** gốc) đúng theo công thức ngày.
- [ ] Toàn bộ luồng chuyển ca, mua 5 **UpgradeItem**, mở khóa món và độ khó theo ngày được kiểm chứng qua seam `GameEngine` (`dotnet test` xanh, `dotnet build` sạch).
