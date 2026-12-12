# 03: Snack Station (Bếp Chiên, Quầy Trộn) & Warming Tray

**What to build:** Mở rộng thực đơn phục vụ sang nhóm đồ ăn vặt mở sẵn (`Cá viên chiên` `$18` thời gian gốc `3.0s`, `Bánh tráng trộn` `$20` thời gian gốc `2.5s`) để **Order** của **Customer** bao gồm cả đồ uống, đồ ăn vặt và đơn hỗn hợp 2 món. Xây dựng **Snack Station** với 2 thiết bị chạy song song độc lập là **Bếp Chiên** và **Quầy Trộn** (thao tác 1-click chạy thanh tiến trình, phong cách Cozy không cháy khét) cùng đổ thành phẩm lên **Warming Tray** dùng chung có sức chứa tối đa 3 phần. Chặn bắt đầu nấu mới nếu tổng số phần trên **Warming Tray** cộng số phần đang chế biến dở đã đạt 3. Tích hợp đầy đủ **Warming Tray** vào luồng click-chọn, kéo-thả giao món cho **Customer** và hủy món vào **Thùng rác**.

**Blocked by:** 02: Khách hàng tại quầy, Drink Station & Cơ chế giao món

**Status:** ready-for-agent

- [ ] **Order** của **Customer** sinh được cả 4 **MenuItem** mở sẵn (2 đồ uống + 2 đồ ăn vặt), bao gồm đơn hỗn hợp 2 món có tick xanh từng món khi giao đúng.
- [ ] **Bếp Chiên** và **Quầy Trộn** tại **Snack Station** có thể chạy thanh tiến trình song song độc lập, không bị cháy khét khi hoàn thành.
- [ ] Món hoàn thành tự động xuất hiện trên **Warming Tray** (tối đa 3 phần dùng chung); không thể khởi động thêm món khi tổng món trên **Warming Tray** + món đang chế biến dở đã bằng `3`.
- [ ] Món trên **Warming Tray** hỗ trợ đầy đủ thao tác click-chọn, kéo-thả giao cho **Customer** (tính tiền, **Tip** và phạt giao sai nhất quán với đồ uống) và hủy vào **Thùng rác** để giải phóng chỗ.
- [ ] Hành vi song song của **Snack Station**, giới hạn 3 chỗ của **Warming Tray** và đơn hỗn hợp 2 món được kiểm chứng qua seam `GameEngine` (`dotnet test` xanh, `dotnet build` sạch).
