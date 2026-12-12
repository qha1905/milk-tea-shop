namespace MilkTeaShop.App.Models;

/// <summary>
/// Định nghĩa một bản nhạc nền có lời (phát bản vocal chính thức qua YouTube, tự dự phòng Lofi khi mất mạng).
/// </summary>
public sealed record LofiTrackDefinition(
    string Id,
    string Title,
    string Subtitle,
    string MoodTag,
    int Bpm,
    string AccentColor,
    string YouTubeVideoId);

/// <summary>
/// Danh sách 4 ca khúc có lời đang viral TikTok Việt Nam phù hợp vibe quán trà sữa & cà phê.
/// </summary>
public static class LofiMusicCatalog
{
    public const string PhepMauId = "phep_mau_lofi";
    public const string TungNgayYeuEmId = "tung_ngay_yeu_em_lofi";
    public const string BauTroiMoiId = "bau_troi_moi_lofi";
    public const string ChuyenChungTaSauNayId = "chuyen_chung_ta_sau_nay_lofi";

    public const string DefaultTrackId = PhepMauId;

    public static IReadOnlyList<LofiTrackDefinition> AllTracks { get; } =
    [
        new(
            PhepMauId,
            "Phép Màu (Có lời)",
            "MAYDAYs ft. Minh Tốc • OST Đàn Cá Gỗ • Bản có lời chính thức",
            "Có lời • Hot",
            76,
            "#E07A5F",
            "jPjQJYKhhk4"),
        new(
            TungNgayYeuEmId,
            "Từng Ngày Yêu Em (Có lời)",
            "buitruonglinh • Bản có lời chính thức • Ngọt dịu vibe quán",
            "Có lời • Chill",
            82,
            "#68B66D",
            "f-VsoLm4i5c"),
        new(
            BauTroiMoiId,
            "Bầu Trời Mới (Có lời)",
            "Da LAB ft. Minh Tốc & Lam • Bản có lời tươi sáng mở quán",
            "Có lời • Vibe",
            86,
            "#6C9BCF",
            "Z1D26z9l8y8"),
        new(
            ChuyenChungTaSauNayId,
            "Chuyện Chúng Ta Sau Này (Có lời)",
            "Hải Đăng Doo ft. Weeza • Bản có lời chill sâu lắng buổi tối",
            "Có lời • Đêm",
            70,
            "#8F5678",
            "n8mpshmZ1L4")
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
