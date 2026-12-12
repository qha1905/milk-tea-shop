namespace MilkTeaShop.App.Models;

/// <summary>
/// Trạng thái con trỏ/chạm đã được quy đổi về không gian tọa độ logic 1280x720.
/// </summary>
public readonly record struct InputState(
    double PointerX,
    double PointerY,
    bool IsPointerDown,
    bool JustPressed,
    bool JustReleased)
{
    public static InputState Empty => default;
}
