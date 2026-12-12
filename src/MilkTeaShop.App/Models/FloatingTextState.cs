namespace MilkTeaShop.App.Models;

/// <summary>
/// Hiệu ứng chữ bay (ví dụ +25.000đ) hiển thị khi phục vụ thành công hoặc có biến cố tại quầy.
/// </summary>
public sealed class FloatingTextState
{
    public required string Text { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public required string Color { get; init; }
    public double Elapsed { get; set; }
    public double Duration { get; init; } = 1.2;

    public double Alpha => Duration > 0 ? Math.Clamp(1.0 - Elapsed / Duration, 0, 1) : 0;
}
