using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly Hitbox MusicTogglePlayHitbox = new(HitboxIds.MusicTogglePlayButton, 336, 540, 260, 48);
    private static readonly Hitbox CloseMusicPlayerHitbox = new(HitboxIds.CloseMusicPlayerButton, 684, 540, 260, 48);

    private static Hitbox GetMusicTrackHitbox(int index, string trackId) =>
        new(HitboxIds.MusicTrack(trackId), 336, 250 + index * 68, 608, 58);

    private static void RenderMusicPlayerOverlay(RenderContext ctx)
    {
        var session = ctx.Session;
        var activeTrack = LofiMusicCatalog.GetTrack(session.ActiveMusicTrackId);
        var isPlayingLive = session.IsMusicPlaying && !session.IsMuted;

        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2B1B14", alpha: 0.60));
            ctx.Draw(RenderCommand.DrawRoundRect(300, 96, 680, 514, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(300, 96, 680, 62, 24, "#5C3D2E", "#5C3D2E", 1));
            ctx.Draw(RenderCommand.DrawText("Nhạc Nền Quán • Lofi Viral TikTok", 640, 127, UiFont("700 22px"), "#FFF8EE", "center", "middle"));

            // Khung đang phát (Now Playing + Đĩa than xoay + Equalizer)
            ctx.Draw(RenderCommand.DrawRoundRect(336, 170, 608, 68, 16, "#FAF3EA", activeTrack.AccentColor, 2));

            // Đĩa than mini xoay nhẹ
            var vx = 374.0;
            var vy = 204.0;
            var angle = isPlayingLive ? session.ElapsedVisualTime * 2.4 : 0.0;
            ctx.Draw(RenderCommand.DrawCircle(vx, vy, 22, "#2B211E", "#5C3D2E", 1.8));
            ctx.Draw(RenderCommand.DrawArc(vx, vy, 16, angle, angle + Math.PI * 0.75, "#7A523E", 1.8));
            ctx.Draw(RenderCommand.DrawArc(vx, vy, 16, angle + Math.PI, angle + Math.PI * 1.75, "#7A523E", 1.8));
            ctx.Draw(RenderCommand.DrawCircle(vx, vy, 8, activeTrack.AccentColor, "#FFF8EE", 1.2));
            ctx.Draw(RenderCommand.DrawCircle(vx, vy, 2.5, "#FFFDF9"));

            var statusLabel = session.IsMuted
                ? "Đang tắt tiếng toàn quán (bấm Âm: Bật trên HUD)"
                : session.IsMusicPlaying
                    ? $"Đang phát • {activeTrack.Title} ({activeTrack.Bpm} BPM)"
                    : $"Đang tạm dừng • {activeTrack.Title}";
            ctx.Draw(RenderCommand.DrawText(statusLabel, 410, 194, UiFont("700 15px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText(activeTrack.Subtitle, 410, 216, UiFont("500 12px"), "#8C6249", "left", "middle"));

            // Thanh sóng nhạc Equalizer nhảy theo nhịp
            for (var b = 0; b < 5; b++)
            {
                var barHeight = isPlayingLive
                    ? 8 + Math.Abs(Math.Sin(session.ElapsedVisualTime * (4.2 + b * 0.85) + b * 1.1)) * 22
                    : 6;
                ctx.Draw(RenderCommand.DrawRoundRect(
                    872 + b * 11,
                    220 - barHeight,
                    7,
                    barHeight,
                    3,
                    isPlayingLive ? activeTrack.AccentColor : "#C8B8A8"));
            }
        }

        // Danh sách 4 bản nhạc Lo-fi xu hướng
        for (var i = 0; i < LofiMusicCatalog.AllTracks.Count; i++)
        {
            var track = LofiMusicCatalog.AllTracks[i];
            var box = GetMusicTrackHitbox(i, track.Id);
            ctx.AddHitbox(box);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var isSelected = string.Equals(session.ActiveMusicTrackId, track.Id, StringComparison.Ordinal);
            var hovered = ctx.IsHovered(box);
            var fill = isSelected ? "#FFF4E6" : hovered ? "#FAF3EA" : "#FFFFFF";
            var stroke = isSelected ? track.AccentColor : "#DEC3A8";

            ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 14, fill, stroke, isSelected ? 2.4 : 1.5));
            ctx.Draw(RenderCommand.DrawCircle(box.X + 26, box.Y + 29, 12, track.AccentColor, "#5C3D2E", 1.3));
            ctx.Draw(RenderCommand.DrawText("♪", box.X + 26, box.Y + 30, UiFont("700 14px"), "#FFFFFF", "center", "middle"));

            ctx.Draw(RenderCommand.DrawText(track.Title, box.X + 50, box.Y + 20, UiFont("700 15px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText(track.Subtitle, box.X + 50, box.Y + 40, UiFont("500 11.5px"), "#8C6249", "left", "middle"));

            // Thẻ thể loại & trạng thái phát
            ctx.Draw(RenderCommand.DrawRoundRect(box.X + 432, box.Y + 15, 76, 28, 9, "#FAF3EA", "#DEC3A8", 1.2));
            ctx.Draw(RenderCommand.DrawText(track.MoodTag, box.X + 470, box.Y + 29, UiFont("700 11px"), "#6E4F3D", "center", "middle"));

            var badgeFill = isSelected && session.IsMusicPlaying ? "#4D8B52" : "#EFE6DC";
            var badgeTextColor = isSelected && session.IsMusicPlaying ? "#FFFFFF" : "#6E4F3D";
            var badgeText = isSelected && session.IsMusicPlaying ? "Đang mở" : "Chọn phát";
            ctx.Draw(RenderCommand.DrawRoundRect(box.X + 516, box.Y + 15, 80, 28, 9, badgeFill));
            ctx.Draw(RenderCommand.DrawText(badgeText, box.X + 556, box.Y + 29, UiFont("700 11.5px"), badgeTextColor, "center", "middle"));
        }

        // Nút Bật/Tắt nhạc nền & Đóng
        RenderPushButton(
            ctx,
            MusicTogglePlayHitbox,
            session.IsMusicPlaying ? "Tạm dừng nhạc nền" : "Mở nhạc nền",
            new PushButtonStyle(
                session.IsMusicPlaying ? "#E07A5F" : "#7BC47F",
                session.IsMusicPlaying ? "#D3684C" : "#68B66D",
                session.IsMusicPlaying ? "#A84E37" : "#4D8B52",
                Radius: 12,
                ShadowOffset: 3,
                FontSpec: "700 15.5px"));

        RenderPushButton(
            ctx,
            CloseMusicPlayerHitbox,
            "Đóng máy nhạc",
            new PushButtonStyle("#8C6249", "#744F39", "#5C3D2E", Radius: 12, ShadowOffset: 3, FontSpec: "700 15.5px"));
    }
}
