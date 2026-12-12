using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly PushButtonStyle GreenModalButtonStyle = new("#7BC47F", "#68B66D", "#4D8B52");
    private static readonly PushButtonStyle CoralModalButtonStyle = new("#E07A5F", "#C8644B", "#A84E37");
    private static readonly PushButtonStyle CreamModalButtonStyle = new("#FAF3EA", "#F2E2D0", "#C8A98E", "#5C3D2E");
    private static readonly PushButtonStyle GreenMenuButtonStyle = new("#7BC47F", "#68B66D", "#4D8B52", Radius: 18, ShadowOffset: 5, FontSpec: "700 26px");
    private static readonly PushButtonStyle CoralMenuButtonStyle = new("#E07A5F", "#C8644B", "#A84E37", Radius: 18, ShadowOffset: 5, FontSpec: "700 26px");
    private static readonly PushButtonStyle NextDayButtonStyle = new("#7BC47F", "#68B66D", "#4D8B52", FontSpec: "700 22px");

    private static void RenderMenu(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawGradientRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#FFF6E9", "#F7DFC2"));
            RenderAwning(ctx, 0, 0, GameConstants.LogicalWidth, 68, 16, "#E07A5F", "#FFF8EE");
            ctx.Draw(RenderCommand.DrawRoundRect(270, 114, 740, 492, 28, "#FFFDF9", "#E5C6A8", 3));
            RenderCozyMilkTeaIllustration(ctx, 640, 224);

            ctx.Draw(RenderCommand.DrawText(
                "Quán Trà Sữa & Ăn Vặt",
                640, 334,
                UiFont("700 44px"),
                "#5C3D2E",
                "center",
                "middle"));

            ctx.Draw(RenderCommand.DrawText(
                "Pha trà sữa đúng Size • Chế biến ăn vặt nóng giòn • Phục vụ khách tại bàn",
                640, 386,
                UiFont("500 17.5px"),
                "#8C6249",
                "center",
                "middle"));
        }

        if (ctx.HasValidSave)
        {
            RenderPushButton(ctx, ContinueHitbox, "Tiếp tục", GreenMenuButtonStyle);
            RenderPushButton(ctx, NewGameWithContinueHitbox, "Chơi mới", CoralMenuButtonStyle);
        }
        else
        {
            RenderPushButton(ctx, NewGameHitbox, "Chơi mới", GreenMenuButtonStyle);
        }

        RenderPushButton(ctx, MenuTutorialHitbox, "Hướng dẫn chơi", CreamModalButtonStyle);
    }

    private static void RenderTutorialOverlay(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.60));
            ctx.Draw(RenderCommand.DrawRoundRect(140, 56, 1000, 608, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(140, 56, 1000, 74, 24, "#F4DFC8", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText(
                "Hướng Dẫn Quản Lý Quán Trà Sữa & Ăn Vặt",
                640, 84,
                UiFont("700 25px"),
                "#5C3D2E",
                "center",
                "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Có thể mở lại mục Hướng dẫn bất kỳ lúc nào từ Menu hoặc nút \"Hướng dẫn\" trên thanh trên cùng",
                640, 112,
                UiFont("500 13.5px"),
                "#8C6249",
                "center",
                "middle"));

            RenderTutorialStepCard(
                ctx, 174, 150, 452, 198, "1", "#E07A5F",
                "Đón khách tại quầy & Bảng Order",
                [
                    "• Khách ghé Quầy Thu Ngân đặt món rồi tự di chuyển",
                    "  sang khu vực Bàn 1–4 ngồi chờ phục vụ.",
                    "• Xem Bảng Danh Sách Order bên góc phải để biết",
                    "  thứ tự đơn, số bàn và món nào đã giao xong (✓)."
                ]);

            RenderTutorialStepCard(
                ctx, 654, 150, 452, 198, "2", "#7BC47F",
                "Pha đồ uống & Chọn đúng Size (S / M / L)",
                [
                    "• Chọn đủ 3 nhóm: Cốt trà + Pha nền + Topping",
                    "  (không cần đúng thứ tự), rồi chọn Size S / M / L.",
                    "• Size M (+$4), Size L (+$8). Giao sai size sẽ làm",
                    "  khách giận! Bấm \"Công thức\" nếu quên nguyên liệu."
                ]);

            RenderTutorialStepCard(
                ctx, 174, 366, 452, 198, "3", "#F4B942",
                "Chế biến ăn vặt & Khay Giữ Nóng",
                [
                    "• Bấm 1 lần vào món ở Bếp Chiên hoặc Quầy Trộn.",
                    "• Hai bếp chạy song song và không bao giờ cháy khét!",
                    "• Món xong tự đặt lên Khay Giữ Nóng (tối đa 3 phần).",
                    "• Dùng Thùng rác nếu lỡ làm dư hoặc chọn nhầm."
                ]);

            RenderTutorialStepCard(
                ctx, 654, 366, 452, 198, "4", "#6C9BCF",
                "Giao món tại bàn, Tip +25% & Nâng cấp",
                [
                    "• Click chọn món rồi click Bàn khách, hoặc kéo-thả",
                    "  trực tiếp món tới đúng bàn đang chờ.",
                    "• Hoàn thành đơn khi thanh kiên nhẫn Xanh (≥60%)",
                    "  được thưởng +25% Tip. Hết 90s sẽ mở Cửa Hàng!"
                ]);
        }

        var buttonText = ctx.IsFirstTimeTutorial ? "Bắt đầu chơi!" : "Đã hiểu • Đóng";
        var buttonStyle = ctx.IsFirstTimeTutorial ? GreenModalButtonStyle : CoralModalButtonStyle;
        RenderPushButton(ctx, CloseTutorialHitbox, buttonText, buttonStyle);
    }

    private static void RenderTutorialStepCard(
        RenderContext ctx,
        double x,
        double y,
        double width,
        double height,
        string stepNumber,
        string badgeColor,
        string title,
        string[] lines)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, width, height, 16, "#FAF3EA", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawCircle(x + 28, y + 30, 16, badgeColor, "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawText(stepNumber, x + 28, y + 31, UiFont("700 16px"), "#FFFFFF", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(title, x + 54, y + 31, UiFont("700 16px"), "#5C3D2E", "left", "middle"));
        ctx.Draw(RenderCommand.DrawLine(x + 16, y + 56, x + width - 16, y + 56, "#E6D2BE", 1.2));

        for (var i = 0; i < lines.Length; i++)
        {
            ctx.Draw(RenderCommand.DrawText(
                lines[i],
                x + 20,
                y + 82 + i * 27,
                UiFont("500 13.5px"),
                "#5C3D2E",
                "left",
                "middle"));
        }
    }

    private static void RenderAwning(
        RenderContext ctx,
        double x,
        double y,
        double totalWidth,
        double height,
        int stripeCount,
        string primaryColor,
        string secondaryColor)
    {
        var stripeWidth = totalWidth / stripeCount;
        for (var i = 0; i < stripeCount; i++)
        {
            var color = i % 2 == 0 ? primaryColor : secondaryColor;
            ctx.Draw(RenderCommand.DrawRect(x + i * stripeWidth, y, stripeWidth + 0.5, height, color));
            ctx.Draw(RenderCommand.DrawCircle(x + (i + 0.5) * stripeWidth, y + height, stripeWidth / 2, color));
        }
    }

    private static void RenderCozyMilkTeaIllustration(RenderContext ctx, double cx, double cy)
    {
        ctx.Draw(RenderCommand.DrawCircle(cx, cy, 56, "#FDE8CD", "#E5C6A8", 2));
        ctx.Draw(RenderCommand.DrawLine(cx + 8, cy - 18, cx + 22, cy - 58, "#E07A5F", 7));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 26, cy - 22, 52, 64, 12, "#D9A066", "#5C3D2E", 3));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 29, cy - 30, 58, 16, 8, "#FFFDF9", "#5C3D2E", 2.5));
        ctx.Draw(RenderCommand.DrawCircle(cx - 12, cy + 28, 5, "#4A2C2A"));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy + 31, 5, "#4A2C2A"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 12, cy + 28, 5, "#4A2C2A"));
    }

    private static void RenderPausedOverlay(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.55));
            ctx.Draw(RenderCommand.DrawRoundRect(410, 200, 460, 300, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(410, 200, 460, 74, 24, "#F4DFC8", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText("Tạm dừng", 640, 237, UiFont("700 28px"), "#5C3D2E", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Đồng hồ và khách hàng đang được giữ nguyên",
                640, 298,
                UiFont("500 15px"),
                "#8C6249",
                "center",
                "middle"));
        }

        RenderPushButton(ctx, ResumeHitbox, "Tiếp tục", GreenModalButtonStyle);
        RenderPushButton(ctx, BackToMenuHitbox, "Về Menu", CreamModalButtonStyle);
    }

    private static void RenderGameOverOverlay(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            var session = ctx.Session;
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.62));
            ctx.Draw(RenderCommand.DrawRoundRect(360, 154, 560, 412, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(360, 154, 560, 74, 24, "#FBE4DF", "#E5B4AA", 2));
            ctx.Draw(RenderCommand.DrawText("Hết Uy Tín! (Game Over)", 640, 191, UiFont("700 28px"), "#A83B2E", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText(
                $"Quán tạm đóng cửa tại Ngày {session.Day} vì Reputation chạm 0 Tim",
                640, 258,
                UiFont("600 16px"),
                "#7A523E",
                "center",
                "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(410, 290, 460, 82, 14, "#FAF3EA", "#E5C6A8", 1.5));
            ctx.Draw(RenderCommand.DrawText(
                $"Tiền hiện có: ${session.Money}  •  Phục vụ: {session.CustomersServed}  •  Bỏ đi: {session.CustomersLost}",
                640, 320,
                UiFont("600 15px"),
                "#5C3D2E",
                "center",
                "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Chọn thử lại ngày hiện tại từ bản lưu đầu ngày hoặc chơi lại từ đầu",
                640, 348,
                UiFont("500 13.5px"),
                "#8C6249",
                "center",
                "middle"));
        }

        RenderPushButton(ctx, RetryDayHitbox, "Thử lại ngày hiện tại", GreenModalButtonStyle);
        RenderPushButton(ctx, RestartRunHitbox, "Chơi lại từ đầu", CoralModalButtonStyle);
    }

    private static void RenderRecipeBookOverlay(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.55));
            ctx.Draw(RenderCommand.DrawRoundRect(190, 84, 900, 562, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(190, 84, 900, 72, 24, "#F4DFC8", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText("Sổ Công Thức (Recipe Book)", 640, 110, UiFont("700 24px"), "#5C3D2E", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Size S (giá gốc) • Size M (+$4) • Size L (+$8) • Thời gian chơi đang tạm dừng",
                640, 138,
                UiFont("500 13.5px"),
                "#8C6249",
                "center",
                "middle"));

            var unlockedRecipes = MenuCatalog.DrinkRecipes
                .Where(r => ctx.Session.UnlockedMenuItemIds.Contains(r.MenuItemId))
                .ToList();

            for (var i = 0; i < unlockedRecipes.Count; i++)
            {
                RenderRecipeBookRow(ctx, i, unlockedRecipes[i]);
            }
        }

        RenderPushButton(ctx, CloseRecipeBookHitbox, "Đóng", CoralModalButtonStyle);
    }

    private static void RenderRecipeBookRow(RenderContext ctx, int index, RecipeDefinition recipe)
    {
        var menu = MenuCatalog.GetMenuItem(recipe.MenuItemId);
        var rowY = 174.0 + index * 128.0;

        ctx.Draw(RenderCommand.DrawRoundRect(224, rowY, 832, 114, 16, "#FAF3EA", "#DEC3A8", 1.8));
        RenderMiniDrinkIcon(ctx, 274, rowY + 57, menu, 1.05);
        ctx.Draw(RenderCommand.DrawText(menu.Name, 322, rowY + 38, UiFont("700 18px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(322, rowY + 58, 72, 32, 10, "#EDF7EE", "#81B29A", 1.4));
        ctx.Draw(RenderCommand.DrawText($"${menu.Price}", 358, rowY + 74, UiFont("700 16px"), "#4D8B52", "center", "middle"));

        string[] ingIds = [recipe.BaseIngredientId, recipe.MixIngredientId, recipe.ToppingIngredientId];
        string[] groupLabels = ["Cốt trà", "Pha nền", "Topping"];
        for (var col = 0; col < ingIds.Length; col++)
        {
            var ing = MenuCatalog.GetIngredient(ingIds[col]);
            var pillX = 556.0 + col * 166.0;
            var pillY = rowY + 30.0;
            ctx.Draw(RenderCommand.DrawRoundRect(pillX, pillY, 144, 58, 12, "#FFFDF9", "#D7BEA8", 1.5));
            ctx.Draw(RenderCommand.DrawCircle(pillX + 20, pillY + 30, 9, ing.Color, ing.AccentColor, 1.5));
            ctx.Draw(RenderCommand.DrawText(groupLabels[col], pillX + 36, pillY + 17, UiFont("600 10.5px"), "#8C6249", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText(ing.Name, pillX + 36, pillY + 38, UiFont("700 13px"), "#5C3D2E", "left", "middle"));

            if (col < ingIds.Length - 1)
            {
                ctx.Draw(RenderCommand.DrawText("+", pillX + 155, pillY + 29, UiFont("700 18px"), "#8C6249", "center", "middle"));
            }
        }
    }

    private static void RenderShop(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, GameConstants.LogicalHeight - 64, "#FFF6E9", "#F7DFC2"));
        }

        RenderHud(ctx, showServingButtons: false);

        if (ctx.ShouldDraw)
        {
            RenderDaySummaryPanel(ctx);
        }

        RenderShopUpgrades(ctx);

        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(32, 620, 840, 64, 16, "#FFFDF9", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText(
                $"Thực đơn đang mở: {ctx.Session.UnlockedMenuItemIds.Count}/{MenuCatalog.AllMenuItems.Count} món • Sẵn sàng nâng cấp cho ngày mới",
                60, 652,
                UiFont("600 16px"),
                "#5C3D2E",
                "left",
                "middle"));
        }

        RenderPushButton(ctx, NextDayHitbox, "Bắt đầu ngày tiếp theo", NextDayButtonStyle);
    }

    private static void RenderDaySummaryPanel(RenderContext ctx)
    {
        var session = ctx.Session;
        ctx.Draw(RenderCommand.DrawRoundRect(32, 84, 310, 516, 20, "#FFFDF9", "#DEC3A8", 2.5));
        ctx.Draw(RenderCommand.DrawRoundRect(32, 84, 310, 64, 20, "#F4DFC8", "#DEC3A8", 2));
        ctx.Draw(RenderCommand.DrawText($"Tổng kết Ngày {session.Day}", 187, 116, UiFont("700 22px"), "#5C3D2E", "center", "middle"));

        RenderSummaryStatCard(ctx, 52, 172, "Doanh thu ngày (gồm Tip)", $"${session.DayRevenue}", "#4D8B52", "#EDF7EE");
        RenderSummaryStatCard(ctx, 52, 276, "Khách phục vụ thành công", $"{session.CustomersServed}", "#5C3D2E", "#FAF3EA");
        RenderSummaryStatCard(ctx, 52, 380, "Khách bỏ đi", $"{session.CustomersLost}", session.CustomersLost > 0 ? "#C0392B" : "#5C3D2E", "#FDF2F0");

        var repHint = session.Reputation < session.MaxReputation
            ? "Sang ngày mới: hồi +1 Tim uy tín"
            : "Uy tín đang ở mức tối đa (5/5)";
        ctx.Draw(RenderCommand.DrawRoundRect(52, 496, 270, 76, 14, "#FFF6E9", "#E5C6A8", 1.5));
        ctx.Draw(RenderCommand.DrawText(repHint, 187, 534, UiFont("600 14px"), "#8C6249", "center", "middle"));
    }

    private static void RenderSummaryStatCard(
        RenderContext ctx,
        double x,
        double y,
        string label,
        string value,
        string valueColor,
        string fill)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, 270, 86, 14, fill, "#E5C6A8", 1.5));
        ctx.Draw(RenderCommand.DrawText(label, x + 16, y + 26, UiFont("600 13px"), "#8C6249", "left", "middle"));
        ctx.Draw(RenderCommand.DrawText(value, x + 16, y + 58, UiFont("700 26px"), valueColor, "left", "middle"));
    }

    private static (double X, double Y, double Width, double Height) GetUpgradeCardBounds(int index)
    {
        if (index < 3)
        {
            return (366 + index * 301, 140, 280, 216);
        }

        var secondRowIndex = index - 3;
        return (366 + secondRowIndex * 452, 376, 430, 216);
    }

    private static Hitbox GetUpgradeButtonHitbox(int index, string upgradeId)
    {
        var (cardX, cardY, cardWidth, cardHeight) = GetUpgradeCardBounds(index);
        return new Hitbox(HitboxIds.UpgradeButton(upgradeId), cardX + 16, cardY + cardHeight - 58, cardWidth - 32, 42);
    }

    private static void RenderShopUpgrades(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(366, 84, 882, 42, 14, "#FFFDF9", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText("Cửa Hàng Nâng Cấp & Mở Khóa Thực Đơn", 386, 105, UiFont("700 18px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText($"Tiền hiện có: ${ctx.Session.Money}", 1228, 105, UiFont("700 17px"), "#4D8B52", "right", "middle"));
        }

        for (var i = 0; i < UpgradeCatalog.AllUpgrades.Count; i++)
        {
            RenderUpgradeCard(ctx, i, UpgradeCatalog.AllUpgrades[i]);
        }
    }

    private static void RenderUpgradeCard(RenderContext ctx, int index, UpgradeDefinition upgrade)
    {
        var buttonBox = GetUpgradeButtonHitbox(index, upgrade.Id);
        ctx.AddHitbox(buttonBox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var session = ctx.Session;
        var (cardX, cardY, cardW, cardH) = GetUpgradeCardBounds(index);
        var level = UpgradeCatalog.GetCurrentLevel(session, upgrade);
        var nextPrice = UpgradeCatalog.GetNextPrice(session, upgrade);
        var isMaxed = nextPrice is null;
        var canAfford = nextPrice is not null && session.Money >= nextPrice.Value;

        ctx.Draw(RenderCommand.DrawRoundRect(cardX, cardY, cardW, cardH, 18, "#FFFDF9", isMaxed ? "#81B29A" : "#DEC3A8", 2));
        ctx.Draw(RenderCommand.DrawCircle(cardX + 26, cardY + 30, 11, upgrade.AccentColor, "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawText(upgrade.Name, cardX + 46, cardY + 30, UiFont("700 14px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(cardX + 16, cardY + 54, 88, 26, 10, "#FAF3EA", "#DEC3A8", 1.2));
        ctx.Draw(RenderCommand.DrawText($"Cấp {level}/{upgrade.MaxLevel}", cardX + 60, cardY + 67, UiFont("700 12px"), "#8C6249", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(upgrade.EffectDescription, cardX + 16, cardY + 106, UiFont("500 12px"), "#6E4F3D", "left", "middle"));

        var (btnText, btnFill, btnStroke, btnTextColor) = ResolveUpgradeButtonStyle(
            upgrade,
            nextPrice,
            canAfford,
            ctx.IsHovered(buttonBox));

        ctx.Draw(RenderCommand.DrawRoundRect(buttonBox.X, buttonBox.Y, buttonBox.Width, buttonBox.Height, 12, btnFill, btnStroke, 1.8));
        ctx.Draw(RenderCommand.DrawText(
            btnText,
            buttonBox.X + buttonBox.Width / 2,
            buttonBox.Y + buttonBox.Height / 2,
            UiFont("700 14px"),
            btnTextColor,
            "center",
            "middle"));
    }

    private static (string Text, string Fill, string Stroke, string TextColor) ResolveUpgradeButtonStyle(
        UpgradeDefinition upgrade,
        int? nextPrice,
        bool canAfford,
        bool hovered)
    {
        if (nextPrice is null)
        {
            return (
                upgrade.IsMenuUnlock ? "Đã mở khóa" : "Đã tối đa",
                "#E3EDE4",
                "#81B29A",
                "#3B6E4C");
        }

        if (canAfford)
        {
            return (
                $"Mua • ${nextPrice.Value}",
                hovered ? "#68B66D" : "#7BC47F",
                "#4D8B52",
                "#FFFFFF");
        }

        return (
            $"Không đủ tiền (${nextPrice.Value})",
            "#EFE6DC",
            "#C8B8A8",
            "#8C7B6E");
    }
}
