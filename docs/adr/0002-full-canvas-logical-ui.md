# Vẽ toàn bộ giao diện trên Canvas 2D theo hệ tọa độ logic 1280×720

Toàn bộ giao diện trò chơi — bao gồm màn Menu, HUD, Pause, Recipe Book, Shop Phase và GameOver — được vẽ hoàn toàn bằng Procedural 2D Graphics trên HTML5 Canvas trong hệ tọa độ logic cố định `1280×720` (tỷ lệ 16:9), thay vì trộn thêm HTML/CSS overlay từ Razor component.

## Considered Options

- **Kết hợp Canvas cho gameplay và Razor HTML/CSS cho Menu/Shop/Modal:** Cho phép tận dụng CSS layout nhưng gây lệch tỷ lệ co giãn giữa DOM và Canvas trên nhiều kích thước màn hình, đồng thời chia đôi luồng xử lý input giữa DOM event và `CanvasRenderer` hitbox.

## Consequences

- `CanvasRenderer` quản lý thống nhất toàn bộ bố cục tọa độ và hitbox click/touch trong không gian `1280×720`, đảm bảo tỷ lệ 16:9 nhất quán trên cả PC và Mobile và giữ trọn luồng kiểm thử UI interaction ở tầng C#.
- `gameInterop.js` chỉ cần tính tỷ lệ scale vừa khung nhìn (letterbox căn giữa) và quy đổi tọa độ chuột/chạm thực tế về tọa độ logic `[0..1280, 0..720]`.
