using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Các bước chọn nguyên liệu tuần tự tại Quầy Pha Chế: Cốt trà -> Pha nền -> Topping.
/// </summary>
public enum DrinkIngredientStep
{
    Base = 0,
    Mix = 1,
    Topping = 2
}

/// <summary>
/// Trạng thái khu vực Drink Station và Drink Counter (tối đa 4 ly).
/// </summary>
public sealed class DrinkStationState
{
    public DrinkIngredientStep ActiveStep { get; set; } = DrinkIngredientStep.Base;
    public string? SelectedBaseId { get; set; }
    public string? SelectedMixId { get; set; }
    public string? SelectedToppingId { get; set; }
    public DrinkSize SelectedSize { get; set; } = DrinkSize.Small;

    public bool IsBrewing { get; set; }
    public string? BrewingMenuItemId { get; set; }
    public DrinkSize? BrewingDrinkSize { get; set; }
    public double BrewElapsed { get; set; }
    public double BrewDuration { get; set; }

    public string? WarningMessage { get; set; }
    public double WarningTimer { get; set; }

    public string?[] DrinkCounterSlots { get; } = new string?[GameConstants.MaxDrinkCounterCapacity];
    public DrinkSize?[] DrinkCounterSizes { get; } = new DrinkSize?[GameConstants.MaxDrinkCounterCapacity];
    public int DrinkCounterCount => DrinkCounterSlots.Count(s => s is not null);

    public int? SelectedCounterSlot { get; set; }

    public double BrewProgress =>
        IsBrewing && BrewDuration > 0 ? Math.Clamp(BrewElapsed / BrewDuration, 0, 1) : 0;

    public void ClearSelection()
    {
        ActiveStep = DrinkIngredientStep.Base;
        SelectedBaseId = null;
        SelectedMixId = null;
        SelectedToppingId = null;
        WarningMessage = null;
        WarningTimer = 0;
    }

    public void Reset()
    {
        ClearSelection();
        SelectedSize = DrinkSize.Small;
        IsBrewing = false;
        BrewingMenuItemId = null;
        BrewingDrinkSize = null;
        BrewElapsed = 0;
        BrewDuration = 0;
        Array.Clear(DrinkCounterSlots);
        Array.Clear(DrinkCounterSizes);
        SelectedCounterSlot = null;
    }
}
