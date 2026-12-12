namespace MilkTeaShop.App.Core;

/// <summary>
/// Quy đổi đồng hồ phục vụ 180 giây thành giờ hoạt động trong ngày (08:00 sáng -> 21:00 tối).
/// </summary>
public static class DayTimeClock
{
    public const int OpenHour = 8;
    public const int CloseHour = 21;
    public const int TotalWorkMinutes = (CloseHour - OpenHour) * 60; // 780 phút (13 tiếng)

    public static double GetDayProgress(double timeRemaining) =>
        Math.Clamp(1.0 - (timeRemaining / GameConstants.ServingDurationSeconds), 0.0, 1.0);

    public static int GetInGameTotalMinutes(double timeRemaining)
    {
        var progress = GetDayProgress(timeRemaining);
        var elapsedMinutes = (int)Math.Round(progress * TotalWorkMinutes, MidpointRounding.AwayFromZero);
        return Math.Clamp(OpenHour * 60 + elapsedMinutes, OpenHour * 60, CloseHour * 60);
    }

    public static string FormatClock(double timeRemaining)
    {
        var totalMinutes = GetInGameTotalMinutes(timeRemaining);
        var hour = totalMinutes / 60;
        var minute = totalMinutes % 60;
        return $"{hour:00}:{minute:00}";
    }

    public static string GetDayPhaseLabel(double timeRemaining)
    {
        var hour = GetInGameTotalMinutes(timeRemaining) / 60;
        return hour switch
        {
            < 11 => "Sáng",
            < 14 => "Trưa",
            < 17 => "Chiều",
            < 19 => "Hoàng hôn",
            _ => "Tối"
        };
    }
}
