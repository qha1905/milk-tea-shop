using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Dữ liệu phiên chơi hiện tại của quán (Ngày, Tiền, Reputation, đồng hồ Serving Phase, khách hàng).
/// </summary>
public sealed class GameSessionState
{
    public int Day { get; set; } = GameConstants.InitialDay;
    public int Money { get; set; }
    public int Reputation { get; set; } = GameConstants.MaxReputation;
    public int MaxReputation { get; set; } = GameConstants.MaxReputation;
    public double TimeRemaining { get; set; } = GameConstants.ServingDurationSeconds;

    public int DrinkSpeedUpgradeLevel { get; set; }
    public int PatienceUpgradeLevel { get; set; }
    public int CustomersServed { get; set; }
    public int CustomersLost { get; set; }
    public int DayRevenue { get; set; }

    public HashSet<string> UnlockedMenuItemIds { get; } =
    [
        MenuCatalog.DrinkPearlMilkTeaId,
        MenuCatalog.DrinkPeachTeaId
    ];

    public CustomerState?[] CustomerSlots { get; } = new CustomerState?[GameConstants.MaxCustomerSlots];
    public double CustomerSpawnTimer { get; set; } = GameConstants.FirstCustomerSpawnDelaySeconds;
    public DrinkStationState DrinkStation { get; } = new();
    public List<FloatingTextState> FloatingTexts { get; } = [];

    public void ResetNewRun()
    {
        Day = GameConstants.InitialDay;
        Money = 0;
        MaxReputation = GameConstants.MaxReputation;
        Reputation = GameConstants.MaxReputation;
        DrinkSpeedUpgradeLevel = 0;
        PatienceUpgradeLevel = 0;

        UnlockedMenuItemIds.Clear();
        UnlockedMenuItemIds.Add(MenuCatalog.DrinkPearlMilkTeaId);
        UnlockedMenuItemIds.Add(MenuCatalog.DrinkPeachTeaId);

        ResetForDay();
    }

    public void ResetForDay()
    {
        TimeRemaining = GameConstants.ServingDurationSeconds;
        CustomersServed = 0;
        CustomersLost = 0;
        DayRevenue = 0;
        Array.Clear(CustomerSlots);
        CustomerSpawnTimer = GameConstants.FirstCustomerSpawnDelaySeconds;
        DrinkStation.Reset();
        FloatingTexts.Clear();
    }
}
