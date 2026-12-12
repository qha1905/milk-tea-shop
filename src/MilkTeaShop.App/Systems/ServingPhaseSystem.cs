using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Hệ thống điều phối nhịp Serving Phase (đếm ngược ngày, khách hàng, trạm pha chế và tương tác giao món).
/// </summary>
public sealed class ServingPhaseSystem
{
    private readonly CustomerSystem _customerSystem = new();
    private readonly DrinkStationSystem _drinkStationSystem = new();
    private readonly SnackStationSystem _snackStationSystem = new();
    private readonly ServingInteractionSystem _interactionSystem = new();

    public void Update(
        GameSessionState session,
        double deltaTime,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        HandleInput(session, input, hitboxes, pendingSounds);

        if (session.TimeRemaining <= 0)
        {
            session.TimeRemaining = 0;
            return;
        }

        session.TimeRemaining = Math.Max(0, session.TimeRemaining - deltaTime);
        _customerSystem.Update(session, deltaTime, random, pendingSounds);
        _drinkStationSystem.Update(session, deltaTime, pendingSounds);
        _snackStationSystem.Update(session, deltaTime, pendingSounds);
        _interactionSystem.UpdateEffects(session, deltaTime);
    }

    private void HandleInput(
        GameSessionState session,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        if (_interactionSystem.HandlePointerInput(session, input, hitboxes, pendingSounds))
        {
            return;
        }

        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in hitboxes)
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id.StartsWith("ingredient_", StringComparison.Ordinal))
            {
                var ingredientId = hitbox.Id["ingredient_".Length..];
                _drinkStationSystem.SelectIngredient(session, ingredientId, pendingSounds);
                return;
            }

            if (hitbox.Id == HitboxIds.ClearDrinkButton)
            {
                _drinkStationSystem.ClearCup(session, pendingSounds);
                return;
            }

            if (hitbox.Id == HitboxIds.BrewDrinkButton)
            {
                _drinkStationSystem.TryStartBrew(session, pendingSounds);
                return;
            }

            if (hitbox.Id.StartsWith("snack_cook_", StringComparison.Ordinal))
            {
                var menuItemId = hitbox.Id["snack_cook_".Length..];
                _snackStationSystem.TryStartCooking(session, menuItemId, pendingSounds);
                return;
            }
        }
    }
}
