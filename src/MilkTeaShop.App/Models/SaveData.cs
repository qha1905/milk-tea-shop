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

/// <summary>
/// Bản lưu tự động giữa ngày (tiền, đồng hồ, uy tín, doanh thu, trạng thái Shop) để thoát ra vào lại không bị mất tiến trình.
/// </summary>
public sealed record MidDaySaveData
{
    public int Day { get; init; }
    public int Money { get; init; }
    public int Reputation { get; init; }
    public double TimeRemaining { get; init; }
    public int DayRevenue { get; init; }
    public int CustomersServed { get; init; }
    public int TotalCustomersServed { get; init; }
    public int OnlineOrdersCompleted { get; init; }
    public int TotalOnlineOrdersCompleted { get; init; }
    public int CustomersLost { get; init; }
    public bool IsInShop { get; init; }
    public int DrinkSpeedUpgradeLevel { get; init; }
    public int SnackSpeedUpgradeLevel { get; init; }
    public int PatienceUpgradeLevel { get; init; }
    public int ShopExpansionLevel { get; init; }
    public List<string> UnlockedMenuItemIds { get; init; } = [];
    public bool IsMuted { get; init; }
    public string? ActiveMusicTrackId { get; init; }
    public bool IsMusicPlaying { get; init; } = true;
}
