using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private const double CashierOrderSpotX = 202.0;
    private const double CashierOrderSpotY = 250.0;

    private enum SnackIconShape
    {
        SkeweredBalls,
        FriesBox,
        MixedBowl,
        SausageSkewer,
        MangoCup
    }

    private sealed record SnackVisualConfig(string ShortLabel, SnackIconShape Shape);

    private static readonly Dictionary<string, SnackVisualConfig> SnackVisualsById = new(StringComparer.Ordinal)
    {
        [MenuCatalog.SnackFriedFishBallsId] = new("Cá viên", SnackIconShape.SkeweredBalls),
        [MenuCatalog.SnackCheeseFriesId] = new("Khoai lắc", SnackIconShape.FriesBox),
        [MenuCatalog.SnackMixedRicePaperId] = new("Bánh tráng", SnackIconShape.MixedBowl),
        [MenuCatalog.SnackFriedSausageId] = new("Xúc xích", SnackIconShape.SausageSkewer),
        [MenuCatalog.SnackShakenMangoId] = new("Xoài lắc", SnackIconShape.MangoCup)
    };

    private static readonly SnackVisualConfig DefaultSnackVisual = new("Bánh tráng", SnackIconShape.MixedBowl);

    private static readonly Dictionary<SnackIconShape, Action<RenderContext, double, double, MenuItemDefinition, double>> SnackShapeRenderers = new()
    {
        [SnackIconShape.SkeweredBalls] = RenderSkeweredBallsDetails,
        [SnackIconShape.FriesBox] = RenderFriesBoxDetails,
        [SnackIconShape.MixedBowl] = RenderMixedBowlDetails,
        [SnackIconShape.SausageSkewer] = RenderSausageSkewerDetails,
        [SnackIconShape.MangoCup] = RenderMangoCupDetails
    };

    private static SnackVisualConfig GetSnackVisual(string menuItemId) =>
        SnackVisualsById.TryGetValue(menuItemId, out var config) ? config : DefaultSnackVisual;

    private static double GetTableCenterX(int slotIndex, int tableCount) => tableCount switch
    {
        5 => 306.0 + slotIndex * 112.0,
        6 => 298.0 + slotIndex * 94.0,
        _ => 322.0 + slotIndex * 138.0
    };

    private static Hitbox GetCustomerSlotHitbox(int slotIndex, int tableCount, CustomerState? customer = null)
    {
        if (customer is { Phase: CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter })
        {
            return new Hitbox(HitboxIds.CustomerSlot(slotIndex), 158, 74, 88, 262);
        }

        var centerX = GetTableCenterX(slotIndex, tableCount);
        var halfW = tableCount switch
        {
            5 => 52.0,
            6 => 44.0,
            _ => 64.0
        };
        return new Hitbox(HitboxIds.CustomerSlot(slotIndex), centerX - halfW, 82, halfW * 2, 262);
    }

    private static void RenderCustomers(RenderContext ctx)
    {
        var slots = ctx.Session.CustomerSlots;
        var tableCount = ctx.Session.ActiveCustomerSlotCount;

        // Vẽ trước phần lưng ghế gỗ cho tất cả các bàn đang mở (4, 5 hoặc 6 bàn)
        if (ctx.ShouldDraw)
        {
            for (var i = 0; i < tableCount; i++)
            {
                RenderTableChairBack(ctx, GetTableCenterX(i, tableCount));
            }
        }

        // Đăng ký hitbox khách và vẽ khách cùng bong bóng tên món trên đầu (cả lúc order tại quầy lẫn ngồi bàn)
        for (var i = 0; i < tableCount; i++)
        {
            var customer = slots[i];
            if (customer is null)
            {
                continue;
            }

            var hitbox = GetCustomerSlotHitbox(i, tableCount, customer);
            ctx.AddHitbox(hitbox);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var tableX = GetTableCenterX(i, tableCount);
            var (cx, cy) = ResolveCustomerPosition(customer, tableX);
            RenderCustomerAvatar(ctx, cx, cy, customer);

            if (!customer.IsWaitingToPay)
            {
                var atCashier = customer.Phase is CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter;
                var bubbleY = atCashier ? 156.0 : Math.Max(112.0, cy - 120.0);
                RenderOrderBubble(ctx, cx, bubbleY, customer, tableCount);
                if (customer.Phase == CustomerPhase.SeatedWaiting)
                {
                    var barW = tableCount >= 6 ? 76.0 : 84.0;
                    RenderPatienceBar(ctx, cx - barW / 2.0, bubbleY + 42.0, barW, 11.0, customer);
                }
            }
        }

        // Vẽ mặt bàn gỗ, số bàn và các món đã giao lên trên thân dưới của khách ngồi bàn
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var tableWidth = tableCount switch
        {
            5 => 90.0,
            6 => 82.0,
            _ => 98.0
        };

        for (var i = 0; i < tableCount; i++)
        {
            var tableX = GetTableCenterX(i, tableCount);
            var customer = slots[i];
            var isHighlighted = customer is not null
                && ((ctx.Session.ServingInteraction.SelectedSlot is not null || ctx.Session.ServingInteraction.IsDragging)
                    || customer.IsWaitingToPay)
                && ctx.IsHovered(GetCustomerSlotHitbox(i, tableCount, customer));

            RenderTableForeground(ctx, tableX, tableWidth, i + 1, customer, isHighlighted);

            if (customer is { IsWaitingToPay: true })
            {
                RenderPaymentBubble(ctx, tableX, 120.0, customer, ctx.Session.ElapsedVisualTime);
            }
        }
    }

    private static (double X, double Y) ResolveCustomerPosition(CustomerState customer, double tableCenterX)
    {
        return customer.Phase switch
        {
            CustomerPhase.EnteringCounter => (
                CashierOrderSpotX + (1.0 - EaseOutCubic(customer.PhaseProgress)) * 45.0,
                CashierOrderSpotY + (1.0 - EaseOutCubic(customer.PhaseProgress)) * 22.0),
            CustomerPhase.OrderingAtCounter => (
                CashierOrderSpotX,
                CashierOrderSpotY - Math.Sin(customer.PhaseProgress * Math.PI * 2) * 2.5),
            CustomerPhase.WalkingToTable => (
                CashierOrderSpotX + (tableCenterX - CashierOrderSpotX) * EaseInOutCubic(customer.PhaseProgress),
                246.0 - Math.Abs(Math.Sin(customer.PhaseProgress * Math.PI * 4)) * 7.0),
            _ => (tableCenterX, 240.0)
        };
    }

    private static double EaseOutCubic(double t)
    {
        var clamped = Math.Clamp(t, 0, 1);
        return 1.0 - Math.Pow(1.0 - clamped, 3);
    }

    private static double EaseInOutCubic(double t)
    {
        var clamped = Math.Clamp(t, 0, 1);
        return clamped < 0.5
            ? 4 * clamped * clamped * clamped
            : 1 - Math.Pow(-2 * clamped + 2, 3) / 2;
    }

    private static void RenderTableChairBack(RenderContext ctx, double cx)
    {
        // Chân ghế & lưng ghế gỗ ấm cúng
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 26, 224, 52, 36, 10, "#C98D5B", "#8C5A3C", 1.8));
        ctx.Draw(RenderCommand.DrawRect(cx - 20, 258, 8, 30, "#A86D43", "#7C4D2B", 1.3));
        ctx.Draw(RenderCommand.DrawRect(cx + 12, 258, 8, 30, "#A86D43", "#7C4D2B", 1.3));
    }

    private static void RenderTableForeground(
        RenderContext ctx,
        double cx,
        double tableWidth,
        int tableNumber,
        CustomerState? customer,
        bool isHighlighted)
    {
        var halfW = tableWidth / 2.0;

        // Chân bàn gỗ
        ctx.Draw(RenderCommand.DrawRect(cx - 8, 304, 16, 34, "#8C5A3C", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 30, 332, 60, 9, 4, "#7C4D2B", "#5C3D2E", 1.4));

        // Mặt bàn gỗ
        var tableStroke = isHighlighted ? "#E07A5F" : customer is { IsWaitingToPay: true } ? "#4D8B52" : "#7C4D2B";
        var tableStrokeWidth = isHighlighted || customer is { IsWaitingToPay: true } ? 3.0 : 2.0;
        ctx.Draw(RenderCommand.DrawRoundRect(cx - halfW, 278, tableWidth, 28, 10, "#DFAC7C", tableStroke, tableStrokeWidth));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - halfW + 4, 282, tableWidth - 8, 10, 5, "#F2CFA9", alpha: 0.75));

        // Thẻ số bàn
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 24, 290, 48, 16, 5, "#5C3D2E"));
        ctx.Draw(RenderCommand.DrawText($"Bàn {tableNumber}", cx, 298, UiFont("700 10px"), "#FFF8EE", "center", "middle"));

        // Vẽ các món đã giao đặt lên mặt bàn
        if (customer is null || !customer.IsAtTable)
        {
            return;
        }

        var servedIndex = 0;
        foreach (var item in customer.Order.Items)
        {
            if (!item.IsCompleted)
            {
                continue;
            }

            var menu = MenuCatalog.GetMenuItem(item.MenuItemId);
            var itemX = servedIndex == 0 ? cx - 34 : cx + 34;
            RenderMiniMenuItemIcon(ctx, itemX, 272, menu, 0.52);
            servedIndex++;
        }
    }

    private static void RenderPaymentBubble(
        RenderContext ctx,
        double cx,
        double cy,
        CustomerState customer,
        double visualTime)
    {
        var bob = Math.Sin(visualTime * 6.0) * 3.0;
        var by = cy - 32.0 + bob;
        var hasChange = customer.ChangeDue > 0;

        ctx.Draw(RenderCommand.DrawRoundRect(cx - 64, by, 128, 66, 14, "#FFFDF5", hasChange ? "#E69138" : "#4D8B52", 2.4));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 56, by + 6, 112, 22, 8, hasChange ? "#F4B942" : "#7BC47F"));
        ctx.Draw(RenderCommand.DrawText("Tính tiền!", cx, by + 17, UiFont("700 12px"), "#3E271D", "center", "middle"));

        var payText = hasChange
            ? $"Đưa {CurrencyFormatter.FormatShortVnd(customer.PaidAmount)}"
            : $"Trả đủ {CurrencyFormatter.FormatShortVnd(customer.PaidAmount)}";
        ctx.Draw(RenderCommand.DrawText(payText, cx, by + 40, UiFont("700 12.5px"), "#5C3D2E", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(
            hasChange ? "Bấm để thối tiền" : "Bấm nhận tiền",
            cx, by + 56,
            UiFont("600 10px"),
            hasChange ? "#C85A32" : "#3B6E4C",
            "center",
            "middle"));
    }

    private static void RenderCustomerAvatar(RenderContext ctx, double cx, double cy, CustomerState customer)
    {
        string[] shirtColors = ["#6C9BCF", "#E07A5F", "#81B29A", "#B5838D"];
        string[] hairColors = ["#3D2B1F", "#5C3D2E", "#2B2D42", "#7F4F24"];
        var shirt = shirtColors[customer.AvatarVariant % shirtColors.Length];
        var hair = hairColors[customer.AvatarVariant % hairColors.Length];

        ctx.Draw(RenderCommand.DrawRoundRect(cx - 28, cy + 10, 56, 46, 16, shirt, "#5C3D2E", 2));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 12, 25, hair));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 8, 21.5, "#FDE2C8", "#5C3D2E", 2));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 13, 21.5, Math.PI, Math.PI * 2, null, 0, hair));

        ctx.Draw(RenderCommand.DrawCircle(cx - 7, cy - 8, 2.5, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 7, cy - 8, 2.5, "#3E271D"));

        if (customer.PatienceLevel == PatienceLevel.Green)
        {
            ctx.Draw(RenderCommand.DrawArc(cx, cy - 2, 6.5, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 2));
        }
        else if (customer.PatienceLevel == PatienceLevel.Yellow)
        {
            ctx.Draw(RenderCommand.DrawLine(cx - 5.5, cy + 2, cx + 5.5, cy + 2, "#3E271D", 2));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawArc(cx, cy + 5, 6.5, 1.15 * Math.PI, 1.85 * Math.PI, "#A8332A", 2));
        }
    }

    private static void RenderOrderBubble(
        RenderContext ctx,
        double cx,
        double cy,
        CustomerState customer,
        int tableCount)
    {
        var count = customer.Order.Items.Count;
        var atCashier = customer.Phase is CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter;
        var isCompactSixTable = !atCashier && tableCount >= 6;
        var width = count == 2
            ? (atCashier ? 128.0 : tableCount >= 6 ? 92.0 : tableCount == 5 ? 108.0 : 134.0)
            : (isCompactSixTable ? 88.0 : 98.0);
        var height = 76.0;
        var bubbleCx = atCashier && count == 2 ? Math.Min(cx, 198.0) : cx;
        var bx = bubbleCx - width / 2.0;
        var by = cy - height / 2.0;

        var waitingConfirm = customer.IsWaitingOrderConfirmation;
        var bubbleFill = waitingConfirm ? "#FFFDF5" : "#FFFFFF";
        var bubbleStroke = waitingConfirm ? "#E07A5F" : "#C8A98E";
        ctx.Draw(RenderCommand.DrawRoundRect(bx, by, width, height, 14, bubbleFill, bubbleStroke, waitingConfirm ? 2.6 : 2.0));

        var iconScale = count == 2 && isCompactSixTable ? 0.44 : count == 2 && tableCount == 5 ? 0.48 : 0.54;
        var nameFont = count == 2 && isCompactSixTable
            ? "700 8.2px"
            : count == 2 && (tableCount == 5 || atCashier)
                ? "700 9px"
                : "700 10px";

        for (var i = 0; i < count; i++)
        {
            var item = customer.Order.Items[i];
            var menu = MenuCatalog.GetMenuItem(item.MenuItemId);
            var itemCx = count == 1 ? bubbleCx : bx + width * (i == 0 ? 0.25 : 0.75);
            var itemCy = by + 27.0;

            RenderMiniMenuItemIcon(ctx, itemCx, itemCy, menu, iconScale);

            if (item.DrinkSize is { } size)
            {
                var badgeOffsetX = count == 2 && isCompactSixTable ? 14.0 : 16.5;
                RenderDrinkSizeBadge(ctx, itemCx - badgeOffsetX, itemCy - 12.0, size, radius: count == 2 && isCompactSixTable ? 8.0 : 9.0);
            }

            if (item.IsCompleted)
            {
                ctx.Draw(RenderCommand.DrawCircle(itemCx + 15, itemCy - 12, 9, "#4CAF50", "#FFFFFF", 1.5));
                ctx.Draw(RenderCommand.DrawLine(itemCx + 11.2, itemCy - 12, itemCx + 14.2, itemCy - 9.0, "#FFFFFF", 2.1));
                ctx.Draw(RenderCommand.DrawLine(itemCx + 14.2, itemCy - 9.0, itemCx + 19.0, itemCy - 15.0, "#FFFFFF", 2.1));
            }

            // Nhãn tên món gọn phía dưới icon (hiển thị cả lúc order tại quầy lẫn lúc ngồi bàn)
            var pillW = count == 1 ? width - 12.0 : width / 2.0 - 5.0;
            var pillFill = item.IsCompleted ? "#E8F5E9" : "#FAF0E4";
            var textColor = item.IsCompleted ? "#3B6E4C" : "#5C3D2E";
            var shortName = MenuCatalog.GetShortItemName(item.MenuItemId);
            ctx.Draw(RenderCommand.DrawRoundRect(itemCx - pillW / 2.0, by + 51.0, pillW, 18.0, 6, pillFill));
            ctx.Draw(RenderCommand.DrawText(shortName, itemCx, by + 60.0, UiFont(nameFont), textColor, "center", "middle"));
        }
    }

    private static void RenderDrinkSizeBadge(
        RenderContext ctx,
        double cx,
        double cy,
        DrinkSize size,
        double radius = 10.5)
    {
        var (fill, stroke, textColor) = size switch
        {
            DrinkSize.Small => ("#E3F2FD", "#5B9BD5", "#1F578A"),
            DrinkSize.Medium => ("#FFF0D6", "#E69138", "#9C5308"),
            DrinkSize.Large => ("#FCE4EC", "#D85A7F", "#8E2448"),
            _ => ("#FFF0D6", "#E69138", "#9C5308")
        };

        ctx.Draw(RenderCommand.DrawCircle(cx, cy, radius, fill, stroke, 1.5));
        ctx.Draw(RenderCommand.DrawText(
            MenuCatalog.GetDrinkSizeCode(size),
            cx,
            cy + 0.5,
            UiFont(radius >= 10.5 ? "700 11px" : radius >= 9.0 ? "700 9.5px" : "700 8.5px"),
            textColor,
            "center",
            "middle"));
    }

    private static void RenderPatienceBar(
        RenderContext ctx,
        double x,
        double y,
        double width,
        double height,
        CustomerState customer)
    {
        var fillColor = customer.PatienceLevel switch
        {
            PatienceLevel.Green => "#4CAF50",
            PatienceLevel.Yellow => "#F4B942",
            _ => "#E05A47"
        };

        RenderProgressBar(
            ctx,
            x,
            y,
            width,
            height,
            customer.PatienceRatio,
            fillColor,
            trackFill: "#E8D5C4",
            trackStroke: "#8C6249",
            trackRadius: 5,
            padding: 1);
    }

    private static void RenderMiniMenuItemIcon(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        if (menu.Category == MenuItemCategory.Drink)
        {
            RenderMiniDrinkIcon(ctx, cx, cy, menu, scale);
        }
        else
        {
            RenderMiniSnackIcon(ctx, cx, cy, menu, scale);
        }
    }

    private static void RenderMiniDrinkIcon(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        var cupW = 28 * scale;
        var cupH = 36 * scale;
        var cupLeft = cx - cupW / 2;
        var cupTop = cy - cupH / 2 + 4 * scale;

        ctx.Draw(RenderCommand.DrawLine(
            cx + 4 * scale, cy - 10 * scale,
            cx + 11 * scale, cy - 28 * scale,
            menu.AccentColor, Math.Max(2, 4 * scale)));
        ctx.Draw(RenderCommand.DrawRoundRect(
            cupLeft, cupTop,
            cupW, cupH, 6 * scale,
            menu.PrimaryColor, "#5C3D2E", 1.8));

        if (menu.Id == MenuCatalog.DrinkMilkCoffeeId)
        {
            // Lớp sữa đặc sánh béo dưới đáy ly cà phê sữa đá + đá viên
            ctx.Draw(RenderCommand.DrawRoundRect(
                cupLeft + 2 * scale, cupTop + cupH * 0.62,
                cupW - 4 * scale, cupH * 0.34, 4 * scale,
                "#F7E6C4", alpha: 0.92));
            ctx.Draw(RenderCommand.DrawRoundRect(
                cx - 7 * scale, cupTop + 7 * scale,
                7 * scale, 7 * scale, 1.5 * scale,
                "#E3F2FD", alpha: 0.72));
            ctx.Draw(RenderCommand.DrawRoundRect(
                cx + 1 * scale, cupTop + 10 * scale,
                6.5 * scale, 6.5 * scale, 1.5 * scale,
                "#E3F2FD", alpha: 0.68));
        }
        else if (menu.Id == MenuCatalog.DrinkBlackCoffeeId)
        {
            // Lớp crema nâu ấm + đá viên trong suốt cho cà phê đen đá
            ctx.Draw(RenderCommand.DrawRoundRect(
                cupLeft + 2 * scale, cupTop + 5 * scale,
                cupW - 4 * scale, 6 * scale, 2 * scale,
                "#8A5230", alpha: 0.75));
            ctx.Draw(RenderCommand.DrawRoundRect(
                cx - 6 * scale, cupTop + 10 * scale,
                7 * scale, 7 * scale, 1.5 * scale,
                "#D7F0FC", alpha: 0.62));
            ctx.Draw(RenderCommand.DrawRoundRect(
                cx + 2 * scale, cupTop + 15 * scale,
                6 * scale, 6 * scale, 1.5 * scale,
                "#D7F0FC", alpha: 0.56));
        }

        ctx.Draw(RenderCommand.DrawRoundRect(
            cupLeft - 2 * scale, cy - cupH / 2,
            cupW + 4 * scale, 9 * scale, 4 * scale,
            menu.SecondaryColor, "#5C3D2E", 1.5));
    }

    private static void RenderMiniSnackIcon(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(
            cx - 19 * scale, cy + 2 * scale,
            38 * scale, 16 * scale, 7 * scale,
            menu.SecondaryColor, "#5C3D2E", 1.6));

        var visual = GetSnackVisual(menu.Id);
        SnackShapeRenderers[visual.Shape](ctx, cx, cy, menu, scale);
    }

    private static void RenderSkeweredBallsDetails(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        ctx.Draw(RenderCommand.DrawLine(
            cx - 14 * scale, cy - 16 * scale,
            cx + 14 * scale, cy + 4 * scale,
            "#8C5A3C", Math.Max(1.5, 2.5 * scale)));

        (double Dx, double Dy, double R)[] balls = [(-8, -8, 7), (1, -2, 7), (9, -11, 6.5)];
        foreach (var (dx, dy, r) in balls)
        {
            ctx.Draw(RenderCommand.DrawCircle(cx + dx * scale, cy + dy * scale, r * scale, menu.PrimaryColor, "#8C5A3C", 1.5));
        }

        ctx.Draw(RenderCommand.DrawCircle(cx - 9 * scale, cy + 8 * scale, 3.5 * scale, menu.AccentColor));
    }

    private static void RenderFriesBoxDetails(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        (double Dx, double Dy, double W, double H)[] fries =
        [
            (-11, -16, 5, 22),
            (-4, -20, 5, 26),
            (3, -17, 5, 23),
            (9, -13, 4.5, 19)
        ];
        foreach (var (dx, dy, w, h) in fries)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(cx + dx * scale, cy + dy * scale, w * scale, h * scale, 2 * scale, menu.PrimaryColor, "#B87D14", 1.2));
        }

        ctx.Draw(RenderCommand.DrawRoundRect(cx - 14 * scale, cy - 2 * scale, 28 * scale, 18 * scale, 5 * scale, menu.AccentColor, "#5C3D2E", 1.4));
        ctx.Draw(RenderCommand.DrawCircle(cx - 4 * scale, cy - 12 * scale, 2 * scale, "#FFE5A3"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 5 * scale, cy - 10 * scale, 2 * scale, "#FFE5A3"));
    }

    private static void RenderMixedBowlDetails(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(
            cx - 15 * scale, cy - 12 * scale,
            30 * scale, 16 * scale, 6 * scale,
            menu.PrimaryColor, "#8C5A3C", 1.4));
        ctx.Draw(RenderCommand.DrawCircle(cx - 7 * scale, cy - 5 * scale, 4.2 * scale, menu.AccentColor));
        ctx.Draw(RenderCommand.DrawCircle(cx + 7 * scale, cy - 6 * scale, 4 * scale, "#FFFDF9", "#D7BEA8", 1));
        ctx.Draw(RenderCommand.DrawCircle(cx + 1 * scale, cy - 9 * scale, 3.5 * scale, "#D9534F"));
    }

    private static void RenderSausageSkewerDetails(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        // Que xiên gỗ + xúc xích chiên khứa giòn kèm sốt
        ctx.Draw(RenderCommand.DrawLine(
            cx - 15 * scale, cy + 5 * scale,
            cx + 15 * scale, cy - 15 * scale,
            "#8C5A3C", Math.Max(1.5, 2.4 * scale)));
        ctx.Draw(RenderCommand.DrawRoundRect(
            cx - 14 * scale, cy - 13 * scale,
            28 * scale, 13 * scale, 6.5 * scale,
            menu.PrimaryColor, "#7C2D1B", 1.5));
        // Vết khứa giòn trên thân xúc xích
        ctx.Draw(RenderCommand.DrawLine(cx - 6 * scale, cy - 11 * scale, cx - 3 * scale, cy - 2 * scale, "#7C2D1B", Math.Max(1.2, 1.8 * scale)));
        ctx.Draw(RenderCommand.DrawLine(cx + 1 * scale, cy - 11 * scale, cx + 4 * scale, cy - 2 * scale, "#7C2D1B", Math.Max(1.2, 1.8 * scale)));
        ctx.Draw(RenderCommand.DrawLine(cx + 8 * scale, cy - 11 * scale, cx + 10 * scale, cy - 3 * scale, "#7C2D1B", Math.Max(1.2, 1.8 * scale)));
        // Vệt sốt vàng/tương ớt bắt mắt
        ctx.Draw(RenderCommand.DrawCircle(cx - 8 * scale, cy - 7 * scale, 2.2 * scale, "#FFE082"));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 6 * scale, 2.2 * scale, "#FFE082"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 8 * scale, cy - 7 * scale, 2.2 * scale, "#FFE082"));
    }

    private static void RenderMangoCupDetails(
        RenderContext ctx,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        // Miếng xoài lắc vàng giòn trong ly + chấm muối ớt đỏ
        (double Dx, double Dy, double W, double H)[] slices =
        [
            (-11, -15, 7, 17),
            (-3, -18, 7.5, 20),
            (5, -14, 7, 16)
        ];
        foreach (var (dx, dy, w, h) in slices)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(
                cx + dx * scale, cy + dy * scale,
                w * scale, h * scale, 3 * scale,
                menu.PrimaryColor, "#B8860B", 1.3));
        }

        // Hạt muối ớt Tây Ninh & viền xanh lá xoài non
        ctx.Draw(RenderCommand.DrawCircle(cx - 7 * scale, cy - 8 * scale, 2.1 * scale, menu.AccentColor));
        ctx.Draw(RenderCommand.DrawCircle(cx + 1 * scale, cy - 11 * scale, 2.3 * scale, menu.AccentColor));
        ctx.Draw(RenderCommand.DrawCircle(cx + 8 * scale, cy - 7 * scale, 2.0 * scale, menu.AccentColor));
        ctx.Draw(RenderCommand.DrawCircle(cx - 1 * scale, cy - 4 * scale, 2.0 * scale, "#68B66D"));
    }
}
