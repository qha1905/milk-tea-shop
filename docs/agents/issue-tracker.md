# Issue tracker: Local Markdown

Các issue và spec của repo này được lưu dưới dạng file markdown trong thư mục `.scratch/`.

## Quy ước

- Mỗi tính năng nằm trong một thư mục riêng: `.scratch/<feature-slug>/`
- File đặc tả (spec) đặt tại `.scratch/<feature-slug>/spec.md`
- Các issue triển khai lưu mỗi ticket một file riêng tại `.scratch/<feature-slug>/issues/<NN>-<slug>.md`, đánh số từ `01` (không gộp chung tất cả ticket vào một file duy nhất)
- Trạng thái triage được ghi bằng dòng `Status:` ở gần đầu mỗi file issue (xem `triage-labels.md` để biết danh sách chuỗi nhãn)
- Các bình luận và lịch sử trao đổi được nối thêm vào cuối file dưới tiêu đề `## Comments`

## Khi một skill yêu cầu "publish to the issue tracker" (đăng lên issue tracker)

Tạo một file mới trong `.scratch/<feature-slug>/` (tự tạo thư mục nếu chưa có).

## Khi một skill yêu cầu "fetch the relevant ticket" (lấy ticket liên quan)

Đọc file tại đường dẫn được tham chiếu. Người dùng thường sẽ cung cấp trực tiếp đường dẫn hoặc số thứ tự của issue.

## Thao tác Wayfinding

Được sử dụng bởi `/wayfinder`. **Map** là một file tổng hợp kèm theo từng file **child ticket** riêng cho mỗi ticket con.

- **Map**: `.scratch/<effort>/map.md` (chứa nội dung Notes / Decisions-so-far / Fog).
- **Child ticket**: `.scratch/<effort>/issues/NN-<slug>.md`, đánh số từ `01`, phần thân chứa câu hỏi cần giải quyết. Dòng `Type:` ghi loại ticket (`research`/`prototype`/`grilling`/`task`); dòng `Status:` ghi trạng thái (`claimed`/`resolved`).
- **Blocking**: dòng `Blocked by: NN, NN` ở gần đầu file. Một ticket được coi là hết bị chặn (unblocked) khi mọi file được liệt kê đều có trạng thái `resolved`.
- **Frontier**: quét thư mục `.scratch/<effort>/issues/` để tìm các file đang mở, không bị chặn và chưa ai nhận (`unclaimed`); ưu tiên file có số thứ tự nhỏ nhất.
- **Claim**: đặt `Status: claimed` và lưu lại trước khi bắt đầu làm việc.
- **Resolve**: nối câu trả lời vào dưới tiêu đề `## Answer`, đặt `Status: resolved`, sau đó thêm một dòng tóm tắt kèm liên kết (context pointer) vào dưới tiêu đề `## Decisions so far` trong `map.md`.
