namespace MilkTeaShop.App.Models;

/// <summary>
/// Định danh chuẩn cho các vùng tương tác trên Canvas 1280x720.
/// </summary>
public static class HitboxIds
{
    public const string ContinueButton = "menu_continue";
    public const string NewGameButton = "menu_new_game";
    public const string ClearDrinkButton = "drink_clear";
    public const string BrewDrinkButton = "drink_brew";
    public const string TrashButton = "trash_bin";
    public const string NextDayButton = "shop_next_day";
    public const string RecipeBookButton = "hud_recipe_book";
    public const string MuteButton = "hud_mute";
    public const string PauseButton = "hud_pause";
    public const string ResumeButton = "pause_resume";
    public const string BackToMenuButton = "pause_menu";
    public const string CloseRecipeBookButton = "recipe_book_close";
    public const string RetryDayButton = "gameover_retry_day";
    public const string RestartRunButton = "gameover_restart";

    public static string CustomerSlot(int slotIndex) => $"customer_slot_{slotIndex}";
    public static string Ingredient(string ingredientId) => $"ingredient_{ingredientId}";
    public static string DrinkCounterSlot(int slotIndex) => $"drink_counter_{slotIndex}";
    public static string SnackButton(string menuItemId) => $"snack_cook_{menuItemId}";
    public static string WarmingTraySlot(int slotIndex) => $"warming_tray_{slotIndex}";
    public static string UpgradeButton(string upgradeId) => $"shop_upgrade_{upgradeId}";
}

/// <summary>
/// Vùng chữ nhật tương tác trên hệ tọa độ logic 1280x720.
/// </summary>
public readonly record struct Hitbox(string Id, double X, double Y, double Width, double Height)
{
    public bool Contains(double x, double y) =>
        x >= X && x <= X + Width && y >= Y && y <= Y + Height;
}
