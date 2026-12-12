using System.Text.Json.Serialization;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Loại lệnh vẽ Canvas 2D thuần dữ liệu (tuần tự hóa thành số nguyên gọn nhẹ để giảm tải JSON cho mobile).
/// </summary>
public enum RenderCommandKind
{
    Rect = 0,
    RoundRect = 1,
    Circle = 2,
    Arc = 3,
    Line = 4,
    Text = 5,
    GradientRect = 6,
    Heart = 7
}

/// <summary>
/// Một lệnh vẽ Canvas 2D trong không gian logic 1280x720.
/// </summary>
public sealed record RenderCommand
{
    [JsonPropertyName("k")]
    public required RenderCommandKind Kind { get; init; }
    [JsonPropertyName("x")]
    public double X { get; init; }
    [JsonPropertyName("y")]
    public double Y { get; init; }
    [JsonPropertyName("w")]
    public double Width { get; init; }
    [JsonPropertyName("h")]
    public double Height { get; init; }
    [JsonPropertyName("x2")]
    public double X2 { get; init; }
    [JsonPropertyName("y2")]
    public double Y2 { get; init; }
    [JsonPropertyName("r")]
    public double Radius { get; init; }
    [JsonPropertyName("sa")]
    public double StartAngle { get; init; }
    [JsonPropertyName("ea")]
    public double EndAngle { get; init; }
    [JsonPropertyName("a")]
    public double? Alpha { get; init; }
    [JsonPropertyName("f")]
    public string? Fill { get; init; }
    [JsonPropertyName("fe")]
    public string? FillEnd { get; init; }
    [JsonPropertyName("s")]
    public string? Stroke { get; init; }
    [JsonPropertyName("lw")]
    public double LineWidth { get; init; }
    [JsonPropertyName("t")]
    public string? Text { get; init; }
    [JsonPropertyName("fn")]
    public string? Font { get; init; }
    [JsonPropertyName("al")]
    public string? Align { get; init; }
    [JsonPropertyName("bl")]
    public string? Baseline { get; init; }

    public static RenderCommand DrawRect(double x, double y, double width, double height, string fill, string? stroke = null, double lineWidth = 0, double? alpha = null) =>
        new() { Kind = RenderCommandKind.Rect, X = x, Y = y, Width = width, Height = height, Fill = fill, Stroke = stroke, LineWidth = lineWidth, Alpha = alpha };

    public static RenderCommand DrawRoundRect(double x, double y, double width, double height, double radius, string? fill, string? stroke = null, double lineWidth = 0, double? alpha = null) =>
        new() { Kind = RenderCommandKind.RoundRect, X = x, Y = y, Width = width, Height = height, Radius = radius, Fill = fill, Stroke = stroke, LineWidth = lineWidth, Alpha = alpha };

    public static RenderCommand DrawGradientRect(double x, double y, double width, double height, string fillStart, string fillEnd) =>
        new() { Kind = RenderCommandKind.GradientRect, X = x, Y = y, Width = width, Height = height, Fill = fillStart, FillEnd = fillEnd };

    public static RenderCommand DrawCircle(double x, double y, double radius, string fill, string? stroke = null, double lineWidth = 0, double? alpha = null) =>
        new() { Kind = RenderCommandKind.Circle, X = x, Y = y, Radius = radius, Fill = fill, Stroke = stroke, LineWidth = lineWidth, Alpha = alpha };

    public static RenderCommand DrawArc(double x, double y, double radius, double startAngle, double endAngle, string? stroke = null, double lineWidth = 2, string? fill = null, double? alpha = null) =>
        new() { Kind = RenderCommandKind.Arc, X = x, Y = y, Radius = radius, StartAngle = startAngle, EndAngle = endAngle, Stroke = stroke, LineWidth = lineWidth, Fill = fill, Alpha = alpha };

    public static RenderCommand DrawLine(double x1, double y1, double x2, double y2, string stroke, double lineWidth = 2, double? alpha = null) =>
        new() { Kind = RenderCommandKind.Line, X = x1, Y = y1, X2 = x2, Y2 = y2, Stroke = stroke, LineWidth = lineWidth, Alpha = alpha };

    public static RenderCommand DrawText(string text, double x, double y, string font, string fill, string align = "left", string baseline = "alphabetic", double? alpha = null) =>
        new() { Kind = RenderCommandKind.Text, Text = text, X = x, Y = y, Font = font, Fill = fill, Align = align, Baseline = baseline, Alpha = alpha };

    public static RenderCommand DrawHeart(double x, double y, double size, string fill, string? stroke = null, double lineWidth = 1.5) =>
        new() { Kind = RenderCommandKind.Heart, X = x, Y = y, Radius = size, Fill = fill, Stroke = stroke, LineWidth = lineWidth };
}

/// <summary>
/// Batch payload duy nhất mỗi frame gồm các lệnh vẽ Canvas 2D, vùng hitbox và sự kiện âm thanh.
/// </summary>
public sealed record RenderBatch(
    IReadOnlyList<RenderCommand> Commands,
    IReadOnlyList<Hitbox> Hitboxes,
    IReadOnlyList<SoundEvent> SoundEvents);
