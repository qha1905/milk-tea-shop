using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly Hitbox CloseFeedbackHitbox = new(HitboxIds.CloseFeedbackButton, 520, 594, 240, 48);
    private static readonly Hitbox FeedbackScrollUpHitbox = new(HitboxIds.FeedbackScrollUpButton, 1076, 152, 64, 34);
    private static readonly Hitbox FeedbackScrollDownHitbox = new(HitboxIds.FeedbackScrollDownButton, 1076, 540, 64, 34);

    private static void RenderFeedbackOverlay(RenderContext ctx)
    {
        ctx.AddHitbox(FeedbackScrollUpHitbox);
        ctx.AddHitbox(FeedbackScrollDownHitbox);
        RenderPushButton(ctx, CloseFeedbackHitbox, "Đóng góp ý", CoralModalButtonStyle);

        if (!ctx.ShouldDraw)
        {
            return;
        }

        var session = ctx.Session;
        var items = session.CustomerFeedbacks;

        ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.62));
        ctx.Draw(RenderCommand.DrawRoundRect(120, 56, 1040, 608, 24, "#FFFDF9", "#DEC3A8", 3));
        ctx.Draw(RenderCommand.DrawRoundRect(120, 56, 1040, 74, 24, "#4A2C2A", "#2D1B1A", 2));
        ctx.Draw(RenderCommand.DrawText("Góp Ý & Đánh Giá Khách Hàng", 640, 82, UiFont("700 24px"), "#FFF8EE", "center", "middle"));

        var avgRating = items.Count > 0 ? items.Average(f => f.Rating) : 5.0;
        var roastCount = items.Count(f => f.IsAngryRoast);
        var summaryLine = items.Count == 0
            ? "Chưa có đánh giá nào — phục vụ khách nhanh & đúng món để nhận 5★ nhé!"
            : $"Điểm trung bình: {avgRating:0.0} ★  •  Tổng: {items.Count} góp ý  •  Khách chửi/chê: {roastCount}";
        ctx.Draw(RenderCommand.DrawText(summaryLine, 640, 112, UiFont("600 13.5px"), "#FFE0A3", "center", "middle"));

        // Nút cuộn lên/xuống danh sách góp ý
        var upHover = ctx.IsHovered(FeedbackScrollUpHitbox);
        ctx.Draw(RenderCommand.DrawRoundRect(FeedbackScrollUpHitbox.X, FeedbackScrollUpHitbox.Y, FeedbackScrollUpHitbox.Width, FeedbackScrollUpHitbox.Height, 9, upHover ? "#E07A5F" : "#F4DFC8", "#8C5A3C", 1.5));
        ctx.Draw(RenderCommand.DrawText("▲ Lên", FeedbackScrollUpHitbox.X + 32, FeedbackScrollUpHitbox.Y + 17, UiFont("700 12px"), upHover ? "#FFFFFF" : "#5C3D2E", "center", "middle"));

        var downHover = ctx.IsHovered(FeedbackScrollDownHitbox);
        ctx.Draw(RenderCommand.DrawRoundRect(FeedbackScrollDownHitbox.X, FeedbackScrollDownHitbox.Y, FeedbackScrollDownHitbox.Width, FeedbackScrollDownHitbox.Height, 9, downHover ? "#E07A5F" : "#F4DFC8", "#8C5A3C", 1.5));
        ctx.Draw(RenderCommand.DrawText("▼ Xuống", FeedbackScrollDownHitbox.X + 32, FeedbackScrollDownHitbox.Y + 17, UiFont("700 12px"), downHover ? "#FFFFFF" : "#5C3D2E", "center", "middle"));

        if (items.Count == 0)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(220, 220, 840, 220, 18, "#FAF3EA", "#DEC3A8", 1.8));
            ctx.Draw(RenderCommand.DrawText("Sổ góp ý hiện đang trống!", 640, 305, UiFont("700 20px"), "#5C3D2E", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText("Mọi lời khen 5★ hay lời chửi thẳng mặt khi làm sai/chậm sẽ được lưu lại tại đây.", 640, 345, UiFont("500 14.5px"), "#8C6249", "center", "middle"));
            return;
        }

        const int pageSize = 4;
        var maxOffset = Math.Max(0, items.Count - pageSize);
        var offset = Math.Clamp(session.FeedbackScrollOffset, 0, maxOffset);

        for (var i = 0; i < pageSize && offset + i < items.Count; i++)
        {
            var entry = items[offset + i];
            var cardY = 152.0 + i * 105.0;
            var (bg, border, badgeBg, badgeText) = entry.Rating switch
            {
                <= 2 => ("#FFF0EE", "#D94436", "#D94436", "#FFFFFF"),
                3 => ("#FFF8E6", "#E69138", "#E69138", "#FFFFFF"),
                _ => ("#EEF8F0", "#3D8B4D", "#3D8B4D", "#FFFFFF")
            };

            ctx.Draw(RenderCommand.DrawRoundRect(156, cardY, 904, 94, 13, bg, border, 2.0));
            ctx.Draw(RenderCommand.DrawRoundRect(172, cardY + 12, 132, 26, 8, badgeBg));
            var stars = new string('★', entry.Rating) + new string('☆', Math.Max(0, 5 - entry.Rating));
            ctx.Draw(RenderCommand.DrawText(stars, 238, cardY + 25, UiFont("700 13px"), badgeText, "center", "middle"));

            ctx.Draw(RenderCommand.DrawText(
                $"{entry.CustomerName}  •  Ngày {entry.Day} ({entry.TimeClock})  •  Đơn: {entry.OrderSummary}",
                320, cardY + 25,
                UiFont("700 13.5px"),
                entry.IsAngryRoast ? "#9E2A22" : "#3E271D",
                "left",
                "middle"));

            var (line1, line2) = SplitFeedbackLines($"\"{entry.Comment}\"", 78);
            ctx.Draw(RenderCommand.DrawText(line1, 174, cardY + 54, UiFont("600 13.5px"), "#2C1D16", "left", "middle"));
            if (!string.IsNullOrEmpty(line2))
            {
                ctx.Draw(RenderCommand.DrawText(line2, 174, cardY + 75, UiFont("600 13.5px"), "#2C1D16", "left", "middle"));
            }
        }
    }

    private static (string Line1, string Line2) SplitFeedbackLines(string text, int maxCharsPerLine)
    {
        if (text.Length <= maxCharsPerLine)
        {
            return (text, string.Empty);
        }

        var splitAt = text.LastIndexOf(' ', maxCharsPerLine);
        if (splitAt <= 15)
        {
            splitAt = maxCharsPerLine;
        }

        return (text[..splitAt].TrimEnd(), text[splitAt..].TrimStart());
    }
}
