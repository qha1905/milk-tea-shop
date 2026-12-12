namespace MilkTeaShop.App.Models;

/// <summary>
/// Các thương hiệu ứng dụng giao đồ ăn đối tác cử shipper đến quán nhận đơn online.
/// </summary>
public enum DeliveryBrand
{
    ShopeeFood,
    GrabFood,
    XanhSM,
    BeFood
}

/// <summary>
/// Vòng đời một đơn đặt hàng online qua ứng dụng giao đồ ăn.
/// </summary>
public enum OnlineOrderPhase
{
    PendingAccept,
    ShipperArriving,
    ShipperWaiting
}

/// <summary>
/// Bộ nhận diện thương hiệu (tên, mã đơn, màu đồng phục/thùng giao hàng) của từng hãng shipper.
/// </summary>
public sealed record DeliveryBrandDefinition(
    DeliveryBrand Brand,
    string Name,
    string ShortCode,
    string PrimaryColor,
    string SoftBgColor,
    string DarkAccentColor,
    string BadgeTextColor);

/// <summary>
/// Danh mục các thương hiệu shipper giao hàng online phổ biến tại Việt Nam.
/// </summary>
public static class DeliveryBrandCatalog
{
    public static IReadOnlyList<DeliveryBrandDefinition> AllBrands { get; } =
    [
        new(DeliveryBrand.ShopeeFood, "ShopeeFood", "SF", "#EE4D2D", "#FFF0EC", "#B83217", "#FFFFFF"),
        new(DeliveryBrand.GrabFood, "GrabFood", "GF", "#00B14F", "#E9F9F0", "#007A36", "#FFFFFF"),
        new(DeliveryBrand.XanhSM, "Xanh SM", "SM", "#00B8C8", "#E6F9FB", "#007D8A", "#FFFFFF"),
        new(DeliveryBrand.BeFood, "BeFood", "be", "#FFC400", "#FFF9E0", "#162C5B", "#162C5B")
    ];

    private static readonly Dictionary<DeliveryBrand, DeliveryBrandDefinition> ByBrand =
        AllBrands.ToDictionary(b => b.Brand);

    public static DeliveryBrandDefinition GetBrand(DeliveryBrand brand) => ByBrand[brand];
}

/// <summary>
/// Trạng thái một đơn hàng online (chờ quán nhận -> shipper tới -> shipper đợi lấy món).
/// </summary>
public sealed class OnlineOrderState
{
    public int SlotIndex { get; init; }
    public int OrderSequence { get; init; }
    public DeliveryBrand Brand { get; init; }
    public required CustomerOrder Order { get; init; }
    public OnlineOrderPhase Phase { get; set; } = OnlineOrderPhase.PendingAccept;

    public double MaxAcceptTime { get; init; }
    public double AcceptTimeRemaining { get; set; }

    /// <summary>
    /// Tiến độ hoạt ảnh shipper chạy vào quầy lấy hàng (0.0 -> 1.0).
    /// </summary>
    public double ArriveProgress { get; set; }

    public double MaxPatience { get; init; }
    public double Patience { get; set; }

    public string OrderCode => $"#{DeliveryBrandCatalog.GetBrand(Brand).ShortCode}-{OrderSequence}";
    public bool IsPendingAccept => Phase == OnlineOrderPhase.PendingAccept;
    public bool IsShipperAtCounter => Phase is OnlineOrderPhase.ShipperArriving or OnlineOrderPhase.ShipperWaiting;

    public double AcceptRatio => MaxAcceptTime <= 0 ? 0 : Math.Clamp(AcceptTimeRemaining / MaxAcceptTime, 0, 1);
    public double PatienceRatio => MaxPatience <= 0 ? 0 : Math.Clamp(Patience / MaxPatience, 0, 1);

    public PatienceLevel PatienceLevel => PatienceRatio switch
    {
        >= 0.60 => PatienceLevel.Green,
        >= 0.30 => PatienceLevel.Yellow,
        _ => PatienceLevel.Red
    };
}
