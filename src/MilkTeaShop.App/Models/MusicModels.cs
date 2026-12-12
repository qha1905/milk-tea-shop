namespace MilkTeaShop.App.Models;

/// <summary>
/// Định nghĩa một bản nhạc nền Lo-fi lấy cảm hứng từ các ca khúc viral TikTok hợp vibe quán.
/// </summary>
public sealed record LofiTrackDefinition(
    string Id,
    string Title,
    string Subtitle,
    string MoodTag,
    int Bpm,
    string AccentColor);

/// <summary>
/// Danh sách nhạc nền Lo-fi viral TikTok Việt Nam chill quán cà phê & trà sữa.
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
            "Phép Màu (Lofi Chill)",
            "MAYDAYs ft. Minh Tốc • OST Đàn Cá Gỗ • Vibe quán chill nhẹ",
            "Hot TikTok",
            76,
            "#E07A5F"),
        new(
            TungNgayYeuEmId,
            "Từng Ngày Yêu Em (Lofi)",
            "Bùi Trường Linh • Giai điệu lãng mạn, ngọt dịu buổi chiều",
            "Viral TikTok",
            82,
            "#68B66D"),
        new(
            BauTroiMoiId,
            "Bầu Trời Mới (Acoustic Lofi)",
            "Da LAB ft. Minh Tốc & Lam • Nhịp tươi sáng mở quán",
            "Trending",
            86,
            "#6C9BCF"),
        new(
            ChuyenChungTaSauNayId,
            "Chuyện Chúng Ta Sau Này (Lofi)",
            "Slowed + Reverb • Deep Rhodes chill sâu lắng buổi tối",
            "Chill Đêm",
            70,
            "#8F5678")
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
