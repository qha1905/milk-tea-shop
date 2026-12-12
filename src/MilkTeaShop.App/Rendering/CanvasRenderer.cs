using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

/// <summary>
/// Bộ dựng lệnh vẽ Canvas 2D thuần dữ liệu và danh sách hitbox trong không gian logic 1280x720.
/// </summary>
public sealed class CanvasRenderer
{
    private static readonly Hitbox NewGameHitbox = new(HitboxIds.NewGameButton, 500, 455, 280, 68);

    public IReadOnlyList<Hitbox> GetMenuHitboxes() => [NewGameHitbox];

    public RenderBatch Render(
        GameState state,
        GameSessionState session,
        InputState input,
        IReadOnlyList<SoundEvent> soundEvents)
    {
        var commands = new List<RenderCommand>();
        var hitboxes = new List<Hitbox>();

        if (state == GameState.Menu)
        {
            RenderMenu(commands, hitboxes, input);
        }
        else if (state == GameState.Playing)
        {
            RenderPlaying(commands, hitboxes, session);
        }

        return new RenderBatch(commands, hitboxes, soundEvents);
    }

    private static void RenderPlaying(List<RenderCommand> commands, List<Hitbox> hitboxes, GameSessionState session)
    {
        // Nền tường quán ấm áp và khu vực khách đứng chờ
        commands.Add(RenderCommand.DrawGradientRect(0, 64, GameConstants.LogicalWidth, 276, "#FFF8EE", "#F9E7D2"));

        // Cửa sổ & bảng trang trí tường quán
        commands.Add(RenderCommand.DrawRoundRect(70, 95, 190, 120, 14, "#DFF2F8", "#C8A98E", 3));
        commands.Add(RenderCommand.DrawLine(165, 95, 165, 215, "#C8A98E", 3));
        commands.Add(RenderCommand.DrawLine(70, 155, 260, 155, "#C8A98E", 3));
        commands.Add(RenderCommand.DrawRoundRect(980, 95, 230, 115, 12, "#5C3D2E", "#C8A98E", 3));
        commands.Add(RenderCommand.DrawText("MENU QUÁN", 1095, 125, "700 18px 'Segoe UI', 'Nunito', sans-serif", "#F7DFC2", "center", "middle"));
        commands.Add(RenderCommand.DrawText("Trà sữa • Ăn vặt", 1095, 162, "500 16px 'Segoe UI', 'Nunito', sans-serif", "#FFF8EE", "center", "middle"));

        // Quầy phục vụ chính ngăn cách khu khách và khu chế biến
        commands.Add(RenderCommand.DrawRect(0, 326, GameConstants.LogicalWidth, 26, "#D7A473", "#8C5A3C", 2));
        commands.Add(RenderCommand.DrawRect(0, 352, GameConstants.LogicalWidth, 18, "#B87D4B"));

        // Nền khu chế biến phía dưới quầy
        commands.Add(RenderCommand.DrawRect(0, 370, GameConstants.LogicalWidth, 350, "#F3DFC8"));

        // Khung 2 trạm chế biến (Drink Station + Drink Counter bên trái, Snack Station + Warming Tray bên phải)
        commands.Add(RenderCommand.DrawRoundRect(28, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        commands.Add(RenderCommand.DrawText("Quầy Pha Chế (Drink Station)", 52, 422, "700 18px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "left", "middle"));

        commands.Add(RenderCommand.DrawRoundRect(652, 392, 600, 304, 18, "#FFFDF9", "#DEC3A8", 2.5));
        commands.Add(RenderCommand.DrawText("Quầy Ăn Vặt (Snack Station)", 676, 422, "700 18px 'Segoe UI', 'Nunito', sans-serif", "#5C3D2E", "left", "middle"));

        // Thanh HUD cạnh trên
        RenderHud(commands, session);
    }

    private static void RenderHud(List<RenderCommand> commands, GameSessionState session)
    {
        commands.Add(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, 64, "#5C3D2E"));
        commands.Add(RenderCommand.DrawLine(0, 64, GameConstants.LogicalWidth, 64, "#3E271D", 2));

        // Ngày
        commands.Add(RenderCommand.DrawRoundRect(24, 12, 130, 40, 12, "#7A523E"));
        commands.Add(RenderCommand.DrawText($"Ngày {session.Day}", 89, 32, "700 20px 'Segoe UI', 'Nunito', sans-serif", "#FFF8EE", "center", "middle"));

        // Đồng hồ đếm ngược
        var secondsText = $"{Math.Max(0, (int)Math.Ceiling(session.TimeRemaining))}s";
        var timerFill = session.TimeRemaining <= 15.0 ? "#E07A5F" : "#7A523E";
        commands.Add(RenderCommand.DrawRoundRect(172, 12, 130, 40, 12, timerFill));
        commands.Add(RenderCommand.DrawText(secondsText, 237, 32, "700 22px 'Segoe UI', 'Nunito', sans-serif", "#FFF8EE", "center", "middle"));

        // Tiền
        commands.Add(RenderCommand.DrawRoundRect(320, 12, 150, 40, 12, "#4D8B52"));
        commands.Add(RenderCommand.DrawText($"${session.Money}", 395, 32, "700 22px 'Segoe UI', 'Nunito', sans-serif", "#FFFFFF", "center", "middle"));

        // Reputation (5/5 Tim)
        commands.Add(RenderCommand.DrawRoundRect(488, 12, 260, 40, 12, "#7A523E"));
        for (var i = 0; i < session.MaxReputation; i++)
        {
            var heartFill = i < session.Reputation ? "#FF6B6B" : "#4A3125";
            commands.Add(RenderCommand.DrawHeart(516 + i * 34, 32, 11, heartFill, "#FFF8EE", 1.2));
        }

        commands.Add(RenderCommand.DrawText(
            $"{session.Reputation}/{session.MaxReputation}",
            708,
            32,
            "700 18px 'Segoe UI', 'Nunito', sans-serif",
            "#FFF8EE",
            "center",
            "middle"));
    }

    private static void RenderMenu(List<RenderCommand> commands, List<Hitbox> hitboxes, InputState input)
    {
        // Nền Flat/Cozy ấm áp
        commands.Add(RenderCommand.DrawGradientRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#FFF6E9", "#F7DFC2"));

        // Mái hiên sọc pastel phía trên
        RenderAwning(commands, 0, 0, GameConstants.LogicalWidth, 68, 16, "#E07A5F", "#FFF8EE");

        // Thẻ trung tâm
        commands.Add(RenderCommand.DrawRoundRect(270, 125, 740, 465, 28, "#FFFDF9", "#E5C6A8", 3));

        // Biểu tượng ly trà sữa minh họa thủ tục
        RenderCozyMilkTeaIllustration(commands, 640, 235);

        // Tiêu đề & mô tả ngắn
        commands.Add(RenderCommand.DrawText(
            "Quán Trà Sữa & Ăn Vặt",
            640, 345,
            "700 44px 'Segoe UI', 'Nunito', sans-serif",
            "#5C3D2E",
            "center",
            "middle"));

        commands.Add(RenderCommand.DrawText(
            "Pha trà sữa chuẩn vị • Chế biến ăn vặt nóng giòn • Phục vụ khách hàng mỗi ngày",
            640, 398,
            "500 18px 'Segoe UI', 'Nunito', sans-serif",
            "#8C6249",
            "center",
            "middle"));

        // Nút Chơi mới với phản hồi hover
        var isHovered = NewGameHitbox.Contains(input.PointerX, input.PointerY);
        var buttonFill = isHovered ? "#68B66D" : "#7BC47F";
        var buttonY = isHovered && input.IsPointerDown ? NewGameHitbox.Y + 2 : NewGameHitbox.Y;

        commands.Add(RenderCommand.DrawRoundRect(
            NewGameHitbox.X, buttonY + 5, NewGameHitbox.Width, NewGameHitbox.Height, 18, "#4D8B52"));
        commands.Add(RenderCommand.DrawRoundRect(
            NewGameHitbox.X, buttonY, NewGameHitbox.Width, NewGameHitbox.Height, 18, buttonFill, "#4D8B52", 2));
        commands.Add(RenderCommand.DrawText(
            "Chơi mới",
            NewGameHitbox.X + NewGameHitbox.Width / 2,
            buttonY + NewGameHitbox.Height / 2,
            "700 26px 'Segoe UI', 'Nunito', sans-serif",
            "#FFFFFF",
            "center",
            "middle"));

        hitboxes.Add(NewGameHitbox);
    }

    private static void RenderAwning(
        List<RenderCommand> commands,
        double x,
        double y,
        double totalWidth,
        double height,
        int stripeCount,
        string primaryColor,
        string secondaryColor)
    {
        var stripeWidth = totalWidth / stripeCount;
        for (var i = 0; i < stripeCount; i++)
        {
            var color = i % 2 == 0 ? primaryColor : secondaryColor;
            commands.Add(RenderCommand.DrawRect(x + i * stripeWidth, y, stripeWidth + 0.5, height, color));
            commands.Add(RenderCommand.DrawCircle(x + (i + 0.5) * stripeWidth, y + height, stripeWidth / 2, color));
        }
    }

    private static void RenderCozyMilkTeaIllustration(List<RenderCommand> commands, double cx, double cy)
    {
        // Đĩa lót tròn pastel
        commands.Add(RenderCommand.DrawCircle(cx, cy, 56, "#FDE8CD", "#E5C6A8", 2));

        // Ống hút
        commands.Add(RenderCommand.DrawLine(cx + 8, cy - 18, cx + 22, cy - 58, "#E07A5F", 7));

        // Thân ly trà sữa
        commands.Add(RenderCommand.DrawRoundRect(cx - 26, cy - 22, 52, 64, 12, "#D9A066", "#5C3D2E", 3));

        // Nắp kem cheese / bọt sữa
        commands.Add(RenderCommand.DrawRoundRect(cx - 29, cy - 30, 58, 16, 8, "#FFFDF9", "#5C3D2E", 2.5));

        // Trân châu dưới đáy ly
        commands.Add(RenderCommand.DrawCircle(cx - 12, cy + 28, 5, "#4A2C2A"));
        commands.Add(RenderCommand.DrawCircle(cx, cy + 31, 5, "#4A2C2A"));
        commands.Add(RenderCommand.DrawCircle(cx + 12, cy + 28, 5, "#4A2C2A"));
    }
}
