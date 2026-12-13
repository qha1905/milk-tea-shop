using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

public enum CustomerFeedbackKind
{
    WaitTimeout,
    WrongItem,
    WrongSize,
    ShipperTimeout,
    ShipperWrongItem,
    SlowServed,
    GreatServed,
    FastShipper
}

/// <summary>
/// Một lượt góp ý / đánh giá sao của khách hàng hoặc shipper bằng ngôn ngữ tự nhiên.
/// </summary>
public sealed record CustomerFeedbackEntry(
    int Id,
    string CustomerName,
    int Rating,
    string Comment,
    string OrderSummary,
    string TimeClock,
    int Day,
    bool IsAngryRoast);

/// <summary>
/// Kho câu thoại góp ý & "chửi quán" tự nhiên cho từng tình huống phục vụ.
/// </summary>
public static class CustomerFeedbackCatalog
{
    private static readonly string[] CustomerNames =
    [
        "Anh Tuấn", "Chị Linh", "Bé Mèo", "Bác Bảy", "Em Vy",
        "Anh Khang", "Cô Hạnh", "Bạn Minh", "Chị Thảo", "Khách Quen"
    ];

    private static readonly string[] WaitTimeoutRoasts =
    [
        "Quán làm ăn kiểu gì vậy trời?! Ngồi chờ muốn mọc rễ luôn mà chưa thấy ly {order} đâu!",
        "Order từ nãy giờ chưa có, nhân viên ngủ gật trong bếp hết rồi hả quán?!",
        "Đói mờ mắt luôn mà đợi cả buổi không ai thèm ngó, dẹp tiệm sớm đi nha!",
        "Tưởng quán chill ai dè chờ muốn xỉu, bực cả mình, không bao giờ quay lại!",
        "Khách ngồi chình ình đây mà làm lơ luôn, phục vụ kiểu gì kỳ cục vậy trời?!"
    ];

    private static readonly string[] WrongItemRoasts =
    [
        "Mắt mũi để đâu vậy quán?! Tui gọi {order} mà bưng cái gì ra đây trời!",
        "Ủa alo, pha nhầm hay cố tình trêu khách vậy? Sai bét hết rồi kìa!",
        "Làm ăn cẩu thả hết sức, order một đằng đưa một nẻo, mất hết cả hứng!",
        "Bán buôn kiểu gì mà khách kêu {order} lại đưa món khác vậy hả trời?!"
    ];

    private static readonly string[] WrongSizeRoasts =
    [
        "Trả tiền {order} đàng hoàng mà bưng sai size ra, tính ăn gian khách hả quán?!",
        "Nhìn cái ly mà tức á! Gọi rõ ràng {order} rồi còn làm nhầm size được!",
        "Ủa quán hết ly hay sao mà kêu {order} lại đưa size khác vậy trời?!"
    ];

    private static readonly string[] ShipperTimeoutRoasts =
    [
        "Shipper {brand} đứng chờ mốc meo ngoài nắng, quán làm chậm như rùa, tui hủy đơn nha!",
        "App nổ cả buổi không xong nổi {order}, tài xế bỏ cuốc luôn cho vừa lòng quán!",
        "Quán gì đâu mà để shipper {brand} đợi dài cổ, mất hết cả uy tín app!"
    ];

    private static readonly string[] ShipperWrongItemRoasts =
    [
        "Đưa sai đơn {order} cho shipper {brand} rồi kìa quán ơi, khách bom hàng là quán đền đó!",
        "Trời đất ơi nhìn kỹ bill giùm cái! Giao nhầm món cho shipper {brand} rồi!"
    ];

    private static readonly string[] SlowServedComments =
    [
        "{order} cũng tạm ổn mà chờ hơi lâu xíu nha quán, ráng nhanh tay hơn đi!",
        "Đợi hơi sốt ruột nhưng thôi uống được, cho 3 sao góp ý nhẹ.",
        "Nước ngon mà làm hơi chậm á quán, tăng tốc nha!"
    ];

    private static readonly string[] GreatServedComments =
    [
        "{order} ngon xỉu luôn, pha nhanh gọn, 10 điểm không có nhưng!",
        "Quán chill đúng nghĩa, nhạc hay mà đồ ăn thức uống chuẩn vị quá trời!",
        "Ủng hộ quán dài dài nha, vừa nhanh vừa nhiệt tình, 5 sao uy tín!",
        "Uống {order} xong tỉnh cả người, mai rủ thêm bạn qua tiếp!"
    ];

    private static readonly string[] FastShipperComments =
    [
        "Shipper {brand} nhận {order} cái rẹt, đóng gói cẩn thận, 5 sao!",
        "Quán lên đơn {brand} siêu tốc luôn, khách nhận hàng còn nóng hổi!"
    ];

    public static CustomerFeedbackEntry CreateEntry(
        GameSessionState session,
        CustomerFeedbackKind kind,
        string orderSummary,
        IRandomSource random,
        string? brandName = null,
        string? explicitName = null)
    {
        var name = explicitName ?? (brandName is not null
            ? $"Shipper {brandName}"
            : CustomerNames[random.NextInt(0, CustomerNames.Length)]);

        var (rating, pool) = kind switch
        {
            CustomerFeedbackKind.WaitTimeout => (1, WaitTimeoutRoasts),
            CustomerFeedbackKind.WrongItem => (1, WrongItemRoasts),
            CustomerFeedbackKind.WrongSize => (1, WrongSizeRoasts),
            CustomerFeedbackKind.ShipperTimeout => (1, ShipperTimeoutRoasts),
            CustomerFeedbackKind.ShipperWrongItem => (1, ShipperWrongItemRoasts),
            CustomerFeedbackKind.SlowServed => (3, SlowServedComments),
            CustomerFeedbackKind.FastShipper => (5, FastShipperComments),
            _ => (5, GreatServedComments)
        };

        var template = pool[random.NextInt(0, pool.Length)];
        var comment = template
            .Replace("{order}", orderSummary, StringComparison.Ordinal)
            .Replace("{brand}", brandName ?? "App", StringComparison.Ordinal);

        var entry = new CustomerFeedbackEntry(
            Id: session.NextFeedbackId++,
            CustomerName: name,
            Rating: rating,
            Comment: comment,
            OrderSummary: orderSummary,
            TimeClock: DayTimeClock.FormatClock(session.TimeRemaining),
            Day: session.Day,
            IsAngryRoast: rating <= 2);

        session.AddFeedback(entry);
        return entry;
    }

    public static string FormatOrderShortSummary(CustomerOrder order)
    {
        var parts = new string[order.Items.Count];
        for (var i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            var shortName = MenuCatalog.GetShortItemName(item.MenuItemId);
            parts[i] = item.DrinkSize is { } s ? $"{shortName} [{MenuCatalog.GetDrinkSizeCode(s)}]" : shortName;
        }

        return string.Join(" + ", parts);
    }
}
