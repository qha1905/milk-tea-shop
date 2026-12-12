using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private static readonly string[] TutorialScenarioTabs =
    [
        "1. Đón khách & Bàn",
        "2. Pha trà & Size",
        "3. Bếp Ăn Vặt",
        "4. Giao món & Tip"
    ];

    private static readonly Hitbox TutorialPlayPauseHitbox = new(HitboxIds.TutorialPlayPauseButton, 198, 466, 86, 30);
    private static readonly Hitbox TutorialReplayHitbox = new(HitboxIds.TutorialReplayButton, 292, 466, 86, 30);

    private static Hitbox GetTutorialScenarioTabHitbox(int index) =>
        new(HitboxIds.TutorialScenario(index), 186.0 + index * 230.0, 130.0, 218.0, 38.0);

    private static void RenderTutorialOverlay(RenderContext ctx)
    {
        if (ctx.ShouldDraw)
        {
            ctx.Draw(RenderCommand.DrawRect(0, 0, GameConstants.LogicalWidth, GameConstants.LogicalHeight, "#2D1E16", alpha: 0.64));
            ctx.Draw(RenderCommand.DrawRoundRect(140, 48, 1000, 624, 24, "#FFFDF9", "#DEC3A8", 3));
            ctx.Draw(RenderCommand.DrawRoundRect(140, 48, 1000, 68, 24, "#F4DFC8", "#DEC3A8", 2));
            ctx.Draw(RenderCommand.DrawText(
                "Video Minh Họa Từng Tình Huống",
                640, 74,
                UiFont("700 24px"),
                "#5C3D2E",
                "center",
                "middle"));
            ctx.Draw(RenderCommand.DrawText(
                "Chọn tình huống bên dưới để xem mô phỏng thao tác trực tiếp • Thời gian chơi đang tạm dừng",
                640, 100,
                UiFont("500 13px"),
                "#8C6249",
                "center",
                "middle"));
        }

        // 4 tab chọn tình huống
        var video = ctx.Session.TutorialVideo;
        for (var i = 0; i < TutorialScenarioTabs.Length; i++)
        {
            var tabBox = GetTutorialScenarioTabHitbox(i);
            ctx.AddHitbox(tabBox);
            if (!ctx.ShouldDraw)
            {
                continue;
            }

            var isActive = video.ActiveScenarioIndex == i;
            var hovered = ctx.IsHovered(tabBox);
            var fill = isActive ? "#E07A5F" : hovered ? "#F5E4D0" : "#FAF3EA";
            var stroke = isActive ? "#A84E37" : "#DEC3A8";
            var textColor = isActive ? "#FFFFFF" : "#5C3D2E";
            ctx.Draw(RenderCommand.DrawRoundRect(tabBox.X, tabBox.Y, tabBox.Width, tabBox.Height, 11, fill, stroke, isActive ? 2.2 : 1.5));
            ctx.Draw(RenderCommand.DrawText(TutorialScenarioTabs[i], tabBox.X + tabBox.Width / 2, tabBox.Y + tabBox.Height / 2, UiFont("700 13.5px"), textColor, "center", "middle"));
        }

        // Khung trình phát video mô phỏng động 60 FPS
        ctx.AddHitbox(TutorialPlayPauseHitbox);
        ctx.AddHitbox(TutorialReplayHitbox);

        if (ctx.ShouldDraw)
        {
            RenderTutorialVideoStage(ctx, video);
            RenderTutorialVideoControls(ctx, video);
        }

        RenderPushButton(ctx, CloseTutorialHitbox, "Đóng", CoralModalButtonStyle);
    }

    private static void RenderTutorialVideoStage(RenderContext ctx, TutorialVideoState video)
    {
        // Viền khung màn hình video
        ctx.Draw(RenderCommand.DrawRoundRect(186, 178, 908, 326, 18, "#2C201A", "#5C3D2E", 3));
        ctx.Draw(RenderCommand.DrawRoundRect(194, 186, 892, 272, 12, "#FFF8EE", "#8C6249", 1.5));

        // Nhãn LIVE DEMO góc trái trên màn hình video
        ctx.Draw(RenderCommand.DrawRoundRect(206, 196, 108, 24, 8, "#E05A47"));
        ctx.Draw(RenderCommand.DrawCircle(220, 208, 4.5, "#FFFFFF"));
        ctx.Draw(RenderCommand.DrawText(video.IsPlaying ? "VIDEO DEMO" : "TẠM DỪNG", 268, 208, UiFont("700 10.5px"), "#FFFFFF", "center", "middle"));

        var t = video.ElapsedSeconds;
        var caption = video.ActiveScenarioIndex switch
        {
            0 => RenderVideoScenarioOrderAndSeating(ctx, t),
            1 => RenderVideoScenarioBrewAndSize(ctx, t),
            2 => RenderVideoScenarioSnackStation(ctx, t),
            _ => RenderVideoScenarioDeliverAndTip(ctx, t)
        };

        // Thanh phụ đề video ngay bên dưới khung phát
        ctx.Draw(RenderCommand.DrawRoundRect(186, 514, 908, 52, 12, "#FAF3EA", "#DEC3A8", 1.5));
        ctx.Draw(RenderCommand.DrawText(caption, 640, 540, UiFont("700 14.5px"), "#5C3D2E", "center", "middle"));
    }

    private static void RenderTutorialVideoControls(RenderContext ctx, TutorialVideoState video)
    {
        var playHover = ctx.IsHovered(TutorialPlayPauseHitbox);
        ctx.Draw(RenderCommand.DrawRoundRect(
            TutorialPlayPauseHitbox.X, TutorialPlayPauseHitbox.Y, TutorialPlayPauseHitbox.Width, TutorialPlayPauseHitbox.Height,
            8, playHover ? "#6E4B39" : "#52372A", "#DEC3A8", 1.3));
        ctx.Draw(RenderCommand.DrawText(
            video.IsPlaying ? "⏸ Dừng" : "▶ Phát",
            TutorialPlayPauseHitbox.X + TutorialPlayPauseHitbox.Width / 2,
            TutorialPlayPauseHitbox.Y + TutorialPlayPauseHitbox.Height / 2,
            UiFont("700 12px"),
            "#FFF8EE",
            "center",
            "middle"));

        var replayHover = ctx.IsHovered(TutorialReplayHitbox);
        ctx.Draw(RenderCommand.DrawRoundRect(
            TutorialReplayHitbox.X, TutorialReplayHitbox.Y, TutorialReplayHitbox.Width, TutorialReplayHitbox.Height,
            8, replayHover ? "#6E4B39" : "#52372A", "#DEC3A8", 1.3));
        ctx.Draw(RenderCommand.DrawText(
            "↺ Xem lại",
            TutorialReplayHitbox.X + TutorialReplayHitbox.Width / 2,
            TutorialReplayHitbox.Y + TutorialReplayHitbox.Height / 2,
            UiFont("700 12px"),
            "#FFF8EE",
            "center",
            "middle"));

        // Thanh tiến trình video
        RenderProgressBar(
            ctx,
            392,
            474,
            606,
            14,
            video.Progress,
            "#E07A5F",
            trackFill: "#4A352A",
            trackStroke: "#8C6249",
            trackRadius: 7,
            padding: 2);

        var sec = Math.Min(6, (int)Math.Floor(video.ElapsedSeconds));
        ctx.Draw(RenderCommand.DrawText($"0:0{sec} / 0:06", 1044, 481, UiFont("700 12px"), "#FDE2B8", "center", "middle"));
    }

    private static string RenderVideoScenarioOrderAndSeating(RenderContext ctx, double t)
    {
        // Nền sàn quán mini
        ctx.Draw(RenderCommand.DrawRect(196, 396, 888, 60, "#EED4B7"));
        ctx.Draw(RenderCommand.DrawLine(196, 396, 1084, 396, "#D4B391", 2));

        // Quầy thu ngân & nhân viên thu ngân bên trái
        ctx.Draw(RenderCommand.DrawRoundRect(216, 336, 126, 98, 10, "#C98D5B", "#7C4D2B", 2));
        ctx.Draw(RenderCommand.DrawRoundRect(228, 224, 108, 26, 7, "#5C3D2E"));
        ctx.Draw(RenderCommand.DrawText("THU NGÂN", 282, 237, UiFont("700 11px"), "#FFF8EE", "center", "middle"));
        RenderDemoMiniStaff(ctx, 272, 312, isChef: false, busy: t is >= 1.2 and <= 2.8);

        // 2 Bàn ngồi lại ở giữa
        RenderDemoMiniTable(ctx, 510, 384, "Bàn 1");
        RenderDemoMiniTable(ctx, 680, 384, "Bàn 2");

        // Bảng Danh Sách Order bên phải
        ctx.Draw(RenderCommand.DrawRoundRect(822, 206, 246, 228, 12, "#FFFDF9", "#8C5A3C", 2));
        ctx.Draw(RenderCommand.DrawRoundRect(822, 206, 246, 32, 10, "#5C3D2E"));
        ctx.Draw(RenderCommand.DrawText("DANH SÁCH ORDER", 945, 222, UiFont("700 12px"), "#FFF8EE", "center", "middle"));

        // Chuyển động khách: 0..1.4 vào quầy, 1.4..2.8 đặt món, 2.8..4.4 đi tới Bàn 2, 4.4..6.0 ngồi chờ
        double custX;
        double custY;
        if (t < 1.4)
        {
            var p = t / 1.4;
            custX = 330 + (392 - 330) * EaseOutCubic(p);
            custY = 342;
        }
        else if (t < 2.8)
        {
            custX = 392;
            custY = 342 - Math.Sin((t - 1.4) * 6) * 2;
        }
        else if (t < 4.4)
        {
            var p = (t - 2.8) / 1.6;
            custX = 392 + (680 - 392) * EaseInOutCubic(p);
            custY = 342 - Math.Abs(Math.Sin(p * Math.PI * 4)) * 7;
        }
        else
        {
            custX = 680;
            custY = 336;
        }

        RenderDemoMiniCustomer(ctx, custX, custY);

        if (t >= 1.4 && t < 2.8)
        {
            var menu = MenuCatalog.GetMenuItem(MenuCatalog.DrinkPearlMilkTeaId);
            ctx.Draw(RenderCommand.DrawRoundRect(344, 240, 96, 62, 11, "#FFFDF5", "#E07A5F", 2.0));
            RenderMiniDrinkIcon(ctx, 392, 262, menu, 0.46);
            RenderDrinkSizeBadge(ctx, 376, 252, DrinkSize.Medium, 8);
            ctx.Draw(RenderCommand.DrawText("Trà sữa", 392, 290, UiFont("700 10px"), "#5C3D2E", "center", "middle"));

            // Nút "✓ Xác nhận đơn" trên quầy thu ngân
            var clicked = t >= 2.2;
            ctx.Draw(RenderCommand.DrawRoundRect(224, 372, 110, 28, 7, clicked ? "#68B66D" : "#4D8B52", "#FFF8EE", 1.6));
            ctx.Draw(RenderCommand.DrawText("✓ Xác nhận đơn", 279, 386, UiFont("700 10.5px"), "#FFFFFF", "center", "middle"));
        }

        if (t >= 1.7)
        {
            // Phiếu đơn xuất hiện trên Bảng Danh Sách Order
            var pulse = t >= 4.4 ? (Math.Sin(t * 10) > 0 ? "#E07A5F" : "#FF9F1C") : "#DEC3A8";
            ctx.Draw(RenderCommand.DrawRoundRect(834, 250, 222, 54, 9, "#FAF3EA", pulse, t >= 4.4 ? 2.8 : 1.5));
            ctx.Draw(RenderCommand.DrawRoundRect(834, 250, 7, 54, 4, "#4CAF50"));
            ctx.Draw(RenderCommand.DrawText("#1 • Bàn 2", 850, 267, UiFont("700 12.5px"), "#5C3D2E", "left", "middle"));
            ctx.Draw(RenderCommand.DrawText("Trà sữa [M]", 850, 288, UiFont("600 12px"), "#6E4F3D", "left", "middle"));
        }

        if (t >= 4.2)
        {
            // Bong bóng Order có tên món + Patience trên Bàn 2
            var menu = MenuCatalog.GetMenuItem(MenuCatalog.DrinkPearlMilkTeaId);
            ctx.Draw(RenderCommand.DrawRoundRect(632, 218, 96, 64, 12, "#FFFFFF", "#C8A98E", 1.8));
            RenderMiniDrinkIcon(ctx, 680, 242, menu, 0.50);
            RenderDrinkSizeBadge(ctx, 661, 232, DrinkSize.Medium, 8.5);
            ctx.Draw(RenderCommand.DrawText("Trà sữa", 680, 270, UiFont("700 10px"), "#5C3D2E", "center", "middle"));
            RenderProgressBar(ctx, 634, 286, 92, 10, 0.85, "#4CAF50", trackRadius: 5, padding: 1);
        }

        return t < 1.4
            ? "1) Khách mới bước vào Quầy Thu Ngân và hiện tên món trên đầu..."
            : t < 2.8
                ? "2) Nhân viên bấm ✓ Xác nhận đơn tại Quầy Thu Ngân để tiếp nhận order!"
                : t < 4.4
                    ? "3) Sau khi xác nhận, khách tự di chuyển sang khu vực bàn ghế ngồi lại (Bàn 2)."
                    : "4) Tên món hiện rõ cả trên đầu khách ngồi bàn lẫn Bảng Danh Sách Order!";
    }

    private static string RenderVideoScenarioBrewAndSize(RenderContext ctx, double t)
    {
        var milkTea = MenuCatalog.GetMenuItem(MenuCatalog.DrinkPearlMilkTeaId);
        var baseSelected = t >= 0.7;
        var mixSelected = t >= 1.5;
        var topSelected = t >= 2.3;
        var sizeMSelected = t >= 3.1;
        var isBrewing = t is >= 3.8 and < 5.1;
        var isDone = t >= 5.1;

        // 3 nút nguyên liệu minh họa
        RenderDemoPill(ctx, 236, 240, 124, 38, "Trà Đen", "#B86B35", baseSelected && !isBrewing && !isDone);
        RenderDemoPill(ctx, 376, 240, 124, 38, "Sữa Tươi", "#FFF8EE", mixSelected && !isBrewing && !isDone);
        RenderDemoPill(ctx, 516, 240, 124, 38, "Trân Châu", "#4A2C2A", topSelected && !isBrewing && !isDone);

        // Hàng chọn Size S / M / L
        ctx.Draw(RenderCommand.DrawText("Size:", 236, 314, UiFont("700 14px"), "#8C6249", "left", "middle"));
        RenderDemoSimpleButton(ctx, 286, 298, 96, 32, "S (Nhỏ)", !sizeMSelected);
        RenderDemoSimpleButton(ctx, 394, 298, 108, 32, "M (+4k)", sizeMSelected);
        RenderDemoSimpleButton(ctx, 514, 298, 108, 32, "L (+8k)", false);

        // Nút Pha/Lắc & thanh tiến trình
        var brewFill = isBrewing ? "#68B66D" : "#7BC47F";
        ctx.Draw(RenderCommand.DrawRoundRect(340, 356, 170, 42, 11, brewFill, "#4D8B52", 2));
        ctx.Draw(RenderCommand.DrawText("Pha/Lắc", 425, 377, UiFont("700 16px"), "#FFFFFF", "center", "middle"));

        if (isBrewing)
        {
            var p = (t - 3.8) / 1.3;
            RenderProgressBar(ctx, 286, 412, 280, 20, p, "#7BC47F", label: "Đang lắc (Size M)...");
        }

        // Quầy ly thành phẩm bên phải
        ctx.Draw(RenderCommand.DrawRoundRect(740, 224, 290, 210, 14, "#FAF3EA", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawText($"Quầy ly ({(isDone ? 1 : 0)}/2)", 885, 248, UiFont("700 14px"), "#8C6249", "center", "middle"));
        ctx.Draw(RenderCommand.DrawRoundRect(776, 272, 104, 142, 12, isDone ? "#FDE2B8" : "#FFF8EE", isDone ? "#E07A5F" : "#D7BEA8", 2));
        if (isDone)
        {
            RenderMiniDrinkIcon(ctx, 828, 328, milkTea, 1.08);
            RenderDrinkSizeBadge(ctx, 862, 292, DrinkSize.Medium, 12);
            ctx.Draw(RenderCommand.DrawText("Size M • 24k", 828, 394, UiFont("700 12px"), "#4D8B52", "center", "middle"));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawText("Trống", 828, 342, UiFont("500 12px"), "#B99E86", "center", "middle"));
        }

        // Con trỏ chuột mô phỏng bấm lần lượt
        var (px, py, clicking) = t switch
        {
            < 1.0 => (298.0, 259.0, t > 0.65),
            < 1.8 => (438.0, 259.0, t > 1.45),
            < 2.6 => (578.0, 259.0, t > 2.25),
            < 3.4 => (448.0, 314.0, t > 3.05),
            < 4.2 => (425.0, 377.0, t > 3.75),
            _ => (828.0, 336.0, false)
        };
        RenderDemoPointer(ctx, px, py, clicking);

        return t < 2.6
            ? "1) Bấm chọn đủ 3 nguyên liệu: Cốt trà + Pha nền + Topping (không ép thứ tự)."
            : t < 3.6
                ? "2) Chọn đúng Size nước khách yêu cầu: S (Nhỏ), M (+4k) hoặc L (+8k)."
                : t < 5.1
                    ? "3) Bấm Pha/Lắc — máy pha chạy thanh tiến trình rồi tự đặt lên Quầy ly."
                    : "4) Ly Trà sữa Size M (24.000đ) đã sẵn sàng trên Quầy ly để giao tới bàn!";
    }

    private static string RenderVideoScenarioSnackStation(RenderContext ctx, double t)
    {
        var fishBalls = MenuCatalog.GetMenuItem(MenuCatalog.SnackFriedFishBallsId);
        var ricePaper = MenuCatalog.GetMenuItem(MenuCatalog.SnackMixedRicePaperId);
        var fryerStarted = t >= 0.7;
        var mixerStarted = t >= 1.5;
        var fryerProgress = fryerStarted ? Math.Clamp((t - 0.7) / 2.6, 0, 1) : 0;
        var mixerProgress = mixerStarted ? Math.Clamp((t - 1.5) / 2.2, 0, 1) : 0;
        var fryerDone = fryerProgress >= 1.0;
        var mixerDone = mixerProgress >= 1.0;
        var trayCount = (fryerDone ? 1 : 0) + (mixerDone ? 1 : 0);

        // Bếp Chiên & Quầy Trộn chạy song song
        ctx.Draw(RenderCommand.DrawRoundRect(220, 224, 326, 102, 12, "#FAF3EA", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawText("Bếp Chiên", 236, 244, UiFont("700 14px"), "#5C3D2E", "left", "middle"));
        ctx.Draw(RenderCommand.DrawRoundRect(236, 258, 174, 32, 9, fryerStarted && !fryerDone ? "#E8DFD5" : "#FFF8EE", "#D98E1F", 1.6));
        ctx.Draw(RenderCommand.DrawText("Cá viên chiên • 18k", 323, 274, UiFont("700 12px"), "#5C3D2E", "center", "middle"));
        RenderProgressBar(ctx, 236, 298, 294, 18, fryerDone ? 0 : fryerProgress, "#F4B942", label: fryerStarted && !fryerDone ? "Đang chiên..." : "Sẵn sàng");

        ctx.Draw(RenderCommand.DrawRoundRect(220, 340, 326, 102, 12, "#FAF3EA", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawText("Quầy Trộn", 236, 360, UiFont("700 14px"), "#5C3D2E", "left", "middle"));
        ctx.Draw(RenderCommand.DrawRoundRect(236, 374, 174, 32, 9, mixerStarted && !mixerDone ? "#E8DFD5" : "#FFF8EE", "#7BC47F", 1.6));
        ctx.Draw(RenderCommand.DrawText("Bánh tráng trộn • 20k", 323, 390, UiFont("700 12px"), "#5C3D2E", "center", "middle"));
        RenderProgressBar(ctx, 236, 414, 294, 18, mixerDone ? 0 : mixerProgress, "#7BC47F", label: mixerStarted && !mixerDone ? "Đang trộn..." : "Sẵn sàng");

        // Nhân viên đứng bếp & Khay giữ nóng bên phải
        var chefBusy = (fryerStarted && !fryerDone) || (mixerStarted && !mixerDone);
        RenderDemoMiniStaff(ctx, 636, 354, isChef: true, busy: chefBusy);
        ctx.Draw(RenderCommand.DrawText(chefBusy ? "Đang chế biến!" : "Nhân viên bếp", 636, 424, UiFont("700 11.5px"), "#3B6E4C", "center", "middle"));

        ctx.Draw(RenderCommand.DrawRoundRect(712, 224, 346, 218, 14, "#FAF3EA", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawText($"Khay Giữ Nóng ({trayCount}/3) • Không cháy khét", 885, 248, UiFont("700 13px"), "#8C6249", "center", "middle"));
        for (var i = 0; i < 3; i++)
        {
            var sx = 732 + i * 106;
            ctx.Draw(RenderCommand.DrawRoundRect(sx, 272, 92, 144, 12, "#FFF8EE", "#D7BEA8", 1.6));
            if (i == 0 && fryerDone)
            {
                RenderMiniSnackIcon(ctx, sx + 46, 328, fishBalls, 1.0);
                ctx.Draw(RenderCommand.DrawText("Cá viên", sx + 46, 374, UiFont("700 11.5px"), "#5C3D2E", "center", "middle"));
                ctx.Draw(RenderCommand.DrawText("18k", sx + 46, 394, UiFont("700 12px"), "#4D8B52", "center", "middle"));
            }
            else if (i == 1 && mixerDone)
            {
                RenderMiniSnackIcon(ctx, sx + 46, 328, ricePaper, 1.0);
                ctx.Draw(RenderCommand.DrawText("Bánh tráng", sx + 46, 374, UiFont("700 11.5px"), "#5C3D2E", "center", "middle"));
                ctx.Draw(RenderCommand.DrawText("20k", sx + 46, 394, UiFont("700 12px"), "#4D8B52", "center", "middle"));
            }
            else
            {
                ctx.Draw(RenderCommand.DrawText("Trống", sx + 46, 344, UiFont("500 12px"), "#B99E86", "center", "middle"));
            }
        }

        if (t < 2.2)
        {
            var (px, py, clicking) = t < 1.1 ? (323.0, 274.0, t > 0.65) : (323.0, 390.0, t > 1.45);
            RenderDemoPointer(ctx, px, py, clicking);
        }

        return t < 1.5
            ? "1) Bấm 1 lần vào món tại Bếp Chiên để bắt đầu chiên."
            : t < 3.7
                ? "2) Bấm tiếp Quầy Trộn — 2 bếp chạy song song cùng lúc, nhân viên bếp tự chế biến!"
                : "3) Món xong tự ra Khay Giữ Nóng (tối đa 3 phần), hoàn toàn không lo cháy khét!";
    }

    private static string RenderVideoScenarioDeliverAndTip(RenderContext ctx, double t)
    {
        var milkTea = MenuCatalog.GetMenuItem(MenuCatalog.DrinkPearlMilkTeaId);
        var delivered = t >= 2.4;
        var drawerOpen = t >= 3.4;

        // Quầy ly bên trái
        ctx.Draw(RenderCommand.DrawRoundRect(224, 240, 150, 188, 14, "#FAF3EA", "#DEC3A8", 1.8));
        ctx.Draw(RenderCommand.DrawText("Quầy ly", 299, 260, UiFont("700 13px"), "#8C6249", "center", "middle"));
        ctx.Draw(RenderCommand.DrawRoundRect(256, 278, 86, 132, 10, "#FFF8EE", !delivered ? "#E07A5F" : "#D7BEA8", 2));
        if (!delivered && t < 0.8)
        {
            RenderMiniDrinkIcon(ctx, 299, 336, milkTea, 1.0);
            RenderDrinkSizeBadge(ctx, 326, 298, DrinkSize.Medium, 11);
        }

        // Bàn 2 có khách chờ ở giữa
        RenderDemoMiniTable(ctx, 520, 386, "Bàn 2");
        RenderDemoMiniCustomer(ctx, 520, 336);
        if (!delivered)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(474, 224, 92, 56, 12, "#FFFFFF", "#C8A98E", 1.8));
            RenderMiniDrinkIcon(ctx, 520, 254, milkTea, 0.58);
            RenderDrinkSizeBadge(ctx, 500, 238, DrinkSize.Medium, 9);
            RenderProgressBar(ctx, 474, 286, 92, 10, 0.82, "#4CAF50", trackRadius: 5, padding: 1);
        }
        else
        {
            ctx.Draw(RenderCommand.DrawRoundRect(460, 224, 120, 58, 12, "#FFFDF5", "#E69138", 2.2));
            ctx.Draw(RenderCommand.DrawText("Tính tiền!", 520, 241, UiFont("700 11.5px"), "#C85A32", "center", "middle"));
            ctx.Draw(RenderCommand.DrawText("Đưa 50k • Thối 26k", 520, 263, UiFont("700 10.5px"), "#5C3D2E", "center", "middle"));
        }

        // Tủ tiền thối mini bên phải
        ctx.Draw(RenderCommand.DrawRoundRect(682, 224, 376, 214, 14, drawerOpen ? "#7A523E" : "#FAF3EA", drawerOpen ? "#4A2E20" : "#DEC3A8", 2));
        ctx.Draw(RenderCommand.DrawText(
            "TỦ TIỀN THỐI (1k • 2k • 5k • 10k • 20k)",
            870, 248,
            UiFont("700 12px"),
            drawerOpen ? "#FDE2B8" : "#8C6249",
            "center",
            "middle"));
        string[] bills = ["1k", "2k", "5k", "10k", "20k"];
        string[] fills = ["#EFE3C2", "#E5E7EB", "#D6E9FA", "#FCE8C8", "#D3F0F4"];
        for (var i = 0; i < bills.Length; i++)
        {
            var bx = 696 + i * 71;
            var picked = drawerOpen && (i == 4 || (t >= 4.1 && i == 2) || (t >= 4.7 && i == 0));
            ctx.Draw(RenderCommand.DrawRoundRect(bx, 272, 62, 92, 8, fills[i], picked ? "#E05A47" : "#5C3D2E", picked ? 2.6 : 1.5));
            ctx.Draw(RenderCommand.DrawText(bills[i], bx + 31, 318, UiFont("700 16px"), "#3E271D", "center", "middle"));
        }

        if (drawerOpen)
        {
            var chosen = t >= 4.7 ? "26.000đ ✓ (+30.000đ gồm Tip!)" : t >= 4.1 ? "Đang chọn: 25.000đ / 26.000đ" : "Đang chọn: 20.000đ / 26.000đ";
            ctx.Draw(RenderCommand.DrawRoundRect(700, 382, 340, 40, 10, t >= 4.7 ? "#E8F5E9" : "#FFF8EE", "#4D8B52", 1.6));
            ctx.Draw(RenderCommand.DrawText(chosen, 870, 402, UiFont("700 13px"), "#2E7D32", "center", "middle"));
        }

        // Hoạt ảnh kéo ly 1 -> Bàn 2 (t = 0.8..2.4)
        if (t is >= 0.8 and < 2.4)
        {
            var p = EaseInOutCubic((t - 0.8) / 1.6);
            var dx = 299 + (520 - 299) * p;
            var dy = 336 + (320 - 336) * p - Math.Sin(p * Math.PI) * 52;
            ctx.Draw(RenderCommand.DrawCircle(dx, dy, 28, "#FFFDF9", "#E07A5F", 2, 0.92));
            RenderMiniDrinkIcon(ctx, dx, dy + 3, milkTea, 1.0);
            RenderDrinkSizeBadge(ctx, dx + 18, dy - 16, DrinkSize.Medium, 10);
            RenderDemoPointer(ctx, dx + 10, dy + 14, true);
        }
        else if (t is >= 2.7 and < 3.4)
        {
            RenderDemoPointer(ctx, 520, 260, t > 3.1);
        }

        return t < 2.4
            ? "1) Click chọn hoặc kéo-thả ly đúng Size tới Bàn khách."
            : t < 3.4
                ? "2) Khách dùng món xong sẽ gọi Tính tiền! Bấm vào Bàn khách để nhận tiền."
                : "3) Nếu khách đưa dư, mở Tủ Tiền chọn mệnh giá (1k–20k) thối đúng và nhận +25% Tip!";
    }

    private static void RenderDemoMiniStaff(RenderContext ctx, double cx, double cy, bool isChef, bool busy)
    {
        var bob = busy ? Math.Sin(ctx.Session.TutorialVideo.ElapsedSeconds * 12) * 3 : 0;
        cy += bob;
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 18, cy + 8, 36, 32, 10, isChef ? "#FFFFFF" : "#9C6644", "#5C3D2E", 1.5));
        if (isChef)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(cx - 12, cy + 14, 24, 24, 6, "#68B66D", "#3E7B43", 1.2));
        }

        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 8, 16, "#FDE2C8", "#5C3D2E", 1.6));
        ctx.Draw(RenderCommand.DrawCircle(cx - 5, cy - 8, 2, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 5, cy - 8, 2, "#3E271D"));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 3, 5, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 1.6));

        if (isChef)
        {
            ctx.Draw(RenderCommand.DrawCircle(cx - 7, cy - 26, 7, "#FFFFFF", "#B8A594", 1.2));
            ctx.Draw(RenderCommand.DrawCircle(cx, cy - 29, 8.5, "#FFFFFF", "#B8A594", 1.2));
            ctx.Draw(RenderCommand.DrawCircle(cx + 7, cy - 26, 7, "#FFFFFF", "#B8A594", 1.2));
            ctx.Draw(RenderCommand.DrawRoundRect(cx - 12, cy - 23, 24, 8, 3, "#FFFFFF", "#5C3D2E", 1.2));
        }
        else
        {
            ctx.Draw(RenderCommand.DrawArc(cx, cy - 16, 17, Math.PI, Math.PI * 2, "#5C3D2E", 1.4, "#E07A5F"));
        }
    }

    private static void RenderDemoMiniCustomer(RenderContext ctx, double cx, double cy)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 20, cy + 8, 40, 34, 12, "#6C9BCF", "#5C3D2E", 1.6));
        ctx.Draw(RenderCommand.DrawCircle(cx, cy - 8, 17, "#FDE2C8", "#5C3D2E", 1.6));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 12, 17, Math.PI, Math.PI * 2, null, 0, "#3D2B1F"));
        ctx.Draw(RenderCommand.DrawCircle(cx - 5, cy - 8, 2, "#3E271D"));
        ctx.Draw(RenderCommand.DrawCircle(cx + 5, cy - 8, 2, "#3E271D"));
        ctx.Draw(RenderCommand.DrawArc(cx, cy - 3, 5, 0.15 * Math.PI, 0.85 * Math.PI, "#3E271D", 1.6));
    }

    private static void RenderDemoMiniTable(RenderContext ctx, double cx, double y, string label)
    {
        ctx.Draw(RenderCommand.DrawRect(cx - 6, y, 12, 26, "#8C5A3C", "#5C3D2E", 1.2));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 46, y - 18, 92, 24, 8, "#DFAC7C", "#7C4D2B", 1.8));
        ctx.Draw(RenderCommand.DrawRoundRect(cx - 22, y - 12, 44, 14, 4, "#5C3D2E"));
        ctx.Draw(RenderCommand.DrawText(label, cx, y - 5, UiFont("700 9.5px"), "#FFF8EE", "center", "middle"));
    }

    private static void RenderDemoPill(RenderContext ctx, double x, double y, double w, double h, string label, string dotColor, bool selected)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, w, h, 9, selected ? "#FDE2B8" : "#FFF8EE", selected ? "#E07A5F" : "#D7BEA8", selected ? 2.4 : 1.5));
        ctx.Draw(RenderCommand.DrawCircle(x + 18, y + h / 2, 8, dotColor, "#5C3D2E", 1.3));
        ctx.Draw(RenderCommand.DrawText(label, x + 34, y + h / 2, UiFont("700 12.5px"), "#5C3D2E", "left", "middle"));
    }

    private static void RenderDemoSimpleButton(RenderContext ctx, double x, double y, double w, double h, string label, bool selected)
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, w, h, 8, selected ? "#FDE2B8" : "#FFF8EE", selected ? "#E07A5F" : "#D7BEA8", selected ? 2.2 : 1.4));
        ctx.Draw(RenderCommand.DrawText(label, x + w / 2, y + h / 2, UiFont("700 12px"), selected ? "#A83B2E" : "#5C3D2E", "center", "middle"));
    }

    private static void RenderDemoPointer(RenderContext ctx, double x, double y, bool clicking)
    {
        if (clicking)
        {
            ctx.Draw(RenderCommand.DrawCircle(x, y, 16, "#FF9F1C", "#E05A47", 2, 0.35));
        }

        ctx.Draw(RenderCommand.DrawCircle(x, y, 8, "#FFFFFF", "#3E271D", 2));
        ctx.Draw(RenderCommand.DrawCircle(x, y, 3, "#E07A5F"));
    }
}
