namespace MilkTeaShop.App.Models;

/// <summary>
/// Định danh chuẩn cho các vùng tương tác trên Canvas 1280x720.
/// </summary>
public static class HitboxIds
{
    public const string NewGameButton = "menu_new_game";
}

/// <summary>
/// Vùng chữ nhật tương tác trên hệ tọa độ logic 1280x720.
/// </summary>
public readonly record struct Hitbox(string Id, double X, double Y, double Width, double Height)
{
    public bool Contains(double x, double y) =>
        x >= X && x <= X + Width && y >= Y && y <= Y + Height;
}
