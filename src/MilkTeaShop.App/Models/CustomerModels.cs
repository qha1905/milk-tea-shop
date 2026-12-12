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
/// Giai đoạn di chuyển và phục vụ của Customer từ quầy thu ngân đến khu vực bàn ghế ngồi lại.
/// </summary>
public enum CustomerPhase
{
    EnteringCounter,
    OrderingAtCounter,
    WalkingToTable,
    SeatedWaiting
}

/// <summary>
/// Một món thuộc Order của Customer kèm size nước (nếu là đồ uống) và trạng thái đã giao hay chưa.
/// </summary>
public sealed class OrderItemState
{
    public OrderItemState(string menuItemId, DrinkSize? drinkSize = null)
    {
        MenuItemId = menuItemId;
        DrinkSize = drinkSize;
    }

    public string MenuItemId { get; }
    public DrinkSize? DrinkSize { get; }
    public bool IsCompleted { get; set; }

    public int Price => MenuCatalog.GetItemPrice(MenuItemId, DrinkSize);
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

    public int TotalPrice => Items.Sum(i => i.Price);
}

/// <summary>
/// Trạng thái một Customer từ lúc gọi món tại quầy thu ngân cho tới khi ngồi chờ tại bàn.
/// </summary>
public sealed class CustomerState
{
    public required int SlotIndex { get; init; }
    public required int OrderSequence { get; init; }
    public required CustomerOrder Order { get; init; }
    public required double MaxPatience { get; init; }
    public double Patience { get; set; }
    public double EnterProgress { get; set; }
    public CustomerPhase Phase { get; set; } = CustomerPhase.EnteringCounter;
    public double PhaseProgress { get; set; }
    public required int AvatarVariant { get; init; }

    public int TableNumber => SlotIndex + 1;

    public bool IsOrderPlaced => Phase != CustomerPhase.EnteringCounter;

    public bool IsAtTable => Phase == CustomerPhase.SeatedWaiting;

    public double PatienceRatio => MaxPatience > 0 ? Math.Clamp(Patience / MaxPatience, 0, 1) : 0;

    public PatienceLevel PatienceLevel =>
        PatienceRatio >= 0.60 - 1e-9
            ? PatienceLevel.Green
            : PatienceRatio >= 0.30 - 1e-9
                ? PatienceLevel.Yellow
                : PatienceLevel.Red;
}
