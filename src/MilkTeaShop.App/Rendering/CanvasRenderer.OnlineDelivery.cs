using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private const double OnlinePanelX = 916.0;
    private const double OnlinePanelY = 72.0;
    private const double OnlinePanelWidth = 166.0;
    private const double OnlinePanelHeight = 272.0;

    private static readonly Hitbox OnlineScrollUpHitbox = new(HitboxIds.OnlineScrollUpButton, OnlinePanelX + 114, OnlinePanelY + 6, 22, 20);
    private static readonly Hitbox OnlineScrollDownHitbox = new(HitboxIds.OnlineScrollDownButton, OnlinePanelX + 139, OnlinePanelY + 6, 22, 20);

    private static Hitbox GetOnlineOrderCardHitbox(int visualIndex) =>
        new(HitboxIds.OnlineOrderSlot(visualIndex), OnlinePanelX + 5.0, 108.0 + visualIndex * 116.0, OnlinePanelWidth - 10.0, 112.0);

    private static Hitbox GetOnlineOrderCardHitboxForSlot(int slotIndex, int visualIndex) =>
        new(HitboxIds.OnlineOrderSlot(slotIndex), OnlinePanelX + 5.0, 108.0 + visualIndex * 116.0, OnlinePanelWidth - 10.0, 112.0);

    private static Hitbox GetAcceptOnlineOrderHitbox(int slotIndex, int visualIndex) =>
        new(HitboxIds.AcceptOnlineOrder(slotIndex), OnlinePanelX + 10.0, 182.0 + visualIndex * 116.0, OnlinePanelWidth - 20.0, 34.0);

    private static void RenderOnlineDeliveryZone(RenderContext ctx)
    {
        var session = ctx.Session;
        var slots = session.OnlineOrderSlots;

        ctx.AddHitbox(OnlineScrollUpHitbox);
        ctx.AddHitbox(OnlineScrollDownHitbox);

        if (ctx.ShouldDraw)
        {
            // Khung Quầy Nhận Đơn Online thu gọn gọn gàng (x = 916..1082) + nút cuộn ▲/▼
            ctx.Draw(RenderCommand.DrawRoundRect(OnlinePanelX, OnlinePanelY, OnlinePanelWidth, OnlinePanelHeight, 14, "#F5FBFD", "#2B7A9B", 2.0));
            ctx.Draw(RenderCommand.DrawRoundRect(OnlinePanelX, OnlinePanelY, OnlinePanelWidth, 32, 12, "#1E5F7A", "#1E5F7A", 1));
            ctx.Draw(RenderCommand.DrawText($"SHIP ({session.ActiveOnlineOrderCount}/{slots.Length})", OnlinePanelX + 8, OnlinePanelY + 16, UiFont("700 11px"), "#FFFFFF", "left", "middle"));

            var upHover = ctx.IsHovered(OnlineScrollUpHitbox);
            var downHover = ctx.IsHovered(OnlineScrollDownHitbox);
            ctx.Draw(RenderCommand.DrawRoundRect(OnlineScrollUpHitbox.X, OnlineScrollUpHitbox.Y, OnlineScrollUpHitbox.Width, OnlineScrollUpHitbox.Height, 5, upHover ? "#4FA9CE" : "#3484A5"));
            ctx.Draw(RenderCommand.DrawText("▲", OnlineScrollUpHitbox.X + 11, OnlineScrollUpHitbox.Y + 10, UiFont("700 10px"), "#FFFFFF", "center", "middle"));
            ctx.Draw(RenderCommand.DrawRoundRect(OnlineScrollDownHitbox.X, OnlineScrollDownHitbox.Y, OnlineScrollDownHitbox.Width, OnlineScrollDownHitbox.Height, 5, downHover ? "#4FA9CE" : "#3484A5"));
            ctx.Draw(RenderCommand.DrawText("▼", OnlineScrollDownHitbox.X + 11, OnlineScrollDownHitbox.Y + 10, UiFont("700 10px"), "#FFFFFF", "center", "middle"));
        }

        var maxOffset = Math.Max(0, slots.Length - 2);
        var offset = Math.Clamp(session.OnlineOrderScrollOffset, 0, maxOffset);

        for (var v = 0; v < 2 && offset + v < slots.Length; v++)
        {
            var slotIndex = offset + v;
            var order = slots[slotIndex];
            var cardBox = GetOnlineOrderCardHitboxForSlot(slotIndex, v);

            if (order is null)
            {
                if (ctx.ShouldDraw)
                {
                    RenderEmptyOnlineSlot(ctx, cardBox, slotIndex);
                }
                continue;
            }

            if (order.IsPendingAccept)
            {
                var acceptBox = GetAcceptOnlineOrderHitbox(slotIndex, v);
                ctx.AddHitbox(acceptBox);
                if (ctx.ShouldDraw)
                {
                    RenderPendingOnlineOrderCard(ctx, cardBox, acceptBox, order);
                }
            }
            else
            {
                ctx.AddHitbox(cardBox);
                if (ctx.ShouldDraw)
                {
                    RenderShipperWaitingCard(ctx, cardBox, order);
                }
            }
        }
    }

    private static void RenderEmptyOnlineSlot(RenderContext ctx, Hitbox box, int slotIndex)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 11, "#FAF3EA", "#DEC3A8", 1.3));
        ctx.Draw(RenderCommand.DrawText(
            slotIndex == 0 ? "Quầy Shipper #1" : "Quầy Shipper #2",
            box.X + box.Width / 2.0,
            box.Y + 34,
            UiFont("700 11px"),
            "#9B816B",
            "center",
            "middle"));
        ctx.Draw(RenderCommand.DrawText(
            "Chờ đơn App nổ...",
            box.X + box.Width / 2.0,
            box.Y + 56,
            UiFont("600 10.5px"),
            "#B2967D",
            "center",
            "middle"));
        ctx.Draw(RenderCommand.DrawText(
            "Shopee • Grab • XanhSM • Be",
            box.X + box.Width / 2.0,
            box.Y + 80,
            UiFont("600 9px"),
            "#C2AA93",
            "center",
            "middle"));
    }

    private static void RenderPendingOnlineOrderCard(
        RenderContext ctx,
        Hitbox cardBox,
        Hitbox acceptBox,
        OnlineOrderState order)
    {
        var brand = DeliveryBrandCatalog.GetBrand(order.Brand);
        var pulse = 0.5 + 0.5 * Math.Sin(ctx.Session.ElapsedVisualTime * 8.0);
        var strokeWidth = 1.8 + pulse * 1.1;

        ctx.Draw(RenderCommand.DrawRoundRect(cardBox.X, cardBox.Y, cardBox.Width, cardBox.Height, 11, brand.SoftBgColor, brand.PrimaryColor, strokeWidth));

        // Dải thương hiệu + giá tiền
        ctx.Draw(RenderCommand.DrawRoundRect(cardBox.X + 6, cardBox.Y + 5, 82, 18, 6, brand.PrimaryColor));
        ctx.Draw(RenderCommand.DrawText(brand.Name, cardBox.X + 47, cardBox.Y + 14, UiFont("700 10px"), brand.BadgeTextColor, "center", "middle"));

        ctx.Draw(RenderCommand.DrawText(
            $"Mới! {CurrencyFormatter.FormatShortVnd(order.Order.TotalPrice)}",
            cardBox.X + cardBox.Width - 8,
            cardBox.Y + 14,
            UiFont("700 10px"),
            brand.DarkAccentColor,
            "right",
            "middle"));

        // Danh sách món của đơn online (gọn hơn để nhường chiều cao cho nút Nhận đơn to dễ bấm trên điện thoại)
        RenderOnlineOrderItemsList(ctx, cardBox.X + 8, cardBox.Y + 26, cardBox.Width - 16, order.Order, rowStep: 19.0, rowHeight: 16.5);

        // Thanh đếm ngược thời gian nhận đơn
        RenderProgressBar(
            ctx,
            cardBox.X + 8,
            cardBox.Y + 66,
            cardBox.Width - 16,
            6,
            order.AcceptRatio,
            brand.PrimaryColor,
            trackFill: "#E8D5C4",
            trackStroke: brand.DarkAccentColor,
            trackRadius: 3.0,
            padding: 1);

        // Nút Nhận đơn online phóng lớn dễ thao tác trên điện thoại
        var hovered = ctx.IsHovered(acceptBox);
        var btnFill = hovered ? brand.DarkAccentColor : brand.PrimaryColor;
        ctx.Draw(RenderCommand.DrawRoundRect(acceptBox.X, acceptBox.Y, acceptBox.Width, acceptBox.Height, 8, btnFill, "#FFFFFF", 1.5));
        ctx.Draw(RenderCommand.DrawText(
            "✓ Nhận đơn Online",
            acceptBox.X + acceptBox.Width / 2.0,
            acceptBox.Y + acceptBox.Height / 2.0,
            UiFont("700 11.5px"),
            brand.BadgeTextColor,
            "center",
            "middle"));
    }

    private static void RenderShipperWaitingCard(
        RenderContext ctx,
        Hitbox cardBox,
        OnlineOrderState order)
    {
        var brand = DeliveryBrandCatalog.GetBrand(order.Brand);
        var holdingItem = ctx.Session.ServingInteraction.SelectedSlot is not null
            || ctx.Session.ServingInteraction.IsDragging;
        var hovered = holdingItem && ctx.IsHovered(cardBox);

        var bgFill = hovered ? "#FFF4DE" : brand.SoftBgColor;
        var strokeColor = hovered ? "#E07A5F" : brand.PrimaryColor;
        var strokeWidth = hovered ? 3.0 : 2.0;

        ctx.Draw(RenderCommand.DrawRoundRect(cardBox.X, cardBox.Y, cardBox.Width, cardBox.Height, 11, bgFill, strokeColor, strokeWidth));

        // Model Shipper mặc đồng phục hãng + đội mũ bảo hiểm + đeo thùng giữ nhiệt
        var arriveSlide = (1.0 - EaseOutCubic(order.ArriveProgress)) * 22.0;
        var bob = Math.Sin(ctx.Session.ElapsedVisualTime * 5.0 + order.SlotIndex * 1.4) * 1.6;
        RenderShipperAvatar(ctx, cardBox.X + 33.0 + arriveSlide, cardBox.Y + 58.0 + bob, brand, order.PatienceLevel);

        // Cột thông tin đơn hàng bên phải Shipper
        var infoX = cardBox.X + 60.0;
        var infoW = cardBox.Width - 66.0;

        ctx.Draw(RenderCommand.DrawRoundRect(infoX, cardBox.Y + 6, 70, 18, 6, brand.PrimaryColor));
        ctx.Draw(RenderCommand.DrawText(brand.Name, infoX + 35, cardBox.Y + 15, UiFont("700 9.5px"), brand.BadgeTextColor, "center", "middle"));

        ctx.Draw(RenderCommand.DrawText(
            CurrencyFormatter.FormatShortVnd(order.Order.TotalPrice),
            cardBox.X + cardBox.Width - 7,
            cardBox.Y + 15,
            UiFont("700 10px"),
            "#3B6E4C",
            "right",
            "middle"));

        RenderOnlineOrderItemsList(ctx, infoX, cardBox.Y + 29, infoW, order.Order);

        // Nhãn trạng thái / gợi ý giao món + thanh kiên nhẫn Shipper
        var statusText = order.Phase == OnlineOrderPhase.ShipperArriving
            ? "Shipper đang tới..."
            : holdingItem
                ? "Thả/Bấm giao món!"
                : "Chờ lấy đơn (App)";
        ctx.Draw(RenderCommand.DrawText(
            statusText,
            infoX + infoW / 2.0,
            cardBox.Y + 86,
            UiFont("700 9px"),
            holdingItem ? "#C85A32" : brand.DarkAccentColor,
            "center",
            "middle"));

        var barFill = order.PatienceLevel switch
        {
            PatienceLevel.Green => "#4CAF50",
            PatienceLevel.Yellow => "#F4B942",
            _ => "#E05A47"
        };
        RenderProgressBar(
            ctx,
            cardBox.X + 8,
            cardBox.Y + 97,
            cardBox.Width - 16,
            9,
            order.PatienceRatio,
            barFill,
            trackFill: "#E8D5C4",
            trackStroke: "#8C6249",
            trackRadius: 4.5,
            padding: 1);
    }

    private static void RenderOnlineOrderItemsList(
        RenderContext ctx,
        double x,
        double startY,
        double width,
        CustomerOrder order,
        double rowStep = 21.0,
        double rowHeight = 18.0)
    {
        for (var i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            var menu = MenuCatalog.GetMenuItem(item.MenuItemId);
            var rowY = startY + i * rowStep;
            var midY = rowY + rowHeight / 2.0;

            ctx.Draw(RenderCommand.DrawRoundRect(
                x, rowY, width, rowHeight, 5,
                item.IsCompleted ? "#E8F5E9" : "#FFFFFF",
                item.IsCompleted ? "#4CAF50" : "#DEC3A8",
                1.0));

            ctx.Draw(RenderCommand.DrawCircle(x + 8.5, midY, 4.0, menu.PrimaryColor, "#5C3D2E", 1.0));

            var shortName = MenuCatalog.GetShortItemName(item.MenuItemId);
            var sizeSuffix = item.DrinkSize is { } s ? $" [{MenuCatalog.GetDrinkSizeCode(s)}]" : string.Empty;
            var label = item.IsCompleted ? $"{shortName}{sizeSuffix} ✓" : $"{shortName}{sizeSuffix}";
            ctx.Draw(RenderCommand.DrawText(
                label,
                x + 16.5,
                midY,
                UiFont("700 9.5px"),
                item.IsCompleted ? "#2E7D32" : "#5C3D2E",
                "left",
                "middle"));
        }
    }

    private static void RenderShipperAvatar(
        RenderContext ctx,
        double cx,
        double cy,
        DeliveryBrandDefinition brand,
        PatienceLevel patienceLevel)
    {
        // Thùng giữ nhiệt giao hàng vuông đeo sau lưng (in rõ mã thương hiệu SF / GF / SM / be)
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 27, cy - 6, 21, 28, 5, brand.PrimaryColor, brand.DarkAccentColor, 1.5));
        ctx.Draw(RenderCommand.DrawText(brand.ShortCode, cx - 17.5, cy + 8, UiFont("700 8px"), brand.BadgeTextColor, "center", "middle"));

        // Thân áo khoác đồng phục shipper
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 9, cy + 6, 27, 28, 9, brand.PrimaryColor, "#3E271D", 1.5));
        // Dải phản quang trước áo
        ctx.Draw(RenderCommand.DrawLine(cx - 7, cy + 20, cx + 16, cy + 20, "#FFFFFF", 2.0));

        // Đầu & khuôn mặt shipper
        ctx.Draw(RenderCommand.DrawCircle(cx + 4, cy - 7, 13.5, "#FDE2C8", "#5C3D2E", 1.5));

        // Mũ bảo hiểm 3/4 màu thương hiệu + kính chắn gió
        ctx.Draw(RenderCommand.DrawArc(cx + 4, cy - 11, 15.0, Math.PI, Math.PI * 2, "#3E271D", 1.5, brand.PrimaryColor));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 10, cy - 15, 29, 6, 3, brand.DarkAccentColor));
        // Chấm sáng kính mũ bảo hiểm
        ctx.Draw(RenderCommand.DrawRoundRect(cx + 1, cy - 22, 9, 4, 2, "#FFFFFF", alpha: 0.75));

        // Mắt & biểu cảm theo mức độ kiên nhẫn
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 6, 1.8, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 8, cy - 6, 1.8, "#3E271D"));

        if (patienceLevel == PatienceLevel.Green)
        {
            ctx.Draw(RenderCommand.DrawArc(cx + 4, cy - 2, 4.2, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 1.5));
        }
        else if (patienceLevel == PatienceLevel.Yellow)
        {
            ctx.Draw(RenderCommand.DrawLine(cx + 1, cy, cx + 7, cy, "#3E271D", 1.5));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawArc(cx + 4, cy + 2.5, 4.0, 1.15 * Math.PI, 1.85 * Math.PI, "#A8332A", 1.5));
        }
    }
}
