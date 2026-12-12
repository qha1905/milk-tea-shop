# Dùng [JSImport]/[JSExport] và batch payload đơn mỗi frame cho Canvas & Audio

Để đạt 60 FPS ổn định trong Blazor WebAssembly trên `.NET 10` mà không bị nghẽn cổ chai JS Interop, vòng lặp `requestAnimationFrame` ở JS sẽ gọi đồng bộ vào C# đúng một lần mỗi frame thông qua `[JSImport]`/`[JSExport]`, và C# trả về duy nhất một batch payload chứa toàn bộ lệnh vẽ Canvas 2D cùng các sự kiện Web Audio cần phát trong frame đó.

## Considered Options

- **Gọi `IJSRuntime.InvokeVoidAsync` cho từng lệnh vẽ Canvas:** Quá nhiều lần vượt biên C# ↔ JS và cấp phát `Task` mỗi frame, dễ gây rớt FPS và tăng áp lực GC ở 60 FPS.
- **Render DOM/SVG bằng Razor component:** Phức tạp cho hiệu ứng chuyển động mượt (khách đi vào, chữ bay, thanh tiến trình 60 FPS, drag & drop trên Canvas) và đi ngược yêu cầu HTML5 Canvas 2D.

## Consequences

- `CanvasRenderer` ở C# phải sinh ra danh sách lệnh vẽ thuần dữ liệu (command buffer), giúp tách biệt hoàn toàn logic game và bố cục tọa độ khỏi trình duyệt để kiểm thử bằng xUnit mà không cần DOM.
- Lớp JS (`gameInterop.js`) giữ vai trò mỏng: phát lại batch lệnh vẽ trên 2D context, xử lý resize 16:9, chuẩn hóa tọa độ chuột/touch gửi ngược vào C# và phát âm thanh tổng hợp qua Web Audio API.
