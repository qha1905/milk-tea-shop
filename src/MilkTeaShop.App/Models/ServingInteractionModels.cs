namespace MilkTeaShop.App.Models;

/// <summary>
/// Nguồn khay chứa thành phẩm sẵn sàng giao cho Customer.
/// </summary>
public enum ServingTrayKind
{
    DrinkCounter,
    WarmingTray
}

/// <summary>
/// Tham chiếu tới một ô chứa trên Drink Counter hoặc Warming Tray.
/// </summary>
public readonly record struct ServingSlotRef(ServingTrayKind Kind, int SlotIndex);

/// <summary>
/// Trạng thái tương tác chọn và kéo-thả dùng chung cho Drink Counter và Warming Tray.
/// </summary>
public sealed class ServingInteractionState
{
    public ServingSlotRef? SelectedSlot { get; set; }
    public ServingSlotRef? PressedSlot { get; set; }
    public bool IsDragging { get; set; }
    public double DragStartX { get; set; }
    public double DragStartY { get; set; }
    public double DragPointerX { get; set; }
    public double DragPointerY { get; set; }

    public void Reset()
    {
        SelectedSlot = null;
        PressedSlot = null;
        IsDragging = false;
        DragStartX = 0;
        DragStartY = 0;
        DragPointerX = 0;
        DragPointerY = 0;
    }
}
