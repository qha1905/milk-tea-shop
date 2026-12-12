namespace MilkTeaShop.App.Models;

/// <summary>
/// Mức độ màu hiển thị của thanh Patience.
/// </summary>
public enum PatienceLevel
{
    Green,
    Yellow,
    Red
}

/// <summary>
/// Một món thuộc Order của Customer kèm trạng thái đã giao hay chưa.
/// </summary>
public sealed class OrderItemState
{
    public OrderItemState(string menuItemId)
    {
        MenuItemId = menuItemId;
    }

    public string MenuItemId { get; }
    public bool IsCompleted { get; set; }
}

/// <summary>
/// Order gồm 1 đến 2 MenuItem của một Customer.
/// </summary>
public sealed class CustomerOrder
{
    public CustomerOrder(IReadOnlyList<OrderItemState> items)
    {
        Items = items;
    }

    public IReadOnlyList<OrderItemState> Items { get; }

    public bool IsAllCompleted => Items.All(i => i.IsCompleted);

    public int TotalPrice => Items.Sum(i => MenuCatalog.GetMenuItem(i.MenuItemId).Price);
}

/// <summary>
/// Trạng thái một Customer đang đứng tại slot quầy.
/// </summary>
public sealed class CustomerState
{
    public required int SlotIndex { get; init; }
    public required CustomerOrder Order { get; init; }
    public required double MaxPatience { get; init; }
    public double Patience { get; set; }
    public double EnterProgress { get; set; }
    public required int AvatarVariant { get; init; }

    public double PatienceRatio => MaxPatience > 0 ? Math.Clamp(Patience / MaxPatience, 0, 1) : 0;

    public PatienceLevel PatienceLevel =>
        PatienceRatio >= 0.60 - 1e-9
            ? PatienceLevel.Green
            : PatienceRatio >= 0.30 - 1e-9
                ? PatienceLevel.Yellow
                : PatienceLevel.Red;
}
