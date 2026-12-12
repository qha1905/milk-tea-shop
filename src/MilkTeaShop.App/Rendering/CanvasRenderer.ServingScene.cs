using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;
using MilkTeaShop.App.Systems;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly IngredientGroup[] IngredientGroups =
        [IngredientGroup.Base, IngredientGroup.Mix, IngredientGroup.Topping];

    private static readonly string[] IngredientGroupTitles = ["Cốt trà / CF", "Pha nền", "Topping / Đá"];

    private sealed record SnackDeviceRenderConfig(
        SnackDeviceType DeviceType,
        string Title,
        string CookingLabel,
        double BoxY,
        string ProgressFill,
        double ButtonY);

    private static readonly SnackDeviceRenderConfig[] SnackDeviceConfigs =
    [
        new(SnackDeviceType.Fryer, "Bếp Chiên", "Đang chiên...", 424, "#F4B942", 456),
        new(SnackDeviceType.Mixer, "Quầy Trộn", "Đang trộn...", 568, "#7BC47F", 600)
    ];

    private static Hitbox GetIngredientHitbox(string ingredientId, int col, int row) =>
        new(HitboxIds.Ingredient(ingredientId), 24.0 + col * 140.0, 434.0 + row * 35.0, 134, 32);

    private static Hitbox GetDrinkSizeHitbox(DrinkSize size, int index) =>
        new(HitboxIds.DrinkSize(size), 70.0 + index * 124.0, 578.0, 120, 40);

    private static Hitbox GetDrinkCounterSlotHitbox(int slotIndex, int capacity) => capacity switch
    {
        3 => new(HitboxIds.DrinkCounterSlot(slotIndex), 448.0 + slotIndex * 60.0, 436, 56, 152),
        4 => new(HitboxIds.DrinkCounterSlot(slotIndex), 448.0 + (slotIndex % 2) * 90.0, 436.0 + (slotIndex / 2) * 78.0, 86, 74),
        _ => new(HitboxIds.DrinkCounterSlot(slotIndex), 448.0 + slotIndex * 90.0, 436, 86, 152)
    };

    private static Hitbox GetSnackButtonHitbox(SnackDeviceRenderConfig config, int index, int snackCount, string menuItemId) => snackCount switch
    {
        >= 3 => new(HitboxIds.SnackButton(menuItemId), 666.0 + index * 100.0, config.ButtonY, 96, 64),
        2 => new(HitboxIds.SnackButton(menuItemId), 668.0 + index * 149.0, config.ButtonY, 145, 64),
        _ => new(HitboxIds.SnackButton(menuItemId), 668.0, config.ButtonY, 200, 64)
    };

    private static Hitbox GetWarmingTraySlotHitbox(int slotIndex, int capacity) => capacity switch
    {
        4 => new(HitboxIds.WarmingTraySlot(slotIndex), 984.0 + slotIndex * 69.0, 436, 65, 152),
        _ => new(HitboxIds.WarmingTraySlot(slotIndex), 984.0 + slotIndex * 92.0, 436, 88, 152)
    };

    private static void RenderPlaying(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            RenderServingBackdrop(ctx);
        }

        RenderCashierCounterAndStaff(ctx);
        RenderOnlineDeliveryZone(ctx);

        if (ctx.ShouldDraw)
        {
            RenderOrderListBoard(ctx);
        }

        RenderHud(ctx, showServingButtons: true);
        RenderCustomers(ctx);
        RenderDrinkStation(ctx);
        RenderSnackStation(ctx);
        RenderGuidedTutorialOverlay(ctx);
        RenderClosingTimeBanner(ctx);

        if (ctx.ShouldDraw)
        {
            RenderFloatingTexts(ctx);
            RenderDraggedItem(ctx);
        }
    }

    private static void RenderServingBackdrop(RenderContext ctx)
    {
        var session = ctx.Session;
        var dayProgress = DayTimeClock.GetDayProgress(session.TimeRemaining);

        // Tường quán và sàn khu ngồi lại chuyển sắc ấm dịu theo thời gian trong ngày
        var wallTop = ResolveIndoorWallTopColor(dayProgress);
        var wallBottom = ResolveIndoorWallBottomColor(dayProgress);
        ctx.Draw(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, 224, wallTop, wallBottom));
        ctx.Draw(RenderCommand.DrawRect(0, 288, GameConstants.LogicalWidth, 64, dayProgress > 0.80 ? "#DFC1A0" : "#EED4B7"));
        ctx.Draw(RenderCommand.DrawLine(0, 288, GameConstants.LogicalWidth, 288, "#D4B391", 2));

        // Cửa sổ kính toàn cảnh với animation mặt trời mọc -> trưa -> hoàng hôn -> đêm trăng sao
        RenderDayNightWindow(ctx, dayProgress, session.ElapsedVisualTime);

        // Trang trí khi nâng cấp Mở rộng quán (cây xanh, dây cờ ấm cúng, biển VIP)
        RenderShopExpansionDecor(ctx, session.ShopExpansionLevel, dayProgress);

        // Đèn trần quán bật sáng lung linh khi trời ngả chiều & tối
        RenderCeilingPendantLamps(ctx, dayProgress);

        // Dải phân tách giữa khu khách & khu bếp/pha chế
        ctx.Draw(RenderCommand.DrawRect(0, 350, GameConstants.LogicalWidth, 16, "#D7A473", "#8C5A3C", 2));
        ctx.Draw(RenderCommand.DrawRect(0, 366, GameConstants.LogicalWidth, 12, "#B87D4B"));
        ctx.Draw(RenderCommand.DrawRect(0, 378, GameConstants.LogicalWidth, 342, "#F3DFC8"));

        // Khung 2 khu vực chế biến phía dưới mở rộng tối đa diện tích để phóng to nút bấm trên điện thoại
        ctx.Draw(RenderCommand.DrawRoundRect(12, 388, 622, 324, 16, "#FFFDF9", "#DEC3A8", 2.4));
        ctx.Draw(RenderCommand.DrawText("Quầy Pha Chế (Drink Station)", 26, 405, UiFont("700 16.5px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(646, 388, 622, 324, 16, "#FFFDF9", "#DEC3A8", 2.4));
        ctx.Draw(RenderCommand.DrawText("Quầy Ăn Vặt & Bếp (Snack Station)", 660, 405, UiFont("700 16.5px"), "#5C3D2E", "left", "middle"));
    }

    private static void RenderDayNightWindow(RenderContext ctx, double dayProgress, double visualTime)
    {
        const double wx = 294.0;
        const double wy = 72.0;
        const double ww = 512.0;
        const double wh = 108.0;

        var (skyTop, skyBottom) = ResolveSkyGradientColors(dayProgress);
        ctx.Draw(RenderCommand.DrawGradientRect(wx, wy, ww, wh, skyTop, skyBottom));

        // Ngôi sao lấp lánh khi về đêm (sau ~17:45)
        if (dayProgress >= 0.75)
        {
            var nightFactor = Math.Clamp((dayProgress - 0.75) / 0.20, 0.0, 1.0);
            (double rx, double ry, double r)[] stars =
            [
                (0.08, 0.22, 1.8), (0.16, 0.42, 1.4), (0.25, 0.18, 2.0), (0.37, 0.30, 1.5),
                (0.49, 0.20, 1.9), (0.61, 0.35, 1.5), (0.72, 0.19, 2.1), (0.84, 0.28, 1.6), (0.93, 0.40, 1.8)
            ];
            for (var i = 0; i < stars.Length; i++)
            {
                var twinkle = 0.45 + 0.55 * Math.Abs(Math.Sin(visualTime * (2.2 + i * 0.35) + i * 1.7));
                ctx.Draw(RenderCommand.DrawCircle(
                    wx + ww * stars[i].rx,
                    wy + wh * stars[i].ry,
                    stars[i].r,
                    "#FFF8D6",
                    alpha: nightFactor * twinkle));
            }
        }

        // Mặt trời mọc (08:00) -> lên cao (13:00) -> lặn dần xuống chân trời (18:50)
        if (dayProgress <= 0.85)
        {
            var sunT = Math.Clamp(dayProgress / 0.85, 0.0, 1.0);
            var sunX = wx + 46.0 + sunT * (ww - 92.0);
            var sunArc = Math.Sin(sunT * Math.PI); // 0 ở chân trời -> 1 giữa trưa
            var sunY = wy + wh - 12.0 - sunArc * 74.0;
            var sunAlpha = sunT > 0.88 ? Math.Clamp((1.0 - sunT) / 0.12, 0.0, 1.0) : 1.0;
            var sunColor = sunT < 0.20 ? "#FFD27D" : sunT < 0.68 ? "#FFF2A6" : "#FF8243";
            var glowColor = sunT < 0.68 ? "#FFEFA8" : "#FF9B54";

            ctx.Draw(RenderCommand.DrawCircle(sunX, sunY, 26.0, glowColor, alpha: 0.26 * sunAlpha));
            ctx.Draw(RenderCommand.DrawCircle(sunX, sunY, 15.0, sunColor, "#FFFDF5", 1.2, sunAlpha));
        }

        // Mặt trăng lưỡi liềm mọc lên khi trời tối (từ 18:15 -> 21:00)
        if (dayProgress >= 0.78)
        {
            var moonT = Math.Clamp((dayProgress - 0.78) / 0.22, 0.0, 1.0);
            var moonX = wx + 70.0 + moonT * 90.0;
            var moonY = wy + 68.0 - moonT * 36.0;
            ctx.Draw(RenderCommand.DrawCircle(moonX, moonY, 22.0, "#FFF3C4", alpha: 0.16 * moonT));
            ctx.Draw(RenderCommand.DrawCircle(moonX, moonY, 13.0, "#FFF4C2", alpha: moonT));
            ctx.Draw(RenderCommand.DrawCircle(moonX + 5.5, moonY - 3.0, 11.0, skyTop, alpha: moonT));
        }

        // Mây trôi nhẹ qua khung cửa sổ
        var cloudAlpha = dayProgress < 0.78 ? 0.80 : Math.Max(0.18, 0.80 - (dayProgress - 0.78) * 2.8);
        var cloudFill = dayProgress is >= 0.66 and <= 0.86 ? "#FFE1C6" : dayProgress > 0.86 ? "#5D6B94" : "#FFFFFF";
        for (var c = 0; c < 3; c++)
        {
            var span = ww - 72.0;
            var drift = (visualTime * (7.0 + c * 2.5) + c * 165.0) % span;
            var cx = wx + 36.0 + drift;
            var cy = wy + 24.0 + (c % 2) * 22.0;
            ctx.Draw(RenderCommand.DrawCircle(cx, cy, 11, cloudFill, alpha: cloudAlpha));
            ctx.Draw(RenderCommand.DrawCircle(cx + 12, cy - 3, 13, cloudFill, alpha: cloudAlpha));
            ctx.Draw(RenderCommand.DrawCircle(cx + 24, cy + 1, 10, cloudFill, alpha: cloudAlpha));
        }

        // Đường chân trời mái phố xa phía đáy cửa sổ
        var skylineColor = dayProgress > 0.80 ? "#1D274A" : dayProgress > 0.65 ? "#B57B6C" : "#B8D8C8";
        ctx.Draw(RenderCommand.DrawRect(wx, wy + wh - 18, ww, 18, skylineColor, alpha: 0.55));
        ctx.Draw(RenderCommand.DrawRect(wx + 24, wy + wh - 30, 52, 12, skylineColor, alpha: 0.55));
        ctx.Draw(RenderCommand.DrawRect(wx + 160, wy + wh - 26, 68, 8, skylineColor, alpha: 0.55));
        ctx.Draw(RenderCommand.DrawRect(wx + 370, wy + wh - 32, 60, 14, skylineColor, alpha: 0.55));

        // Khung gỗ cửa sổ & nan kính chia 3 ô
        ctx.Draw(RenderCommand.DrawRoundRect(wx, wy, ww, wh, 10, null, "#A67C52", 3.5));
        ctx.Draw(RenderCommand.DrawLine(wx + ww / 3.0, wy, wx + ww / 3.0, wy + wh, "#B88C62", 2.5));
        ctx.Draw(RenderCommand.DrawLine(wx + ww * 2.0 / 3.0, wy, wx + ww * 2.0 / 3.0, wy + wh, "#B88C62", 2.5));
        ctx.Draw(RenderCommand.DrawLine(wx, wy + wh * 0.52, wx + ww, wy + wh * 0.52, "#C8A47E", 1.8));
        ctx.Draw(RenderCommand.DrawRoundRect(wx - 6, wy + wh - 2, ww + 12, 8, 4, "#C99B6B", "#8C5A3C", 1.5));
    }

    private static void RenderCeilingPendantLamps(RenderContext ctx, double dayProgress)
    {
        var lampGlow = Math.Clamp((dayProgress - 0.62) / 0.25, 0.0, 1.0);
        double[] lampXs = [370.0, 550.0, 730.0];
        foreach (var lx in lampXs)
        {
            ctx.Draw(RenderCommand.DrawLine(lx, 64, lx, 78, "#5C3D2E", 2));
            if (lampGlow > 0.05)
            {
                ctx.Draw(RenderCommand.DrawCircle(lx, 88, 34, "#FFE599", alpha: 0.22 * lampGlow));
                ctx.Draw(RenderCommand.DrawCircle(lx, 86, 15, "#FFF3B0", alpha: 0.45 * lampGlow));
            }
            ctx.Draw(RenderCommand.DrawArc(lx, 84, 13, Math.PI, Math.PI * 2, "#5C3D2E", 1.5, "#C98D5B"));
            ctx.Draw(RenderCommand.DrawCircle(lx, 85, 4.5, lampGlow > 0.1 ? "#FFF6B8" : "#EFE6DC", "#8C6249", 1));
        }
    }

    private static void RenderShopExpansionDecor(RenderContext ctx, int expansionLevel, double dayProgress)
    {
        if (expansionLevel >= 1)
        {
            // Chậu cây xanh cozy hai bên khu bàn khi mở rộng Cấp 1+
            RenderPottedPlant(ctx, 266, 266);
            RenderPottedPlant(ctx, 804, 266);
        }

        if (expansionLevel >= 2)
        {
            // Biển hiệu ấm cúng trên tường khi mở rộng tối đa Cấp 2 (6 bàn)
            var signFill = dayProgress > 0.75 ? "#3E271D" : "#7A523E";
            ctx.Draw(RenderCommand.DrawRoundRect(478, 190, 144, 22, 8, signFill, "#F4B942", 1.6));
            ctx.Draw(RenderCommand.DrawText("★ QUÁN MỞ RỘNG ★", 550, 201, UiFont("700 10px"), "#FFE8A3", "center", "middle"));
        }
    }

    private static void RenderPottedPlant(RenderContext ctx, double cx, double baseY)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 10, baseY, 20, 20, 5, "#C97A57", "#7C4D2B", 1.3));
        ctx.Draw(RenderCommand.DrawCircle(cx - 6, baseY - 6, 8, "#68B66D", "#3E7B43", 1.2));
        ctx.Draw(RenderCommand.DrawCircle(cx + 6, baseY - 7, 8, "#7BC47F", "#3E7B43", 1.2));
        ctx.Draw(RenderCommand.DrawCircle(cx, baseY - 14, 9, "#81C784", "#3E7B43", 1.2));
    }

    private static (string Top, string Bottom) ResolveSkyGradientColors(double p)
    {
        if (p < 0.30)
        {
            var t = p / 0.30;
            return (LerpHexColor("#F8B195", "#6EC6FF", t), LerpHexColor("#FFE2B8", "#D2F1FF", t));
        }
        if (p < 0.62)
        {
            var t = (p - 0.30) / 0.32;
            return (LerpHexColor("#6EC6FF", "#84C5F4", t), LerpHexColor("#D2F1FF", "#FFE4B5", t));
        }
        if (p < 0.80)
        {
            var t = (p - 0.62) / 0.18;
            return (LerpHexColor("#84C5F4", "#F47C5D", t), LerpHexColor("#FFE4B5", "#FFD17A", t));
        }
        if (p < 0.92)
        {
            var t = (p - 0.80) / 0.12;
            return (LerpHexColor("#F47C5D", "#232B54", t), LerpHexColor("#FFD17A", "#6A4E77", t));
        }
        {
            var t = Math.Clamp((p - 0.92) / 0.08, 0.0, 1.0);
            return (LerpHexColor("#232B54", "#101733", t), LerpHexColor("#6A4E77", "#24305E", t));
        }
    }

    private static string ResolveIndoorWallTopColor(double p) =>
        p < 0.65 ? "#FFF8EE" : p < 0.84 ? LerpHexColor("#FFF8EE", "#FBE4CC", (p - 0.65) / 0.19) : LerpHexColor("#FBE4CC", "#E6D2BE", (p - 0.84) / 0.16);

    private static string ResolveIndoorWallBottomColor(double p) =>
        p < 0.65 ? "#F9EAD8" : p < 0.84 ? LerpHexColor("#F9EAD8", "#F2D1B3", (p - 0.65) / 0.19) : LerpHexColor("#F2D1B3", "#D8BEAA", (p - 0.84) / 0.16);

    private static string LerpHexColor(string fromHex, string toHex, double t)
    {
        var clamped = Math.Clamp(t, 0.0, 1.0);
        var (r1, g1, b1) = ParseHexColor(fromHex);
        var (r2, g2, b2) = ParseHexColor(toHex);
        var r = (int)Math.Round(r1 + (r2 - r1) * clamped);
        var g = (int)Math.Round(g1 + (g2 - g1) * clamped);
        var b = (int)Math.Round(b1 + (b2 - b1) * clamped);
        return $"#{r:X2}{g:X2}{b:X2}";
    }

    private static (int R, int G, int B) ParseHexColor(string hex)
    {
        var span = hex.AsSpan(hex.StartsWith('#') ? 1 : 0);
        var r = Convert.ToInt32(span[..2].ToString(), 16);
        var g = Convert.ToInt32(span.Slice(2, 2).ToString(), 16);
        var b = Convert.ToInt32(span.Slice(4, 2).ToString(), 16);
        return (r, g, b);
    }

    private static void RenderClosingTimeBanner(RenderContext ctx)
    {
        var session = ctx.Session;
        if (!session.IsClosingTime || session.GuidedTutorial.IsActive)
        {
            return;
        }

        ctx.AddHitbox(CloseShopHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var pulse = 0.5 + 0.5 * Math.Sin(session.ElapsedVisualTime * 6.0);
        ctx.Draw(RenderCommand.DrawRoundRect(24, 348, 1232, 38, 10, "#24305E", "#F4B942", 2.2));
        ctx.Draw(RenderCommand.DrawRoundRect(34, 353, 86, 28, 7, "#F4B942"));
        ctx.Draw(RenderCommand.DrawText("21:00", 77, 367, UiFont("700 13px"), "#2B1B14", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(
            "Đã đến giờ đóng quán! Phục vụ nốt khách đang ngồi hoặc bấm Đóng quán để tổng kết & nâng cấp.",
            132, 367,
            UiFont("700 13px"),
            "#FFF8EE",
            "left",
            "middle"));

        var hover = ctx.IsHovered(CloseShopHitbox);
        var btnFill = hover ? "#E86A4A" : pulse > 0.5 ? "#E07A5F" : "#D46B50";
        ctx.Draw(RenderCommand.DrawRoundRect(CloseShopHitbox.X, CloseShopHitbox.Y, CloseShopHitbox.Width, CloseShopHitbox.Height, 8, btnFill, "#FFF3C4", 1.8));
        ctx.Draw(RenderCommand.DrawText(
            "Đóng quán & Tổng kết →",
            CloseShopHitbox.X + CloseShopHitbox.Width / 2,
            CloseShopHitbox.Y + CloseShopHitbox.Height / 2,
            UiFont("700 13px"),
            "#FFFFFF",
            "center",
            "middle"));
    }

    private static void RenderCashierCounterAndStaff(RenderContext ctx)
    {
        var session = ctx.Session;
        var hasUnconfirmedAtCashier = session.CustomerSlots.Any(c =>
            c is { Phase: CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter, OrderConfirmed: false });

        if (hasUnconfirmedAtCashier)
        {
            ctx.AddHitbox(ConfirmOrderHitbox);
        }

        if (!ctx.ShouldDraw)
        {
            return;
        }

        var hasCustomerAtCashier = session.HasCustomerAtCashier;
        var idleBob = Math.Sin(session.ElapsedVisualTime * (hasCustomerAtCashier ? 8.0 : 2.5)) * (hasCustomerAtCashier ? 2.5 : 1.0);

        // Vách & biển hiệu Quầy Thu Ngân
        ctx.Draw(RenderCommand.DrawRoundRect(12, 74, 234, 272, 16, "#FDF4E7", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawRoundRect(20, 82, 134, 28, 9, "#5C3D2E", "#C8A98E", 1.8));
        ctx.Draw(RenderCommand.DrawText("QUẦY THU NGÂN", 87, 96, UiFont("700 11.5px"), "#FFF8EE", "center", "middle"));

        // Thảm đón khách đứng gọi món bên phải quầy thu ngân
        ctx.Draw(RenderCommand.DrawRoundRect(166, 308, 72, 22, 8, "#E5B49A", "#C48A6D", 1.4));
        ctx.Draw(RenderCommand.DrawText("Order", 202, 319, UiFont("700 10.5px"), "#5C3D2E", "center", "middle"));

        // Model Nhân viên Thu Ngân đứng sau quầy POS
        var cx = 82.0;
        var cy = 224.0 + idleBob;

        // Thân áo sơ mi kem + tạp dề nâu
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 28, cy + 12, 56, 48, 16, "#FFFDF9", "#5C3D2E", 1.8));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 21, cy + 20, 42, 40, 10, "#9C6644", "#5C3D2E", 1.6));
        ctx.Draw(RenderCommand.DrawLine(cx - 12, cy + 12, cx - 12, cy + 22, "#9C6644", 3));
        ctx.Draw(RenderCommand.DrawLine(cx + 12, cy + 12, cx + 12, cy + 22, "#9C6644", 3));
        // Biểu tượng ly trà sữa nhỏ trên tạp dề
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 6, cy + 32, 12, 14, 3, "#FDE2B8", "#5C3D2E", 1.2));

        // Cánh tay vẫy nhẹ khi đón khách gọi món
        var waveY = hasCustomerAtCashier ? cy + 8 + Math.Sin(session.ElapsedVisualTime * 12.0) * 5.0 : cy + 28;
        ctx.Draw(RenderCommand.DrawCircle(cx + 31, waveY, 7, "#FDE2C8", "#5C3D2E", 1.6));

        // Đầu, tóc & mũ nhân viên thu ngân
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 12, 24, "#4A2C2A"));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 8, 21, "#FDE2C8", "#5C3D2E", 1.8));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 13, 21, Math.PI, Math.PI * 2, null, 0, "#4A2C2A"));
        // Mũ lưỡi trai cozy
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 19, 22, Math.PI, Math.PI * 2, "#5C3D2E", 1.5, "#E07A5F"));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 10, cy - 22, 34, 7, 3.5, "#C8644B", "#5C3D2E", 1.4));

        // Mắt, má hồng & nụ cười
        ctx.Draw(RenderCommand.DrawCircle(cx - 7, cy - 8, 2.4, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 7, cy - 8, 2.4, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx - 12, cy - 3, 3.2, "#F6A6A6", alpha: 0.65));
        ctx.Draw(RenderCommand.DrawCircle(cx + 12, cy - 3, 3.2, "#F6A6A6", alpha: 0.65));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 2, hasCustomerAtCashier ? 7.5 : 6, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 1.8));

        // Mặt quầy thu ngân & máy tính tiền POS đặt phía trước nhân viên
        ctx.Draw(RenderCommand.DrawRoundRect(18, 266, 140, 74, 10, "#C98D5B", "#7C4D2B", 2));
        ctx.Draw(RenderCommand.DrawRect(18, 266, 140, 14, "#DFAC7C", "#7C4D2B", 1.6));
        // Máy POS
        ctx.Draw(RenderCommand.DrawRoundRect(106, 238, 40, 28, 5, "#5C3D2E", "#3E271D", 1.6));
        ctx.Draw(RenderCommand.DrawRoundRect(111, 243, 30, 18, 3, hasUnconfirmedAtCashier ? "#FFF3B0" : "#A8E6CF"));
        ctx.Draw(RenderCommand.DrawRoundRect(120, 264, 12, 6, 2, "#3E271D"));
        // Hộp menu/ống hút mini trên quầy
        ctx.Draw(RenderCommand.DrawRoundRect(28, 246, 22, 20, 4, "#FFFDF9", "#8C5A3C", 1.4));
        ctx.Draw(RenderCommand.DrawLine(35, 246, 33, 236, "#E07A5F", 2.5));
        ctx.Draw(RenderCommand.DrawLine(43, 246, 45, 237, "#7BC47F", 2.5));

        if (hasUnconfirmedAtCashier)
        {
            // Nút "Xác nhận đơn" nổi bật để nhân viên bấm nhận order rồi khách mới về bàn
            var pulse = 0.5 + 0.5 * Math.Sin(session.ElapsedVisualTime * 7.0);
            var hovered = ctx.IsHovered(ConfirmOrderHitbox);
            var fill = hovered ? "#68B66D" : pulse > 0.5 ? "#4D8B52" : "#3E7B43";
            ctx.Draw(RenderCommand.DrawRoundRect(
                ConfirmOrderHitbox.X,
                ConfirmOrderHitbox.Y + 2,
                ConfirmOrderHitbox.Width,
                ConfirmOrderHitbox.Height,
                9,
                "#2B5930"));
            ctx.Draw(RenderCommand.DrawRoundRect(
                ConfirmOrderHitbox.X,
                ConfirmOrderHitbox.Y,
                ConfirmOrderHitbox.Width,
                ConfirmOrderHitbox.Height,
                9,
                fill,
                "#FFF8EE",
                2.0));
            ctx.Draw(RenderCommand.DrawText(
                "✓ Xác nhận đơn",
                ConfirmOrderHitbox.X + ConfirmOrderHitbox.Width / 2.0,
                ConfirmOrderHitbox.Y + ConfirmOrderHitbox.Height / 2.0,
                UiFont("700 13.5px"),
                "#FFFFFF",
                "center",
                "middle"));
        }
        else
        {
            // Bảng tên nhân viên thu ngân trên thân quầy khi chưa có khách chờ xác nhận
            ctx.Draw(RenderCommand.DrawRoundRect(34, 294, 108, 28, 8, "#FFF8EE", "#8C5A3C", 1.4));
            ctx.Draw(RenderCommand.DrawText(
                "Thu ngân",
                88, 308,
                UiFont("700 12px"),
                "#5C3D2E",
                "center",
                "middle"));
        }
    }

    private static void RenderOrderListBoard(RenderContext ctx)
    {
        var session = ctx.Session;
        var queue = session.GetActiveOrderQueue();
        var maxOrders = session.ActiveCustomerSlotCount;

        // Bảng danh sách Order tại bàn cho nhân viên làm (x = 1012..1268)
        ctx.Draw(RenderCommand.DrawRoundRect(1012, 72, 256, 272, 16, "#FFFDF9", "#8C5A3C", 2.2));
        ctx.Draw(RenderCommand.DrawRoundRect(1012, 72, 256, 36, 14, "#5C3D2E", "#5C3D2E", 1));
        ctx.Draw(RenderCommand.DrawText("DANH SÁCH ORDER", 1024, 90, UiFont("700 13px"), "#FFF8EE", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(1210, 79, 48, 22, 8, "#7A523E", "#DEC3A8", 1.2));
        ctx.Draw(RenderCommand.DrawText($"{queue.Count}/{maxOrders}", 1234, 90, UiFont("700 11.5px"), "#FDE2B8", "center", "middle"));

        if (queue.Count == 0)
        {
            ctx.Draw(RenderCommand.DrawText("Chưa có đơn tại bàn...", 1140, 212, UiFont("600 13.5px"), "#B2967D", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText("Khách gọi món sẽ hiện tại đây", 1140, 236, UiFont("500 11px"), "#C4AA92", "center", "middle"));
            return;
        }

        var compact = queue.Count > 4;
        var rowStep = queue.Count >= 6 ? 37.5 : compact ? 44.5 : 56.0;
        var rowHeight = queue.Count >= 6 ? 34.0 : compact ? 40.0 : 50.0;

        for (var i = 0; i < queue.Count && i < maxOrders; i++)
        {
            var customer = queue[i];
            var rowY = 113.0 + i * rowStep;
            var statusColor = customer.PatienceLevel switch
            {
                PatienceLevel.Green => "#4CAF50",
                PatienceLevel.Yellow => "#F4B942",
                _ => "#E05A47"
            };

            ctx.Draw(RenderCommand.DrawRoundRect(1020, rowY, 240, rowHeight, 9, "#FAF3EA", "#DEC3A8", 1.3));
            ctx.Draw(RenderCommand.DrawRoundRect(1020, rowY, 7, rowHeight, 4, statusColor));

            var phaseText = customer.Phase switch
            {
                CustomerPhase.EnteringCounter => "Vào quầy",
                CustomerPhase.OrderingAtCounter => customer.OrderConfirmed ? "Đã nhận" : "Xác nhận?",
                CustomerPhase.WalkingToTable => "Ra bàn",
                CustomerPhase.WaitingToPay => "Tính tiền!",
                _ => "Chờ món"
            };
            var needsHighlightBadge = customer.IsWaitingToPay || customer.IsWaitingOrderConfirmation;
            var phaseColor = customer.Phase switch
            {
                CustomerPhase.WaitingToPay => "#C85A32",
                CustomerPhase.OrderingAtCounter when !customer.OrderConfirmed => "#C85A32",
                CustomerPhase.SeatedWaiting => "#4D8B52",
                _ => "#B86B35"
            };

            var titleY = compact ? rowY + 11.5 : rowY + 15.0;
            var itemY = compact ? rowY + rowHeight - 9.5 : rowY + 35.0;
            var badgeH = compact ? 15.0 : 18.0;
            var badgeY = compact ? rowY + 4.0 : rowY + 6.0;

            ctx.Draw(RenderCommand.DrawText($"#{customer.OrderSequence} • Bàn {customer.TableNumber}", 1034, titleY, UiFont(compact ? "700 10.5px" : "700 11.5px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawRoundRect(1188, badgeY, 66, badgeH, 6, needsHighlightBadge ? "#FFF1E6" : "#FFF8EE", needsHighlightBadge ? "#E69138" : "#DEC3A8", 1));
            ctx.Draw(RenderCommand.DrawText(phaseText, 1221, badgeY + badgeH / 2, UiFont("700 9.5px"), phaseColor, "center", "middle"));

            var itemSummary = customer.IsWaitingToPay
                ? $"Đưa {CurrencyFormatter.FormatShortVnd(customer.PaidAmount)} • {(customer.ChangeDue > 0 ? $"Thối {CurrencyFormatter.FormatShortVnd(customer.ChangeDue)}" : "Vừa đủ")}"
                : FormatOrderSummaryLine(customer.Order);
            ctx.Draw(RenderCommand.DrawText(itemSummary, 1034, itemY, UiFont(compact ? "600 10px" : "600 11px"), customer.IsWaitingToPay ? "#A84E37" : "#6E4F3D", "left", "middle"));
        }
    }

    private static string FormatOrderSummaryLine(CustomerOrder order)
    {
        var parts = new string[order.Items.Count];
        for (var i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            var shortName = MenuCatalog.GetShortItemName(item.MenuItemId);
            var sizeSuffix = item.DrinkSize is { } s ? $" [{MenuCatalog.GetDrinkSizeCode(s)}]" : string.Empty;
            var doneMark = item.IsCompleted ? " ✓" : string.Empty;
            parts[i] = $"{shortName}{sizeSuffix}{doneMark}";
        }

        return string.Join(" + ", parts);
    }

    private static void RenderHud(RenderContext ctx, bool showServingButtons)
    {
        if (ctx.ShouldDraw)
        {
            var session = ctx.Session;
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, 64, "#5C3D2E"));
            ctx.Draw(RenderCommand.DrawLine(0, 64, GameConstants.LogicalWidth, 64, "#3E271D", 2));

            // Ngày & Cấp quán
            ctx.Draw(RenderCommand.DrawRoundRect(14, 8, 114, 48, 12, "#7A523E"));
            ctx.Draw(RenderCommand.DrawText($"Ngày {session.Day}", 71, 22, UiFont("700 15px"), "#FFF8EE", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText($"Cấp {session.ShopLevel}", 71, 42, UiFont("700 12px"), "#FFE0A3", "center", "middle"));

            // Đồng hồ trong ngày: 08:00 -> 21:00
            var clockText = DayTimeClock.FormatClock(session.TimeRemaining);
            var dayProgress = DayTimeClock.GetDayProgress(session.TimeRemaining);
            var timerFill = session.IsClosingTime
                ? "#24305E"
                : dayProgress >= 0.80
                    ? "#B85D43"
                    : "#7A523E";
            ctx.Draw(RenderCommand.DrawRoundRect(134, 8, 98, 48, 12, timerFill, session.IsClosingTime ? "#F4B942" : null, session.IsClosingTime ? 1.6 : 0));
            // Biểu tượng Mặt trời / Mặt trăng mini trên đồng hồ
            var iconX = 152.0;
            var iconY = 32.0;
            if (dayProgress < 0.78)
            {
                ctx.Draw(RenderCommand.DrawCircle(iconX, iconY, 6.5, dayProgress > 0.62 ? "#FF9F43" : "#FFE066"));
            }
            else
            {
                ctx.Draw(RenderCommand.DrawCircle(iconX, iconY, 6.5, "#FFF4C2"));
                ctx.Draw(RenderCommand.DrawCircle(iconX + 3.0, iconY - 1.5, 5.5, timerFill));
            }
            ctx.Draw(RenderCommand.DrawText(clockText, 194, 32, UiFont("700 18px"), "#FFF8EE", "center", "middle"));

            // Tiền VND
            ctx.Draw(RenderCommand.DrawRoundRect(238, 8, 146, 48, 12, "#4D8B52"));
            ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatVnd(session.Money), 311, 32, UiFont("700 17.5px"), "#FFFFFF", "center", "middle"));

            // Uy tín 5 Tim
            ctx.Draw(RenderCommand.DrawRoundRect(390, 8, 218, 48, 12, "#7A523E"));
            for (var i = 0; i < session.MaxReputation; i++)
            {
                var heartFill = i < session.Reputation ? "#FF6B6B" : "#4A3125";
                ctx.Draw(RenderCommand.DrawHeart(411 + i * 29, 32, 10.2, heartFill, "#FFF8EE", 1.2));
            }

            ctx.Draw(RenderCommand.DrawText(
                $"{session.Reputation}/{session.MaxReputation}",
                578, 32,
                UiFont("700 16px"),
                "#FFF8EE",
                "center",
                "middle"));
        }

        RenderHudMusicButton(ctx);
        RenderHudMuteButton(ctx);
        if (!showServingButtons)
        {
            return;
        }

        RenderHudTutorialButton(ctx);
        RenderHudRecipeBookButton(ctx);
        RenderHudPauseButton(ctx);
    }

    private static void RenderHudMusicButton(RenderContext ctx)
    {
        ctx.AddHitbox(HudMusicHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var session = ctx.Session;
        var active = session.IsMusicPlaying && !session.IsMuted;
        var hovered = ctx.IsHovered(HudMusicHitbox);
        var fill = active
            ? (hovered ? "#6B8E6E" : "#587B5B")
            : (hovered ? "#9C6D54" : "#8A5E47");
        var midY = HudMusicHitbox.Y + HudMusicHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(HudMusicHitbox.X, HudMusicHitbox.Y, HudMusicHitbox.Width, HudMusicHitbox.Height, 12, fill, active ? "#C8E6C9" : "#DEC3A8", 1.5));
        ctx.Draw(RenderCommand.DrawCircle(HudMusicHitbox.X + 20, midY, 10.0, active ? "#FFE8A3" : "#FFF8EE", "#3E271D", 1.3));
        ctx.Draw(RenderCommand.DrawText("♪", HudMusicHitbox.X + 20, midY + 1, UiFont("700 13.5px"), "#5C3D2E", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText("Nhạc quán", HudMusicHitbox.X + 76, midY, UiFont("700 13.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderHudTutorialButton(RenderContext ctx)
    {
        ctx.AddHitbox(HudTutorialHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var fill = ctx.IsHovered(HudTutorialHitbox) ? "#9C6D54" : "#8A5E47";
        var midY = HudTutorialHitbox.Y + HudTutorialHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(HudTutorialHitbox.X, HudTutorialHitbox.Y, HudTutorialHitbox.Width, HudTutorialHitbox.Height, 12, fill, "#DEC3A8", 1.5));
        ctx.Draw(RenderCommand.DrawCircle(HudTutorialHitbox.X + 20, midY, 10.0, "#FFF8EE", "#3E271D", 1.4));
        ctx.Draw(RenderCommand.DrawText("?", HudTutorialHitbox.X + 20, midY + 1, UiFont("700 13.5px"), "#5C3D2E", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText("Hướng dẫn", HudTutorialHitbox.X + 76, midY, UiFont("700 13.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderHudRecipeBookButton(RenderContext ctx)
    {
        ctx.AddHitbox(RecipeBookHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var fill = ctx.IsHovered(RecipeBookHitbox) ? "#9C6D54" : "#8A5E47";
        var midY = RecipeBookHitbox.Y + RecipeBookHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(RecipeBookHitbox.X, RecipeBookHitbox.Y, RecipeBookHitbox.Width, RecipeBookHitbox.Height, 12, fill, "#DEC3A8", 1.5));

        var iconX = RecipeBookHitbox.X + 12;
        var iconY = midY - 9;
        ctx.Draw(RenderCommand.DrawRoundRect(iconX, iconY, 15, 18, 3, "#FFF8EE", "#3E271D", 1.4));
        ctx.Draw(RenderCommand.DrawLine(iconX + 5, iconY + 2, iconX + 5, iconY + 16, "#E07A5F", 1.6));
        ctx.Draw(RenderCommand.DrawLine(iconX + 8, iconY + 6, iconX + 12, iconY + 6, "#8C6249", 1.3));
        ctx.Draw(RenderCommand.DrawLine(iconX + 8, iconY + 10, iconX + 12, iconY + 10, "#8C6249", 1.3));
        ctx.Draw(RenderCommand.DrawText("Công thức", RecipeBookHitbox.X + 76, midY, UiFont("700 13.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderHudMuteButton(RenderContext ctx)
    {
        ctx.AddHitbox(MuteHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var isMuted = ctx.Session.IsMuted;
        var hovered = ctx.IsHovered(MuteHitbox);
        var fill = isMuted
            ? (hovered ? "#B45546" : "#9E4639")
            : (hovered ? "#9C6D54" : "#8A5E47");
        var stroke = isMuted ? "#F5B7B1" : "#DEC3A8";
        var sy = MuteHitbox.Y + MuteHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(MuteHitbox.X, MuteHitbox.Y, MuteHitbox.Width, MuteHitbox.Height, 12, fill, stroke, 1.5));

        var sx = MuteHitbox.X + 16;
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

        ctx.Draw(RenderCommand.DrawText(isMuted ? "Âm: Tắt" : "Âm: Bật", MuteHitbox.X + 77, sy, UiFont("700 13.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderHudPauseButton(RenderContext ctx)
    {
        ctx.AddHitbox(PauseHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var fill = ctx.IsHovered(PauseHitbox) ? "#9C6D54" : "#8A5E47";
        var midY = PauseHitbox.Y + PauseHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(PauseHitbox.X, PauseHitbox.Y, PauseHitbox.Width, PauseHitbox.Height, 12, fill, "#DEC3A8", 1.5));

        var px = PauseHitbox.X + 15;
        var py = midY - 7;
        ctx.Draw(RenderCommand.DrawRoundRect(px, py, 4, 14, 1.5, "#FFF8EE"));
        ctx.Draw(RenderCommand.DrawRoundRect(px + 7, py, 4, 14, 1.5, "#FFF8EE"));
        ctx.Draw(RenderCommand.DrawText("Tạm dừng", PauseHitbox.X + 79, midY, UiFont("700 13.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderDrinkStation(RenderContext ctx)
    {
        RenderIngredientColumns(ctx);
        RenderDrinkSizeSelector(ctx);
        if (ctx.ShouldDraw)
        {
            RenderMixingCupPreview(ctx, 24, 626, 148, 76, ctx.Session.DrinkStation);
        }
        RenderBrewControls(ctx);
        RenderDrinkCounterSlots(ctx);
        RenderTrashBin(ctx);
    }

    private static void RenderIngredientColumns(RenderContext ctx)
    {
        var station = ctx.Session.DrinkStation;
        for (var col = 0; col < IngredientGroups.Length; col++)
        {
            if (ctx.ShouldDraw)
            {
                var colX = 24.0 + col * 140.0;
                ctx.Draw(RenderCommand.DrawText(IngredientGroupTitles[col], colX + 67, 423, UiFont("700 12.5px"), "#8C6249", "center", "middle"));
            }

            var items = MenuCatalog.GetIngredientsForGroup(IngredientGroups[col], ctx.Session.UnlockedMenuItemIds);
            for (var row = 0; row < items.Count; row++)
            {
                var ing = items[row];
                var box = GetIngredientHitbox(ing.Id, col, row);
                ctx.AddHitbox(box);
                if (!ctx.ShouldDraw)
                {
                    continue;
                }

                var isSelected = ing.Group switch
                {
                    IngredientGroup.Base => station.SelectedBaseId == ing.Id,
                    IngredientGroup.Mix => station.SelectedMixId == ing.Id,
                    IngredientGroup.Topping => station.SelectedToppingId == ing.Id,
                    _ => false
                };

                var isHovered = ctx.IsHovered(box);
                var fill = isSelected ? "#FDE2B8" : isHovered ? "#FAF0E4" : "#FFF8EE";
                var stroke = isSelected ? "#E07A5F" : "#D7BEA8";
                ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 9, fill, stroke, isSelected ? 2.4 : 1.5));
                ctx.Draw(RenderCommand.DrawCircle(box.X + 15, box.Y + box.Height / 2, 7.0, ing.Color, ing.AccentColor, 1.5));
                ctx.Draw(RenderCommand.DrawText(ing.Name, box.X + 28, box.Y + box.Height / 2, UiFont("700 12.5px"), "#5C3D2E", "left", "middle"));
            }
        }
    }

    private static void RenderDrinkSizeSelector(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText("Size:", 24, 598, UiFont("700 14px"), "#8C6249", "left", "middle"));
        }

        var selectedSize = ctx.Session.DrinkStation.SelectedSize;
        for (var i = 0; i < MenuCatalog.AllDrinkSizes.Count; i++)
        {
            var size = MenuCatalog.AllDrinkSizes[i];
            var box = GetDrinkSizeHitbox(size, i);
            ctx.AddHitbox(box);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var isSelected = selectedSize == size;
            var isHovered = ctx.IsHovered(box);
            var fill = isSelected ? "#FDE2B8" : isHovered ? "#FAF0E4" : "#FFF8EE";
            var stroke = isSelected ? "#E07A5F" : "#D7BEA8";
            ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 10, fill, stroke, isSelected ? 2.5 : 1.6));

            var surcharge = MenuCatalog.GetDrinkSizeSurcharge(size);
            var code = MenuCatalog.GetDrinkSizeCode(size);
            var label = surcharge > 0 ? $"{code} (+{CurrencyFormatter.FormatShortVnd(surcharge)})" : $"{code} (Nhỏ)";
            ctx.Draw(RenderCommand.DrawText(label, box.X + box.Width / 2, box.Y + box.Height / 2, UiFont("700 13.5px"), isSelected ? "#A83B2E" : "#5C3D2E", "center", "middle"));
        }
    }

    private static void RenderMixingCupPreview(
        RenderContext ctx,
        double x,
        double y,
        double width,
        double height,
        DrinkStationState station)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, width, height, 12, "#FAF3EA", "#DEC3A8", 1.5));
        ctx.Draw(RenderCommand.DrawText("Ly đang chọn", x + 10, y + 14, UiFont("700 11.5px"), "#8C6249", "left", "middle"));
        RenderDrinkSizeBadge(ctx, x + width - 17, y + 14, station.SelectedSize, radius: 10);

        string?[] selectedIds = [station.SelectedBaseId, station.SelectedMixId, station.SelectedToppingId];
        string[] slotLabels = ["Cốt", "Nền", "Top"];
        for (var i = 0; i < 3; i++)
        {
            var cx = x + 28 + i * 46;
            var cy = y + 44;
            if (selectedIds[i] is { } id)
            {
                var ing = MenuCatalog.GetIngredient(id);
                ctx.Draw(RenderCommand.DrawCircle(cx, cy, 13.0, ing.Color, ing.AccentColor, 2));
            }
            else
            {
                ctx.Draw(RenderCommand.DrawCircle(cx, cy, 13.0, "#EFE4D8", "#D7BEA8", 1.5));
            }
            ctx.Draw(RenderCommand.DrawText(slotLabels[i], cx, y + 66, UiFont("600 10px"), "#8C6249", "center", "middle"));
        }
    }

    private static void RenderBrewControls(RenderContext ctx)
    {
        ctx.AddHitbox(ClearDrinkHitbox);
        ctx.AddHitbox(BrewDrinkHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var station = ctx.Session.DrinkStation;
        var clearHover = ctx.IsHovered(ClearDrinkHitbox);
        ctx.Draw(RenderCommand.DrawRoundRect(ClearDrinkHitbox.X, ClearDrinkHitbox.Y, ClearDrinkHitbox.Width, ClearDrinkHitbox.Height, 11, clearHover ? "#F4DDD6" : "#FCEAE4", "#D98A7C", 1.9));
        ctx.Draw(RenderCommand.DrawText("Xóa ly", ClearDrinkHitbox.X + ClearDrinkHitbox.Width / 2, ClearDrinkHitbox.Y + ClearDrinkHitbox.Height / 2, UiFont("700 15px"), "#9E3B2E", "center", "middle"));

        var brewDisabled = station.IsBrewing || station.DrinkCounterCount >= ctx.Session.DrinkCounterCapacity;
        var brewHover = !brewDisabled && ctx.IsHovered(BrewDrinkHitbox);
        var brewFill = brewDisabled ? "#D8CFC6" : brewHover ? "#68B66D" : "#7BC47F";
        var brewStroke = brewDisabled ? "#A89B8E" : "#4D8B52";
        ctx.Draw(RenderCommand.DrawRoundRect(BrewDrinkHitbox.X, BrewDrinkHitbox.Y, BrewDrinkHitbox.Width, BrewDrinkHitbox.Height, 11, brewFill, brewStroke, 2.2));
        ctx.Draw(RenderCommand.DrawText("Pha/Lắc", BrewDrinkHitbox.X + BrewDrinkHitbox.Width / 2, BrewDrinkHitbox.Y + BrewDrinkHitbox.Height / 2, UiFont("700 16px"), "#FFFFFF", "center", "middle"));

        if (station.IsBrewing)
        {
            var sizeText = station.BrewingDrinkSize is { } bs ? $"Đang lắc ({MenuCatalog.GetDrinkSizeCode(bs)})..." : "Đang lắc...";
            RenderProgressBar(ctx, 180, 680, 258, 22, station.BrewProgress, "#7BC47F", label: sizeText, labelFontSpec: "700 11.5px");
        }
        else if (!string.IsNullOrEmpty(station.WarningMessage))
        {
            ctx.Draw(RenderCommand.DrawRoundRect(180, 680, 258, 22, 8, "#FDECEA", "#E05A47", 1.5));
            ctx.Draw(RenderCommand.DrawText(station.WarningMessage, 309, 691, UiFont("700 12px"), "#C0392B", "center", "middle"));
        }
    }

    private static void RenderDrinkCounterSlots(RenderContext ctx)
    {
        var station = ctx.Session.DrinkStation;
        var capacity = ctx.Session.DrinkCounterCapacity;
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText($"Quầy ly ({station.DrinkCounterCount}/{capacity})", 536, 423, UiFont("700 13.5px"), "#8C6249", "center", "middle"));
        }

        for (var i = 0; i < capacity; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, i);
            var slotBox = GetDrinkCounterSlotHitbox(i, capacity);
            if (RenderTraySlotFrame(ctx, slotRef, slotBox, out var menu, out var isDragged))
            {
                var drinkSize = station.DrinkCounterSizes[i] ?? DrinkSize.Small;
                var price = MenuCatalog.GetItemPrice(menu!.Id, drinkSize);

                if (capacity == 4)
                {
                    // Ô gọn 2x2 khi mở rộng tối đa 4 ly
                    if (!isDragged)
                    {
                        RenderMiniDrinkIcon(ctx, slotBox.X + 25, slotBox.Y + 40, menu!, 0.78);
                        RenderDrinkSizeBadge(ctx, slotBox.X + 14, slotBox.Y + 14, drinkSize, radius: 9.0);
                    }

                    ctx.Draw(RenderCommand.DrawText(
                        $"Size {MenuCatalog.GetDrinkSizeCode(drinkSize)}",
                        slotBox.X + 61, slotBox.Y + 26,
                        UiFont("700 10.5px"), "#8C6249", "center", "middle"));
                    ctx.Draw(RenderCommand.DrawText(
                        CurrencyFormatter.FormatShortVnd(price),
                        slotBox.X + 61, slotBox.Y + 49,
                        UiFont("700 12px"), "#4D8B52", "center", "middle"));
                }
                else
                {
                    var scale = GetCupVisualScale(drinkSize) * (capacity == 3 ? 0.86 : 1.05);
                    if (!isDragged)
                    {
                        RenderMiniDrinkIcon(ctx, slotBox.X + slotBox.Width / 2, slotBox.Y + 62, menu!, scale);
                        RenderDrinkSizeBadge(ctx, slotBox.X + slotBox.Width - 13, slotBox.Y + 18, drinkSize, radius: capacity == 3 ? 9.5 : 11.5);
                    }

                    ctx.Draw(RenderCommand.DrawText(
                        $"Size {MenuCatalog.GetDrinkSizeCode(drinkSize)}",
                        slotBox.X + slotBox.Width / 2,
                        slotBox.Y + 110,
                        UiFont(capacity == 3 ? "700 10.5px" : "700 11.5px"),
                        "#8C6249",
                        "center",
                        "middle"));
                    ctx.Draw(RenderCommand.DrawText(
                        CurrencyFormatter.FormatShortVnd(price),
                        slotBox.X + slotBox.Width / 2,
                        slotBox.Y + 132,
                        UiFont(capacity == 3 ? "700 12px" : "700 13px"),
                        "#4D8B52",
                        "center",
                        "middle"));
                }
            }
        }
    }

    private static double GetCupVisualScale(DrinkSize size) => size switch
    {
        DrinkSize.Small => 0.88,
        DrinkSize.Medium => 1.04,
        DrinkSize.Large => 1.18,
        _ => 1.0
    };

    private static bool RenderTraySlotFrame(
        RenderContext ctx,
        ServingSlotRef slotRef,
        Hitbox slotBox,
        out MenuItemDefinition? menu,
        out bool isDragged)
    {
        var interaction = ctx.Session.ServingInteraction;
        var itemId = ctx.Session.GetTraySlots(slotRef.Kind)[slotRef.SlotIndex];

        if (itemId is not null)
        {
            ctx.AddHitbox(slotBox);
        }

        if (!ctx.ShouldDraw)
        {
            menu = null;
            isDragged = false;
            return false;
        }

        var isSelected = interaction.SelectedSlot == slotRef;
        isDragged = interaction.IsDragging && interaction.PressedSlot == slotRef;

        var slotFill = isSelected ? "#FDE2B8" : "#FAF3EA";
        var slotStroke = isSelected ? "#E07A5F" : "#D7BEA8";
        ctx.Draw(RenderCommand.DrawRoundRect(slotBox.X, slotBox.Y, slotBox.Width, slotBox.Height, 12, slotFill, slotStroke, isSelected ? 2.6 : 1.6));

        if (itemId is null)
        {
            menu = null;
            ctx.Draw(RenderCommand.DrawText("Trống", slotBox.X + slotBox.Width / 2, slotBox.Y + slotBox.Height / 2, UiFont("600 12px"), "#B99E86", "center", "middle"));
            return false;
        }

        menu = MenuCatalog.GetMenuItem(itemId);
        return true;
    }

    private static void RenderTrashBin(RenderContext ctx)
    {
        ctx.AddHitbox(TrashHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var interaction = ctx.Session.ServingInteraction;
        var trashHover = ctx.IsHovered(TrashHitbox);
        var trashActive = interaction.SelectedSlot is not null || interaction.IsDragging;
        var trashFill = trashHover && trashActive ? "#FADBD8" : "#F9EFEA";
        var trashStroke = trashHover && trashActive ? "#E05A47" : "#C8A98E";
        var midY = TrashHitbox.Y + TrashHitbox.Height / 2;
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X, TrashHitbox.Y, TrashHitbox.Width, TrashHitbox.Height, 12, trashFill, trashStroke, trashHover ? 2.2 : 1.6));
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X + 22, midY - 14, 28, 34, 4, "#C08573", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X + 18, midY - 21, 36, 7, 3, "#A86D5B", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawLine(TrashHitbox.X + 31, midY - 7, TrashHitbox.X + 31, midY + 13, "#FFF8EE", 1.6));
        ctx.Draw(RenderCommand.DrawLine(TrashHitbox.X + 41, midY - 7, TrashHitbox.X + 41, midY + 13, "#FFF8EE", 1.6));
        ctx.Draw(RenderCommand.DrawText("Thùng rác", TrashHitbox.X + 114, midY, UiFont("700 15px"), "#8C3B2E", "center", "middle"));
    }

    private static void RenderSnackStation(RenderContext ctx)
    {
        foreach (var config in SnackDeviceConfigs)
        {
            RenderSnackDevice(ctx, config);
        }

        RenderWarmingTraySlots(ctx);
    }

    private static void RenderSnackDevice(RenderContext ctx, SnackDeviceRenderConfig config)
    {
        ctx.Session.SyncExpansionCapacities();
        var station = ctx.Session.SnackStation;
        var device = station.GetDevice(config.DeviceType);

        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(658, config.BoxY, 314, 136, 12, "#FAF3EA", "#DEC3A8", 1.6));
            ctx.Draw(RenderCommand.DrawText(config.Title, 670, config.BoxY + 16, UiFont("700 14.5px"), "#5C3D2E", "left", "middle"));
        }

        var snacks = MenuCatalog.GetUnlockedSnacksForDevice(config.DeviceType, ctx.Session.UnlockedMenuItemIds);
        var disabled = device.IsCooking || station.IsTrayCapacityBlocked;
        var compactThree = snacks.Count >= 3;

        for (var i = 0; i < snacks.Count; i++)
        {
            var menu = MenuCatalog.GetMenuItem(snacks[i].MenuItemId);
            var box = GetSnackButtonHitbox(config, i, snacks.Count, menu.Id);
            ctx.AddHitbox(box);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var hovered = !disabled && ctx.IsHovered(box);
            var fill = disabled ? "#E8DFD5" : hovered ? "#FDE2B8" : "#FFF8EE";
            var stroke = disabled ? "#B9A99A" : "#D98E1F";
            ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 11, fill, stroke, 1.9));

            var iconX = compactThree ? box.X + 15.0 : box.X + 20.0;
            var iconScale = compactThree ? 0.42 : 0.54;
            var textX = compactThree ? box.X + 29.0 : box.X + 38.0;
            var labelText = compactThree ? GetSnackVisual(menu.Id).ShortLabel : menu.Name;
            var labelFont = compactThree ? "700 11px" : "700 11.5px";

            RenderMiniSnackIcon(ctx, iconX, box.Y + box.Height / 2 + 2, menu, iconScale);
            ctx.Draw(RenderCommand.DrawText(labelText, textX, box.Y + 21, UiFont(labelFont), disabled ? "#8C7B6E" : "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatShortVnd(menu.Price), textX, box.Y + 44, UiFont("700 12.5px"), disabled ? "#9B8B7E" : "#4D8B52", "left", "middle"));
        }

        if (!ctx.ShouldDraw)
        {
            return;
        }

        var trayCap = ctx.Session.WarmingTrayCapacity;
        var idleLabel = station.IsTrayCapacityBlocked ? $"Đầy khay ({trayCap}/{trayCap})" : "Sẵn sàng";
        RenderProgressBar(
            ctx,
            668.0,
            config.BoxY + 106,
            294.0,
            22,
            device.IsCooking ? device.Progress : 0,
            config.ProgressFill,
            label: device.IsCooking ? config.CookingLabel : idleLabel,
            labelFontSpec: device.IsCooking ? "700 11.5px" : "600 11.5px",
            labelColor: device.IsCooking ? "#3E271D" : "#8C6249");
    }

    private static void RenderWarmingTraySlots(RenderContext ctx)
    {
        var station = ctx.Session.SnackStation;
        var trayCap = ctx.Session.WarmingTrayCapacity;
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText(
                $"Khay Giữ Nóng ({station.WarmingTrayCount}/{trayCap})",
                1120, 423, UiFont("700 13.5px"), "#8C6249", "center", "middle"));
        }

        for (var i = 0; i < trayCap; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.WarmingTray, i);
            var slotBox = GetWarmingTraySlotHitbox(i, trayCap);
            if (RenderTraySlotFrame(ctx, slotRef, slotBox, out var menu, out var isDragged))
            {
                if (!isDragged)
                {
                    RenderMiniMenuItemIcon(ctx, slotBox.X + slotBox.Width / 2, slotBox.Y + 56, menu!, trayCap >= 4 ? 0.92 : 1.08);
                }

                var shortLabel = GetSnackVisual(menu!.Id).ShortLabel;
                ctx.Draw(RenderCommand.DrawText(shortLabel, slotBox.X + slotBox.Width / 2, slotBox.Y + 106, UiFont(trayCap >= 4 ? "700 10.5px" : "700 11.5px"), "#5C3D2E", "center", "middle"));
                ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatShortVnd(menu.Price), slotBox.X + slotBox.Width / 2, slotBox.Y + 129, UiFont("700 12.5px"), "#4D8B52", "center", "middle"));
            }
        }

        if (!ctx.ShouldDraw)
        {
            return;
        }

        RenderKitchenStaffCard(ctx);
    }

    private static void RenderKitchenStaffCard(RenderContext ctx)
    {
        var session = ctx.Session;
        var station = session.SnackStation;
        var isBusy = session.IsKitchenBusy;
        var bob = Math.Sin(session.ElapsedVisualTime * (isBusy ? 10.0 : 2.5)) * (isBusy ? 2.5 : 0.8);

        ctx.Draw(RenderCommand.DrawRoundRect(984, 598, 272, 104, 12, "#FAF3EA", isBusy ? "#7BC47F" : "#DEC3A8", 1.8));

        // Model Nhân viên Đứng Bếp (mũ đầu bếp, tạp dề xanh lá, tay cầm dụng cụ)
        var cx = 1028.0;
        var cy = 657.0 + bob;

        // Áo bếp trắng & tạp dề xanh cozy
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 20, cy + 8, 40, 26, 10, "#FFFFFF", "#5C3D2E", 1.6));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 14, cy + 14, 28, 20, 6, "#68B66D", "#3E7B43", 1.4));
        // Tay cầm xẻng/bình lắc chuyển động khi bếp bận
        var toolLift = isBusy ? Math.Sin(session.ElapsedVisualTime * 14.0) * 4.5 : 0.0;
        ctx.Draw(RenderCommand.DrawLine(cx + 21, cy + 18, cx + 29, cy + 4 + toolLift, "#8C5A3C", 2.5));
        ctx.Draw(RenderCommand.DrawRoundRect(cx + 25, cy - 3 + toolLift, 10, 8, 2, "#C8C8C8", "#5C3D2E", 1.2));

        // Đầu & khuôn mặt
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 7, 16, "#FDE2C8", "#5C3D2E", 1.6));
        ctx.Draw(RenderCommand.DrawCircle(cx - 5, cy - 7, 2.0, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 5, cy - 7, 2.0, "#3E271D"));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 2, 5, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 1.6));

        // Mũ đầu bếp trắng phồng 3 múi
        ctx.Draw(RenderCommand.DrawCircle(cx - 9, cy - 26, 8, "#FFFFFF", "#B8A594", 1.3));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 29, 9.5, "#FFFFFF", "#B8A594", 1.3));
        ctx.Draw(RenderCommand.DrawCircle(cx + 9, cy - 26, 8, "#FFFFFF", "#B8A594", 1.3));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 14, cy - 23, 28, 9, 3, "#FFFFFF", "#5C3D2E", 1.4));

        // Thông tin nhân viên đứng bếp & trạng thái khay
        ctx.Draw(RenderCommand.DrawText("Nhân viên bếp", 1072, 620, UiFont("700 14px"), "#5C3D2E", "left", "middle"));
        ctx.Draw(RenderCommand.DrawRoundRect(1072, 636, 170, 26, 8, isBusy ? "#E8F5E9" : "#FFF8EE", isBusy ? "#7BC47F" : "#DEC3A8", 1.3));
        ctx.Draw(RenderCommand.DrawText(
            isBusy ? "Đang chế biến..." : "Sẵn sàng pha & nấu",
            1157, 649,
            UiFont("700 11.5px"),
            isBusy ? "#3B6E4C" : "#8C6249",
            "center",
            "middle"));
        ctx.Draw(RenderCommand.DrawText(
            $"Đang nấu + Khay: {station.WarmingTrayCount + station.ActiveCookingCount}/{session.WarmingTrayCapacity}",
            1072, 681,
            UiFont("600 12px"),
            "#5C3D2E",
            "left",
            "middle"));
    }

    private static void RenderFloatingTexts(RenderContext ctx)
    {
        foreach (var text in ctx.Session.FloatingTexts)
        {
            ctx.Draw(RenderCommand.DrawText(
                text.Text,
                text.X,
                text.Y,
                UiFont("700 20px"),
                text.Color,
                "center",
                "middle",
                text.Alpha));
        }
    }

    private static void RenderDraggedItem(RenderContext ctx)
    {
        var interaction = ctx.Session.ServingInteraction;
        if (!interaction.IsDragging || interaction.PressedSlot is not { } slot)
        {
            return;
        }

        var itemId = ctx.Session.GetTraySlots(slot.Kind)[slot.SlotIndex];
        if (itemId is null)
        {
            return;
        }

        var menu = MenuCatalog.GetMenuItem(itemId);
        var drinkSize = ctx.Session.GetTrayItemSize(slot);
        ctx.Draw(RenderCommand.DrawCircle(interaction.DragPointerX, interaction.DragPointerY, 32, "#FFFDF9", "#E07A5F", 2, 0.92));
        RenderMiniMenuItemIcon(ctx, interaction.DragPointerX, interaction.DragPointerY + 4, menu, 1.1);
        if (drinkSize is { } s)
        {
            RenderDrinkSizeBadge(ctx, interaction.DragPointerX + 20, interaction.DragPointerY - 18, s, radius: 11);
        }
    }

    private static void RenderGuidedTutorialOverlay(RenderContext ctx)
    {
        var guided = ctx.Session.GuidedTutorial;
        if (!guided.IsActive)
        {
            return;
        }

        ctx.AddHitbox(SkipGuidedTutorialHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var (stepBadge, instruction, targetCue) = GuidedTutorialSystem.GetStepPrompt(guided.Step);

        // Đặt thanh hướng dẫn trọn gọn trên dải ngăn gỗ giữa quán (y = 348..386) -> KHÔNG che bất kỳ bong bóng Order, Bàn hay Trạm chế biến nào!
        ctx.Draw(RenderCommand.DrawRoundRect(24, 348, 1232, 38, 10, "#FFFDF9", "#E07A5F", 2.2));
        ctx.Draw(RenderCommand.DrawRoundRect(32, 353, 86, 28, 7, "#E07A5F"));
        ctx.Draw(RenderCommand.DrawText(stepBadge, 75, 367, UiFont("700 12px"), "#FFFFFF", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(instruction, 130, 367, UiFont("700 13px"), "#5C3D2E", "left", "middle"));

        var skipHover = ctx.IsHovered(SkipGuidedTutorialHitbox);
        ctx.Draw(RenderCommand.DrawRoundRect(
            SkipGuidedTutorialHitbox.X, SkipGuidedTutorialHitbox.Y, SkipGuidedTutorialHitbox.Width, SkipGuidedTutorialHitbox.Height,
            7, skipHover ? "#F4DDD6" : "#FAF3EA", "#D7BEA8", 1.4));
        ctx.Draw(RenderCommand.DrawText(
            "Bỏ qua",
            SkipGuidedTutorialHitbox.X + SkipGuidedTutorialHitbox.Width / 2,
            SkipGuidedTutorialHitbox.Y + SkipGuidedTutorialHitbox.Height / 2,
            UiFont("700 12.5px"),
            "#8C3B2E",
            "center",
            "middle"));

        // Đánh dấu nhấp nháy + nhãn mũi tên trỏ thẳng vào vùng cần thao tác (không đè lên tiêu đề)
        var pulse = 0.5 + 0.5 * Math.Sin(ctx.Session.ElapsedVisualTime * 8.0);
        var targetHitboxId = GuidedTutorialSystem.GetHighlightTargetHitboxId(ctx.Session);

        if (targetHitboxId is not null && ctx.Hitboxes is not null)
        {
            foreach (var box in ctx.Hitboxes)
            {
                if (box.Id != targetHitboxId)
                {
                    continue;
                }

                RenderGuidedSpotlightBox(ctx, box.X, box.Y, box.Width, box.Height, targetCue, pulse);
                return;
            }
        }

        if (guided.Step == GuidedTutorialStep.WaitForCustomer)
        {
            RenderGuidedSpotlightBox(ctx, 1012, 72, 256, 272, targetCue, pulse);
        }
        else if (guided.Step == GuidedTutorialStep.WaitForBrew)
        {
            RenderGuidedSpotlightBox(ctx, 180, 680, 258, 22, targetCue, pulse);
        }
    }

    private static void RenderGuidedSpotlightBox(
        RenderContext ctx,
        double x,
        double y,
        double width,
        double height,
        string cueLabel,
        double pulse)
    {
        var pad = 3.0 + pulse * 3.0;
        ctx.Draw(RenderCommand.DrawRoundRect(x - pad, y - pad, width + pad * 2, height + pad * 2, 12, null, "#FF9F1C", 4.0, 0.55 + pulse * 0.4));
        ctx.Draw(RenderCommand.DrawRoundRect(x - 1.5, y - 1.5, width + 3.0, height + 3.0, 10, null, "#E05A47", 2.4));

        // Đặt thẻ nhắc thông minh để không che tiêu đề "Cốt trà" / "Quầy Pha Chế" hay bong bóng Order
        var tagW = Math.Max(94.0, cueLabel.Length * 7.6 + 22.0);
        var tagH = 24.0;
        var bounce = pulse * 4.0;
        double tagX;
        double tagY;

        if (y >= 428 && y <= 510)
        {
            // Hàng nút nguyên liệu trên cùng -> đặt thẻ nhắc gọn phía dưới nút để không che "Cốt trà" & "Quầy Pha Chế"
            tagX = Math.Clamp(x + width / 2 - tagW / 2, 12, GameConstants.LogicalWidth - tagW - 12);
            tagY = y + height + 8 + bounce;
            ctx.Draw(RenderCommand.DrawLine(x + width / 2, tagY, x + width / 2, y + height + 2, "#E05A47", 2.5));
        }
        else if (y < 140)
        {
            // Khung bàn khách / bảng order phía trên -> đặt thẻ nhắc gọn bên phải hoặc góc dưới bàn (không che bong bóng Order)
            tagX = Math.Clamp(x + width / 2 - tagW / 2, 12, GameConstants.LogicalWidth - tagW - 12);
            tagY = Math.Min(312.0, y + height - tagH - 6);
        }
        else
        {
            tagX = Math.Clamp(x + width / 2 - tagW / 2, 12, GameConstants.LogicalWidth - tagW - 12);
            tagY = y - tagH - 10 - bounce;
            ctx.Draw(RenderCommand.DrawLine(x + width / 2, tagY + tagH, x + width / 2, y - 2, "#E05A47", 2.5));
        }

        ctx.Draw(RenderCommand.DrawRoundRect(tagX, tagY, tagW, tagH, 8, "#E05A47", "#FFF8EE", 1.8));
        ctx.Draw(RenderCommand.DrawText(cueLabel, tagX + tagW / 2, tagY + tagH / 2, UiFont("700 11.5px"), "#FFFFFF", "center", "middle"));
    }
}
