using System.Globalization;

namespace MilkTeaShop.App.Core;

/// <summary>
/// Định dạng tiền tệ Việt Nam Đồng (VND) nhất quán cho toàn bộ giao diện và hóa đơn.
/// </summary>
public static class CurrencyFormatter
{
    public static string FormatVnd(int amount) =>
        $"{amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.')}đ";

    public static string FormatShortVnd(int amount)
    {
        if (amount == 0)
        {
            return "0đ";
        }

        if (amount % 1000 == 0)
        {
            return $"{amount / 1000}k";
        }

        return FormatVnd(amount);
    }
}
