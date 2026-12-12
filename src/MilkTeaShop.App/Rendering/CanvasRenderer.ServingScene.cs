using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;
using MilkTeaShop.App.Systems;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly IngredientGroup[] IngredientGroups =
        [IngredientGroup.Base, IngredientGroup.Mix, IngredientGroup.Topping];

    private static readonly string[] IngredientGroupTitles = ["Cốt trà", "Pha nền", "Topping"];

    private sealed record SnackDeviceRenderConfig(
        SnackDeviceType DeviceType,
        string Title,
        string CookingLabel,
        double BoxY,
        string ProgressFill,
        double ButtonY,
        double ButtonWidth,
        string LabelFontSpec);

    private static readonly SnackDeviceRenderConfig[] SnackDeviceConfigs =
    [
        new(SnackDeviceType.Fryer, "Bếp Chiên", "Đang chiên...", 442, "#F4B942", 474, 138, "700 10px"),
        new(SnackDeviceType.Mixer, "Quầy Trộn", "Đang trộn...", 566, "#7BC47F", 598, 172, "700 11px")
    ];

    private static Hitbox GetIngredientHitbox(string ingredientId, int col, int row) =>
        new(HitboxIds.Ingredient(ingredientId), 44.0 + col * 128.0, 450.0 + row * 38.0, 118, 33);

    private static Hitbox GetDrinkSizeHitbox(DrinkSize size, int index) =>
        new(HitboxIds.DrinkSize(size), 96.0 + index * 110.0, 566.0, 102, 30);

    private static Hitbox GetDrinkCounterSlotHitbox(int slotIndex) =>
        new(HitboxIds.DrinkCounterSlot(slotIndex), 438.0 + slotIndex * 92.0, 456, 84, 128);

    private static Hitbox GetSnackButtonHitbox(SnackDeviceRenderConfig config, int index, string menuItemId) =>
        new(HitboxIds.SnackButton(menuItemId), 676.0 + index * 142.0, config.ButtonY, config.ButtonWidth, 48);

    private static Hitbox GetWarmingTraySlotHitbox(int slotIndex) =>
        new(HitboxIds.WarmingTraySlot(slotIndex), 974.0 + slotIndex * 90.0, 456, 80, 128);

    private static void RenderPlaying(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            RenderServingBackdrop(ctx);
            RenderCashierCounterAndStaff(ctx);
            RenderOrderListBoard(ctx);
        }

        RenderHud(ctx, showServingButtons: true);
        RenderCustomers(ctx);
        RenderDrinkStation(ctx);
        RenderSnackStation(ctx);
        RenderGuidedTutorialOverlay(ctx);

        if (ctx.ShouldDraw)
        {
            RenderFloatingTexts(ctx);
            RenderDraggedItem(ctx);
        }
    }

    private static void RenderServingBackdrop(RenderContext ctx)
    {
        // Tường quán và sàn khu ngồi lại
        ctx.Draw(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, 224, "#FFF8EE", "#F9EAD8"));
        ctx.Draw(RenderCommand.DrawRect(0, 288, GameConstants.LogicalWidth, 64, "#EED4B7"));
        ctx.Draw(RenderCommand.DrawLine(0, 288, GameConstants.LogicalWidth, 288, "#D4B391", 2));

        // Cửa sổ trang trí nhỏ gọn trên tường khu bàn ngồi lại
        ctx.Draw(RenderCommand.DrawRoundRect(566, 74, 150, 74, 10, "#E3F4FA", "#D7BEA8", 2));
        ctx.Draw(RenderCommand.DrawLine(641, 74, 641, 148, "#D7BEA8", 2));
        ctx.Draw(RenderCommand.DrawLine(566, 111, 716, 111, "#D7BEA8", 2));

        // Dải phân tách giữa khu khách & khu bếp/pha chế
        ctx.Draw(RenderCommand.DrawRect(0, 350, GameConstants.LogicalWidth, 16, "#D7A473", "#8C5A3C", 2));
        ctx.Draw(RenderCommand.DrawRect(0, 366, GameConstants.LogicalWidth, 12, "#B87D4B"));
        ctx.Draw(RenderCommand.DrawRect(0, 378, GameConstants.LogicalWidth, 342, "#F3DFC8"));

        // Khung 2 khu vực chế biến phía dưới
        ctx.Draw(RenderCommand.DrawRoundRect(28, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        ctx.Draw(RenderCommand.DrawText("Quầy Pha Chế (Drink Station)", 52, 414, UiFont("700 17.5px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(652, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        ctx.Draw(RenderCommand.DrawText("Quầy Ăn Vặt & Bếp (Snack Station)", 676, 414, UiFont("700 17.5px"), "#5C3D2E", "left", "middle"));
    }

    private static void RenderCashierCounterAndStaff(RenderContext ctx)
    {
        var session = ctx.Session;
        var hasCustomerAtCashier = session.HasCustomerAtCashier;
        var idleBob = Math.Sin(session.ElapsedVisualTime * (hasCustomerAtCashier ? 8.0 : 2.5)) * (hasCustomerAtCashier ? 2.5 : 1.0);

        // Vách & biển hiệu Quầy Thu Ngân
        ctx.Draw(RenderCommand.DrawRoundRect(16, 74, 258, 272, 16, "#FDF4E7", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawRoundRect(28, 84, 148, 32, 9, "#5C3D2E", "#C8A98E", 1.8));
        ctx.Draw(RenderCommand.DrawText("QUẦY THU NGÂN", 102, 100, UiFont("700 12.5px"), "#FFF8EE", "center", "middle"));

        // Thảm đón khách đứng gọi món bên phải quầy thu ngân
        ctx.Draw(RenderCommand.DrawRoundRect(184, 308, 76, 22, 8, "#E5B49A", "#C48A6D", 1.4));
        ctx.Draw(RenderCommand.DrawText("Order", 222, 319, UiFont("700 10.5px"), "#5C3D2E", "center", "middle"));

        // Model Nhân viên Thu Ngân đứng sau quầy POS
        var cx = 92.0;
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
        ctx.Draw(RenderCommand.DrawRoundRect(24, 266, 152, 74, 10, "#C98D5B", "#7C4D2B", 2));
        ctx.Draw(RenderCommand.DrawRect(24, 266, 152, 14, "#DFAC7C", "#7C4D2B", 1.6));
        // Máy POS
        ctx.Draw(RenderCommand.DrawRoundRect(116, 238, 42, 28, 5, "#5C3D2E", "#3E271D", 1.6));
        ctx.Draw(RenderCommand.DrawRoundRect(121, 243, 32, 18, 3, "#A8E6CF"));
        ctx.Draw(RenderCommand.DrawRoundRect(131, 264, 12, 6, 2, "#3E271D"));
        // Hộp menu/ống hút mini trên quầy
        ctx.Draw(RenderCommand.DrawRoundRect(36, 246, 24, 20, 4, "#FFFDF9", "#8C5A3C", 1.4));
        ctx.Draw(RenderCommand.DrawLine(44, 246, 42, 236, "#E07A5F", 2.5));
        ctx.Draw(RenderCommand.DrawLine(52, 246, 54, 237, "#7BC47F", 2.5));

        // Bảng tên nhân viên thu ngân trên thân quầy
        ctx.Draw(RenderCommand.DrawRoundRect(46, 294, 108, 28, 8, "#FFF8EE", "#8C5A3C", 1.4));
        ctx.Draw(RenderCommand.DrawText(
            hasCustomerAtCashier ? "Đang nhận đơn" : "Thu ngân",
            100, 308,
            UiFont("700 12px"),
            hasCustomerAtCashier ? "#4D8B52" : "#5C3D2E",
            "center",
            "middle"));
    }

    private static void RenderOrderListBoard(RenderContext ctx)
    {
        var queue = ctx.Session.GetActiveOrderQueue();

        // Bảng danh sách Order cho nhân viên làm
        ctx.Draw(RenderCommand.DrawRoundRect(986, 72, 280, 272, 16, "#FFFDF9", "#8C5A3C", 2.2));
        ctx.Draw(RenderCommand.DrawRoundRect(986, 72, 280, 36, 14, "#5C3D2E", "#5C3D2E", 1));
        ctx.Draw(RenderCommand.DrawText("DANH SÁCH ORDER", 1002, 90, UiFont("700 13.5px"), "#FFF8EE", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(1204, 79, 50, 22, 8, "#7A523E", "#DEC3A8", 1.2));
        ctx.Draw(RenderCommand.DrawText($"{queue.Count}/{GameConstants.MaxCustomerSlots}", 1229, 90, UiFont("700 12px"), "#FDE2B8", "center", "middle"));

        if (queue.Count == 0)
        {
            ctx.Draw(RenderCommand.DrawText("Chưa có đơn hàng...", 1126, 212, UiFont("600 14px"), "#B2967D", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText("Khách đặt món tại quầy sẽ hiện tại đây", 1126, 236, UiFont("500 11.5px"), "#C4AA92", "center", "middle"));
            return;
        }

        for (var i = 0; i < queue.Count && i < GameConstants.MaxCustomerSlots; i++)
        {
            var customer = queue[i];
            var rowY = 114.0 + i * 56.0;
            var statusColor = customer.PatienceLevel switch
            {
                PatienceLevel.Green => "#4CAF50",
                PatienceLevel.Yellow => "#F4B942",
                _ => "#E05A47"
            };

            ctx.Draw(RenderCommand.DrawRoundRect(996, rowY, 260, 50, 10, "#FAF3EA", "#DEC3A8", 1.4));
            ctx.Draw(RenderCommand.DrawRoundRect(996, rowY, 7, 50, 4, statusColor));

            var phaseText = customer.Phase switch
            {
                CustomerPhase.EnteringCounter => "Vào quầy",
                CustomerPhase.OrderingAtCounter => "Đang gọi",
                CustomerPhase.WalkingToTable => "Ra bàn",
                CustomerPhase.WaitingToPay => "Tính tiền!",
                _ => "Chờ món"
            };
            var phaseColor = customer.Phase switch
            {
                CustomerPhase.WaitingToPay => "#C85A32",
                CustomerPhase.SeatedWaiting => "#4D8B52",
                _ => "#B86B35"
            };

            ctx.Draw(RenderCommand.DrawText($"#{customer.OrderSequence} • Bàn {customer.TableNumber}", 1012, rowY + 15, UiFont("700 12px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawRoundRect(1180, rowY + 6, 68, 18, 6, customer.IsWaitingToPay ? "#FFF1E6" : "#FFF8EE", customer.IsWaitingToPay ? "#E69138" : "#DEC3A8", 1));
            ctx.Draw(RenderCommand.DrawText(phaseText, 1214, rowY + 15, UiFont("700 10px"), phaseColor, "center", "middle"));

            var itemSummary = customer.IsWaitingToPay
                ? $"Đưa {CurrencyFormatter.FormatShortVnd(customer.PaidAmount)} • {(customer.ChangeDue > 0 ? $"Thối {CurrencyFormatter.FormatShortVnd(customer.ChangeDue)}" : "Vừa đủ")}"
                : FormatOrderSummaryLine(customer.Order);
            ctx.Draw(RenderCommand.DrawText(itemSummary, 1012, rowY + 35, UiFont("600 11.5px"), customer.IsWaitingToPay ? "#A84E37" : "#6E4F3D", "left", "middle"));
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

            ctx.Draw(RenderCommand.DrawRoundRect(18, 12, 100, 40, 12, "#7A523E"));
            ctx.Draw(RenderCommand.DrawText($"Ngày {session.Day}", 68, 32, UiFont("700 18.5px"), "#FFF8EE", "center", "middle"));

            var secondsText = $"{Math.Max(0, (int)Math.Ceiling(session.TimeRemaining))}s";
            var timerFill = session.TimeRemaining <= 15.0 ? "#E07A5F" : "#7A523E";
            ctx.Draw(RenderCommand.DrawRoundRect(126, 12, 86, 40, 12, timerFill));
            ctx.Draw(RenderCommand.DrawText(secondsText, 169, 32, UiFont("700 20px"), "#FFF8EE", "center", "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(220, 12, 162, 40, 12, "#4D8B52"));
            ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatVnd(session.Money), 301, 32, UiFont("700 19px"), "#FFFFFF", "center", "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(390, 12, 232, 40, 12, "#7A523E"));
            for (var i = 0; i < session.MaxReputation; i++)
            {
                var heartFill = i < session.Reputation ? "#FF6B6B" : "#4A3125";
                ctx.Draw(RenderCommand.DrawHeart(414 + i * 31, 32, 10.5, heartFill, "#FFF8EE", 1.2));
            }

            ctx.Draw(RenderCommand.DrawText(
                $"{session.Reputation}/{session.MaxReputation}",
                590, 32,
                UiFont("700 16.5px"),
                "#FFF8EE",
                "center",
                "middle"));
        }

        RenderHudMuteButton(ctx);
        if (!showServingButtons)
        {
            return;
        }

        RenderHudTutorialButton(ctx);
        RenderHudRecipeBookButton(ctx);
        RenderHudPauseButton(ctx);
    }

    private static void RenderHudTutorialButton(RenderContext ctx)
    {
        ctx.AddHitbox(HudTutorialHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var fill = ctx.IsHovered(HudTutorialHitbox) ? "#9C6D54" : "#8A5E47";
        ctx.Draw(RenderCommand.DrawRoundRect(HudTutorialHitbox.X, HudTutorialHitbox.Y, HudTutorialHitbox.Width, HudTutorialHitbox.Height, 12, fill, "#DEC3A8", 1.5));
        ctx.Draw(RenderCommand.DrawCircle(HudTutorialHitbox.X + 21, HudTutorialHitbox.Y + 20, 10, "#FFF8EE", "#3E271D", 1.4));
        ctx.Draw(RenderCommand.DrawText("?", HudTutorialHitbox.X + 21, HudTutorialHitbox.Y + 21, UiFont("700 14px"), "#5C3D2E", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText("Hướng dẫn", HudTutorialHitbox.X + 80, HudTutorialHitbox.Y + 20, UiFont("700 14px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderHudRecipeBookButton(RenderContext ctx)
    {
        ctx.AddHitbox(RecipeBookHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var fill = ctx.IsHovered(RecipeBookHitbox) ? "#9C6D54" : "#8A5E47";
        ctx.Draw(RenderCommand.DrawRoundRect(RecipeBookHitbox.X, RecipeBookHitbox.Y, RecipeBookHitbox.Width, RecipeBookHitbox.Height, 12, fill, "#DEC3A8", 1.5));

        var iconX = RecipeBookHitbox.X + 14;
        var iconY = RecipeBookHitbox.Y + 11;
        ctx.Draw(RenderCommand.DrawRoundRect(iconX, iconY, 16, 18, 3, "#FFF8EE", "#3E271D", 1.4));
        ctx.Draw(RenderCommand.DrawLine(iconX + 5, iconY + 2, iconX + 5, iconY + 16, "#E07A5F", 1.6));
        ctx.Draw(RenderCommand.DrawLine(iconX + 8, iconY + 6, iconX + 13, iconY + 6, "#8C6249", 1.3));
        ctx.Draw(RenderCommand.DrawLine(iconX + 8, iconY + 10, iconX + 13, iconY + 10, "#8C6249", 1.3));
        ctx.Draw(RenderCommand.DrawText("Công thức", RecipeBookHitbox.X + 82, RecipeBookHitbox.Y + 20, UiFont("700 14px"), "#FFF8EE", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawRoundRect(MuteHitbox.X, MuteHitbox.Y, MuteHitbox.Width, MuteHitbox.Height, 12, fill, stroke, 1.5));

        var sx = MuteHitbox.X + 18;
        var sy = MuteHitbox.Y + 20;
        ctx.Draw(RenderCommand.DrawRoundRect(sx - 5, sy - 4, 7, 8, 2, "#FFF8EE"));
        ctx.Draw(RenderCommand.DrawRoundRect(sx + 1, sy - 7, 6, 14, 2, "#FFF8EE"));
        if (isMuted)
        {
            ctx.Draw(RenderCommand.DrawLine(sx + 10, sy - 6, sx + 18, sy + 6, "#FFD1CC", 2.2));
            ctx.Draw(RenderCommand.DrawLine(sx + 18, sy - 6, sx + 10, sy + 6, "#FFD1CC", 2.2));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawArc(sx + 8, sy, 6, -0.4 * Math.PI, 0.4 * Math.PI, "#FFF8EE", 1.8));
            ctx.Draw(RenderCommand.DrawArc(sx + 9, sy, 10, -0.38 * Math.PI, 0.38 * Math.PI, "#FFF8EE", 1.8));
        }

        ctx.Draw(RenderCommand.DrawText(isMuted ? "Âm: Tắt" : "Âm: Bật", MuteHitbox.X + 82, MuteHitbox.Y + 20, UiFont("700 14.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderHudPauseButton(RenderContext ctx)
    {
        ctx.AddHitbox(PauseHitbox);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var fill = ctx.IsHovered(PauseHitbox) ? "#9C6D54" : "#8A5E47";
        ctx.Draw(RenderCommand.DrawRoundRect(PauseHitbox.X, PauseHitbox.Y, PauseHitbox.Width, PauseHitbox.Height, 12, fill, "#DEC3A8", 1.5));

        var px = PauseHitbox.X + 16;
        var py = PauseHitbox.Y + 13;
        ctx.Draw(RenderCommand.DrawRoundRect(px, py, 4, 14, 1.5, "#FFF8EE"));
        ctx.Draw(RenderCommand.DrawRoundRect(px + 7, py, 4, 14, 1.5, "#FFF8EE"));
        ctx.Draw(RenderCommand.DrawText("Tạm dừng", PauseHitbox.X + 76, PauseHitbox.Y + 20, UiFont("700 14px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderDrinkStation(RenderContext ctx)
    {
        RenderIngredientColumns(ctx);
        RenderDrinkSizeSelector(ctx);
        if (ctx.ShouldDraw)
        {
            RenderMixingCupPreview(ctx, 44, 604, 152, 80, ctx.Session.DrinkStation);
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
                var colX = 44.0 + col * 128.0;
                ctx.Draw(RenderCommand.DrawText(IngredientGroupTitles[col], colX + 59, 436, UiFont("700 13.5px"), "#8C6249", "center", "middle"));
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
                ctx.Draw(RenderCommand.DrawCircle(box.X + 15, box.Y + box.Height / 2, 7.5, ing.Color, ing.AccentColor, 1.5));
                ctx.Draw(RenderCommand.DrawText(ing.Name, box.X + 29, box.Y + box.Height / 2, UiFont("600 12px"), "#5C3D2E", "left", "middle"));
            }
        }
    }

    private static void RenderDrinkSizeSelector(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText("Size:", 44, 581, UiFont("700 13.5px"), "#8C6249", "left", "middle"));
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
            ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 9, fill, stroke, isSelected ? 2.4 : 1.5));

            var surcharge = MenuCatalog.GetDrinkSizeSurcharge(size);
            var code = MenuCatalog.GetDrinkSizeCode(size);
            var label = surcharge > 0 ? $"{code} (+{CurrencyFormatter.FormatShortVnd(surcharge)})" : $"{code} (Nhỏ)";
            ctx.Draw(RenderCommand.DrawText(label, box.X + box.Width / 2, box.Y + box.Height / 2, UiFont("700 12px"), isSelected ? "#A83B2E" : "#5C3D2E", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawText("Ly đang chọn", x + 12, y + 14, UiFont("700 11.5px"), "#8C6249", "left", "middle"));
        RenderDrinkSizeBadge(ctx, x + width - 18, y + 14, station.SelectedSize, radius: 10);

        string?[] selectedIds = [station.SelectedBaseId, station.SelectedMixId, station.SelectedToppingId];
        string[] slotLabels = ["Trà", "Nền", "Top"];
        for (var i = 0; i < 3; i++)
        {
            var cx = x + 30 + i * 46;
            var cy = y + 46;
            if (selectedIds[i] is { } id)
            {
                var ing = MenuCatalog.GetIngredient(id);
                ctx.Draw(RenderCommand.DrawCircle(cx, cy, 13.5, ing.Color, ing.AccentColor, 2));
            }
            else
            {
                ctx.Draw(RenderCommand.DrawCircle(cx, cy, 13.5, "#EFE4D8", "#D7BEA8", 1.5));
            }
            ctx.Draw(RenderCommand.DrawText(slotLabels[i], cx, y + 69, UiFont("600 10px"), "#8C6249", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawRoundRect(ClearDrinkHitbox.X, ClearDrinkHitbox.Y, ClearDrinkHitbox.Width, ClearDrinkHitbox.Height, 10, clearHover ? "#F4DDD6" : "#FCEAE4", "#D98A7C", 1.8));
        ctx.Draw(RenderCommand.DrawText("Xóa ly", ClearDrinkHitbox.X + ClearDrinkHitbox.Width / 2, ClearDrinkHitbox.Y + ClearDrinkHitbox.Height / 2, UiFont("700 13.5px"), "#9E3B2E", "center", "middle"));

        var brewDisabled = station.IsBrewing || station.DrinkCounterCount >= GameConstants.MaxDrinkCounterCapacity;
        var brewHover = !brewDisabled && ctx.IsHovered(BrewDrinkHitbox);
        var brewFill = brewDisabled ? "#D8CFC6" : brewHover ? "#68B66D" : "#7BC47F";
        var brewStroke = brewDisabled ? "#A89B8E" : "#4D8B52";
        ctx.Draw(RenderCommand.DrawRoundRect(BrewDrinkHitbox.X, BrewDrinkHitbox.Y, BrewDrinkHitbox.Width, BrewDrinkHitbox.Height, 10, brewFill, brewStroke, 2));
        ctx.Draw(RenderCommand.DrawText("Pha/Lắc", BrewDrinkHitbox.X + BrewDrinkHitbox.Width / 2, BrewDrinkHitbox.Y + BrewDrinkHitbox.Height / 2, UiFont("700 14.5px"), "#FFFFFF", "center", "middle"));

        if (station.IsBrewing)
        {
            var sizeText = station.BrewingDrinkSize is { } bs ? $"Đang lắc ({MenuCatalog.GetDrinkSizeCode(bs)})..." : "Đang lắc...";
            RenderProgressBar(ctx, 206, 656, 216, 20, station.BrewProgress, "#7BC47F", label: sizeText);
        }
        else if (!string.IsNullOrEmpty(station.WarningMessage))
        {
            ctx.Draw(RenderCommand.DrawRoundRect(206, 654, 216, 24, 8, "#FDECEA", "#E05A47", 1.5));
            ctx.Draw(RenderCommand.DrawText(station.WarningMessage, 314, 666, UiFont("700 12.5px"), "#C0392B", "center", "middle"));
        }
    }

    private static void RenderDrinkCounterSlots(RenderContext ctx)
    {
        var station = ctx.Session.DrinkStation;
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText($"Quầy ly ({station.DrinkCounterCount}/{GameConstants.MaxDrinkCounterCapacity})", 526, 438, UiFont("700 13.5px"), "#8C6249", "center", "middle"));
        }

        for (var i = 0; i < GameConstants.MaxDrinkCounterCapacity; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, i);
            var slotBox = GetDrinkCounterSlotHitbox(i);
            if (RenderTraySlotFrame(ctx, slotRef, slotBox, out var menu, out var isDragged))
            {
                var drinkSize = station.DrinkCounterSizes[i] ?? DrinkSize.Small;
                var scale = GetCupVisualScale(drinkSize);
                if (!isDragged)
                {
                    RenderMiniDrinkIcon(ctx, slotBox.X + slotBox.Width / 2, slotBox.Y + 52, menu!, scale);
                    RenderDrinkSizeBadge(ctx, slotBox.X + slotBox.Width - 16, slotBox.Y + 18, drinkSize, radius: 11);
                }

                var price = MenuCatalog.GetItemPrice(menu!.Id, drinkSize);
                ctx.Draw(RenderCommand.DrawText(
                    $"Size {MenuCatalog.GetDrinkSizeCode(drinkSize)}",
                    slotBox.X + slotBox.Width / 2,
                    slotBox.Y + 92,
                    UiFont("700 11px"),
                    "#8C6249",
                    "center",
                    "middle"));
                ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatShortVnd(price), slotBox.X + slotBox.Width / 2, slotBox.Y + 111, UiFont("700 12.5px"), "#4D8B52", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawRoundRect(slotBox.X, slotBox.Y, slotBox.Width, slotBox.Height, 12, slotFill, slotStroke, isSelected ? 2.5 : 1.5));

        if (itemId is null)
        {
            menu = null;
            ctx.Draw(RenderCommand.DrawText("Trống", slotBox.X + slotBox.Width / 2, slotBox.Y + slotBox.Height / 2, UiFont("500 12px"), "#B99E86", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X, TrashHitbox.Y, TrashHitbox.Width, TrashHitbox.Height, 12, trashFill, trashStroke, trashHover ? 2.2 : 1.5));
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X + 22, TrashHitbox.Y + 28, 26, 32, 4, "#C08573", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X + 18, TrashHitbox.Y + 22, 34, 7, 3, "#A86D5B", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawLine(TrashHitbox.X + 30, TrashHitbox.Y + 34, TrashHitbox.X + 30, TrashHitbox.Y + 54, "#FFF8EE", 1.5));
        ctx.Draw(RenderCommand.DrawLine(TrashHitbox.X + 40, TrashHitbox.Y + 34, TrashHitbox.X + 40, TrashHitbox.Y + 54, "#FFF8EE", 1.5));
        ctx.Draw(RenderCommand.DrawText("Thùng rác", TrashHitbox.X + 112, TrashHitbox.Y + 43, UiFont("700 14px"), "#8C3B2E", "center", "middle"));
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
        var station = ctx.Session.SnackStation;
        var device = station.GetDevice(config.DeviceType);

        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(666, config.BoxY, 298, 112, 12, "#FAF3EA", "#DEC3A8", 1.5));
            ctx.Draw(RenderCommand.DrawText(config.Title, 680, config.BoxY + 16, UiFont("700 14px"), "#5C3D2E", "left", "middle"));
        }

        var snacks = MenuCatalog.GetUnlockedSnacksForDevice(config.DeviceType, ctx.Session.UnlockedMenuItemIds);
        var disabled = device.IsCooking || station.IsTrayCapacityBlocked;

        for (var i = 0; i < snacks.Count; i++)
        {
            var menu = MenuCatalog.GetMenuItem(snacks[i].MenuItemId);
            var box = GetSnackButtonHitbox(config, i, menu.Id);
            ctx.AddHitbox(box);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var hovered = !disabled && ctx.IsHovered(box);
            var fill = disabled ? "#E8DFD5" : hovered ? "#FDE2B8" : "#FFF8EE";
            var stroke = disabled ? "#B9A99A" : "#D98E1F";
            ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 10, fill, stroke, 1.8));
            RenderMiniSnackIcon(ctx, box.X + 18, box.Y + box.Height / 2 + 2, menu, 0.50);
            ctx.Draw(RenderCommand.DrawText(menu.Name, box.X + 34, box.Y + 17, UiFont(config.LabelFontSpec), disabled ? "#8C7B6E" : "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatShortVnd(menu.Price), box.X + 34, box.Y + 34, UiFont("700 11px"), disabled ? "#9B8B7E" : "#4D8B52", "left", "middle"));
        }

        if (!ctx.ShouldDraw)
        {
            return;
        }

        var idleLabel = station.IsTrayCapacityBlocked ? "Đầy khay (3/3)" : "Sẵn sàng";
        RenderProgressBar(
            ctx,
            678.0,
            config.BoxY + 86,
            274.0,
            18,
            device.IsCooking ? device.Progress : 0,
            config.ProgressFill,
            label: device.IsCooking ? config.CookingLabel : idleLabel,
            labelFontSpec: device.IsCooking ? "700 11px" : "600 11px",
            labelColor: device.IsCooking ? "#3E271D" : "#8C6249");
    }

    private static void RenderWarmingTraySlots(RenderContext ctx)
    {
        var station = ctx.Session.SnackStation;
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText(
                $"Khay Giữ Nóng ({station.WarmingTrayCount}/{GameConstants.MaxWarmingTrayCapacity})",
                1104, 438, UiFont("700 13.5px"), "#8C6249", "center", "middle"));
        }

        for (var i = 0; i < GameConstants.MaxWarmingTrayCapacity; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.WarmingTray, i);
            var slotBox = GetWarmingTraySlotHitbox(i);
            if (RenderTraySlotFrame(ctx, slotRef, slotBox, out var menu, out var isDragged))
            {
                if (!isDragged)
                {
                    RenderMiniMenuItemIcon(ctx, slotBox.X + slotBox.Width / 2, slotBox.Y + 46, menu!, 1.0);
                }

                var shortLabel = GetSnackVisual(menu!.Id).ShortLabel;
                ctx.Draw(RenderCommand.DrawText(shortLabel, slotBox.X + slotBox.Width / 2, slotBox.Y + 86, UiFont("700 11px"), "#5C3D2E", "center", "middle"));
                ctx.Draw(RenderCommand.DrawText(CurrencyFormatter.FormatShortVnd(menu.Price), slotBox.X + slotBox.Width / 2, slotBox.Y + 106, UiFont("700 12px"), "#4D8B52", "center", "middle"));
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

        ctx.Draw(RenderCommand.DrawRoundRect(974, 598, 260, 86, 12, "#FAF3EA", isBusy ? "#7BC47F" : "#DEC3A8", 1.8));

        // Model Nhân viên Đứng Bếp (mũ đầu bếp, tạp dề xanh lá, tay cầm dụng cụ)
        var cx = 1018.0;
        var cy = 650.0 + bob;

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
        ctx.Draw(RenderCommand.DrawText("Nhân viên bếp", 1062, 616, UiFont("700 13px"), "#5C3D2E", "left", "middle"));
        ctx.Draw(RenderCommand.DrawRoundRect(1062, 628, 160, 22, 7, isBusy ? "#E8F5E9" : "#FFF8EE", isBusy ? "#7BC47F" : "#DEC3A8", 1.2));
        ctx.Draw(RenderCommand.DrawText(
            isBusy ? "Đang chế biến..." : "Sẵn sàng pha & nấu",
            1142, 639,
            UiFont("700 11px"),
            isBusy ? "#3B6E4C" : "#8C6249",
            "center",
            "middle"));
        ctx.Draw(RenderCommand.DrawText(
            $"Đang nấu + Khay: {station.WarmingTrayCount + station.ActiveCookingCount}/{GameConstants.MaxWarmingTrayCapacity}",
            1062, 667,
            UiFont("600 11.5px"),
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
            UiFont("700 12px"),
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
            RenderGuidedSpotlightBox(ctx, 986, 72, 280, 272, targetCue, pulse);
        }
        else if (guided.Step == GuidedTutorialStep.WaitForBrew)
        {
            RenderGuidedSpotlightBox(ctx, 206, 654, 216, 24, targetCue, pulse);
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

        if (y >= 430 && y <= 510)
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
