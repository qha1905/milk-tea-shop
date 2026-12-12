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
                "Tiệm Chill Nhà Mình",
                640, 328,
                UiFont("700 44px"),
                "#5C3D2E",
                "center",
                "middle"));

            ctx.Draw(RenderCommand.DrawText(
                "Trà sữa • Cà phê • Ăn vặt nóng giòn • Shipper Online & Lofi Chill",
                640, 376,
                UiFont("500 17px"),
                "#8C6249",
                "center",
                "middle"));

            if (ctx.HasValidSave && !string.IsNullOrEmpty(ctx.SaveSummaryText))
            {
                ctx.Draw(RenderCommand.DrawRoundRect(345, 400, 590, 30, 10, "#EDF7EE", "#81C784", 1.5));
                ctx.Draw(RenderCommand.DrawText(
                    ctx.SaveSummaryText,
                    640, 415,
                    UiFont("700 13.5px"),
                    "#2E6B34",
                    "center",
                    "middle"));
            }

            // Huy hiệu báo nhạc nền Lofi không lời ở góc trái trên thẻ Menu
            var track = LofiMusicCatalog.GetTrack(ctx.Session.ActiveMusicTrackId);
            var musicBadgeText = ctx.Session.IsMuted ? "♪ Đã tắt âm" : $"♪ {track.Title}";
            ctx.Draw(RenderCommand.DrawRoundRect(288, 128, 212, 42, 12, "#FAF3EA", "#DEC3A8", 1.5));
            ctx.Draw(RenderCommand.DrawText(musicBadgeText, 394, 149, UiFont("700 13px"), ctx.Session.IsMuted ? "#9E4639" : "#6E4F3D", "center", "middle"));
        }

        RenderMenuMuteButton(ctx);

        if (ctx.HasValidSave)
        {
            RenderPushButton(ctx, ContinueHitbox, "Tiếp tục", GreenMenuButtonStyle);
            RenderPushButton(ctx, NewGameWithContinueHitbox, "Chơi mới", CoralMenuButtonStyle);
        }
        else
        {
            RenderPushButton(ctx, NewGameHitbox, "Chơi mới", GreenMenuButtonStyle);
        }

        RenderPushButton(ctx, MenuTutorialHitbox, "Video hướng dẫn", CreamModalButtonStyle);
    }

    private static void RenderMenuMuteButton(RenderContext ctx)
    {
        ctx.AddHitbox(MenuMuteHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var isMuted = ctx.Session.IsMuted;
        var hovered = ctx.IsHovered(MenuMuteHitbox);
        var fill = isMuted
            ? (hovered ? "#B45546" : "#9E4639")
            : (hovered ? "#7A523E" : "#5C3D2E");
        var stroke = isMuted ? "#F5B7B1" : "#DEC3A8";
        ctx.Draw(RenderCommand.DrawRoundRect(MenuMuteHitbox.X, MenuMuteHitbox.Y, MenuMuteHitbox.Width, MenuMuteHitbox.Height, 12, fill, stroke, 1.6));

        var sx = MenuMuteHitbox.X + 18;
        var sy = MenuMuteHitbox.Y + MenuMuteHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(sx - 5, sy - 4, 7, 8, 2, "#FFF8EE"));
        ctx.Draw(RenderCommand.DrawRoundRect(sx + 1, sy - 7, 6, 14, 2, "#FFF8EE"));
        if (isMuted)
        {
            ctx.Draw(RenderCommand.DrawLine(sx + 9, sy - 6, sx + 16, sy + 6, "#FFD1CC", 2.1));
            ctx.Draw(RenderCommand.DrawLine(sx + 16, sy - 6, sx + 9, sy + 6, "#FFD1CC", 2.1));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawArc(sx + 7, sy, 5.5, -0.4 * Math.PI, 0.4 * Math.PI, "#FFF8EE", 1.7));
            ctx.Draw(RenderCommand.DrawArc(sx + 8, sy, 9.0, -0.38 * Math.PI, 0.38 * Math.PI, "#FFF8EE", 1.7));
        }

        ctx.Draw(RenderCommand.DrawText(
            isMuted ? "Âm: Tắt" : "Âm: Bật",
            MenuMuteHitbox.X + 78,
            sy,
            UiFont("700 13.5px"),
            "#FFF8EE",
            "center",
            "middle"));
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
        for (var i = -3; i < stripeCount + 3; i++)
        {
            var color = (i & 1) == 0 ? primaryColor : secondaryColor;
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
                $"Tiền hiện có: {CurrencyFormatter.FormatVnd(session.Money)}  •  Phục vụ: {session.CustomersServed}  •  Bỏ đi: {session.CustomersLost}",
                640, 320,
                UiFont("600 14.5px"),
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
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.58));
            ctx.Draw(RenderCommand.DrawRoundRect(92, 58, 1096, 606, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(92, 58, 1096, 70, 24, "#F4DFC8", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText("Sổ Công Thức Từng Món (Recipe Book)", 640, 84, UiFont("700 24px"), "#5C3D2E", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Đồ uống: chọn 3 nguyên liệu + Size S (gốc) / M (+4k) / L (+8k) • Ăn vặt: bấm bếp tương ứng • Đang tạm dừng",
                640, 111,
                UiFont("500 13px"),
                "#8C6249",
                "center",
                "middle"));

            // Tiêu đề 2 cột: Đồ uống & Đồ ăn vặt
            ctx.Draw(RenderCommand.DrawRoundRect(118, 140, 512, 32, 10, "#EFE2D3", "#DEC3A8", 1.2));
            ctx.Draw(RenderCommand.DrawText("Công Thức Đồ Uống (Drink Station)", 374, 156, UiFont("700 14px"), "#5C3D2E", "center", "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(650, 140, 512, 32, 10, "#EFE2D3", "#DEC3A8", 1.2));
            ctx.Draw(RenderCommand.DrawText("Công Thức Đồ Ăn Vặt (Snack Station)", 906, 156, UiFont("700 14px"), "#5C3D2E", "center", "middle"));

            var unlockedDrinks = MenuCatalog.DrinkRecipes
                .Where(r => ctx.Session.UnlockedMenuItemIds.Contains(r.MenuItemId))
                .ToList();

            for (var i = 0; i < unlockedDrinks.Count; i++)
            {
                RenderDrinkRecipeBookCard(ctx, i, unlockedDrinks[i]);
            }

            var unlockedSnacks = MenuCatalog.SnackRecipes
                .Where(r => ctx.Session.UnlockedMenuItemIds.Contains(r.MenuItemId))
                .ToList();

            for (var i = 0; i < unlockedSnacks.Count; i++)
            {
                RenderSnackRecipeBookCard(ctx, i, unlockedSnacks[i]);
            }
        }

        RenderPushButton(ctx, CloseRecipeBookHitbox, "Đóng", CoralModalButtonStyle);
    }

    private static void RenderDrinkRecipeBookCard(RenderContext ctx, int index, RecipeDefinition recipe)
    {
        var menu = MenuCatalog.GetMenuItem(recipe.MenuItemId);
        var rowY = 178.0 + index * 80.0;

        ctx.Draw(RenderCommand.DrawRoundRect(118, rowY, 512, 74, 12, "#FAF3EA", "#DEC3A8", 1.5));
        RenderMiniDrinkIcon(ctx, 146, rowY + 38, menu, 0.72);
        ctx.Draw(RenderCommand.DrawText(menu.Name, 174, rowY + 18, UiFont("700 13.5px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(536, rowY + 7, 82, 22, 7, "#EDF7EE", "#81B29A", 1.2));
        ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatVnd(menu.Price), 577, rowY + 18, UiFont("700 12px"), "#4D8B52", "center", "middle"));

        ctx.Draw(RenderCommand.DrawText(
            $"M: {CurrencyFormatter.FormatShortVnd(menu.Price + 4_000)} • L: {CurrencyFormatter.FormatShortVnd(menu.Price + 8_000)}",
            376, rowY + 18, UiFont("600 11px"), "#8C6249", "left", "middle"));

        string[] ingIds = [recipe.BaseIngredientId, recipe.MixIngredientId, recipe.ToppingIngredientId];
        for (var col = 0; col < ingIds.Length; col++)
        {
            var ing = MenuCatalog.GetIngredient(ingIds[col]);
            var pillX = 174.0 + col * 149.0;
            var pillY = rowY + 37.0;
            ctx.Draw(RenderCommand.DrawRoundRect(pillX, pillY, 138, 28, 8, "#FFFDF9", "#D7BEA8", 1.2));
            ctx.Draw(RenderCommand.DrawCircle(pillX + 14, pillY + 14, 6.2, ing.Color, ing.AccentColor, 1.3));
            ctx.Draw(RenderCommand.DrawText(ing.Name, pillX + 26, pillY + 14, UiFont("700 11px"), "#5C3D2E", "left", "middle"));

            if (col < ingIds.Length - 1)
            {
                ctx.Draw(RenderCommand.DrawText("+", pillX + 143.5, pillY + 14, UiFont("700 12px"), "#8C6249", "center", "middle"));
            }
        }
    }

    private static void RenderSnackRecipeBookCard(RenderContext ctx, int index, SnackRecipeDefinition recipe)
    {
        var menu = MenuCatalog.GetMenuItem(recipe.MenuItemId);
        var rowY = 178.0 + index * 80.0;
        var deviceName = recipe.Device == SnackDeviceType.Fryer ? "Bếp Chiên" : "Quầy Trộn";
        var deviceColor = recipe.Device == SnackDeviceType.Fryer ? "#F4B942" : "#7BC47F";

        ctx.Draw(RenderCommand.DrawRoundRect(650, rowY, 512, 74, 12, "#FAF3EA", "#DEC3A8", 1.5));
        RenderMiniSnackIcon(ctx, 682, rowY + 38, menu, 0.72);
        ctx.Draw(RenderCommand.DrawText(menu.Name, 714, rowY + 18, UiFont("700 13.5px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(1068, rowY + 7, 82, 22, 7, "#EDF7EE", "#81B29A", 1.2));
        ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatVnd(menu.Price), 1109, rowY + 18, UiFont("700 12px"), "#4D8B52", "center", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(904, rowY + 8, 76, 20, 6, deviceColor, "#5C3D2E", 1.1));
        ctx.Draw(RenderCommand.DrawText(deviceName, 942, rowY + 18, UiFont("700 10px"), "#3E271D", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText($"{recipe.BaseDurationSeconds:0.0}s", 990, rowY + 18, UiFont("700 11px"), "#8C6249", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(714, rowY + 37, 436, 28, 8, "#FFFDF9", "#D7BEA8", 1.2));
        ctx.Draw(RenderCommand.DrawText($"Thành phần: {recipe.IngredientsSummary}", 726, rowY + 51, UiFont("600 11px"), "#5C3D2E", "left", "middle"));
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
            var session = ctx.Session;
            ctx.Draw(RenderCommand.DrawRoundRect(32, 620, 824, 64, 16, "#FFFDF9", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText(
                $"Cấp quán: Cấp {session.ShopLevel} • Bàn: {session.ActiveCustomerSlotCount}/6 • Thực đơn: {session.UnlockedMenuItemIds.Count}/{MenuCatalog.AllMenuItems.Count} món",
                56, 652,
                UiFont("600 15.5px"),
                "#5C3D2E",
                "left",
                "middle"));
        }

        RenderPushButton(ctx, NextDayHitbox, $"Mở quán Ngày {ctx.Session.Day + 1} (08:00)", NextDayButtonStyle);
    }

    private static void RenderDaySummaryPanel(RenderContext ctx)
    {
        var session = ctx.Session;
        ctx.Draw(RenderCommand.DrawRoundRect(32, 84, 310, 516, 20, "#FFFDF9", "#DEC3A8", 2.5));
        ctx.Draw(RenderCommand.DrawRoundRect(32, 84, 310, 64, 20, "#F4DFC8", "#DEC3A8", 2));
        ctx.Draw(RenderCommand.DrawText($"Đóng quán • Ngày {session.Day}", 187, 116, UiFont("700 21px"), "#5C3D2E", "center", "middle"));

        RenderSummaryStatCard(ctx, 52, 172, "Doanh thu ngày (gồm Tip & App)", CurrencyFormatter.FormatVnd(session.DayRevenue), "#4D8B52", "#EDF7EE");
        var servedValue = session.OnlineOrdersCompleted > 0
            ? $"{session.CustomersServed} ({session.OnlineOrdersCompleted} App)"
            : $"{session.CustomersServed}";
        RenderSummaryStatCard(ctx, 52, 276, "Đơn phục vụ (Tại bàn + Shipper)", servedValue, "#5C3D2E", "#FAF3EA");
        RenderSummaryStatCard(ctx, 52, 380, "Khách / Shipper bỏ đi", $"{session.CustomersLost}", session.CustomersLost > 0 ? "#C0392B" : "#5C3D2E", "#FDF2F0");

        var repHint = session.Reputation < session.MaxReputation
            ? "Mở quán sáng mai: hồi +1 Tim uy tín"
            : $"Cấp quán hiện tại: Cấp {session.ShopLevel}";
        ctx.Draw(RenderCommand.DrawRoundRect(52, 496, 270, 76, 14, "#FFF6E9", "#E5C6A8", 1.5));
        ctx.Draw(RenderCommand.DrawText(repHint, 187, 524, UiFont("700 13.5px"), "#5C3D2E", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(
            $"Tổng đơn đã bán: {session.TotalCustomersServed} (Online: {session.TotalOnlineOrdersCompleted})",
            187, 548, UiFont("500 11.5px"), "#8C6249", "center", "middle"));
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
        var col = index % 3;
        var row = index / 3;
        return (366 + col * 301, 140 + row * 236, 280, 216);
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
            ctx.Draw(RenderCommand.DrawText("Cửa Hàng Nâng Cấp & Mở Rộng Quán", 386, 105, UiFont("700 18px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText($"Tiền hiện có: {CurrencyFormatter.FormatVnd(ctx.Session.Money)}", 1228, 105, UiFont("700 17px"), "#4D8B52", "right", "middle"));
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
        var requiredLevel = UpgradeCatalog.GetRequiredShopLevel(session, upgrade);
        var levelLocked = requiredLevel is not null && session.ShopLevel < requiredLevel.Value;
        var isMaxed = nextPrice is null;
        var canAfford = nextPrice is not null && !levelLocked && session.Money >= nextPrice.Value;

        ctx.Draw(RenderCommand.DrawRoundRect(cardX, cardY, cardW, cardH, 18, "#FFFDF9", isMaxed ? "#81B29A" : "#DEC3A8", 2));
        ctx.Draw(RenderCommand.DrawCircle(cardX + 26, cardY + 30, 11, upgrade.AccentColor, "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawText(upgrade.Name, cardX + 44, cardY + 30, UiFont("700 12.5px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(cardX + 16, cardY + 54, 82, 26, 10, "#FAF3EA", "#DEC3A8", 1.2));
        ctx.Draw(RenderCommand.DrawText($"Cấp {level}/{upgrade.MaxLevel}", cardX + 57, cardY + 67, UiFont("700 12px"), "#8C6249", "center", "middle"));

        if (requiredLevel is not null)
        {
            var reqFill = levelLocked ? "#FDF2F0" : "#EDF7EE";
            var reqColor = levelLocked ? "#C0392B" : "#3B6E4C";
            ctx.Draw(RenderCommand.DrawRoundRect(cardX + 106, cardY + 54, 104, 26, 10, reqFill, reqColor, 1.1));
            ctx.Draw(RenderCommand.DrawText($"Yêu cầu Cấp {requiredLevel}", cardX + 158, cardY + 67, UiFont("700 11px"), reqColor, "center", "middle"));
        }

        ctx.Draw(RenderCommand.DrawText(upgrade.EffectDescription, cardX + 16, cardY + 106, UiFont("500 11.5px"), "#6E4F3D", "left", "middle"));

        var (btnText, btnFill, btnStroke, btnTextColor) = ResolveUpgradeButtonStyle(
            upgrade,
            nextPrice,
            requiredLevel,
            levelLocked,
            canAfford,
            ctx.IsHovered(buttonBox));

        ctx.Draw(RenderCommand.DrawRoundRect(buttonBox.X, buttonBox.Y, buttonBox.Width, buttonBox.Height, 12, btnFill, btnStroke, 1.8));
        ctx.Draw(RenderCommand.DrawText(
            btnText,
            buttonBox.X + buttonBox.Width / 2,
            buttonBox.Y + buttonBox.Height / 2,
            UiFont("700 13px"),
            btnTextColor,
            "center",
            "middle"));
    }

    private static (string Text, string Fill, string Stroke, string TextColor) ResolveUpgradeButtonStyle(
        UpgradeDefinition upgrade,
        int? nextPrice,
        int? requiredLevel,
        bool levelLocked,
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

        if (levelLocked && requiredLevel is not null)
        {
            return (
                $"Cần Cấp {requiredLevel} ({CurrencyFormatter.FormatShortVnd(nextPrice.Value)})",
                "#F5EAE6",
                "#D5B8AF",
                "#A84E37");
        }

        if (canAfford)
        {
            return (
                $"Mua • {CurrencyFormatter.FormatVnd(nextPrice.Value)}",
                hovered ? "#68B66D" : "#7BC47F",
                "#4D8B52",
                "#FFFFFF");
        }

        return (
            $"Chưa đủ ({CurrencyFormatter.FormatVnd(nextPrice.Value)})",
            "#EFE6DC",
            "#C8B8A8",
            "#8C7B6E");
    }
}
