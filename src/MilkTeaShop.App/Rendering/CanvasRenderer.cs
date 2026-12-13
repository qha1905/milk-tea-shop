using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

public sealed partial class CanvasRenderer
{
    private const string UiFontFamily = "'Segoe UI', 'Nunito', sans-serif";

    private static readonly GameSessionState EmptySession = new();

    private static readonly Hitbox ContinueHitbox = new(HitboxIds.ContinueButton, 345, 444, 280, 64);
    private static readonly Hitbox NewGameWithContinueHitbox = new(HitboxIds.NewGameButton, 655, 444, 280, 64);
    private static readonly Hitbox NewGameHitbox = new(HitboxIds.NewGameButton, 500, 444, 280, 64);
    private static readonly Hitbox MenuTutorialHitbox = new(HitboxIds.MenuTutorialButton, 500, 524, 280, 50);
    private static readonly Hitbox MenuMuteHitbox = new(HitboxIds.MuteButton, 872, 128, 124, 42);
    private static readonly Hitbox NextDayHitbox = new(HitboxIds.NextDayButton, 878, 620, 370, 64);
    private static readonly Hitbox HudMusicHitbox = new(HitboxIds.HudMusicButton, 572, 8, 112, 48);
    private static readonly Hitbox HudFeedbackHitbox = new(HitboxIds.HudFeedbackButton, 690, 8, 106, 48);
    private static readonly Hitbox HudTutorialHitbox = new(HitboxIds.HudTutorialButton, 802, 8, 114, 48);
    private static readonly Hitbox RecipeBookHitbox = new(HitboxIds.RecipeBookButton, 922, 8, 114, 48);
    private static readonly Hitbox MuteHitbox = new(HitboxIds.MuteButton, 1042, 8, 106, 48);
    private static readonly Hitbox PauseHitbox = new(HitboxIds.PauseButton, 1154, 8, 114, 48);
    private static readonly Hitbox CloseShopHitbox = new(HitboxIds.CloseShopButton, 968, 350, 282, 34);
    private static readonly Hitbox ConfirmOrderHitbox = new(HitboxIds.ConfirmOrderButton, 18, 280, 140, 50);
    private static readonly Hitbox ResumeHitbox = new(HitboxIds.ResumeButton, 490, 330, 300, 56);
    private static readonly Hitbox BackToMenuHitbox = new(HitboxIds.BackToMenuButton, 490, 404, 300, 56);
    private static readonly Hitbox CloseRecipeBookHitbox = new(HitboxIds.CloseRecipeBookButton, 520, 594, 240, 48);
    private static readonly Hitbox CloseTutorialHitbox = new(HitboxIds.CloseTutorialButton, 520, 586, 240, 50);
    private static readonly Hitbox SkipGuidedTutorialHitbox = new(HitboxIds.SkipGuidedTutorialButton, 1152, 351, 96, 32);
    private static readonly Hitbox RetryDayHitbox = new(HitboxIds.RetryDayButton, 455, 404, 370, 56);
    private static readonly Hitbox RestartRunHitbox = new(HitboxIds.RestartRunButton, 455, 476, 370, 56);
    private static readonly Hitbox ClearDrinkHitbox = new(HitboxIds.ClearDrinkButton, 180, 626, 114, 48);
    private static readonly Hitbox BrewDrinkHitbox = new(HitboxIds.BrewDrinkButton, 302, 626, 136, 48);
    private static readonly Hitbox TrashHitbox = new(HitboxIds.TrashButton, 448, 598, 176, 104);

    private readonly record struct PushButtonStyle(
        string NormalFill,
        string HoverFill,
        string StrokeColor,
        string TextColor = "#FFFFFF",
        double Radius = 16,
        double ShadowOffset = 4,
        string FontSpec = "700 20px");

    public IReadOnlyList<Hitbox> GetMenuHitboxes(bool hasValidSave = false) =>
        CollectHitboxes(EmptySession, hasValidSave, RenderMenu);

    public IReadOnlyList<Hitbox> GetTutorialHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderTutorialOverlay);

    public IReadOnlyList<Hitbox> GetMusicPlayerHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderMusicPlayerOverlay);

    public IReadOnlyList<Hitbox> GetFeedbackHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderFeedbackOverlay);

    public IReadOnlyList<Hitbox> GetCashRegisterHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderCashRegisterOverlay);

    public IReadOnlyList<Hitbox> GetPausedHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderPausedOverlay);

    public IReadOnlyList<Hitbox> GetRecipeBookHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderRecipeBookOverlay);

    public IReadOnlyList<Hitbox> GetGameOverHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderGameOverOverlay);

    public IReadOnlyList<Hitbox> GetShopHitboxes() =>
        CollectHitboxes(EmptySession, false, RenderShop);

    public IReadOnlyList<Hitbox> GetPlayingHitboxes(GameSessionState session) =>
        CollectHitboxes(session, false, RenderPlaying);

    public RenderBatch Render(
        GameState state,
        GameSessionState session,
        InputState input,
        IReadOnlyList<SoundEvent> soundEvents,
        bool hasValidSave = false,
        bool tutorialFromMenu = false,
        bool isFirstTimeTutorial = false,
        bool musicFromShop = false,
        string? saveSummaryText = null,
        bool feedbackFromShop = false)
    {
        var commands = new List<RenderCommand>(512);
        var hitboxes = new List<Hitbox>(48);
        var context = new RenderContext(commands, hitboxes, session, input, hasValidSave, isFirstTimeTutorial, saveSummaryText);

        switch (state)
        {
            case GameState.Menu:
                RenderMenu(context);
                break;
            case GameState.Tutorial:
                if (tutorialFromMenu)
                {
                    RenderMenu(new RenderContext(commands, null, session, InputState.Empty, hasValidSave, saveSummaryText: saveSummaryText));
                }
                else
                {
                    RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                }
                RenderTutorialOverlay(context);
                break;
            case GameState.MusicPlayer:
                if (musicFromShop)
                {
                    RenderShop(new RenderContext(commands, null, session, InputState.Empty));
                }
                else
                {
                    RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                }
                RenderMusicPlayerOverlay(context);
                break;
            case GameState.Feedback:
                if (feedbackFromShop)
                {
                    RenderShop(new RenderContext(commands, null, session, InputState.Empty));
                }
                else
                {
                    RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                }
                RenderFeedbackOverlay(context);
                break;
            case GameState.Playing:
                RenderPlaying(context);
                break;
            case GameState.CashRegister:
                RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                RenderCashRegisterOverlay(context);
                break;
            case GameState.Paused:
                RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                RenderPausedOverlay(context);
                break;
            case GameState.RecipeBook:
                RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                RenderRecipeBookOverlay(context);
                break;
            case GameState.Shop:
                RenderShop(context);
                break;
            case GameState.GameOver:
                RenderPlaying(new RenderContext(commands, null, session, InputState.Empty));
                RenderGameOverOverlay(context);
                break;
        }

        return new RenderBatch(commands, hitboxes, soundEvents);
    }

    private static IReadOnlyList<Hitbox> CollectHitboxes(
        GameSessionState session,
        bool hasValidSave,
        Action<RenderContext> build)
    {
        var hitboxes = new List<Hitbox>(48);
        build(new RenderContext(null, hitboxes, session, InputState.Empty, hasValidSave));
        return hitboxes;
    }

    private static string UiFont(string weightAndSize) => $"{weightAndSize} {UiFontFamily}";

    private static void RenderPushButton(RenderContext ctx, Hitbox box, string label, PushButtonStyle style)
    {
        ctx.AddHitbox(box);
        if (!ctx.ShouldDraw)
        {
            return;
        }

        var hovered = ctx.IsHovered(box);
        var y = hovered && ctx.Input.IsPointerDown ? box.Y + 2 : box.Y;
        var fill = hovered ? style.HoverFill : style.NormalFill;

        ctx.Draw(RenderCommand.DrawRoundRect(box.X, y + style.ShadowOffset, box.Width, box.Height, style.Radius, style.StrokeColor));
        ctx.Draw(RenderCommand.DrawRoundRect(box.X, y, box.Width, box.Height, style.Radius, fill, style.StrokeColor, 2));
        ctx.Draw(RenderCommand.DrawText(
            label,
            box.X + box.Width / 2,
            y + box.Height / 2,
            UiFont(style.FontSpec),
            style.TextColor,
            "center",
            "middle"));
    }

    private static void RenderProgressBar(
        RenderContext ctx,
        double x,
        double y,
        double width,
        double height,
        double progress,
        string fillColor,
        string trackFill = "#EFE4D8",
        string trackStroke = "#C8A98E",
        double trackRadius = 8,
        double padding = 2,
        string? label = null,
        string labelFontSpec = "700 11px",
        string labelColor = "#3E271D")
    {
        ctx.Draw(RenderCommand.DrawRoundRect(x, y, width, height, trackRadius, trackFill, trackStroke, 1.5));

        var innerWidth = Math.Max(0, (width - padding * 2) * Math.Clamp(progress, 0, 1));
        var minVisibleWidth = padding >= 2 ? 1.0 : 0.5;
        if (innerWidth > minVisibleWidth)
        {
            ctx.Draw(RenderCommand.DrawRoundRect(
                x + padding,
                y + padding,
                innerWidth,
                height - padding * 2,
                Math.Max(1, trackRadius - padding),
                fillColor));
        }

        if (!string.IsNullOrEmpty(label))
        {
            ctx.Draw(RenderCommand.DrawText(
                label,
                x + width / 2,
                y + height / 2,
                UiFont(labelFontSpec),
                labelColor,
                "center",
                "middle"));
        }
    }
}
