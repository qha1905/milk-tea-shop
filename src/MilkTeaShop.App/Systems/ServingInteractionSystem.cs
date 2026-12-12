using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý tương tác chọn/kéo-thả món từ Drink Counter tới Customer hoặc Thùng rác, và hiệu ứng FloatingText.
/// </summary>
public sealed class ServingInteractionSystem
{
    private const double DragThresholdPixels = 8.0;

    public void UpdateEffects(GameSessionState session, double deltaTime)
    {
        for (var i = session.FloatingTexts.Count - 1; i >= 0; i--)
        {
            var item = session.FloatingTexts[i];
            item.Elapsed += deltaTime;
            item.Y -= 36.0 * deltaTime;
            if (item.Elapsed >= item.Duration)
            {
                session.FloatingTexts.RemoveAt(i);
            }
        }
    }

    public bool HandlePointerInput(
        GameSessionState session,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        var station = session.DrinkStation;

        if (input.JustPressed)
        {
            return HandlePointerDown(session, station, input, hitboxes, pendingSounds);
        }

        if (input.IsPointerDown && station.PressedCounterSlot is not null)
        {
            station.DragPointerX = input.PointerX;
            station.DragPointerY = input.PointerY;
            var dx = input.PointerX - station.DragStartX;
            var dy = input.PointerY - station.DragStartY;
            if (dx * dx + dy * dy >= DragThresholdPixels * DragThresholdPixels)
            {
                station.IsDragging = true;
            }
        }

        if (input.JustReleased && station.PressedCounterSlot is { } pressedSlot)
        {
            HandlePointerRelease(session, station, pressedSlot, input, hitboxes, pendingSounds);
        }

        return false;
    }

    private static bool HandlePointerDown(
        GameSessionState session,
        DrinkStationState station,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        var hit = FindHitboxAt(hitboxes, input.PointerX, input.PointerY);
        if (hit is null)
        {
            station.SelectedCounterSlot = null;
            return false;
        }

        var hitbox = hit.Value;

        if (TryParseSlotIndex(hitbox.Id, "drink_counter_", out var counterSlot)
            && station.DrinkCounterSlots[counterSlot] is not null)
        {
            station.SelectedCounterSlot = counterSlot;
            station.PressedCounterSlot = counterSlot;
            station.IsDragging = false;
            station.DragStartX = input.PointerX;
            station.DragStartY = input.PointerY;
            station.DragPointerX = input.PointerX;
            station.DragPointerY = input.PointerY;
            pendingSounds.Add(SoundEvent.Click);
            return true;
        }

        if (station.SelectedCounterSlot is { } selectedSlot)
        {
            if (TryParseSlotIndex(hitbox.Id, "customer_slot_", out var customerSlot))
            {
                DeliverDrinkToCustomer(session, selectedSlot, customerSlot, hitbox, pendingSounds);
                station.ClearInteractionState();
                return true;
            }

            if (hitbox.Id == HitboxIds.TrashButton)
            {
                DiscardDrink(station, selectedSlot, pendingSounds);
                station.ClearInteractionState();
                return true;
            }

            station.SelectedCounterSlot = null;
        }

        return false;
    }

    private static void HandlePointerRelease(
        GameSessionState session,
        DrinkStationState station,
        int pressedSlot,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        var dx = input.PointerX - station.DragStartX;
        var dy = input.PointerY - station.DragStartY;
        var movedFar = dx * dx + dy * dy >= DragThresholdPixels * DragThresholdPixels;

        if (station.IsDragging || movedFar)
        {
            var hit = FindHitboxAt(hitboxes, input.PointerX, input.PointerY);
            if (hit is { } hitbox)
            {
                if (TryParseSlotIndex(hitbox.Id, "customer_slot_", out var customerSlot))
                {
                    DeliverDrinkToCustomer(session, pressedSlot, customerSlot, hitbox, pendingSounds);
                }
                else if (hitbox.Id == HitboxIds.TrashButton)
                {
                    DiscardDrink(station, pressedSlot, pendingSounds);
                }
            }

            station.ClearInteractionState();
            return;
        }

        station.PressedCounterSlot = null;
        station.IsDragging = false;
    }

    private static void DiscardDrink(
        DrinkStationState station,
        int counterSlot,
        List<SoundEvent> pendingSounds)
    {
        if (station.DrinkCounterSlots[counterSlot] is null)
        {
            return;
        }

        station.DrinkCounterSlots[counterSlot] = null;
        pendingSounds.Add(SoundEvent.Click);
    }

    private static void DeliverDrinkToCustomer(
        GameSessionState session,
        int counterSlot,
        int customerSlot,
        Hitbox customerHitbox,
        List<SoundEvent> pendingSounds)
    {
        var menuItemId = session.DrinkStation.DrinkCounterSlots[counterSlot];
        var customer = session.CustomerSlots[customerSlot];
        if (menuItemId is null || customer is null)
        {
            return;
        }

        session.DrinkStation.DrinkCounterSlots[counterSlot] = null;

        var matchingItem = customer.Order.Items.FirstOrDefault(i => i.MenuItemId == menuItemId && !i.IsCompleted);
        var centerX = customerHitbox.X + customerHitbox.Width / 2;
        var textY = customerHitbox.Y + 45;

        if (matchingItem is null)
        {
            session.CustomerSlots[customerSlot] = null;
            session.CustomersLost++;
            session.Reputation = Math.Max(0, session.Reputation - 1);
            session.FloatingTexts.Add(new FloatingTextState
            {
                Text = "-1 ♥",
                X = centerX,
                Y = textY,
                Color = "#E05A47"
            });
            pendingSounds.Add(SoundEvent.CustomerAngry);
            return;
        }

        matchingItem.IsCompleted = true;

        if (!customer.Order.IsAllCompleted)
        {
            pendingSounds.Add(SoundEvent.Click);
            return;
        }

        var baseTotal = customer.Order.TotalPrice;
        var tip = customer.PatienceRatio >= GameConstants.TipThresholdRatio - 1e-9
            ? (int)Math.Round(baseTotal * GameConstants.TipRate, MidpointRounding.AwayFromZero)
            : 0;
        var earned = baseTotal + tip;

        session.Money += earned;
        session.DayRevenue += earned;
        session.CustomersServed++;
        session.CustomerSlots[customerSlot] = null;

        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = $"+${earned}",
            X = centerX,
            Y = textY,
            Color = tip > 0 ? "#4D8B52" : "#7A523E"
        });
        pendingSounds.Add(SoundEvent.ServeSuccess);
    }

    private static Hitbox? FindHitboxAt(IReadOnlyList<Hitbox> hitboxes, double x, double y)
    {
        for (var i = 0; i < hitboxes.Count; i++)
        {
            if (hitboxes[i].Contains(x, y))
            {
                return hitboxes[i];
            }
        }

        return null;
    }

    private static bool TryParseSlotIndex(string hitboxId, string prefix, out int index)
    {
        index = -1;
        return hitboxId.StartsWith(prefix, StringComparison.Ordinal)
               && int.TryParse(hitboxId[prefix.Length..], out index);
    }
}
