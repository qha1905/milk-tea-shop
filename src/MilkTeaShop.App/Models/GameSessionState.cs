using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Dữ liệu phiên chơi hiện tại của quán (Ngày, Tiền, Reputation, đồng hồ Serving Phase).
/// </summary>
public sealed class GameSessionState
{
    public int Day { get; set; } = GameConstants.InitialDay;
    public int Money { get; set; }
    public int Reputation { get; set; } = GameConstants.MaxReputation;
    public int MaxReputation { get; set; } = GameConstants.MaxReputation;
    public double TimeRemaining { get; set; } = GameConstants.ServingDurationSeconds;

    public void ResetNewRun()
    {
        Day = GameConstants.InitialDay;
        Money = 0;
        MaxReputation = GameConstants.MaxReputation;
        Reputation = GameConstants.MaxReputation;
        TimeRemaining = GameConstants.ServingDurationSeconds;
    }
}
