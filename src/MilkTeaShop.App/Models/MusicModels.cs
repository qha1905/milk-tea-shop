namespace MilkTeaShop.App.Models;

/// <summary>
/// Định nghĩa một bản nhạc nền Lo-fi xu hướng cho quán.
/// </summary>
public sealed record LofiTrackDefinition(
    string Id,
    string Title,
    string Subtitle,
    string MoodTag,
    int Bpm,
    string AccentColor);

/// <summary>
/// Danh mục các bản nhạc Lo-fi chill để người chơi lựa chọn phát tại quán.
/// </summary>
public static class LofiMusicCatalog
{
    public const string SaigonRainId = "saigon_rain";
    public const string MilkTeaAfternoonId = "milk_tea_afternoon";
    public const string OldQuarterNightId = "old_quarter_night";
    public const string MorningSunshineId = "morning_sunshine";

    public const string DefaultTrackId = MilkTeaAfternoonId;

    public static IReadOnlyList<LofiTrackDefinition> AllTracks { get; } =
    [
        new(
            MilkTeaAfternoonId,
            "Chiều Trà Sữa",
            "Giai điệu Rhodes êm dịu • Nhịp quán quen ấm cúng",
            "Trending",
            82,
            "#E07A5F"),
        new(
            SaigonRainId,
            "Sài Gòn Mưa Phùn",
            "Hợp âm Jazz 7th chậm rãi • Tiếng đĩa than chill mưa nhẹ",
            "Chill Mưa",
            72,
            "#6C9BCF"),
        new(
            OldQuarterNightId,
            "Đêm Phố Cổ",
            "Lo-fi đêm muộn mơ màng • Bass trầm thư giãn",
            "Late Night",
            68,
            "#8F5678"),
        new(
            MorningSunshineId,
            "Nắng Sáng Ban Mai",
            "Giai điệu tươi sáng mở quán • Nhịp nhanh năng lượng",
            "Mở Quán",
            88,
            "#68B66D")
    ];

    private static readonly Dictionary<string, LofiTrackDefinition> TracksById =
        AllTracks.ToDictionary(t => t.Id, StringComparer.Ordinal);

    public static bool ContainsTrack(string? trackId) =>
        !string.IsNullOrEmpty(trackId) && TracksById.ContainsKey(trackId);

    public static LofiTrackDefinition GetTrack(string? trackId) =>
        trackId is not null && TracksById.TryGetValue(trackId, out var track)
            ? track
            : AllTracks[0];
}
