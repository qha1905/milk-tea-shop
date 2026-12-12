using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly Hitbox MusicTogglePlayHitbox = new(HitboxIds.MusicTogglePlayButton, 340, 582, 260, 48);
    private static readonly Hitbox CloseMusicPlayerHitbox = new(HitboxIds.CloseMusicPlayerButton, 680, 582, 260, 48);

    private static Hitbox GetMusicTrackHitbox(bool isVocalColumn, int rowIndex, string trackId) =>
        new(HitboxIds.MusicTrack(trackId), isVocalColumn ? 204.0 : 652.0, 242.0 + rowIndex * 82.0, 424.0, 74.0);

    private static void RenderMusicPlayerOverlay(RenderContext ctx)
    {
        var session = ctx.Session;
        var activeTrack = LofiMusicCatalog.GetTrack(session.ActiveMusicTrackId);
        var isPlayingLive = session.IsMusicPlaying && !session.IsMuted;

        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2B1B14", alpha: 0.62));
            ctx.Draw(RenderCommand.DrawRoundRect(176, 66, 928, 588, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(176, 66, 928, 56, 24, "#5C3D2E", "#5C3D2E", 1));
            ctx.Draw(RenderCommand.DrawText("Nhạc Nền Quán • Nhạc Có Lời & Lofi Không Lời", 640, 94, UiFont("700 21px"), "#FFF8EE", "center", "middle"));

            // Khung đang phát (Now Playing + Đĩa than xoay + Equalizer)
            ctx.Draw(RenderCommand.DrawRoundRect(204, 134, 872, 62, 16, "#FAF3EA", activeTrack.AccentColor, 2));

            var vx = 242.0;
            var vy = 165.0;
            var angle = isPlayingLive ? session.ElapsedVisualTime * 2.4 : 0.0;
            ctx.Draw(RenderCommand.DrawCircle(vx, vy, 21, "#2B211E", "#5C3D2E", 1.8));
            ctx.Draw(RenderCommand.DrawArc(vx, vy, 15, angle, angle + Math.PI * 0.75, "#7A523E", 1.8));
            ctx.Draw(RenderCommand.DrawArc(vx, vy, 15, angle + Math.PI, angle + Math.PI * 1.75, "#7A523E", 1.8));
            ctx.Draw(RenderCommand.DrawCircle(vx, vy, 7.5, activeTrack.AccentColor, "#FFF8EE", 1.2));
            ctx.Draw(RenderCommand.DrawCircle(vx, vy, 2.2, "#FFFDF9"));

            var modePrefix = activeTrack.HasVocals ? "Nhạc có lời" : "Lofi không lời";
            var statusLabel = session.IsMuted
                ? "Đang tắt tiếng toàn quán (bấm Âm: Bật trên HUD)"
                : session.IsMusicPlaying
                    ? $"Đang phát ({modePrefix}) • {activeTrack.Title}"
                    : $"Đang tạm dừng • {activeTrack.Title}";
            ctx.Draw(RenderCommand.DrawText(statusLabel, 276, 155, UiFont("700 15px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText(
                $"{activeTrack.Subtitle} • {activeTrack.Bpm} BPM",
                276, 177, UiFont("500 12px"), "#8C6249", "left", "middle"));

            // Thanh sóng nhạc Equalizer nhảy theo nhịp
            for (var b = 0; b < 5; b++)
            {
                var barHeight = isPlayingLive
                    ? 8 + Math.Abs(Math.Sin(session.ElapsedVisualTime * (4.2 + b * 0.85) + b * 1.1)) * 22
                    : 6;
                ctx.Draw(RenderCommand.DrawRoundRect(
                    1002 + b * 11,
                    181 - barHeight,
                    7,
                    barHeight,
                    3,
                    isPlayingLive ? activeTrack.AccentColor : "#C8B8A8"));
            }

            // Tiêu đề 2 cột: Nhạc Có Lời & Lofi Không Lời
            ctx.Draw(RenderCommand.DrawRoundRect(204, 206, 424, 28, 9, "#FCEAE4", "#E5B4AA", 1.2));
            ctx.Draw(RenderCommand.DrawText("Nhạc Có Lời • Viral TikTok (4 bài)", 416, 220, UiFont("700 13px"), "#8C3B2E", "center", "middle"));

            ctx.Draw(RenderCommand.DrawRoundRect(652, 206, 424, 28, 9, "#EDF7EE", "#9EC7A3", 1.2));
            ctx.Draw(RenderCommand.DrawText("Lofi Không Lời • Chill Quán (4 bài)", 864, 220, UiFont("700 13px"), "#3B6E4C", "center", "middle"));
        }

        // Cột trái: 4 bài Nhạc có lời
        for (var i = 0; i < LofiMusicCatalog.VocalTracks.Count; i++)
        {
            RenderMusicTrackCard(ctx, LofiMusicCatalog.VocalTracks[i], isVocalColumn: true, rowIndex: i);
        }

        // Cột phải: 4 bài Lofi không lời
        for (var i = 0; i < LofiMusicCatalog.InstrumentalTracks.Count; i++)
        {
            RenderMusicTrackCard(ctx, LofiMusicCatalog.InstrumentalTracks[i], isVocalColumn: false, rowIndex: i);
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

    private static void RenderMusicTrackCard(
        RenderContext ctx,
        LofiTrackDefinition track,
        bool isVocalColumn,
        int rowIndex)
    {
        var session = ctx.Session;
        var box = GetMusicTrackHitbox(isVocalColumn, rowIndex, track.Id);
        ctx.AddHitbox(box);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var isSelected = string.Equals(session.ActiveMusicTrackId, track.Id, StringComparison.Ordinal);
        var hovered = ctx.IsHovered(box);
        var fill = isSelected ? "#FFF4E6" : hovered ? "#FAF3EA" : "#FFFFFF";
        var stroke = isSelected ? track.AccentColor : "#DEC3A8";

        ctx.Draw(RenderCommand.DrawRoundRect(box.X, box.Y, box.Width, box.Height, 13, fill, stroke, isSelected ? 2.4 : 1.5));
        ctx.Draw(RenderCommand.DrawCircle(box.X + 24, box.Y + 37, 13, track.AccentColor, "#5C3D2E", 1.3));
        ctx.Draw(RenderCommand.DrawText(track.HasVocals ? "♫" : "♪", box.X + 24, box.Y + 38, UiFont("700 14px"), "#FFFFFF", "center", "middle"));

        ctx.Draw(RenderCommand.DrawText(track.Title, box.X + 46, box.Y + 21, UiFont("700 13.5px"), "#5C3D2E", "left", "middle"));
        ctx.Draw(RenderCommand.DrawText(track.Subtitle, box.X + 46, box.Y + 41, UiFont("500 10.5px"), "#8C6249", "left", "middle"));
        ctx.Draw(RenderCommand.DrawText(
            $"{track.MoodTag} • {track.Bpm} BPM",
            box.X + 46, box.Y + 58, UiFont("600 9.5px"), "#A08269", "left", "middle"));

        var badgeFill = isSelected && session.IsMusicPlaying ? "#4D8B52" : "#EFE6DC";
        var badgeTextColor = isSelected && session.IsMusicPlaying ? "#FFFFFF" : "#6E4F3D";
        var badgeText = isSelected && session.IsMusicPlaying ? "Đang mở" : "Chọn phát";
        ctx.Draw(RenderCommand.DrawRoundRect(box.X + 340, box.Y + 23, 74, 28, 9, badgeFill));
        ctx.Draw(RenderCommand.DrawText(badgeText, box.X + 377, box.Y + 37, UiFont("700 11px"), badgeTextColor, "center", "middle"));
    }
}
