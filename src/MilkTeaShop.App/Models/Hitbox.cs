namespace MilkTeaShop.App.Models;

/// <summary>
/// Định danh chuẩn cho các vùng tương tác trên Canvas 1280x720.
/// </summary>
public static class HitboxIds
{
    public const string ContinueButton = "menu_continue";
    public const string NewGameButton = "menu_new_game";
    public const string MenuTutorialButton = "menu_tutorial";
    public const string ClearDrinkButton = "drink_clear";
    public const string BrewDrinkButton = "drink_brew";
    public const string TrashButton = "trash_bin";
    public const string NextDayButton = "shop_next_day";
    public const string HudMusicButton = "hud_music";
    public const string HudFeedbackButton = "hud_feedback";
    public const string HudTutorialButton = "hud_tutorial";
    public const string RecipeBookButton = "hud_recipe_book";
    public const string MuteButton = "hud_mute";
    public const string PauseButton = "hud_pause";
    public const string CloseShopButton = "serving_close_shop";
    public const string ConfirmOrderButton = "cashier_confirm_order";
    public const string OrderScrollUpButton = "order_scroll_up";
    public const string OrderScrollDownButton = "order_scroll_down";
    public const string OnlineScrollUpButton = "online_scroll_up";
    public const string OnlineScrollDownButton = "online_scroll_down";
    public const string ResumeButton = "pause_resume";
    public const string BackToMenuButton = "pause_menu";
    public const string CloseRecipeBookButton = "recipe_book_close";
    public const string CloseTutorialButton = "tutorial_close";
    public const string CloseMusicPlayerButton = "music_close";
    public const string CloseFeedbackButton = "feedback_close";
    public const string FeedbackScrollUpButton = "feedback_scroll_up";
    public const string FeedbackScrollDownButton = "feedback_scroll_down";
    public const string MusicTogglePlayButton = "music_toggle_play";
    public const string TutorialPlayPauseButton = "tutorial_play_pause";
    public const string TutorialReplayButton = "tutorial_replay";
    public const string SkipGuidedTutorialButton = "guided_tutorial_skip";
    public const string ClearChangeButton = "cash_clear";
    public const string ConfirmChangeButton = "cash_confirm";
    public const string RetryDayButton = "gameover_retry_day";
    public const string RestartRunButton = "gameover_restart";

    public const string CustomerSlotPrefix = "customer_slot_";
    public const string IngredientPrefix = "ingredient_";
    public const string DrinkStepPrefix = "drink_step_";
    public const string DrinkSizePrefix = "drink_size_";
    public const string DrinkCounterSlotPrefix = "drink_counter_";
    public const string SnackButtonPrefix = "snack_cook_";
    public const string WarmingTraySlotPrefix = "warming_tray_";
    public const string UpgradeButtonPrefix = "shop_upgrade_";
    public const string TutorialScenarioPrefix = "tutorial_scenario_";
    public const string CashBillPrefix = "cash_bill_";
    public const string MusicTrackPrefix = "music_track_";
    public const string AcceptOnlineOrderPrefix = "online_accept_";
    public const string OnlineOrderSlotPrefix = "online_slot_";

    public static string CustomerSlot(int slotIndex) => $"{CustomerSlotPrefix}{slotIndex}";
    public static string Ingredient(string ingredientId) => $"{IngredientPrefix}{ingredientId}";
    public static string DrinkStep(int stepIndex) => $"{DrinkStepPrefix}{stepIndex}";
    public static string DrinkSize(DrinkSize size) => $"{DrinkSizePrefix}{MenuCatalog.GetDrinkSizeCode(size)}";
    public static string DrinkCounterSlot(int slotIndex) => $"{DrinkCounterSlotPrefix}{slotIndex}";
    public static string SnackButton(string menuItemId) => $"{SnackButtonPrefix}{menuItemId}";
    public static string WarmingTraySlot(int slotIndex) => $"{WarmingTraySlotPrefix}{slotIndex}";
    public static string UpgradeButton(string upgradeId) => $"{UpgradeButtonPrefix}{upgradeId}";
    public static string TutorialScenario(int index) => $"{TutorialScenarioPrefix}{index}";
    public static string CashBill(int denomination) => $"{CashBillPrefix}{denomination}";
    public static string MusicTrack(string trackId) => $"{MusicTrackPrefix}{trackId}";
    public static string AcceptOnlineOrder(int slotIndex) => $"{AcceptOnlineOrderPrefix}{slotIndex}";
    public static string OnlineOrderSlot(int slotIndex) => $"{OnlineOrderSlotPrefix}{slotIndex}";

    /// <summary>
    /// Phân tích chỉ số nguyên ở cuối mã hitbox theo tiền tố cho trước.
    /// </summary>
    public static bool TryParseIndex(string hitboxId, string prefix, out int index)
    {
        index = -1;
        return hitboxId.StartsWith(prefix, StringComparison.Ordinal)
               && int.TryParse(hitboxId.AsSpan(prefix.Length), out index);
    }

    /// <summary>
    /// Phân tích phần hậu tố định danh ở cuối mã hitbox theo tiền tố cho trước.
    /// </summary>
    public static bool TryParseSuffix(string hitboxId, string prefix, out string suffix)
    {
        if (hitboxId.StartsWith(prefix, StringComparison.Ordinal))
        {
            suffix = hitboxId[prefix.Length..];
            return suffix.Length > 0;
        }

        suffix = string.Empty;
        return false;
    }

    /// <summary>
    /// Phân tích kích cỡ đồ uống từ mã hitbox nút chọn size.
    /// </summary>
    public static bool TryParseDrinkSize(string hitboxId, out DrinkSize size)
    {
        if (TryParseSuffix(hitboxId, DrinkSizePrefix, out var code))
        {
            return MenuCatalog.TryParseDrinkSizeCode(code, out size);
        }

        size = default;
        return false;
    }
}

/// <summary>
/// Vùng chữ nhật tương tác trên hệ tọa độ logic 1280x720.
/// </summary>
public readonly record struct Hitbox(string Id, double X, double Y, double Width, double Height)
{
    public bool Contains(double x, double y) =>
        x >= X && x <= X + Width && y >= Y && y <= Y + Height;
}
