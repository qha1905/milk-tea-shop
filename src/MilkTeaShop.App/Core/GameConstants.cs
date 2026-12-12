namespace MilkTeaShop.App.Core;

/// <summary>
/// Các hằng số logic cốt lõi của trò chơi (tọa độ 1280x720, chu kỳ ngày, uy tín).
/// </summary>
public static class GameConstants
{
    public const int LogicalWidth = 1280;
    public const int LogicalHeight = 720;
    public const double MaxDeltaTimeSeconds = 0.1;

    public const int InitialDay = 1;
    public const double ServingDurationSeconds = 90.0;
    public const int MaxReputation = 5;
}
