using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Trạng thái khu vực Drink Station và Drink Counter (tối đa 2 ly).
/// </summary>
public sealed class DrinkStationState
{
    public string? SelectedBaseId { get; set; }
    public string? SelectedMixId { get; set; }
    public string? SelectedToppingId { get; set; }

    public bool IsBrewing { get; set; }
    public string? BrewingMenuItemId { get; set; }
    public double BrewElapsed { get; set; }
    public double BrewDuration { get; set; }

    public string? WarningMessage { get; set; }
    public double WarningTimer { get; set; }

    public string?[] DrinkCounterSlots { get; } = new string?[GameConstants.MaxDrinkCounterCapacity];
    public int DrinkCounterCount => DrinkCounterSlots.Count(s => s is not null);

    public int? SelectedCounterSlot { get; set; }
    public int? PressedCounterSlot { get; set; }
    public bool IsDragging { get; set; }
    public double DragStartX { get; set; }
    public double DragStartY { get; set; }
    public double DragPointerX { get; set; }
    public double DragPointerY { get; set; }

    public double BrewProgress =>
        IsBrewing && BrewDuration > 0 ? Math.Clamp(BrewElapsed / BrewDuration, 0, 1) : 0;

    public void ClearSelection()
    {
        SelectedBaseId = null;
        SelectedMixId = null;
        SelectedToppingId = null;
        WarningMessage = null;
        WarningTimer = 0;
    }

    public void Reset()
    {
        ClearSelection();
        IsBrewing = false;
        BrewingMenuItemId = null;
        BrewElapsed = 0;
        BrewDuration = 0;
        Array.Clear(DrinkCounterSlots);
        ClearInteractionState();
    }

    public void ClearInteractionState()
    {
        SelectedCounterSlot = null;
        PressedCounterSlot = null;
        IsDragging = false;
    }
}
