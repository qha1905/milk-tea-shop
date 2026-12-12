namespace MilkTeaShop.App.Models;

/// <summary>
/// Dữ liệu tiến trình trò chơi được lưu đầu mỗi ngày dưới dạng JSON.
/// </summary>
public sealed record SaveData
{
    public int Day { get; init; }
    public int Money { get; init; }
    public int Reputation { get; init; }
    public int DrinkSpeedUpgradeLevel { get; init; }
    public int SnackSpeedUpgradeLevel { get; init; }
    public int PatienceUpgradeLevel { get; init; }
    public int ShopExpansionLevel { get; init; }
    public int TotalCustomersServed { get; init; }
    public int TotalOnlineOrdersCompleted { get; init; }
    public List<string> UnlockedMenuItemIds { get; init; } = [];
    public bool IsMuted { get; init; }
    public string? ActiveMusicTrackId { get; init; }
    public bool IsMusicPlaying { get; init; } = true;
}
