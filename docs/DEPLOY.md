# Hướng Dẫn Đưa Game Lên Web Thật Để Chơi Trên Điện Thoại

Game **Quán Trà Sữa & Ăn Vặt** đã được chuẩn bị sẵn cấu hình **PWA toàn màn hình ngang** (`manifest.webmanifest`, `viewport-fit=cover`, safe-area chống che tai thỏ/Dynamic Island, và tự động xoay ngang trên điện thoại) cùng workflow tự động triển khai **GitHub Pages (HTTPS miễn phí)**.

## Cách 1: GitHub Pages (Khuyên dùng — 1 cú bấm, miễn phí 100%)

Workflow [`.github/workflows/deploy-pages.yml`](../.github/workflows/deploy-pages.yml) đã được cấu hình sẵn để tự chạy `dotnet test`, `dotnet publish -c Release`, tự sửa `<base href>`, tạo `.nojekyll` và `404.html` mỗi khi push lên nhánh `feat/milk-tea-shop` hoặc `main`.

1. Mở repo trên GitHub: `https://github.com/qha1905/milk-tea-shop`
2. Vào **Settings** → **Pages** (thanh bên trái).
3. Ở mục **Build and deployment → Source**, chọn **GitHub Actions**.
4. Vào tab **Actions** → chọn workflow **Deploy Blazor WASM to GitHub Pages** → bấm **Run workflow** (hoặc chờ lần chạy tự động sau push hoàn tất trong ~1–2 phút).
5. Truy cập trực tiếp trên điện thoại qua link HTTPS:
   **`https://qha1905.github.io/milk-tea-shop/`**

## Cách 2: Cloudflare Pages / Netlify / Vercel (Domain gốc `/`)

Nếu muốn deploy lên nền tảng static hosting khác:
- **Build command:** `dotnet publish src/MilkTeaShop.App/MilkTeaShop.App.csproj -c Release -o publish_out`
- **Publish / Output directory:** `publish_out/wwwroot`
- Giữ nguyên `<base href="/" />` (mặc định của `index.html`).

## Mẹo Chơi Toàn Màn Hình Như App Trên Điện Thoại

- **iPhone (Safari):** Mở link web → bấm nút **Chia sẻ (Share)** → chọn **Thêm vào Màn hình chính (Add to Home Screen)**. Khi mở từ biểu tượng ngoài màn hình chính, game chạy toàn màn hình không còn thanh địa chỉ Safari.
- **Android (Chrome):** Mở link web → bấm dấu **⋮** → chọn **Cài đặt ứng dụng / Thêm vào màn hình chính** → tự động khóa chế độ ngang toàn màn hình.
- **Âm thanh & Nhạc có lời:** Chạm 1 lần vào bất kỳ nút nào trên game để trình duyệt điện thoại mở khóa âm thanh; bấm nút **Nhạc quán** trên thanh trên cùng để chuyển giữa **4 bài Nhạc có lời TikTok** và **4 bài Lofi không lời** (chạy mượt cả khi ngoại tuyến).
