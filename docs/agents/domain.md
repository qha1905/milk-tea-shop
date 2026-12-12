# Domain Docs

Cách các engineering skill sử dụng tài liệu nghiệp vụ (domain documentation) của repo này khi khám phá codebase.

## Đọc các tài liệu này trước khi khám phá codebase

- **`GLOSSARY.md`** tại thư mục gốc của repo, hoặc
- **`GLOSSARY-MAP.md`** tại thư mục gốc nếu tồn tại: file này trỏ tới từng file `GLOSSARY.md` theo từng ngữ cảnh (context). Đọc các file liên quan tới chủ đề đang làm.
- **`docs/adr/`**: đọc các ADR liên quan đến phần mã nguồn sắp chỉnh sửa. Trong repo đa ngữ cảnh (multi-context), kiểm tra thêm `src/<context>/docs/adr/` cho các quyết định riêng của từng context.

Nếu các file này chưa tồn tại, **hãy tiếp tục một cách im lặng**. Đừng báo thiếu hay đề xuất tạo sẵn từ đầu. Skill `/domain-modeling` (được gọi qua `/grill-with-docs` và `/improve-codebase-architecture`) sẽ tự tạo chúng khi có thuật ngữ hoặc quyết định thực sự cần chốt.

## Cấu trúc thư mục

Repo một ngữ cảnh (single-context — phổ biến nhất):

```
/
├── GLOSSARY.md
├── docs/adr/
│   ├── 0001-event-sourced-orders.md
│   └── 0002-postgres-for-write-model.md
└── src/
```

Repo đa ngữ cảnh (multi-context — khi có `GLOSSARY-MAP.md` ở thư mục gốc):

```
/
├── GLOSSARY-MAP.md
├── docs/adr/                          ← các quyết định cấp toàn hệ thống
└── src/
    ├── ordering/
    │   ├── GLOSSARY.md
    │   └── docs/adr/                  ← các quyết định riêng của context
    └── billing/
        ├── GLOSSARY.md
        └── docs/adr/
```

## Sử dụng đúng thuật ngữ trong glossary

Khi đầu ra của bạn nhắc tới một khái niệm nghiệp vụ (trong tiêu đề issue, đề xuất refactor, giả thuyết debug, tên test), hãy dùng đúng thuật ngữ đã định nghĩa trong `GLOSSARY.md`. Không tự đổi sang các từ đồng nghĩa mà glossary đã tránh dùng.

Nếu khái niệm bạn cần chưa có trong glossary, đó là một tín hiệu: hoặc bạn đang tự đặt ngôn ngữ mà dự án không dùng (hãy cân nhắc lại), hoặc đây là khoảng trống thật sự cần bổ sung (ghi chú lại cho `/domain-modeling`).

## Báo rõ khi mâu thuẫn với ADR

Nếu đề xuất hoặc kết quả của bạn mâu thuẫn với một ADR hiện có, hãy nêu rõ thay vì âm thầm ghi đè:

> _Mâu thuẫn với ADR-0007 (event-sourced orders), nhưng đáng xem xét mở lại vì…_
