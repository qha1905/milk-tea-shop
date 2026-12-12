using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly Hitbox ClearChangeHitbox = new(HitboxIds.ClearChangeButton, 336, 558, 220, 52);
    private static readonly Hitbox ConfirmChangeHitbox = new(HitboxIds.ConfirmChangeButton, 584, 558, 360, 52);

    private sealed record BanknoteVisual(int Denomination, string ShortLabel, string FullLabel, string Fill, string Border, string TextColor);

    private static readonly BanknoteVisual[] BanknoteVisuals =
    [
        new(1_000, "1k", "1.000đ", "#EFE3C2", "#9E8248", "#5C471E"),
        new(2_000, "2k", "2.000đ", "#E5E7EB", "#7C8594", "#374151"),
        new(5_000, "5k", "5.000đ", "#D6E9FA", "#3B75B0", "#1E4B7A"),
        new(10_000, "10k", "10.000đ", "#FCE8C8", "#C9822B", "#7C490F"),
        new(20_000, "20k", "20.000đ", "#D3F0F4", "#2A8A9C", "#165763")
    ];

    private static Hitbox GetCashBillHitbox(int index, int denomination) =>
        new(HitboxIds.CashBill(denomination), 232.0 + index * 166.0, 294.0, 152.0, 174.0);

    private static void RenderCashRegisterOverlay(RenderContext ctx)
    {
        var register = ctx.Session.CashRegister;

        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.64));
            ctx.Draw(RenderCommand.DrawRoundRect(184, 56, 912, 588, 24, "#FFFDF9", "#8C5A3C", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(184, 56, 912, 68, 24, "#5C3D2E", "#5C3D2E", 1));
            ctx.Draw(RenderCommand.DrawText(
                $"Tủ Tiền Thu Ngân • Bàn {register.TableNumber}",
                640, 82,
                UiFont("700 24px"),
                "#FFF8EE",
                "center",
                "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Chọn các tờ tiền trong ngăn kéo để thối đúng số tiền dư cho khách",
                640, 108,
                UiFont("500 13px"),
                "#FDE2B8",
                "center",
                "middle"));

            // 4 ô thông tin hóa đơn & tiền thối
            RenderCashSummaryBox(ctx, 212, 142, 200, 86, "Tổng hóa đơn", CurrencyFormatter.FormatVnd(register.BillTotal), "#5C3D2E", "#FAF3EA");
            RenderCashSummaryBox(ctx, 428, 142, 200, 86, "Khách đưa", CurrencyFormatter.FormatVnd(register.PaidAmount), "#2A6F4E", "#EDF7EE");
            RenderCashSummaryBox(ctx, 644, 142, 200, 86, "Cần thối lại", CurrencyFormatter.FormatVnd(register.ChangeDue), "#C85A32", "#FFF1E6");

            var selectedExact = register.SelectedChangeAmount == register.ChangeDue && register.ChangeDue > 0;
            var selectedOver = register.SelectedChangeAmount > register.ChangeDue;
            var selectedColor = selectedExact ? "#2E7D32" : selectedOver ? "#C0392B" : "#5C3D2E";
            var selectedFill = selectedExact ? "#E8F5E9" : selectedOver ? "#FDECEA" : "#FAF3EA";
            RenderCashSummaryBox(ctx, 860, 142, 208, 86, "Đang chọn thối", CurrencyFormatter.FormatVnd(register.SelectedChangeAmount), selectedColor, selectedFill);

            // Khung ngăn kéo gỗ tủ tiền
            ctx.Draw(RenderCommand.DrawRoundRect(212, 246, 856, 242, 16, "#7A523E", "#4A2E20", 2.5));
            ctx.Draw(RenderCommand.DrawText("NGĂN KÉO TIỀN THỐI (1k • 2k • 5k • 10k • 20k)", 640, 270, UiFont("700 13.5px"), "#FDE2B8", "center", "middle"));
        }

        // 5 ngăn mệnh giá 1k, 2k, 5k, 10k, 20k
        for (var i = 0; i < BanknoteVisuals.Length; i++)
        {
            var visual = BanknoteVisuals[i];
            var box = GetCashBillHitbox(i, visual.Denomination);
            ctx.AddHitbox(box);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var hovered = ctx.IsHovered(box);
            var yOffset = hovered ? -4.0 : 0.0;
            var count = register.SelectedBillCounts.TryGetValue(visual.Denomination, out var c) ? c : 0;

            // Hốc tủ tối phía sau tờ tiền
            ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 12, "#4E3224", "#3A2318", 1.8));

            // Tờ tiền giấy VND stylized bên trong ngăn
            var billX = box.X + 10;
            var billY = box.Y + 12 + yOffset;
            var billW = box.Width - 20;
            var billH = box.Height - 24;
            ctx.Draw(RenderCommand.DrawRoundRect(billX, billY, billW, billH, 10, visual.Fill, visual.Border, hovered ? 3.0 : 2.0));
            ctx.Draw(RenderCommand.DrawRoundRect(billX + 7, billY + 7, billW - 14, billH - 14, 7, null, visual.Border, 1.2, 0.55));
            ctx.Draw(RenderCommand.DrawCircle(billX + billW / 2, billY + billH / 2 - 4, 30, "#FFFFFF", visual.Border, 1.4, 0.65));

            ctx.Draw(RenderCommand.DrawText("VND", billX + billW / 2, billY + 24, UiFont("700 11px"), visual.TextColor, "center", "middle"));
            ctx.Draw(RenderCommand.DrawText(visual.ShortLabel, billX + billW / 2, billY + billH / 2 - 4, UiFont("700 28px"), visual.TextColor, "center", "middle"));
            ctx.Draw(RenderCommand.DrawText(visual.FullLabel, billX + billW / 2, billY + billH - 22, UiFont("700 13px"), visual.TextColor, "center", "middle"));

            if (count > 0)
            {
                ctx.Draw(RenderCommand.DrawCircle(box.X + box.Width - 18, box.Y + 18 + yOffset, 15, "#E07A5F", "#FFFDF9", 2));
                ctx.Draw(RenderCommand.DrawText($"×{count}", box.X + box.Width - 18, box.Y + 19 + yOffset, UiFont("700 12px"), "#FFFFFF", "center", "middle"));
            }
        }

        if (ctx.ShouldDraw)
        {
            var hasError = !string.IsNullOrEmpty(register.FeedbackMessage);
            var bannerText = hasError
                ? register.FeedbackMessage!
                : ctx.Session.GuidedTutorial.IsActive
                    ? $"Hướng dẫn: bấm chọn 20k + 5k + 1k cho đủ {CurrencyFormatter.FormatVnd(register.ChangeDue)} rồi bấm Trả tiền thối!"
                    : "Bấm vào các tờ tiền phía trên để ghép đủ tiền thối cho khách";
            var bannerFill = hasError ? "#FDECEA" : "#FAF3EA";
            var bannerStroke = hasError ? "#E05A47" : "#DEC3A8";
            var bannerTextColor = hasError ? "#C0392B" : "#5C3D2E";

            ctx.Draw(RenderCommand.DrawRoundRect(212, 502, 856, 40, 11, bannerFill, bannerStroke, 1.6));
            ctx.Draw(RenderCommand.DrawText(bannerText, 640, 522, UiFont("700 13.5px"), bannerTextColor, "center", "middle"));
        }

        RenderPushButton(ctx, ClearChangeHitbox, "Xóa lại", CreamModalButtonStyle);
        RenderPushButton(ctx, ConfirmChangeHitbox, "Trả tiền thối", GreenModalButtonStyle);
    }

    private static void RenderCashSummaryBox(
        RenderContext ctx,
        double x,
        double y,
        double width,
        double height,
        string label,
        string value,
        string valueColor,
        string fill)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, width, height, 14, fill, "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawText(label, x + width / 2, y + 25, UiFont("600 13px"), "#8C6249", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(value, x + width / 2, y + 57, UiFont("700 22px"), valueColor, "center", "middle"));
    }
}
