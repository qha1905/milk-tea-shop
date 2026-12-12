# 06: Tự động lưu LocalStorage, GameOver & Kiểm chứng toàn hệ thống

**What to build:** Hoàn thiện vòng đời bền vững và điều kiện kết thúc game: kết nối `SaveSystem` và `IStorageAdapter` với `window.localStorage` thực tế của trình duyệt để tự động lưu tiến trình (`Day`, `Money`, `Reputation`, cấp độ các **UpgradeItem**, danh sách **MenuItem** đã mở khóa, trạng thái Mute) ngay khi rời **Shop Phase** sang ngày mới (và khi bắt đầu Ngày 1). Trên màn hình `Menu`, hiển thị nút **Tiếp tục** khi tồn tại bản lưu hợp lệ bên cạnh nút **Chơi mới**. Khi **Reputation** chạm `0` Tim giữa **Serving Phase**, chuyển ngay sang màn `GameOver` với hai lựa chọn: **Thử lại ngày hiện tại** (khôi phục chính xác bản lưu đầu ngày đó) và **Chơi lại từ đầu** (xóa bản lưu và khởi động lại Ngày 1). Cuối cùng, rà soát không còn code placeholder hay `// TODO`, chạy toàn bộ `dotnet test`, `dotnet build` và kiểm chứng thực tế bằng `dotnet run` phục vụ thành công trên `localhost`.

**Blocked by:** 05: Pause, Recipe Book, Nút Mute & Web Audio API

**Status:** ready-for-agent

- [ ] Tự động lưu `SaveData` dạng JSON vào `LocalStorage` qua `IStorageAdapter` sau mỗi ngày (kết thúc **Shop Phase** sang ngày mới), lưu đủ `Day`, `Money`, `Reputation`, cấp nâng cấp, món mở khóa và trạng thái Mute; xử lý an toàn nếu dữ liệu lưu bị hỏng hoặc không tồn tại.
- [ ] Màn `Menu` hiển thị nút **Tiếp tục** khi có bản lưu hợp lệ và nạp lại đúng toàn bộ tiến trình khi người chơi chọn; chọn **Chơi mới** khởi tạo lại run sạch từ Ngày 1.
- [ ] Khi **Reputation** giảm về `0` trong **Serving Phase**, game chuyển ngay sang trạng thái `GameOver` và dừng ca phục vụ.
- [ ] Tại màn `GameOver`, chọn **Thử lại ngày hiện tại** khôi phục đúng trạng thái đầu ngày đã lưu để chơi lại ca đó; chọn **Chơi lại từ đầu** xóa bản lưu và bắt đầu lại từ Ngày 1 với 5 Tim và `$0`.
- [ ] Toàn bộ kịch bản Save/Load và `GameOver` được kiểm chứng qua seam `GameEngine` với `InMemoryStorageAdapter`; toàn bộ giải pháp không còn `// TODO` hay placeholder, qua sạch `dotnet test`, `dotnet build` và chạy phục vụ thành công trên `localhost` qua `dotnet run`.
