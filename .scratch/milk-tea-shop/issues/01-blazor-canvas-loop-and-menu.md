# 01: Khung Blazor WASM, Canvas 2D 60 FPS & Luồng Menu → Serving Phase

**What to build:** Khởi tạo giải pháp `.NET 10` gồm ứng dụng Blazor WebAssembly Standalone (tổ chức rõ ràng theo 4 khu vực chức năng Core, Models, Systems, Rendering cùng lớp script interop JS) và project kiểm thử xUnit tham chiếu trực tiếp ứng dụng. Dựng vòng lặp `requestAnimationFrame` 60 FPS kết nối đồng bộ một lần mỗi frame qua `[JSImport]`/`[JSExport]` để nhận đầu vào con trỏ/chạm đã chuẩn hóa về tọa độ logic `1280×720` (tỷ lệ 16:9 căn giữa responsive trên PC và Mobile) và phát lại đúng một batch lệnh vẽ Canvas 2D + sự kiện âm thanh. Hiển thị màn hình `Menu` theo phong cách Flat/Cozy với nút **Chơi mới** chuyển sang **Serving Phase** gồm nền quán, quầy hàng và thanh HUD cạnh trên (Ngày 1, đồng hồ đếm ngược 90 giây, Tiền `$0`, chỉ số **Reputation** 5/5 Tim), đồng thời thiết lập seam kiểm thử `GameEngine` đầu tiên (kèm `IRandomSource` và `IStorageAdapter`).

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] Solution `.NET 10` build sạch bằng `dotnet build` và chạy xanh bộ test xUnit đầu tiên bằng `dotnet test` mà không cần trình duyệt.
- [ ] Vòng lặp 60 FPS chạy qua `[JSImport]`/`[JSExport]` với đúng một batch lệnh vẽ Canvas 2D mỗi frame, có giới hạn an toàn cho `deltaTime` khi chuyển tab.
- [ ] Khung Canvas giữ đúng tỷ lệ 16:9 (`1280×720` logic), căn giữa responsive và quy đổi chính xác tọa độ chuột PC lẫn chạm Mobile.
- [ ] Màn `Menu` hiển thị nút **Chơi mới**; click/chạm vào nút chuyển sang **Serving Phase** với Ngày `1`, đồng hồ đếm ngược từ `90s`, Tiền `$0` và **Reputation** `5/5` Tim.
- [ ] Đồng hồ trong **Serving Phase** đếm ngược đều theo `deltaTime`, và batch render commands ở cả hai trạng thái `Menu` và `Playing` được kiểm chứng qua seam `GameEngine`.
