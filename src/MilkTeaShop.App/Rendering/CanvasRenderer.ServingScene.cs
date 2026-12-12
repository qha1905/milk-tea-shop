using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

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
        new(HitboxIds.Ingredient(ingredientId), 44.0 + col * 128.0, 456.0 + row * 43.0, 118, 38);

    private static Hitbox GetDrinkCounterSlotHitbox(int slotIndex) =>
        new(HitboxIds.DrinkCounterSlot(slotIndex), 438.0 + slotIndex * 92.0, 466, 84, 108);

    private static Hitbox GetSnackButtonHitbox(SnackDeviceRenderConfig config, int index, string menuItemId) =>
        new(HitboxIds.SnackButton(menuItemId), 676.0 + index * 142.0, config.ButtonY, config.ButtonWidth, 48);

    private static Hitbox GetWarmingTraySlotHitbox(int slotIndex) =>
        new(HitboxIds.WarmingTraySlot(slotIndex), 974.0 + slotIndex * 90.0, 466, 80, 128);

    private static void RenderPlaying(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            RenderServingBackdrop(ctx);
        }

        RenderHud(ctx, showServingButtons: true);
        RenderCustomers(ctx);
        RenderDrinkStation(ctx);
        RenderSnackStation(ctx);

        if (ctx.ShouldDraw)
        {
            RenderFloatingTexts(ctx);
            RenderDraggedItem(ctx);
        }
    }

    private static void RenderServingBackdrop(RenderContext ctx)
    {
        ctx.Draw(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, 276, "#FFF8EE", "#F9E7D2"));

        ctx.Draw(RenderCommand.DrawRoundRect(70, 95, 190, 120, 14, "#DFF2F8", "#C8A98E", 3));
        ctx.Draw(RenderCommand.DrawLine(165, 95, 165, 215, "#C8A98E", 3));
        ctx.Draw(RenderCommand.DrawLine(70, 155, 260, 155, "#C8A98E", 3));
        ctx.Draw(RenderCommand.DrawRoundRect(980, 95, 230, 115, 12, "#5C3D2E", "#C8A98E", 3));
        ctx.Draw(RenderCommand.DrawText("MENU QUÁN", 1095, 125, UiFont("700 18px"), "#F7DFC2", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText("Trà sữa • Ăn vặt", 1095, 162, UiFont("500 16px"), "#FFF8EE", "center", "middle"));

        ctx.Draw(RenderCommand.DrawRect(0, 326, GameConstants.LogicalWidth, 26, "#D7A473", "#8C5A3C", 2));
        ctx.Draw(RenderCommand.DrawRect(0, 352, GameConstants.LogicalWidth, 18, "#B87D4B"));
        ctx.Draw(RenderCommand.DrawRect(0, 370, GameConstants.LogicalWidth, 350, "#F3DFC8"));

        ctx.Draw(RenderCommand.DrawRoundRect(28, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        ctx.Draw(RenderCommand.DrawText("Quầy Pha Chế (Drink Station)", 52, 418, UiFont("700 18px"), "#5C3D2E", "left", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(652, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        ctx.Draw(RenderCommand.DrawText("Quầy Ăn Vặt (Snack Station)", 676, 418, UiFont("700 18px"), "#5C3D2E", "left", "middle"));
    }

    private static void RenderHud(RenderContext ctx, bool showServingButtons)
    {
        if (ctx.ShouldDraw)
        {
            var session = ctx.Session;
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, 64, "#5C3D2E"));
            ctx.Draw(RenderCommand.DrawLine(0, 64, GameConstants.LogicalWidth, 64, "#3E271D", 2));

            ctx.Draw(RenderCommand.DrawRoundRect(24, 12, 130, 40, 12, "#7A523E"));
            ctx.Draw(RenderCommand.DrawText($"Ngày {session.Day}", 89, 32, UiFont("700 20px"), "#FFF8EE", "center", "middle"));

            var secondsText = $"{Math.Max(0, (int)Math.Ceiling(session.TimeRemaining))}s";
            var timerFill = session.TimeRemaining <= 15.0 ? "#E07A5F" : "#7A523E";
            ctx.Draw(RenderCommand.DrawRoundRect(172, 12, 130, 40, 12, timerFill));
            ctx.Draw(RenderCommand.DrawText(secondsText, 237, 32, UiFont("700 22px"), "#FFF8EE", "center", "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(320, 12, 150, 40, 12, "#4D8B52"));
            ctx.Draw(RenderCommand.DrawText($"${session.Money}", 395, 32, UiFont("700 22px"), "#FFFFFF", "center", "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(488, 12, 260, 40, 12, "#7A523E"));
            for (var i = 0; i < session.MaxReputation; i++)
            {
                var heartFill = i < session.Reputation ? "#FF6B6B" : "#4A3125";
                ctx.Draw(RenderCommand.DrawHeart(516 + i * 34, 32, 11, heartFill, "#FFF8EE", 1.2));
            }

            ctx.Draw(RenderCommand.DrawText(
                $"{session.Reputation}/{session.MaxReputation}",
                708, 32,
                UiFont("700 18px"),
                "#FFF8EE",
                "center",
                "middle"));
        }

        RenderHudMuteButton(ctx);
        if (!showServingButtons)
        {
            return;
        }

        RenderHudRecipeBookButton(ctx);
        RenderHudPauseButton(ctx);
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

        var iconX = RecipeBookHitbox.X + 16;
        var iconY = RecipeBookHitbox.Y + 11;
        ctx.Draw(RenderCommand.DrawRoundRect(iconX, iconY, 16, 18, 3, "#FFF8EE", "#3E271D", 1.4));
        ctx.Draw(RenderCommand.DrawLine(iconX + 5, iconY + 2, iconX + 5, iconY + 16, "#E07A5F", 1.6));
        ctx.Draw(RenderCommand.DrawLine(iconX + 8, iconY + 6, iconX + 13, iconY + 6, "#8C6249", 1.3));
        ctx.Draw(RenderCommand.DrawLine(iconX + 8, iconY + 10, iconX + 13, iconY + 10, "#8C6249", 1.3));
        ctx.Draw(RenderCommand.DrawText("Công thức", RecipeBookHitbox.X + 94, RecipeBookHitbox.Y + 20, UiFont("700 15px"), "#FFF8EE", "center", "middle"));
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

        ctx.Draw(RenderCommand.DrawText(isMuted ? "Âm: Tắt" : "Âm: Bật", MuteHitbox.X + 82, MuteHitbox.Y + 20, UiFont("700 15px"), "#FFF8EE", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawText("Tạm dừng", PauseHitbox.X + 70, PauseHitbox.Y + 20, UiFont("700 14.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderDrinkStation(RenderContext ctx)
    {
        RenderIngredientColumns(ctx);
        if (ctx.ShouldDraw)
        {
            RenderMixingCupPreview(ctx, 44, 594, 152, 82, ctx.Session.DrinkStation);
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
                ctx.Draw(RenderCommand.DrawText(IngredientGroupTitles[col], colX + 59, 440, UiFont("700 14px"), "#8C6249", "center", "middle"));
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
                ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 10, fill, stroke, isSelected ? 2.5 : 1.5));
                ctx.Draw(RenderCommand.DrawCircle(box.X + 16, box.Y + box.Height / 2, 8, ing.Color, ing.AccentColor, 1.5));
                ctx.Draw(RenderCommand.DrawText(ing.Name, box.X + 31, box.Y + box.Height / 2, UiFont("600 12.5px"), "#5C3D2E", "left", "middle"));
            }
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
        ctx.Draw(RenderCommand.DrawText("Ly đang chọn", x + width / 2, y + 14, UiFont("700 12px"), "#8C6249", "center", "middle"));

        string?[] selectedIds = [station.SelectedBaseId, station.SelectedMixId, station.SelectedToppingId];
        string[] slotLabels = ["Trà", "Nền", "Top"];
        for (var i = 0; i < 3; i++)
        {
            var cx = x + 30 + i * 46;
            var cy = y + 48;
            if (selectedIds[i] is { } id)
            {
                var ing = MenuCatalog.GetIngredient(id);
                ctx.Draw(RenderCommand.DrawCircle(cx, cy, 14, ing.Color, ing.AccentColor, 2));
            }
            else
            {
                ctx.Draw(RenderCommand.DrawCircle(cx, cy, 14, "#EFE4D8", "#D7BEA8", 1.5));
            }
            ctx.Draw(RenderCommand.DrawText(slotLabels[i], cx, y + 70, UiFont("600 10px"), "#8C6249", "center", "middle"));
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
        ctx.Draw(RenderCommand.DrawText("Xóa ly", ClearDrinkHitbox.X + ClearDrinkHitbox.Width / 2, ClearDrinkHitbox.Y + ClearDrinkHitbox.Height / 2, UiFont("700 14px"), "#9E3B2E", "center", "middle"));

        var brewDisabled = station.IsBrewing || station.DrinkCounterCount >= GameConstants.MaxDrinkCounterCapacity;
        var brewHover = !brewDisabled && ctx.IsHovered(BrewDrinkHitbox);
        var brewFill = brewDisabled ? "#D8CFC6" : brewHover ? "#68B66D" : "#7BC47F";
        var brewStroke = brewDisabled ? "#A89B8E" : "#4D8B52";
        ctx.Draw(RenderCommand.DrawRoundRect(BrewDrinkHitbox.X, BrewDrinkHitbox.Y, BrewDrinkHitbox.Width, BrewDrinkHitbox.Height, 10, brewFill, brewStroke, 2));
        ctx.Draw(RenderCommand.DrawText("Pha/Lắc", BrewDrinkHitbox.X + BrewDrinkHitbox.Width / 2, BrewDrinkHitbox.Y + BrewDrinkHitbox.Height / 2, UiFont("700 15px"), "#FFFFFF", "center", "middle"));

        if (station.IsBrewing)
        {
            RenderProgressBar(ctx, 206, 652, 216, 18, station.BrewProgress, "#7BC47F", label: "Đang lắc...");
        }
        else if (!string.IsNullOrEmpty(station.WarningMessage))
        {
            ctx.Draw(RenderCommand.DrawRoundRect(206, 648, 216, 26, 8, "#FDECEA", "#E05A47", 1.5));
            ctx.Draw(RenderCommand.DrawText(station.WarningMessage, 314, 661, UiFont("700 13px"), "#C0392B", "center", "middle"));
        }
    }

    private static void RenderDrinkCounterSlots(RenderContext ctx)
    {
        var station = ctx.Session.DrinkStation;
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawText($"Quầy ly ({station.DrinkCounterCount}/{GameConstants.MaxDrinkCounterCapacity})", 526, 448, UiFont("700 14px"), "#8C6249", "center", "middle"));
        }

        for (var i = 0; i < GameConstants.MaxDrinkCounterCapacity; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, i);
            var slotBox = GetDrinkCounterSlotHitbox(i);
            if (RenderTraySlotFrame(ctx, slotRef, slotBox, out var menu, out var isDragged))
            {
                if (!isDragged)
                {
                    RenderMiniMenuItemIcon(ctx, slotBox.X + slotBox.Width / 2, slotBox.Y + 46, menu!, 1.1);
                }
                ctx.Draw(RenderCommand.DrawText($"${menu!.Price}", slotBox.X + slotBox.Width / 2, slotBox.Y + 90, UiFont("700 12px"), "#5C3D2E", "center", "middle"));
            }
        }
    }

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
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X + 22, TrashHitbox.Y + 26, 26, 32, 4, "#C08573", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawRoundRect(TrashHitbox.X + 18, TrashHitbox.Y + 20, 34, 7, 3, "#A86D5B", "#5C3D2E", 1.5));
        ctx.Draw(RenderCommand.DrawLine(TrashHitbox.X + 30, TrashHitbox.Y + 32, TrashHitbox.X + 30, TrashHitbox.Y + 52, "#FFF8EE", 1.5));
        ctx.Draw(RenderCommand.DrawLine(TrashHitbox.X + 40, TrashHitbox.Y + 32, TrashHitbox.X + 40, TrashHitbox.Y + 52, "#FFF8EE", 1.5));
        ctx.Draw(RenderCommand.DrawText("Thùng rác", TrashHitbox.X + 112, TrashHitbox.Y + 41, UiFont("700 14px"), "#8C3B2E", "center", "middle"));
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
            ctx.Draw(RenderCommand.DrawText($"${menu.Price}", box.X + 34, box.Y + 34, UiFont("700 11px"), disabled ? "#9B8B7E" : "#4D8B52", "left", "middle"));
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
                1104, 448, UiFont("700 14px"), "#8C6249", "center", "middle"));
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
                ctx.Draw(RenderCommand.DrawText($"${menu.Price}", slotBox.X + slotBox.Width / 2, slotBox.Y + 106, UiFont("700 12px"), "#4D8B52", "center", "middle"));
            }
        }

        if (!ctx.ShouldDraw)
        {
            return;
        }

        ctx.Draw(RenderCommand.DrawRoundRect(974, 608, 260, 70, 12, "#FAF3EA", "#DEC3A8", 1.5));
        ctx.Draw(RenderCommand.DrawText(
            $"Đang nấu + Khay: {station.WarmingTrayCount + station.ActiveCookingCount}/{GameConstants.MaxWarmingTrayCapacity}",
            1104, 632, UiFont("700 13px"), "#5C3D2E", "center", "middle"));
        ctx.Draw(RenderCommand.DrawText(
            "Không cháy khét • Chọn để giao",
            1104, 656, UiFont("500 11px"), "#8C6249", "center", "middle"));
    }

    private static void RenderFloatingTexts(RenderContext ctx)
    {
        foreach (var text in ctx.Session.FloatingTexts)
        {
            ctx.Draw(RenderCommand.DrawText(
                text.Text,
                text.X,
                text.Y,
                UiFont("700 24px"),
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
        ctx.Draw(RenderCommand.DrawCircle(interaction.DragPointerX, interaction.DragPointerY, 30, "#FFFDF9", "#E07A5F", 2, 0.9));
        RenderMiniMenuItemIcon(ctx, interaction.DragPointerX, interaction.DragPointerY + 4, menu, 1.15);
    }
}
