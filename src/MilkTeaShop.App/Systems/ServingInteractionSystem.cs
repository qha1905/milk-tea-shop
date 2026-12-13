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
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        var interaction = session.ServingInteraction;

        if (input.JustPressed)
        {
            return HandlePointerDown(session, interaction, input, hitboxes, random, pendingSounds);
        }

        if (input.IsPointerDown && interaction.PressedSlot is not null)
        {
            interaction.DragPointerX = input.PointerX;
            interaction.DragPointerY = input.PointerY;
            if (IsDragThresholdReached(interaction, input))
            {
                interaction.IsDragging = true;
            }
        }

        if (input.JustReleased && interaction.PressedSlot is { } pressedSlot)
        {
            HandlePointerRelease(session, interaction, pressedSlot, input, hitboxes, random, pendingSounds);
        }

        return false;
    }

    private static bool HandlePointerDown(
        GameSessionState session,
        ServingInteractionState interaction,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        IRandomSource random,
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

        // Bấm nút Nhận đơn Online (ShopeeFood / GrabFood / Xanh SM / BeFood) -> gọi Shipper đến lấy đơn
        if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.AcceptOnlineOrderPrefix, out var acceptOnlineSlot))
        {
            if (OnlineOrderSystem.AcceptOnlineOrder(session, acceptOnlineSlot, pendingSounds))
            {
                return true;
            }
        }

        // Bấm nút Xác nhận đơn trên Quầy Thu Ngân -> khách đi về bàn
        if (hitbox.Id == HitboxIds.ConfirmOrderButton)
        {
            if (CustomerSystem.ConfirmOrderAtCashier(session, pendingSounds))
            {
                return true;
            }
        }

        // Bấm vào khách đang chờ xác nhận đơn tại Quầy Thu Ngân (khi không cầm món) -> xác nhận đơn cho khách về bàn
        if (interaction.SelectedSlot is null
            && HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.CustomerSlotPrefix, out var orderingSlot)
            && orderingSlot >= 0
            && orderingSlot < session.CustomerSlots.Length
            && session.CustomerSlots[orderingSlot] is { Phase: CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter, OrderConfirmed: false })
        {
            CustomerSystem.ConfirmOrderAtCashier(session, pendingSounds, orderingSlot);
            return true;
        }

        // Bấm vào khách đang chờ thanh toán để nhận tiền / mở tủ tiền thối
        if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.CustomerSlotPrefix, out var payingSlot)
            && payingSlot >= 0
            && payingSlot < session.CustomerSlots.Length
            && session.CustomerSlots[payingSlot] is { IsWaitingToPay: true } payingCustomer)
        {
            CollectCustomerPayment(session, payingCustomer, hitbox, pendingSounds);
            return true;
        }

        if (interaction.SelectedSlot is { } selectedSlot)
        {
            if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.CustomerSlotPrefix, out var customerSlot))
            {
                DeliverItemToCustomer(session, selectedSlot, customerSlot, hitbox, random, pendingSounds);
                session.ClearActiveSelections();
                return true;
            }

            if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.OnlineOrderSlotPrefix, out var onlineSlot))
            {
                OnlineOrderSystem.DeliverItemToShipper(session, selectedSlot, onlineSlot, hitbox, pendingSounds);
                session.ClearActiveSelections();
                return true;
            }

            if (hitbox.Id == HitboxIds.TrashButton)
            {
                DiscardItem(session, selectedSlot, pendingSounds);
                session.ClearActiveSelections();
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
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        if (interaction.IsDragging || IsDragThresholdReached(interaction, input))
        {
            var hit = FindHitboxAt(hitboxes, input.PointerX, input.PointerY);
            if (hit is { } hitbox)
            {
                if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.CustomerSlotPrefix, out var customerSlot))
                {
                    DeliverItemToCustomer(session, pressedSlot, customerSlot, hitbox, random, pendingSounds);
                }
                else if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.OnlineOrderSlotPrefix, out var onlineSlot))
                {
                    OnlineOrderSystem.DeliverItemToShipper(session, pressedSlot, onlineSlot, hitbox, pendingSounds);
                }
                else if (hitbox.Id == HitboxIds.TrashButton)
                {
                    DiscardItem(session, pressedSlot, pendingSounds);
                }
            }

            session.ClearActiveSelections();
            return;
        }

        interaction.PressedSlot = null;
        interaction.IsDragging = false;
    }

    private static void CollectCustomerPayment(
        GameSessionState session,
        CustomerState customer,
        Hitbox customerHitbox,
        List<SoundEvent> pendingSounds)
    {
        session.ClearActiveSelections();
        if (customer.ChangeDue > 0)
        {
            CashRegisterSystem.OpenForCustomer(session, customer, pendingSounds);
            return;
        }

        var centerX = customerHitbox.X + customerHitbox.Width / 2;
        var textY = customerHitbox.Y + 45;
        var summary = CustomerFeedbackCatalog.FormatOrderShortSummary(customer.Order);
        var feedbackKind = customer.PatienceRatio >= GameConstants.TipThresholdRatio
            ? CustomerFeedbackKind.GreatServed
            : CustomerFeedbackKind.SlowServed;
        CustomerFeedbackCatalog.CreateEntry(session, feedbackKind, summary, new SystemRandomSource());
        CashRegisterSystem.CompleteCustomerPayment(session, customer, centerX, textY, pendingSounds);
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
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        var menuItemId = GetSlotItem(session, slot);
        var servedSize = session.GetTrayItemSize(slot);
        var customer = session.CustomerSlots[customerSlot];
        if (menuItemId is null || customer is null || customer.IsWaitingToPay)
        {
            return;
        }

        ClearSlotItem(session, slot);

        var matchingItem = customer.Order.Items.FirstOrDefault(i =>
            i.MenuItemId == menuItemId
            && i.DrinkSize == servedSize
            && !i.IsCompleted);
        var centerX = customerHitbox.X + customerHitbox.Width / 2;
        var textY = customerHitbox.Y + 45;

        if (matchingItem is null)
        {
            var isWrongSize = customer.Order.Items.Any(i => i.MenuItemId == menuItemId && !i.IsCompleted);
            var orderSummary = CustomerFeedbackCatalog.FormatOrderShortSummary(customer.Order);
            CustomerFeedbackCatalog.CreateEntry(
                session,
                isWrongSize ? CustomerFeedbackKind.WrongSize : CustomerFeedbackKind.WrongItem,
                orderSummary,
                new SystemRandomSource());

            session.CustomerSlots[customerSlot] = null;
            session.CustomersLost++;
            session.Reputation = Math.Max(0, session.Reputation - 1);
            session.FloatingTexts.Add(new FloatingTextState
            {
                Text = isWrongSize ? "Sai size! -1 ♥" : "-1 ♥",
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

        // Hoàn thành đủ món -> khách chuẩn bị thanh toán (đưa tiền vừa đủ hoặc đưa dư cần thối tiền)
        customer.Phase = CustomerPhase.WaitingToPay;
        customer.PhaseProgress = 1.0;
        customer.PaidAmount = session.GuidedTutorial.IsActive
            ? 50_000
            : CashRegisterSystem.DeterminePaidAmount(customer.Order.TotalPrice, random);

        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = customer.ChangeDue > 0
                ? $"Tính tiền! Đưa {CurrencyFormatter.FormatShortVnd(customer.PaidAmount)}"
                : "Tính tiền!",
            X = centerX,
            Y = textY,
            Color = "#D98E1F"
        });
        pendingSounds.Add(SoundEvent.Click);
    }

    private static void SetSelection(GameSessionState session, ServingSlotRef? slot)
    {
        session.ServingInteraction.SelectedSlot = slot;
        session.DrinkStation.SelectedCounterSlot = slot is { Kind: ServingTrayKind.DrinkCounter } d ? d.SlotIndex : null;
        session.SnackStation.SelectedTraySlot = slot is { Kind: ServingTrayKind.WarmingTray } w ? w.SlotIndex : null;
    }

    private static bool IsDragThresholdReached(ServingInteractionState interaction, InputState input)
    {
        var dx = input.PointerX - interaction.DragStartX;
        var dy = input.PointerY - interaction.DragStartY;
        return dx * dx + dy * dy >= DragThresholdPixels * DragThresholdPixels;
    }

    private static string? GetSlotItem(GameSessionState session, ServingSlotRef slot) =>
        session.GetTraySlots(slot.Kind)[slot.SlotIndex];

    private static void ClearSlotItem(GameSessionState session, ServingSlotRef slot) =>
        session.ClearTrayItem(slot);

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
        if (HitboxIds.TryParseIndex(hitboxId, HitboxIds.DrinkCounterSlotPrefix, out var counterIndex))
        {
            slotRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, counterIndex);
            return true;
        }

        if (HitboxIds.TryParseIndex(hitboxId, HitboxIds.WarmingTraySlotPrefix, out var trayIndex))
        {
            slotRef = new ServingSlotRef(ServingTrayKind.WarmingTray, trayIndex);
            return true;
        }

        slotRef = default;
        return false;
    }
}
