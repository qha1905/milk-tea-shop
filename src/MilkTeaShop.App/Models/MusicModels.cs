namespace MilkTeaShop.App.Models;

/// <summary>
/// Định nghĩa một bản nhạc nền quán (gồm cả bản có lời chính thức và bản Lo-fi không lời chill quán).
/// </summary>
public sealed record LofiTrackDefinition(
    string Id,
    string Title,
    string Subtitle,
    string MoodTag,
    int Bpm,
    string AccentColor,
    string? YouTubeVideoId = null)
{
    public bool HasVocals => !string.IsNullOrEmpty(YouTubeVideoId);
}

/// <summary>
/// Danh sách 8 bản nhạc nền quán: 4 ca khúc có lời viral TikTok &amp; 4 bản Lo-fi không lời chill quán.
/// </summary>
public static class LofiMusicCatalog
{
    public const string PhepMauId = "phep_mau_lofi";
    public const string TungNgayYeuEmId = "tung_ngay_yeu_em_lofi";
    public const string BauTroiMoiId = "bau_troi_moi_lofi";
    public const string ChuyenChungTaSauNayId = "chuyen_chung_ta_sau_nay_lofi";

    public const string MilkTeaAfternoonId = "milk_tea_afternoon";
    public const string SaigonRainId = "saigon_rain";
    public const string MorningCoffeeId = "morning_coffee_lofi";
    public const string LateNightLampId = "late_night_lamp_lofi";

    public const string DefaultTrackId = MilkTeaAfternoonId;

    public static IReadOnlyList<LofiTrackDefinition> AllTracks { get; } =
    [
        // 4 bài Nhạc có lời viral TikTok
        new(
            PhepMauId,
            "Phép Màu (Có lời)",
            "MAYDAYs ft. Minh Tốc • OST Đàn Cá Gỗ",
            "Có lời • Hot",
            76,
            "#E07A5F",
            "jPjQJYKhhk4"),
        new(
            TungNgayYeuEmId,
            "Từng Ngày Yêu Em (Có lời)",
            "buitruonglinh • Bản có lời chính thức",
            "Có lời • Chill",
            82,
            "#68B66D",
            "f-VsoLm4i5c"),
        new(
            BauTroiMoiId,
            "Bầu Trời Mới (Có lời)",
            "Da LAB ft. Minh Tốc & Lam • Mở quán",
            "Có lời • Vibe",
            86,
            "#6C9BCF",
            "Z1D26z9l8y8"),
        new(
            ChuyenChungTaSauNayId,
            "Chuyện Chúng Ta Sau Này (Có lời)",
            "Hải Đăng Doo ft. Weeza • Chill đêm",
            "Có lời • Đêm",
            70,
            "#8F5678",
            "n8mpshmZ1L4"),

        // 4 bài Lo-fi không lời chill quán (chơi mượt 100% cả khi ngoại tuyến)
        new(
            MilkTeaAfternoonId,
            "Trà Sữa Chiều Thu (Lofi)",
            "Rhodes ấm áp • Nhịp chill nhẹ nhàng",
            "Không lời",
            74,
            "#D98E1F"),
        new(
            SaigonRainId,
            "Sài Gòn Mưa Phùn (Lofi)",
            "Piano dịu êm • Góc phố mưa lãng mạn",
            "Không lời",
            72,
            "#5B8DBE"),
        new(
            MorningCoffeeId,
            "Cà Phê Sáng Góc Phố (Lofi)",
            "Jazz hop tươi sáng • Mở quán đầu ngày",
            "Không lời",
            84,
            "#7A523E"),
        new(
            LateNightLampId,
            "Đèn Vàng Đêm Muộn (Lofi)",
            "Deep chords ấm • Thư giãn cuối ca",
            "Không lời",
            68,
            "#7E57C2")
    ];

    public static IReadOnlyList<LofiTrackDefinition> VocalTracks { get; } =
        AllTracks.Where(t => t.HasVocals).ToList();

    public static IReadOnlyList<LofiTrackDefinition> InstrumentalTracks { get; } =
        AllTracks.Where(t => !t.HasVocals).ToList();

    private static readonly Dictionary<string, LofiTrackDefinition> TracksById =
        AllTracks.ToDictionary(t => t.Id, StringComparer.Ordinal);

    public static bool ContainsTrack(string? trackId) =>
        !string.IsNullOrEmpty(trackId) && TracksById.ContainsKey(trackId);

    public static LofiTrackDefinition GetTrack(string? trackId) =>
        trackId is not null && TracksById.TryGetValue(trackId, out var track)
            ? track
            : TracksById[DefaultTrackId];
}
