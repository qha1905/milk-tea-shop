# Spec: Quán Trà Sữa & Ăn Vặt (Blazor WebAssembly 2D)

Status: ready-for-agent

## Problem Statement

Người chơi muốn có một trò chơi 2D quản lý và bán nước uống kết hợp đồ ăn vặt (chủ đề Quán Trà Sữa & Ăn Vặt) mang phong cách Flat/Cozy, chạy trực tiếp ngay trên trình duyệt web (cả PC chuột lẫn Mobile chạm) bằng C#/.NET mà không cần tải file ảnh hay âm thanh ngoài, vận hành mượt ở 60 FPS, có vòng lặp phục vụ gây nghiện theo từng ngày, hệ thống nâng cấp có chiều sâu và tự động lưu tiến trình.

## Solution

Xây dựng ứng dụng web game **Quán Trà Sữa & Ăn Vặt** bằng **Blazor WebAssembly (.NET 10)** kết hợp **HTML5 Canvas 2D** và **Web Audio API**. Toàn bộ đồ họa được vẽ bằng Procedural 2D Graphics trong hệ tọa độ logic `1280×720` (16:9) căn giữa responsive, truyền lệnh vẽ và sự kiện âm thanh từ C# sang JS theo đúng một batch payload duy nhất mỗi frame ở 60 FPS qua `[JSImport]`/`[JSExport]`. Trò chơi chia thành chu kỳ ngày gồm **Serving Phase** (90 giây phục vụ tối đa 4 **Customer** cùng lúc tại quầy bằng **Drink Station** pha chế theo **Recipe** và **Snack Station** có 2 thiết bị chạy song song) và **Shop Phase** (tổng kết doanh thu, mua **UpgradeItem** mở khóa **MenuItem** mới và cải thiện hiệu suất quán), tự động lưu vào LocalStorage sau mỗi ngày.

## User Stories

1. Là một người chơi, tôi muốn mở trò chơi trực tiếp trên trình duyệt web ở màn hình `Menu` tỷ lệ 16:9 căn giữa, để có thể bắt đầu chơi ngay trên cả máy tính lẫn điện thoại mà không bị cắt méo giao diện.
2. Là một người chơi quay lại sau khi đã chơi trước đó, tôi muốn thấy nút **Tiếp tục** (nếu có dữ liệu lưu trong LocalStorage) bên cạnh nút **Chơi mới**, để tiếp tục vận hành quán từ ngày gần nhất hoặc bắt đầu lại từ đầu.
3. Là một người chơi, tôi muốn thấy thanh HUD rõ ràng ở cạnh trên trong suốt **Serving Phase** gồm Ngày hiện tại, Đồng hồ đếm ngược từ 90 giây, Tiền hiện có (đơn vị `$`), Chỉ số **Reputation** (tối đa 5 Tim) và các nút Pause, **Recipe Book**, Tắt/Bật âm thanh, để luôn nắm bắt tình trạng quán trong nháy mắt.
4. Là một người chơi, tôi muốn các **Customer** tự động bước vào tối đa 4 slot trống tại quầy kèm hiệu ứng di chuyển vào vị trí, để quán có cảm giác sống động và nhộn nhịp.
5. Là một người chơi, tôi muốn nhìn thấy bong bóng **Order** phía trên mỗi **Customer** hiển thị rõ 1 đến 2 **MenuItem** họ gọi cùng biểu tượng/màu sắc dễ phân biệt, để biết ngay cần chế biến món gì.
6. Là một người chơi, tôi muốn nhìn thấy thanh **Patience** của từng **Customer** giảm dần theo thời gian và đổi màu theo 3 mức (Xanh khi ≥ 60%, Vàng khi 30%–59%, Đỏ khi < 30%), để ưu tiên phục vụ khách sắp hết kiên nhẫn trước.
7. Là một người chơi, tôi muốn tại **Drink Station** có thể click chọn nguyên liệu theo 3 cột (Cốt trà, Pha nền, Topping) không bắt buộc đúng thứ tự bấm để ghép vào ly đang chuẩn bị, để thao tác pha chế linh hoạt và có chiều sâu.
8. Là một người chơi, tôi muốn mở **Recipe Book** ngay trong màn hình chơi (và tạm dừng thời gian khi mở bảng tra cứu) để xem công thức nguyên liệu của tất cả **MenuItem** đồ uống đã mở khóa khi quên công thức.
9. Là một người chơi, tôi muốn bấm nút **Xóa ly** tại **Drink Station** để dọn các nguyên liệu vừa chọn nhầm trước khi pha, để không bị kẹt với ly sai công thức.
10. Là một người chơi, tôi muốn bấm nút **Pha/Lắc** tại **Drink Station** để máy pha chạy thanh tiến trình rồi đặt ly thành phẩm lên **Drink Counter**, để cảm nhận rõ nhịp quản lý thời gian.
11. Là một người chơi, tôi muốn nhận thông báo nhắc nhẹ *"Sai công thức!"* kèm âm thanh cảnh báo nhẹ nếu bấm **Pha/Lắc** khi tổ hợp nguyên liệu không khớp **Recipe** nào (mà không bị trừ tiền hay uy tín), để tự sửa lại ngay.
12. Là một người chơi, tôi muốn **Drink Counter** có thể giữ tối đa 2 ly đồ uống đã pha xong (và ngăn máy pha bắt đầu ly mới nếu máy đang bận hoặc **Drink Counter** đã đầy 2/2), để có thể pha sẵn dự phòng khi rảnh tay.
13. Là một người chơi, tôi muốn tại **Snack Station** có hai thiết bị chạy song song là Bếp Chiên (`Cá viên chiên`, `Khoai tây lắc phô mai`) và Quầy Trộn (`Bánh tráng trộn`), mỗi thiết bị chỉ cần 1 click để chạy thanh tiến trình chế biến mà không bị cháy khét, để có trải nghiệm ấm cúng nhưng vẫn nhịp nhàng.
14. Là một người chơi, tôi muốn món ăn vặt sau khi hoàn thành tại **Snack Station** tự động đặt lên **Warming Tray** dùng chung với sức chứa tối đa 3 phần (và không thể bắt đầu chiên/trộn thêm khi **Warming Tray** cùng các món đang nấu đã chạm giới hạn sức chứa 3 phần), để chủ động làm sẵn trước giờ cao điểm.
15. Là một người chơi, tôi muốn có thể chọn một món đã hoàn thành trên **Drink Counter** hoặc **Warming Tray** bằng thao tác click-chọn rồi click vào **Customer**, để phục vụ nhanh bằng chuột hoặc chạm tay.
16. Là một người chơi, tôi muốn cũng có thể kéo-thả trực tiếp món hoàn thành từ **Drink Counter** hoặc **Warming Tray** tới **Customer** (với hình ảnh món đi theo con trỏ/ngón tay), để có cảm giác tương tác trực quan trên cả PC và Mobile.
17. Là một người chơi, tôi muốn có một nút **Thùng rác (Trash)** để hủy món đang chọn hoặc kéo thả vào (khi lỡ làm thừa hoặc đầy khay), để giải phóng chỗ trống trên **Drink Counter** hoặc **Warming Tray**.
18. Là một người chơi, tôi muốn khi giao đúng một món trong **Order** có 2 món thì món đó được đánh dấu hoàn thành (tick xanh) ngay trên bong bóng **Order** và **Customer** tiếp tục chờ món còn lại, để theo dõi chính xác tiến độ từng đơn.
19. Là một người chơi, tôi muốn khi hoàn thành trọn bộ **Order** của một **Customer** thì nhận đủ tiền bán các món cộng thêm **Tip** (+25% tổng giá trị **Order** nếu **Patience** còn ≥ 60%), kèm hiệu ứng chữ bay (`+$...`), âm thanh nhận tiền vui tai và **Customer** rời đi hài lòng, để nhận phản hồi tức thì đầy phấn khích.
20. Là một người chơi, tôi muốn khi giao sai **MenuItem** không nằm trong **Order** của **Customer**, món giao nhầm bị mất, **Customer** lập tức nổi giận bỏ đi kèm âm thanh khách giận và tôi bị trừ 1 Tim **Reputation**, để việc giao chính xác thực sự có trọng lượng.
21. Là một người chơi, tôi muốn khi thanh **Patience** của một **Customer** cạn về 0, **Customer** đó nổi giận bỏ đi kèm âm thanh cảnh báo và tôi bị trừ 1 Tim **Reputation**, để tạo áp lực thời gian liên tục.
22. Là một người chơi, tôi muốn có thể bấm nút **Pause** trên HUD để tạm dừng toàn bộ đồng hồ, máy pha/chiên và thanh **Patience** của khách, sau đó chọn **Tiếp tục** hoặc **Về Menu**, để nghỉ tay bất cứ lúc nào.
23. Là một người chơi, tôi muốn có thể bật/tắt âm thanh (Mute/Unmute) ngay trên HUD để kiểm soát hiệu ứng Web Audio API khi chơi ở nơi công cộng.
24. Là một người chơi, tôi muốn khi đồng hồ 90 giây kết thúc về 0, trò chơi chuyển thẳng sang **Shop Phase** mà không trừ **Reputation** đối với những **Customer** vẫn đang đứng chờ dở, để kết thúc ca gọn gàng và công bằng.
25. Là một người chơi, tôi muốn trong **Shop Phase** nhìn thấy bảng tổng kết ngày gồm Doanh thu ngày (gồm cả tiền **Tip**), Tổng số **Customer** phục vụ thành công, và Số **Customer** bỏ đi, để đánh giá hiệu suất ca làm vừa qua.
26. Là một người chơi, tôi muốn trong **Shop Phase** có thể dùng tiền hiện có mua 5 **UpgradeItem** gồm nâng cấp tốc độ máy lắc trà (tối đa Lv 3), nâng cấp tốc độ bếp chiên & trộn (tối đa Lv 3), nâng cấp Quạt Mát & Nhạc Lo-fi tăng **Patience** (tối đa Lv 3), mở khóa `Matcha Kem Cheese` và mở khóa `Khoai tây lắc phô mai`, để mở rộng thực đơn và đón kịp độ khó ngày sau.
27. Là một người chơi, tôi muốn thấy rõ giá, cấp độ hiện tại/tối đa, trạng thái không đủ tiền hoặc đã tối đa/đã mở khóa cho từng **UpgradeItem**, để đưa ra quyết định đầu tư chính xác.
28. Là một người chơi, tôi muốn khi bấm **Bắt đầu ngày tiếp theo** từ **Shop Phase**, trò chơi tự tăng số ngày, hồi +1 Tim **Reputation** (nếu đang < 5, tối đa 5), tự động lưu tiến trình vào LocalStorage và bắt đầu **Serving Phase** mới với độ khó tăng dần, để cảm nhận rõ sự tiến triển qua từng ngày.
29. Là một người chơi, tôi muốn khi **Reputation** chạm 0 Tim giữa **Serving Phase**, trò chơi chuyển ngay sang màn `GameOver` với hai lựa chọn **Thử lại ngày hiện tại** (khôi phục bản lưu đầu ngày) hoặc **Chơi lại từ đầu** (xóa tiến trình và quay về Ngày 1), để không bị mất trắng toàn bộ công sức nâng cấp nếu muốn thử lại ca khó.

## Implementation Decisions

### Nền tảng & Cấu trúc Solution
- Sử dụng **.NET 10 (`net10.0`)** với ứng dụng **Blazor WebAssembly Standalone** và một project kiểm thử **xUnit** riêng biệt tham chiếu trực tiếp ứng dụng.
- Tổ chức mã nguồn ứng dụng theo đúng 4 nhóm thư mục chức năng (`/Core`, `/Models`, `/Systems`, `/Rendering`) cùng lớp interop JS trong thư mục script tĩnh của ứng dụng.
- Mọi logic cốt lõi trong `/Core`, `/Models`, `/Systems`, `/Rendering` đều là C# thuần không phụ thuộc trực tiếp vào `IJSRuntime` hay DOM, tương tác với thế giới ngoài qua hai interface mỏng: `IRandomSource` (sinh số ngẫu nhiên xác định) và `IStorageAdapter` (đọc/ghi chuỗi JSON lưu tiến trình).

### Kiến trúc Vòng lặp 60 FPS & Batch Rendering (`ADR 0001`, `ADR 0002`)
- Vòng lặp `requestAnimationFrame` chạy bên JS, tính `deltaTime` (giới hạn ngưỡng an toàn tối đa ~`0.1s` để tránh nhảy bước khi chuyển tab trình duyệt) và gọi đồng bộ vào C# đúng một lần mỗi frame thông qua `[JSImport]`/`[JSExport]`.
- Trong một bước khung hình, JS đẩy trạng thái con trỏ/chạm đã chuẩn hóa về hệ tọa độ logic `1280×720` sang C#, C# chạy `Update(deltaTime)` và `Render()`, rồi trả về đúng một batch payload gồm:
  - Danh sách lệnh vẽ Canvas 2D thuần dữ liệu (hình chữ nhật bo góc, hình tròn/cung, đường thẳng, gradient, chữ căn chỉnh, biểu tượng/hình vẽ vector thủ tục cho nhân vật, ly trà sữa, khay ăn vặt, bong bóng **Order**, thanh tiến trình, hiệu ứng chữ bay `FloatingText`).
  - Danh sách sự kiện âm thanh cần phát trong frame đó (`Click`, `ItemReady`, `ServeSuccess`, `CustomerAngry`, `DayComplete`).
- JS chỉ đảm nhiệm: duy trì canvas 16:9 responsive căn giữa màn hình (hỗ trợ `devicePixelRatio` cho hình ảnh sắc nét), quy đổi tọa độ chuột và touch sang không gian `1280×720`, phát lại toàn bộ batch lệnh vẽ trên 2D context, và tổng hợp âm thanh bằng Web Audio API (oscillator + gain envelope, tự mở khóa `AudioContext` sau tương tác đầu tiên, tôn trọng trạng thái Mute).
- Toàn bộ UI (Menu, HUD, quầy phục vụ, Pause modal, **Recipe Book** modal, **Shop Phase**, `GameOver`) đều được vẽ trên Canvas 2D và xử lý tương tác qua danh sách hitbox do `CanvasRenderer` sinh ra trong không gian `1280×720`.

### Thực đơn, Công thức & Trạm Chế Biến
- Danh mục cố định gồm **6 `MenuItem`**:
  - Đồ uống mở sẵn: `Trà sữa trân châu` (`$20`, `Trà Đen` + `Sữa Tươi` + `Trân Châu`), `Trà đào cam sả` (`$22`, `Trà Đào` + `Cam Sả` + `Đào Miếng`).
  - Đồ uống mở khóa: `Matcha Kem Cheese` (`$32`, `Matcha` + `Sữa Tươi` + `Kem Cheese`).
  - Đồ ăn vặt mở sẵn: `Cá viên chiên` (`$18`, Bếp Chiên, gốc `3.0s`), `Bánh tráng trộn` (`$20`, Quầy Trộn, gốc `2.5s`).
  - Đồ ăn vặt mở khóa: `Khoai tây lắc phô mai` (`$30`, Bếp Chiên, gốc `3.2s`).
- **`Drink Station`**:
  - Lưu tổ hợp nguyên liệu đang chọn theo 3 nhóm độc lập (`Base`, `Mix`, `Topping`, chọn không phụ thuộc thứ tự; bấm lại nguyên liệu khác cùng nhóm sẽ thay thế nguyên liệu cũ trong nhóm đó). Các nguyên liệu thuộc món chưa mở khóa (`Matcha`, `Kem Cheese`) bị ẩn hoặc khóa cho đến khi mở khóa `Matcha Kem Cheese`.
  - Khi bấm **Pha/Lắc**: đối chiếu tập 3 nguyên liệu với các **Recipe** đã mở khóa. Nếu không khớp → hiển thị cảnh báo ngắn *"Sai công thức!"* + phát âm thanh `CustomerAngry` nhẹ (hoặc `Click`/error beep) và giữ nguyên lựa chọn để sửa hoặc bấm **Xóa ly**. Nếu khớp, máy đang rảnh và **Drink Counter** < 2 ly → bắt đầu thanh tiến trình (`2.2s * hệ số nâng cấp`). Hoàn tất → đẩy ly thành phẩm lên **Drink Counter** (tối đa 2 ly).
- **`Snack Station`**:
  - Gồm 2 thiết bị chạy song song độc lập: **Bếp Chiên** (chọn `Cá viên chiên` hoặc `Khoai tây lắc phô mai`) và **Quầy Trộn** (chọn `Bánh tráng trộn`).
  - Không có cơ chế cháy khét. Chỉ cho phép bắt đầu chế biến khi thiết bị tương ứng đang rảnh **và** tổng số món trên **Warming Tray** cộng số món đang chế biến dở tại **Snack Station** < 3 (để khi xong luôn có chỗ đặt lên **Warming Tray** tối đa 3 phần).
- **Tương tác giao món & Thùng rác**:
  - Hỗ trợ đồng thời:
    1. Click-chọn một món sẵn sàng trên **Drink Counter** hoặc **Warming Tray** → click tiếp vào **Customer** (hoặc click vào **Thùng rác** để hủy, hoặc click chỗ khác/món khác để đổi lựa chọn).
    2. Nhấn giữ và kéo món trực tiếp thả lên **Customer** hoặc **Thùng rác**.
  - Giao đúng một món còn thiếu trong **Order** của **Customer**: xóa món khỏi khay/quầy, đánh dấu hoàn thành món đó trong **Order**. Nếu đủ toàn bộ **Order**: cộng tiền món + **Tip** (`25%` làm tròn số nguyên gần nhất nếu `PatienceRatio >= 0.60`), sinh `FloatingText` (`+$...`), tăng số khách phục vụ thành công, phát `ServeSuccess` và cho khách rời đi.
  - Giao sai món (không khớp bất kỳ món chưa giao nào trong **Order**): xóa món khỏi khay/quầy, **Customer** rời đi ngay lập tức, tăng số khách bỏ đi, trừ 1 Tim **Reputation**, phát `CustomerAngry`.

### Khách hàng, Độ khó theo Ngày & Nâng cấp
- Tối đa **4 slot `Customer`** tại quầy. Mỗi khách có hoạt ảnh trượt vào vị trí khi xuất hiện.
- **Độ khó theo Ngày `day` (`day >= 1`):**
  - Khoảng cách sinh khách trung bình giảm dần theo ngày: `max(4.5s, 9.0s - (day - 1) * 0.6s)` (khách đầu tiên của ngày xuất hiện nhanh sau ~1.5s để người chơi không phải chờ trống).
  - Tỷ lệ gọi 2 món tăng dần theo ngày: `min(0.65, 0.20 + (day - 1) * 0.08)`.
  - Thời gian **Patience** gốc giảm nhẹ theo ngày trước khi nhân hệ số nâng cấp: `max(20.0s, 30.0s - (day - 1) * 1.2s) * (1 + 0.20 * patienceUpgradeLevel)`.
  - Ngưỡng màu thanh **Patience**: Xanh (`>= 60%`), Vàng (`30% .. <60%`), Đỏ (`< 30%`).
- **Danh mục 5 `UpgradeItem` trong `Shop Phase`:**
  1. `Máy Lắc Trà Cao Cấp`: Lv 0→3, giá `$60 / $110 / $180`, hệ số thời gian pha `1 - 0.15 * level`.
  2. `Bếp Chiên & Trộn Siêu Tốc`: Lv 0→3, giá `$60 / $110 / $180`, hệ số thời gian chế biến ăn vặt `1 - 0.15 * level`.
  3. `Quạt Mát & Nhạc Lo-fi`: Lv 0→3, giá `$70 / $130 / $200`, tăng `+20%/cấp` thời gian **Patience**.
  4. `Mở khóa: Matcha Kem Cheese`: 1 cấp, giá `$100`.
  5. `Mở khóa: Khoai Tây Lắc Phô Mai`: 1 cấp, giá `$100`.
- **Chu kỳ ngày, `Reputation` & Lưu tiến trình (`SaveSystem`):**
  - Bắt đầu run mới: Ngày 1, tiền `$0`, **Reputation** `5/5`, 4 món mở sẵn, các cấp nâng cấp bằng 0.
  - Khi đồng hồ `90s` về `0`: chuyển sang `Shop`, ghi nhận thống kê ngày vừa qua, không trừ Tim cho các khách đang đứng dở, phát `DayComplete`.
  - Khi người chơi hoàn tất mua sắm và bấm sang ngày mới: tăng `Day`, hồi `+1` Tim **Reputation** nếu `< 5`, và tự động tuần tự hóa `SaveData` (JSON gồm `Day`, `Money`, `Reputation`, danh sách cấp độ nâng cấp, danh sách `MenuItem` đã mở khóa, trạng thái `IsMuted`) lưu qua `IStorageAdapter` vào khóa LocalStorage cố định.
  - Khi `Reputation` chạm `0` giữa **Serving Phase**: chuyển sang `GameOver` ngay lập tức. Chọn **Thử lại ngày hiện tại** sẽ nạp lại bản `SaveData` đầu ngày (với `Reputation` tối thiểu là 3 hoặc theo bản save đầu ngày — mặc định lấy đúng trạng thái đã lưu đầu ngày vốn luôn ≥ 1 Tim) để chơi lại ngày đó; chọn **Chơi lại từ đầu** sẽ xóa save và khởi tạo run mới từ Ngày 1.

## Testing Decisions

- **Nguyên tắc viết test tốt:** Chỉ kiểm thử hành vi quan sát được từ bên ngoài qua giao diện công khai, mô phỏng đúng tương tác và luồng thời gian người chơi trải nghiệm; không kiểm thử hàm private, không assert cấu trúc dữ liệu nội bộ dễ vỡ khi refactor, không mock chéo các system bên trong.
- **Seam kiểm thử duy nhất ở mức cao nhất:** Toàn bộ bộ test tự động xUnit nhắm vào **`GameEngine`** bằng cách truyền `InputState` theo tọa độ logic `1280×720`, bước thời gian `Update(deltaTime)` và kiểm tra trạng thái công khai + output batch từ `Render()`, sử dụng `FakeRandomSource` (xác định) và `InMemoryStorageAdapter` ở biên ngoài.
- **Phạm vi kiểm thử qua `GameEngine`:**
  - Chuyển đổi trạng thái `Menu` → `Playing` → `Pause` / `Recipe Book` → `Shop` → `Playing` (ngày mới) và `GameOver` (thử lại ngày / reset run).
  - Ghép nguyên liệu đúng/sai tại **Drink Station**, chạy thanh tiến trình, giới hạn 2 ly trên **Drink Counter**.
  - Chế biến song song Bếp Chiên & Quầy Trộn tại **Snack Station**, giới hạn tổng 3 phần của **Warming Tray** + món đang nấu.
  - Giao món bằng click-chọn và bằng kéo-thả, hủy món bằng Thùng rác, hoàn thành đơn 1 món & 2 món, tính tiền + **Tip** (+25% khi `Patience >= 60%`), sinh `FloatingText` và phát sự kiện âm thanh tương ứng.
  - Xử lý giao sai món và cạn **Patience**: khách bỏ đi, trừ 1 Tim **Reputation**, chạm 0 Tim → `GameOver`.
  - Hết giờ 90 giây chuyển thẳng sang **Shop Phase** không phạt khách đứng dở; tổng kết số liệu đúng; mua các **UpgradeItem** áp dụng ngay vào tốc độ pha/chiên, thời gian **Patience** và mở khóa món mới; tự động lưu và nạp lại tiến trình qua `IStorageAdapter`.
  - Xác nhận batch render commands sinh ra hợp lệ ở mọi trạng thái game.
- **Tiền lệ kiểm thử:** Đây là repo greenfield chưa có test trước đó; bộ test xUnit này sẽ là chuẩn mẫu đầu tiên của repo, xác minh bằng `dotnet test`, `dotnet build` (không lỗi/warning nghiêm trọng) và chạy thử ứng dụng thực tế bằng `dotnet run`.

## Out of Scope

- Không sử dụng ảnh sprite, tileset, font ngoài hay file âm thanh `.mp3`/`.wav` tải từ ngoài (100% Procedural 2D Graphics và Web Audio API tổng hợp).
- Không có backend server, đăng nhập tài khoản, bảng xếp hạng online hay đồng bộ đám mây (chỉ lưu cục bộ trên `LocalStorage`).
- Không có cơ chế cháy khét đồ ăn vặt hoặc cốt truyện hội thoại phức tạp cho từng nhân vật khách hàng.
- Không có đa ngôn ngữ (chỉ giao diện tiếng Việt kèm đơn vị tiền `$`).

## Further Notes

- Toàn bộ từ vựng trong spec tuân theo `GLOSSARY.md` tại thư mục gốc và tôn trọng `ADR 0001` (batch `[JSImport]`/`[JSExport]`) cùng `ADR 0002` (100% UI trên Canvas logic `1280×720`).
- Bước kiểm chứng cuối cùng sau khi triển khai đầy đủ: chạy `dotnet test`, `dotnet build`, khởi chạy `dotnet run` xác nhận ứng dụng phục vụ thành công trên `localhost`, và cung cấp hướng dẫn ngắn gọn để người dùng mở chơi trực tiếp trên trình duyệt.
