using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý chế biến song song tại Snack Station (Bếp Chiên, Quầy Trộn) và tự động đặt lên Warming Tray.
/// </summary>
public sealed class SnackStationSystem
{
    public static double GetCookDurationSeconds(double baseDurationSeconds, int snackSpeedUpgradeLevel) =>
        baseDurationSeconds * (1.0 - 0.15 * snackSpeedUpgradeLevel);

    public void Update(GameSessionState session, double deltaTime, List<SoundEvent> pendingSounds)
    {
        session.SyncExpansionCapacities();
        var station = session.SnackStation;
        UpdateDevice(station, station.Fryer, deltaTime, pendingSounds);
        UpdateDevice(station, station.Mixer, deltaTime, pendingSounds);
    }

    public bool TryStartCooking(GameSessionState session, string menuItemId, List<SoundEvent> pendingSounds)
    {
        if (!session.UnlockedMenuItemIds.Contains(menuItemId))
        {
            return false;
        }

        var recipe = MenuCatalog.FindSnackRecipe(menuItemId);
        if (recipe is null)
        {
            return false;
        }

        session.SyncExpansionCapacities();
        var station = session.SnackStation;
        var device = station.GetDevice(recipe.Device);
        if (device.IsCooking || station.IsTrayCapacityBlocked)
        {
            return false;
        }

        device.IsCooking = true;
        device.CookingMenuItemId = recipe.MenuItemId;
        device.CookElapsed = 0;
        device.CookDuration = GetCookDurationSeconds(recipe.BaseDurationSeconds, session.SnackSpeedUpgradeLevel);
        pendingSounds.Add(SoundEvent.Click);
        return true;
    }

    private static void UpdateDevice(
        SnackStationState station,
        SnackDeviceState device,
        double deltaTime,
        List<SoundEvent> pendingSounds)
    {
        if (!device.IsCooking)
        {
            return;
        }

        device.CookElapsed += deltaTime;
        if (device.CookElapsed + 1e-9 < device.CookDuration)
        {
            return;
        }

        PlaceFinishedSnackOnTray(station, device, pendingSounds);
    }

    private static void PlaceFinishedSnackOnTray(
        SnackStationState station,
        SnackDeviceState device,
        List<SoundEvent> pendingSounds)
    {
        var limit = Math.Min(station.TrayCapacity, station.WarmingTraySlots.Length);
        for (var i = 0; i < limit; i++)
        {
            if (station.WarmingTraySlots[i] is null)
            {
                station.WarmingTraySlots[i] = device.CookingMenuItemId;
                break;
            }
        }

        device.Reset();
        pendingSounds.Add(SoundEvent.ItemReady);
    }
}
