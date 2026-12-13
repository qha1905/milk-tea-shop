using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý thao tác chọn nguyên liệu, xóa ly, kiểm tra Recipe và pha chế tại Drink Station.
/// </summary>
public sealed class DrinkStationSystem
{
    public static double GetBrewDurationSeconds(int drinkSpeedUpgradeLevel) =>
        GameConstants.DrinkBrewDurationSeconds * (1.0 - 0.15 * drinkSpeedUpgradeLevel);

    public void Update(GameSessionState session, double deltaTime, List<SoundEvent> pendingSounds)
    {
        var station = session.DrinkStation;
        if (station.WarningTimer > 0)
        {
            station.WarningTimer = Math.Max(0, station.WarningTimer - deltaTime);
            if (station.WarningTimer <= 0)
            {
                station.WarningMessage = null;
            }
        }

        if (!station.IsBrewing)
        {
            return;
        }

        station.BrewElapsed += deltaTime;
        if (station.BrewElapsed + 1e-9 < station.BrewDuration)
        {
            return;
        }

        PlaceFinishedDrinkOnCounter(station, session.DrinkCounterCapacity, pendingSounds);
    }

    public static bool CanAccessStep(DrinkStationState station, DrinkIngredientStep step) => step switch
    {
        DrinkIngredientStep.Base => true,
        DrinkIngredientStep.Mix => station.SelectedBaseId is not null,
        DrinkIngredientStep.Topping => station.SelectedBaseId is not null && station.SelectedMixId is not null,
        _ => false
    };

    public void TrySelectStep(GameSessionState session, DrinkIngredientStep step, List<SoundEvent> pendingSounds)
    {
        var station = session.DrinkStation;
        if (CanAccessStep(station, step))
        {
            station.ActiveStep = step;
            station.WarningMessage = null;
            station.WarningTimer = 0;
            pendingSounds.Add(SoundEvent.Click);
            return;
        }

        station.WarningMessage = step == DrinkIngredientStep.Mix
            ? "Chọn Cốt trà trước!"
            : "Chọn Pha nền trước!";
        station.WarningTimer = 1.4;
        pendingSounds.Add(SoundEvent.CustomerAngry);
    }

    public void SelectIngredient(GameSessionState session, string ingredientId, List<SoundEvent> pendingSounds)
    {
        var ingredient = MenuCatalog.GetIngredient(ingredientId);
        var station = session.DrinkStation;
        station.WarningMessage = null;
        station.WarningTimer = 0;

        switch (ingredient.Group)
        {
            case IngredientGroup.Base:
                station.SelectedBaseId = ingredient.Id;
                // Chọn xong Cốt trà -> tự chuyển sang trang Pha nền
                station.ActiveStep = DrinkIngredientStep.Mix;
                break;

            case IngredientGroup.Mix:
                if (station.SelectedBaseId is null)
                {
                    station.WarningMessage = "Chọn Cốt trà trước!";
                    station.WarningTimer = 1.4;
                    pendingSounds.Add(SoundEvent.CustomerAngry);
                    return;
                }
                station.SelectedMixId = ingredient.Id;
                // Chọn xong Pha nền -> tự chuyển sang trang Topping
                station.ActiveStep = DrinkIngredientStep.Topping;
                break;

            case IngredientGroup.Topping:
                if (station.SelectedBaseId is null || station.SelectedMixId is null)
                {
                    station.WarningMessage = station.SelectedBaseId is null ? "Chọn Cốt trà trước!" : "Chọn Pha nền trước!";
                    station.WarningTimer = 1.4;
                    pendingSounds.Add(SoundEvent.CustomerAngry);
                    return;
                }
                station.SelectedToppingId = ingredient.Id;
                break;
        }

        pendingSounds.Add(SoundEvent.Click);
    }

    public void SelectSize(GameSessionState session, DrinkSize size, List<SoundEvent> pendingSounds)
    {
        session.DrinkStation.SelectedSize = size;
        session.DrinkStation.WarningMessage = null;
        session.DrinkStation.WarningTimer = 0;
        pendingSounds.Add(SoundEvent.Click);
    }

    public void ClearCup(GameSessionState session, List<SoundEvent> pendingSounds)
    {
        session.DrinkStation.ClearSelection();
        pendingSounds.Add(SoundEvent.Click);
    }

    public void TryStartBrew(GameSessionState session, List<SoundEvent> pendingSounds)
    {
        var station = session.DrinkStation;
        if (station.IsBrewing || station.DrinkCounterCount >= session.DrinkCounterCapacity)
        {
            return;
        }

        var recipe = MenuCatalog.FindMatchingUnlockedRecipe(
            station.SelectedBaseId,
            station.SelectedMixId,
            station.SelectedToppingId,
            session.UnlockedMenuItemIds);

        if (recipe is null)
        {
            station.WarningMessage = "Sai công thức!";
            station.WarningTimer = 1.5;
            pendingSounds.Add(SoundEvent.CustomerAngry);
            return;
        }

        station.IsBrewing = true;
        station.BrewingMenuItemId = recipe.MenuItemId;
        station.BrewingDrinkSize = station.SelectedSize;
        station.BrewElapsed = 0;
        station.BrewDuration = GetBrewDurationSeconds(session.DrinkSpeedUpgradeLevel);
        station.ClearSelection();
        pendingSounds.Add(SoundEvent.Click);
    }

    private static void PlaceFinishedDrinkOnCounter(DrinkStationState station, int counterCapacity, List<SoundEvent> pendingSounds)
    {
        var limit = Math.Min(counterCapacity, station.DrinkCounterSlots.Length);
        for (var i = 0; i < limit; i++)
        {
            if (station.DrinkCounterSlots[i] is null)
            {
                station.DrinkCounterSlots[i] = station.BrewingMenuItemId;
                station.DrinkCounterSizes[i] = station.BrewingDrinkSize ?? DrinkSize.Small;
                break;
            }
        }

        station.IsBrewing = false;
        station.BrewingMenuItemId = null;
        station.BrewingDrinkSize = null;
        station.BrewElapsed = 0;
        station.BrewDuration = 0;
        pendingSounds.Add(SoundEvent.ItemReady);
    }
}
