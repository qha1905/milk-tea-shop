using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

/// <summary>
/// Bộ dựng lệnh vẽ Canvas 2D thuần dữ liệu và danh sách hitbox trong không gian logic 1280x720.
/// </summary>
public sealed class CanvasRenderer
{
    private static readonly Hitbox NewGameHitbox = new(HitboxIds.NewGameButton, 500, 455, 280, 68);
    private static readonly Hitbox NextDayHitbox = new(HitboxIds.NextDayButton, 898, 620, 350, 64);

    public IReadOnlyList<Hitbox> GetMenuHitboxes() => [NewGameHitbox];

    public IReadOnlyList<Hitbox> GetShopHitboxes()
    {
        var hitboxes = new List<Hitbox>(UpgradeCatalog.AllUpgrades.Count + 1);
        for (var i = 0; i < UpgradeCatalog.AllUpgrades.Count; i++)
        {
            hitboxes.Add(GetUpgradeButtonHitbox(i, UpgradeCatalog.AllUpgrades[i].Id));
        }
        hitboxes.Add(NextDayHitbox);
        return hitboxes;
    }

    public IReadOnlyList<Hitbox> GetPlayingHitboxes(GameSessionState session)
    {
        var hitboxes = new List<Hitbox>();
        CollectCustomerHitboxes(hitboxes, session);
        CollectDrinkStationHitboxes(hitboxes, session);
        CollectSnackStationHitboxes(hitboxes, session);
        return hitboxes;
    }

    public RenderBatch Render(
        GameState state,
        GameSessionState session,
        InputState input,
        IReadOnlyList<SoundEvent> soundEvents)
    {
        var commands = new List<RenderCommand>();
        var hitboxes = new List<Hitbox>();

        if (state == GameState.Menu)
        {
            RenderMenu(commands, hitboxes, input);
        }
        else if (state == GameState.Playing)
        {
            RenderPlaying(commands, hitboxes, session, input);
        }
        else if (state == GameState.Shop)
        {
            RenderShop(commands, hitboxes, session, input);
        }

        return new RenderBatch(commands, hitboxes, soundEvents);
    }

    private static void RenderPlaying(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input)
    {
        // Nền tường quán ấm áp và khu vực khách đứng chờ
        commands.Add(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, 276, "#FFF8EE", "#F9E7D2"));

        // Cửa sổ & bảng trang trí tường quán
        commands.Add(RenderCommand.DrawRoundRect(70, 95, 190, 120, 14, "#DFF2F8", "#C8A98E", 3));
        commands.Add(RenderCommand.DrawLine(165, 95, 165, 215, "#C8A98E", 3));
        commands.Add(RenderCommand.DrawLine(70, 155, 260, 155, "#C8A98E", 3));
        commands.Add(RenderCommand.DrawRoundRect(980, 95, 230, 115, 12, "#5C3D2E", "#C8A98E", 3));
        commands.Add(RenderCommand.DrawText("MENU QUÁN", 1095, 125, "700 18px 'Segoe UI', 'Nunito', sans-serif", "#F7DFC2", "center", "middle"));
        commands.Add(RenderCommand.DrawText("Trà sữa • Ăn vặt", 1095, 162, "500 16px 'Segoe UI', 'Nunito', sans-serif", "#FFF8EE", "center", "middle"));

        // Quầy phục vụ chính ngăn cách khu khách và khu chế biến
        commands.Add(RenderCommand.DrawRect(0, 326, GameConstants.LogicalWidth, 26, "#D7A473", "#8C5A3C", 2));
        commands.Add(RenderCommand.DrawRect(0, 352, GameConstants.LogicalWidth, 18, "#B87D4B"));

        // Nền khu chế biến phía dưới quầy
        commands.Add(RenderCommand.DrawRect(0, 370, GameConstants.LogicalWidth, 350, "#F3DFC8"));

        // Khung 2 trạm chế biến (Drink Station + Drink Counter bên trái, Snack Station + Warming Tray bên phải)
        commands.Add(RenderCommand.DrawRoundRect(28, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        commands.Add(RenderCommand.DrawText("Quầy Pha Chế (Drink Station)", 52, 418, "700 18px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "left", "middle"));

        commands.Add(RenderCommand.DrawRoundRect(652, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        commands.Add(RenderCommand.DrawText("Quầy Ăn Vặt (Snack Station)", 676, 418, "700 18px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "left", "middle"));

        // Thanh HUD cạnh trên
        RenderHud(commands, session);

        // Khách hàng tại quầy (tối đa 4 slot)
        RenderCustomers(commands, hitboxes, session);

        // Khu vực Drink Station & Drink Counter
        RenderDrinkStation(commands, hitboxes, session, input);

        // Khu vực Snack Station & Warming Tray
        RenderSnackStation(commands, hitboxes, session, input);

        // Hiệu ứng chữ bay (FloatingText)
        RenderFloatingTexts(commands, session);

        // Món đang được kéo-thả theo con trỏ
        RenderDraggedItem(commands, session);
    }

    private static void CollectCustomerHitboxes(List<Hitbox> hitboxes, GameSessionState session)
    {
        for (var i = 0; i < session.CustomerSlots.Length; i++)
        {
            if (session.CustomerSlots[i] is not null)
            {
                hitboxes.Add(GetCustomerSlotHitbox(i));
            }
        }
    }

    private static readonly Hitbox ClearDrinkHitbox = new(HitboxIds.ClearDrinkButton, 206, 598, 98, 42);
    private static readonly Hitbox BrewDrinkHitbox = new(HitboxIds.BrewDrinkButton, 314, 598, 108, 42);
    private static readonly Hitbox TrashHitbox = new(HitboxIds.TrashButton, 438, 594, 176, 82);

    private static Hitbox GetDrinkCounterSlotHitbox(int slotIndex)
    {
        var x = 438.0 + slotIndex * 92.0;
        return new Hitbox(HitboxIds.DrinkCounterSlot(slotIndex), x, 466, 84, 108);
    }

    private static Hitbox GetSnackButtonHitbox(SnackDeviceType device, int index, string menuItemId)
    {
        var y = device == SnackDeviceType.Fryer ? 474.0 : 598.0;
        var x = 676.0 + index * 142.0;
        var width = device == SnackDeviceType.Fryer ? 138.0 : 172.0;
        return new Hitbox(HitboxIds.SnackButton(menuItemId), x, y, width, 48);
    }

    private static Hitbox GetWarmingTraySlotHitbox(int slotIndex)
    {
        var x = 974.0 + slotIndex * 90.0;
        return new Hitbox(HitboxIds.WarmingTraySlot(slotIndex), x, 466, 80, 128);
    }

    private static void CollectDrinkStationHitboxes(List<Hitbox> hitboxes, GameSessionState session)
    {
        IngredientGroup[] groups = [IngredientGroup.Base, IngredientGroup.Mix, IngredientGroup.Topping];
        for (var col = 0; col < groups.Length; col++)
        {
            var items = MenuCatalog.GetIngredientsForGroup(groups[col], session.UnlockedMenuItemIds);
            for (var row = 0; row < items.Count; row++)
            {
                hitboxes.Add(GetIngredientHitbox(items[row].Id, col, row));
            }
        }

        hitboxes.Add(ClearDrinkHitbox);
        hitboxes.Add(BrewDrinkHitbox);
        hitboxes.Add(TrashHitbox);

        for (var i = 0; i < GameConstants.MaxDrinkCounterCapacity; i++)
        {
            if (session.DrinkStation.DrinkCounterSlots[i] is not null)
            {
                hitboxes.Add(GetDrinkCounterSlotHitbox(i));
            }
        }
    }

    private static void CollectSnackStationHitboxes(List<Hitbox> hitboxes, GameSessionState session)
    {
        SnackDeviceType[] devices = [SnackDeviceType.Fryer, SnackDeviceType.Mixer];
        foreach (var device in devices)
        {
            var snacks = MenuCatalog.GetUnlockedSnacksForDevice(device, session.UnlockedMenuItemIds);
            for (var i = 0; i < snacks.Count; i++)
            {
                hitboxes.Add(GetSnackButtonHitbox(device, i, snacks[i].MenuItemId));
            }
        }

        for (var i = 0; i < GameConstants.MaxWarmingTrayCapacity; i++)
        {
            if (session.SnackStation.WarmingTraySlots[i] is not null)
            {
                hitboxes.Add(GetWarmingTraySlotHitbox(i));
            }
        }
    }

    private static Hitbox GetIngredientHitbox(string ingredientId, int col, int row)
    {
        var x = 44.0 + col * 128.0;
        var y = 456.0 + row * 43.0;
        return new Hitbox(HitboxIds.Ingredient(ingredientId), x, y, 118, 38);
    }

    private static void RenderDrinkStation(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input)
    {
        var station = session.DrinkStation;
        RenderIngredientColumns(commands, hitboxes, session, input, station);
        RenderMixingCupPreview(commands, 44, 594, 152, 82, station);
        RenderBrewControls(commands, hitboxes, input, station);
        RenderDrinkCounterSlots(commands, hitboxes, session);
        RenderTrashBin(commands, hitboxes, input, session.ServingInteraction);
    }

    private static void RenderIngredientColumns(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input,
        DrinkStationState station)
    {
        IngredientGroup[] groups = [IngredientGroup.Base, IngredientGroup.Mix, IngredientGroup.Topping];
        string[] groupTitles = ["Cốt trà", "Pha nền", "Topping"];

        for (var col = 0; col < groups.Length; col++)
        {
            var colX = 44.0 + col * 128.0;
            commands.Add(RenderCommand.DrawText(groupTitles[col], colX + 59, 440, "700 14px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));

            var items = MenuCatalog.GetIngredientsForGroup(groups[col], session.UnlockedMenuItemIds);
            for (var row = 0; row < items.Count; row++)
            {
                var ing = items[row];
                var box = GetIngredientHitbox(ing.Id, col, row);
                hitboxes.Add(box);

                var isSelected = ing.Group switch
                {
                    IngredientGroup.Base => station.SelectedBaseId == ing.Id,
                    IngredientGroup.Mix => station.SelectedMixId == ing.Id,
                    IngredientGroup.Topping => station.SelectedToppingId == ing.Id,
                    _ => false
                };

                var isHovered = box.Contains(input.PointerX, input.PointerY);
                var fill = isSelected ? "#FDE2B8" : isHovered ? "#FAF0E4" : "#FFF8EE";
                var stroke = isSelected ? "#E07A5F" : "#D7BEA8";
                commands.Add(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 10, fill, stroke, isSelected ? 2.5 : 1.5));
                commands.Add(RenderCommand.DrawCircle(box.X + 16, box.Y + box.Height / 2, 8, ing.Color, ing.AccentColor, 1.5));
                commands.Add(RenderCommand.DrawText(ing.Name, box.X + 31, box.Y + box.Height / 2, "600 12.5px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "left", "middle"));
            }
        }
    }

    private static void RenderBrewControls(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        InputState input,
        DrinkStationState station)
    {
        var clearHover = ClearDrinkHitbox.Contains(input.PointerX, input.PointerY);
        commands.Add(RenderCommand.DrawRoundRect(ClearDrinkHitbox.X, ClearDrinkHitbox.Y, ClearDrinkHitbox.Width, ClearDrinkHitbox.Height, 10, clearHover ? "#F4DDD6" : "#FCEAE4", "#D98A7C", 1.8));
        commands.Add(RenderCommand.DrawText("Xóa ly", ClearDrinkHitbox.X + ClearDrinkHitbox.Width / 2, ClearDrinkHitbox.Y + ClearDrinkHitbox.Height / 2, "700 14px 'Segoe UI', 'Nunito', sans-serif", "#9E3B2E", "center", "middle"));
        hitboxes.Add(ClearDrinkHitbox);

        var brewDisabled = station.IsBrewing || station.DrinkCounterCount >= GameConstants.MaxDrinkCounterCapacity;
        var brewHover = !brewDisabled && BrewDrinkHitbox.Contains(input.PointerX, input.PointerY);
        var brewFill = brewDisabled ? "#D8CFC6" : brewHover ? "#68B66D" : "#7BC47F";
        var brewStroke = brewDisabled ? "#A89B8E" : "#4D8B52";
        commands.Add(RenderCommand.DrawRoundRect(BrewDrinkHitbox.X, BrewDrinkHitbox.Y, BrewDrinkHitbox.Width, BrewDrinkHitbox.Height, 10, brewFill, brewStroke, 2));
        commands.Add(RenderCommand.DrawText("Pha/Lắc", BrewDrinkHitbox.X + BrewDrinkHitbox.Width / 2, BrewDrinkHitbox.Y + BrewDrinkHitbox.Height / 2, "700 15px 'Segoe UI', 'Nunito', sans-serif", "#FFFFFF", "center", "middle"));
        hitboxes.Add(BrewDrinkHitbox);

        if (station.IsBrewing)
        {
            commands.Add(RenderCommand.DrawRoundRect(206, 652, 216, 18, 8, "#EFE4D8", "#C8A98E", 1.5));
            var barW = Math.Max(0, 212 * station.BrewProgress);
            if (barW > 1)
            {
                commands.Add(RenderCommand.DrawRoundRect(208, 654, barW, 14, 6, "#7BC47F"));
            }
            commands.Add(RenderCommand.DrawText("Đang lắc...", 314, 661, "700 11px 'Segoe UI', 'Nunito', sans-serif", "#3E271D", "center", "middle"));
        }
        else if (!string.IsNullOrEmpty(station.WarningMessage))
        {
            commands.Add(RenderCommand.DrawRoundRect(206, 648, 216, 26, 8, "#FDECEA", "#E05A47", 1.5));
            commands.Add(RenderCommand.DrawText(station.WarningMessage, 314, 661, "700 13px 'Segoe UI', 'Nunito', sans-serif", "#C0392B", "center", "middle"));
        }
    }

    private static void RenderDrinkCounterSlots(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session)
    {
        var station = session.DrinkStation;
        commands.Add(RenderCommand.DrawText($"Quầy ly ({station.DrinkCounterCount}/{GameConstants.MaxDrinkCounterCapacity})", 526, 448, "700 14px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));
        for (var i = 0; i < GameConstants.MaxDrinkCounterCapacity; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, i);
            var slotBox = GetDrinkCounterSlotHitbox(i);
            if (RenderTraySlotFrame(commands, hitboxes, session, slotRef, slotBox, out var menu, out var isDragged))
            {
                if (!isDragged)
                {
                    RenderMiniMenuItemIcon(commands, slotBox.X + slotBox.Width / 2, slotBox.Y + 46, menu!, 1.1);
                }
                commands.Add(RenderCommand.DrawText($"${menu!.Price}", slotBox.X + slotBox.Width / 2, slotBox.Y + 90, "700 12px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "center", "middle"));
            }
        }
    }

    private static bool RenderTraySlotFrame(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        ServingSlotRef slotRef,
        Hitbox slotBox,
        out MenuItemDefinition? menu,
        out bool isDragged)
    {
        var interaction = session.ServingInteraction;
        var itemId = session.GetTraySlots(slotRef.Kind)[slotRef.SlotIndex];
        var isSelected = interaction.SelectedSlot == slotRef;
        isDragged = interaction.IsDragging && interaction.PressedSlot == slotRef;

        var slotFill = isSelected ? "#FDE2B8" : "#FAF3EA";
        var slotStroke = isSelected ? "#E07A5F" : "#D7BEA8";
        commands.Add(RenderCommand.DrawRoundRect(slotBox.X, slotBox.Y, slotBox.Width, slotBox.Height, 12, slotFill, slotStroke, isSelected ? 2.5 : 1.5));

        if (itemId is null)
        {
            menu = null;
            commands.Add(RenderCommand.DrawText("Trống", slotBox.X + slotBox.Width / 2, slotBox.Y + slotBox.Height / 2, "500 12px 'Segoe UI', 'Nunito', sans-serif", "#B99E86", "center", "middle"));
            return false;
        }

        hitboxes.Add(slotBox);
        menu = MenuCatalog.GetMenuItem(itemId);
        return true;
    }

    private static void RenderTrashBin(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        InputState input,
        ServingInteractionState interaction)
    {
        var trashHover = TrashHitbox.Contains(input.PointerX, input.PointerY);
        var trashActive = interaction.SelectedSlot is not null || interaction.IsDragging;
        var trashFill = trashHover && trashActive ? "#FADBD8" : "#F9EFEA";
        var trashStroke = trashHover && trashActive ? "#E05A47" : "#C8A98E";
        commands.Add(RenderCommand.DrawRoundRect(TrashHitbox.X, TrashHitbox.Y, TrashHitbox.Width, TrashHitbox.Height, 12, trashFill, trashStroke, trashHover ? 2.2 : 1.5));
        commands.Add(RenderCommand.DrawRoundRect(TrashHitbox.X + 22, TrashHitbox.Y + 26, 26, 32, 4, "#C08573", "#5C3D2E", 1.5));
        commands.Add(RenderCommand.DrawRoundRect(TrashHitbox.X + 18, TrashHitbox.Y + 20, 34, 7, 3, "#A86D5B", "#5C3D2E", 1.5));
        commands.Add(RenderCommand.DrawLine(TrashHitbox.X + 30, TrashHitbox.Y + 32, TrashHitbox.X + 30, TrashHitbox.Y + 52, "#FFF8EE", 1.5));
        commands.Add(RenderCommand.DrawLine(TrashHitbox.X + 40, TrashHitbox.Y + 32, TrashHitbox.X + 40, TrashHitbox.Y + 52, "#FFF8EE", 1.5));
        commands.Add(RenderCommand.DrawText("Thùng rác", TrashHitbox.X + 112, TrashHitbox.Y + 41, "700 14px 'Segoe UI', 'Nunito', sans-serif", "#8C3B2E", "center", "middle"));
        hitboxes.Add(TrashHitbox);
    }

    private static void RenderSnackStation(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input)
    {
        var station = session.SnackStation;
        RenderSnackDevice(commands, hitboxes, session, input, station, SnackDeviceType.Fryer, "Bếp Chiên", "Đang chiên...", 442, "#F4B942");
        RenderSnackDevice(commands, hitboxes, session, input, station, SnackDeviceType.Mixer, "Quầy Trộn", "Đang trộn...", 566, "#7BC47F");
        RenderWarmingTraySlots(commands, hitboxes, session);
    }

    private static void RenderSnackDevice(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input,
        SnackStationState station,
        SnackDeviceType deviceType,
        string title,
        string cookingLabel,
        double boxY,
        string progressFill)
    {
        var device = station.GetDevice(deviceType);
        commands.Add(RenderCommand.DrawRoundRect(666, boxY, 298, 112, 12, "#FAF3EA", "#DEC3A8", 1.5));
        commands.Add(RenderCommand.DrawText(title, 680, boxY + 16, "700 14px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "left", "middle"));

        var snacks = MenuCatalog.GetUnlockedSnacksForDevice(deviceType, session.UnlockedMenuItemIds);
        var disabled = device.IsCooking || station.IsTrayCapacityBlocked;

        for (var i = 0; i < snacks.Count; i++)
        {
            var menu = MenuCatalog.GetMenuItem(snacks[i].MenuItemId);
            var box = GetSnackButtonHitbox(deviceType, i, menu.Id);
            hitboxes.Add(box);

            var hovered = !disabled && box.Contains(input.PointerX, input.PointerY);
            var fill = disabled ? "#E8DFD5" : hovered ? "#FDE2B8" : "#FFF8EE";
            var stroke = disabled ? "#B9A99A" : "#D98E1F";
            commands.Add(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 10, fill, stroke, 1.8));
            RenderMiniSnackIcon(commands, box.X + 18, box.Y + box.Height / 2 + 2, menu, 0.50);
            var labelFont = deviceType == SnackDeviceType.Fryer
                ? "700 10px 'Segoe UI', 'Nunito', sans-serif"
                : "700 11px 'Segoe UI', 'Nunito', sans-serif";
            commands.Add(RenderCommand.DrawText(menu.Name, box.X + 34, box.Y + 17, labelFont, disabled ? "#8C7B6E" : "#5C3D2E", "left", "middle"));
            commands.Add(RenderCommand.DrawText($"${menu.Price}", box.X + 34, box.Y + 34, "700 11px 'Segoe UI', 'Nunito', sans-serif", disabled ? "#9B8B7E" : "#4D8B52", "left", "middle"));
        }

        var barX = 678.0;
        var barY = boxY + 86;
        var barW = 274.0;
        commands.Add(RenderCommand.DrawRoundRect(barX, barY, barW, 18, 8, "#EFE4D8", "#C8A98E", 1.5));

        if (device.IsCooking)
        {
            var fillW = Math.Max(0, (barW - 4) * device.Progress);
            if (fillW > 1)
            {
                commands.Add(RenderCommand.DrawRoundRect(barX + 2, barY + 2, fillW, 14, 6, progressFill));
            }
            commands.Add(RenderCommand.DrawText(cookingLabel, barX + barW / 2, barY + 9, "700 11px 'Segoe UI', 'Nunito', sans-serif", "#3E271D", "center", "middle"));
        }
        else
        {
            var idleLabel = station.IsTrayCapacityBlocked ? "Đầy khay (3/3)" : "Sẵn sàng";
            commands.Add(RenderCommand.DrawText(idleLabel, barX + barW / 2, barY + 9, "600 11px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));
        }
    }

    private static void RenderWarmingTraySlots(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session)
    {
        var station = session.SnackStation;
        commands.Add(RenderCommand.DrawText(
            $"Khay Giữ Nóng ({station.WarmingTrayCount}/{GameConstants.MaxWarmingTrayCapacity})",
            1104, 448, "700 14px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));

        for (var i = 0; i < GameConstants.MaxWarmingTrayCapacity; i++)
        {
            var slotRef = new ServingSlotRef(ServingTrayKind.WarmingTray, i);
            var slotBox = GetWarmingTraySlotHitbox(i);
            if (RenderTraySlotFrame(commands, hitboxes, session, slotRef, slotBox, out var menu, out var isDragged))
            {
                if (!isDragged)
                {
                    RenderMiniMenuItemIcon(commands, slotBox.X + slotBox.Width / 2, slotBox.Y + 46, menu!, 1.0);
                }
                var shortLabel = menu!.Id switch
                {
                    MenuCatalog.SnackFriedFishBallsId => "Cá viên",
                    MenuCatalog.SnackCheeseFriesId => "Khoai lắc",
                    _ => "Bánh tráng"
                };
                commands.Add(RenderCommand.DrawText(shortLabel, slotBox.X + slotBox.Width / 2, slotBox.Y + 86, "700 11px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "center", "middle"));
                commands.Add(RenderCommand.DrawText($"${menu.Price}", slotBox.X + slotBox.Width / 2, slotBox.Y + 106, "700 12px 'Segoe UI', 'Nunito', sans-serif", "#4D8B52", "center", "middle"));
            }
        }

        commands.Add(RenderCommand.DrawRoundRect(974, 608, 260, 70, 12, "#FAF3EA", "#DEC3A8", 1.5));
        commands.Add(RenderCommand.DrawText(
            $"Đang nấu + Khay: {station.WarmingTrayCount + station.ActiveCookingCount}/{GameConstants.MaxWarmingTrayCapacity}",
            1104, 632, "700 13px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "center", "middle"));
        commands.Add(RenderCommand.DrawText(
            "Không cháy khét • Chọn để giao",
            1104, 656, "500 11px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));
    }

    private static void RenderFloatingTexts(List<RenderCommand> commands, GameSessionState session)
    {
        foreach (var text in session.FloatingTexts)
        {
            commands.Add(RenderCommand.DrawText(
                text.Text,
                text.X,
                text.Y,
                "700 24px 'Segoe UI', 'Nunito', sans-serif",
                text.Color,
                "center",
                "middle",
                text.Alpha));
        }
    }

    private static void RenderDraggedItem(List<RenderCommand> commands, GameSessionState session)
    {
        var interaction = session.ServingInteraction;
        if (!interaction.IsDragging || interaction.PressedSlot is not { } slot)
        {
            return;
        }

        var itemId = session.GetTraySlots(slot.Kind)[slot.SlotIndex];
        if (itemId is null)
        {
            return;
        }

        var menu = MenuCatalog.GetMenuItem(itemId);
        commands.Add(RenderCommand.DrawCircle(interaction.DragPointerX, interaction.DragPointerY, 30, "#FFFDF9", "#E07A5F", 2, 0.9));
        RenderMiniMenuItemIcon(commands, interaction.DragPointerX, interaction.DragPointerY + 4, menu, 1.15);
    }

    private static void RenderMixingCupPreview(
        List<RenderCommand> commands,
        double x,
        double y,
        double width,
        double height,
        DrinkStationState station)
    {
        commands.Add(RenderCommand.DrawRoundRect(x, y, width, height, 12, "#FAF3EA", "#DEC3A8", 1.5));
        commands.Add(RenderCommand.DrawText("Ly đang chọn", x + width / 2, y + 14, "700 12px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));

        string?[] selectedIds = [station.SelectedBaseId, station.SelectedMixId, station.SelectedToppingId];
        string[] slotLabels = ["Trà", "Nền", "Top"];
        for (var i = 0; i < 3; i++)
        {
            var cx = x + 30 + i * 46;
            var cy = y + 48;
            if (selectedIds[i] is { } id)
            {
                var ing = MenuCatalog.GetIngredient(id);
                commands.Add(RenderCommand.DrawCircle(cx, cy, 14, ing.Color, ing.AccentColor, 2));
            }
            else
            {
                commands.Add(RenderCommand.DrawCircle(cx, cy, 14, "#EFE4D8", "#D7BEA8", 1.5));
            }
            commands.Add(RenderCommand.DrawText(slotLabels[i], cx, y + 70, "600 10px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "center", "middle"));
        }
    }

    private static Hitbox GetCustomerSlotHitbox(int slotIndex)
    {
        var centerX = 240.0 + slotIndex * 265.0;
        return new Hitbox(HitboxIds.CustomerSlot(slotIndex), centerX - 95, 92, 190, 238);
    }

    private static void RenderCustomers(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session)
    {
        for (var i = 0; i < session.CustomerSlots.Length; i++)
        {
            var customer = session.CustomerSlots[i];
            if (customer is null)
            {
                continue;
            }

            var hitbox = GetCustomerSlotHitbox(i);
            hitboxes.Add(hitbox);

            var ease = 1.0 - Math.Pow(1.0 - customer.EnterProgress, 3);
            var slideOffset = (1.0 - ease) * -90.0;
            var cx = hitbox.X + hitbox.Width / 2 + slideOffset;
            var cy = 266.0;

            RenderCustomerAvatar(commands, cx, cy, customer);
            RenderOrderBubble(commands, cx, 138.0, customer);
            RenderPatienceBar(commands, cx - 54, 198.0, 108.0, 11.0, customer);
        }
    }

    private static void RenderCustomerAvatar(
        List<RenderCommand> commands,
        double cx,
        double cy,
        CustomerState customer)
    {
        string[] shirtColors = ["#6C9BCF", "#E07A5F", "#81B29A", "#B5838D"];
        string[] hairColors = ["#3D2B1F", "#5C3D2E", "#2B2D42", "#7F4F24"];
        var shirt = shirtColors[customer.AvatarVariant % shirtColors.Length];
        var hair = hairColors[customer.AvatarVariant % hairColors.Length];

        // Thân áo
        commands.Add(RenderCommand.DrawRoundRect(cx - 32, cy + 12, 64, 52, 18, shirt, "#5C3D2E", 2));

        // Tóc sau & đầu
        commands.Add(RenderCommand.DrawCircle(cx, cy - 14, 28, hair));
        commands.Add(RenderCommand.DrawCircle(cx, cy - 10, 24, "#FDE2C8", "#5C3D2E", 2));

        // Tóc mái
        commands.Add(RenderCommand.DrawArc(cx, cy - 15, 24, Math.PI, Math.PI * 2, null, 0, hair));

        // Mắt & biểu cảm theo Patience
        commands.Add(RenderCommand.DrawCircle(cx - 8, cy - 10, 2.8, "#3E271D"));
        commands.Add(RenderCommand.DrawCircle(cx + 8, cy - 10, 2.8, "#3E271D"));

        if (customer.PatienceLevel == PatienceLevel.Green)
        {
            commands.Add(RenderCommand.DrawArc(cx, cy - 3, 7, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 2));
        }
        else if (customer.PatienceLevel == PatienceLevel.Yellow)
        {
            commands.Add(RenderCommand.DrawLine(cx - 6, cy + 2, cx + 6, cy + 2, "#3E271D", 2));
        }
        else
        {
            commands.Add(RenderCommand.DrawArc(cx, cy + 6, 7, 1.15 * Math.PI, 1.85 * Math.PI, "#A8332A", 2));
        }
    }

    private static void RenderOrderBubble(
        List<RenderCommand> commands,
        double cx,
        double cy,
        CustomerState customer)
    {
        var count = customer.Order.Items.Count;
        var width = count == 2 ? 156.0 : 94.0;
        var height = 62.0;
        var bx = cx - width / 2;
        var by = cy - height / 2;

        commands.Add(RenderCommand.DrawRoundRect(bx, by, width, height, 14, "#FFFFFF", "#C8A98E", 2));

        for (var i = 0; i < count; i++)
        {
            var item = customer.Order.Items[i];
            var menu = MenuCatalog.GetMenuItem(item.MenuItemId);
            var itemCx = count == 1 ? cx : bx + 42 + i * 72;
            var itemCy = cy - 2;

            RenderMiniMenuItemIcon(commands, itemCx, itemCy, menu, 0.62);

            if (item.IsCompleted)
            {
                // Tick xanh đánh dấu đã giao món này
                commands.Add(RenderCommand.DrawCircle(itemCx + 15, itemCy - 12, 9, "#4CAF50", "#FFFFFF", 1.5));
                commands.Add(RenderCommand.DrawLine(itemCx + 11, itemCy - 12, itemCx + 14, itemCy - 9, "#FFFFFF", 2.2));
                commands.Add(RenderCommand.DrawLine(itemCx + 14, itemCy - 9, itemCx + 19, itemCy - 15, "#FFFFFF", 2.2));
            }
        }
    }

    private static void RenderMiniMenuItemIcon(
        List<RenderCommand> commands,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        if (menu.Category == MenuItemCategory.Drink)
        {
            RenderMiniDrinkIcon(commands, cx, cy, menu, scale);
        }
        else
        {
            RenderMiniSnackIcon(commands, cx, cy, menu, scale);
        }
    }

    private static void RenderMiniDrinkIcon(
        List<RenderCommand> commands,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        var cupW = 28 * scale;
        var cupH = 36 * scale;
        commands.Add(RenderCommand.DrawLine(
            cx + 4 * scale, cy - 10 * scale,
            cx + 11 * scale, cy - 28 * scale,
            menu.AccentColor, Math.Max(2, 4 * scale)));
        commands.Add(RenderCommand.DrawRoundRect(
            cx - cupW / 2, cy - cupH / 2 + 4 * scale,
            cupW, cupH, 6 * scale,
            menu.PrimaryColor, "#5C3D2E", 1.8));
        commands.Add(RenderCommand.DrawRoundRect(
            cx - cupW / 2 - 2 * scale, cy - cupH / 2,
            cupW + 4 * scale, 9 * scale, 4 * scale,
            menu.SecondaryColor, "#5C3D2E", 1.5));
    }

    private static void RenderMiniSnackIcon(
        List<RenderCommand> commands,
        double cx,
        double cy,
        MenuItemDefinition menu,
        double scale)
    {
        // Đĩa/tô lót món ăn vặt
        commands.Add(RenderCommand.DrawRoundRect(
            cx - 19 * scale, cy + 2 * scale,
            38 * scale, 16 * scale, 7 * scale,
            menu.SecondaryColor, "#5C3D2E", 1.6));

        if (menu.Id == MenuCatalog.SnackFriedFishBallsId)
        {
            // Que xiên & 3 viên cá viên chiên vàng ươm + tương ớt
            commands.Add(RenderCommand.DrawLine(
                cx - 14 * scale, cy - 16 * scale,
                cx + 14 * scale, cy + 4 * scale,
                "#8C5A3C", Math.Max(1.5, 2.5 * scale)));
            commands.Add(RenderCommand.DrawCircle(cx - 8 * scale, cy - 8 * scale, 7 * scale, menu.PrimaryColor, "#8C5A3C", 1.5));
            commands.Add(RenderCommand.DrawCircle(cx + 1 * scale, cy - 2 * scale, 7 * scale, menu.PrimaryColor, "#8C5A3C", 1.5));
            commands.Add(RenderCommand.DrawCircle(cx + 9 * scale, cy - 11 * scale, 6.5 * scale, menu.PrimaryColor, "#8C5A3C", 1.5));
            commands.Add(RenderCommand.DrawCircle(cx - 9 * scale, cy + 8 * scale, 3.5 * scale, menu.AccentColor));
            return;
        }

        if (menu.Id == MenuCatalog.SnackCheeseFriesId)
        {
            // Hộp đỏ đựng các thanh khoai tây chiên vàng giòn rắc bột phô mai
            commands.Add(RenderCommand.DrawRoundRect(cx - 11 * scale, cy - 16 * scale, 5 * scale, 22 * scale, 2 * scale, menu.PrimaryColor, "#B87D14", 1.2));
            commands.Add(RenderCommand.DrawRoundRect(cx - 4 * scale, cy - 20 * scale, 5 * scale, 26 * scale, 2 * scale, menu.PrimaryColor, "#B87D14", 1.2));
            commands.Add(RenderCommand.DrawRoundRect(cx + 3 * scale, cy - 17 * scale, 5 * scale, 23 * scale, 2 * scale, menu.PrimaryColor, "#B87D14", 1.2));
            commands.Add(RenderCommand.DrawRoundRect(cx + 9 * scale, cy - 13 * scale, 4.5 * scale, 19 * scale, 2 * scale, menu.PrimaryColor, "#B87D14", 1.2));
            commands.Add(RenderCommand.DrawRoundRect(cx - 14 * scale, cy - 2 * scale, 28 * scale, 18 * scale, 5 * scale, menu.AccentColor, "#5C3D2E", 1.4));
            commands.Add(RenderCommand.DrawCircle(cx - 4 * scale, cy - 12 * scale, 2 * scale, "#FFE5A3"));
            commands.Add(RenderCommand.DrawCircle(cx + 5 * scale, cy - 10 * scale, 2 * scale, "#FFE5A3"));
            return;
        }

        // Bánh tráng trộn: tô trộn với sợi bánh tráng, rau răm & trứng cút/sa tế
        commands.Add(RenderCommand.DrawRoundRect(
            cx - 15 * scale, cy - 12 * scale,
            30 * scale, 16 * scale, 6 * scale,
            menu.PrimaryColor, "#8C5A3C", 1.4));
        commands.Add(RenderCommand.DrawCircle(cx - 7 * scale, cy - 5 * scale, 4.2 * scale, menu.AccentColor));
        commands.Add(RenderCommand.DrawCircle(cx + 7 * scale, cy - 6 * scale, 4 * scale, "#FFFDF9", "#D7BEA8", 1));
        commands.Add(RenderCommand.DrawCircle(cx + 1 * scale, cy - 9 * scale, 3.5 * scale, "#D9534F"));
    }

    private static void RenderPatienceBar(
        List<RenderCommand> commands,
        double x,
        double y,
        double width,
        double height,
        CustomerState customer)
    {
        commands.Add(RenderCommand.DrawRoundRect(x, y, width, height, 5, "#E8D5C4", "#8C6249", 1.5));

        var fillColor = customer.PatienceLevel switch
        {
            PatienceLevel.Green => "#4CAF50",
            PatienceLevel.Yellow => "#F4B942",
            _ => "#E05A47"
        };

        var fillWidth = Math.Max(0, (width - 2) * customer.PatienceRatio);
        if (fillWidth > 0.5)
        {
            commands.Add(RenderCommand.DrawRoundRect(x + 1, y + 1, fillWidth, height - 2, 4, fillColor));
        }
    }

    private static void RenderHud(List<RenderCommand> commands, GameSessionState session)
    {
        commands.Add(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, 64, "#5C3D2E"));
        commands.Add(RenderCommand.DrawLine(0, 64, GameConstants.LogicalWidth, 64, "#3E271D", 2));

        // Ngày
        commands.Add(RenderCommand.DrawRoundRect(24, 12, 130, 40, 12, "#7A523E"));
        commands.Add(RenderCommand.DrawText($"Ngày {session.Day}", 89, 32, "700 20px 'Segoe UI', 'Nunito', sans-serif", "#FFF8EE", "center", "middle"));

        // Đồng hồ đếm ngược
        var secondsText = $"{Math.Max(0, (int)Math.Ceiling(session.TimeRemaining))}s";
        var timerFill = session.TimeRemaining <= 15.0 ? "#E07A5F" : "#7A523E";
        commands.Add(RenderCommand.DrawRoundRect(172, 12, 130, 40, 12, timerFill));
        commands.Add(RenderCommand.DrawText(secondsText, 237, 32, "700 22px 'Segoe UI', 'Nunito', sans-serif", "#FFF8EE", "center", "middle"));

        // Tiền
        commands.Add(RenderCommand.DrawRoundRect(320, 12, 150, 40, 12, "#4D8B52"));
        commands.Add(RenderCommand.DrawText($"${session.Money}", 395, 32, "700 22px 'Segoe UI', 'Nunito', sans-serif", "#FFFFFF", "center", "middle"));

        // Reputation (5/5 Tim)
        commands.Add(RenderCommand.DrawRoundRect(488, 12, 260, 40, 12, "#7A523E"));
        for (var i = 0; i < session.MaxReputation; i++)
        {
            var heartFill = i < session.Reputation ? "#FF6B6B" : "#4A3125";
            commands.Add(RenderCommand.DrawHeart(516 + i * 34, 32, 11, heartFill, "#FFF8EE", 1.2));
        }

        commands.Add(RenderCommand.DrawText(
            $"{session.Reputation}/{session.MaxReputation}",
            708,
            32,
            "700 18px 'Segoe UI', 'Nunito', sans-serif",
            "#FFF8EE",
            "center",
            "middle"));
    }

    private static void RenderShop(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input)
    {
        commands.Add(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, GameConstants.LogicalHeight - 64, "#FFF6E9", "#F7DFC2"));
        RenderHud(commands, session);

        RenderDaySummaryPanel(commands, session);
        RenderShopUpgrades(commands, hitboxes, session, input);

        // Thanh trạng thái dưới cùng & nút Bắt đầu ngày tiếp theo
        commands.Add(RenderCommand.DrawRoundRect(32, 620, 840, 64, 16, "#FFFDF9", "#DEC3A8", 2));
        commands.Add(RenderCommand.DrawText(
            $"Thực đơn đang mở: {session.UnlockedMenuItemIds.Count}/{MenuCatalog.AllMenuItems.Count} món • Sẵn sàng nâng cấp cho ngày mới",
            60,
            652,
            "600 16px 'Segoe UI', 'Nunito', sans-serif",
            "#5C3D2E",
            "left",
            "middle"));

        var nextHovered = NextDayHitbox.Contains(input.PointerX, input.PointerY);
        var nextFill = nextHovered ? "#68B66D" : "#7BC47F";
        var nextY = nextHovered && input.IsPointerDown ? NextDayHitbox.Y + 2 : NextDayHitbox.Y;
        commands.Add(RenderCommand.DrawRoundRect(NextDayHitbox.X, nextY + 4, NextDayHitbox.Width, NextDayHitbox.Height, 16, "#4D8B52"));
        commands.Add(RenderCommand.DrawRoundRect(NextDayHitbox.X, nextY, NextDayHitbox.Width, NextDayHitbox.Height, 16, nextFill, "#4D8B52", 2));
        commands.Add(RenderCommand.DrawText(
            "Bắt đầu ngày tiếp theo",
            NextDayHitbox.X + NextDayHitbox.Width / 2,
            nextY + NextDayHitbox.Height / 2,
            "700 22px 'Segoe UI', 'Nunito', sans-serif",
            "#FFFFFF",
            "center",
            "middle"));
        hitboxes.Add(NextDayHitbox);
    }

    private static void RenderDaySummaryPanel(List<RenderCommand> commands, GameSessionState session)
    {
        commands.Add(RenderCommand.DrawRoundRect(32, 84, 310, 516, 20, "#FFFDF9", "#DEC3A8", 2.5));
        commands.Add(RenderCommand.DrawRoundRect(32, 84, 310, 64, 20, "#F4DFC8", "#DEC3A8", 2));
        commands.Add(RenderCommand.DrawText(
            $"Tổng kết Ngày {session.Day}",
            187,
            116,
            "700 22px 'Segoe UI', 'Nunito', sans-serif",
            "#5C3D2E",
            "center",
            "middle"));

        RenderSummaryStatCard(commands, 52, 172, "Doanh thu ngày (gồm Tip)", $"${session.DayRevenue}", "#4D8B52", "#EDF7EE");
        RenderSummaryStatCard(commands, 52, 276, "Khách phục vụ thành công", $"{session.CustomersServed}", "#5C3D2E", "#FAF3EA");
        RenderSummaryStatCard(commands, 52, 380, "Khách bỏ đi", $"{session.CustomersLost}", session.CustomersLost > 0 ? "#C0392B" : "#5C3D2E", "#FDF2F0");

        var repHint = session.Reputation < session.MaxReputation
            ? "Sang ngày mới: hồi +1 Tim uy tín"
            : "Uy tín đang ở mức tối đa (5/5)";
        commands.Add(RenderCommand.DrawRoundRect(52, 496, 270, 76, 14, "#FFF6E9", "#E5C6A8", 1.5));
        commands.Add(RenderCommand.DrawText(
            repHint,
            187,
            534,
            "600 14px 'Segoe UI', 'Nunito', sans-serif",
            "#8C6249",
            "center",
            "middle"));
    }

    private static void RenderSummaryStatCard(
        List<RenderCommand> commands,
        double x,
        double y,
        string label,
        string value,
        string valueColor,
        string fill)
    {
        commands.Add(RenderCommand.DrawRoundRect(x, y, 270, 86, 14, fill, "#E5C6A8", 1.5));
        commands.Add(RenderCommand.DrawText(label, x + 16, y + 26, "600 13px 'Segoe UI', 'Nunito', sans-serif", "#8C6249", "left", "middle"));
        commands.Add(RenderCommand.DrawText(value, x + 16, y + 58, "700 26px 'Segoe UI', 'Nunito', sans-serif", valueColor, "left", "middle"));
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

    private static void RenderShopUpgrades(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input)
    {
        commands.Add(RenderCommand.DrawRoundRect(366, 84, 882, 42, 14, "#FFFDF9", "#DEC3A8", 2));
        commands.Add(RenderCommand.DrawText(
            "Cửa Hàng Nâng Cấp & Mở Khóa Thực Đơn",
            386,
            105,
            "700 18px 'Segoe UI', 'Nunito', sans-serif",
            "#5C3D2E",
            "left",
            "middle"));
        commands.Add(RenderCommand.DrawText(
            $"Tiền hiện có: ${session.Money}",
            1228,
            105,
            "700 17px 'Segoe UI', 'Nunito', sans-serif",
            "#4D8B52",
            "right",
            "middle"));

        for (var i = 0; i < UpgradeCatalog.AllUpgrades.Count; i++)
        {
            RenderUpgradeCard(commands, hitboxes, session, input, i, UpgradeCatalog.AllUpgrades[i]);
        }
    }

    private static void RenderUpgradeCard(
        List<RenderCommand> commands,
        List<Hitbox> hitboxes,
        GameSessionState session,
        InputState input,
        int index,
        UpgradeDefinition upgrade)
    {
        var (cardX, cardY, cardW, cardH) = GetUpgradeCardBounds(index);
        var level = UpgradeCatalog.GetCurrentLevel(session, upgrade);
        var nextPrice = UpgradeCatalog.GetNextPrice(session, upgrade);
        var isMaxed = nextPrice is null;
        var canAfford = nextPrice is not null && session.Money >= nextPrice.Value;

        commands.Add(RenderCommand.DrawRoundRect(cardX, cardY, cardW, cardH, 18, "#FFFDF9", isMaxed ? "#81B29A" : "#DEC3A8", 2));
        commands.Add(RenderCommand.DrawCircle(cardX + 26, cardY + 30, 11, upgrade.AccentColor, "#5C3D2E", 1.5));
        commands.Add(RenderCommand.DrawText(
            upgrade.Name,
            cardX + 46,
            cardY + 30,
            "700 14px 'Segoe UI', 'Nunito', sans-serif",
            "#5C3D2E",
            "left",
            "middle"));

        commands.Add(RenderCommand.DrawRoundRect(cardX + 16, cardY + 54, 88, 26, 10, "#FAF3EA", "#DEC3A8", 1.2));
        commands.Add(RenderCommand.DrawText(
            $"Cấp {level}/{upgrade.MaxLevel}",
            cardX + 60,
            cardY + 67,
            "700 12px 'Segoe UI', 'Nunito', sans-serif",
            "#8C6249",
            "center",
            "middle"));

        commands.Add(RenderCommand.DrawText(
            upgrade.EffectDescription,
            cardX + 16,
            cardY + 106,
            "500 12px 'Segoe UI', 'Nunito', sans-serif",
            "#6E4F3D",
            "left",
            "middle"));

        var buttonBox = GetUpgradeButtonHitbox(index, upgrade.Id);
        hitboxes.Add(buttonBox);

        var (btnText, btnFill, btnStroke, btnTextColor) = ResolveUpgradeButtonStyle(
            upgrade,
            nextPrice,
            canAfford,
            buttonBox.Contains(input.PointerX, input.PointerY));

        commands.Add(RenderCommand.DrawRoundRect(buttonBox.X, buttonBox.Y, buttonBox.Width, buttonBox.Height, 12, btnFill, btnStroke, 1.8));
        commands.Add(RenderCommand.DrawText(
            btnText,
            buttonBox.X + buttonBox.Width / 2,
            buttonBox.Y + buttonBox.Height / 2,
            "700 14px 'Segoe UI', 'Nunito', sans-serif",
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

    private static void RenderMenu(List<RenderCommand> commands, List<Hitbox> hitboxes, InputState input)
    {
        // Nền Flat/Cozy ấm áp
        commands.Add(RenderCommand.DrawGradientRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#FFF6E9", "#F7DFC2"));

        // Mái hiên sọc pastel phía trên
        RenderAwning(commands, 0, 0, GameConstants.LogicalWidth, 68, 16, "#E07A5F", "#FFF8EE");

        // Thẻ trung tâm
        commands.Add(RenderCommand.DrawRoundRect(270, 125, 740, 465, 28, "#FFFDF9", "#E5C6A8", 3));

        // Biểu tượng ly trà sữa minh họa thủ tục
        RenderCozyMilkTeaIllustration(commands, 640, 235);

        // Tiêu đề & mô tả ngắn
        commands.Add(RenderCommand.DrawText(
            "Quán Trà Sữa & Ăn Vặt",
            640, 345,
            "700 44px 'Segoe UI', 'Nunito', sans-serif",
            "#5C3D2E",
            "center",
            "middle"));

        commands.Add(RenderCommand.DrawText(
            "Pha trà sữa chuẩn vị • Chế biến ăn vặt nóng giòn • Phục vụ khách hàng mỗi ngày",
            640, 398,
            "500 18px 'Segoe UI', 'Nunito', sans-serif",
            "#8C6249",
            "center",
            "middle"));

        // Nút Chơi mới với phản hồi hover
        var isHovered = NewGameHitbox.Contains(input.PointerX, input.PointerY);
        var buttonFill = isHovered ? "#68B66D" : "#7BC47F";
        var buttonY = isHovered && input.IsPointerDown ? NewGameHitbox.Y + 2 : NewGameHitbox.Y;

        commands.Add(RenderCommand.DrawRoundRect(
            NewGameHitbox.X, buttonY + 5, NewGameHitbox.Width, NewGameHitbox.Height, 18, "#4D8B52"));
        commands.Add(RenderCommand.DrawRoundRect(
            NewGameHitbox.X, buttonY, NewGameHitbox.Width, NewGameHitbox.Height, 18, buttonFill, "#4D8B52", 2));
        commands.Add(RenderCommand.DrawText(
            "Chơi mới",
            NewGameHitbox.X + NewGameHitbox.Width / 2,
            buttonY + NewGameHitbox.Height / 2,
            "700 26px 'Segoe UI', 'Nunito', sans-serif",
            "#FFFFFF",
            "center",
            "middle"));

        hitboxes.Add(NewGameHitbox);
    }

    private static void RenderAwning(
        List<RenderCommand> commands,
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
            commands.Add(RenderCommand.DrawRect(x + i * stripeWidth, y, stripeWidth + 0.5, height, color));
            commands.Add(RenderCommand.DrawCircle(x + (i + 0.5) * stripeWidth, y + height, stripeWidth / 2, color));
        }
    }

    private static void RenderCozyMilkTeaIllustration(List<RenderCommand> commands, double cx, double cy)
    {
        // Đĩa lót tròn pastel
        commands.Add(RenderCommand.DrawCircle(cx, cy, 56, "#FDE8CD", "#E5C6A8", 2));

        // Ống hút
        commands.Add(RenderCommand.DrawLine(cx + 8, cy - 18, cx + 22, cy - 58, "#E07A5F", 7));

        // Thân ly trà sữa
        commands.Add(RenderCommand.DrawRoundRect(cx - 26, cy - 22, 52, 64, 12, "#D9A066", "#5C3D2E", 3));

        // Nắp kem cheese / bọt sữa
        commands.Add(RenderCommand.DrawRoundRect(cx - 29, cy - 30, 58, 16, 8, "#FFFDF9", "#5C3D2E", 2.5));

        // Trân châu dưới đáy ly
        commands.Add(RenderCommand.DrawCircle(cx - 12, cy + 28, 5, "#4A2C2A"));
        commands.Add(RenderCommand.DrawCircle(cx, cy + 31, 5, "#4A2C2A"));
        commands.Add(RenderCommand.DrawCircle(cx + 12, cy + 28, 5, "#4A2C2A"));
    }
}
