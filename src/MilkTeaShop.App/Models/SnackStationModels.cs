using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Trạng thái một thiết bị chế biến tại Snack Station (Bếp Chiên hoặc Quầy Trộn).
/// </summary>
public sealed class SnackDeviceState
{
    public SnackDeviceState(SnackDeviceType deviceType)
    {
        DeviceType = deviceType;
    }

    public SnackDeviceType DeviceType { get; }
    public bool IsCooking { get; set; }
    public string? CookingMenuItemId { get; set; }
    public double CookElapsed { get; set; }
    public double CookDuration { get; set; }

    public double Progress =>
        IsCooking && CookDuration > 0 ? Math.Clamp(CookElapsed / CookDuration, 0, 1) : 0;

    public void Reset()
    {
        IsCooking = false;
        CookingMenuItemId = null;
        CookElapsed = 0;
        CookDuration = 0;
    }
}

/// <summary>
/// Trạng thái khu vực Snack Station (Bếp Chiên, Quầy Trộn) và Warming Tray dùng chung (tối đa 3 phần).
/// </summary>
public sealed class SnackStationState
{
    public SnackDeviceState Fryer { get; } = new(SnackDeviceType.Fryer);
    public SnackDeviceState Mixer { get; } = new(SnackDeviceType.Mixer);

    public string?[] WarmingTraySlots { get; } = new string?[GameConstants.MaxWarmingTrayCapacity];
    public int TrayCapacity { get; set; } = GameConstants.BaseWarmingTrayCapacity;
    public int WarmingTrayCount => WarmingTraySlots.Count(s => s is not null);
    public int ActiveCookingCount => (Fryer.IsCooking ? 1 : 0) + (Mixer.IsCooking ? 1 : 0);

    public bool IsTrayCapacityBlocked =>
        WarmingTrayCount + ActiveCookingCount >= TrayCapacity;

    public int? SelectedTraySlot { get; set; }

    public SnackDeviceState GetDevice(SnackDeviceType device) =>
        device == SnackDeviceType.Fryer ? Fryer : Mixer;

    public void Reset()
    {
        Fryer.Reset();
        Mixer.Reset();
        Array.Clear(WarmingTraySlots);
        SelectedTraySlot = null;
    }
}
