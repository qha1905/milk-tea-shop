using System.Text.Json.Serialization;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Loại lệnh vẽ Canvas 2D thuần dữ liệu.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<RenderCommandKind>))]
public enum RenderCommandKind
{
    Rect,
    RoundRect,
    Circle,
    Arc,
    Line,
    Text,
    GradientRect,
    Heart
}

/// <summary>
/// Một lệnh vẽ Canvas 2D trong không gian logic 1280x720.
/// </summary>
public sealed record RenderCommand
{
    public required RenderCommandKind Kind { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
    public double Width { get; init; }
    public double Height { get; init; }
    public double X2 { get; init; }
    public double Y2 { get; init; }
    public double Radius { get; init; }
    public double StartAngle { get; init; }
    public double EndAngle { get; init; }
    public double? Alpha { get; init; }
    public string? Fill { get; init; }
    public string? FillEnd { get; init; }
    public string? Stroke { get; init; }
    public double LineWidth { get; init; }
    public string? Text { get; init; }
    public string? Font { get; init; }
    public string? Align { get; init; }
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
