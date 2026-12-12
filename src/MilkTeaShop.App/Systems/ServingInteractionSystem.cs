using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý tương tác chọn/kéo-thả món dùng chung cho Drink Counter và Warming Tray tới Customer hoặc Thùng rác, và hiệu ứng FloatingText.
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
        var interaction = session.ServingInteraction;

        if (input.JustPressed)
        {
            return HandlePointerDown(session, interaction, input, hitboxes, pendingSounds);
        }

        if (input.IsPointerDown && interaction.PressedSlot is not null)
        {
            interaction.DragPointerX = input.PointerX;
            interaction.DragPointerY = input.PointerY;
            var dx = input.PointerX - interaction.DragStartX;
            var dy = input.PointerY - interaction.DragStartY;
            if (dx * dx + dy * dy >= DragThresholdPixels * DragThresholdPixels)
            {
                interaction.IsDragging = true;
            }
        }

        if (input.JustReleased && interaction.PressedSlot is { } pressedSlot)
        {
            HandlePointerRelease(session, interaction, pressedSlot, input, hitboxes, pendingSounds);
        }

        return false;
    }

    private static bool HandlePointerDown(
        GameSessionState session,
        ServingInteractionState interaction,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        var hit = FindHitboxAt(hitboxes, input.PointerX, input.PointerY);
        if (hit is null)
        {
            SetSelection(session, null);
            return false;
        }

        var hitbox = hit.Value;

        if (TryParseTrayHitbox(hitbox.Id, out var traySlot)
            && GetSlotItem(session, traySlot) is not null)
        {
            SetSelection(session, traySlot);
            interaction.PressedSlot = traySlot;
            interaction.IsDragging = false;
            interaction.DragStartX = input.PointerX;
            interaction.DragStartY = input.PointerY;
            interaction.DragPointerX = input.PointerX;
            interaction.DragPointerY = input.PointerY;
            pendingSounds.Add(SoundEvent.Click);
            return true;
        }

        if (interaction.SelectedSlot is { } selectedSlot)
        {
            if (TryParseSlotIndex(hitbox.Id, "customer_slot_", out var customerSlot))
            {
                DeliverItemToCustomer(session, selectedSlot, customerSlot, hitbox, pendingSounds);
                ClearInteractionState(session);
                return true;
            }

            if (hitbox.Id == HitboxIds.TrashButton)
            {
                DiscardItem(session, selectedSlot, pendingSounds);
                ClearInteractionState(session);
                return true;
            }

            SetSelection(session, null);
        }

        return false;
    }

    private static void HandlePointerRelease(
        GameSessionState session,
        ServingInteractionState interaction,
        ServingSlotRef pressedSlot,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        var dx = input.PointerX - interaction.DragStartX;
        var dy = input.PointerY - interaction.DragStartY;
        var movedFar = dx * dx + dy * dy >= DragThresholdPixels * DragThresholdPixels;

        if (interaction.IsDragging || movedFar)
        {
            var hit = FindHitboxAt(hitboxes, input.PointerX, input.PointerY);
            if (hit is { } hitbox)
            {
                if (TryParseSlotIndex(hitbox.Id, "customer_slot_", out var customerSlot))
                {
                    DeliverItemToCustomer(session, pressedSlot, customerSlot, hitbox, pendingSounds);
                }
                else if (hitbox.Id == HitboxIds.TrashButton)
                {
                    DiscardItem(session, pressedSlot, pendingSounds);
                }
            }

            ClearInteractionState(session);
            return;
        }

        interaction.PressedSlot = null;
        interaction.IsDragging = false;
    }

    private static void DiscardItem(
        GameSessionState session,
        ServingSlotRef slot,
        List<SoundEvent> pendingSounds)
    {
        if (GetSlotItem(session, slot) is null)
        {
            return;
        }

        ClearSlotItem(session, slot);
        pendingSounds.Add(SoundEvent.Click);
    }

    private static void DeliverItemToCustomer(
        GameSessionState session,
        ServingSlotRef slot,
        int customerSlot,
        Hitbox customerHitbox,
        List<SoundEvent> pendingSounds)
    {
        var menuItemId = GetSlotItem(session, slot);
        var customer = session.CustomerSlots[customerSlot];
        if (menuItemId is null || customer is null)
        {
            return;
        }

        ClearSlotItem(session, slot);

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

    private static void SetSelection(GameSessionState session, ServingSlotRef? slot)
    {
        session.ServingInteraction.SelectedSlot = slot;
        session.DrinkStation.SelectedCounterSlot = slot is { Kind: ServingTrayKind.DrinkCounter } d ? d.SlotIndex : null;
        session.SnackStation.SelectedTraySlot = slot is { Kind: ServingTrayKind.WarmingTray } w ? w.SlotIndex : null;
    }

    private static void ClearInteractionState(GameSessionState session)
    {
        session.ServingInteraction.Reset();
        session.DrinkStation.SelectedCounterSlot = null;
        session.SnackStation.SelectedTraySlot = null;
    }

    private static string? GetSlotItem(GameSessionState session, ServingSlotRef slot) =>
        session.GetTraySlots(slot.Kind)[slot.SlotIndex];

    private static void ClearSlotItem(GameSessionState session, ServingSlotRef slot) =>
        session.GetTraySlots(slot.Kind)[slot.SlotIndex] = null;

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

    private static bool TryParseTrayHitbox(string hitboxId, out ServingSlotRef slotRef)
    {
        if (TryParseSlotIndex(hitboxId, "drink_counter_", out var counterIndex))
        {
            slotRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, counterIndex);
            return true;
        }

        if (TryParseSlotIndex(hitboxId, "warming_tray_", out var trayIndex))
        {
            slotRef = new ServingSlotRef(ServingTrayKind.WarmingTray, trayIndex);
            return true;
        }

        slotRef = default;
        return false;
    }

    private static bool TryParseSlotIndex(string hitboxId, string prefix, out int index)
    {
        index = -1;
        return hitboxId.StartsWith(prefix, StringComparison.Ordinal)
               && int.TryParse(hitboxId[prefix.Length..], out index);
    }
}
