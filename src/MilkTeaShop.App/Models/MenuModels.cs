using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Nhóm nguyên liệu tại Drink Station (chọn không phụ thuộc thứ tự).
/// </summary>
public enum IngredientGroup
{
    Base,
    Mix,
    Topping
}

/// <summary>
/// Phân loại món trong thực đơn.
/// </summary>
public enum MenuItemCategory
{
    Drink,
    Snack
}

/// <summary>
/// Thiết bị chế biến tại Snack Station.
/// </summary>
public enum SnackDeviceType
{
    Fryer,
    Mixer
}

/// <summary>
/// Kích cỡ ly đồ uống mà Customer chọn khi gọi món.
/// </summary>
public enum DrinkSize
{
    Small,
    Medium,
    Large
}

/// <summary>
/// Định nghĩa một nguyên liệu dùng để ghép Recipe tại Drink Station.
/// </summary>
public sealed record IngredientDefinition(
    string Id,
    string Name,
    IngredientGroup Group,
    string Color,
    string AccentColor);

/// <summary>
/// Định nghĩa một MenuItem trong thực đơn của quán.
/// </summary>
public sealed record MenuItemDefinition(
    string Id,
    string Name,
    int Price,
    MenuItemCategory Category,
    bool UnlockedByDefault,
    string PrimaryColor,
    string SecondaryColor,
    string AccentColor);

/// <summary>
/// Công thức 3 nguyên liệu để pha một MenuItem đồ uống.
/// </summary>
public sealed record RecipeDefinition(
    string MenuItemId,
    string BaseIngredientId,
    string MixIngredientId,
    string ToppingIngredientId);

/// <summary>
/// Định nghĩa món ăn vặt, thiết bị chế biến và công thức nguyên liệu tại Snack Station.
/// </summary>
public sealed record SnackRecipeDefinition(
    string MenuItemId,
    SnackDeviceType Device,
    double BaseDurationSeconds,
    string IngredientsSummary);

/// <summary>
/// Danh mục cố định các nguyên liệu, MenuItem và Recipe trong trò chơi.
/// </summary>
public static class MenuCatalog
{
    public const string DrinkPearlMilkTeaId = "tra_sua_tran_chau";
    public const string DrinkPeachTeaId = "tra_dao_cam_sa";
    public const string DrinkMatchaCheeseId = "matcha_kem_cheese";
    public const string DrinkBlackCoffeeId = "ca_phe_den";
    public const string DrinkMilkCoffeeId = "ca_phe_sua";
    public const string SnackFriedFishBallsId = "ca_vien_chien";
    public const string SnackMixedRicePaperId = "banh_trang_tron";
    public const string SnackCheeseFriesId = "khoai_tay_lac_pho_mai";
    public const string SnackFriedSausageId = "xuc_xich_chien";
    public const string SnackShakenMangoId = "xoai_lac_muoi_ot";

    public const string IngBlackTeaId = "tra_den";
    public const string IngPeachTeaId = "tra_dao";
    public const string IngCoffeeId = "ca_phe";
    public const string IngMatchaId = "matcha";
    public const string IngFreshMilkId = "sua_tuoi";
    public const string IngLemongrassOrangeId = "cam_sa";
    public const string IngCondensedMilkId = "sua_dac";
    public const string IngBrownSugarId = "duong_den";
    public const string IngPearlId = "tran_chau";
    public const string IngPeachSliceId = "dao_mieng";
    public const string IngIceCubeId = "da_vien";
    public const string IngCreamCheeseId = "kem_cheese";

    public static IReadOnlyList<IngredientDefinition> AllIngredients { get; } =
    [
        new(IngBlackTeaId, "Trà Đen", IngredientGroup.Base, "#B86B35", "#7C3F19"),
        new(IngPeachTeaId, "Trà Đào", IngredientGroup.Base, "#E88B5A", "#C45B2C"),
        new(IngCoffeeId, "Cà Phê", IngredientGroup.Base, "#4A2B18", "#2B160B"),
        new(IngMatchaId, "Matcha", IngredientGroup.Base, "#68B66D", "#3E7B43"),
        new(IngFreshMilkId, "Sữa Tươi", IngredientGroup.Mix, "#FFF8EE", "#E6D5BF"),
        new(IngLemongrassOrangeId, "Cam Sả", IngredientGroup.Mix, "#F4B942", "#D98E1F"),
        new(IngCondensedMilkId, "Sữa Đặc", IngredientGroup.Mix, "#F7E6C4", "#D8BA88"),
        new(IngBrownSugarId, "Đường Đen", IngredientGroup.Mix, "#7B4B2A", "#4E2D16"),
        new(IngPearlId, "Trân Châu", IngredientGroup.Topping, "#4A2C2A", "#2C1817"),
        new(IngPeachSliceId, "Đào Miếng", IngredientGroup.Topping, "#FF9E64", "#E06D3B"),
        new(IngIceCubeId, "Đá Viên", IngredientGroup.Topping, "#D7F0FC", "#7EC2E6"),
        new(IngCreamCheeseId, "Kem Cheese", IngredientGroup.Topping, "#FFF3C4", "#E3C16F")
    ];

    public static IReadOnlyList<MenuItemDefinition> AllMenuItems { get; } =
    [
        new(DrinkPearlMilkTeaId, "Trà sữa trân châu", 20_000, MenuItemCategory.Drink, true, "#D9A066", "#FFF8EE", "#4A2C2A"),
        new(DrinkPeachTeaId, "Trà đào cam sả", 22_000, MenuItemCategory.Drink, true, "#F2994A", "#FDE2B8", "#E06D3B"),
        new(DrinkMatchaCheeseId, "Matcha Kem Cheese", 32_000, MenuItemCategory.Drink, false, "#68B66D", "#FFF8EE", "#3E7B43"),
        new(SnackFriedFishBallsId, "Cá viên chiên", 18_000, MenuItemCategory.Snack, true, "#F4B942", "#FFE5A3", "#D9534F"),
        new(SnackMixedRicePaperId, "Bánh tráng trộn", 20_000, MenuItemCategory.Snack, true, "#E67E22", "#FFF0D6", "#5D9C59"),
        new(SnackCheeseFriesId, "Khoai tây lắc phô mai", 30_000, MenuItemCategory.Snack, false, "#F5B700", "#FFF3C4", "#D9534F"),
        new(DrinkBlackCoffeeId, "Cà phê đen đá", 18_000, MenuItemCategory.Drink, true, "#4A2B18", "#D7F0FC", "#2B160B"),
        new(DrinkMilkCoffeeId, "Cà phê sữa đá", 22_000, MenuItemCategory.Drink, true, "#9B6239", "#F7E6C4", "#4A2B18"),
        new(SnackFriedSausageId, "Xúc xích chiên", 16_000, MenuItemCategory.Snack, true, "#C84B31", "#FFE3CE", "#D93829"),
        new(SnackShakenMangoId, "Xoài lắc muối ớt", 18_000, MenuItemCategory.Snack, true, "#F4C430", "#E9F5D8", "#D94B38")
    ];

    public static IReadOnlyList<RecipeDefinition> DrinkRecipes { get; } =
    [
        new(DrinkPearlMilkTeaId, IngBlackTeaId, IngFreshMilkId, IngPearlId),
        new(DrinkPeachTeaId, IngPeachTeaId, IngLemongrassOrangeId, IngPeachSliceId),
        new(DrinkBlackCoffeeId, IngCoffeeId, IngBrownSugarId, IngIceCubeId),
        new(DrinkMilkCoffeeId, IngCoffeeId, IngCondensedMilkId, IngIceCubeId),
        new(DrinkMatchaCheeseId, IngMatchaId, IngFreshMilkId, IngCreamCheeseId)
    ];

    public static IReadOnlyList<SnackRecipeDefinition> SnackRecipes { get; } =
    [
        new(SnackFriedFishBallsId, SnackDeviceType.Fryer, GameConstants.FriedFishBallsDurationSeconds, "Cá viên + Xiên que + Tương ớt"),
        new(SnackMixedRicePaperId, SnackDeviceType.Mixer, GameConstants.MixedRicePaperDurationSeconds, "Bánh tráng + Trứng cút + Rau răm + Muối tôm"),
        new(SnackFriedSausageId, SnackDeviceType.Fryer, GameConstants.FriedSausageDurationSeconds, "Xúc xích đức + Khứa giòn + Tương cà & tương ớt"),
        new(SnackShakenMangoId, SnackDeviceType.Mixer, GameConstants.ShakenMangoDurationSeconds, "Xoài xanh keo + Muối tôm Tây Ninh + Đường ớt"),
        new(SnackCheeseFriesId, SnackDeviceType.Fryer, GameConstants.CheeseFriesDurationSeconds, "Khoai tây cắt thanh + Bột phô mai lắc")
    ];

    private static readonly Dictionary<string, MenuItemDefinition> MenuItemsById =
        AllMenuItems.ToDictionary(m => m.Id, StringComparer.Ordinal);

    private static readonly Dictionary<string, IngredientDefinition> IngredientsById =
        AllIngredients.ToDictionary(i => i.Id, StringComparer.Ordinal);

    public static MenuItemDefinition GetMenuItem(string id) => MenuItemsById[id];

    public static bool ContainsMenuItem(string id) => MenuItemsById.ContainsKey(id);

    public static IngredientDefinition GetIngredient(string id) => IngredientsById[id];

    /// <summary>
    /// Trả về danh sách ID các MenuItem được mở khóa mặc định khi bắt đầu lượt chơi mới.
    /// </summary>
    public static IEnumerable<string> GetDefaultUnlockedIds() =>
        AllMenuItems
            .Where(m => m.UnlockedByDefault)
            .Select(m => m.Id);

    public static IReadOnlyList<MenuItemDefinition> GetUnlockedMenuItems(IReadOnlySet<string> unlockedIds) =>
        AllMenuItems
            .Where(m => unlockedIds.Contains(m.Id))
            .ToList();

    public static IReadOnlyList<SnackRecipeDefinition> GetUnlockedSnacksForDevice(
        SnackDeviceType device,
        IReadOnlySet<string> unlockedIds) =>
        SnackRecipes
            .Where(r => r.Device == device && unlockedIds.Contains(r.MenuItemId))
            .ToList();

    public static SnackRecipeDefinition? FindSnackRecipe(string menuItemId) =>
        SnackRecipes.FirstOrDefault(r => r.MenuItemId == menuItemId);

    public static IReadOnlyList<IngredientDefinition> GetIngredientsForGroup(
        IngredientGroup group,
        IReadOnlySet<string> unlockedMenuItemIds)
    {
        var activeRecipes = DrinkRecipes
            .Where(r => unlockedMenuItemIds.Contains(r.MenuItemId))
            .ToList();

        var activeIngredientIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var recipe in activeRecipes)
        {
            activeIngredientIds.Add(recipe.BaseIngredientId);
            activeIngredientIds.Add(recipe.MixIngredientId);
            activeIngredientIds.Add(recipe.ToppingIngredientId);
        }

        return AllIngredients
            .Where(i => i.Group == group && activeIngredientIds.Contains(i.Id))
            .ToList();
    }

    public static IReadOnlyList<DrinkSize> AllDrinkSizes { get; } =
        [DrinkSize.Small, DrinkSize.Medium, DrinkSize.Large];

    public static string GetDrinkSizeCode(DrinkSize size) => size switch
    {
        DrinkSize.Small => "S",
        DrinkSize.Medium => "M",
        DrinkSize.Large => "L",
        _ => "M"
    };

    public static string GetDrinkSizeLabel(DrinkSize size) => size switch
    {
        DrinkSize.Small => "Nhỏ",
        DrinkSize.Medium => "Vừa",
        DrinkSize.Large => "Lớn",
        _ => "Vừa"
    };

    public static int GetDrinkSizeSurcharge(DrinkSize size) => size switch
    {
        DrinkSize.Small => 0,
        DrinkSize.Medium => 4_000,
        DrinkSize.Large => 8_000,
        _ => 0
    };

    public static bool TryParseDrinkSizeCode(string code, out DrinkSize size)
    {
        switch (code)
        {
            case "S":
                size = DrinkSize.Small;
                return true;
            case "M":
                size = DrinkSize.Medium;
                return true;
            case "L":
                size = DrinkSize.Large;
                return true;
            default:
                size = default;
                return false;
        }
    }

    public static int GetItemPrice(string menuItemId, DrinkSize? drinkSize = null)
    {
        var menu = GetMenuItem(menuItemId);
        if (menu.Category == MenuItemCategory.Drink && drinkSize is { } size)
        {
            return menu.Price + GetDrinkSizeSurcharge(size);
        }

        return menu.Price;
    }

    public static string GetShortItemName(string menuItemId) => menuItemId switch
    {
        DrinkPearlMilkTeaId => "Trà sữa",
        DrinkPeachTeaId => "Trà đào",
        DrinkMatchaCheeseId => "Matcha",
        DrinkBlackCoffeeId => "Cà phê",
        DrinkMilkCoffeeId => "CF Sữa",
        SnackFriedFishBallsId => "Cá viên",
        SnackMixedRicePaperId => "Bánh tráng",
        SnackCheeseFriesId => "Khoai lắc",
        SnackFriedSausageId => "Xúc xích",
        SnackShakenMangoId => "Xoài lắc",
        _ => GetMenuItem(menuItemId).Name
    };

    public static RecipeDefinition? FindMatchingUnlockedRecipe(
        string? baseId,
        string? mixId,
        string? toppingId,
        IReadOnlySet<string> unlockedMenuItemIds)
    {
        if (baseId is null || mixId is null || toppingId is null)
        {
            return null;
        }

        return DrinkRecipes.FirstOrDefault(r =>
            unlockedMenuItemIds.Contains(r.MenuItemId)
            && r.BaseIngredientId == baseId
            && r.MixIngredientId == mixId
            && r.ToppingIngredientId == toppingId);
    }
}
