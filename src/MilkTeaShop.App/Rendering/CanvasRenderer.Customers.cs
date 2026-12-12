using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private enum SnackIconShape
    {
        SkeweredBalls,
        FriesBox,
        MixedBowl
    }

    private sealed record SnackVisualConfig(string ShortLabel, SnackIconShape Shape);

    private static readonly Dictionary<string, SnackVisualConfig> SnackVisualsById = new(StringComparer.Ordinal)
    {
        [MenuCatalog.SnackFriedFishBallsId] = new("Cá viên", SnackIconShape.SkeweredBalls),
        [MenuCatalog.SnackCheeseFriesId] = new("Khoai lắc", SnackIconShape.FriesBox),
        [MenuCatalog.SnackMixedRicePaperId] = new("Bánh tráng", SnackIconShape.MixedBowl)
    };

    private static readonly SnackVisualConfig DefaultSnackVisual = new("Bánh tráng", SnackIconShape.MixedBowl);

    private static readonly Dictionary<SnackIconShape, Action<RenderContext, double, double, MenuItemDefinition, double>> SnackShapeRenderers = new()
    {
        [SnackIconShape.SkeweredBalls] = RenderSkeweredBallsDetails,
        [SnackIconShape.FriesBox] = RenderFriesBoxDetails,
        [SnackIconShape.MixedBowl] = RenderMixedBowlDetails
    };

    private static SnackVisualConfig GetSnackVisual(string menuItemId) =>
        SnackVisualsById.TryGetValue(menuItemId, out var config) ? config : DefaultSnackVisual;

    private static Hitbox GetCustomerSlotHitbox(int slotIndex)
    {
        var centerX = 240.0 + slotIndex * 265.0;
        return new Hitbox(HitboxIds.CustomerSlot(slotIndex), centerX - 95, 92, 190, 238);
    }

    private static void RenderCustomers(RenderContext ctx)
    {
        var slots = ctx.Session.CustomerSlots;
        for (var i = 0; i < slots.Length; i++)
        {
            var customer = slots[i];
            if (customer is null)
            {
                continue;
            }

            var hitbox = GetCustomerSlotHitbox(i);
            ctx.AddHitbox(hitbox);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var ease = 1.0 - Math.Pow(1.0 - customer.EnterProgress, 3);
            var slideOffset = (1.0 - ease) * -90.0;
            var cx = hitbox.X + hitbox.Width / 2 + slideOffset;
            var cy = 266.0;

            RenderCustomerAvatar(ctx, cx, cy, customer);
            RenderOrderBubble(ctx, cx, 138.0, customer);
            RenderPatienceBar(ctx, cx - 54, 198.0, 108.0, 11.0, customer);
        }
    }

    private static void RenderCustomerAvatar(RenderContext ctx, double cx, double cy, CustomerState customer)
    {
        string[] shirtColors = ["#6C9BCF", "#E07A5F", "#81B29A", "#B5838D"];
        string[] hairColors = ["#3D2B1F", "#5C3D2E", "#2B2D42", "#7F4F24"];
        var shirt = shirtColors[customer.AvatarVariant % shirtColors.Length];
        var hair = hairColors[customer.AvatarVariant % hairColors.Length];

        ctx.Draw(RenderCommand.DrawRoundRect(cx - 32, cy + 12, 64, 52, 18, shirt, "#5C3D2E", 2));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 14, 28, hair));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 10, 24, "#FDE2C8", "#5C3D2E", 2));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 15, 24, Math.PI, Math.PI * 2, null, 0, hair));

        ctx.Draw(RenderCommand.DrawCircle(cx - 8, cy - 10, 2.8, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 8, cy - 10, 2.8, "#3E271D"));

        if (customer.PatienceLevel == PatienceLevel.Green)
        {
            ctx.Draw(RenderCommand.DrawArc(cx, cy - 3, 7, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 2));
        }
        else if (customer.PatienceLevel == PatienceLevel.Yellow)
        {
            ctx.Draw(RenderCommand.DrawLine(cx - 6, cy + 2, cx + 6, cy + 2, "#3E271D", 2));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawArc(cx, cy + 6, 7, 1.15 * Math.PI, 1.85 * Math.PI, "#A8332A", 2));
        }
    }

    private static void RenderOrderBubble(RenderContext ctx, double cx, double cy, CustomerState customer)
    {
        var count = customer.Order.Items.Count;
        var width = count == 2 ? 156.0 : 94.0;
        var height = 62.0;
        var bx = cx - width / 2;
        var by = cy - height / 2;

        ctx.Draw(RenderCommand.DrawRoundRect(bx, by, width, height, 14, "#FFFFFF", "#C8A98E", 2));

        for (var i = 0; i < count; i++)
        {
            var item = customer.Order.Items[i];
            var menu = MenuCatalog.GetMenuItem(item.MenuItemId);
            var itemCx = count == 1 ? cx : bx + 42 + i * 72;
            var itemCy = cy - 2;

            RenderMiniMenuItemIcon(ctx, itemCx, itemCy, menu, 0.62);

            if (item.IsCompleted)
            {
                ctx.Draw(RenderCommand.DrawCircle(itemCx + 15, itemCy - 12, 9, "#4CAF50", "#FFFFFF", 1.5));
                ctx.Draw(RenderCommand.DrawLine(itemCx + 11, itemCy - 12, itemCx + 14, itemCy - 9, "#FFFFFF", 2.2));
                ctx.Draw(RenderCommand.DrawLine(itemCx + 14, itemCy - 9, itemCx + 19, itemCy - 15, "#FFFFFF", 2.2));
            }
        }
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
        ctx.Draw(RenderCommand.DrawLine(
            cx + 4 * scale, cy - 10 * scale,
            cx + 11 * scale, cy - 28 * scale,
            menu.AccentColor, Math.Max(2, 4 * scale)));
        ctx.Draw(RenderCommand.DrawRoundRect(
            cx - cupW / 2, cy - cupH / 2 + 4 * scale,
            cupW, cupH, 6 * scale,
            menu.PrimaryColor, "#5C3D2E", 1.8));
        ctx.Draw(RenderCommand.DrawRoundRect(
            cx - cupW / 2 - 2 * scale, cy - cupH / 2,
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
}
