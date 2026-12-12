## Agent skills

### Issue tracker

Các issue và spec được theo dõi dưới dạng file markdown cục bộ trong `.scratch/<feature>/`. Xem `docs/agents/issue-tracker.md`.

### Triage labels

Sử dụng 5 nhãn triage chuẩn mặc định (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). Xem `docs/agents/triage-labels.md`.

### Domain docs

Cấu trúc tài liệu một ngữ cảnh (single-context) với `GLOSSARY.md` và `docs/adr/` ở thư mục gốc của repo. Xem `docs/agents/domain.md`.

## Git workflow

- Luôn viết commit message bằng tiếng Việt (giữ tiền tố conventional commit như `feat:`, `fix:`, `docs:`, `chore:`).
- Sau khi hoàn thành mỗi chức năng hoặc ticket (đã qua kiểm tra build/test), luôn `git push` lên remote `origin`.
