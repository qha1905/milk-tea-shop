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
        if (session.Reputation <= 0)
        {
            session.Reputation = 0;
            return;
        }

        if (session.TimeRemaining <= 0)
        {
            session.TimeRemaining = 0;
            return;
        }

        var stepDelta = Math.Min(deltaTime, session.TimeRemaining);
        session.TimeRemaining = Math.Max(0, session.TimeRemaining - stepDelta);
        session.ElapsedVisualTime += stepDelta;
        if (session.TimeRemaining <= 1e-9)
        {
            session.TimeRemaining = 0;
        }
        _customerSystem.Update(session, stepDelta, random, pendingSounds);
        _drinkStationSystem.Update(session, stepDelta, pendingSounds);
        _snackStationSystem.Update(session, stepDelta, pendingSounds);
        _interactionSystem.UpdateEffects(session, stepDelta);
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

            if (HitboxIds.TryParseSuffix(hitbox.Id, HitboxIds.IngredientPrefix, out var ingredientId))
            {
                _drinkStationSystem.SelectIngredient(session, ingredientId, pendingSounds);
                return;
            }

            if (HitboxIds.TryParseDrinkSize(hitbox.Id, out var drinkSize))
            {
                _drinkStationSystem.SelectSize(session, drinkSize, pendingSounds);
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

            if (HitboxIds.TryParseSuffix(hitbox.Id, HitboxIds.SnackButtonPrefix, out var menuItemId))
            {
                _snackStationSystem.TryStartCooking(session, menuItemId, pendingSounds);
                return;
            }
        }
    }
}
