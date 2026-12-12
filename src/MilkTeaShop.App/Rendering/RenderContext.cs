using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Rendering;

/// <summary>
/// Ngữ cảnh dùng chung cho một lượt dựng lệnh vẽ Canvas và thu thập hitbox trong không gian 1280x720.
/// </summary>
internal sealed class RenderContext
{
    public RenderContext(
        List<RenderCommand>? commands,
        List<Hitbox>? hitboxes,
        GameSessionState session,
        InputState input,
        bool hasValidSave = false,
        bool isFirstTimeTutorial = false,
        string? saveSummaryText = null)
    {
        Commands = commands;
        Hitboxes = hitboxes;
        Session = session;
        Input = input;
        HasValidSave = hasValidSave;
        IsFirstTimeTutorial = isFirstTimeTutorial;
        SaveSummaryText = saveSummaryText;
    }

    public List<RenderCommand>? Commands { get; }
    public List<Hitbox>? Hitboxes { get; }
    public GameSessionState Session { get; }
    public InputState Input { get; }
    public bool HasValidSave { get; }
    public bool IsFirstTimeTutorial { get; }
    public string? SaveSummaryText { get; }

    public bool ShouldDraw => Commands is not null;

    public void Draw(RenderCommand command) => Commands?.Add(command);

    public void AddHitbox(Hitbox hitbox) => Hitboxes?.Add(hitbox);

    public bool IsHovered(Hitbox box) => box.Contains(Input.PointerX, Input.PointerY);
}
