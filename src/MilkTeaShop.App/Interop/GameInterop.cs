using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Interop;

/// <summary>
/// Lớp interop trình duyệt kết nối vòng lặp 60 FPS JS với GameEngine bằng đúng một batch payload mỗi frame.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class GameInterop
{
    private static GameEngine? _engine;
    private static bool _initialized;

    public static async Task InitializeAsync(string canvasId)
    {
        if (_initialized)
        {
            return;
        }

        await JSHost.ImportAsync("gameInterop", "../js/gameInterop.js");

        _engine ??= new GameEngine(new SystemRandomSource(), new BrowserStorageAdapter());
        _initialized = true;

        await InitGameCanvasAsync(canvasId, GameConstants.LogicalWidth, GameConstants.LogicalHeight);
    }

    [JSExport]
    public static string StepFrame(
        double deltaTime,
        double pointerX,
        double pointerY,
        bool isPointerDown,
        bool justPressed,
        bool justReleased)
    {
        var engine = _engine ??= new GameEngine(new SystemRandomSource(), new BrowserStorageAdapter());
        var input = new InputState(pointerX, pointerY, isPointerDown, justPressed, justReleased);

        engine.Update(deltaTime, input);
        var batch = engine.Render();

        var activeTrack = LofiMusicCatalog.GetTrack(engine.Session.ActiveMusicTrackId);
        var payload = new FramePayload(
            batch.Commands,
            batch.SoundEvents,
            engine.Session.IsMuted,
            activeTrack.Id,
            engine.Session.IsMusicPlaying,
            activeTrack.YouTubeVideoId);
        return JsonSerializer.Serialize(payload, FramePayloadJsonContext.Default.FramePayload);
    }

    /// <summary>
    /// Lưu tức thì tiến trình giữa ngày khi người chơi thoát tab / khóa màn hình / chuyển ứng dụng trên điện thoại.
    /// </summary>
    [JSExport]
    public static void SaveNow()
    {
        _engine?.SaveMidDayProgress();
    }

    [JSImport("initGameCanvas", "gameInterop")]
    private static partial Task InitGameCanvasAsync(string canvasId, int logicalWidth, int logicalHeight);
}

public sealed record FramePayload(
    IReadOnlyList<RenderCommand> Commands,
    IReadOnlyList<SoundEvent> SoundEvents,
    bool IsMuted,
    string? MusicTrackId,
    bool IsMusicPlaying,
    string? MusicYouTubeVideoId);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
[JsonSerializable(typeof(FramePayload))]
internal sealed partial class FramePayloadJsonContext : JsonSerializerContext;
