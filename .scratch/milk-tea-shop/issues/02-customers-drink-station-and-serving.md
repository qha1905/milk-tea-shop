# 02: Khách hàng tại quầy, Drink Station & Cơ chế giao món

**What to build:** Xây dựng trọn vẹn vòng lặp phục vụ đồ uống trong **Serving Phase**: **Customer** tự động bước vào tối đa 4 slot trống tại quầy kèm hoạt ảnh trượt vào, hiển thị bong bóng **Order** (1–2 món từ 2 **MenuItem** đồ uống mở sẵn là `Trà sữa trân châu` `$20` và `Trà đào cam sả` `$22`) và thanh **Patience** giảm dần theo thời gian (đổi màu Xanh ≥ 60%, Vàng 30%–59%, Đỏ < 30%). Dựng **Drink Station** với 3 cột nguyên liệu mở sẵn (Cốt trà, Pha nền, Topping; chọn không ép thứ tự), nút **Xóa ly**, nút **Pha/Lắc** (nhắc nhẹ *"Sai công thức!"* nếu tổ hợp sai, chạy thanh tiến trình `2.2s` nếu đúng) và **Drink Counter** giữ tối đa 2 ly pha sẵn. Cho phép giao món cho **Customer** bằng cả click-chọn lẫn kéo-thả trực tiếp trên Canvas, kèm nút **Thùng rác** để hủy món làm thừa. Hoàn thành trọn **Order** sẽ cộng tiền + **Tip** (`+25%` khi `Patience >= 60%`) + hiệu ứng chữ bay `+$...`; giao sai món hoặc hết **Patience** khiến **Customer** nổi giận bỏ đi và trừ 1 Tim **Reputation**.

**Blocked by:** 01: Khung Blazor WASM, Canvas 2D 60 FPS & Luồng Menu → Serving Phase

**Status:** ready-for-agent

- [ ] Tối đa 4 **Customer** cùng lúc chiếm các slot tại quầy, có hoạt ảnh đi vào, bong bóng **Order** (1–2 món) và thanh **Patience** đổi màu đúng 3 ngưỡng Xanh/Vàng/Đỏ.
- [ ] **Drink Station** cho phép chọn nguyên liệu theo 3 nhóm không phụ thuộc thứ tự, xóa ly hiện tại, cảnh báo nhẹ *"Sai công thức!"* khi sai **Recipe**, chạy thanh tiến trình pha đúng và đặt thành phẩm lên **Drink Counter** (chặn pha thêm khi máy đang chạy hoặc **Drink Counter** đã đầy 2/2).
- [ ] Người chơi giao được món từ **Drink Counter** cho **Customer** bằng cả click-chọn → click-khách lẫn kéo-thả trực tiếp, và hủy được món vào **Thùng rác**.
- [ ] Với **Order** 2 món, giao đúng món đầu tiên đánh dấu hoàn thành (tick xanh) cho món đó; hoàn thành đủ toàn bộ **Order** mới cộng tiền + **Tip** (+25% làm tròn gần nhất nếu `Patience >= 60%`), sinh `FloatingText` (`+$...`) và cho khách rời đi hài lòng.
- [ ] Giao sai món làm mất món đó, khiến **Customer** rời đi ngay và trừ 1 Tim **Reputation**; cạn **Patience** về `0` cũng khiến **Customer** bỏ đi và trừ 1 Tim **Reputation**.
- [ ] Toàn bộ hành vi được kiểm chứng xác định qua seam `GameEngine` bằng xUnit (`dotnet test` xanh, `dotnet build` sạch).
