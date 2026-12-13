using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Hệ thống điều phối nhịp Serving Phase (đếm ngược ngày, khách hàng, trạm pha chế và tương tác giao món).
/// </summary>
public sealed class ServingPhaseSystem
{
    private readonly CustomerSystem _customerSystem = new();
    private readonly OnlineOrderSystem _onlineOrderSystem = new();
    private readonly DrinkStationSystem _drinkStationSystem = new();
    private readonly SnackStationSystem _snackStationSystem = new();
    private readonly ServingInteractionSystem _interactionSystem = new();
    private readonly GuidedTutorialSystem _guidedTutorialSystem = new();

    public void StartGuidedTutorial(GameSessionState session) =>
        _guidedTutorialSystem.Start(session);

    public bool SyncGuidedTutorial(GameSessionState session) =>
        _guidedTutorialSystem.SyncAndUpdate(session);

    public bool Update(
        GameSessionState session,
        double deltaTime,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        HandleInput(session, input, hitboxes, random, pendingSounds);
        if (session.Reputation <= 0 && !session.GuidedTutorial.IsActive)
        {
            session.Reputation = 0;
            return false;
        }

        var stepDelta = session.TimeRemaining > 0
            ? Math.Min(deltaTime, session.TimeRemaining)
            : deltaTime;

        if (!session.GuidedTutorial.IsActive && session.TimeRemaining > 0)
        {
            session.TimeRemaining = Math.Max(0, session.TimeRemaining - stepDelta);
            if (session.TimeRemaining <= 1e-9)
            {
                session.TimeRemaining = 0;
            }
        }

        session.ElapsedVisualTime += stepDelta;
        if (session.LiveFeedbackBannerTimer > 0)
        {
            session.LiveFeedbackBannerTimer = Math.Max(0, session.LiveFeedbackBannerTimer - stepDelta);
            if (session.LiveFeedbackBannerTimer <= 0)
            {
                session.LiveFeedbackBannerText = null;
            }
        }

        _customerSystem.Update(session, stepDelta, random, pendingSounds, _guidedTutorialSystem);
        _onlineOrderSystem.Update(session, stepDelta, random, pendingSounds);
        _drinkStationSystem.Update(session, stepDelta, pendingSounds);
        _snackStationSystem.Update(session, stepDelta, pendingSounds);
        _interactionSystem.UpdateEffects(session, stepDelta);
        return _guidedTutorialSystem.SyncAndUpdate(session);
    }

    private void HandleInput(
        GameSessionState session,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        if (_interactionSystem.HandlePointerInput(session, input, hitboxes, random, pendingSounds))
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

            if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.DrinkStepPrefix, out var stepIndex)
                && Enum.IsDefined(typeof(DrinkIngredientStep), stepIndex))
            {
                _drinkStationSystem.TrySelectStep(session, (DrinkIngredientStep)stepIndex, pendingSounds);
                return;
            }

            if (hitbox.Id == HitboxIds.OrderScrollUpButton)
            {
                session.OrderListScrollOffset = Math.Max(0, session.OrderListScrollOffset - 1);
                pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.OrderScrollDownButton)
            {
                var maxOffset = Math.Max(0, session.GetActiveOrderQueue().Count - 3);
                session.OrderListScrollOffset = Math.Min(maxOffset, session.OrderListScrollOffset + 1);
                pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.OnlineScrollUpButton)
            {
                session.OnlineOrderScrollOffset = Math.Max(0, session.OnlineOrderScrollOffset - 1);
                pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.OnlineScrollDownButton)
            {
                var maxOffset = Math.Max(0, session.OnlineOrderSlots.Length - 1);
                session.OnlineOrderScrollOffset = Math.Min(maxOffset, session.OnlineOrderScrollOffset + 1);
                pendingSounds.Add(SoundEvent.Click);
                return;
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
