namespace MilkTeaShop.App.Models;

/// <summary>
/// Định nghĩa một UpgradeItem có thể mua trong Shop Phase.
/// </summary>
public sealed record UpgradeDefinition(
    string Id,
    string Name,
    string EffectDescription,
    IReadOnlyList<int> LevelPrices,
    string AccentColor,
    string? UnlockMenuItemId = null,
    IReadOnlyList<int>? RequiredShopLevels = null)
{
    public int MaxLevel => LevelPrices.Count;
    public bool IsMenuUnlock => UnlockMenuItemId is not null;
}

/// <summary>
/// Danh mục 6 UpgradeItem trong Shop Phase (bao gồm Mở Rộng Quán khi lên cấp).
/// </summary>
public static class UpgradeCatalog
{
    public const string DrinkSpeedId = "drink_speed";
    public const string SnackSpeedId = "snack_speed";
    public const string PatienceId = "patience";
    public const string UnlockMatchaId = "unlock_matcha_kem_cheese";
    public const string UnlockCheeseFriesId = "unlock_khoai_tay_lac_pho_mai";
    public const string ShopExpansionId = "shop_expansion";

    public static IReadOnlyList<UpgradeDefinition> AllUpgrades { get; } =
    [
        new(
            DrinkSpeedId,
            "Máy Lắc Trà Cao Cấp",
            "Giảm 15%/cấp thời gian pha đồ uống",
            [60_000, 110_000, 180_000],
            "#D9A066"),
        new(
            SnackSpeedId,
            "Bếp Chiên & Trộn Siêu Tốc",
            "Giảm 15%/cấp thời gian chế biến ăn vặt",
            [60_000, 110_000, 180_000],
            "#F4B942"),
        new(
            PatienceId,
            "Quạt Mát & Nhạc Lo-fi",
            "Tăng +20%/cấp thời gian kiên nhẫn khách",
            [70_000, 130_000, 200_000],
            "#6C9BCF"),
        new(
            UnlockMatchaId,
            "Mở khóa: Matcha Kem Cheese",
            "Mở món 32.000đ + Matcha & Kem Cheese",
            [100_000],
            "#68B66D",
            MenuCatalog.DrinkMatchaCheeseId),
        new(
            UnlockCheeseFriesId,
            "Mở khóa: Khoai Tây Lắc Phô Mai",
            "Mở món 30.000đ trên Bếp Chiên (3.2s)",
            [100_000],
            "#F5B700",
            MenuCatalog.SnackCheeseFriesId),
        new(
            ShopExpansionId,
            "Mở Rộng Quán",
            "Thêm bàn (5→6), mở rộng Quầy ly & Khay",
            [120_000, 220_000],
            "#E07A5F",
            RequiredShopLevels: [2, 3])
    ];

    private static readonly Dictionary<string, UpgradeDefinition> UpgradesById =
        AllUpgrades.ToDictionary(u => u.Id, StringComparer.Ordinal);

    private sealed record UpgradeHandler(
        Func<GameSessionState, int> GetLevel,
        Action<GameSessionState> Apply);

    private static readonly Dictionary<string, UpgradeHandler> LevelUpgradeHandlers = new(StringComparer.Ordinal)
    {
        [DrinkSpeedId] = new(s => s.DrinkSpeedUpgradeLevel, s => s.DrinkSpeedUpgradeLevel++),
        [SnackSpeedId] = new(s => s.SnackSpeedUpgradeLevel, s => s.SnackSpeedUpgradeLevel++),
        [PatienceId] = new(s => s.PatienceUpgradeLevel, s => s.PatienceUpgradeLevel++),
        [ShopExpansionId] = new(s => s.ShopExpansionLevel, s =>
        {
            s.ShopExpansionLevel++;
            s.SyncExpansionCapacities();
        })
    };

    public static UpgradeDefinition? FindUpgrade(string id) =>
        UpgradesById.TryGetValue(id, out var upgrade) ? upgrade : null;

    public static int GetCurrentLevel(GameSessionState session, UpgradeDefinition upgrade)
    {
        if (upgrade.UnlockMenuItemId is not null)
        {
            return session.UnlockedMenuItemIds.Contains(upgrade.UnlockMenuItemId) ? 1 : 0;
        }

        return LevelUpgradeHandlers.TryGetValue(upgrade.Id, out var handler)
            ? handler.GetLevel(session)
            : 0;
    }

    public static int? GetNextPrice(GameSessionState session, UpgradeDefinition upgrade)
    {
        var level = GetCurrentLevel(session, upgrade);
        return level < upgrade.MaxLevel ? upgrade.LevelPrices[level] : null;
    }

    public static int? GetRequiredShopLevel(GameSessionState session, UpgradeDefinition upgrade)
    {
        if (upgrade.RequiredShopLevels is null)
        {
            return null;
        }

        var level = GetCurrentLevel(session, upgrade);
        return level < upgrade.RequiredShopLevels.Count ? upgrade.RequiredShopLevels[level] : null;
    }

    public static void ApplyUpgrade(GameSessionState session, UpgradeDefinition upgrade)
    {
        if (upgrade.UnlockMenuItemId is not null)
        {
            session.UnlockedMenuItemIds.Add(upgrade.UnlockMenuItemId);
            return;
        }

        if (LevelUpgradeHandlers.TryGetValue(upgrade.Id, out var handler))
        {
            handler.Apply(session);
        }
    }
}
