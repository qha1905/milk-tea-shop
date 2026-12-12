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
/// Danh mục cố định các nguyên liệu, MenuItem và Recipe trong trò chơi.
/// </summary>
public static class MenuCatalog
{
    public const string DrinkPearlMilkTeaId = "tra_sua_tran_chau";
    public const string DrinkPeachTeaId = "tra_dao_cam_sa";

    public const string IngBlackTeaId = "tra_den";
    public const string IngPeachTeaId = "tra_dao";
    public const string IngFreshMilkId = "sua_tuoi";
    public const string IngLemongrassOrangeId = "cam_sa";
    public const string IngPearlId = "tran_chau";
    public const string IngPeachSliceId = "dao_mieng";

    public static IReadOnlyList<IngredientDefinition> AllIngredients { get; } =
    [
        new(IngBlackTeaId, "Trà Đen", IngredientGroup.Base, "#B86B35", "#7C3F19"),
        new(IngPeachTeaId, "Trà Đào", IngredientGroup.Base, "#E88B5A", "#C45B2C"),
        new(IngFreshMilkId, "Sữa Tươi", IngredientGroup.Mix, "#FFF8EE", "#E6D5BF"),
        new(IngLemongrassOrangeId, "Cam Sả", IngredientGroup.Mix, "#F4B942", "#D98E1F"),
        new(IngPearlId, "Trân Châu", IngredientGroup.Topping, "#4A2C2A", "#2C1817"),
        new(IngPeachSliceId, "Đào Miếng", IngredientGroup.Topping, "#FF9E64", "#E06D3B")
    ];

    public static IReadOnlyList<MenuItemDefinition> AllMenuItems { get; } =
    [
        new(DrinkPearlMilkTeaId, "Trà sữa trân châu", 20, MenuItemCategory.Drink, true, "#D9A066", "#FFF8EE", "#4A2C2A"),
        new(DrinkPeachTeaId, "Trà đào cam sả", 22, MenuItemCategory.Drink, true, "#F2994A", "#FDE2B8", "#E06D3B")
    ];

    public static IReadOnlyList<RecipeDefinition> DrinkRecipes { get; } =
    [
        new(DrinkPearlMilkTeaId, IngBlackTeaId, IngFreshMilkId, IngPearlId),
        new(DrinkPeachTeaId, IngPeachTeaId, IngLemongrassOrangeId, IngPeachSliceId)
    ];

    private static readonly Dictionary<string, MenuItemDefinition> MenuItemsById =
        AllMenuItems.ToDictionary(m => m.Id, StringComparer.Ordinal);

    private static readonly Dictionary<string, IngredientDefinition> IngredientsById =
        AllIngredients.ToDictionary(i => i.Id, StringComparer.Ordinal);

    public static MenuItemDefinition GetMenuItem(string id) => MenuItemsById[id];

    public static IngredientDefinition GetIngredient(string id) => IngredientsById[id];

    public static IReadOnlyList<MenuItemDefinition> GetUnlockedDrinks(IReadOnlySet<string> unlockedIds) =>
        AllMenuItems
            .Where(m => m.Category == MenuItemCategory.Drink && unlockedIds.Contains(m.Id))
            .ToList();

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
